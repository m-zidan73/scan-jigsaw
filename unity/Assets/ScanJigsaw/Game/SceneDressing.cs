using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Look of the room around the puzzle, applied at runtime so the saved scene needs no
    /// rebuild: a warm dusk gradient sky (its sun glow follows the key light) and generated wood
    /// grain on the table and the stand.
    /// </summary>
    public static class SceneDressing
    {
        public const string SkyShaderName = "ScanJigsaw/GradientSky";
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int SunDir = Shader.PropertyToID("_SunDir");

        static Material _sky;
        static Texture2D _wood;

        /// <summary>Sets the sky on <paramref name="cam"/> and wood grain on the table and stand (any may be null).</summary>
        public static void Apply(Camera cam, Light sun, Renderer table, Renderer stand)
        {
            var shader = Shader.Find(SkyShaderName);
            if (shader != null)
            {
                if (_sky == null) _sky = new Material(shader) { name = "Dusk Sky" };
                if (sun != null) _sky.SetVector(SunDir, -sun.transform.forward);
                RenderSettings.skybox = _sky;
                if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
            }
            if (_wood == null) _wood = WoodGrain.Generate(512, 3);
            // Material instances, so the saved material assets stay untouched.
            if (table != null) Wood(Instance(table), new Vector2(4f, 4f), Color.white);
            if (stand != null) Wood(Instance(stand), new Vector2(2f, 1f), new Color(0.78f, 0.64f, 0.56f));
        }

        static Material Instance(Renderer r) => Application.isPlaying ? r.material : (r.sharedMaterial = new Material(r.sharedMaterial));

        static void Wood(Material m, Vector2 tiling, Color tint)
        {
            m.SetTexture(BaseMap, _wood);
            m.SetTextureScale(BaseMap, tiling);
            m.SetColor(BaseColor, tint);
        }

        /// <summary>Finds the key light, table and stand in the open scene and applies the look.</summary>
        public static void ApplyToScene(Camera cam)
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            var table = GameObject.Find("Table");
            var stand = GameObject.Find("Stand");
            Apply(cam, sun, table != null ? table.GetComponent<Renderer>() : null, stand != null ? stand.GetComponent<Renderer>() : null);
        }
    }
}
