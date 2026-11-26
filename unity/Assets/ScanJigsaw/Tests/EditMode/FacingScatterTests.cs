using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class FacingScatterTests
    {
        static readonly Vector3 ToCamera = new Vector3(0f, 0.6f, -0.8f).normalized; // camera in front, above

        static float Facing(Quaternion scatter, Quaternion slot, Vector3 front) => Vector3.Dot(scatter * slot * front, ToCamera);

        [Test]
        public void Easy_TurnsASidewaysFrontTowardTheCamera_AroundYOnly()
        {
            var front = Vector3.right; // horizontal, away from the camera's side
            var q = RotationRules.FacingScatterRotation(RotationLevel.Easy, new System.Random(1), Quaternion.identity, front, ToCamera);
            Assert.Greater(Facing(q, Quaternion.identity, front), 0.6f);
            Assert.AreEqual(0f, Vector3.Angle(q * Vector3.up, Vector3.up), 1e-3f, "Easy turns around Y only");
            Assert.AreEqual(0f, Mathf.Repeat(q.eulerAngles.y + 0.01f, 15f), 0.05f, "on the 15° grid");
        }

        [Test]
        public void Hard_TurnsADownwardFrontUpTowardTheCamera()
        {
            var front = Vector3.down;
            var q = RotationRules.FacingScatterRotation(RotationLevel.Hard, new System.Random(2), Quaternion.identity, front, ToCamera);
            Assert.Greater(Facing(q, Quaternion.identity, front), 0.64f);
        }

        [Test]
        public void Easy_WhenNoYawHelps_StillGivesAValidTurn()
        {
            var q = RotationRules.FacingScatterRotation(RotationLevel.Easy, new System.Random(3), Quaternion.identity, Vector3.down, ToCamera);
            Assert.AreEqual(0f, Vector3.Angle(q * Vector3.up, Vector3.up), 1e-3f);
        }

        [Test]
        public void SlotRotation_IsTakenIntoAccount()
        {
            var slot = Quaternion.Euler(0f, 90f, 0f);
            var front = Vector3.forward; // world +X after the slot turn
            var q = RotationRules.FacingScatterRotation(RotationLevel.Easy, new System.Random(4), slot, front, ToCamera);
            Assert.Greater(Facing(q, slot, front), 0.6f);
        }

        [Test]
        public void Hard_StillVariesBetweenPieces()
        {
            var a = RotationRules.FacingScatterRotation(RotationLevel.Hard, new System.Random(5), Quaternion.identity, Vector3.forward, ToCamera);
            var b = RotationRules.FacingScatterRotation(RotationLevel.Hard, new System.Random(6), Quaternion.identity, Vector3.forward, ToCamera);
            Assert.Greater(Quaternion.Angle(a, b), 1f, "not every piece gets the same turn");
        }
    }
}
