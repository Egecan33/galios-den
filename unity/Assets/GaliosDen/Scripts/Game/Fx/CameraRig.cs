using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// Third-person camera behind the hero. Trauma-based shake (Perlin, falls
    /// off quadratically), a field-of-view punch for crits, a wider framing for
    /// bosses and a slow orbit on the title screen. Shake obeys reduced motion.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0.7f, 3.1f, -4.9f);
        public Vector3 lookAhead = new Vector3(0, 1.25f, 3.2f);
        public float baseFov = 52f;

        private Camera _camera;
        private float _trauma;
        private float _fovKick;
        private float _fovVelocity;
        private float _wide;
        private float _wideTarget;
        private float _orbit;
        private float _seed;

        public bool ReducedMotion { get; set; }

        /// <summary>True on the title screen: the camera circles the hero.</summary>
        public bool Showcase { get; set; }

        public Camera Camera => _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.fieldOfView = baseFov;
            _seed = Random.value * 100f;
        }

        public void Shake(float amount)
        {
            if (ReducedMotion) return;
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void Punch(float degrees)
        {
            if (ReducedMotion) return;
            _fovVelocity -= degrees * 30f;
        }

        /// <summary>0 for a normal fight, 1 to frame a giant.</summary>
        public void Frame(float wide) => _wideTarget = Mathf.Clamp01(wide);

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.LookAt(target.position + lookAhead);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            _wide = Mathf.MoveTowards(_wide, _wideTarget, dt * 1.5f);
            var desiredOffset = offset + new Vector3(0.2f, 1.3f, -1.8f) * _wide;
            var focus = target.position + lookAhead + new Vector3(0, 0.9f, 1.0f) * _wide;

            if (Showcase)
            {
                _orbit += dt * 12f;
                var rot = Quaternion.Euler(0, 160f + Mathf.Sin(_orbit * Mathf.Deg2Rad * 3f) * 25f, 0);
                desiredOffset = rot * new Vector3(0, 1.6f, -4.2f);
                focus = target.position + new Vector3(0, 1.1f, 0);
            }

            var desired = target.position + desiredOffset;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-6f * dt));
            var look = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-8f * dt));

            // Field-of-view spring.
            float force = -180f * _fovKick - 16f * _fovVelocity;
            _fovVelocity += force * dt;
            _fovKick += _fovVelocity * dt;
            _camera.fieldOfView = baseFov + _fovKick + _wide * 4f;

            if (_trauma > 0)
            {
                float shake = _trauma * _trauma;
                float t = Time.unscaledTime * 22f;
                var jitter = new Vector3(
                    Mathf.PerlinNoise(_seed, t) - 0.5f,
                    Mathf.PerlinNoise(_seed + 1, t) - 0.5f,
                    Mathf.PerlinNoise(_seed + 2, t) - 0.5f) * 2f;
                transform.position += transform.right * jitter.x * 0.35f * shake + transform.up * jitter.y * 0.3f * shake;
                transform.Rotate(0, 0, jitter.z * 4f * shake, Space.Self);
                _trauma = Mathf.Max(0, _trauma - dt * 1.8f);
            }
        }
    }
}
