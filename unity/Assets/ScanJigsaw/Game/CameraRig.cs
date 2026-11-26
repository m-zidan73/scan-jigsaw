using UnityEngine;

namespace ScanJigsaw.Game
{
    public enum CameraMove { Orbit, Pan, Zoom, Frame }

    /// <summary>
    /// Smoothed puzzle camera. It keeps a target pose (position, yaw, pitch) and glides the real
    /// camera toward it, which gives zoom and orbit their "gliding" feel. Orbit turns the camera
    /// around a chosen point without re-centring it, so the point under the cursor stays put.
    /// Input arrives from <see cref="InteractionController"/>; this class only moves the camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public float Sensitivity = 0.2f;
        public bool InvertY;
        public float Sharpness = 12f;
        public float ZoomStep = 0.15f;
        public float MinDistance = 0.15f;
        public float MaxDistance = 8f;
        public float MinPitch = 5f;
        public float MaxPitch = 85f;
        public float MinHeight = 0.05f;

        /// <summary>Small marker shown at the orbit centre while orbiting.</summary>
        public Transform PivotMarker;

        Camera _cam;
        Vector3 _targetPos;
        float _targetYaw, _targetPitch;
        float _yaw, _pitch;
        Vector3 _pivot;
        float _panDepth = 2f;
        bool _orbiting;

        /// <summary>
        /// Raised when the player (or the game) moves the camera: Orbit with the degrees turned,
        /// Pan with the metres moved, Zoom with the scroll sign (+1 in, -1 out), Frame with 0.
        /// </summary>
        public event System.Action<CameraMove, float> Moved;

        public Camera Camera => _cam != null ? _cam : (_cam = GetComponent<Camera>());
        public Vector3 Pivot => _pivot;

        /// <summary>Where the camera will look once it settles (framing keeps this direction).</summary>
        public Vector3 TargetForward => Quaternion.Euler(_targetPitch, _targetYaw, 0f) * Vector3.forward;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.nearClipPlane = 0.01f;
            SyncToTransform();
            if (PivotMarker == null) PivotMarker = CreateMarker();
            PivotMarker.gameObject.SetActive(false);
        }

        /// <summary>Adopts the camera's current transform as the target pose (no jump).</summary>
        public void SyncToTransform()
        {
            var e = transform.eulerAngles;
            _yaw = _targetYaw = e.y;
            _pitch = _targetPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), MinPitch, MaxPitch);
            _targetPos = transform.position - _nudgeApplied;
        }

        public void BeginOrbit(Vector3 pivot)
        {
            _pivot = pivot;
            _orbiting = true;
            PivotMarker.position = pivot;
            float d = Vector3.Distance(_targetPos, pivot);
            PivotMarker.localScale = Vector3.one * Mathf.Clamp(d * 0.012f, 0.004f, 0.05f);
            PivotMarker.gameObject.SetActive(true);
        }

        public void EndOrbit()
        {
            _orbiting = false;
            PivotMarker.gameObject.SetActive(false);
        }

        public void Orbit(Vector2 mouseDelta)
        {
            float newYaw = _targetYaw + mouseDelta.x * Sensitivity;
            float newPitch = Mathf.Clamp(_targetPitch - mouseDelta.y * Sensitivity * (InvertY ? -1f : 1f), MinPitch, MaxPitch);
            _targetPos = CameraMath.OrbitAround(_targetPos, _targetYaw, _targetPitch, _pivot, newYaw, newPitch);
            float turned = Mathf.Abs(Mathf.DeltaAngle(_targetYaw, newYaw)) + Mathf.Abs(newPitch - _targetPitch);
            _targetYaw = newYaw;
            _targetPitch = newPitch;
            ClampHeight();
            if (turned > 0f) Moved?.Invoke(CameraMove.Orbit, turned);
        }

        /// <summary>Starts a pan that keeps the grabbed point (at this camera distance) under the cursor.</summary>
        public void BeginPan(float depth) => _panDepth = Mathf.Max(depth, 0.05f);

        public void Pan(Vector2 mouseDelta)
        {
            var rotation = Quaternion.Euler(_targetPitch, _targetYaw, 0f);
            var before = _targetPos;
            _targetPos = CameraMath.Pan(_targetPos, rotation, mouseDelta, _panDepth, Camera.fieldOfView, Camera.pixelHeight);
            ClampHeight();
            float moved = Vector3.Distance(before, _targetPos);
            if (moved > 0f) Moved?.Invoke(CameraMove.Pan, moved);
        }

        public void ZoomAt(Vector3 point, float scrollSign)
        {
            _targetPos = CameraMath.ZoomToward(_targetPos, point, scrollSign, ZoomStep, MinDistance, MaxDistance);
            ClampHeight();
            if (scrollSign != 0f) Moved?.Invoke(CameraMove.Zoom, Mathf.Sign(scrollSign));
        }

        /// <summary>Points the camera at the bounds from the current direction, far enough to fit them.</summary>
        public void Frame(Bounds b)
        {
            var rotation = Quaternion.Euler(_targetPitch, _targetYaw, 0f);
            float radius = b.extents.magnitude;
            float distance = radius / Mathf.Sin(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _targetPos = b.center - rotation * Vector3.forward * Mathf.Min(distance, MaxDistance);
            ClampHeight();
            Moved?.Invoke(CameraMove.Frame, 0f);
        }

        void ClampHeight()
        {
            if (_targetPos.y < MinHeight) _targetPos.y = MinHeight;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _yaw = CameraMath.DampAngle(_yaw, _targetYaw, Sharpness, dt);
            _pitch = CameraMath.DampAngle(_pitch, _targetPitch, Sharpness, dt);
            var pos = CameraMath.Damp(transform.position - _nudgeApplied, _targetPos, Sharpness, dt);
            _nudgeApplied = NudgeOffset();
            transform.SetPositionAndRotation(pos + _nudgeApplied, Quaternion.Euler(_pitch, _yaw, 0f));
            if (_orbiting)
            {
                float d = Vector3.Distance(pos, _pivot);
                PivotMarker.localScale = Vector3.one * Mathf.Clamp(d * 0.012f, 0.004f, 0.05f);
            }
        }

        static Transform CreateMarker()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Orbit Pivot";
            Object.Destroy(go.GetComponent<Collider>());
            var shader = Shader.Find("ScanJigsaw/Piece");
            if (shader != null)
            {
                var m = new Material(shader);
                m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.5f));
                m.SetFloat("_Glow", 1.5f);
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        // Snap nudge: a short push toward a point (see CameraNudge), added on top of the smoothed
        // pose. LateUpdate takes the last offset off before smoothing, so orbit, pan, zoom and
        // the rig's real position never see it, and it ends at exactly zero.
        Vector3 _nudgeApplied, _nudgeFull;
        float _nudgeStart = -10f;

        /// <summary>Pushes the camera toward <paramref name="towardPoint"/> by <paramref name="strength"/> of the distance, then eases back.</summary>
        public void Nudge(Vector3 towardPoint, float strength)
        {
            if (Time.unscaledTime - _nudgeStart < CameraNudge.TotalSeconds) return; // one at a time, no jumps
            _nudgeStart = Time.unscaledTime;
            _nudgeFull = CameraNudge.Offset(transform.position - _nudgeApplied, towardPoint, strength, CameraNudge.InSeconds);
        }

        Vector3 NudgeOffset() => _nudgeFull * CameraNudge.Curve(Time.unscaledTime - _nudgeStart);
    }
}
