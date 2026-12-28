using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What a Galio clip asks of the parts the rig does not drive: the jaw,
    /// the elbows, the wings, the rune light, the light he gathers, a tremor.
    /// All zero means "the phase's resting look".
    /// </summary>
    public struct GalioPose
    {
        /// <summary>0 shut, 1 roaring.</summary>
        public float Jaw;

        /// <summary>Degrees each elbow bends, forward; right is the weapon arm.</summary>
        public float ElbowRight;
        public float ElbowLeft;

        /// <summary>Wing spread the clip wants (0 folded, 1 flared) and how much it overrides the phase's own.</summary>
        public float Spread;
        public float SpreadWeight;

        /// <summary>Degrees the wings beat (positive lifts them).</summary>
        public float Flap;

        /// <summary>0..1: the weapon-side wing swung forward across the floor (the Sweep).</summary>
        public float Sweep;

        /// <summary>Multiplies the rune light; 1 is the phase's own.</summary>
        public float Glow;

        /// <summary>0..1: the light gathered between his fists for a Charge.</summary>
        public float Gather;

        /// <summary>Extra eye light.</summary>
        public float Eyes;

        /// <summary>Stone shaking, in degrees.</summary>
        public float Tremor;
    }

    /// <summary>Moments inside a clip the model turns into stone, dust and light.</summary>
    public enum GalioEvent
    {
        Ignite,
        Rise,
        Roar,
        PhaseBreak,
        StrikeLands,
        Slam,
        ChargeRelease,
        SweepLands,
        Chipped,
        Staggered,
        Collapse,
    }

    /// <summary>
    /// Plays Galio's boss clips on top of the idle: the intro, the roar, the
    /// phase shifts, Strike, Heavy, Charge, Sweep, hits, the stagger and the
    /// death. Each clip is a function of its normalised time; the output is
    /// eased toward with a short exponential follow (heavier than the
    /// hero's: he is stone), so a clip can cut into another at any moment.
    /// Every call returns the clip's length in seconds of game time, and
    /// <see cref="Impact"/> says when, after the call, its blow lands.
    /// Nothing here allocates per frame.
    /// </summary>
    public sealed class GalioActions : RigActions
    {
        public enum Clip
        {
            None,
            Intro,
            Roar,
            PhaseShift,
            Strike,
            Heavy,
            Charge,
            Sweep,
            Hit,
            Stagger,
            Death,

            /// <summary>Down on one knee and staying there, of his own will: the last scene (unity/DESIGN.md, "Scenes").</summary>
            Kneel,
        }

        private const float Follow = 14f;
        private const float FollowBlow = 28f;

        private readonly GalioModel _model;
        private Clip _clip;
        private float _time;
        private float _duration;
        private float _prevU;
        private bool _heavy;
        private int _toPhase;
        private float _seed;
        private RigPose _target;
        private RigPose _out;
        private Vector2 _look;
        private GalioPose _extraTarget;
        private GalioPose _extra;

        public GalioActions(GalioModel model)
        {
            _model = model;
            _extra.Glow = 1f;
        }

        /// <summary>Seconds after the last call at which its blow lands (or the roar peaks, or the plates break).</summary>
        public float Impact { get; private set; }

        public Clip Current => _clip;

        public bool Busy => _clip != Clip.None;

        /// <summary>Normalised time of the clip playing, 0 when none.</summary>
        public float Progress => _clip == Clip.None ? 0f : Mathf.Clamp01(_time / _duration);

        /// <summary>This frame's extra pose, already eased.</summary>
        public GalioPose Extra => _extra;

        /// <summary>The phase a phase shift is heading to.</summary>
        public int TargetPhase => _toPhase;

        // ---------- Starting clips ----------

        public float Intro()
        {
            Impact = 0.68f * 3.4f;
            float length = Start(Clip.Intro, 3.4f);
            // He starts crouched in the rubble: jump straight into the first frame.
            _target = default;
            _extraTarget = default;
            _extraTarget.Glow = 1f;
            Evaluate(0f);
            _out = _target;
            _extra = _extraTarget;
            return length;
        }

        public float Roar()
        {
            Impact = 0.32f * 1.8f;
            return Start(Clip.Roar, 1.8f);
        }

        public float PhaseShift(int phase)
        {
            _toPhase = phase;
            Impact = 0.5f * 2.2f;
            return Start(Clip.PhaseShift, 2.2f);
        }

        public float Strike()
        {
            Impact = 0.48f * 0.85f;
            return Start(Clip.Strike, 0.85f);
        }

        public float Heavy()
        {
            Impact = 0.6f * 1.4f;
            return Start(Clip.Heavy, 1.4f);
        }

        public float Charge()
        {
            Impact = 0.72f * 2.0f;
            return Start(Clip.Charge, 2.0f);
        }

        public float Sweep()
        {
            Impact = 0.5f * 1.25f;
            return Start(Clip.Sweep, 1.25f);
        }

        public float Hit(bool heavy)
        {
            _heavy = heavy;
            Impact = 0f;
            return Start(Clip.Hit, heavy ? 0.62f : 0.42f);
        }

        public float Stagger()
        {
            Impact = 0f;
            return Start(Clip.Stagger, 1.35f);
        }

        /// <summary>He goes down on his right knee and stays, head bowed, until <see cref="Stand"/> or another clip.</summary>
        public float Kneel()
        {
            Impact = 0.62f * 3f;
            return Start(Clip.Kneel, 3f);
        }

        /// <summary>Already down on his knee, with no way there: for a scene that cuts to it.</summary>
        public void KneelAtOnce()
        {
            Kneel();
            _time = _duration;
            _prevU = 1f;
            _target = default;
            _extraTarget = default;
            _extraTarget.Glow = 1f;
            Evaluate(1f);
            _out = _target;
            _extra = _extraTarget;
        }

        /// <summary>Ends a kneel: he rises into his idle.</summary>
        public void Stand()
        {
            if (_clip == Clip.Kneel) _clip = Clip.None;
        }

        /// <summary>While he kneels: 0 with his arms at his sides, 1 with his left hand held out and his head raised to whoever stands there.</summary>
        public float Offer { get; set; }

        /// <summary>Degrees his head lifts (x) and turns (y) over whatever the clip asks. The scenes give him somebody to look at.</summary>
        public Vector2 Look { get; set; }

        public float Death()
        {
            Impact = 0.36f * 4.2f;
            return Start(Clip.Death, 4.2f);
        }

        private float Start(Clip clip, float duration)
        {
            _clip = clip;
            _duration = duration;
            _time = 0f;
            _prevU = 0f;
            _seed += 1.37f;
            return duration;
        }

        // ---------- Ticking ----------

        public override void Tick(CharacterRig rig, float dt)
        {
            _target = default;
            _extraTarget = default;
            _extraTarget.Glow = 1f;
            if (_clip != Clip.None)
            {
                _time += dt;
                float u = Mathf.Clamp01(_time / _duration);
                Evaluate(u);
                Fire(_prevU, u);
                _prevU = u;
                // A death holds its last frame: the rubble does not stand back up. A kneel holds his until he is told to stand.
                if (_time >= _duration && _clip != Clip.Death && _clip != Clip.Kneel) _clip = Clip.None;
            }

            // Blows snap; everything else moves with the weight of stone.
            bool blow = _clip == Clip.Heavy || _clip == Clip.Strike || _clip == Clip.Sweep || _clip == Clip.Charge || _clip == Clip.Hit;
            float k = 1f - Mathf.Exp(-dt * (blow ? FollowBlow : Follow));
            _out.Root = Vector3.Lerp(_out.Root, _target.Root, k);
            _out.RootYaw = Mathf.LerpAngle(_out.RootYaw, _target.RootYaw, k);
            _out.BodyEuler = Vector3.Lerp(_out.BodyEuler, _target.BodyEuler, k);
            _out.Crouch = Mathf.Lerp(_out.Crouch, _target.Crouch, k);
            _out.HeadEuler = Vector3.Lerp(_out.HeadEuler, _target.HeadEuler, k);
            _out.LeftLeg = Vector3.Lerp(_out.LeftLeg, _target.LeftLeg, k);
            _out.RightLeg = Vector3.Lerp(_out.RightLeg, _target.RightLeg, k);
            _out.Windup = Mathf.Lerp(_out.Windup, _target.Windup, k);
            _out.WeaponAdd = _target.WeaponAdd;
            if (_target.WeaponWeight > 0f) _out.Weapon = Vector3.Lerp(_out.Weapon, _target.Weapon, k);
            _out.WeaponWeight = Mathf.Lerp(_out.WeaponWeight, _target.WeaponWeight, k);
            if (_target.OffWeight > 0f) _out.Off = Vector3.Lerp(_out.Off, _target.Off, k);
            _out.OffWeight = Mathf.Lerp(_out.OffWeight, _target.OffWeight, k);
            rig.act = Widen(_out, _model.Stance);
            _look = Vector2.Lerp(_look, Look, k);
            rig.act.HeadEuler += new Vector3(_look.x, _look.y, 0f);

            _extra.Jaw = Mathf.Lerp(_extra.Jaw, _extraTarget.Jaw, k * 1.4f > 1f ? 1f : k * 1.4f);
            _extra.ElbowRight = Mathf.Lerp(_extra.ElbowRight, _extraTarget.ElbowRight, k);
            _extra.ElbowLeft = Mathf.Lerp(_extra.ElbowLeft, _extraTarget.ElbowLeft, k);
            _extra.SpreadWeight = Mathf.Lerp(_extra.SpreadWeight, _extraTarget.SpreadWeight, k);
            if (_extraTarget.SpreadWeight > 0f) _extra.Spread = Mathf.Lerp(_extra.Spread, _extraTarget.Spread, k);
            _extra.Flap = Mathf.Lerp(_extra.Flap, _extraTarget.Flap, k);
            _extra.Sweep = Mathf.Lerp(_extra.Sweep, _extraTarget.Sweep, k);
            _extra.Glow = Mathf.Lerp(_extra.Glow, _extraTarget.Glow, k);
            _extra.Gather = Mathf.Lerp(_extra.Gather, _extraTarget.Gather, k);
            _extra.Eyes = Mathf.Lerp(_extra.Eyes, _extraTarget.Eyes, k);
            _extra.Tremor = _extraTarget.Tremor;
        }

        /// <summary>
        /// His wider stance once unbound: the feet splay, the hips sink a
        /// little and both arms hang further out from his sides. Added on top
        /// of whatever the clip asks, so every clip plays from it.
        /// </summary>
        private RigPose Widen(RigPose pose, float stance)
        {
            if (stance <= 0.001f) return pose;
            pose.LeftLeg.z += 5f * stance;
            pose.RightLeg.z -= 5f * stance;
            pose.Crouch = Mathf.Min(1f, pose.Crouch + 0.22f * stance);
            var splay = _model.offRest + new Vector3(0, 0, 8f * stance);
            pose.Off = pose.OffWeight > 0f ? Vector3.Lerp(splay, pose.Off, Mathf.Clamp01(pose.OffWeight)) : splay;
            pose.OffWeight = 1f;
            return pose;
        }

        private void Evaluate(float u)
        {
            switch (_clip)
            {
                case Clip.Intro: EvaluateIntro(u); break;
                case Clip.Roar: EvaluateRoar(u); break;
                case Clip.PhaseShift: EvaluatePhaseShift(u); break;
                case Clip.Strike: EvaluateStrike(u); break;
                case Clip.Heavy: EvaluateHeavy(u); break;
                case Clip.Charge: EvaluateCharge(u); break;
                case Clip.Sweep: EvaluateSweep(u); break;
                case Clip.Hit: EvaluateHit(u); break;
                case Clip.Stagger: EvaluateStagger(u); break;
                case Clip.Death: EvaluateDeath(u); break;
                case Clip.Kneel: EvaluateKneel(u); break;
            }
        }

        /// <summary>Fires each event whose moment falls between last frame and this one.</summary>
        private void Fire(float from, float to)
        {
            switch (_clip)
            {
                case Clip.Intro:
                    At(from, to, 0.14f, GalioEvent.Ignite);
                    At(from, to, 0.3f, GalioEvent.Rise);
                    At(from, to, 0.68f, GalioEvent.Roar);
                    break;
                case Clip.Roar:
                    At(from, to, 0.32f, GalioEvent.Roar);
                    break;
                case Clip.PhaseShift:
                    At(from, to, 0.08f, GalioEvent.Chipped);
                    At(from, to, 0.5f, GalioEvent.PhaseBreak);
                    At(from, to, 0.56f, GalioEvent.Roar);
                    break;
                case Clip.Strike:
                    At(from, to, 0.48f, GalioEvent.StrikeLands);
                    break;
                case Clip.Heavy:
                    At(from, to, 0.6f, GalioEvent.Slam);
                    break;
                case Clip.Charge:
                    At(from, to, 0.72f, GalioEvent.ChargeRelease);
                    break;
                case Clip.Sweep:
                    At(from, to, 0.5f, GalioEvent.SweepLands);
                    break;
                case Clip.Hit:
                    At(from, to, 0.001f, GalioEvent.Chipped);
                    break;
                case Clip.Stagger:
                    At(from, to, 0.04f, GalioEvent.Staggered);
                    break;
                case Clip.Death:
                    At(from, to, 0.04f, GalioEvent.Chipped);
                    At(from, to, 0.36f, GalioEvent.Collapse);
                    break;
                case Clip.Kneel:
                    At(from, to, 0.62f, GalioEvent.Collapse);
                    break;
            }
        }

        private void At(float from, float to, float moment, GalioEvent e)
        {
            if ((from < moment || (from == 0f && moment <= 0.001f)) && to >= moment) _model.OnClipEvent(e);
        }

        // ---------- Clips ----------

        private void EvaluateIntro(float u)
        {
            float rise = S(u, 0.28f, 0.56f);
            float roar = Bump(u, 0.56f, 0.7f, 0.9f);
            _target.Crouch = 1f - rise;
            _target.BodyEuler = new Vector3(Mathf.Lerp(-34f, 0f, rise) + 14f * roar, 0, 0);
            _target.HeadEuler = new Vector3(Mathf.Lerp(-26f, 0f, S(u, 0.3f, 0.58f)) + 24f * roar, 0, 0);

            // Fists planted in the rubble, then up and flung wide as he roars.
            var planted = new Vector3(38f, 0, -14f);
            var wide = new Vector3(-25f, 0, -78f);
            var arm = Vector3.Lerp(planted, new Vector3(10f, 0, -20f), S(u, 0.3f, 0.56f));
            arm = Vector3.Lerp(arm, wide, S(u, 0.55f, 0.68f));
            float hold = 1f - S(u, 0.86f, 1f);
            _target.Weapon = arm;
            _target.WeaponWeight = hold;
            _target.Off = new Vector3(arm.x, -arm.y, -arm.z);
            _target.OffWeight = hold;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = Mathf.Lerp(28f, 8f, rise) + 50f * roar;

            _extraTarget.Jaw = 0.12f + 0.88f * Bump(u, 0.58f, 0.68f, 0.9f);
            _extraTarget.Spread = S(u, 0.5f, 0.64f) * (1f - S(u, 0.86f, 1f) * 0.0f);
            _extraTarget.SpreadWeight = 1f - S(u, 0.88f, 1f);
            _extraTarget.Flap = 18f * Bump(u, 0.56f, 0.64f, 0.74f) - 6f * Bump(u, 0.7f, 0.8f, 0.9f);
            _extraTarget.Glow = Mathf.Lerp(0.05f, 1f, S(u, 0.14f, 0.46f)) + 1.2f * roar;
            _extraTarget.Eyes = S(u, 0.1f, 0.2f) * 0.6f + 1.2f * roar - (1f - S(u, 0.1f, 0.2f));
            _extraTarget.Tremor = u < 0.3f ? 1.5f * S(u, 0.18f, 0.3f) : 2.5f * roar;
            _target.Root = new Vector3(0, 0, 0);
        }

        private void EvaluateRoar(float u)
        {
            float roar = Bump(u, 0.12f, 0.32f, 0.82f);
            float draw = Bump(u, 0f, 0.12f, 0.3f);
            _target.BodyEuler = new Vector3(-10f * draw + 14f * roar, 0, 0);
            _target.HeadEuler = new Vector3(-12f * draw + 26f * roar, 0, 0);
            var wide = new Vector3(-20f, 0, -72f);
            _target.Weapon = Vector3.Lerp(new Vector3(30f, 0, -10f), wide, S(u, 0.1f, 0.3f));
            _target.WeaponWeight = Bump(u, 0f, 0.12f, 0.9f);
            _target.Off = new Vector3(_target.Weapon.x, 0, -_target.Weapon.z);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 20f + 45f * roar;
            _extraTarget.Jaw = roar;
            _extraTarget.Spread = 0.85f;
            _extraTarget.SpreadWeight = roar;
            _extraTarget.Flap = 12f * Bump(u, 0.2f, 0.32f, 0.5f);
            _extraTarget.Glow = 1f + 1.1f * roar;
            _extraTarget.Eyes = 1.4f * roar;
            _extraTarget.Tremor = 2.2f * roar;
        }

        private void EvaluatePhaseShift(float u)
        {
            // Staggers, clutches the gate in his chest, then bursts open.
            float clutch = Bump(u, 0.06f, 0.24f, 0.48f);
            float burst = Bump(u, 0.46f, 0.56f, 0.95f);
            _target.BodyEuler = new Vector3(8f * Bump(u, 0f, 0.06f, 0.16f) - 20f * clutch + 18f * burst, 0, 0);
            _target.HeadEuler = new Vector3(-22f * clutch + 26f * burst, 0, 0);
            _target.Crouch = 0.35f * clutch;
            var inArm = new Vector3(62f, 0, 30f);
            var outArm = new Vector3(-15f, 0, -82f);
            _target.Weapon = Vector3.Lerp(inArm, outArm, S(u, 0.44f, 0.56f));
            _target.WeaponWeight = 1f - S(u, 0.85f, 1f);
            _target.Off = new Vector3(_target.Weapon.x, 0, -_target.Weapon.z);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 85f * clutch + 30f * burst;
            _extraTarget.Jaw = burst;
            _extraTarget.Spread = _toPhase >= 2 ? 1f : 0.6f;
            _extraTarget.SpreadWeight = burst;
            _extraTarget.Flap = 22f * Bump(u, 0.48f, 0.56f, 0.7f);
            float flicker = u < 0.46f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * 90f + _seed)) : 1f;
            _extraTarget.Glow = flicker * (1f + clutch * 0.4f) + 1.6f * burst;
            _extraTarget.Eyes = 1.6f * burst;
            _extraTarget.Tremor = 3f * clutch + 2f * burst;
            _target.Root = new Vector3(0, 0, 0.12f * Bump(u, 0f, 0.06f, 0.3f));
        }

        private void EvaluateStrike(float u)
        {
            // A hooked backhand with the manacled right fist.
            float cock = Bump(u, 0f, 0.36f, 0.5f);
            float hit = Bump(u, 0.4f, 0.5f, 0.85f);
            _target.BodyEuler = new Vector3(4f * cock - 14f * hit, 26f * cock - 30f * hit, 0);
            _target.Weapon = Vector3.Lerp(Vector3.Lerp(new Vector3(8f, 0, -10f), new Vector3(-55f, -20f, -55f), S(u, 0f, 0.34f)),
                new Vector3(88f, 35f, 22f), S(u, 0.38f, 0.5f));
            _target.WeaponWeight = 1f - S(u, 0.78f, 1f);
            _extraTarget.ElbowRight = 75f * cock + 8f * hit;
            _target.Root = new Vector3(0, 0, -0.22f * hit);
            _target.HeadEuler = new Vector3(-6f * hit, 10f * cock - 12f * hit, 0);
            _extraTarget.Jaw = 0.35f * hit;
            _extraTarget.Glow = 1f + 0.4f * cock;
            _target.RightLeg = new Vector3(-12f * hit, 0, 0);
        }

        private void EvaluateHeavy(float u)
        {
            // Both fists raised overhead, then planted in the floor in front of him on the same frame.
            float raise = S(u, 0f, 0.44f);
            float slam = S(u, 0.48f, 0.6f);
            float settle = S(u, 0.8f, 1f);
            var overhead = new Vector3(195f, 0, -8f);
            var planted = new Vector3(44f, 0, 8f);
            var arm = Vector3.Lerp(new Vector3(6f, 0, -6f), overhead, raise);
            arm = Vector3.Lerp(arm, planted, slam * slam);
            _target.Weapon = arm;
            _target.WeaponWeight = 1f - settle;
            _target.Off = new Vector3(arm.x, 0, -arm.z);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 40f * raise * (1f - slam) - 12f * slam * (1f - settle);
            _target.BodyEuler = new Vector3(14f * raise * (1f - slam) - 38f * slam * (1f - settle), 0, 0);
            _target.HeadEuler = new Vector3(14f * raise * (1f - slam) + 18f * slam * (1f - settle), 0, 0);
            _target.Crouch = 0.95f * slam * (1f - settle);
            _target.LeftLeg = new Vector3(14f * slam * (1f - settle), 0, 0);
            _target.RightLeg = new Vector3(-10f * slam * (1f - settle), 0, 0);
            _target.Root = new Vector3(0, 0.1f * raise * (1f - slam), -0.12f * slam * (1f - settle));
            _extraTarget.Jaw = 0.5f * raise * (1f - slam) + 0.9f * Bump(u, 0.55f, 0.62f, 0.8f);
            _extraTarget.Spread = 0.6f;
            _extraTarget.SpreadWeight = raise * (1f - settle) * 0.7f;
            _extraTarget.Flap = 12f * raise * (1f - slam) - 8f * Bump(u, 0.58f, 0.62f, 0.75f);
            _extraTarget.Glow = 1f + 0.6f * raise + 0.8f * Bump(u, 0.56f, 0.6f, 0.8f);
            _extraTarget.Tremor = 1.2f * Bump(u, 0.3f, 0.44f, 0.48f);
        }

        private void EvaluateCharge(float u)
        {
            // He pitches forward into a diagonal with his arms trailing, draws light into his core and holds,
            // shaking; then the arms swing through and he drives forward.
            float pitch = S(u, 0.04f, 0.4f);
            float release = S(u, 0.7f, 0.8f);
            float back = S(u, 0.86f, 1f);
            float hold = pitch * (1f - back);
            _target.BodyEuler = new Vector3(-30f * hold - 6f * release * (1f - back), 0, 0);
            _target.HeadEuler = new Vector3(16f * hold, 0, 0);
            _target.Crouch = 0.35f * hold;
            _target.LeftLeg = new Vector3(16f * hold, 0, 0);
            _target.RightLeg = new Vector3(-30f * hold, 0, 0);
            var trail = new Vector3(-38f, 0, -12f);
            var thrust = new Vector3(70f, 0, 10f);
            var arm = Vector3.Lerp(Vector3.Lerp(new Vector3(6f, 0, -6f), trail, pitch), thrust, release);
            _target.Weapon = arm;
            _target.WeaponWeight = hold;
            _target.Off = new Vector3(arm.x, 0, -arm.z);
            _target.OffWeight = hold;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 18f * hold * (1f - release);
            _target.Root = new Vector3(0, 0, -0.6f * release * (1f - back));
            _extraTarget.Gather = S(u, 0.06f, 0.68f) * (1f - S(u, 0.72f, 0.78f));
            _extraTarget.Glow = 1f + 1.2f * pitch * (1f - release) + 0.6f * release * (1f - back);
            _extraTarget.Jaw = 0.25f * pitch + 0.6f * Bump(u, 0.7f, 0.76f, 0.9f);
            _extraTarget.Spread = 0.3f + 0.5f * release;
            _extraTarget.SpreadWeight = hold;
            _extraTarget.Flap = -10f * hold * (1f - release);
            _extraTarget.Eyes = 0.8f * pitch;
            _extraTarget.Tremor = 2.2f * S(u, 0.42f, 0.68f) * (1f - S(u, 0.68f, 0.72f));
        }

        private void EvaluateSweep(float u)
        {
            // The hips twist away and lead back round; the torso follows a beat later and the near wing,
            // laid flat, scythes across the floor at the hero.
            float coil = Bump(u, 0f, 0.3f, 0.46f);
            float back = S(u, 0.74f, 1f);
            float hips = S(u, 0.3f, 0.46f) * (1f - back);
            float torso = S(u, 0.38f, 0.56f) * (1f - back);
            _target.RootYaw = 18f * coil - 26f * hips;
            _target.BodyEuler = new Vector3(-8f * torso, 22f * coil - 30f * torso, 0);
            _target.Crouch = 0.3f * hips;
            _extraTarget.Sweep = torso;
            _extraTarget.Spread = 0.3f;
            _extraTarget.SpreadWeight = Mathf.Max(coil, torso);
            _target.Weapon = Vector3.Lerp(new Vector3(-30f, 0, -45f), new Vector3(60f, 20f, 30f), torso);
            _target.WeaponWeight = Mathf.Min(1f, (coil + torso) * (1f - back));
            _extraTarget.ElbowRight = 30f;
            _target.HeadEuler = new Vector3(0, 14f * coil - 16f * torso, 0);
            _extraTarget.Jaw = 0.4f * torso;
            _extraTarget.Glow = 1f + 0.5f * torso;
            _target.LeftLeg = new Vector3(-10f * hips, 0, 0);
            _target.RightLeg = new Vector3(8f * hips, 0, 0);
        }

        private void EvaluateHit(float u)
        {
            float w = Bump(u, 0f, 0.12f, 1f);
            float size = _heavy ? 1.5f : 1f;
            _target.BodyEuler = new Vector3(13f * size * w, 0, 6f * size * w * Mathf.Sign(Mathf.Sin(_seed * 7f)));
            _target.HeadEuler = new Vector3(16f * size * w, 0, 0);
            _target.Root = new Vector3(0, 0, 0.1f * size * w);
            _target.Weapon = new Vector3(-20f, 0, -35f);
            _target.WeaponWeight = 0.6f * w;
            _target.Off = new Vector3(-20f, 0, 35f);
            _target.OffWeight = 0.6f * w;
            _extraTarget.Jaw = 0.5f * w;
            float flicker = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(u * 60f));
            _extraTarget.Glow = Mathf.Lerp(1f, flicker, w);
            _extraTarget.Tremor = 2.5f * size * w;
        }

        private void EvaluateStagger(float u)
        {
            // Rocked, a knee gives, the light gutters; he hauls himself back up.
            float knock = Bump(u, 0f, 0.08f, 0.3f);
            float slump = Bump(u, 0.1f, 0.3f, 0.95f);
            _target.BodyEuler = new Vector3(16f * knock - 24f * slump, 0, 10f * slump);
            _target.HeadEuler = new Vector3(18f * knock - 26f * slump, 0, 14f * slump);
            _target.Crouch = 0.6f * slump;
            _target.RightLeg = new Vector3(-26f * slump, 0, 0);
            _target.Weapon = new Vector3(18f, 0, -6f);
            _target.WeaponWeight = slump;
            _target.Off = new Vector3(40f, 0, 18f);
            _target.OffWeight = slump;
            _extraTarget.ElbowLeft = 40f * slump;
            _extraTarget.Jaw = 0.3f + 0.3f * knock;
            float gutter = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(u * 38f + _seed));
            _extraTarget.Glow = Mathf.Lerp(1f, gutter * 0.6f, slump);
            _extraTarget.Eyes = -0.6f * slump;
            _extraTarget.Spread = 0.25f;
            _extraTarget.SpreadWeight = slump;
            _extraTarget.Flap = -10f * slump;
            _extraTarget.Tremor = 2f * knock;
            _target.Root = new Vector3(0, 0, 0.14f * knock);
        }

        private void EvaluateDeath(float u)
        {
            // A last rear of light, then down onto one knee with his left fist on the floor, head bowed.
            // The model drops the shoulder stones, lets the key fall and dims him in steps.
            float rear = Bump(u, 0f, 0.08f, 0.16f);
            float kneel = S(u, 0.16f, 0.36f);
            _target.Crouch = kneel;
            _target.Root = new Vector3(0, -0.1f * kneel, 0);
            _target.RightLeg = new Vector3(-38f * kneel, 0, 0);
            _target.LeftLeg = new Vector3(22f * kneel, 0, 0);
            _target.BodyEuler = new Vector3(14f * rear - 15f * kneel, 0, 4f * kneel);
            _target.HeadEuler = new Vector3(20f * rear - 16f * kneel, 0, 8f * kneel);
            _target.Weapon = Vector3.Lerp(new Vector3(-20f, 0, -60f), new Vector3(12f, 0, -4f), kneel);
            _target.WeaponWeight = Mathf.Max(rear, kneel);
            _target.Off = Vector3.Lerp(new Vector3(-20f, 0, 60f), new Vector3(30f, 0, 4f), kneel);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = 30f * rear + 6f * kneel;
            _extraTarget.ElbowLeft = 30f * rear - 10f * kneel;
            _extraTarget.Jaw = rear + 0.2f * kneel;
            _extraTarget.Spread = (1f - kneel) * 0.9f;
            _extraTarget.SpreadWeight = 1f;
            _extraTarget.Flap = -14f * kneel;
            float flicker = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(u * 70f));
            _extraTarget.Glow = (1f + 1.2f * rear) * Mathf.Lerp(1f, flicker, Bump(u, 0.2f, 0.3f, 0.5f));
            _extraTarget.Eyes = 1.2f * rear - 1.5f * S(u, 0.4f, 0.8f);
            _extraTarget.Tremor = 3f * rear + 3f * Bump(u, 0.24f, 0.34f, 0.45f);
        }

        private void EvaluateKneel(float u)
        {
            // He has a moment of standing still, then lets his weight down: one knee to the floor, wings folding, head low.
            float kneel = S(u, 0.14f, 0.62f);
            float settle = Bump(u, 0.58f, 0.66f, 0.86f);
            float offer = kneel * Mathf.Clamp01(Offer);
            _target.Crouch = kneel * 1.05f + 0.1f * settle;
            _target.Root = new Vector3(0, -0.11f * kneel - 0.02f * settle, 0);
            _target.RightLeg = new Vector3(-40f * kneel, 0, 0);
            _target.LeftLeg = new Vector3(26f * kneel, 0, 0);
            _target.BodyEuler = new Vector3(Mathf.Lerp(-17f, -12f, offer) * kneel, 0, 3f * kneel);
            _target.HeadEuler = new Vector3(Mathf.Lerp(-22f, 3f, offer) * kneel, 0, 5f * kneel * (1f - offer));
            // The right fist rests on the raised knee's side; the left hand hangs until it is held out.
            _target.Weapon = new Vector3(20f, 0, -10f);
            _target.WeaponWeight = kneel;
            _target.Off = Vector3.Lerp(new Vector3(14f, 0, 8f), new Vector3(62f, 0, -6f), offer);
            _target.OffWeight = kneel;
            _extraTarget.ElbowRight = 26f * kneel;
            _extraTarget.ElbowLeft = Mathf.Lerp(4f, 18f, offer) * kneel;
            _extraTarget.Spread = Mathf.Lerp(0.55f, 0.04f, kneel);
            _extraTarget.SpreadWeight = 1f;
            _extraTarget.Flap = -12f * kneel;
            _extraTarget.Glow = Mathf.Lerp(1f, 0.62f, kneel);
            _extraTarget.Eyes = 0.3f * offer;
            _extraTarget.Tremor = 1.4f * settle;
        }

        // ---------- Curves ----------

        /// <summary>0 before <paramref name="a"/>, 1 after <paramref name="b"/>, smoothstep between.</summary>
        private static float S(float u, float a, float b)
        {
            float t = Mathf.Clamp01((u - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Rises from <paramref name="a"/> to a peak at <paramref name="peak"/>, falls back by <paramref name="b"/>.</summary>
        private static float Bump(float u, float a, float peak, float b) => S(u, a, peak) * (1f - S(u, peak, b));
    }
}
