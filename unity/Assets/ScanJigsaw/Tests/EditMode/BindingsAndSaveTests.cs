using System.IO;
using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class BindingsAndSaveTests
    {
        [TearDown]
        public void ResetBindings() => KeyBindings.ApplyPreset(KeyBindings.Preset.Mouse, save: false);

        [Test]
        public void Defaults_UseQEAndTheMiddleButton()
        {
            KeyBindings.ApplyPreset(KeyBindings.Preset.Mouse, save: false);
            Assert.AreEqual("Key/q", KeyBindings.Get(GameAction.TurnLeft));
            Assert.AreEqual("Key/e", KeyBindings.Get(GameAction.TurnRight));
            Assert.AreEqual("Mouse/middle", KeyBindings.Get(GameAction.SwitchAxis));
        }

        [Test]
        public void TouchpadPreset_NeverNeedsTheMiddleButton()
        {
            KeyBindings.ApplyPreset(KeyBindings.Preset.Touchpad, save: false);
            foreach (GameAction a in System.Enum.GetValues(typeof(GameAction)))
                Assert.AreNotEqual("Mouse/middle", KeyBindings.Get(a), a.ToString());
            Assert.AreEqual("Key/tab", KeyBindings.Get(GameAction.SwitchAxis));
        }

        [Test]
        public void Rebinding_ChangesOneAction_AndSurvivesAStringRoundTrip()
        {
            KeyBindings.Set(GameAction.TurnLeft, "Key/z", save: false);
            Assert.AreEqual("Key/z", KeyBindings.Get(GameAction.TurnLeft));
            var text = KeyBindings.Serialize();
            KeyBindings.ApplyPreset(KeyBindings.Preset.Mouse, save: false);
            KeyBindings.Deserialize(text);
            Assert.AreEqual("Key/z", KeyBindings.Get(GameAction.TurnLeft));
        }

        [Test]
        public void Describe_IsReadable()
        {
            Assert.AreEqual("Q", KeyBindings.Describe("Key/q"));
            Assert.AreEqual("Tab", KeyBindings.Describe("Key/tab"));
            Assert.AreEqual("Middle mouse", KeyBindings.Describe("Mouse/middle"));
        }

        static SaveData Sample() => new SaveData
        {
            ScanPath = "C:/scans/bust.glb", Rotations = new() { 0, 2 }, PieceCount = 25, Level = (int)RotationLevel.Medium,
            Seed = 1, ElapsedSeconds = 200f, HintsUsed = 2, HintPenaltySeconds = 30f, WrongDrops = 1, BestStreak = 3,
            GhostVisible = false, PlacedIds = new() { 3, 7 },
            Loose = new() { new SaveData.PiecePose { Id = 4, Position = new Vector3(1f, 0f, 2f), Rotation = Quaternion.Euler(0f, 45f, 0f) } },
        };

        [Test]
        public void SaveData_RoundTripsThroughJson()
        {
            var back = SaveData.FromJson(Sample().ToJson());
            Assert.AreEqual("C:/scans/bust.glb", back.ScanPath);
            CollectionAssert.AreEqual(new[] { 0, 2 }, back.Rotations);
            Assert.AreEqual(25, back.PieceCount);
            Assert.AreEqual(200f, back.ElapsedSeconds);
            CollectionAssert.AreEqual(new[] { 3, 7 }, back.PlacedIds);
            Assert.AreEqual(4, back.Loose[0].Id);
            Assert.AreEqual(45f, back.Loose[0].Rotation.eulerAngles.y, 1e-3f);
            Assert.IsFalse(back.GhostVisible);
        }

        [Test]
        public void SaveStore_WritesReadsAndDeletes()
        {
            var old = SaveStore.PathOverride;
            SaveStore.PathOverride = Path.Combine(Path.GetTempPath(), "scanjigsaw-test-save.json");
            try
            {
                SaveStore.Delete();
                Assert.IsFalse(SaveStore.Exists);
                SaveStore.Write(Sample());
                Assert.IsTrue(SaveStore.Exists);
                Assert.AreEqual(2, SaveStore.Read().PlacedIds.Count);
                SaveStore.Delete();
                Assert.IsFalse(SaveStore.Exists);
                Assert.IsNull(SaveStore.Read());
            }
            finally { SaveStore.Delete(); SaveStore.PathOverride = old; }
        }

        [Test]
        public void SaveSummary_NamesTheScanAndProgress()
        {
            var s = Sample();
            Assert.AreEqual("bust · 2 / 25 placed · 03:20", s.Summary());
        }
    }
}
