using NUnit.Framework;
using ScanJigsaw.Game;
using ScanJigsaw.UI;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class SetupAndClueZoomTests
    {
        [Test]
        public void Presets_AreEasyMediumHard_WithTheirPiecesAndAxes()
        {
            Assert.AreEqual(3, Difficulty.Presets.Length);
            Assert.AreEqual(("Easy", 25, RotationLevel.Easy), (Difficulty.Presets[0].Name, Difficulty.Presets[0].Pieces, Difficulty.Presets[0].Axes));
            Assert.AreEqual(("Medium", 50, RotationLevel.Medium), (Difficulty.Presets[1].Name, Difficulty.Presets[1].Pieces, Difficulty.Presets[1].Axes));
            Assert.AreEqual(("Hard", 100, RotationLevel.Hard), (Difficulty.Presets[2].Name, Difficulty.Presets[2].Pieces, Difficulty.Presets[2].Axes));
        }

        [Test]
        public void Match_FindsThePreset_OrMinusOneForCustom()
        {
            Assert.AreEqual(1, Difficulty.Match(50, RotationLevel.Medium));
            Assert.AreEqual(-1, Difficulty.Match(50, RotationLevel.Hard));
        }

        [Test]
        public void Describe_SaysPiecesAxesAndGhost()
        {
            Assert.AreEqual("25 pieces · 1 axis (Y) · ghost shown", Difficulty.Describe(25, RotationLevel.Easy));
            Assert.AreEqual("50 pieces · X and Y axes · ghost on request", Difficulty.Describe(50, RotationLevel.Medium));
            Assert.AreEqual("100 pieces · X, Y and Z axes · no ghost", Difficulty.Describe(100, RotationLevel.Hard));
            Assert.AreEqual("100 pieces · 1 axis (Y) · no ghost", Difficulty.Describe(100, RotationLevel.Easy));
        }

        [Test]
        public void ClueZoom_KeepsThePointUnderTheCursor_AndStaysInsideThePhoto()
        {
            var full = new Rect(0f, 0f, 1f, 1f);
            var z = ClueZoom.Zoom(full, 2f, new Vector2(0.25f, 0.75f));
            Assert.AreEqual(0.5f, z.width, 1e-5f);
            // The photo point under the cursor (0.25, 0.75) is still under it.
            Assert.AreEqual(0.25f, z.x + 0.25f * z.width, 1e-5f);
            Assert.AreEqual(0.75f, z.y + 0.75f * z.height, 1e-5f);

            var corner = ClueZoom.Zoom(full, 4f, new Vector2(1f, 1f));
            Assert.LessOrEqual(corner.xMax, 1f + 1e-5f);
            Assert.LessOrEqual(corner.yMax, 1f + 1e-5f);
            Assert.AreEqual(full, ClueZoom.Zoom(z, 1f, new Vector2(0.5f, 0.5f)), "zooming back to 1x shows the whole photo");
        }

        [Test]
        public void ClueZoom_ClampsBetweenOneAndFourTimes()
        {
            Assert.AreEqual(1f, ClueZoom.ClampZoom(0.3f));
            Assert.AreEqual(4f, ClueZoom.ClampZoom(9f));
            Assert.AreEqual(2.5f, ClueZoom.ClampZoom(2.5f));
        }
    }
}
