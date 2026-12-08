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
                // A death holds its last frame: the rubble does not stand back up.
                if (_time >= _duration && _clip != Clip.Death) _clip = Clip.None;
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
            rig.act = _out;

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
            // Both fists overhead, then down on the floor in front of him.
            float raise = S(u, 0f, 0.44f);
            float slam = S(u, 0.47f, 0.6f);
            float settle = S(u, 0.78f, 1f);
            var overhead = new Vector3(200f, 0, -14f);
            var down = new Vector3(78f, 0, -4f);
            var arm = Vector3.Lerp(new Vector3(8f, 0, -10f), overhead, raise);
            arm = Vector3.Lerp(arm, down, slam * slam);
            _target.Weapon = arm;
            _target.WeaponWeight = 1f - settle;
            _target.Off = new Vector3(arm.x, 0, -arm.z);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 55f * raise * (1f - slam) + 6f * slam;
            _target.BodyEuler = new Vector3(14f * raise * (1f - slam) - 30f * slam * (1f - settle), 0, 0);
            _target.HeadEuler = new Vector3(14f * raise * (1f - slam) - 6f * slam, 0, 0);
            _target.Crouch = 0.5f * slam * (1f - settle);
            _target.Root = new Vector3(0, 0.1f * raise * (1f - slam), -0.12f * slam * (1f - settle));
            _extraTarget.Jaw = 0.5f * raise * (1f - slam) + 0.9f * Bump(u, 0.55f, 0.62f, 0.8f);
            _extraTarget.Spread = 0.55f;
            _extraTarget.SpreadWeight = raise * (1f - settle) * 0.7f;
            _extraTarget.Flap = 10f * raise * (1f - slam);
            _extraTarget.Glow = 1f + 0.6f * raise + 0.8f * Bump(u, 0.56f, 0.6f, 0.8f);
            _extraTarget.Tremor = 1.2f * Bump(u, 0.3f, 0.44f, 0.48f);
        }

        private void EvaluateCharge(float u)
        {
            // Draws ember light out of his cracks into a ball between his fists, then thrusts it forward.
            float gather = S(u, 0.04f, 0.66f);
            float release = Bump(u, 0.66f, 0.74f, 0.95f);
            float hold = 1f - S(u, 0.82f, 1f);
            var drawn = new Vector3(48f, 0, 36f);
            var thrust = new Vector3(92f, 0, 8f);
            var arm = Vector3.Lerp(new Vector3(8f, 0, -10f), drawn, S(u, 0f, 0.3f));
            arm = Vector3.Lerp(arm, thrust, S(u, 0.66f, 0.74f));
            _target.Weapon = arm;
            _target.WeaponWeight = hold;
            _target.Off = new Vector3(arm.x, 0, -arm.z);
            _target.OffWeight = hold;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = Mathf.Lerp(95f * S(u, 0f, 0.3f), 4f, S(u, 0.66f, 0.74f));
            _target.Crouch = 0.35f * gather * (1f - release);
            _target.BodyEuler = new Vector3(-10f * gather - 14f * release, 0, 0);
            _target.Root = new Vector3(0, 0, -0.45f * release);
            _target.HeadEuler = new Vector3(-8f * gather + 6f * release, 0, 0);
            _extraTarget.Gather = gather * (1f - S(u, 0.7f, 0.78f));
            _extraTarget.Glow = 1f + 1.2f * gather * (1f - release) + 0.6f * release;
            _extraTarget.Jaw = 0.3f * gather + 0.6f * release;
            _extraTarget.Spread = 0.4f + 0.5f * release;
            _extraTarget.SpreadWeight = gather * hold;
            _extraTarget.Eyes = 0.8f * gather;
            _extraTarget.Tremor = 2.4f * gather * gather * (1f - S(u, 0.66f, 0.7f));
        }

        private void EvaluateSweep(float u)
        {
            // Twists away, then the weapon-side wing scythes across the floor at the hero.
            float coil = Bump(u, 0f, 0.36f, 0.5f);
            float sweep = S(u, 0.36f, 0.56f);
            float back = S(u, 0.75f, 1f);
            _target.BodyEuler = new Vector3(-6f * sweep * (1f - back), 34f * coil - 40f * sweep * (1f - back), 0);
            _target.Crouch = 0.3f * sweep * (1f - back);
            _extraTarget.Sweep = sweep * (1f - back);
            _extraTarget.Spread = 0.9f;
            _extraTarget.SpreadWeight = Mathf.Max(coil, sweep * (1f - back));
            _target.Weapon = Vector3.Lerp(new Vector3(-30f, 0, -45f), new Vector3(60f, 20f, 30f), sweep);
            _target.WeaponWeight = (coil + sweep) * (1f - back) > 1f ? 1f : (coil + sweep) * (1f - back);
            _extraTarget.ElbowRight = 30f;
            _target.HeadEuler = new Vector3(0, 18f * coil - 20f * sweep * (1f - back), 0);
            _extraTarget.Jaw = 0.4f * sweep * (1f - back);
            _extraTarget.Glow = 1f + 0.5f * sweep * (1f - back);
            _target.LeftLeg = new Vector3(-10f * sweep * (1f - back), 0, 0);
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
            // A last roar of light, the knees go, and the stone comes apart (the model crumbles the parts).
            float rear = Bump(u, 0f, 0.1f, 0.24f);
            float fall = S(u, 0.18f, 0.4f);
            _target.BodyEuler = new Vector3(16f * rear - 34f * fall, 0, 6f * fall);
            _target.HeadEuler = new Vector3(24f * rear - 30f * fall, 0, 10f * fall);
            _target.Crouch = fall;
            _target.Weapon = Vector3.Lerp(new Vector3(-20f, 0, -70f), new Vector3(30f, 0, -20f), fall);
            _target.WeaponWeight = Mathf.Max(rear, fall);
            _target.Off = new Vector3(_target.Weapon.x, 0, -_target.Weapon.z);
            _target.OffWeight = _target.WeaponWeight;
            _extraTarget.ElbowRight = _extraTarget.ElbowLeft = 30f * rear + 10f * fall;
            _extraTarget.Jaw = rear + 0.5f * fall;
            _extraTarget.Spread = 1f - fall;
            _extraTarget.SpreadWeight = 1f;
            _extraTarget.Flap = -20f * fall;
            float flicker = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(u * 70f));
            _extraTarget.Glow = (1f + 1.5f * rear) * Mathf.Lerp(1f, flicker, S(u, 0.2f, 0.3f)) * (1f - S(u, 0.4f, 0.7f));
            _extraTarget.Eyes = 1.2f * rear - 2f * S(u, 0.3f, 0.5f);
            _extraTarget.Tremor = 3f * rear + 4f * Bump(u, 0.2f, 0.3f, 0.45f);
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
