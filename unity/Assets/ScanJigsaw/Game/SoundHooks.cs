using System;

namespace ScanJigsaw.Game
{
    public enum SoundCue { Pick, Drop, Near, VeryClose, Snap, Win, UiClick }

    /// <summary>
    /// Every moment that should make a sound. There are no clips yet: an audio player
    /// subscribes to <see cref="Played"/> (or <see cref="PlayedWithIntensity"/>) later, and
    /// nothing else needs to change.
    /// </summary>
    public static class SoundHooks
    {
        public static event Action<SoundCue> Played;

        /// <summary>
        /// Same moments, with an intensity (1 = normal). Snaps in a combo streak rise from 1 to 1.6;
        /// a player can use it as the pitch (1.6 is about 8 semitones up) and a little extra volume.
        /// </summary>
        public static event Action<SoundCue, float> PlayedWithIntensity;

        public static void Play(SoundCue cue) => Play(cue, 1f);

        public static void Play(SoundCue cue, float intensity)
        {
            Played?.Invoke(cue);
            PlayedWithIntensity?.Invoke(cue, intensity);
        }
    }
}
