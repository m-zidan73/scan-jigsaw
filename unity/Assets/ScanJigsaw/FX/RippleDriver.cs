using UnityEngine;

namespace ScanJigsaw.FX
{
    /// <summary>
    /// Drives the ripple in the Piece shader: a light band that spreads from a snap point over
    /// all placed pieces. Keep one in the scene; it feeds the shader the current time.
    /// </summary>
    public sealed class RippleDriver : MonoBehaviour
    {
        public const float BaseSpeed = 1.2f;
        public const float Width = 0.08f;

        static readonly int OriginId = Shader.PropertyToID("_RippleOrigin");
        static readonly int StartId = Shader.PropertyToID("_RippleStartTime");
        static readonly int NowId = Shader.PropertyToID("_RippleNow");
        static readonly int SpeedId = Shader.PropertyToID("_RippleSpeed");
        static readonly int WidthId = Shader.PropertyToID("_RippleWidth");
        static readonly int StrengthId = Shader.PropertyToID("_RippleStrength");

        public static void Trigger(Vector3 origin, float speedScale = 1f, float strength = 1f)
        {
            Shader.SetGlobalVector(OriginId, origin);
            Shader.SetGlobalFloat(StartId, Time.time);
            Shader.SetGlobalFloat(NowId, Time.time);
            Shader.SetGlobalFloat(SpeedId, BaseSpeed * speedScale);
            Shader.SetGlobalFloat(WidthId, Width);
            Shader.SetGlobalFloat(StrengthId, strength);
        }

        /// <summary>Sets the ripple directly at a given age, for previews and tests.</summary>
        public static void SetFrozen(Vector3 origin, float ageSeconds, float speedScale = 1f)
        {
            Shader.SetGlobalVector(OriginId, origin);
            Shader.SetGlobalFloat(StartId, 0f);
            Shader.SetGlobalFloat(NowId, ageSeconds);
            Shader.SetGlobalFloat(SpeedId, BaseSpeed * speedScale);
            Shader.SetGlobalFloat(WidthId, Width);
            Shader.SetGlobalFloat(StrengthId, 1f);
        }

        void Awake() => Shader.SetGlobalFloat(SpeedId, 0f);

        void Update() => Shader.SetGlobalFloat(NowId, Time.time);
    }
}
