using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>A fixed camera placement: where it stands, what it looks at, and its vertical field of view.</summary>
    public readonly struct CameraPose
    {
        public CameraPose(Vector3 position, Vector3 focus, float fov)
        {
            Position = position;
            Focus = focus;
            Fov = fov;
            Aspect = 0f;
            WidensOnly = false;
        }

        /// <summary>
        /// A pose framed for one screen shape: <paramref name="fov"/> is the vertical
        /// field of view at <paramref name="aspect"/> (width over height), and on any
        /// other shape the pose keeps that width of view, so a taller phone shows
        /// more above and below instead of cropping the sides.
        /// </summary>
        public CameraPose(Vector3 position, Vector3 focus, float fov, float aspect)
        {
            Position = position;
            Focus = focus;
            Fov = fov;
            Aspect = aspect;
            WidensOnly = false;
        }

        /// <summary>
        /// As above, but only ever wider: on a screen narrower than <paramref name="aspect"/>
        /// the view opens up to keep the framed width, and on a wider one it keeps
        /// <paramref name="fov"/> so nothing is cropped top and bottom either.
        /// </summary>
        public CameraPose(Vector3 position, Vector3 focus, float fov, float aspect, bool widensOnly)
        {
            Position = position;
            Focus = focus;
            Fov = fov;
            Aspect = aspect;
            WidensOnly = widensOnly;
        }

        public Vector3 Position { get; }
        public Vector3 Focus { get; }
        public float Fov { get; }

        /// <summary>The screen shape <see cref="Fov"/> was set for, or 0 when the vertical field of view holds on every shape.</summary>
        public float Aspect { get; }

        /// <summary>The vertical field of view on a screen of <paramref name="aspect"/>.</summary>
        public float FovFor(float aspect)
        {
            if (Aspect <= 0f || aspect <= 0f) return Fov;
            if (WidensOnly && aspect >= Aspect) return Fov;
            float halfWidth = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Aspect;
            return Mathf.Clamp(2f * Mathf.Atan(halfWidth / aspect) * Mathf.Rad2Deg, 1f, 120f);
        }

        /// <summary>True when the pose never narrows below <see cref="Fov"/> on wide screens.</summary>
        public bool WidensOnly { get; }

        public bool IsSet => Fov > 0f;

        public Quaternion Rotation => Quaternion.LookRotation(Focus - Position);
    }

    /// <summary>
    /// Third-person camera behind the hero. Trauma-based shake (Perlin, falls
    /// off quadratically), a field-of-view punch for crits, a wider framing for
    /// bosses and a slow orbit on the title screen. A punch also leans in and a
    /// shake jolts back, on one spring, so a hit given and a hit taken feel
    /// unlike each other. All of it is laid over the framing each frame and
    /// taken off again before the next, so nothing is left behind. Shake obeys
    /// reduced motion.
    /// It can also leave the hero for a fixed <see cref="CameraPose"/> (the
    /// Hall, the heir picker, an event room) and come back, each move eased
    /// with smootherstep so it starts and lands softly.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0.7f, 3.1f, -4.9f);
        public Vector3 lookAhead = new Vector3(0, 1.25f, 3.2f);
        public float baseFov = 52f;

        [Header("Fight framing")]
        [Tooltip("The fight camera, higher and pitched down a little: the hero from behind in the bottom of the frame, the enemy clear above and beside them, the corridor beyond.")]
        public Vector3 fightOffset = new Vector3(0.7f, 3.75f, -4.65f);
        public Vector3 fightLookAhead = new Vector3(0.1f, 1.1f, 3.2f);
        public float fightFov = 58f;

        [Tooltip("How much lower the wide (boss) framing looks while fighting, so the hero's feet stay above the HUD's bottom band.")]
        public float fightWideDrop = 0.25f;

        private Camera _camera;
        private float _trauma;
        private float _fovKick;
        private float _fovVelocity;
        private float _lean;
        private float _leanVelocity;

        // Where the framing stands without the shake, the lean and the breath laid over it, and with them.
        private bool _laidOver;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector3 _shownPosition;

        /// <summary>Longest step the springs take at once: a dropped frame must not fling the camera.</summary>
        private const float SpringStep = 1f / 90f;
        private const float SpringMost = 0.25f;

        private float _wide;
        private float _wideTarget;
        private float _fight;
        private float _fightTarget;
        private float _orbit;
        private float _seed;

        /// <summary>Seconds a pose move takes unless the caller says otherwise.</summary>
        public const float DefaultMoveSeconds = 0.9f;

        /// <summary>A move longer than this is a cut (Hall to den): the camera jumps near and settles in.</summary>
        private const float CutDistance = 30f;
        private const float SettleBack = 1.6f;
        private const float SettleUp = 0.5f;

        private bool _posed;
        private CameraPose _pose;
        private float _move = 1f;
        private float _moveSeconds = DefaultMoveSeconds;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private float _fromFov;

        /// <summary>The Hall at dusk: the heir by the fire. Registered by the world's HallView.</summary>
        public CameraPose HallPose { get; set; }

        /// <summary>The children in a row before the den's mouth. Registered by the world's HallView.</summary>
        public CameraPose PickerPose { get; set; }

        /// <summary>True while the camera holds a fixed pose rather than following the hero.</summary>
        public bool Posed => _posed;

        /// <summary>True while a pose move or the return to the hero is still easing.</summary>
        public bool Moving => _move < 1f;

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
            _leanVelocity -= amount * 4.5f;
        }

        public void Punch(float degrees)
        {
            if (ReducedMotion) return;
            // Two answers to one blow do not add up: the stronger counts whole, the other a third.
            float push = degrees * 30f;
            float now = Mathf.Max(0f, -_fovVelocity);
            _fovVelocity = -(Mathf.Max(push, now) + Mathf.Min(push, now) / 3f);
            _leanVelocity = Mathf.Max(_leanVelocity, 0f) * 0.33f + degrees * 0.9f;
        }

        /// <summary>0 for a normal fight, 1 to frame a giant.</summary>
        public void Frame(float wide) => _wideTarget = Mathf.Clamp01(wide);

        /// <summary>How far back it was last asked to stand.</summary>
        public float Framed => _wideTarget;

        /// <summary>
        /// How far to the right of the hero's own line the fight framing sees, <paramref name="ahead"/> metres
        /// before the hero and a metre off the floor: where an enemy would touch the edge of this screen when the
        /// camera stands back by <paramref name="wide"/> (see <see cref="Frame"/>).
        /// </summary>
        public float FightEdge(float ahead, float wide)
        {
            wide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wide));
            var from = Vector3.LerpUnclamped(fightOffset, offset + new Vector3(0.2f, 1.3f, -1.8f), wide);
            var look = Vector3.LerpUnclamped(fightLookAhead, lookAhead + new Vector3(0, 0.9f - fightWideDrop, 1.0f), wide);
            float half = Mathf.Tan(Mathf.LerpUnclamped(fightFov, baseFov + 4f, wide) * 0.5f * Mathf.Deg2Rad) * _camera.aspect;
            var turn = Quaternion.LookRotation(look - from);
            var forward = turn * Vector3.forward;
            var right = turn * Vector3.right;
            var at = new Vector3(0f, 1f, ahead) - from;
            return (half * Vector3.Dot(at, forward) - Vector3.Dot(at, right)) / Mathf.Max(0.1f, right.x - half * forward.x);
        }

        /// <summary>
        /// Eases into the fight framing (or back to the walk's). <see cref="Frame"/>
        /// still widens from it toward the boss framing, so bosses, big enemies
        /// and the Giant pull-back keep working on top of it.
        /// </summary>
        public void Fight(bool on) => _fightTarget = on ? 1f : 0f;

        /// <summary>0 on the walk's framing, 1 on the fight's.</summary>
        public float Fighting => _fight;

        /// <summary>
        /// The shape the shots are framed for: the screen's, but never wider than the interface's column. A wide
        /// window shows the same picture in its middle and more of the den on both sides.
        /// </summary>
        private float Shape => Mathf.Min(_camera.aspect, UI.SafeArea.ColumnAspect);

        /// <summary>The field of view the follow framing wants before any punch.</summary>
        private float FollowFov => Mathf.LerpUnclamped(Mathf.Lerp(baseFov, fightFov, Mathf.SmoothStep(0f, 1f, _fight)), baseFov + 4f, Mathf.SmoothStep(0f, 1f, _wide));

        private System.Func<CameraPose> _live;
        private float _liveAspect;

        /// <summary>The same for a pose that depends on the window's shape: it is asked for again when the window changes.</summary>
        public void GoTo(System.Func<CameraPose> pose, float seconds = DefaultMoveSeconds)
        {
            GoTo(pose(), seconds);
            _live = pose;
            _liveAspect = _camera.aspect;
        }

        public void SnapTo(System.Func<CameraPose> pose)
        {
            SnapTo(pose());
            _live = pose;
            _liveAspect = _camera.aspect;
        }

        /// <summary>Eases to a fixed pose. Over a long distance it cuts close to the pose and settles the rest of the way.</summary>
        public void GoTo(CameraPose pose, float seconds = DefaultMoveSeconds)
        {
            if (!pose.IsSet) return;
            BeginMove(pose.Position, pose.Rotation, seconds);
            _live = null;
            _pose = pose;
            _posed = true;
        }

        public void ShowHall(float seconds = DefaultMoveSeconds) => GoTo(HallPose, seconds);

        public void ShowPicker(float seconds = DefaultMoveSeconds) => GoTo(PickerPose, seconds);

        /// <summary>Leaves any pose and eases back behind the hero (the dungeon framing).</summary>
        public void FollowTarget(float seconds = DefaultMoveSeconds)
        {
            if (!_posed) return;
            _posed = false;
            if (target == null)
            {
                _move = 1f;
                return;
            }

            BeginMove(target.position + offset, Quaternion.LookRotation(lookAhead - offset), seconds);
        }

        /// <summary>Jumps straight onto a pose with no easing.</summary>
        public void SnapTo(CameraPose pose)
        {
            if (!pose.IsSet) return;
            _live = null;
            _pose = pose;
            _posed = true;
            _move = 1f;
            _laidOver = false;
            transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            if (_camera != null) _camera.fieldOfView = pose.FovFor(Shape);
        }

        private void BeginMove(Vector3 goalPosition, Quaternion goalRotation, float seconds)
        {
            TakeOff();
            _fromPosition = transform.position;
            _fromRotation = transform.rotation;
            _fromFov = _camera != null ? _camera.fieldOfView : baseFov;
            if ((goalPosition - _fromPosition).sqrMagnitude > CutDistance * CutDistance)
            {
                // Too far to fly: start just behind and above the goal, then settle in.
                var back = goalRotation * Vector3.back;
                _fromPosition = goalPosition + back * SettleBack + Vector3.up * SettleUp;
                _fromRotation = goalRotation;
                transform.SetPositionAndRotation(_fromPosition, _fromRotation);
            }

            _moveSeconds = Mathf.Max(0.01f, seconds);
            _move = 0f;
        }

        private static float SmootherStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            _laidOver = false;
            transform.position = target.position + offset;
            transform.LookAt(target.position + lookAhead);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            TakeOff();
            if (_posed)
            {
                UpdatePose(dt);
                return;
            }

            if (target == null) return;

            _wide = Mathf.MoveTowards(_wide, _wideTarget, dt * 1.5f);
            _fight = Mathf.MoveTowards(_fight, _fightTarget, dt * 1.5f);
            // Near framing: the walk's, or the fight's when fighting. Wide framing: the boss's (looking a little lower in a fight).
            float fight = Mathf.SmoothStep(0f, 1f, _fight);
            float wide = Mathf.SmoothStep(0f, 1f, _wide);
            var nearOffset = Vector3.Lerp(offset, fightOffset, fight);
            var nearLook = Vector3.Lerp(lookAhead, fightLookAhead, fight);
            var wideOffset = offset + new Vector3(0.2f, 1.3f, -1.8f);
            var wideLook = lookAhead + new Vector3(0, 0.9f - fightWideDrop * fight, 1.0f);
            var desiredOffset = Vector3.LerpUnclamped(nearOffset, wideOffset, wide);
            var focus = target.position + Vector3.LerpUnclamped(nearLook, wideLook, wide);

            if (Showcase)
            {
                _orbit += dt * 12f;
                var rot = Quaternion.Euler(0, 160f + Mathf.Sin(_orbit * Mathf.Deg2Rad * 3f) * 25f, 0);
                desiredOffset = rot * new Vector3(0, 1.6f, -4.2f);
                focus = target.position + new Vector3(0, 1.1f, 0);
            }

            var desired = target.position + desiredOffset;
            if (_move < 1f)
            {
                // Returning from a pose: ease along a smootherstep onto the live follow framing.
                _move = Mathf.Min(1f, _move + dt / _moveSeconds);
                float e = SmootherStep(_move);
                transform.position = Vector3.Lerp(_fromPosition, desired, e);
                transform.rotation = Quaternion.Slerp(_fromRotation, Quaternion.LookRotation(focus - desired), e);
                _fovKick = Mathf.Lerp(_fromFov - FollowFov, 0f, e);
                _fovVelocity = 0f;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-6f * dt));
                var look = Quaternion.LookRotation(focus - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-8f * dt));
            }

            // Field-of-view spring.
            Spring(ref _fovKick, ref _fovVelocity, dt);
            _camera.fieldOfView = FollowFov + _fovKick;

            LayOver(dt, _move >= 1f && !Showcase);
        }

        private void UpdatePose(float dt)
        {
            if (_live != null && !Mathf.Approximately(_liveAspect, _camera.aspect))
            {
                _liveAspect = _camera.aspect;
                _pose = _live();
            }

            if (_move < 1f)
            {
                _move = Mathf.Min(1f, _move + dt / _moveSeconds);
                float e = SmootherStep(_move);
                transform.position = Vector3.Lerp(_fromPosition, _pose.Position, e);
                transform.rotation = Quaternion.Slerp(_fromRotation, _pose.Rotation, e);
                _camera.fieldOfView = Mathf.Lerp(_fromFov, _pose.FovFor(Shape), e);
            }
            else
            {
                transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
                _camera.fieldOfView = _pose.FovFor(Shape);
            }

            // A pose breathes very slightly, so a held menu shot never looks frozen.
            if (!ReducedMotion)
            {
                float t = Time.unscaledTime;
                transform.position += transform.right * (Mathf.Sin(t * 0.31f) * 0.03f) + transform.up * (Mathf.Sin(t * 0.43f + 1f) * 0.02f);
            }

            LayOver(dt, false);
        }

        /// <summary>Pulls a value back to rest with one soft overshoot, the same at any frame rate.</summary>
        private static void Spring(ref float value, ref float velocity, float dt)
        {
            float left = Mathf.Min(dt, SpringMost);
            while (left > 0f)
            {
                float step = Mathf.Min(left, SpringStep);
                velocity += (-180f * value - 16f * velocity) * step;
                value += velocity * step;
                left -= step;
            }
        }

        /// <summary>Back to the bare framing, unless something else has moved the camera since.</summary>
        private void TakeOff()
        {
            if (!_laidOver) return;
            _laidOver = false;
            if ((transform.position - _shownPosition).sqrMagnitude < 1e-8f) transform.SetPositionAndRotation(_restPosition, _restRotation);
        }

        /// <summary>Lays the shake, the lean and a slow breath over the framing of this frame.</summary>
        private void LayOver(float dt, bool breathe)
        {
            _restPosition = transform.position;
            _restRotation = transform.rotation;
            Spring(ref _lean, ref _leanVelocity, dt);
            if (ReducedMotion)
            {
                _trauma = 0f;
                _lean = 0f;
                _leanVelocity = 0f;
                return;
            }

            var right = _restRotation * Vector3.right;
            var up = _restRotation * Vector3.up;
            var position = _restPosition + _restRotation * Vector3.forward * _lean;
            if (breathe)
            {
                float calm = 1f - _trauma;
                float slow = Time.unscaledTime;
                position += right * (Mathf.Sin(slow * 0.37f) * 0.014f * calm) + up * (Mathf.Sin(slow * 0.52f + 1f) * 0.01f * calm);
            }

            var rotation = _restRotation;
            if (_trauma > 0f)
            {
                // Mostly the view that turns, a little the camera that moves: a jolt, not a slide.
                float shake = _trauma * _trauma;
                float t = Time.unscaledTime * 22f;
                float x = Mathf.PerlinNoise(_seed, t) * 2f - 1f;
                float y = Mathf.PerlinNoise(_seed + 11.3f, t) * 2f - 1f;
                float roll = Mathf.PerlinNoise(_seed + 23.7f, t) * 2f - 1f;
                position += right * (x * 0.14f * shake) + up * (y * 0.12f * shake);
                rotation *= Quaternion.Euler(y * 2.4f * shake, x * 2.4f * shake, roll * 3.2f * shake);
                _trauma = Mathf.Max(0f, _trauma - dt * 1.8f);
            }

            transform.SetPositionAndRotation(position, rotation);
            _shownPosition = transform.position;
            _laidOver = true;
        }
    }
}
