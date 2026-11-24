using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// The whole cutter: subdivide if needed, grow noisy regions from spread seeds, add knobs,
    /// cut exactly, merge detached bits, and thicken every patch into a piece.
    /// Pure and thread-safe; it touches no Unity objects.
    /// </summary>
    public static class PuzzleCutter
    {
        public static CutResult Cut(MeshData normalizedMesh, CutSettings s, IProgress<float> progress)
        {
            var clock = Stopwatch.StartNew();
            var timings = new StringBuilder();
            void Mark(string stage)
            {
                timings.Append(stage).Append(' ').Append(clock.ElapsedMilliseconds).Append("ms; ");
                clock.Restart();
            }

            var mesh = normalizedMesh;
            while (mesh.TriangleCount < s.PieceCount * CutSettings.MinTrianglesPerPiece
                   && mesh.TriangleCount * 4 <= CutSettings.MaxSubdividedTriangles)
                mesh = MeshOps.Subdivide(mesh);
            MeshOps.RecalculateNormalsIfMissing(mesh);
            Mark("subdivide(" + mesh.TriangleCount + ")");
            progress?.Report(0.1f);

            var weld = MeshOps.Weld(mesh, 1e-5f);
            var graph = new MeshGraph(mesh, weld);
            Mark("weld+graph");
            var bounds = MeshOps.Bounds(mesh);
            float modelSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);

            // A rare layout can leave a piece empty or a speck (thin parts of a scan); then the
            // whole layout is retried with another seed, so the player always gets N real pieces.
            List<Patch> patches = null;
            int knobCount = 0;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                int seed = s.Seed + attempt * 7919;
                var rng = new System.Random(seed);
                var noise = new NoiseField(seed, s.NoiseFrequency);
                var seeds = SeedPicker.Pick(graph, mesh, weld, s.PieceCount, rng);
                progress?.Report(0.3f);
                var labels = RegionGrower.Grow(graph, seeds, noise, s.NoiseAmplitude, out var dist);
                var knobs = KnobPlanner.Plan(graph, labels, s, rng);
                var field = new LabelField(graph, labels, dist, knobs, noise, s.NoiseAmplitude, s.PieceCount, seeds);
                progress?.Report(0.5f);
                patches = SurfaceSplitter.Split(mesh, weld, field, s.PieceCount);
                patches = FragmentMerger.Merge(patches, s.MinFragmentFraction);
                knobCount = knobs.Count;
                Mark("layout#" + attempt);
                if (AllUsable(patches, modelSize)) break;
            }
            progress?.Report(0.8f);

            var pieces = new List<PieceMesh>(patches.Count);
            for (int i = 0; i < patches.Count; i++)
            {
                var (_, patchRadius) = Thickener.CentroidAndRadius(patches[i].Mesh, 0);
                float thickness = Mathf.Min(s.ThicknessFraction * modelSize, CutSettings.MaxThicknessOfRadius * patchRadius);
                pieces.Add(Thickener.Build(patches[i], i, mesh.SubmeshCount, thickness, s.SeamWidth));
            }
            Mark("thicken");
            progress?.Report(1f);
            return new CutResult { Pieces = pieces, KnobCount = knobCount, ModelSize = modelSize, Timings = timings.ToString() };
        }

        public const int MaxAttempts = 6;

        /// <summary>Smallest piece allowed, as a fraction of the model size (radius).</summary>
        public const float MinPieceRadiusFraction = 0.01f;

        static bool AllUsable(List<Patch> patches, float modelSize)
        {
            foreach (var p in patches)
            {
                if (p.Mesh.TriangleCount == 0) return false;
                var (_, radius) = Thickener.CentroidAndRadius(p.Mesh, 0);
                if (radius < MinPieceRadiusFraction * modelSize) return false;
            }
            return true;
        }
    }
}
