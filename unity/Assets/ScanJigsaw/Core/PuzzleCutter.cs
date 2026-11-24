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
            var rng = new System.Random(s.Seed);
            var noise = new NoiseField(s.Seed, s.NoiseFrequency);
            var seeds = SeedPicker.Pick(graph, mesh, weld, s.PieceCount, rng);
            Mark("seeds");
            progress?.Report(0.3f);

            var labels = RegionGrower.Grow(graph, seeds, noise, s.NoiseAmplitude, out var dist);
            Mark("grow");
            var knobs = KnobPlanner.Plan(graph, labels, s, rng);
            Mark("knobs");
            var field = new LabelField(graph, labels, dist, knobs, noise, s.NoiseAmplitude, s.PieceCount);
            Mark("field");
            progress?.Report(0.5f);

            var patches = SurfaceSplitter.Split(mesh, weld, field, s.PieceCount);
            Mark("split");
            patches = FragmentMerger.Merge(patches, s.MinFragmentFraction);
            Mark("merge");
            progress?.Report(0.8f);

            var bounds = MeshOps.Bounds(mesh);
            float modelSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var pieces = new List<PieceMesh>(patches.Count);
            for (int i = 0; i < patches.Count; i++)
            {
                var (_, patchRadius) = Thickener.CentroidAndRadius(patches[i].Mesh, 0);
                float thickness = Mathf.Min(s.ThicknessFraction * modelSize, CutSettings.MaxThicknessOfRadius * patchRadius);
                pieces.Add(Thickener.Build(patches[i], i, mesh.SubmeshCount, thickness, s.SeamWidth));
            }
            Mark("thicken");
            progress?.Report(1f);
            return new CutResult { Pieces = pieces, KnobCount = knobs.Count, ModelSize = modelSize, Timings = timings.ToString() };
        }
    }
}
