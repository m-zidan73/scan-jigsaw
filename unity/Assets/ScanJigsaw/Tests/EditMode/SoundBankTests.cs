using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class SoundBankTests
    {
        [Test]
        public void EveryCue_HasClipsThatLoad()
        {
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                var names = SoundBank.ClipNames(cue);
                Assert.IsNotEmpty(names, cue.ToString());
                foreach (var n in names)
                    Assert.IsNotNull(Resources.Load<AudioClip>(SoundBank.ResourcePath(n)), $"{cue}: {n} is missing");
            }
        }

        [Test]
        public void Drop_HasVariations_SoRepeatsDontSoundIdentical()
        {
            Assert.GreaterOrEqual(SoundBank.ClipNames(SoundCue.Drop).Length, 3);
        }

        [Test]
        public void OnlyTheSnap_RisesWithTheComboIntensity()
        {
            Assert.AreEqual(1f, SoundBank.Pitch(SoundCue.Snap, 1f), 1e-5f);
            Assert.AreEqual(1.6f, SoundBank.Pitch(SoundCue.Snap, 1.6f), 1e-5f);
            Assert.AreEqual(1.6f, SoundBank.Pitch(SoundCue.Snap, 3f), 1e-5f, "capped");
            Assert.AreEqual(1f, SoundBank.Pitch(SoundCue.Drop, 1.6f), 1e-5f);
            Assert.Greater(SoundBank.Volume(SoundCue.Snap, 1.6f), SoundBank.Volume(SoundCue.Snap, 1f));
            Assert.LessOrEqual(SoundBank.Volume(SoundCue.Snap, 5f), 1f);
        }
    }
}
