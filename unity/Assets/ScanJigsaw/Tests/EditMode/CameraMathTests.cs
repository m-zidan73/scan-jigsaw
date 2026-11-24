using NUnit.Framework;
using UnityEngine;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class CameraMathTests
    {
        [Test]
        public void ZoomToward_InMovesFifteenPercent()
        {
            var p = CameraMath.ZoomToward(new Vector3(0f, 0f, -10f), Vector3.zero, 1f, 0.15f, 0.15f, 50f);
            Assert.AreEqual(-8.5f, p.z, 1e-4f);
        }

        [Test]
        public void ZoomToward_ClampsAtMinDistance()
        {
            var p = CameraMath.ZoomToward(new Vector3(0f, 0f, -0.16f), Vector3.zero, 1f, 0.15f, 0.15f, 50f);
            Assert.AreEqual(0.15f, p.magnitude, 1e-4f);
        }

        [Test]
        public void ZoomToward_OutMovesAway_AndUndoesIn()
        {
            var start = new Vector3(1f, 2f, -10f);
            var target = new Vector3(0.5f, 0.5f, 0f);
            var outward = CameraMath.ZoomToward(start, target, -1f, 0.15f, 0.15f, 50f);
            Assert.Greater((outward - target).magnitude, (start - target).magnitude);
            var back = CameraMath.ZoomToward(outward, target, 1f, 0.15f, 0.15f, 50f);
            Assert.AreEqual(0f, (back - start).magnitude, 1e-4f);
        }

        [Test]
        public void Damp_ConvergesAndIsFrameRateIndependent()
        {
            var target = new Vector3(1f, 0f, 0f);
            var one = CameraMath.Damp(Vector3.zero, target, 12f, 0.1f);
            var ten = Vector3.zero;
            for (int i = 0; i < 10; i++) ten = CameraMath.Damp(ten, target, 12f, 0.01f);
            Assert.AreEqual(one.x, ten.x, 1e-3f);
            Assert.Greater(one.x, 0.6f);
            Assert.Less(one.x, 1f);
        }

        [Test]
        public void ChoosePivot_FallbackOrder()
        {
            var hit = new Vector3(1, 0, 0); var model = new Vector3(2, 0, 0); var piece = new Vector3(3, 0, 0); var prev = new Vector3(4, 0, 0);
            Assert.AreEqual(hit, CameraMath.ChoosePivot(true, hit, true, model, true, piece, prev));
            Assert.AreEqual(model, CameraMath.ChoosePivot(false, hit, true, model, true, piece, prev));
            Assert.AreEqual(piece, CameraMath.ChoosePivot(false, hit, false, model, true, piece, prev));
            Assert.AreEqual(prev, CameraMath.ChoosePivot(false, hit, false, model, false, piece, prev));
        }

        [Test]
        public void OrbitAround_KeepsPivotAtSameViewDirection()
        {
            var cam = new Vector3(0.3f, 1.5f, -2f);
            float yaw = 10f, pitch = 25f;
            var pivot = new Vector3(0.4f, 0.6f, 0.2f); // not on the view axis
            var localBefore = Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f)) * (pivot - cam);
            var moved = CameraMath.OrbitAround(cam, yaw, pitch, pivot, yaw + 40f, pitch + 15f);
            var localAfter = Quaternion.Inverse(Quaternion.Euler(pitch + 15f, yaw + 40f, 0f)) * (pivot - moved);
            Assert.AreEqual(0f, (localAfter - localBefore).magnitude, 1e-4f);
        }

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
