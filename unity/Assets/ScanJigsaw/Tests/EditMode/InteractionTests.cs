using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class InteractionTests
    {
        [Test]
        public void IsClick_Thresholds()
        {
            Assert.IsTrue(InteractionStateMachine.IsClick(0.19f, 5f));
            Assert.IsFalse(InteractionStateMachine.IsClick(0.21f, 0f));
            Assert.IsFalse(InteractionStateMachine.IsClick(0.1f, 6f));
        }

        [Test]
        public void StateMachine_DragThenRelease_Drops()
        {
            var sm = new InteractionStateMachine();
            Assert.AreEqual(InteractionState.Dragging, sm.LeftDown(PressTarget.LoosePiece));
            Assert.AreEqual(InteractionState.Idle, sm.LeftUp(0.5f, 40f));
        }

        [Test]
        public void StateMachine_QuickClick_EntersCarry_NextClickDrops()
        {
            var sm = new InteractionStateMachine();
            sm.LeftDown(PressTarget.LoosePiece);
            Assert.AreEqual(InteractionState.Carrying, sm.LeftUp(0.1f, 2f));
            Assert.IsTrue(sm.HeldByCarry);
            Assert.AreEqual(InteractionState.Idle, sm.LeftDown(PressTarget.Surface));
            Assert.AreEqual(InteractionState.Idle, sm.LeftUp(0.1f, 0f), "the release after the dropping click does nothing");
        }

        [Test]
        public void StateMachine_RightDownWhileHolding_Rotates()
        {
            var sm = new InteractionStateMachine();
            sm.LeftDown(PressTarget.LoosePiece);
            Assert.AreEqual(InteractionState.RotatingHeld, sm.RightDown());
        }

        [Test]
        public void StateMachine_RightUpReturnsToHeldMode()
        {
            var carry = new InteractionStateMachine();
            carry.LeftDown(PressTarget.LoosePiece);
            carry.LeftUp(0.1f, 0f);
            carry.RightDown();
            Assert.AreEqual(InteractionState.Carrying, carry.RightUp());

            var drag = new InteractionStateMachine();
            drag.LeftDown(PressTarget.LoosePiece);
            drag.RightDown();
            Assert.AreEqual(InteractionState.Dragging, drag.RightUp());

            var dragReleased = new InteractionStateMachine();
            dragReleased.LeftDown(PressTarget.LoosePiece);
            dragReleased.RightDown();
            Assert.AreEqual(InteractionState.RotatingHeld, dragReleased.LeftUp(1f, 50f), "rotation continues after letting go of the left button");
            Assert.AreEqual(InteractionState.Idle, dragReleased.RightUp(), "then the piece drops");
        }

        [Test]
        public void StateMachine_EscapeAlwaysReturnsToIdle()
        {
            InteractionStateMachine Fresh() => new();
            var idle = Fresh();
            Assert.AreEqual(InteractionState.Idle, idle.Escape());

            var pan = Fresh(); pan.LeftDown(PressTarget.Surface);
            Assert.AreEqual(InteractionState.Idle, pan.Escape());

            var orbit = Fresh(); orbit.RightDown();
            Assert.AreEqual(InteractionState.Idle, orbit.Escape());

            var drag = Fresh(); drag.LeftDown(PressTarget.LoosePiece);
            Assert.AreEqual(InteractionState.Idle, drag.Escape());

            var carry = Fresh(); carry.LeftDown(PressTarget.LoosePiece); carry.LeftUp(0.1f, 0f);
            Assert.AreEqual(InteractionState.Idle, carry.Escape());

            var rotate = Fresh(); rotate.LeftDown(PressTarget.LoosePiece); rotate.RightDown();
            Assert.AreEqual(InteractionState.Idle, rotate.Escape());
            Assert.AreEqual(InteractionState.Idle, rotate.RightUp(), "a stray right release after Esc stays idle");
            Assert.AreEqual(InteractionState.Idle, rotate.LeftUp(0.1f, 0f), "a stray left release after Esc stays idle");
        }

        [Test]
        public void StateMachine_LeftDownOnSurface_Pans()
        {
            var sm = new InteractionStateMachine();
            Assert.AreEqual(InteractionState.Panning, sm.LeftDown(PressTarget.Surface));
            Assert.AreEqual(InteractionState.Idle, sm.LeftUp(1f, 100f));
            Assert.AreEqual(InteractionState.Panning, sm.LeftDown(PressTarget.Nothing));
        }

        [Test]
        public void StateMachine_RightDownIdle_Orbits()
        {
            var sm = new InteractionStateMachine();
            Assert.AreEqual(InteractionState.Orbiting, sm.RightDown());
            Assert.AreEqual(InteractionState.Idle, sm.RightUp());
        }

        [Test]
        public void SurfaceRide_TargetSitsOnSurface()
        {
            var t = SurfaceRide.Target(Vector3.zero, Vector3.up, 0.05f, 0.01f);
            Assert.AreEqual(0.06f, t.y, 1e-5f);
            Assert.AreEqual(0f, t.x, 1e-5f);
        }

        [Test]
        public void Clearance_OnGhost_IsZero_SoThePieceSitsInTheSurface()
        {
            Assert.AreEqual(0f, SurfaceRide.Clearance(Layers.Ghost, 0.08f), "the ghost is where the piece belongs, not a shelf to rest on");
            Assert.AreEqual(0.08f, SurfaceRide.Clearance(Layers.Placed, 0.08f));
            Assert.AreEqual(0.08f, SurfaceRide.Clearance(Layers.Table, 0.08f));
        }

        [Test]
        public void ExtentAlong_RotatedBox()
        {
            var box = new Vector3[8];
            for (int i = 0; i < 8; i++)
                box[i] = new Vector3((i & 1) == 0 ? -0.1f : 0.1f, (i & 2) == 0 ? -0.05f : 0.05f, (i & 4) == 0 ? -0.2f : 0.2f);
            Assert.AreEqual(0.05f, SurfaceRide.ExtentAlong(box, Quaternion.identity, Vector3.up), 1e-5f);
            Assert.AreEqual(0.2f, SurfaceRide.ExtentAlong(box, Quaternion.Euler(90f, 0f, 0f), Vector3.up), 1e-5f);
        }
    }
}
