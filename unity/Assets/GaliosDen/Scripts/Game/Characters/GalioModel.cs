using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Gatekeeper Galio as a living statue: the boss clips, the three phase
    /// looks and the idle life of a colossus of crypt stone. Built by
    /// <see cref="GalioBuilder"/> on the rig's own GameObject; find it with
    /// <see cref="Of"/>. The rig keeps its usual contract (body, head, arms,
    /// legs, eyes, weapon tip, cast origin, weak spot), so combat code that
    /// only knows <see cref="CharacterRig"/> works unchanged, and Galio
    /// answers its plain calls on his own: a wind-up gathers ember light in
    /// his fist and a knock-back sheds stone chips.
    ///
    /// Clips return their length in seconds; <see cref="Impact"/> says when
    /// the last one's blow lands (the roar peaks, the plates break). After
    /// <see cref="Death"/> the rig stays as a pile of rubble with the key on
    /// top: call it instead of <c>Shatter</c>.
    ///
    /// Runs in LateUpdate on scaled time after the rig has posed its pivots;
    /// the gallery and tests step <see cref="Tick"/> by hand. Allocates
    /// nothing per frame.
    /// </summary>
    public sealed class GalioModel : MonoBehaviour
    {
        // ---------- Sprite slots ----------
        private const int EyeLeftSlot = 0;
        private const int EyeRightSlot = 1;
        private const int EyeHaloLeftSlot = 2;
        private const int EyeHaloRightSlot = 3;
        private const int MouthSlot = 4;
        private const int CoreSlot = 5;
        private const int CoreHaloSlot = 6;
        private const int OrbSlot = 7;
        private const int OrbHaloSlot = 8;
        private const int FistSlot = 9;
        private const int KeyholeSlot = 10;
        private const int KeyBowSlot = 11;
        private const int CandleSlot = 12;
        private const int CandleSlots = 5;
        private const int RuneSlot = CandleSlot + CandleSlots;
        private const int RuneSlots = 14;
        private const int EmberSlot = RuneSlot + RuneSlots;
        private const int EmberSlots = 22;
        internal const int SpriteSlots = EmberSlot + EmberSlots;

        private static readonly Color Glow = Palette.GalioGlow;
        private static readonly Color Hot = Palette.GalioGlowHot;
        private static readonly Color Deep = Palette.GalioGlowDeep;

        // ---------- Parts, set by the builder ----------
        internal CharacterRig rig;
        internal Transform body;
        internal Transform head;
        internal Transform jaw;
        internal Transform armRight;
        internal Transform forearmRight;
        internal Transform armLeft;
        internal Transform forearmLeft;
        internal Transform legLeft;
        internal Transform legRight;
        internal Transform wingLeft;
        internal Transform wingRight;
        internal Transform plates;
        internal Transform key;
        internal Transform core;
        internal Transform mouth;
        internal Transform eyeLeft;
        internal Transform eyeRight;
        internal Transform fistRight;
        internal Transform fistLeft;
        internal Transform keyhole;
        internal Transform keyBow;
        internal Transform[] candles;
        internal Vector3[] floorCandles;
        internal Transform[] runes;
        internal float[] runeSizes;
        internal Transform[] shoulders;
        internal Renderer[] plateRenderers;
        internal Renderer[] wingRenderers;
        internal Renderer[] headRenderers;
        internal Renderer[] armRenderers;
        internal Renderer[] bodyRenderers;
        internal Renderer[] legRenderers;
        internal Matrix4x4[] fragmentPoses;
        internal Mesh[] litMeshes;
        internal Quaternion wingLeftClosed;
        internal Quaternion wingLeftOpen;
        internal Quaternion wingRightClosed;
        internal Quaternion wingRightOpen;
        internal Quaternion wingRightSwept;
        internal float restElbow = 14f;
        internal float wingFold = 0.36f;
        internal GalioPieces pieces;
        internal GalioPieces orbit;
        internal GalioSprites sprites;

        private GalioActions _actions;
        private Color[][] _litColors;
        private Color[][] _litScratch;
        private Quaternion _jawRest;
        private Quaternion _forearmRightRest;
        private Quaternion _forearmLeftRest;
        private Vector3 _rootBase;
        private bool _sealed;
        private float _time;
        private float _glow = 1f;
        private float _brightened = 1f;

        // Idle life
        private float _nextGrit;
        private float _nextTwitch;
        private float _twitch;
        private int _twitchSide = 1;
        private float _nextFlare;
        private float _flare;
        private float _emberClock;
        private readonly float[] _candleLevel = new float[CandleSlots];
        private readonly float[] _candleGoal = new float[CandleSlots];
        private float _candleTimer;

        // Embers: rising motes of rune light.
        private readonly Vector3[] _emberPos = new Vector3[EmberSlots];
        private readonly Vector3[] _emberVel = new Vector3[EmberSlots];
        private readonly float[] _emberAge = new float[EmberSlots];
        private readonly float[] _emberLife = new float[EmberSlots];
        private readonly float[] _emberSize = new float[EmberSlots];
        private int _nextEmber;

        // Knock-backs the combat code gives the rig, read back off its root.
        private float _recoilPrev;
        private float _recoilCooldown;

        // The death
        private int _crumbled;
        private bool _keyFalling;
        private bool _keyLanded;
        private Vector3 _keyVelocity;
        private Vector3 _keySpin;
        private float _keyRest;
        private Quaternion _keyLanding;
        private float _keyLandTime;

        /// <summary>The Galio built on <paramref name="rig"/>, or null for any other enemy.</summary>
        public static GalioModel Of(CharacterRig rig) => rig != null ? rig.GetComponent<GalioModel>() : null;

        public CharacterRig Rig => rig;

        /// <summary>1, 2 or 3: folded wings; wings open and brighter runes; plates broken off, a blazing core and orbiting debris.</summary>
        public int Phase { get; private set; } = 1;

        /// <summary>Seconds after the last clip started at which its blow lands.</summary>
        public float Impact => _actions != null ? _actions.Impact : 0f;

        /// <summary>True while a clip plays (a finished death counts as done).</summary>
        public bool Busy => _actions != null && _actions.Busy && !Crumbled;

        /// <summary>The clip playing now.</summary>
        public GalioActions.Clip Clip => _actions != null ? _actions.Current : GalioActions.Clip.None;

        /// <summary>True once the death has run its course: a pile of rubble and the key.</summary>
        public bool Crumbled { get; private set; }

        /// <summary>True while the armour plates are still on him (phases 1 and 2).</summary>
        public bool PlatesOn => plateRenderers != null && plateRenderers.Length > 0 && plateRenderers[0].enabled;

        /// <summary>0 folded, 1 fully spread, this frame.</summary>
        public float WingSpread { get; private set; }

        /// <summary>The camera his light faces; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>The ember core behind the portcullis in his chest: the cast origin and the weak spot.</summary>
        public Transform Core => core;

        /// <summary>The gate key in his back; it falls when he dies.</summary>
        public Transform Key => key;

        /// <summary>His mouth, where the lantern light burns: roars and breath start here.</summary>
        public Transform Mouth => mouth;

        /// <summary>Stone pieces out in the world now (chips, grit, orbit, rubble).</summary>
        public int LoosePieces => pieces != null ? pieces.Active + orbit.Active : 0;

        /// <summary>Stones orbiting him now (phase 3).</summary>
        public int Orbiting => orbit != null ? orbit.Orbiting : 0;

        // ---------- Clips ----------

        /// <summary>Rises from a crouch in the rubble, eyes and runes kindling, wings flare, and he roars. Impact: the roar.</summary>
        public float Intro()
        {
            if (Crumbled) return 0f;
            return _actions.Intro();
        }

        /// <summary>A roar with fists flung wide and wings half flared. Impact: the roar's peak.</summary>
        public float Roar() => Crumbled ? 0f : _actions.Roar();

        /// <summary>
        /// Phase 2: the wings burst open and the runes burn brighter. Phase 3:
        /// the armour plates break off, the core blazes and debris lifts into
        /// orbit. Impact: the moment of the change.
        /// </summary>
        public float PhaseShift(int phase)
        {
            if (Crumbled) return 0f;
            phase = Mathf.Clamp(phase, 1, 3);
            return _actions.PhaseShift(phase);
        }

        /// <summary>A hooked backhand with the manacled right fist.</summary>
        public float Strike() => Crumbled ? 0f : _actions.Strike();

        /// <summary>Both fists raised overhead and slammed into the floor.</summary>
        public float Heavy() => Crumbled ? 0f : _actions.Heavy();

        /// <summary>Ember light drawn out of his cracks into a ball between his fists, then thrust forward.</summary>
        public float Charge() => Crumbled ? 0f : _actions.Charge();

        /// <summary>A twist and a scything sweep of the stone wing across the floor.</summary>
        public float Sweep() => Crumbled ? 0f : _actions.Sweep();

        /// <summary>A flinch: chips fly off his chest, the runes flicker.</summary>
        public float Hit(bool heavy) => Crumbled ? 0f : _actions.Hit(heavy);

        /// <summary>A stagger: rocked, a knee gives, the light gutters, he hauls himself up.</summary>
        public float Stagger() => Crumbled ? 0f : _actions.Stagger();

        /// <summary>A last flare, the knees go, and he crumbles to a heap of masonry; the key falls out of his back onto it. Impact: the collapse.</summary>
        public float Death() => Crumbled ? 0f : _actions.Death();

        /// <summary>Jumps to a phase's look without a clip (a fight that starts late).</summary>
        public void SetPhase(int phase)
        {
            phase = Mathf.Clamp(phase, 1, 3);
            if (phase == Phase) return;
            ApplyPhase(phase, false);
        }

        // ---------- Building ----------

        /// <summary>Called by the builder once the parts exist: captures rest poses and wires the clips.</summary>
        internal void Seal()
        {
            _actions = new GalioActions(this);
            rig.actions = _actions;
            _jawRest = jaw.localRotation;
            _forearmRightRest = forearmRight.localRotation;
            _forearmLeftRest = forearmLeft.localRotation;
            _rootBase = transform.localPosition;
            _litColors = new Color[litMeshes.Length][];
            _litScratch = new Color[litMeshes.Length][];
            for (int i = 0; i < litMeshes.Length; i++)
            {
                _litColors[i] = litMeshes[i].colors;
                _litScratch[i] = new Color[_litColors[i].Length];
            }

            for (int i = 0; i < CandleSlots; i++)
            {
                _candleLevel[i] = 1f;
                _candleGoal[i] = 1f;
            }

            _nextGrit = 2.5f;
            _nextTwitch = 4f;
            _nextFlare = 3f;
            _sealed = true;
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        // ---------- Frame ----------

        /// <summary>Poses the jaw, elbows and wings, runs the idle life and the light. Allocates nothing.</summary>
        public void Tick(float dt)
        {
            if (!_sealed || dt <= 0f) return;
            _time += dt;
            var x = _actions.Extra;
            float windup = Mathf.Clamp01(rig.windup);
            bool dying = _actions.Current == GalioActions.Clip.Death;

            DetectKnockBack(dt);

            // Rune light: the phase's level, the clip's, a wind-up's, and a slow wave along the cracks.
            float phaseGlow = Phase == 1 ? 1f : Phase == 2 ? 1.3f : 1.6f;
            _glow = Mathf.Max(0f, phaseGlow * x.Glow * (1f + 0.6f * windup));
            float tremor = x.Tremor > 0f ? Mathf.Sin(_time * 63f) * x.Tremor : 0f;

            // Jaw: breathes a little, opens on a roar or a wind-up.
            float breath = Mathf.Sin(_time * Mathf.PI * 2f * 0.22f) * 0.5f + 0.5f;
            jaw.localRotation = _jawRest * Quaternion.Euler(-(x.Jaw * 30f + windup * 9f + breath * 2.5f), 0, 0);

            // Elbows: a resting bend, what the clip asks, a fist drawn back for a wind-up.
            forearmRight.localRotation = _forearmRightRest * Quaternion.Euler(restElbow + x.ElbowRight + windup * 50f + tremor, 0, 0);
            forearmLeft.localRotation = _forearmLeftRest * Quaternion.Euler(restElbow + x.ElbowLeft + windup * 12f - tremor, 0, 0);

            PoseWings(dt, x, windup);
            if (!dying && !Crumbled) IdleLife(dt);
            orbit.OrbitCentre = transform.InverseTransformPoint(core.position) + new Vector3(0, -0.1f, 0.15f);
            if (dying || Crumbled) Crumble(dt);
            StepKey(dt);
            StepEmbers(dt);
            Light(x, windup, breath);
            pieces.Tick(dt);
            orbit.Tick(dt);
            // The orbit's draw call only runs in the last phase.
            orbit.Renderer.enabled = orbit.Active > 0;
            CommitLight();
        }

        private void PoseWings(float dt, GalioPose x, float windup)
        {
            float phaseSpread = Phase == 1 ? 0f : Phase == 2 ? 0.62f : 0.78f;
            float spread = Mathf.Lerp(phaseSpread, x.Spread, Mathf.Clamp01(x.SpreadWeight)) + windup * 0.12f;
            spread = Mathf.Clamp01(spread);
            WingSpread = spread;
            float twitch = _twitch > 0f ? Mathf.Sin((1f - _twitch / 0.5f) * Mathf.PI) * 7f : 0f;
            float breathe = Mathf.Sin(_time * 1.38f) * 1.2f;
            float flapLeft = x.Flap + breathe + (_twitchSide > 0 ? twitch : 0f);
            float flapRight = x.Flap + breathe + (_twitchSide < 0 ? twitch : 0f);
            wingLeft.localRotation = Quaternion.Slerp(wingLeftClosed, wingLeftOpen, spread) * Quaternion.Euler(0, 0, flapLeft);
            var right = Quaternion.Slerp(wingRightClosed, wingRightOpen, spread);
            if (x.Sweep > 0.001f) right = Quaternion.Slerp(right, wingRightSwept, x.Sweep);
            wingRight.localRotation = right * Quaternion.Euler(0, 0, -flapRight);

            // Folded, the fingers close up like a shut fan; they open as the wing spreads.
            float foldLeft = Mathf.Lerp(wingFold, 1f, spread);
            float foldRight = Mathf.Lerp(wingFold, 1f, Mathf.Max(spread, x.Sweep));
            wingLeft.localScale = new Vector3(foldLeft, 1f, 1f);
            wingRight.localScale = new Vector3(foldRight, 1f, 1f);
        }

        private void IdleLife(float dt)
        {
            // Grit sheds from a shoulder every few seconds, more when he is angry.
            _nextGrit -= dt;
            if (_nextGrit <= 0f)
            {
                _nextGrit = Random.Range(2.2f, 4.5f) / (Phase == 3 ? 1.6f : 1f);
                var at = transform.InverseTransformPoint(shoulders[Random.Range(0, shoulders.Length)].position);
                int n = Random.Range(3, 6);
                for (int i = 0; i < n; i++)
                {
                    var v = new Vector3(pieces.Signed() * 0.25f, 0.2f + pieces.Next01() * 0.3f, pieces.Signed() * 0.25f - 0.15f);
                    pieces.Throw(GalioPieces.Kind.Grit, at + new Vector3(pieces.Signed() * 0.08f, 0, pieces.Signed() * 0.06f), v, 1.6f);
                }
            }

            // A wing twitches now and then.
            _nextTwitch -= dt;
            if (_twitch > 0f) _twitch -= dt;
            if (_nextTwitch <= 0f)
            {
                _nextTwitch = Random.Range(4.5f, 8.5f);
                _twitch = 0.5f;
                _twitchSide = Random.value < 0.5f ? -1 : 1;
            }

            // The eyes flare from time to time.
            _nextFlare -= dt;
            if (_flare > 0f) _flare = Mathf.Max(0f, _flare - dt * 2.5f);
            if (_nextFlare <= 0f)
            {
                _nextFlare = Random.Range(3f, 7f);
                _flare = 1f;
            }

            // Embers rise out of the cracks.
            float rate = Phase == 1 ? 2.2f : Phase == 2 ? 3.6f : 6f;
            _emberClock += dt * rate * Mathf.Clamp(_glow, 0.3f, 2f);
            while (_emberClock >= 1f)
            {
                _emberClock -= 1f;
                int r = Random.Range(0, runes.Length);
                var at = transform.InverseTransformPoint(runes[r].position);
                Ember(at, new Vector3(pieces.Signed() * 0.06f, 0.3f + pieces.Next01() * 0.25f, pieces.Signed() * 0.06f), 1.6f + pieces.Next01(), 0.05f);
            }

            // Candle flames hop to a new height a few times a second.
            _candleTimer -= dt;
            if (_candleTimer <= 0f)
            {
                _candleTimer = Random.Range(0.06f, 0.14f);
                for (int i = 0; i < CandleSlots; i++) _candleGoal[i] = Random.Range(0.72f, 1.12f);
            }

            float k = 1f - Mathf.Exp(-dt * 16f);
            for (int i = 0; i < CandleSlots; i++) _candleLevel[i] = Mathf.Lerp(_candleLevel[i], _candleGoal[i], k);
        }

        /// <summary>The combat code's knock-back shows on the rig's root; a sharp one sheds chips off his chest.</summary>
        private void DetectKnockBack(float dt)
        {
            _recoilCooldown -= dt;
            float offset = (transform.localPosition.z - _rootBase.z - rig.act.Root.z) * rig.facing;
            float velocity = (offset - _recoilPrev) / dt;
            _recoilPrev = offset;
            if (velocity < -1.4f && _recoilCooldown <= 0f && !Crumbled && _actions.Current != GalioActions.Clip.Death)
            {
                _recoilCooldown = 0.3f;
                Chips(transform.InverseTransformPoint(core.position), 6, 1f);
            }
        }

        // ---------- Clip events ----------

        internal void OnClipEvent(GalioEvent e)
        {
            switch (e)
            {
                case GalioEvent.Ignite:
                    _flare = 1f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var eye = transform.InverseTransformPoint((s < 0 ? eyeLeft : eyeRight).position);
                        for (int i = 0; i < 3; i++) Ember(eye, new Vector3(s * 0.15f, 0.2f + i * 0.1f, -0.1f), 0.8f, 0.05f);
                    }

                    break;
                case GalioEvent.Rise:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = pieces.Next01() * Mathf.PI * 2f;
                        var at = new Vector3(Mathf.Cos(a) * 0.5f, 0.1f, Mathf.Sin(a) * 0.45f);
                        pieces.Throw(GalioPieces.Kind.Chip, at, new Vector3(Mathf.Cos(a) * 0.8f, 1.6f + pieces.Next01() * 1.2f, Mathf.Sin(a) * 0.8f), 1.6f);
                    }

                    Grit(10);
                    break;
                case GalioEvent.Roar:
                {
                    var m = transform.InverseTransformPoint(mouth.position);
                    for (int i = 0; i < 10; i++) Ember(m, new Vector3(pieces.Signed() * 0.5f, 0.3f + pieces.Next01() * 0.5f, -0.7f - pieces.Next01() * 0.6f), 1.0f, 0.07f);
                    Grit(8);
                    break;
                }

                case GalioEvent.PhaseBreak:
                    ApplyPhase(_actions.TargetPhase, true);
                    break;
                case GalioEvent.StrikeLands:
                    Chips(transform.InverseTransformPoint(fistRight.position), 5, 0.8f);
                    break;
                case GalioEvent.Slam:
                {
                    var r = transform.InverseTransformPoint(fistRight.position);
                    var l = transform.InverseTransformPoint(fistLeft.position);
                    var at = (r + l) * 0.5f;
                    at.y = 0.05f;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = pieces.Next01() * Mathf.PI * 2f;
                        float speed = 1.2f + pieces.Next01() * 1.6f;
                        pieces.Throw(GalioPieces.Kind.Chip, at, new Vector3(Mathf.Cos(a) * speed, 1.8f + pieces.Next01() * 1.8f, Mathf.Sin(a) * speed), 1.4f);
                    }

                    for (int i = 0; i < 8; i++) Ember(at + Vector3.up * 0.1f, new Vector3(pieces.Signed() * 0.8f, 0.6f + pieces.Next01() * 0.6f, pieces.Signed() * 0.8f), 0.8f, 0.06f);
                    Grit(8);
                    break;
                }

                case GalioEvent.ChargeRelease:
                {
                    var orb = OrbCentre();
                    for (int i = 0; i < 16; i++) Ember(orb, new Vector3(pieces.Signed() * 0.7f, pieces.Signed() * 0.5f, -1.4f - pieces.Next01() * 1.2f), 0.7f, 0.08f);
                    break;
                }

                case GalioEvent.SweepLands:
                    for (int i = 0; i < 9; i++)
                    {
                        var at = new Vector3(-0.9f + i * 0.22f, 0.05f, -0.75f + Mathf.Sin(i) * 0.1f);
                        pieces.Throw(GalioPieces.Kind.Grit, at, new Vector3(1.2f + pieces.Next01(), 0.8f + pieces.Next01(), -0.3f), 1.2f);
                    }

                    break;
                case GalioEvent.Chipped:
                    Chips(transform.InverseTransformPoint(core.position), _actions.Current == GalioActions.Clip.Death ? 10 : 7, 1f);
                    break;
                case GalioEvent.Staggered:
                    Chips(transform.InverseTransformPoint(core.position), 10, 1.2f);
                    Grit(8);
                    break;
                case GalioEvent.Collapse:
                    orbit.ScatterOrbit(1.6f);
                    Grit(12);
                    break;
            }
        }

        /// <summary>Stone chips knocked off at <paramref name="at"/>, flying toward the hero (-Z) and up.</summary>
        private void Chips(Vector3 at, int count, float force)
        {
            for (int i = 0; i < count; i++)
            {
                var v = new Vector3(pieces.Signed() * 1.1f, 0.9f + pieces.Next01() * 1.3f, -0.6f - pieces.Next01() * 1.1f) * force;
                pieces.Throw(GalioPieces.Kind.Chip, at + new Vector3(pieces.Signed() * 0.1f, pieces.Signed() * 0.1f, -0.05f), v, 1.3f, 0.7f + pieces.Next01() * 0.5f);
            }
        }

        private void Grit(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var at = transform.InverseTransformPoint(shoulders[i % shoulders.Length].position);
                var v = new Vector3(pieces.Signed() * 0.4f, 0.3f + pieces.Next01() * 0.5f, pieces.Signed() * 0.4f);
                pieces.Throw(GalioPieces.Kind.Grit, at + new Vector3(pieces.Signed() * 0.12f, 0, pieces.Signed() * 0.1f), v, 1.4f);
            }
        }

        // ---------- Phases ----------

        private void ApplyPhase(int phase, bool burst)
        {
            int from = Phase;
            Phase = phase;
            if (phase >= 3 && from < 3) BreakPlates(burst);
            if (phase < 3 && from >= 3) RestorePlates();
            Brighten(phase == 1 ? 1f : phase == 2 ? 1.6f : 2.3f);
            if (burst)
            {
                var c = transform.InverseTransformPoint(core.position);
                for (int i = 0; i < 12; i++) Ember(c, new Vector3(pieces.Signed() * 0.9f, pieces.Next01() * 0.9f, -0.4f - pieces.Next01() * 0.8f), 1.0f, 0.07f);
                Grit(10);
            }
        }

        private void BreakPlates(bool burst)
        {
            if (!PlatesOn) return;
            var toRoot = transform.worldToLocalMatrix * plates.localToWorldMatrix;
            for (int i = 0; i < fragmentPoses.Length; i++)
            {
                if (!burst) break;
                var pose = toRoot * fragmentPoses[i];
                var p = (Vector3)pose.GetColumn(3);
                var c = transform.InverseTransformPoint(core.position);
                var away = new Vector3(p.x - c.x, 0.2f, p.z - c.z - 0.6f).normalized;
                pieces.Break(i, pose, away * (1.4f + pieces.Next01() * 0.8f) + Vector3.up * (1.2f + pieces.Next01()), 2.6f);
            }

            foreach (var r in plateRenderers) r.enabled = false;
            if (burst) Chips(transform.InverseTransformPoint(core.position), 10, 1.3f);
            // Debris lifts off the floor into a slow orbit.
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f + 0.3f;
                orbit.Orbit(a, 0.95f + (i % 3) * 0.12f, 0.15f + (i % 4) * 0.32f, 0.55f + (i % 2) * 0.15f);
            }
        }

        private void RestorePlates()
        {
            foreach (var r in plateRenderers) r.enabled = true;
            pieces.Clear();
            orbit.Clear();
        }

        /// <summary>Recolours the baked rune light toward white-hot: once per phase change, never per frame.</summary>
        private void Brighten(float level)
        {
            if (Mathf.Approximately(level, _brightened)) return;
            _brightened = level;
            float heat = Mathf.Clamp01((level - 1f) * 0.45f);
            for (int m = 0; m < litMeshes.Length; m++)
            {
                var src = _litColors[m];
                var dst = _litScratch[m];
                for (int v = 0; v < src.Length; v++)
                {
                    var c = src[v];
                    if (c.a >= 0.08f)
                    {
                        var hot = Color.Lerp(c, Hot, heat);
                        hot.a = Mathf.Min(1f, c.a * (0.6f + 0.4f * level));
                        dst[v] = hot;
                    }
                    else
                    {
                        dst[v] = c;
                    }
                }

                litMeshes[m].colors = dst;
            }
        }

        // ---------- The death ----------

        private void Crumble(float dt)
        {
            float u = _actions.Current == GalioActions.Clip.Death ? _actions.Progress : 1f;
            CrumbleAt(u, 0.3f, 1, wingRenderers, 5, 7);
            if (u >= 0.34f && (_crumbled & 2) == 0)
            {
                _crumbled |= 2;
                DropKey();
            }

            CrumbleAt(u, 0.4f, 4, headRenderers, 4, 6);
            CrumbleAt(u, 0.46f, 8, armRenderers, 6, 8);
            if (u >= 0.52f && (_crumbled & 16) == 0 && PlatesOn) CrumbleAt(u, 0.52f, 16, plateRenderers, 4, 6);
            else _crumbled |= u >= 0.52f ? 16 : 0;
            CrumbleAt(u, 0.55f, 32, bodyRenderers, 9, 10);
            CrumbleAt(u, 0.62f, 64, legRenderers, 5, 6);
            if (u >= 1f && !Crumbled && _actions.Current == GalioActions.Clip.Death)
            {
                Crumbled = true;
            }
        }

        private void CrumbleAt(float u, float moment, int bit, Renderer[] parts, int rubble, int chips)
        {
            if (u < moment || (_crumbled & bit) != 0) return;
            _crumbled |= bit;
            var centre = new Vector3(0, 0, -0.05f);
            foreach (var r in parts)
            {
                if (r == null || !r.enabled) continue;
                var at = transform.InverseTransformPoint(r.bounds.center);
                for (int i = 0; i < rubble; i++)
                {
                    var from = at + new Vector3(pieces.Signed() * 0.15f, pieces.Signed() * 0.15f, pieces.Signed() * 0.15f);
                    var v = new Vector3((from.x - centre.x) * 0.6f + pieces.Signed() * 0.4f, 0.3f + pieces.Next01() * 0.8f, (from.z - centre.z) * 0.4f + pieces.Signed() * 0.4f);
                    pieces.Heap(GalioPieces.Kind.Rubble, from, v, centre, 0.42f, 0.95f, 0.8f + pieces.Next01() * 0.5f);
                }

                for (int i = 0; i < chips; i++)
                {
                    var v = new Vector3(pieces.Signed() * 1.3f, 0.6f + pieces.Next01() * 1.2f, pieces.Signed() * 1.3f);
                    pieces.Throw(GalioPieces.Kind.Chip, at, v, 2.2f);
                }

                r.enabled = false;
                rubble = Mathf.Max(1, rubble / 2);
                chips = Mathf.Max(2, chips / 2);
            }
        }

        private void DropKey()
        {
            if (key == null || _keyFalling) return;
            key.SetParent(transform, true);
            _keyFalling = true;
            _keyVelocity = new Vector3(0.7f, 1.3f, -0.5f);
            _keySpin = new Vector3(-260f, 90f, 160f);
            _keyRest = 0.36f;
            _keyLanding = Quaternion.Euler(0f, 35f, 96f);
        }

        private void StepKey(float dt)
        {
            if (!_keyFalling) return;
            if (!_keyLanded)
            {
                _keyVelocity.y -= GalioPieces.Gravity * dt;
                key.localPosition += _keyVelocity * dt;
                key.localRotation = key.localRotation * Quaternion.Euler(_keySpin * dt);
                if (key.localPosition.y <= _keyRest && _keyVelocity.y < 0f)
                {
                    key.localPosition = new Vector3(key.localPosition.x, _keyRest, key.localPosition.z);
                    if (_keyVelocity.y < -2.2f)
                    {
                        // One clanging bounce before it settles.
                        _keyVelocity = new Vector3(_keyVelocity.x * 0.3f, -_keyVelocity.y * 0.28f, _keyVelocity.z * 0.3f);
                        _keySpin *= 0.35f;
                        Chips(key.localPosition, 4, 0.5f);
                    }
                    else
                    {
                        _keyLanded = true;
                        _keyLandTime = 0f;
                    }
                }
            }
            else
            {
                _keyLandTime += dt;
                key.localRotation = Quaternion.Slerp(key.localRotation, _keyLanding, 1f - Mathf.Exp(-dt * 10f));
            }
        }

        // ---------- Light ----------

        private void Ember(Vector3 at, Vector3 velocity, float life, float size)
        {
            int i = _nextEmber;
            _nextEmber = (_nextEmber + 1) % EmberSlots;
            _emberPos[i] = at;
            _emberVel[i] = velocity;
            _emberAge[i] = 0f;
            _emberLife[i] = life;
            _emberSize[i] = size;
        }

        private void StepEmbers(float dt)
        {
            var orb = OrbCentre();
            float gather = _actions.Extra.Gather;
            for (int i = 0; i < EmberSlots; i++)
            {
                if (_emberLife[i] <= 0f) continue;
                _emberAge[i] += dt;
                if (_emberAge[i] >= _emberLife[i])
                {
                    _emberLife[i] = 0f;
                    continue;
                }

                // While he gathers for a Charge, the embers stream into the ball of light.
                if (gather > 0.05f) _emberVel[i] = Vector3.Lerp(_emberVel[i], (orb - _emberPos[i]) * 3f, dt * 6f * gather);
                _emberVel[i] *= 1f - dt * 0.8f;
                _emberPos[i] += _emberVel[i] * dt + new Vector3(Mathf.Sin(_time * 3f + i) * 0.04f * dt, 0, 0);
            }
        }

        private Vector3 OrbCentre()
        {
            var r = transform.InverseTransformPoint(fistRight.position);
            var l = transform.InverseTransformPoint(fistLeft.position);
            return (r + l) * 0.5f + new Vector3(0, 0.12f, -0.12f);
        }

        private void Light(GalioPose x, float windup, float breath)
        {
            float g = _glow;
            float pulse = 0.88f + 0.12f * Mathf.Sin(_time * 2.3f);

            // Eyes: deep-set ember slits; the rig's blink squints them.
            float eyes = Mathf.Max(0f, (0.9f + x.Eyes + _flare * 0.6f) * Mathf.Min(g, 1.6f) * (Phase == 3 ? 1.25f : 1f));
            for (int s = 0; s < 2; s++)
            {
                var eye = s == 0 ? eyeLeft : eyeRight;
                var at = transform.InverseTransformPoint(eye.position);
                float open = eye.localScale.y;
                float a = Mathf.Clamp01(eyes * 0.9f);
                sprites.Set(s == 0 ? EyeLeftSlot : EyeRightSlot, at, 0.15f * (0.8f + 0.2f * eyes), 0.075f * open * (0.8f + 0.2f * eyes), Hot.WithAlpha(a));
                sprites.Set(s == 0 ? EyeHaloLeftSlot : EyeHaloRightSlot, at, 0.34f * (0.7f + 0.3f * eyes) * (0.6f + 0.4f * open), Glow.WithAlpha(0.45f * a));
            }

            // The lantern in his mouth breathes with him and roars with him.
            var mouthAt = transform.InverseTransformPoint(mouth.position);
            float lantern = Mathf.Clamp01((0.35f + 0.25f * breath + 0.7f * x.Jaw + 0.3f * windup) * Mathf.Min(g, 1.5f));
            sprites.Set(MouthSlot, mouthAt, 0.26f + 0.24f * x.Jaw, 0.16f + 0.2f * x.Jaw, Glow.WithAlpha(lantern));

            // The core behind the portcullis; blazing once the plates are gone.
            var coreAt = transform.InverseTransformPoint(core.position);
            float coreSize = Phase == 3 ? 0.62f : 0.36f;
            sprites.Set(CoreSlot, coreAt, coreSize * 0.55f * pulse, Hot.WithAlpha(Mathf.Clamp01(0.55f * g)));
            sprites.Set(CoreHaloSlot, coreAt, coreSize * (1.2f + 0.2f * pulse) * Mathf.Min(1.4f, 0.6f + 0.4f * g), Glow.WithAlpha(Mathf.Clamp01(0.32f * g)));

            // The Charge's ball of light between his fists.
            if (x.Gather > 0.01f)
            {
                var orb = OrbCentre();
                float flick = 0.9f + 0.1f * Mathf.Sin(_time * 31f);
                float orbSize = (0.12f + 0.4f * x.Gather) * flick;
                sprites.Set(OrbSlot, orb, orbSize, orbSize, Hot.WithAlpha(Mathf.Clamp01(0.3f + x.Gather)), _time * 2f);
                sprites.Set(OrbHaloSlot, orb, (0.3f + 1.0f * x.Gather) * flick, Glow.WithAlpha(0.6f * x.Gather));
            }
            else
            {
                sprites.Hide(OrbSlot);
                sprites.Hide(OrbHaloSlot);
            }

            // A wind-up from the combat code heats the weapon fist.
            if (windup > 0.02f) sprites.Set(FistSlot, transform.InverseTransformPoint(fistRight.position), 0.2f + 0.45f * windup, Glow.WithAlpha(0.75f * windup));
            else sprites.Hide(FistSlot);

            // The lock in his back and the eye of the key's bow.
            float keyLight = _keyFalling ? (_keyLanded ? Mathf.Lerp(0.9f, 0.3f, Mathf.Clamp01(_keyLandTime / 2f)) : 0.9f) : Mathf.Clamp01(0.5f * g * pulse);
            if (!_keyFalling) sprites.Set(KeyholeSlot, transform.InverseTransformPoint(keyhole.position), 0.24f, Glow.WithAlpha(keyLight));
            else sprites.Hide(KeyholeSlot);
            sprites.Set(KeyBowSlot, transform.InverseTransformPoint(keyBow.position), 0.2f, Glow.WithAlpha(keyLight));

            // Candles: on his shoulder until the plates break, at his feet until he falls.
            for (int i = 0; i < CandleSlots; i++)
            {
                int slot = CandleSlot + i;
                bool shoulder = i < candles.Length;
                bool lit = shoulder ? PlatesOn && !Crumbled : !Crumbled;
                if (!lit)
                {
                    sprites.Hide(slot);
                    continue;
                }

                var at = shoulder ? transform.InverseTransformPoint(candles[i].position) : floorCandles[i - candles.Length];
                float level = _candleLevel[i];
                sprites.Set(slot, at + new Vector3(0, 0.03f * level, 0), 0.09f * (2f - level) * 0.6f, 0.16f * level, Palette.Torch.WithAlpha(0.95f));
            }

            // Rune cracks: a slow wave of light runs along them.
            for (int i = 0; i < RuneSlots; i++)
            {
                int slot = RuneSlot + i;
                if (i >= runes.Length || !runes[i].gameObject.activeInHierarchy || Hidden(runes[i]))
                {
                    sprites.Hide(slot);
                    continue;
                }

                float wave = 0.6f + 0.4f * Mathf.Sin(_time * 1.9f - i * 0.75f);
                float a = Mathf.Clamp01(0.42f * g * wave);
                sprites.Set(slot, transform.InverseTransformPoint(runes[i].position), runeSizes[i] * (0.8f + 0.25f * wave) * Mathf.Min(1.5f, 0.7f + 0.3f * g), Deep.WithAlpha(a));
            }

            // Embers.
            for (int i = 0; i < EmberSlots; i++)
            {
                int slot = EmberSlot + i;
                if (_emberLife[i] <= 0f)
                {
                    sprites.Hide(slot);
                    continue;
                }

                float t = _emberAge[i] / _emberLife[i];
                float a = Mathf.Sin(t * Mathf.PI);
                var color = Color.Lerp(Hot, Deep, t);
                color.a = a;
                sprites.Set(slot, _emberPos[i], _emberSize[i] * (1f - 0.4f * t), color);
            }
        }

        /// <summary>A rune whose part has crumbled or broken away stops glowing.</summary>
        private bool Hidden(Transform rune)
        {
            if (!PlatesOn && rune.IsChildOf(plates)) return true;
            if (_crumbled == 0) return false;
            if ((_crumbled & 1) != 0 && (rune.IsChildOf(wingLeft) || rune.IsChildOf(wingRight))) return true;
            if ((_crumbled & 8) != 0 && (rune.IsChildOf(armLeft) || rune.IsChildOf(armRight))) return true;
            if ((_crumbled & 32) != 0 && rune.IsChildOf(body)) return true;
            if ((_crumbled & 64) != 0 && (rune.IsChildOf(legLeft) || rune.IsChildOf(legRight))) return true;
            return false;
        }

        private void CommitLight()
        {
            var viewer = Viewer != null ? Viewer : Camera.main;
            var right = Vector3.right;
            var up = Vector3.up;
            if (viewer != null)
            {
                right = transform.InverseTransformDirection(viewer.transform.right);
                up = transform.InverseTransformDirection(viewer.transform.up);
            }

            sprites.Commit(right, up);
        }
    }
}
