using System.IO;
using ScanJigsaw.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScanJigsaw.Editor
{
    /// <summary>
    /// Renders the setup screen (Advanced closed and open) and the in-game HUD to PNGs in
    /// <see cref="CutPreview.OutDir"/>, so layouts can be checked without opening the Editor.
    /// Batch mode: -executeMethod ScanJigsaw.Editor.UiPreview.RenderUi (exits by itself).
    /// </summary>
    public static class UiPreview
    {
        public static void RenderUi()
        {
            int code = 0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                var camGo = new GameObject("UI Camera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.3f, 0.2f, 0.15f);
                var rt = new RenderTexture(1920, 1080, 24);
                cam.targetTexture = rt;

                // An inactive GameFlow: the screens only need it for their button callbacks.
                var flowGo = new GameObject("Flow");
                flowGo.SetActive(false);
                var flow = flowGo.AddComponent<GameFlow>();

                var setup = MakeCanvas(cam);
                var screen = DifficultyScreen.Build(setup.transform, flow);
                Shoot(cam, rt, "ui_setup.png");
                // Hover over Medium: its tooltip.
                var medium = (RectTransform)setup.transform.Find("Difficulty/Medium Button");
                Canvas.ForceUpdateCanvases();
                Tooltip.Show(medium, ScanJigsaw.Game.Difficulty.Describe(50, ScanJigsaw.Game.RotationLevel.Medium));
                Shoot(cam, rt, "ui_setup_hover.png");
                Tooltip.Hide();
                typeof(DifficultyScreen).GetMethod("ToggleAdvanced", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(screen, null);
                Shoot(cam, rt, "ui_setup_advanced.png");
                Object.DestroyImmediate(setup.gameObject);

                // Start screen with a saved puzzle waiting (a throwaway save file).
                var oldPath = ScanJigsaw.Game.SaveStore.PathOverride;
                ScanJigsaw.Game.SaveStore.PathOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "scanjigsaw-preview-save.json");
                ScanJigsaw.Game.SaveStore.Write(new ScanJigsaw.Game.SaveData { ScanPath = "C:/scans/marble_bust_01.glb", PieceCount = 25, ElapsedSeconds = 200f });
                var startCanvas = MakeCanvas(cam);
                int seen = PlayerPrefs.GetInt(ScanJigsaw.Game.TutorialProgress.SeenKey, -1);
                PlayerPrefs.SetInt(ScanJigsaw.Game.TutorialProgress.SeenKey, 1);
                ScanSelectScreen.Build(startCanvas.transform, flow);
                Shoot(cam, rt, "ui_start.png");
                Object.DestroyImmediate(startCanvas.gameObject);
                PlayerPrefs.DeleteKey(ScanJigsaw.Game.TutorialProgress.SeenKey);
                startCanvas = MakeCanvas(cam);
                ScanSelectScreen.Build(startCanvas.transform, flow);
                Shoot(cam, rt, "ui_tutorial_offer.png");
                if (seen >= 0) PlayerPrefs.SetInt(ScanJigsaw.Game.TutorialProgress.SeenKey, seen);
                else PlayerPrefs.DeleteKey(ScanJigsaw.Game.TutorialProgress.SeenKey);
                Object.DestroyImmediate(startCanvas.gameObject);
                ScanJigsaw.Game.SaveStore.Delete();
                ScanJigsaw.Game.SaveStore.PathOverride = oldPath;

                var settingsCanvas = MakeCanvas(cam);
                SettingsScreen.Build(settingsCanvas.transform).Open();
                Shoot(cam, rt, "ui_settings.png");
                Object.DestroyImmediate(settingsCanvas.gameObject);

                var hudCanvas = MakeCanvas(cam);
                var hud = Hud.Build(hudCanvas.transform, flow);
                Shoot(cam, rt, "ui_hud.png");
                hud.ToggleClueMenu();
                hud.Toast("Start here: the glowing pieces at the front go at the bottom", 5f);
                Shoot(cam, rt, "ui_hud_clues.png");
                hud.ToggleClueMenu();
                hud.Toast("", 0f);
                var tutorial = TutorialOverlay.Build(hudCanvas.transform, flow);
                tutorial.ShowStatic(ScanJigsaw.Game.TutorialStep.AxisSwitch);
                Shoot(cam, rt, "ui_tutorial_step.png");
                tutorial.ShowStatic(ScanJigsaw.Game.TutorialStep.Done);
                Shoot(cam, rt, "ui_tutorial_done.png");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }
            EditorApplication.Exit(code);
        }

        static Canvas MakeCanvas(Camera cam)
        {
            var c = UiFactory.CreateCanvas("Preview Canvas", 0);
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
            return c;
        }

        static void Shoot(Camera cam, RenderTexture rt, string file)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory(CutPreview.OutDir);
            File.WriteAllBytes(Path.Combine(CutPreview.OutDir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[Preview] wrote " + file);
        }
    }
}
