using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Which clip plays for each <see cref="SoundCue"/>, and how loud and at what pitch. Clips are
    /// CC0 sounds by Kenney (kenney.nl; see Resources/Sounds/Kenney-License.txt), loaded from
    /// Resources/Sounds. Snaps rise in pitch and volume with the combo intensity (1 to 1.6).
    /// </summary>
    public static class SoundBank
    {
        public const string Folder = "Sounds/";

        public static string ResourcePath(string clipName) => Folder + clipName;

        public static string[] ClipNames(SoundCue cue) => cue switch
        {
            SoundCue.Pick => new[] { "pluck_002" },
            SoundCue.Drop => new[] { "impactWood_light_000", "impactWood_light_001", "impactWood_light_002", "impactWood_light_003", "impactWood_light_004" },
            SoundCue.Near => new[] { "glass_001" },
            SoundCue.VeryClose => new[] { "glass_006" },
            SoundCue.Snap => new[] { "switch_002" },
            SoundCue.Win => new[] { "jingles_STEEL02" },
            _ => new[] { "click_003" }, // UiClick
        };

        /// <summary>Base loudness per cue: the near tones stay soft so they don't nag.</summary>
        static float BaseVolume(SoundCue cue) => cue switch
        {
            SoundCue.Near => 0.35f,
            SoundCue.VeryClose => 0.5f,
            SoundCue.Pick => 0.6f,
            SoundCue.Drop => 0.7f,
            SoundCue.UiClick => 0.5f,
            SoundCue.Win => 0.8f,
            _ => 0.75f, // Snap
        };

        public static float Pitch(SoundCue cue, float intensity) =>
            cue == SoundCue.Snap ? Mathf.Clamp(intensity, 1f, 1.6f) : 1f;

        public static float Volume(SoundCue cue, float intensity)
        {
            float v = BaseVolume(cue);
            if (cue == SoundCue.Snap) v *= 1f + 0.4f * (Mathf.Clamp(intensity, 1f, 1.6f) - 1f);
            return Mathf.Min(v, 1f);
        }
    }
}
