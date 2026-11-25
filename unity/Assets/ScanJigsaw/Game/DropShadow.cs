using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// A soft dark disc straight below the held piece, on whatever it would land on (table,
    /// placed pieces, or the ghost while it is shown). It widens and fades with height, so the
    /// piece's depth reads at a glance.
    /// </summary>
    public sealed class DropShadow : MonoBehaviour
    {
        public InteractionController Interaction;

        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        GameObject _disc;
        Material _material;

        /// <summary>Disc diameter for a piece of the given footprint radius at a height above the surface.</summary>
        public static float Size(float footprint, float height) => 2.2f * footprint * (1f + 1.2f * Mathf.Max(height, 0f));

        /// <summary>Disc opacity at a height above the surface.</summary>
        public static float Alpha(float height) => Mathf.Lerp(0.6f, 0.15f, Mathf.Clamp01(Mathf.Max(height, 0f) / 0.6f));

        void Awake()
        {
            var shader = Shader.Find("ScanJigsaw/BlobShadow");
            if (shader == null) { enabled = false; return; }
            _material = new Material(shader);
            _disc = new GameObject("Drop Shadow");
            _disc.transform.SetParent(transform, false);
            _disc.AddComponent<MeshFilter>().sharedMesh = Quad();
            var r = _disc.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _disc.SetActive(false);
        }

        void LateUpdate()
        {
            var held = Interaction != null ? Interaction.Held : null;
            var session = Interaction != null ? Interaction.Session : null;
            int mask = Layers.RideMask;
            if (session != null && !session.GhostVisible) mask &= ~(1 << Layers.Ghost); // no shadow floating on an invisible ghost
            if (held == null || !Physics.Raycast(held.transform.position, Vector3.down, out var hit, 5f, mask))
            {
                _disc.SetActive(false);
                return;
            }
            float footprint = Interaction.Footprint(held);
            float height = held.transform.position.y - hit.point.y;
            _disc.SetActive(true);
            _disc.transform.SetPositionAndRotation(hit.point + hit.normal * 0.002f, Quaternion.FromToRotation(Vector3.up, hit.normal));
            _disc.transform.localScale = Vector3.one * Size(footprint, height);
            _material.SetFloat(AlphaId, Alpha(height));
        }

        void OnDestroy()
        {
            if (_disc != null) Destroy(_disc.GetComponent<MeshFilter>().sharedMesh);
            if (_material != null) Destroy(_material);
        }

        /// <summary>A 1 x 1 quad lying flat (facing +Y), with UVs for the radial falloff.</summary>
        static Mesh Quad()
        {
            var m = new Mesh { name = "drop shadow" };
            m.SetVertices(new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
            m.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
