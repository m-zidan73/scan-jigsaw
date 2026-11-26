using System.Collections.Generic;
using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class FrontLightTests
    {
        [Test]
        public void Direction_ShinesOntoThePiecesFronts()
        {
            var front = new Vector3(0f, 0.6f, -0.8f);
            var d = FrontLight.Direction(new List<Vector3> { front, front }, Vector3.forward);
            Assert.Less(Vector3.Angle(d, -front), 0.01f, "the light travels against the fronts, so it lands on them");
        }

        [Test]
        public void Direction_FallsBackWhenThereIsNothingToLight()
        {
            var fallback = new Vector3(0f, -0.5f, 1f).normalized;
            Assert.AreEqual(fallback, FrontLight.Direction(new List<Vector3>(), fallback));
            Assert.AreEqual(fallback, FrontLight.Direction(new List<Vector3> { Vector3.right, Vector3.left }, fallback), "fronts that cancel out");
        }

        [Test]
        public void SceneLights_KeepTheKeyLightAsTheSun_AndTheExtraAsAShadowlessFill()
        {
            var key = new GameObject("Key Light").AddComponent<Light>();
            var fill = new GameObject("Key Light (1)").AddComponent<Light>();
            key.type = fill.type = LightType.Directional;
            fill.intensity = 2f;
            key.intensity = 1.5f;
            fill.shadows = LightShadows.Soft;
            try
            {
                var (sun, fills) = SceneDressing.SortLights(new[] { fill, key });
                Assert.AreEqual(key, sun);
                CollectionAssert.AreEqual(new[] { fill }, fills);
            }
            finally
            {
                Object.DestroyImmediate(key.gameObject);
                Object.DestroyImmediate(fill.gameObject);
            }
        }
    }
}
