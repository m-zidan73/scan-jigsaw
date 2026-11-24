using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Decides which piece every point of the surface belongs to. A point first takes its
    /// region from the noisy geodesic growth, then any knob that contains it can hand it to
    /// the knob's owner. Along an edge whose ends end up in different pieces, the region
    /// border is placed where the two geodesic distances meet, and knob borders are found by
    /// bisection, so cuts follow the knob shapes instead of the triangle edges.
    /// </summary>
    public sealed class LabelField
    {
        const int BisectionSteps = 10;
        const float MinT = 0.02f, MaxT = 0.98f;

        readonly MeshGraph _g;
        readonly int[] _base;
        readonly float[] _dist;
        readonly NoiseField _noise;
        readonly float _amplitude;
        readonly List<Knob>[] _knobsByLabel;
        readonly int[] _final;

        public LabelField(MeshGraph g, int[] baseLabels, float[] distances, List<Knob> knobs, NoiseField noise, float amplitude, int labelCount, int[] seeds = null)
        {
            _g = g;
            _base = baseLabels;
            _dist = distances;
            _noise = noise;
            _amplitude = amplitude;
            _knobsByLabel = new List<Knob>[labelCount];
            for (int i = 0; i < labelCount; i++) _knobsByLabel[i] = new List<Knob>();
            foreach (var k in knobs)
            {
                _knobsByLabel[k.Owner].Add(k);
                _knobsByLabel[k.Other].Add(k);
            }
            _final = new int[g.VertexCount];
            for (int v = 0; v < g.VertexCount; v++) _final[v] = Override(_base[v], g.Positions[v]);
            // A region always keeps its own seed, so no knob can take a whole piece away.
            if (seeds != null) foreach (int s in seeds) _final[s] = _base[s];
        }

        public int FinalLabel(int welded) => _final[welded];

        public Vector3 Position(int welded) => _g.Positions[welded];

        /// <summary>
        /// The cut point on the welded edge (a, b), and its parameter measured from a.
        /// The position is always computed in the same direction, so both neighbours get
        /// bit-identical border vertices.
        /// </summary>
        public (Vector3 position, float tFromA) Cut(int a, int b)
        {
            int lo = a < b ? a : b, hi = a < b ? b : a;
            var pLo = _g.Positions[lo];
            var pHi = _g.Positions[hi];
            int bLo = _base[lo], bHi = _base[hi];

            float tGeo = 0.5f;
            if (bLo != bHi)
            {
                float w = RegionGrower.EdgeWeight(pLo, pHi, _noise, _amplitude);
                tGeo = w > 0f ? Mathf.Clamp01((_dist[hi] + w - _dist[lo]) / (2f * w)) : 0.5f;
            }

            int target = _final[lo];
            float t = 0.5f;
            if (_final[hi] != target)
            {
                float x0 = 0f, x1 = 1f;
                for (int i = 0; i < BisectionSteps; i++)
                {
                    float m = (x0 + x1) * 0.5f;
                    int label = Override(m < tGeo ? bLo : bHi, Vector3.LerpUnclamped(pLo, pHi, m));
                    if (label == target) x0 = m; else x1 = m;
                }
                t = (x0 + x1) * 0.5f;
            }
            t = Mathf.Clamp(t, MinT, MaxT);
            var position = Vector3.LerpUnclamped(pLo, pHi, t);
            return (position, a == lo ? t : 1f - t);
        }

        int Override(int baseLabel, Vector3 p)
        {
            foreach (var k in _knobsByLabel[baseLabel])
                if (k.Contains(p)) return k.Owner;
            return baseLabel;
        }
    }
}
