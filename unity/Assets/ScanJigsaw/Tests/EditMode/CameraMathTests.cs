using NUnit.Framework;
using UnityEngine;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class CameraMathTests
    {
        const float Tolerance = 1e-5f;

        [Test]
        public void Position_AtZeroAngles_IsBehindTarget()
        {
            var position = CameraMath.Position(Vector3.zero, 0f, 0f, 0.12f);
            Assert.AreEqual(0f, position.x, Tolerance);
            Assert.AreEqual(0f, position.y, Tolerance);
            Assert.AreEqual(-0.12f, position.z, Tolerance);
        }

        [Test]
        public void Position_KeepsTheDistanceFromTarget()
        {
            var target = new Vector3(1f, 2f, 3f);
            var position = CameraMath.Position(target, 37f, -25f, 0.5f);
            Assert.AreEqual(0.5f, Vector3.Distance(target, position), Tolerance);
        }

        [Test]
        public void Rotate_MovesYawAndPitchWithTheMouse()
        {
            var (yaw, pitch) = CameraMath.Rotate(10f, 5f, new Vector2(10f, 10f), 0.2f);
            Assert.AreEqual(12f, yaw, Tolerance);
            Assert.AreEqual(3f, pitch, Tolerance);
        }

        [Test]
        public void Rotate_ClampsPitchToLimit()
        {
            var (_, up) = CameraMath.Rotate(0f, 0f, new Vector2(0f, 100000f), 0.2f);
            var (_, down) = CameraMath.Rotate(0f, 0f, new Vector2(0f, -100000f), 0.2f);
            Assert.AreEqual(-CameraMath.PitchLimitDeg, up, Tolerance);
            Assert.AreEqual(CameraMath.PitchLimitDeg, down, Tolerance);
            Assert.AreEqual(85f, CameraMath.PitchLimitDeg, Tolerance);
        }

        [Test]
        public void Zoom_ScrollUpMovesCloser_ByOneStep()
        {
            Assert.AreEqual(0.9f, CameraMath.Zoom(1f, 1f, 0.02f, 3f), Tolerance);
            Assert.AreEqual(0.9f, CameraMath.Zoom(1f, 120f, 0.02f, 3f), Tolerance);
            Assert.AreEqual(1.1f, CameraMath.Zoom(1f, -1f, 0.02f, 3f), Tolerance);
            Assert.AreEqual(1f, CameraMath.Zoom(1f, 0f, 0.02f, 3f), Tolerance);
        }

        [Test]
        public void Zoom_StaysInRange()
        {
            Assert.AreEqual(0.02f, CameraMath.Zoom(0.02f, 1f, 0.02f, 3f), Tolerance);
            Assert.AreEqual(3f, CameraMath.Zoom(3f, -1f, 0.02f, 3f), Tolerance);
        }
    }
}
