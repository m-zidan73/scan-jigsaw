using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    /// <summary>Wrong-spot wobble: when a drop counts as "right place, wrong turn", and which axis to turn.</summary>
    public class WrongSpotTests
    {
        const float R = 0.1f;

        [Test]
        public void IsWrongAngle_CloseAndTurned_True()
        {
            Assert.IsTrue(WrongSpot.IsWrongAngle(0.3f * R, R, 90f), "on the slot, turned 90°");
            Assert.IsTrue(WrongSpot.IsWrongAngle(0.5f * R, R, SnapMath.MaxAngleDeg), "exactly at the snap angle limit does not snap");
            Assert.IsTrue(WrongSpot.IsWrongAngle(0.8f * R, R, 45f), "a little past the very-close distance still counts");
        }

        [Test]
        public void IsWrongAngle_AlignedOrFar_False()
        {
            Assert.IsFalse(WrongSpot.IsWrongAngle(0.3f * R, R, 10f), "aligned pieces snap instead");
            Assert.IsFalse(WrongSpot.IsWrongAngle(1.2f * R, R, 90f), "too far from the slot");
            Assert.IsFalse(WrongSpot.IsWrongAngle(5f * R, R, 180f));
        }

        [Test]
        public void OffAxis_SingleAxisError_FindsThatAxis()
        {
            var slot = Quaternion.Euler(10f, 20f, 30f);
            var hard = RotationRules.Axes(RotationLevel.Hard);
            Assert.AreEqual(0, WrongSpot.OffAxis(Quaternion.AngleAxis(-45f, Vector3.up) * slot, slot, hard), "Y");
            Assert.AreEqual(1, WrongSpot.OffAxis(Quaternion.AngleAxis(90f, Vector3.right) * slot, slot, hard), "X");
            Assert.AreEqual(2, WrongSpot.OffAxis(Quaternion.AngleAxis(90f, Vector3.forward) * slot, slot, hard), "Z");
            var medium = RotationRules.Axes(RotationLevel.Medium);
            Assert.AreEqual(1, WrongSpot.OffAxis(Quaternion.AngleAxis(180f, Vector3.right) * slot, slot, medium), "X on Medium");
        }

        [Test]
        public void OffAxis_TwoAxisError_PicksTheBiggerOne()
        {
            var slot = Quaternion.identity;
            var current = Quaternion.AngleAxis(90f, Vector3.right) * Quaternion.AngleAxis(30f, Vector3.up) * slot;
            Assert.AreEqual(1, WrongSpot.OffAxis(current, slot, RotationRules.Axes(RotationLevel.Hard)), "turning X back leaves only 30° off");
        }

        [Test]
        public void OffAxis_NoAllowedAxisHelps_MinusOne()
        {
            var slot = Quaternion.identity;
            var current = Quaternion.AngleAxis(90f, Vector3.right);
            Assert.AreEqual(-1, WrongSpot.OffAxis(current, slot, RotationRules.Axes(RotationLevel.Easy)), "Y can't fix an X error");
            Assert.AreEqual(-1, WrongSpot.OffAxis(slot, slot, RotationRules.Axes(RotationLevel.Hard)), "already aligned");
        }

        [Test]
        public void Wobble_StartsAndEndsAtZero_StaysSmall()
        {
            Assert.AreEqual(0f, WrongSpot.WobbleDegrees(0f), 1e-4f);
            Assert.AreEqual(0f, WrongSpot.WobbleDegrees(1f), 1e-4f);
            Assert.AreEqual(0f, WrongSpot.WobbleDegrees(1.5f), 1e-4f, "after the wobble ends");
            float peak = 0f;
            for (int i = 0; i <= 100; i++) peak = Mathf.Max(peak, Mathf.Abs(WrongSpot.WobbleDegrees(i / 100f)));
            Assert.Greater(peak, 2f, "visible");
            Assert.LessOrEqual(peak, WrongSpot.WobbleAmplitude + 1e-4f, "gentle");
        }

        [Test]
        public void AxisLabel_NamesAndColours()
        {
            Assert.AreEqual("Turn around X", WrongSpot.Label(Vector3.right));
            Assert.AreEqual("Turn around Y", WrongSpot.Label(Vector3.up));
            Assert.AreEqual("Turn around Z", WrongSpot.Label(Vector3.forward));
            Assert.Greater(WrongSpot.AxisColor(Vector3.right).r, 0.9f);
            Assert.Greater(WrongSpot.AxisColor(Vector3.up).g, 0.9f);
            Assert.Greater(WrongSpot.AxisColor(Vector3.forward).b, 0.9f);
        }
    }
}
