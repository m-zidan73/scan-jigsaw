using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Smooth 3D value noise in [-1, 1]. Pure managed code, so it is safe on worker threads
    /// (Mathf.PerlinNoise is 2D and goes through native code).
    /// </summary>
    public sealed class NoiseField
    {
        readonly uint _seed;
        readonly float _frequency;

        public NoiseField(int seed, float frequency)
        {
            _seed = (uint)seed * 0x9E3779B9u + 0x85EBCA6Bu;
            _frequency = frequency;
        }

        public float Sample(Vector3 p)
        {
            float x = p.x * _frequency, y = p.y * _frequency, z = p.z * _frequency;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = Fade(x - ix), fy = Fade(y - iy), fz = Fade(z - iz);
            float c000 = Hash(ix, iy, iz), c100 = Hash(ix + 1, iy, iz);
            float c010 = Hash(ix, iy + 1, iz), c110 = Hash(ix + 1, iy + 1, iz);
            float c001 = Hash(ix, iy, iz + 1), c101 = Hash(ix + 1, iy, iz + 1);
            float c011 = Hash(ix, iy + 1, iz + 1), c111 = Hash(ix + 1, iy + 1, iz + 1);
            float x00 = Lerp(c000, c100, fx), x10 = Lerp(c010, c110, fx);
            float x01 = Lerp(c001, c101, fx), x11 = Lerp(c011, c111, fx);
            return Lerp(Lerp(x00, x10, fy), Lerp(x01, x11, fy), fz);
        }

        static float Fade(float t) => t * t * (3f - 2f * t);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = _seed;
                h ^= (uint)x * 0x27D4EB2Du; h = (h << 13) | (h >> 19); h *= 0x165667B1u;
                h ^= (uint)y * 0x9E3779B1u; h = (h << 13) | (h >> 19); h *= 0x165667B1u;
                h ^= (uint)z * 0x85EBCA77u; h = (h << 13) | (h >> 19); h *= 0x165667B1u;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
            }
        }
    }
}
