using System.Collections;
using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ScanJigsaw.Tests
{
    /// <summary>The look applied at runtime is really there in the game scene, not only in previews.</summary>
    public class SceneLookPlayTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator MainScene_HasTheSkyWoodAndLights()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(RenderSettings.skybox);
            Assert.AreEqual(SceneDressing.SkyShaderName, RenderSettings.skybox.shader.name, "dusk sky");
            Assert.AreEqual(CameraClearFlags.Skybox, Camera.main.clearFlags);
            var table = GameObject.Find("Table").GetComponent<Renderer>().material;
            Assert.IsNotNull(table.GetTexture("_BaseMap"));
            Assert.AreEqual("Wood Grain", table.GetTexture("_BaseMap").name, "wood grain on the table");

            var (sun, fills) = SceneDressing.SortLights(Object.FindObjectsByType<Light>(FindObjectsSortMode.None));
            Assert.AreEqual(sun, RenderSettings.sun, "the key light is the main light");
            foreach (var fill in fills)
            {
                Assert.AreEqual(LightShadows.None, fill.shadows, $"{fill.name} casts no shadows");
                Assert.IsNotNull(fill.GetComponent<FrontLight>(), $"{fill.name} follows the pieces' fronts");
            }
        }
    }
}
