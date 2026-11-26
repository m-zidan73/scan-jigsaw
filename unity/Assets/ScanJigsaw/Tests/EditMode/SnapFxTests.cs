using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    /// <summary>Combo streak counting, its intensity curve, the camera nudge curve and the sound hook overload.</summary>
    public class SnapFxTests
    {
        [Test]
        public void Streak_SnapsInsideTheWindow_CountUp()
        {
            var s = new ComboStreak();
            Assert.AreEqual(1, s.OnSnap(10f));
            Assert.AreEqual(2, s.OnSnap(12f));
            Assert.AreEqual(3, s.OnSnap(12f + ComboStreak.WindowSeconds - 0.01f));
            Assert.AreEqual(3, s.Best);
        }

        [Test]
        public void Streak_GapLongerThanTheWindow_StartsOver()
        {
            var s = new ComboStreak();
            s.OnSnap(0f);
            s.OnSnap(1f);
            Assert.AreEqual(1, s.OnSnap(1f + ComboStreak.WindowSeconds + 0.01f));
            Assert.AreEqual(2, s.Best, "the best streak is kept");
        }

        [Test]
        public void Streak_Miss_EndsIt()
        {
            var s = new ComboStreak();
            s.OnSnap(0f);
            s.OnSnap(1f);
            s.OnMiss();
            Assert.AreEqual(0, s.Count);
            Assert.AreEqual(1, s.OnSnap(2f));
        }

        [Test]
        public void Streak_Expire_EndsItOnlyAfterTheWindow()
        {
            var s = new ComboStreak();
            s.OnSnap(0f);
            s.OnSnap(1f);
            Assert.IsFalse(s.Expire(1f + ComboStreak.WindowSeconds - 0.01f));
            Assert.AreEqual(2, s.Count);
            Assert.IsTrue(s.Expire(1f + ComboStreak.WindowSeconds + 0.01f));
            Assert.AreEqual(0, s.Count);
            Assert.IsFalse(s.Expire(100f), "nothing to end twice");
        }

        [Test]
        public void Intensity_RisesFromOneAndCapsAtFive()
        {
            Assert.AreEqual(1f, ComboStreak.Intensity(0), 1e-6f);
            Assert.AreEqual(1f, ComboStreak.Intensity(1), 1e-6f, "a lone snap is not a streak");
            Assert.Greater(ComboStreak.Intensity(2), ComboStreak.Intensity(1));
            Assert.Greater(ComboStreak.Intensity(3), ComboStreak.Intensity(2));
            Assert.AreEqual(ComboStreak.MaxIntensity, ComboStreak.Intensity(5), 1e-6f);
            Assert.AreEqual(ComboStreak.MaxIntensity, ComboStreak.Intensity(40), 1e-6f);
            Assert.AreEqual(1.6f, ComboStreak.MaxIntensity, 1e-6f);
        }

        [Test]
        public void NudgeCurve_StartsAtZero_PeaksAfterTheIn_EndsAtExactlyZero()
        {
            Assert.AreEqual(0f, CameraNudge.Curve(0f), 0f);
            Assert.AreEqual(0f, CameraNudge.Curve(-1f), 0f);
            Assert.AreEqual(1f, CameraNudge.Curve(CameraNudge.InSeconds), 1e-6f);
            Assert.Greater(CameraNudge.Curve(CameraNudge.InSeconds * 0.5f), 0.5f, "a quick push");
            Assert.Greater(CameraNudge.Curve(CameraNudge.InSeconds + CameraNudge.OutSeconds * 0.5f), 0f);
            Assert.AreEqual(0f, CameraNudge.Curve(CameraNudge.TotalSeconds), 0f);
            Assert.AreEqual(0f, CameraNudge.Curve(5f), 0f);
            float prev = 0f;
            for (float t = 0f; t <= CameraNudge.InSeconds; t += 0.01f)
            {
                float v = CameraNudge.Curve(t);
                Assert.GreaterOrEqual(v, prev - 1e-6f, "rises without wobble");
                prev = v;
            }
        }

        [Test]
        public void NudgeOffset_PointsAtTheTarget_ScaledByDistance()
        {
            var cam = new Vector3(0f, 0f, -2f);
            var offset = CameraNudge.Offset(cam, Vector3.zero, 0.025f, CameraNudge.InSeconds);
            Assert.AreEqual(0.05f, offset.magnitude, 1e-5f, "2.5% of the 2 m distance at the peak");
            Assert.Greater(offset.z, 0f, "toward the point");
            Assert.AreEqual(Vector3.zero, CameraNudge.Offset(cam, Vector3.zero, 0.025f, CameraNudge.TotalSeconds));
            Assert.AreEqual(Vector3.zero, CameraNudge.Offset(cam, cam, 0.025f, 0.1f), "no direction, no push");
        }

        [Test]
        public void SoundHooks_IntensityOverload_KeepsTheOldEventWorking()
        {
            int plain = 0;
            float got = -1f;
            System.Action<SoundCue> onPlain = c => { if (c == SoundCue.Snap) plain++; };
            System.Action<SoundCue, float> onIntensity = (c, k) => { if (c == SoundCue.Snap) got = k; };
            SoundHooks.Played += onPlain;
            SoundHooks.PlayedWithIntensity += onIntensity;
            try
            {
                SoundHooks.Play(SoundCue.Snap, 1.3f);
                Assert.AreEqual(1, plain);
                Assert.AreEqual(1.3f, got, 1e-6f);
                SoundHooks.Play(SoundCue.Snap);
                Assert.AreEqual(2, plain);
                Assert.AreEqual(1f, got, 1e-6f, "the plain call carries intensity 1");
            }
            finally
            {
                SoundHooks.Played -= onPlain;
                SoundHooks.PlayedWithIntensity -= onIntensity;
            }
        }
    }
}
