using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Exact-position equality with a well-mixed hash. Vector3's own GetHashCode collides
    /// heavily on dense meshes, which made position dictionaries the cutter's bottleneck.
    /// </summary>
    public sealed class PositionComparer : IEqualityComparer<Vector3>
    {
        public static readonly PositionComparer Instance = new();

        public bool Equals(Vector3 a, Vector3 b) => a.x == b.x && a.y == b.y && a.z == b.z;

        public int GetHashCode(Vector3 v) => (int)Hash(v);

        internal static unsafe ulong Hash(Vector3 v)
        {
            // Bit patterns of the floats; +0 and -0 are folded together.
            uint x = v.x == 0f ? 0u : *(uint*)&v.x;
            uint y = v.y == 0f ? 0u : *(uint*)&v.y;
            uint z = v.z == 0f ? 0u : *(uint*)&v.z;
            ulong h = x * 0x9E3779B97F4A7C15UL;
            h ^= (y + 0x632BE59BD9B4E019UL + (h << 6) + (h >> 2)) * 0xC2B2AE3D27D4EB4FUL;
            h ^= (z + 0x165667B19E3779F9UL + (h << 6) + (h >> 2)) * 0x9E3779B97F4A7C15UL;
            h ^= h >> 31;
            return h;
        }
    }

    /// <summary>
    /// Hash for edge keys packed as (a &lt;&lt; 32) | b. long.GetHashCode is a ^ b, and nearby
    /// vertex ids make that collide almost always; this mixes the bits properly.
    /// </summary>
    public sealed class EdgeIdComparer : IEqualityComparer<long>
    {
        public static readonly EdgeIdComparer Instance = new();

        public bool Equals(long a, long b) => a == b;

        public int GetHashCode(long key)
        {
            ulong h = (ulong)key;
            h ^= h >> 33; h *= 0xFF51AFD7ED558CCDUL;
            h ^= h >> 33; h *= 0xC4CEB9FE1A85EC53UL;
            h ^= h >> 33;
            return (int)h;
        }
    }

    /// <summary>An undirected edge between two exact positions, usable as a dictionary key.</summary>
    public readonly struct EdgeKey : System.IEquatable<EdgeKey>
    {
        public readonly Vector3 A, B;

        public EdgeKey(Vector3 a, Vector3 b)
        {
            bool less = a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z)));
            A = less ? a : b;
            B = less ? b : a;
        }

        public float Length => (A - B).magnitude;

        public bool Equals(EdgeKey o) => PositionComparer.Instance.Equals(A, o.A) && PositionComparer.Instance.Equals(B, o.B);
        public override bool Equals(object obj) => obj is EdgeKey o && Equals(o);
        public override int GetHashCode() => (int)(PositionComparer.Hash(A) * 31UL ^ PositionComparer.Hash(B));
    }
}
