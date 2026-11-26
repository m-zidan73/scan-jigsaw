using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>What <see cref="FloorFinder"/> found: whether the scan stands on scanned ground, and which pieces make it up.</summary>
    public sealed class FloorInfo
    {
        public bool HasFloor;
        /// <summary>Pieces that are mostly ground.</summary>
        public List<int> FloorPieceIds = new();
        /// <summary>Ground pieces on the floor's outer edge: where the scanned ground ends.</summary>
        public List<int> RimPieceIds = new();
    }

    /// <summary>
    /// Finds scanned ground under the object: up-facing, nearly level scan surface at the very
    /// bottom of the model (the soil, paving or plinth top a phone scan picks up around its
    /// subject). A scan has a floor when that ground covers a good share of the model's
    /// footprint. Its rim is the ground pieces on the scan's open border, or, for ground with
    /// no open border, the outer half of the ground pieces.
    /// </summary>
    public static class FloorFinder
    {
        /// <summary>Minimum upward tilt of a ground triangle (cos of about 25°).</summary>
        public const float MinUp = 0.9f;
        /// <summary>Ground lies within this share of the model size above the lowest point.</summary>
        public const float Band = 0.1f;
        /// <summary>A piece is ground when at least this share of its scan surface is ground.</summary>
        public const float PieceShare = 0.5f;
        /// <summary>The scan has a floor when ground covers at least this share of its footprint (bounding box, top view)...</summary>
        public const float FootprintShare = 0.15f;
        /// <summary>...and at least this many pieces are ground.</summary>
        public const int MinPieces = 3;

        public static FloorInfo Find(CutResult cut)
        {
            var info = new FloorInfo();
            if (cut?.Pieces == null || cut.Pieces.Count == 0) return info;
            float size = Mathf.Max(cut.ModelSize, 1e-3f);

            // Lowest point and top-view footprint of the scan surface.
            float minY = float.MaxValue;
            var lo = new Vector2(float.MaxValue, float.MaxValue);
            var hi = new Vector2(float.MinValue, float.MinValue);
            foreach (var piece in cut.Pieces)
                foreach (var v in piece.Mesh.Positions)
                {
                    var w = piece.Centroid + v;
                    minY = Mathf.Min(minY, w.y);
                    lo = Vector2.Min(lo, new Vector2(w.x, w.z));
                    hi = Vector2.Max(hi, new Vector2(w.x, w.z));
                }
            float footprint = Mathf.Max((hi.x - lo.x) * (hi.y - lo.y), 1e-6f);
            float top = minY + Band * size;

            float groundTotal = 0f;
            var groundCentre = Vector2.zero;
            foreach (var piece in cut.Pieces)
            {
                var m = piece.Mesh;
                int card = m.SubmeshCount - 1;
                float scan = 0f, ground = 0f;
                for (int t = 0; t < m.TriangleCount; t++)
                {
                    if (m.SubmeshCount > 1 && t < m.TriangleSubmesh.Count && m.TriangleSubmesh[t] == card) continue;
                    var a = m.Positions[m.Triangles[t * 3]];
                    var b = m.Positions[m.Triangles[t * 3 + 1]];
                    var c = m.Positions[m.Triangles[t * 3 + 2]];
                    var n = Vector3.Cross(b - a, c - a); // faces the textured side
                    float area = n.magnitude * 0.5f;
                    if (area <= 0f) continue;
                    scan += area;
                    float centreY = piece.Centroid.y + (a.y + b.y + c.y) / 3f;
                    if (n.y / (2f * area) >= MinUp && centreY <= top) ground += area;
                }
                if (scan > 0f && ground / scan >= PieceShare)
                {
                    info.FloorPieceIds.Add(piece.Id);
                    groundTotal += ground;
                    groundCentre += new Vector2(piece.Centroid.x, piece.Centroid.z) * ground;
                }
            }
            info.HasFloor = info.FloorPieceIds.Count >= MinPieces && groundTotal >= FootprintShare * footprint;
            if (!info.HasFloor)
            {
                info.FloorPieceIds.Clear();
                return info;
            }

            var open = EdgeFinder.EdgePieces(cut);
            foreach (int id in info.FloorPieceIds)
                if (open.Contains(id)) info.RimPieceIds.Add(id);
            if (info.RimPieceIds.Count == 0)
            {
                // Closed ground (a plinth top meeting its sides): the outer half by distance from its centre.
                groundCentre /= groundTotal;
                var byDistance = new List<(float d, int id)>();
                foreach (var piece in cut.Pieces)
                    if (info.FloorPieceIds.Contains(piece.Id))
                        byDistance.Add(((new Vector2(piece.Centroid.x, piece.Centroid.z) - groundCentre).sqrMagnitude, piece.Id));
                byDistance.Sort((x, y) => y.d.CompareTo(x.d));
                for (int i = 0; i < Mathf.Max(1, byDistance.Count / 2); i++) info.RimPieceIds.Add(byDistance[i].id);
                info.RimPieceIds.Sort();
            }
            return info;
        }
    }
}
