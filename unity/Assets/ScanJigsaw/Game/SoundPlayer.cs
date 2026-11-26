using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Plays the <see cref="SoundBank"/> clip for every <see cref="SoundHooks"/> cue, as 2D sound.
    /// Drops pick a random wooden tap and every sound gets a slight pitch wobble, so repeats
    /// don't sound mechanical. Snaps follow the combo intensity.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        /// <summary>Overall loudness (0 to 1).</summary>
        public float MasterVolume = 1f;

        readonly Dictionary<SoundCue, AudioClip[]> _clips = new();
        readonly List<AudioSource> _sources = new();

        void Awake()
        {
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                var names = SoundBank.ClipNames(cue);
                var clips = new List<AudioClip>();
                foreach (var n in names)
                {
                    var c = Resources.Load<AudioClip>(SoundBank.ResourcePath(n));
                    if (c != null) clips.Add(c);
                }
                _clips[cue] = clips.ToArray();
            }
            SoundHooks.PlayedWithIntensity += OnCue;
        }

        void OnDestroy() => SoundHooks.PlayedWithIntensity -= OnCue;

        void OnCue(SoundCue cue, float intensity)
        {
            if (!_clips.TryGetValue(cue, out var clips) || clips.Length == 0) return;
            var src = FreeSource();
            src.clip = clips[Random.Range(0, clips.Length)];
            src.pitch = SoundBank.Pitch(cue, intensity) * Random.Range(0.97f, 1.03f);
            src.volume = SoundBank.Volume(cue, intensity) * MasterVolume;
            src.Play();
        }

        /// <summary>A source that isn't playing, so overlapping sounds keep their own pitch.</summary>
        AudioSource FreeSource()
        {
            foreach (var s in _sources) if (!s.isPlaying) return s;
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            _sources.Add(src);
            return src;
        }
    }
}
