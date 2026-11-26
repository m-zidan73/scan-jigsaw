using System.IO;
using NUnit.Framework;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    /// <summary>PlayMode tests save to a temporary file, so they never leave a "Continue" in the real game.</summary>
    [SetUpFixture]
    public class PlayModeSaveIsolation
    {
        string _old;

        [OneTimeSetUp]
        public void Redirect()
        {
            _old = SaveStore.PathOverride;
            SaveStore.PathOverride = Path.Combine(Path.GetTempPath(), "scanjigsaw-playmode-save.json");
            SaveStore.Delete();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            SaveStore.Delete();
            SaveStore.PathOverride = _old;
        }
    }
}
