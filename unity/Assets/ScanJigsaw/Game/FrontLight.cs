using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Keeps a fill light (a directional light that isn't the key light) turned toward the
    /// textured fronts of the pieces still to be placed, so their fronts stay lit wherever they
    /// are turned. It casts no shadows; the key light from above does that.
    /// </summary>
    public sealed class FrontLight : MonoBehaviour
    {
        public InteractionController Interaction;

        /// <summary>How quickly the light swings to a new direction.</summary>
        public float Sharpness = 3f;

        Light _light;
        readonly List<Vector3> _fronts = new();

        /// <summary>
        /// Direction a light should travel to land on these fronts (world space): against their
        /// average. <paramref name="fallback"/> when there are none, or they point every which way.
        /// </summary>
        public static Vector3 Direction(List<Vector3> worldFronts, Vector3 fallback)
        {
            var sum = Vector3.zero;
            foreach (var f in worldFronts) sum += f.normalized;
            if (worldFronts.Count == 0 || sum.magnitude < 0.2f * worldFronts.Count) return fallback;
            return -sum.normalized;
        }

        void Awake()
        {
            _light = GetComponent<Light>();
            if (_light != null) _light.shadows = LightShadows.None;
        }

        void LateUpdate()
        {
            var cam = Interaction != null ? Interaction.Rig != null ? Interaction.Rig.Camera : null : Camera.main;
            var fallback = cam != null ? cam.transform.forward : transform.forward;
            _fronts.Clear();
            var session = Interaction != null ? Interaction.Session : null;
            if (session != null)
                foreach (var p in session.Pieces)
                    if (p != null && !p.Placed && p.FrontNormal != Vector3.zero) _fronts.Add(p.transform.rotation * p.FrontNormal);
            var dir = Direction(_fronts, fallback);
            var target = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.99f ? Vector3.forward : Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-Sharpness * Time.deltaTime));
        }
    }
}
