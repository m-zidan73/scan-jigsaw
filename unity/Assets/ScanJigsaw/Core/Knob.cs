using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// One jigsaw knob: a round head on a narrower neck, drawn in the surface's tangent plane
    /// at a border. Points inside belong to <see cref="Owner"/>, which pushes into <see cref="Other"/>.
    /// </summary>
    public readonly struct Knob
    {
        public readonly int Owner, Other;
        public readonly Vector3 Center, Normal, Along, Across;
        public readonly float NeckHalfWidth, HeadRadius, HeadOffset, DepthLimit;

        public Knob(int owner, int other, Vector3 center, Vector3 normal, Vector3 along, Vector3 across,
            float neckHalfWidth, float headRadius, float headOffset, float depthLimit)
        {
            Owner = owner; Other = other;
            Center = center; Normal = normal; Along = along; Across = across;
            NeckHalfWidth = neckHalfWidth; HeadRadius = headRadius; HeadOffset = headOffset; DepthLimit = depthLimit;
        }

        public bool Contains(Vector3 p)
        {
            var v = p - Center;
            float h = Vector3.Dot(v, Normal);
            if (h > DepthLimit || h < -DepthLimit) return false;
            float u = Vector3.Dot(v, Along);
            float w = Vector3.Dot(v, Across);
            float dw = w - HeadOffset;
            if (u * u + dw * dw < HeadRadius * HeadRadius) return true;
            // The neck also reaches back into the owner's side, so the knob stays attached
            // even where the real border sits a little behind the knob's centre.
            return u < NeckHalfWidth && u > -NeckHalfWidth && w >= -HeadOffset && w <= HeadOffset;
        }
    }
}
