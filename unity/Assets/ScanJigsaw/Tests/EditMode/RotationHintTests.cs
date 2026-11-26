using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    /// <summary>The Easy-only rotation hint on the guide ring: how many 15° steps the held piece is from its slot.</summary>
    public class RotationHintTests
    {
        static readonly Quaternion Start = Quaternion.Euler(0f, 30f, 0f);

        [Test]
        public void Enabled_OnlyOnEasy()
        {
            Assert.IsTrue(RotationHint.Enabled(RotationLevel.Easy));
            Assert.IsFalse(RotationHint.Enabled(RotationLevel.Medium));
            Assert.IsFalse(RotationHint.Enabled(RotationLevel.Hard));
        }

        [Test]
        public void StepsToSlot_SlotIs45DegreesAhead_PlusThree()
        {
            // Sign convention: positive steps = Step(+n) in InteractionController = AngleAxis(+n * 15°, axis) * current.
            var slot = Quaternion.AngleAxis(45f, Vector3.up) * Start;
            Assert.AreEqual(3, RotationHint.StepsToSlot(Start, slot, Vector3.up));
            Assert.AreEqual(-3, RotationHint.StepsToSlot(slot, Start, Vector3.up), "and back the other way");
        }

        [Test]
        public void StepsToSlot_270Degrees_TakesTheShorterWay()
        {
            var slot = Quaternion.AngleAxis(270f, Vector3.up) * Start;
            Assert.AreEqual(-6, RotationHint.StepsToSlot(Start, slot, Vector3.up), "270° one way is -90° the other");
        }

        [Test]
        public void StepsToSlot_AlreadyThere_Zero()
        {
            Assert.AreEqual(0, RotationHint.StepsToSlot(Start, Start, Vector3.up));
        }

        [Test]
        public void StepsToSlot_HalfTurn_PlusTwelve()
        {
            var slot = Quaternion.AngleAxis(180f, Vector3.up) * Start;
            Assert.AreEqual(12, RotationHint.StepsToSlot(Start, slot, Vector3.up));
            Assert.AreEqual(12, RotationHint.StepsToSlot(slot, Start, Vector3.up), "a tie is always reported as +12");
        }

        [Test]
        public void StepsToSlot_SlotNeedsAnotherAxis_Null()
        {
            var slot = Quaternion.AngleAxis(45f, Vector3.right) * Start;
            Assert.IsNull(RotationHint.StepsToSlot(Start, slot, Vector3.up));
        }

        [Test]
        public void StepsToSlot_OffTheGrid_Null()
        {
            var slot = Quaternion.AngleAxis(52f, Vector3.up) * Start;
            Assert.IsNull(RotationHint.StepsToSlot(Start, slot, Vector3.up), "7° off any 15° step");
        }

        [Test]
        public void TurnDegrees_SmoothBetweenSteps()
        {
            var slot = Quaternion.AngleAxis(52f, Vector3.up) * Start;
            Assert.AreEqual(52f, RotationHint.TurnDegrees(Start, slot, Vector3.up).Value, 0.01f);
        }

        [Test]
        public void ReferenceDirection_IsTheForwardInTheRingPlane()
        {
            var tilted = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-30f, 0f, 0f); // nose up 30°, facing +X
            var dir = RotationHint.ReferenceDirection(tilted, Vector3.up);
            Assert.Less(Vector3.Distance(Vector3.right, dir), 1e-4f);
        }

        [Test]
        public void ReferenceDirection_ForwardAlongTheAxis_FallsBackToUp()
        {
            var noseUp = Quaternion.Euler(-90f, 0f, 0f); // forward = +Y, up = -Z
            var dir = RotationHint.ReferenceDirection(noseUp, Vector3.up);
            Assert.AreEqual(0f, Vector3.Dot(dir, Vector3.up), 1e-4f);
            Assert.AreEqual(1f, dir.magnitude, 1e-4f);
        }

        [Test]
        public void HintPoint_TurningBringsTheReferenceThere()
        {
            var slot = Quaternion.AngleAxis(-90f, Vector3.up) * Start;
            var hint = RotationHint.HintDirection(Start, slot, Vector3.up).Value;
            var reached = RotationHint.ReferenceDirection(slot, Vector3.up);
            Assert.Less(Vector3.Distance(reached, hint), 1e-4f, "the tick sits where the piece's facing ends up");
        }
    }
}
