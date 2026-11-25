using NUnit.Framework;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class DropShadowTests
    {
        [Test]
        public void Size_GrowsWithHeight_AndCoversThePiece()
        {
            Assert.GreaterOrEqual(DropShadow.Size(0.1f, 0f), 0.2f, "at rest the disc is at least the piece's width");
            Assert.Greater(DropShadow.Size(0.1f, 0.5f), DropShadow.Size(0.1f, 0.05f));
        }

        [Test]
        public void Alpha_FadesWithHeight_ButNeverVanishes()
        {
            Assert.Greater(DropShadow.Alpha(0.02f), DropShadow.Alpha(0.4f));
            Assert.Greater(DropShadow.Alpha(5f), 0.05f, "still visible high up, so depth is always readable");
            Assert.LessOrEqual(DropShadow.Alpha(0f), 0.7f);
        }
    }
}
