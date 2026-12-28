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
    /// A part that hangs off the body and lags behind it: a cape, a plume, a
    /// coat tail. It sways a little on its own and is thrown by the body's
    /// lunges, recoils and steps through a spring of its own.
    /// </summary>
    public sealed class SwayBone
    {
        public Transform Bone;
        public Quaternion Rest;

        /// <summary>Degrees of idle sway.</summary>
        public float Amplitude;

        /// <summary>Idle sway cycles per second.</summary>
        public float Frequency;

        /// <summary>Degrees the bone trails per unit of body motion; 0 ignores the body.</summary>
        public float Inertia;

        public float Seed;
        public Spring Pitch;
        public Spring Roll;
    }

    /// <summary>
    /// What an action clip adds on top of the idle pose this frame. All zero
    /// means "no action"; weights blend a pose in, offsets add to it.
    /// </summary>
    public struct RigPose
    {
        /// <summary>Added to the rig's local position, in metres.</summary>
        public Vector3 Root;

        /// <summary>Turns the whole rig, in degrees (a spin).</summary>
        public float RootYaw;

        /// <summary>Added to the body's lean, yaw and roll, in degrees.</summary>
        public Vector3 BodyEuler;

        /// <summary>0 stands, 1 is a deep crouch: the hips drop and the legs fold.</summary>
        public float Crouch;

        public Vector3 HeadEuler;
        public Vector3 Weapon;
        public float WeaponWeight;

        /// <summary>Added to the weapon arm after blending, in degrees (a tremor).</summary>
        public Vector3 WeaponAdd;
        public Vector3 Off;
        public float OffWeight;
        public Vector3 LeftLeg;
        public Vector3 RightLeg;

        /// <summary>A wind-up the clip asks for; the rig uses the larger of this and the view's.</summary>
        public float Windup;
    }

    /// <summary>Plays short action clips on a rig; the rig ticks it before writing its pose.</summary>
    public abstract class RigActions
    {
        /// <summary>Advances the clip and writes <see cref="CharacterRig.act"/>. Must not allocate.</summary>
        public abstract void Tick(CharacterRig rig, float dt);
    }

    /// <summary>
    /// Procedural animation for a shape-built character. The model builder
    /// fills in the pivots; views drive poses (walk, windup) and fire
    /// reactions (swing, recoil, squash, flash). Everything runs in scaled
    /// time, so hitstop freezes the pose with the white flash on. The idle
    /// life fields (breathing, look-around, weight shift, sway bones) are off
    /// for enemies and switched on by the hero builder.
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
        public readonly List<SwayBone> sways = new List<SwayBone>();

        [Tooltip("Where the timing ring and hit sparks are centred.")]
        public Transform focus;

        [Tooltip("Ring size relative to a person-sized enemy.")]
        public float ringScale = 1f;

        [Header("Resting tint (optional)")]
        [Tooltip("A flash that never fades: ghosts and glass sit partly washed toward restFlashColor. 0 = off.")]
        [Range(0f, 1f)] public float restFlash;
        public Color restFlashColor = Color.white;

        [Header("Anchors for combat views (optional)")]
        [Tooltip("The business end of the weapon: blade tip, axe head, bolt, jaw. Null when there is none.")]
        public Transform weaponTip;

        [Tooltip("Where spells, thrown bombs and volleys leave from. Null when the enemy casts nothing.")]
        public Transform castOrigin;

        [Tooltip("The glowing spot a Weak Spot challenge opens on (a core, a pupil). Null when there is none.")]
        public Transform weakSpot;

        [Header("Character")]
        public float bobAmplitude = 0.04f;
        public float bobSpeed = 2.2f;
        public bool floating;
        public float facing = -1f; // -1 faces the camera (enemies), +1 faces away (hero)
        public Vector3 weaponRest = new Vector3(10, 0, 0);
        public Vector3 weaponRaised = new Vector3(-150, 0, 20);
        public Vector3 weaponStruck = new Vector3(70, 0, -10);

        [Header("Idle life (heroes)")]
        [Tooltip("Breaths per second; 0 breathes with the bob, as enemies do.")]
        public float breathRate;

        [Tooltip("How much the chest swells on a breath.")]
        public float breathDepth = 0.015f;

        [Tooltip("Degrees the head wanders while idle; 0 keeps it still.")]
        public float lookAround;

        /// <summary>
        /// Where the figure looks, in degrees to its own right: the head turns
        /// there over whatever else it is doing (the hero's glance at a foe
        /// that has stepped out to the side). 0 looks ahead.
        /// </summary>
        [System.NonSerialized] public float gaze;

        /// <summary>How far the eyes are closed, 0 open to 1 shut: a statue asleep, a glance lowered. A blink still goes over it. Set by the scenes.</summary>
        [System.NonSerialized] public float eyelids;

        private bool _gazing;

        [Tooltip("Metres of slow side-to-side weight shift; 0 stands still.")]
        public float weightShift;

        [Tooltip("Degrees the upper body leans forward for good, e.g. an old back.")]
        public float hunch;

        [Tooltip("When set, the off arm lifts towards offArmGuard while bracing (a shield coming up).")]
        public bool guardWithOffArm;

        public Vector3 offArmGuard;

        /// <summary>Action clips (parry, dodge, slash…); null for enemies.</summary>
        public RigActions actions;

        /// <summary>The action layer's output for this frame, written by <see cref="actions"/>.</summary>
        [System.NonSerialized] public RigPose act;

        /// <summary>0 at rest, 1 when fully wound up to strike.</summary>
        [Range(0, 1)] public float windup;

        /// <summary>Walk cycle weight; legs swing and the body bounces.</summary>
        [Range(0, 1)] public float walk;

        private MaterialPropertyBlock _block;
        private Renderer[] _renderers;
        private Vector3 _bodyBase;
        private Vector3 _bodyScale;
        private Vector3 _headBase;
        private Quaternion _headRest = Quaternion.identity;
        private Vector3 _offArmRest;
        private Quaternion _offArmRestRotation = Quaternion.identity;
        private Spring _squash;
        private Spring _recoil;
        private Spring _swing;
        private Spring _shake;
        private float _phase;
        private float _walkTime;
        private float _breath;
        private float _shift;
        private float _flash;
        private float _appliedFlash = -1f;
        private Color _flashColor = Color.white;
        private float _nextBlink;
        private float _blinkTimer;
        private float _nextGlance;
        private Vector2 _glance;
        private Vector2 _look;
        private Vector3 _rootBase;
        private Vector3 _leftLegBase;
        private Vector3 _rightLegBase;
        private bool _ready;

        // How the action layer moved the body over the last frame: what hangs off it lags behind.
        private Vector3 _dragRoot;
        private Vector2 _dragTurn;
        private float _dragPitch;
        private float _dragRoll;

        private const float SpringStep = 1f / 120f;
        private const float SwayStiffness = 70f;
        private const float SwayDamping = 7f;

        public bool IsDead { get; private set; }

        /// <summary>World position of <see cref="weaponTip"/>, or the focus when there is none.</summary>
        public Vector3 WeaponTipPosition => weaponTip != null ? weaponTip.position : FocusPosition;

        /// <summary>World position of <see cref="castOrigin"/>, else the weapon tip, else the focus.</summary>
        public Vector3 CastOriginPosition => castOrigin != null ? castOrigin.position : WeaponTipPosition;

        /// <summary>World position of <see cref="weakSpot"/>, or the focus when there is none.</summary>
        public Vector3 WeakSpotPosition => weakSpot != null ? weakSpot.position : FocusPosition;

        private Vector3 FocusPosition => focus != null ? focus.position : transform.position + Vector3.up;

        /// <summary>Picks up renderers added after <see cref="Initialise"/> (props, shards), so they flash too.</summary>
        public void RefreshRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _appliedFlash = -1f;
        }

        public void Initialise()
        {
            _block = _block ?? new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (body != null)
            {
                _bodyBase = body.localPosition;
                _bodyScale = body.localScale;
            }

            if (head != null)
            {
                _headBase = head.localPosition;
                _headRest = head.localRotation;
            }

            if (offArm != null)
            {
                _offArmRest = offArm.localEulerAngles;
                _offArmRestRotation = offArm.localRotation;
            }

            for (int i = 0; i < sways.Count; i++)
            {
                if (sways[i].Bone != null) sways[i].Rest = sways[i].Bone.localRotation;
            }

            _rootBase = transform.localPosition;
            if (leftLeg != null) _leftLegBase = leftLeg.localPosition;
            if (rightLeg != null) _rightLegBase = rightLeg.localPosition;

            _phase = Random.value * 10f;
            _breath = Random.value;
            _shift = Random.value * 10f;
            _nextBlink = Random.Range(1.5f, 4f);
            _nextGlance = Random.Range(0.5f, 2f);
            _appliedFlash = -1f;
            _ready = true;
        }

        /// <summary>Adds a hanging part that lags behind the body; call before <see cref="Initialise"/>.</summary>
        public void AddSway(Transform bone, float amplitude, float frequency, float inertia)
        {
            if (bone == null) return;
            sways.Add(new SwayBone
            {
                Bone = bone,
                Rest = bone.localRotation,
                Amplitude = amplitude,
                Frequency = frequency,
                Inertia = inertia,
                Seed = sways.Count * 1.7f + bone.localPosition.x * 3f,
            });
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

        private void Update() => Tick(Time.deltaTime);

        /// <summary>
        /// Advances the animation by <paramref name="dt"/> seconds. The game
        /// calls it every frame; the editor gallery steps it by hand.
        /// Allocates nothing.
        /// </summary>
        public void Tick(float dt)
        {
            if (!_ready || IsDead) return;
            if (dt <= 0f)
            {
                ApplyFlash();
                return;
            }

            _phase += dt * bobSpeed;
            _walkTime += dt * 9f * walk;
            _breath += dt * breathRate;
            _shift += dt;
            // Fixed substeps keep the stiff springs stable through hitches and fast-forward.
            float bodyDrive = 0f;
            for (float left = Mathf.Min(dt, 0.25f); left > 0f; left -= SpringStep)
            {
                float step = Mathf.Min(left, SpringStep);
                _squash.Step(step, 260f, 14f);
                _recoil.Step(step, 140f, 16f);
                _swing.Step(step, 120f, 13f);
                _shake.Step(step, 600f, 18f);
                if (sways.Count > 0) StepSways(step);
            }

            if (actions != null)
            {
                actions.Tick(this, dt);
                if (sways.Count > 0) Drag(dt);
            }

            float windupNow = Mathf.Max(windup, act.Windup);

            float bob = Mathf.Sin(_phase * Mathf.PI * 2f) * bobAmplitude * (floating ? 3f : 1f);
            float bounce = Mathf.Abs(Mathf.Sin(_walkTime)) * 0.08f * walk;
            float shift = weightShift > 0f ? Mathf.Sin(_shift * 0.21f * Mathf.PI * 2f) : 0f;
            // The weight rests on one leg for a while, then goes over to the other.
            shift *= 1.5f - 0.5f * shift * shift;

            if (body != null)
            {
                float s = Mathf.Clamp(_squash.Value, -0.35f, 0.35f);
                if (breathRate > 0f)
                {
                    // A slow breath: the chest swells and lifts a little rather than squashing.
                    float breath = (Mathf.Sin(_breath * Mathf.PI * 2f) * 0.5f + 0.5f) * breathDepth;
                    body.localScale = new Vector3(
                        _bodyScale.x * (1 + s + breath * 0.6f),
                        _bodyScale.y * (1 - s + breath * 0.35f),
                        _bodyScale.z * (1 + s + breath));
                }
                else
                {
                    float breath = Mathf.Sin(_phase * Mathf.PI * 2f) * breathDepth;
                    body.localScale = new Vector3(
                        _bodyScale.x * (1 + s + breath),
                        _bodyScale.y * (1 - s - breath),
                        _bodyScale.z * (1 + s + breath));
                }

                body.localPosition = _bodyBase + new Vector3(_shake.Value * 0.05f + shift * weightShift, bob + bounce - act.Crouch * _bodyBase.y * 0.3f, 0);
                // Positive X tilts the top toward +Z: lean back from the facing while winding up,
                // into the facing while lunging.
                float lean = (hunch - windupNow * 14f + _recoil.Value * 8f) * facing;
                float roll = Mathf.Sin(_walkTime) * 3f * walk + shift * weightShift * 60f;
                body.localEulerAngles = new Vector3(lean + act.BodyEuler.x, act.BodyEuler.y, roll + act.BodyEuler.z);
                bodyDrive = lean;
            }

            if (head != null)
            {
                head.localPosition = _headBase + new Vector3(0, Mathf.Sin((_phase + 0.2f) * Mathf.PI * 2f) * bobAmplitude * 0.4f, 0);
                if (lookAround > 0f) UpdateLook(dt, bodyDrive);
                else if (gaze != 0f || _gazing)
                {
                    // A rig that never glances about still turns its head to a foe.
                    head.localRotation = _headRest * Quaternion.Euler(act.HeadEuler.x, act.HeadEuler.y + gaze, act.HeadEuler.z);
                    _gazing = gaze != 0f;
                }
            }

            if (weaponArm != null)
            {
                var pose = Vector3.Lerp(weaponRest, weaponRaised, EaseOutBack(windupNow));
                pose = Vector3.LerpUnclamped(pose, weaponStruck, Mathf.Clamp(_swing.Value, -0.4f, 1.2f));
                if (act.WeaponWeight > 0f) pose = Vector3.Lerp(pose, act.Weapon, act.WeaponWeight);
                weaponArm.localEulerAngles = pose + act.WeaponAdd;
            }

            if (offArm != null)
            {
                var swing = new Vector3(Mathf.Sin(_walkTime) * 30f * walk, 0, 0);
                if (guardWithOffArm)
                {
                    float guard = Mathf.Clamp01(windupNow * 2.5f);
                    var raised = Quaternion.Slerp(_offArmRestRotation, Quaternion.Euler(offArmGuard), guard * guard * (3f - 2f * guard));
                    offArm.localRotation = raised * Quaternion.Euler(swing * (1f - guard));
                }
                else
                {
                    offArm.localEulerAngles = _offArmRest + swing;
                }

                if (act.OffWeight > 0f) offArm.localRotation = Quaternion.Slerp(offArm.localRotation, Quaternion.Euler(act.Off), act.OffWeight);
            }

            // A weight shift bends the free leg a touch, so the stance is never a statue.
            float legShift = -shift * weightShift * 90f;
            if (leftLeg != null) leftLeg.localEulerAngles = new Vector3(Mathf.Sin(_walkTime) * 35f * walk, 0, legShift) + act.LeftLeg;
            if (rightLeg != null) rightLeg.localEulerAngles = new Vector3(-Mathf.Sin(_walkTime) * 35f * walk, 0, legShift) + act.RightLeg;

            if (actions != null)
            {
                // A crouch drops the hips; the legs shorten so the feet stay on the floor.
                float drop = act.Crouch * _bodyBase.y * 0.3f;
                Fold(leftLeg, _leftLegBase, drop);
                Fold(rightLeg, _rightLegBase, drop);
                transform.localPosition = _rootBase + act.Root + new Vector3(0, 0, _recoil.Value * 0.25f * facing);
                transform.localRotation = Quaternion.Euler(0, act.RootYaw, 0);
            }
            else
            {
                // Lunge (positive) moves along the facing, recoil (negative) away from it.
                transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, _recoil.Value * 0.25f * facing);
            }

            for (int i = 0; i < wobblers.Count; i++)
            {
                var w = wobblers[i];
                if (w == null) continue;
                w.localEulerAngles = new Vector3(Mathf.Sin(_phase * 6.2f + i) * 12f, 0, Mathf.Cos(_phase * 5.1f + i) * 12f);
            }

            for (int i = 0; i < sways.Count; i++)
            {
                var sway = sways[i];
                if (sway.Bone == null) continue;
                sway.Bone.localRotation = sway.Rest * Quaternion.Euler(sway.Pitch.Value, 0, sway.Roll.Value);
            }

            UpdateBlink(dt);
            _flash = Mathf.MoveTowards(_flash, 0, dt * 7f);
            ApplyFlash();
        }

        /// <summary>
        /// Follow-through for a figure with action clips: a dash throws the
        /// cape back, a sidestep leaves it on the far side, a fall lifts it
        /// and a spin flares it out.
        /// </summary>
        private void Drag(float dt)
        {
            var moved = (act.Root - _dragRoot) / dt;
            float turned = (Mathf.DeltaAngle(_dragTurn.x, act.RootYaw) + act.BodyEuler.y - _dragTurn.y) / dt;
            _dragRoot = act.Root;
            _dragTurn = new Vector2(act.RootYaw, act.BodyEuler.y);
            _dragPitch = Mathf.Clamp(moved.z * 11f + Mathf.Max(0f, -moved.y) * 12f + Mathf.Abs(turned) * 0.035f, -14f, 70f);
            _dragRoll = Mathf.Clamp(-moved.x * 8f + turned * 0.05f, -65f, 65f);
        }

        /// <summary>
        /// Each sway bone chases a target made of its own slow idle wave plus
        /// how hard the body is moving: a lunge throws capes back, a recoil
        /// throws them forward, walking keeps them streaming behind.
        /// </summary>
        private void StepSways(float step)
        {
            float t = _shift;
            float motion = -_recoil.Velocity * 0.9f + walk * 10f + Mathf.Sin(_walkTime * 2f) * walk * 4f + windup * 6f + _dragPitch;
            float side = -_shake.Velocity * 0.6f + Mathf.Sin(_walkTime) * walk * 5f + _dragRoll;
            for (int i = 0; i < sways.Count; i++)
            {
                var sway = sways[i];
                float wave = t * sway.Frequency * Mathf.PI * 2f + sway.Seed;
                float pitchTarget = Mathf.Sin(wave) * sway.Amplitude + motion * sway.Inertia * facing;
                float rollTarget = Mathf.Sin(wave * 0.77f + 1.3f) * sway.Amplitude * 0.7f + side * sway.Inertia;
                sway.Pitch.Velocity += (SwayStiffness * (pitchTarget - sway.Pitch.Value) - SwayDamping * sway.Pitch.Velocity) * step;
                sway.Pitch.Value += sway.Pitch.Velocity * step;
                sway.Roll.Velocity += (SwayStiffness * (rollTarget - sway.Roll.Value) - SwayDamping * sway.Roll.Velocity) * step;
                sway.Roll.Value += sway.Roll.Velocity * step;
            }
        }

        /// <summary>The head glances somewhere new every few seconds and eases there.</summary>
        private void UpdateLook(float dt, float bodyLean)
        {
            _nextGlance -= dt;
            if (_nextGlance <= 0f)
            {
                _nextGlance = Random.Range(1.4f, 3.6f);
                _glance = Random.value < 0.35f
                    ? Vector2.zero
                    : new Vector2(Random.Range(-0.35f, 0.35f) * lookAround, Random.Range(-1f, 1f) * lookAround);
            }

            // Frame-rate independent easing; a wind-up snaps the eyes front.
            var target = windup > 0.05f ? Vector2.zero : _glance;
            float k = 1f - Mathf.Exp(-dt * (windup > 0.05f ? 14f : 3.2f));
            _look = Vector2.Lerp(_look, target, k);
            head.localRotation = _headRest * Quaternion.Euler(_look.x - bodyLean * 0.35f + act.HeadEuler.x, _look.y + act.HeadEuler.y + gaze, -_look.y * 0.15f + act.HeadEuler.z);
        }

        private static void Fold(Transform leg, Vector3 rest, float drop)
        {
            if (leg == null) return;
            leg.localPosition = new Vector3(rest.x, rest.y - drop, rest.z);
            float k = rest.y > 0.01f ? (rest.y - drop) / rest.y : 1f;
            leg.localScale = new Vector3(1f, k, 1f);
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
            float open = Mathf.Min(_blinkTimer > 0 ? 0.12f : 1f, Mathf.Lerp(1f, 0.04f, eyelids));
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
            // Writing property blocks costs per renderer; skip it while nothing is flashing.
            // A resting tint shows through whenever the hit flash is weaker than it.
            bool resting = _flash < restFlash;
            float amount = resting ? restFlash : _flash;
            if (amount <= 0f && _appliedFlash == 0f) return;
            if (resting && _appliedFlash == amount) return;
            _appliedFlash = amount;
            var color = resting ? restFlashColor : _flashColor;
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(FlashId, amount);
                _block.SetColor(FlashColorId, color);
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
                // Shadows, elite outlines and glow halos go with the rig rather than flying as pieces.
                string part = r.name;
                if (part == "BlobShadow" || part == "Halo" || part == HeroModel.TrailName || part == EliteOutline.HullName || part == EliteOutline.AuraName) continue;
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
