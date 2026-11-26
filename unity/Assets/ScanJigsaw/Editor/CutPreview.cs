using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using ScanJigsaw.Core;
using ScanJigsaw.Import;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace ScanJigsaw.Editor
{
    /// <summary>
    /// Batch-mode helpers that render PNG previews into .preview/ (next to unity/; Unity wipes Temp on exit), for checking the
    /// cutter and scene by eye without opening the Editor. Run with Unity.exe -batchmode
    /// -executeMethod ScanJigsaw.Editor.CutPreview.RenderPreview (without -quit; it exits itself).
    /// </summary>
    public static class CutPreview
    {
        public static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".preview"));

        public static void RenderPreview() => RunAsync(RenderPreviewAsync);

        /// <summary>Runs an async job on the Editor update loop, then exits batch mode with its result.</summary>
        public static void RunAsync(Func<Task> job)
        {
            Directory.CreateDirectory(OutDir);
            var task = job();
            void Poll()
            {
                if (!task.IsCompleted) return;
                EditorApplication.update -= Poll;
                if (task.IsFaulted) Debug.LogError("[Preview] FAILED: " + task.Exception.GetBaseException());
                else Debug.Log("[Preview] done");
                if (Application.isBatchMode) EditorApplication.Exit(task.IsFaulted ? 1 : 0);
            }
            EditorApplication.update += Poll;
        }

        static async Task RenderPreviewAsync()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var path in ScanLibrary.ListSamples())
            {
                var model = await ScanLoader.LoadAsync(path, lit);
                foreach (int count in new[] { 25, 50 })
                {
                    var sw = Stopwatch.StartNew();
                    var cut = PuzzleCutter.Cut(model.Mesh, new CutSettings { PieceCount = count, Seed = 1 }, null);
                    Debug.Log($"[Preview] {model.Name}: {model.Mesh.TriangleCount} tris, {count} pieces in {sw.ElapsedMilliseconds} ms, {cut.KnobCount} knobs | {cut.Timings}");
                    Debug.Log($"[Preview] {model.Name}: sharp border turns (>60°) {SharpTurns(cut, model.Mesh.SubmeshCount):P1}");
                    Shoot(cut, model.Materials, lit, $"{model.Name}_{count}");
                }
            }
        }

        /// <summary>Share of top-edge vertices where the border turns sharply (zigzag check).</summary>
        static float SharpTurns(CutResult cut, int scanSubmeshes)
        {
            int sharp = 0, total = 0;
            foreach (var p in cut.Pieces)
            {
                var scanTris = new List<int>();
                for (int t = 0; t < p.Mesh.TriangleCount; t++) if (p.Mesh.TriangleSubmesh[t] < scanSubmeshes) scanTris.Add(t);
                var next = new Dictionary<Vector3, List<Vector3>>();
                foreach (var e in FragmentMerger.BoundaryEdges(p.Mesh, scanTris))
                {
                    if (!next.TryGetValue(e.A, out var la)) next[e.A] = la = new List<Vector3>();
                    if (!next.TryGetValue(e.B, out var lb)) next[e.B] = lb = new List<Vector3>();
                    la.Add(e.B); lb.Add(e.A);
                }
                foreach (var kv in next)
                {
                    if (kv.Value.Count != 2) continue;
                    total++;
                    if (Vector3.Angle(kv.Key - kv.Value[0], kv.Value[1] - kv.Key) > 60f) sharp++;
                }
            }
            return total > 0 ? (float)sharp / total : 0f;
        }

        static void Shoot(CutResult cut, Material[] scanMaterials, Shader lit, string prefix)
        {
            var card = new Material(lit);
            card.SetColor("_BaseColor", new Color32(0xC9, 0xA2, 0x7A, 255));
            card.SetFloat("_Cull", 0f); // walls are seen from both sides
            var root = new GameObject("preview");
            var objects = BuildPieces(cut, scanMaterials, card, root.transform);
            var stage = PreviewStage.Create();
            try
            {
                var center = new Vector3(0f, 0.5f, 0f);
                for (int i = 0; i < objects.Count; i++) objects[i].transform.localPosition = cut.Pieces[i].Centroid;
                stage.Shoot(center, 1.9f, 20f, 25f, prefix + "_assembled.png");

                for (int i = 0; i < objects.Count; i++)
                    objects[i].transform.localPosition = center + (cut.Pieces[i].Centroid - center) * 1.35f;
                stage.Shoot(center, 2.4f, 20f, 25f, prefix + "_exploded.png");

                // The biggest piece alone, to see its knobs, walls and chamfer.
                int big = 0;
                for (int i = 1; i < cut.Pieces.Count; i++) if (cut.Pieces[i].Radius > cut.Pieces[big].Radius) big = i;
                for (int i = 0; i < objects.Count; i++) objects[i].SetActive(i == big);
                objects[big].transform.localPosition = center;
                var outward = cut.Pieces[big].Centroid - center;
                outward.y = 0f;
                float yaw = outward.sqrMagnitude > 1e-6f ? Mathf.Atan2(-outward.x, -outward.z) * Mathf.Rad2Deg : 0f;
                stage.Shoot(center, cut.Pieces[big].Radius * 3.2f, 30f, yaw + 25f, prefix + "_single.png");
            }
            finally
            {
                stage.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Opens Main.unity, builds a 25-piece puzzle and renders the scene camera's view.</summary>
        public static void RenderScene() => RunAsync(RenderSceneAsync);

        static async Task RenderSceneAsync()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            var fx = SceneBuilder.EnsureFxMaterials();
            var model = await ScanLoader.LoadAsync(ScanLibrary.ListSamples()[1], fx.PieceShader);
            var cut = PuzzleCutter.Cut(model.Mesh, new CutSettings { PieceCount = 25, Seed = 1 }, null);
            ScanJigsaw.Game.SceneDressing.ApplyToScene(Camera.main); // sky and wood grain, as at runtime
            var standTop = GameObject.Find("Stand Top").transform;
            var session = ScanJigsaw.Game.PuzzleBuilder.Build(model, cut, null, standTop, SceneBuilder.StandRadius, fx, 1);
            for (int i = 0; i < session.Clues.Length; i++)
                File.WriteAllBytes(Path.Combine(OutDir, $"clue_{i}.png"), session.Clues[i].EncodeToPNG());
            var cam = Camera.main;
            ShootCamera(cam, "scene_overview.png");
            for (int i = 0; i < 10; i++) session.MarkPlaced(session.Pieces[i], session.Pieces[i].SlotPosition);
            cam.transform.position = new Vector3(0.9f, 1.3f, -1.3f);
            cam.transform.LookAt(new Vector3(0f, 0.75f, 0f));
            ShootCamera(cam, "scene_partial.png");
        }

        /// <summary>Renders the snap sequence: near, very close, then the ripple at three moments.</summary>
        public static void RenderSnapFrames() => RunAsync(RenderSnapFramesAsync);

        static async Task RenderSnapFramesAsync()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            var fx = SceneBuilder.EnsureFxMaterials();
            var model = await ScanLoader.LoadAsync(ScanLibrary.ListSamples()[1], fx.PieceShader);
            var cut = PuzzleCutter.Cut(model.Mesh, new CutSettings { PieceCount = 25, Seed = 1 }, null);
            var standTop = GameObject.Find("Stand Top").transform;
            var session = ScanJigsaw.Game.PuzzleBuilder.Build(model, cut, null, standTop, SceneBuilder.StandRadius, fx, 1);
            for (int i = 0; i < 12; i++) session.MarkPlaced(session.Pieces[i], session.Pieces[i].SlotPosition);
            var p = session.Pieces[12];
            var outward = (p.SlotPosition - session.ModelBounds.center);
            outward.y = 0f;
            outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector3.back;

            var cam = Camera.main;
            cam.transform.position = p.SlotPosition + outward * 0.9f + Vector3.up * 0.35f;
            cam.transform.LookAt(p.SlotPosition);

            p.transform.SetPositionAndRotation(p.SlotPosition + outward * p.Radius * 1.1f, Quaternion.Euler(0f, 20f, 0f));
            ScanJigsaw.Game.SlotHighlighter.Set(p, ScanJigsaw.Game.SnapLevel.Near);
            ShootCamera(cam, "snap_1_near.png");

            p.transform.SetPositionAndRotation(p.SlotPosition + outward * p.Radius * 0.4f, Quaternion.Euler(0f, 8f, 0f));
            ScanJigsaw.Game.SlotHighlighter.Set(p, ScanJigsaw.Game.SnapLevel.VeryClose);
            ShootCamera(cam, "snap_2_veryclose.png");

            ScanJigsaw.Game.SlotHighlighter.Set(p, ScanJigsaw.Game.SnapLevel.None);
            session.MarkPlaced(p, p.SlotPosition);
            var outline = new GameObject("Outline");
            outline.transform.SetParent(p.transform, false);
            outline.AddComponent<MeshFilter>().sharedMesh = p.GetComponent<MeshFilter>().sharedMesh;
            outline.AddComponent<MeshRenderer>().sharedMaterial = fx.Outline;
            float[] ages = { 0.1f, 0.3f, 0.6f };
            for (int i = 0; i < ages.Length; i++)
            {
                ScanJigsaw.FX.RippleDriver.SetFrozen(p.SlotPosition, ages[i]);
                fx.Outline.SetFloat("_Fade", 1f - ages[i] / 0.6f * 0.8f);
                ShootCamera(cam, $"snap_{3 + i}_ripple_{ages[i]:0.0}s.png");
            }
            fx.Outline.SetFloat("_Fade", 1f);
        }

        public static void ShootCamera(Camera cam, string file, int width = 1280, int height = 720)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render(); // warm-up: the first batch-mode frame can bind stale material data
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = prevTarget;
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("[Preview] wrote " + file);
        }

        public static List<GameObject> BuildPieces(CutResult cut, Material[] scanMaterials, Material card, Transform parent)
        {
            var list = new List<GameObject>();
            var mats = new Material[scanMaterials.Length + 1];
            scanMaterials.CopyTo(mats, 0);
            mats[mats.Length - 1] = card;
            foreach (var p in cut.Pieces)
            {
                var go = new GameObject("piece " + p.Id);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh.ToMesh("piece " + p.Id);
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                list.Add(go);
            }
            return list;
        }
    }

    /// <summary>A temporary camera and light that render the scene to PNG files.</summary>
    public sealed class PreviewStage : IDisposable
    {
        GameObject _cam, _light;
        RenderTexture _rt;
        public Camera Camera { get; private set; }

        public static PreviewStage Create(int width = 1280, int height = 960)
        {
            var s = new PreviewStage();
            s._cam = new GameObject("preview cam");
            s.Camera = s._cam.AddComponent<Camera>();
            s.Camera.clearFlags = CameraClearFlags.SolidColor;
            s.Camera.backgroundColor = new Color32(0x2B, 0x1A, 0x14, 255);
            s.Camera.fieldOfView = 40f;
            s.Camera.nearClipPlane = 0.01f;
            s._rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            s.Camera.targetTexture = s._rt;
            s._light = new GameObject("preview light");
            var l = s._light.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.95f, 0.88f);
            l.shadows = LightShadows.Soft;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.6f;
            s._light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.4f, 0.38f);
            return s;
        }

        public void Shoot(Vector3 target, float distance, float pitch, float yaw, string file)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Camera.transform.SetPositionAndRotation(target - rot * Vector3.forward * distance, rot);
            Camera.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(_rt.width, _rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, _rt.width, _rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var path = Path.Combine(CutPreview.OutDir, file);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[Preview] wrote " + path);
        }

        public void Dispose()
        {
            Camera.targetTexture = null;
            Object.DestroyImmediate(_rt);
            Object.DestroyImmediate(_cam);
            Object.DestroyImmediate(_light);
        }
    }
}
