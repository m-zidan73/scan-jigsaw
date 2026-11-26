using System.Collections;
using UnityEngine;

namespace ScanJigsaw.FX
{
    /// <summary>Per-renderer shader values (glow, placed flag) and the snap outline flash.</summary>
    public static class GlowDriver
    {
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int PlacedId = Shader.PropertyToID("_Placed");
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static MaterialPropertyBlock _block;

        static MaterialPropertyBlock Block => _block ??= new MaterialPropertyBlock();

        public static void SetGlow(Renderer r, float glow)
        {
            if (r == null) return;
            r.GetPropertyBlock(Block);
            Block.SetFloat(GlowId, glow);
            r.SetPropertyBlock(Block);
        }

        public static void SetPlaced(Renderer r, bool placed)
        {
            if (r == null) return;
            r.GetPropertyBlock(Block);
            Block.SetFloat(PlacedId, placed ? 1f : 0f);
            r.SetPropertyBlock(Block);
        }

        /// <summary>Shows a glowing outline around the renderer's mesh that fades out over <paramref name="seconds"/>.</summary>
        public static void FlashOutline(MonoBehaviour host, Renderer r, Material outline, float seconds) =>
            FlashOutline(host, r, outline, seconds, 1f);

        /// <summary>Same flash, brighter by <paramref name="strength"/> (1 = normal; used by snap combos).</summary>
        public static void FlashOutline(MonoBehaviour host, Renderer r, Material outline, float seconds, float strength)
        {
            if (host == null || r == null || outline == null) return;
            host.StartCoroutine(Flash(r, outline, seconds, strength));
        }

        static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

        static IEnumerator Flash(Renderer r, Material outline, float seconds, float strength)
        {
            var filter = r.GetComponent<MeshFilter>();
            if (filter == null) yield break;
            var go = new GameObject("Outline");
            go.transform.SetParent(r.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = outline;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            if (outline.HasProperty(OutlineColorId)) block.SetColor(OutlineColorId, outline.GetColor(OutlineColorId) * strength);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                // Quick rise, slow fade. The piece's own rim glow pulses with the hull, so the
                // flash still reads where neighbouring pieces hide the outline.
                float k = t / seconds;
                float fade = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                block.SetFloat(FadeId, fade);
                mr.SetPropertyBlock(block);
                SetGlow(r, 2.5f * strength * fade);
                yield return null;
            }
            SetGlow(r, 0f);
            Object.Destroy(go);
        }
    }
}
