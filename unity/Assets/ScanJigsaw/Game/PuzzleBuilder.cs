using System.Collections.Generic;
using ScanJigsaw.Core;
using ScanJigsaw.FX;
using ScanJigsaw.Import;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>Turns a cut scan into scene objects: pieces, their slot ghosts and the session.</summary>
    public static class PuzzleBuilder
    {
        /// <param name="standTop">The point the model's base sits on.</param>
        /// <param name="scatter">Lay the pieces out on the table (false keeps them assembled, for previews).</param>
        public static PuzzleSession Build(ScanModel scan, CutResult cut, Transform parent, Transform standTop, float standRadius,
            FxMaterials fx, int seed, bool scatter = true, bool captureClues = true, RotationLevel rotation = RotationLevel.Easy,
            Vector3? toCamera = null)
        {
            var root = new GameObject("Puzzle");
            root.transform.SetParent(parent, false);
            var session = root.AddComponent<PuzzleSession>();
            session.StandTop = standTop;
            session.StandRadius = standRadius;
            session.Rotation = rotation;
            // Scattered pieces show their front toward the camera's view (or Camera.main's).
            var cam = Camera.main;
            session.ToCamera = toCamera ?? (cam != null ? -cam.transform.forward : Vector3.zero);
            session.GhostMaterial = fx.Ghost;
            session.EdgePieceIds = EdgeFinder.EdgePieces(cut);
            var floor = FloorFinder.Find(cut);
            session.HasFloor = floor.HasFloor;
            session.FloorRimIds = floor.RimPieceIds;
            session.StarterIds = ChooseStarters(cut, session.ToCamera);
            var ghostRoot = new GameObject("Ghost").transform;
            ghostRoot.SetParent(root.transform, false);

            var materials = new Material[scan.Materials.Length + 1];
            scan.Materials.CopyTo(materials, 0);
            materials[materials.Length - 1] = fx.Card;

            var bounds = new Bounds(standTop.position, Vector3.zero);
            foreach (var pm in cut.Pieces)
            {
                var mesh = pm.Mesh.ToMesh("piece " + pm.Id);
                var slot = standTop.position + pm.Centroid;

                var go = new GameObject("Piece " + pm.Id) { layer = Layers.Loose };
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(slot, Quaternion.identity);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;

                var ghost = new GameObject("Ghost " + pm.Id) { layer = Layers.Ghost };
                ghost.transform.SetParent(ghostRoot, false);
                ghost.transform.SetPositionAndRotation(slot, Quaternion.identity);
                var ghostMesh = SingleSubmesh(mesh);
                ghost.AddComponent<MeshFilter>().sharedMesh = ghostMesh;
                var ghostRenderer = ghost.AddComponent<MeshRenderer>();
                ghostRenderer.sharedMaterial = fx.Ghost;
                ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ghostRenderer.receiveShadows = false;
                var ghostCollider = ghost.AddComponent<MeshCollider>();
                ghostCollider.sharedMesh = ghostMesh;

                var view = go.AddComponent<PieceView>();
                view.Id = pm.Id;
                view.SlotPosition = slot;
                view.SlotRotation = Quaternion.identity;
                view.Radius = pm.Radius;
                view.FrontNormal = FrontNormal(mesh);
                view.Renderer = renderer;
                view.Collider = collider;
                view.GhostRenderer = ghostRenderer;
                view.GhostCollider = ghostCollider;
                session.PieceList.Add(view);
                bounds.Encapsulate(renderer.bounds);
            }
            session.ModelBounds = bounds;
            session.GhostVisible = true;

            // Photograph the finished model for the clue cards while every piece is still in its slot.
            if (captureClues)
            {
                float front = ClueCapture.FindFrontYaw(bounds, 1 << Layers.Loose);
                var views = ClueCapture.Views(scan.Mesh.TriangleCount, front);
                session.Clues = ClueCapture.Capture(bounds, 1 << Layers.Loose, views);
                session.ClueTitles = System.Array.ConvertAll(views, v => v.Title);
            }
            if (scatter)
            {
                Scatter(session, seed);
                StarterMarks.Create(session);
            }
            return session;
        }

        /// <summary>Ids of the starter pieces: neighbouring base pieces on the camera's side (see <see cref="StarterPieces"/>).</summary>
        static List<int> ChooseStarters(CutResult cut, Vector3 toCamera)
        {
            var bottoms = new float[cut.Pieces.Count];
            var centres = new Vector2[cut.Pieces.Count];
            for (int i = 0; i < cut.Pieces.Count; i++)
            {
                var pm = cut.Pieces[i];
                float min = float.MaxValue;
                foreach (var v in pm.Mesh.Positions) min = Mathf.Min(min, v.y);
                bottoms[i] = pm.Centroid.y + min;
                centres[i] = new Vector2(pm.Centroid.x, pm.Centroid.z);
            }
            var ids = new List<int>();
            foreach (int i in StarterPieces.Choose(bottoms, centres, new Vector2(toCamera.x, toCamera.z), cut.ModelSize))
                ids.Add(cut.Pieces[i].Id);
            return ids;
        }

        /// <summary>Lays every loose piece on the table around the stand, turned randomly around the axes the difficulty allows.</summary>
        public static void Scatter(PuzzleSession session, int seed)
        {
            foreach (var (piece, pos, rot) in ScatterPoses(session, seed, keepRotation: false))
                piece.transform.SetPositionAndRotation(pos, rot);
        }

        /// <summary>
        /// Where every loose piece goes when spread on the table. With <paramref name="keepRotation"/>
        /// pieces keep their current turn (Tidy); otherwise they get a fresh random turn in 15° steps
        /// around the session's allowed axes (so the slot rotation stays reachable), chosen so the
        /// textured front faces the camera.
        /// </summary>
        /// <param name="inFront">Tidy: lay the pieces in rows on the camera's side of the stand (see
        /// <see cref="ScatterLayout.FrontArc"/>), starters in the middle of the first row; falls back
        /// to the all-round layout when there are too many to fit.</param>
        public static List<(PieceView piece, Vector3 position, Quaternion rotation)> ScatterPoses(PuzzleSession session, int seed, bool keepRotation, bool inFront = false)
        {
            var loose = new List<PieceView>();
            var starters = new List<PieceView>();
            // Pieces on the Placed layer are gliding home after a snap; leave them alone.
            foreach (var p in session.Pieces)
                if (!p.Placed && p.gameObject.layer != Layers.Placed)
                    (session.StarterIds.Contains(p.Id) ? starters : loose).Add(p);
            List<Vector2> spots = null;
            var front = new Vector2(session.ToCamera.x, session.ToCamera.z);
            if (inFront)
            {
                var all = new List<PieceView>(starters);
                all.AddRange(loose);
                var allRadii = new List<float>(all.Count);
                foreach (var p in all) allRadii.Add(FootprintRadius(p));
                spots = ScatterLayout.FrontArc(allRadii, session.StandRadius, front);
                if (spots != null) loose = all;
            }
            if (spots == null)
            {
            // Starter pieces first, in a row at the front of the table; the rest scatter around them.
            var starterRadii = new List<float>(starters.Count);
            foreach (var p in starters) starterRadii.Add(FootprintRadius(p));
            var row = ScatterLayout.FrontRow(starterRadii, session.StandRadius, front);
            var reserved = new List<(Vector2, float)>(row.Count);
            for (int i = 0; i < row.Count; i++) reserved.Add((row[i], starterRadii[i]));
            var radii = new List<float>(loose.Count);
            foreach (var p in loose) radii.Add(FootprintRadius(p));
            spots = ScatterLayout.Positions(radii, session.StandRadius, seed, reserved);
            loose.InsertRange(0, starters);
            spots.InsertRange(0, row);
            }
            var rng = new System.Random(seed * 7919 + 1);
            var result = new List<(PieceView, Vector3, Quaternion)>(loose.Count);
            for (int i = 0; i < loose.Count; i++)
            {
                var rotation = keepRotation
                    ? loose[i].transform.rotation
                    : session.ToCamera != Vector3.zero
                        ? RotationRules.FacingScatterRotation(session.Rotation, rng, loose[i].SlotRotation, loose[i].FrontNormal, session.ToCamera) * loose[i].SlotRotation
                        : RotationRules.ScatterRotation(session.Rotation, rng) * loose[i].SlotRotation;
                var (pos, rot) = RestingPose(loose[i], new Vector3(spots[i].x, 0f, spots[i].y), rotation);
                result.Add((loose[i], pos, rot));
            }
            return result;
        }

        /// <summary>
        /// Area-weighted average facing of the piece's scan surface (every submesh except the
        /// last, which is the plain card), in piece space. Triangles face the side their winding
        /// shows, which is the textured front.
        /// </summary>
        public static Vector3 FrontNormal(Mesh mesh)
        {
            var verts = mesh.vertices;
            var sum = Vector3.zero;
            int scanSubmeshes = Mathf.Max(1, mesh.subMeshCount - 1);
            for (int sm = 0; sm < scanSubmeshes; sm++)
            {
                var tris = mesh.GetTriangles(sm);
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    var a = verts[tris[t]];
                    sum += Vector3.Cross(verts[tris[t + 1]] - a, verts[tris[t + 2]] - a); // length = 2 x area
                }
            }
            return sum.sqrMagnitude > 1e-12f ? sum.normalized : Vector3.zero;
        }

        /// <summary>Pose that rests the piece on the table (y = 0) at the given spot.</summary>
        public static (Vector3 position, Quaternion rotation) RestingPose(PieceView p, Vector3 spotOnTable, Quaternion rotation)
        {
            var mesh = p.GetComponent<MeshFilter>().sharedMesh;
            float minY = float.MaxValue;
            foreach (var v in mesh.vertices) minY = Mathf.Min(minY, (rotation * v).y);
            return (new Vector3(spotOnTable.x, -minY, spotOnTable.z), rotation);
        }

        /// <summary>Horizontal radius of a piece around its pivot, whatever its spin.</summary>
        static float FootprintRadius(PieceView p)
        {
            var mesh = p.GetComponent<MeshFilter>().sharedMesh;
            float r = 0f;
            foreach (var v in mesh.vertices) r = Mathf.Max(r, new Vector2(v.x, v.z).magnitude);
            return r;
        }

        static Mesh SingleSubmesh(Mesh src)
        {
            var m = new Mesh { name = src.name + " ghost", indexFormat = src.indexFormat };
            m.SetVertices(src.vertices);
            m.SetNormals(src.normals);
            var all = new List<int>();
            for (int s = 0; s < src.subMeshCount; s++) all.AddRange(src.GetTriangles(s));
            m.SetTriangles(all, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
