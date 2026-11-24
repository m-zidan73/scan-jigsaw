using ScanJigsaw.FX;
using ScanJigsaw.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ScanJigsaw.Editor
{
    /// <summary>
    /// Builds Assets/ScanJigsaw/Scenes/Main.unity and the FX material assets from code, so the
    /// scene can be regenerated after changes. Run: Tools ▸ Scan Jigsaw ▸ Build Main Scene, or
    /// -executeMethod ScanJigsaw.Editor.SceneBuilder.BuildAndExit in batch mode.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/ScanJigsaw/Scenes/Main.unity";
        public const string FxPath = "Assets/ScanJigsaw/FX/FxMaterials.asset";
        const string MaterialDir = "Assets/ScanJigsaw/FX/Materials";
        const string VolumePath = "Assets/ScanJigsaw/FX/SceneVolume.asset";

        public static readonly Vector3 StandTopPosition = new(0f, 0.25f, 0f);
        public const float StandRadius = 0.7f;

        [MenuItem("Tools/Scan Jigsaw/Build Main Scene")]
        public static void Build()
        {
            var fx = EnsureFxMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera with post-processing (bloom makes the glows read on video).
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x2B, 0x1A, 0x14, 255);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 45f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.transform.position = new Vector3(0f, 1.9f, -2.6f);
            camGo.transform.LookAt(new Vector3(0f, 0.6f, 0f));
            var rig = camGo.AddComponent<CameraRig>();

            // Warm key light with soft shadows; bias tuned for thin piece walls.
            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.5f;
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var lightData = lightGo.AddComponent<UniversalAdditionalLightData>();
            lightData.usePipelineSettings = false;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.49f, 0.43f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.3f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.14f, 0.12f);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = EnsureVolumeProfile();

            // Table and stand.
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Table";
            table.layer = Layers.Table;
            table.transform.position = new Vector3(0f, -0.05f, 0f);
            table.transform.localScale = new Vector3(6f, 0.1f, 6f);
            table.GetComponent<MeshRenderer>().sharedMaterial = SolidMaterial("Table", new Color32(0x7A, 0x4A, 0x2A, 255));

            var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stand.name = "Stand";
            stand.layer = Layers.Table;
            Object.DestroyImmediate(stand.GetComponent<Collider>());
            stand.AddComponent<MeshCollider>().convex = true;
            stand.transform.position = new Vector3(0f, StandTopPosition.y * 0.5f, 0f);
            stand.transform.localScale = new Vector3(StandRadius * 2f, StandTopPosition.y * 0.5f, StandRadius * 2f);
            stand.GetComponent<MeshRenderer>().sharedMaterial = SolidMaterial("Stand", new Color32(0x4E, 0x2C, 0x1B, 255));

            var standTop = new GameObject("Stand Top").transform;
            standTop.position = StandTopPosition;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var game = new GameObject("Game");
            var interaction = game.AddComponent<InteractionController>();
            interaction.Rig = rig;
            var snap = game.AddComponent<SnapController>();
            snap.Interaction = interaction;
            snap.OutlineMaterial = fx.Outline;
            game.AddComponent<RippleDriver>();
            var flow = game.AddComponent<ScanJigsaw.UI.GameFlow>();
            flow.Interaction = interaction;
            flow.Rig = rig;
            flow.Fx = fx;
            flow.StandRadius = StandRadius;
            flow.StandTop = standTop;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneBuilder] built " + ScenePath);
        }

        public static void BuildAndExit()
        {
            Build();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static FxMaterials EnsureFxMaterials()
        {
            System.IO.Directory.CreateDirectory(MaterialDir);
            var fx = AssetDatabase.LoadAssetAtPath<FxMaterials>(FxPath);
            if (fx == null)
            {
                fx = ScriptableObject.CreateInstance<FxMaterials>();
                AssetDatabase.CreateAsset(fx, FxPath);
            }
            fx.PieceShader = Shader.Find("ScanJigsaw/Piece");
            var card = LoadOrCreateMaterial("Card", fx.PieceShader);
            card.SetColor("_BaseColor", new Color32(0xC9, 0xA2, 0x7A, 255));
            card.SetFloat("_Cull", (float)CullMode.Off);
            card.SetTexture("_BaseMap", WhiteTexture());
            fx.Card = card;
            fx.Ghost = LoadOrCreateMaterial("Ghost", Shader.Find("ScanJigsaw/Ghost"));
            fx.Outline = LoadOrCreateMaterial("Outline", Shader.Find("ScanJigsaw/Outline"));
            fx.Outline.SetFloat("_Width", 0.01f);
            EditorUtility.SetDirty(fx);
            AssetDatabase.SaveAssets();
            return fx;
        }

        static Material SolidMaterial(string name, Color color)
        {
            var m = LoadOrCreateMaterial(name, Shader.Find("ScanJigsaw/Piece"));
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", WhiteTexture());
            return m;
        }

        /// <summary>
        /// A white texture asset for plain materials. Leaving _BaseMap empty let the renderer
        /// reuse the last bound texture in batch renders.
        /// </summary>
        public static Texture2D WhiteTexture()
        {
            const string path = "Assets/ScanJigsaw/FX/White.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "White" };
            var pixels = new Color32[16];
            for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static Material LoadOrCreateMaterial(string name, Shader shader)
        {
            var path = $"{MaterialDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.65f);
            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            foreach (var c in profile.components)
                if (c != null && !AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
