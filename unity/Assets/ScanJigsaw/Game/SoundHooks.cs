using System;

namespace ScanJigsaw.Game
{
    public enum SoundCue { Pick, Drop, Near, VeryClose, Snap, Win, UiClick }

    /// <summary>
    /// Every moment that should make a sound. There are no clips yet: an audio player
    /// subscribes to <see cref="Played"/> later, and nothing else needs to change.
    /// </summary>
    public static class SoundHooks
    {
        public static event Action<SoundCue> Played;

        public static void Play(SoundCue cue) => Played?.Invoke(cue);
    }
}
