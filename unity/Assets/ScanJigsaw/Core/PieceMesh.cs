using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// A finished piece. Its mesh is relative to <see cref="Centroid"/> (the piece's pivot);
    /// submeshes 0..S-1 are the scan's materials and submesh S is the plain card material.
    /// </summary>
    public sealed class PieceMesh
    {
        public int Id;
        public MeshData Mesh;

        /// <summary>Where the pivot sits in model space: the slot position.</summary>
        public Vector3 Centroid;

        /// <summary>Largest distance from the pivot to a vertex.</summary>
        public float Radius;
    }

    public sealed class CutResult
    {
        public List<PieceMesh> Pieces;
        public int KnobCount;
        public float ModelSize;

        /// <summary>Milliseconds per stage, for profiling.</summary>
        public string Timings;
    }
}
