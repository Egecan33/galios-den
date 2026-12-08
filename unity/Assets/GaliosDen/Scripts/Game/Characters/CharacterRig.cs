using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>A damped spring: impulses kick it, it settles back to zero.</summary>
    public struct Spring
    {
        public float Value;
        public float Velocity;

        public void Kick(float impulse) => Velocity += impulse;

        public void Step(float dt, float stiffness, float damping)
        {
            float force = -stiffness * Value - damping * Velocity;
            Velocity += force * dt;
            Value += Velocity * dt;
        }
    }

    /// <summary>
    /// Procedural animation for a shape-built character. The model builder
    /// fills in the pivots; views drive poses (walk, windup) and fire
    /// reactions (swing, recoil, squash, flash). Everything runs in scaled
    /// time, so hitstop freezes the pose with the white flash on.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [Header("Pivots (set by the builder)")]
        public Transform body;
        public Transform head;
        public Transform weaponArm;
        public Transform offArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public readonly List<Transform> eyes = new List<Transform>();
        public readonly List<Transform> wobblers = new List<Transform>();

        [Tooltip("Where the timing ring and hit sparks are centred.")]
        public Transform focus;

        [Tooltip("Ring size relative to a person-sized enemy.")]
        public float ringScale = 1f;

        [Header("Character")]
        public float bobAmplitude = 0.04f;
        public float bobSpeed = 2.2f;
        public bool floating;
        public float facing = -1f; // -1 faces the camera (enemies), +1 faces away (hero)
        public Vector3 weaponRest = new Vector3(10, 0, 0);
        public Vector3 weaponRaised = new Vector3(-150, 0, 20);
        public Vector3 weaponStruck = new Vector3(70, 0, -10);

        /// <summary>0 at rest, 1 when fully wound up to strike.</summary>
        [Range(0, 1)] public float windup;

        /// <summary>Walk cycle weight; legs swing and the body bounces.</summary>
        [Range(0, 1)] public float walk;

        private MaterialPropertyBlock _block;
        private Renderer[] _renderers;
        private Vector3 _bodyBase;
        private Vector3 _bodyScale;
        private Vector3 _headBase;
        private Vector3 _offArmRest;
        private Spring _squash;
        private Spring _recoil;
        private Spring _swing;
        private Spring _shake;
        private float _phase;
        private float _walkTime;
        private float _flash;
        private Color _flashColor = Color.white;
        private float _nextBlink;
        private float _blinkTimer;
        private bool _ready;

        private const float SpringStep = 1f / 120f;

        public bool IsDead { get; private set; }

        public void Initialise()
        {
            _block = _block ?? new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (body != null)
            {
                _bodyBase = body.localPosition;
                _bodyScale = body.localScale;
            }

            if (head != null) _headBase = head.localPosition;
            if (offArm != null) _offArmRest = offArm.localEulerAngles;
            _phase = Random.value * 10f;
            _nextBlink = Random.Range(1.5f, 4f);
            _ready = true;
        }

        /// <summary>Squash on landing or impact; positive is wider and shorter.</summary>
        public void Squash(float amount) => _squash.Kick(amount * 18f);

        /// <summary>Knocked back away from its facing.</summary>
        public void Recoil(float amount) => _recoil.Kick(-amount * 14f);

        /// <summary>Lunges forward along its facing.</summary>
        public void Lunge(float amount) => _recoil.Kick(amount * 16f);

        /// <summary>Whips the weapon arm through a strike.</summary>
        public void Swing(float amount = 1f) => _swing.Kick(amount * 40f);

        /// <summary>A quick sideways shudder, e.g. for a dodge or a refusal.</summary>
        public void Shudder(float amount = 1f) => _shake.Kick(amount * 30f);

        public void Flash(Color color, float strength = 1f)
        {
            _flash = Mathf.Max(_flash, strength);
            _flashColor = color;
        }

        public void Blink() => _blinkTimer = 0.12f;

        private void Update()
        {
            if (!_ready || IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                ApplyFlash();
                return;
            }

            _phase += dt * bobSpeed;
            _walkTime += dt * 9f * walk;
            // Fixed substeps keep the stiff springs stable through hitches and fast-forward.
            for (float left = Mathf.Min(dt, 0.25f); left > 0f; left -= SpringStep)
            {
                float step = Mathf.Min(left, SpringStep);
                _squash.Step(step, 260f, 14f);
                _recoil.Step(step, 140f, 16f);
                _swing.Step(step, 120f, 13f);
                _shake.Step(step, 600f, 18f);
            }

            float bob = Mathf.Sin(_phase * Mathf.PI * 2f) * bobAmplitude * (floating ? 3f : 1f);
            float bounce = Mathf.Abs(Mathf.Sin(_walkTime)) * 0.08f * walk;

            if (body != null)
            {
                float s = Mathf.Clamp(_squash.Value, -0.35f, 0.35f);
                float breath = Mathf.Sin(_phase * Mathf.PI * 2f) * 0.015f;
                body.localScale = new Vector3(
                    _bodyScale.x * (1 + s + breath),
                    _bodyScale.y * (1 - s - breath),
                    _bodyScale.z * (1 + s + breath));
                body.localPosition = _bodyBase + new Vector3(_shake.Value * 0.05f, bob + bounce, 0);
                // Positive X tilts the top toward +Z: lean back from the facing while winding up,
                // into the facing while lunging.
                float lean = -windup * 14f * facing + _recoil.Value * 8f * facing;
                body.localEulerAngles = new Vector3(lean, 0, Mathf.Sin(_walkTime) * 3f * walk);
            }

            if (head != null)
            {
                head.localPosition = _headBase + new Vector3(0, Mathf.Sin((_phase + 0.2f) * Mathf.PI * 2f) * bobAmplitude * 0.4f, 0);
            }

            if (weaponArm != null)
            {
                var pose = Vector3.Lerp(weaponRest, weaponRaised, EaseOutBack(windup));
                pose = Vector3.LerpUnclamped(pose, weaponStruck, Mathf.Clamp(_swing.Value, -0.4f, 1.2f));
                weaponArm.localEulerAngles = pose;
            }

            if (offArm != null)
            {
                offArm.localEulerAngles = _offArmRest + new Vector3(Mathf.Sin(_walkTime) * 30f * walk, 0, 0);
            }

            if (leftLeg != null) leftLeg.localEulerAngles = new Vector3(Mathf.Sin(_walkTime) * 35f * walk, 0, 0);
            if (rightLeg != null) rightLeg.localEulerAngles = new Vector3(-Mathf.Sin(_walkTime) * 35f * walk, 0, 0);

            // Lunge (positive) moves along the facing, recoil (negative) away from it.
            transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, _recoil.Value * 0.25f * facing);

            for (int i = 0; i < wobblers.Count; i++)
            {
                var w = wobblers[i];
                if (w == null) continue;
                w.localEulerAngles = new Vector3(Mathf.Sin(_phase * 6.2f + i) * 12f, 0, Mathf.Cos(_phase * 5.1f + i) * 12f);
            }

            UpdateBlink(dt);
            _flash = Mathf.MoveTowards(_flash, 0, dt * 7f);
            ApplyFlash();
        }

        private void UpdateBlink(float dt)
        {
            if (eyes.Count == 0) return;
            _nextBlink -= dt;
            if (_nextBlink <= 0)
            {
                Blink();
                _nextBlink = Random.Range(2f, 5f);
            }

            _blinkTimer -= dt;
            float open = _blinkTimer > 0 ? 0.12f : 1f;
            foreach (var eye in eyes)
            {
                if (eye == null) continue;
                var s = eye.localScale;
                eye.localScale = new Vector3(s.x, Mathf.MoveTowards(s.y, s.x * open, dt * 30f), s.z);
            }
        }

        private void ApplyFlash()
        {
            if (_renderers == null) return;
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(FlashId, _flash);
                _block.SetColor(FlashColorId, _flashColor);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>Breaks the character into flying pieces that tumble and shrink away.</summary>
        public void Shatter(Vector3 push, float force = 5f)
        {
            if (IsDead) return;
            IsDead = true;
            _flash = 0;
            ApplyFlash();

            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name == "BlobShadow") continue;
                var piece = r.transform;
                var debris = piece.gameObject.AddComponent<Debris>();
                var outward = (piece.position - transform.position - Vector3.up * 0.5f).normalized;
                debris.Launch(
                    (outward + push.normalized * 0.8f + Vector3.up * 0.9f).normalized * Random.Range(force * 0.6f, force * 1.2f),
                    Random.insideUnitSphere * 720f);
                piece.SetParent(null, true);
            }

            Destroy(gameObject);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }

    /// <summary>A loose piece of a shattered character: falls, spins, shrinks and is gone.</summary>
    public sealed class Debris : MonoBehaviour
    {
        private Vector3 _velocity;
        private Vector3 _spin;
        private Vector3 _scale;
        private float _life;
        private const float Lifetime = 0.9f;

        public void Launch(Vector3 velocity, Vector3 spin)
        {
            _velocity = velocity;
            _spin = spin;
            _scale = transform.lossyScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life += dt;
            _velocity += Physics.gravity * 1.4f * dt;
            transform.position += _velocity * dt;
            if (transform.position.y < 0.05f)
            {
                transform.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
                _velocity = new Vector3(_velocity.x * 0.6f, Mathf.Abs(_velocity.y) * 0.35f, _velocity.z * 0.6f);
            }

            transform.Rotate(_spin * dt, Space.World);
            float k = 1f - Mathf.Clamp01((_life - Lifetime * 0.5f) / (Lifetime * 0.5f));
            transform.localScale = _scale * k;
            if (_life >= Lifetime) Destroy(gameObject);
        }
    }
}
