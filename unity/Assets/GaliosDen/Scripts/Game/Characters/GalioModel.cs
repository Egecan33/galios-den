using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Gatekeeper Galio as a living gatehouse: the boss clips, the three phase
    /// looks and the idle life of a colossus of violet masonry. Built by
    /// <see cref="GalioBuilder"/> on the rig's own GameObject; find it with
    /// <see cref="Of"/>. The rig keeps its usual contract (body, head, arms,
    /// legs, eyes, weapon tip, cast origin, weak spot), so combat code that
    /// only knows <see cref="CharacterRig"/> works unchanged, and Galio
    /// answers its plain calls on his own: a wind-up heats his fist and a
    /// knock-back sheds stone chips.
    ///
    /// The phases: Bound (wings tucked, a closed stance), Unbound (a wider
    /// stance, the wings fanned open, hotter seams) and Exposed (the arches on
    /// his chest split into blocks that orbit him at two heights, baring the
    /// round core in its dark collar). Beaten, he drops to one knee, the
    /// lantern in his mouth fades, his shoulder stones fall and the gate key
    /// slides out of his back and plants itself in the floor beside him.
    ///
    /// Clips return their length in seconds; <see cref="Impact"/> says when
    /// the last one's blow lands (the roar peaks, the shell breaks). Call
    /// <see cref="Death"/> instead of <c>Shatter</c>.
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
        private const int MouthHaloSlot = 5;
        private const int CoreSlot = 6;
        private const int CoreHaloSlot = 7;
        private const int RecessSlot = 8;
        private const int OrbSlot = 9;
        private const int OrbHaloSlot = 10;
        private const int FistSlot = 11;
        private const int CandleSlot = 12;
        private const int CandleSlots = 2;
        private const int RuneSlot = CandleSlot + CandleSlots;
        private const int RuneSlots = 8;
        private const int EmberSlot = RuneSlot + RuneSlots;
        private const int EmberSlots = 18;
        internal const int SpriteSlots = EmberSlot + EmberSlots;

        // The orbit of the broken arch: two rings, counter-rotating, tipped so
        // that in front of him the upper ring passes over his head and the
        // lower one under his core, and neither hides the core or his face from
        // the fight camera.
        private const float UpperRing = 1.25f;
        private const float UpperTilt = 0.72f;
        private const float LowerRing = -0.45f;
        private const float LowerTilt = -0.22f;
        private const float ShellStagger = 0.09f;

        private static readonly Color BaseGlow = Palette.GalioGlow;
        private static readonly Color BaseHot = Palette.GalioGlowHot;
        private static readonly Color BaseDeep = Palette.GalioGlowDeep;
        private static readonly Color BaseCoreLight = Palette.GalioCore;
        private static readonly Color BaseTeal = Palette.GalioSigil;
        private static readonly Color BaseEyeLight = Color.Lerp(Palette.GalioSigil, Color.white, 0.35f);

        // Ultimate Galio, the secret sixth boss: the same stone, but every light in him burns red.
        private static readonly Color WrathRed = Palette.Hex(0xFF2A1F);
        private static readonly Color WrathHot = Palette.Hex(0xFF6A3A);
        private static readonly Color WrathDeep = Palette.Hex(0xA8141A);
        private static readonly Color WrathEye = Palette.Hex(0xFF3B2E);

        /// <summary>Ultimate Galio: red glowing eyes, red runes, a red core and lantern.</summary>
        public bool Wrath
        {
            get => _wrath;
            set
            {
                if (_wrath == value) return;
                _wrath = value;
                // The light in his stone is baked before anyone knows which of the two he is.
                if (_sealed) Recolour();
            }
        }

        private bool _wrath;

        /// <summary>
        /// The red leaving him, 0 to 1: his light goes from the wrath's red back
        /// to amber, and his eyes to a warm gold they never had before. Only the
        /// last scene moves it (unity/DESIGN.md, "Scenes"); in a fight it is 0.
        /// </summary>
        public float Peace
        {
            get => _peace;
            set
            {
                float step = Mathf.Round(Mathf.Clamp01(value) * PeaceSteps) / PeaceSteps;
                if (step == _peace) return;
                _peace = step;
                // The light baked into his stone is rewritten once a step, never per frame.
                if (_sealed) Recolour();
            }
        }

        /// <summary>
        /// How much light is left in him, 1 as he fights down to almost none:
        /// a statue again, until something wakes him. Only the scenes move it.
        /// </summary>
        public float Embers
        {
            get => _douse;
            set
            {
                float step = Mathf.Max(0.04f, Mathf.Round(Mathf.Clamp01(value) * PeaceSteps) / PeaceSteps);
                if (step == _douse || Crumbled) return;
                _douse = step;
                _statue = true;
                if (_sealed) Recolour();
            }
        }

        /// <summary>His eyes burn whatever is left of the rest: a shape in the dark that looks at you.</summary>
        public bool Glares { get; set; }

        private bool _statue;
        private const float PeaceSteps = 24f;
        private static readonly Color PeaceEye = Palette.Hex(0xFFB060);
        private static readonly Color PeaceGold = Palette.Hex(0xFF8E2A);
        private float _peace;

        private Color Glow => Wrath ? Color.Lerp(WrathRed, BaseGlow, _peace) : BaseGlow;
        private Color Hot => Wrath ? Color.Lerp(WrathHot, BaseHot, _peace) : BaseHot;
        private Color Deep => Wrath ? Color.Lerp(WrathDeep, BaseDeep, _peace) : BaseDeep;
        private Color CoreLight => Wrath ? Color.Lerp(WrathHot, BaseCoreLight, _peace) : BaseCoreLight;
        private Color Teal => Wrath ? Color.Lerp(WrathRed, PeaceGold, _peace) : BaseTeal;
        private Color EyeLight => Wrath ? Color.Lerp(WrathEye, PeaceEye, _peace) : BaseEyeLight;

        // Where each arch section goes when the shell breaks: ring height, angle (degrees; -90 is in front of him), radius, speed.
        // Sections in build order: outer right, outer left, inner right, inner left, door right, door left.
        private static readonly float[] ShellHeight = { LowerRing, LowerRing, UpperRing, UpperRing, UpperRing, LowerRing };
        private static readonly float[] ShellAngle = { -150f, -30f, -140f, -40f, 80f, 90f };
        private static readonly float[] ShellTilt = { LowerTilt, LowerTilt, UpperTilt, UpperTilt, UpperTilt, LowerTilt };
        private static readonly float[] ShellRadius = { 1.2f, 1.2f, 1.32f, 1.32f, 1.32f, 1.2f };
        private static readonly float[] ShellSpeed = { -0.45f, -0.45f, 0.55f, 0.55f, 0.55f, -0.45f };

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
        internal Transform shoulderStones;
        internal Transform key;
        internal Transform core;
        internal Transform mouth;
        internal Transform eyeLeft;
        internal Transform eyeRight;
        internal Transform fistRight;
        internal Transform fistLeft;
        internal Transform[] candles;
        internal Transform[] runes;
        internal float[] runeSizes;
        internal bool[] runeTeal;
        internal Transform[] shoulders;
        internal Renderer[] plateRenderers;
        internal Renderer[] shoulderRenderers;
        internal Renderer[] wingRenderers;
        internal Renderer[] headRenderers;
        internal Renderer[] armRenderers;
        internal Renderer[] bodyRenderers;
        internal Renderer[] legRenderers;
        internal Vector2Int[] shellRanges;
        internal Matrix4x4[] shellPoses;
        internal Matrix4x4[] stonePoses;
        internal Mesh[] litMeshes;
        internal Quaternion wingLeftClosed;
        internal Quaternion wingLeftOpen;
        internal Quaternion wingRightClosed;
        internal Quaternion wingRightOpen;
        internal Quaternion wingRightSwept;
        internal float restElbow = 12f;
        internal Vector3 offRest;
        internal float wingFold = 0.82f;
        internal GalioPieces pieces;
        internal GalioChains chains;
        internal GalioSprites sprites;

        private GalioActions _actions;
        private Color[][] _litColors;
        private Color[][] _litScratch;
        private Mesh _shellMesh;
        private Vector3[] _shellRest;
        private Vector3[] _shellWork;
        private Quaternion _jawRest;
        private Quaternion _forearmRightRest;
        private Quaternion _forearmLeftRest;
        private Vector3 _rootBase;
        private Vector3 _weaponRest;
        private float _legLeftX;
        private float _legRightX;
        private bool _sealed;
        private float _time;
        private float _glow = 1f;
        private float _heat = 1f;
        private float _douse = 1f;
        private float _stance;

        // The shell: which sections have broken away, and the clock that staggers them.
        private int _shellOut;
        private bool _shellBreaking;
        private float _shellClock;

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

        // Embers: rising motes of seam light.
        private readonly Vector3[] _emberPos = new Vector3[EmberSlots];
        private readonly Vector3[] _emberVel = new Vector3[EmberSlots];
        private readonly float[] _emberAge = new float[EmberSlots];
        private readonly float[] _emberLife = new float[EmberSlots];
        private readonly float[] _emberSize = new float[EmberSlots];
        private int _nextEmber;

        // Knock-backs the combat code gives the rig, read back off its root.
        private float _recoilPrev;
        private float _recoilCooldown;

        // The defeat
        private bool _stonesDown;
        private int _douseStep;
        private bool _keyFalling;
        private bool _keyLanded;
        private float _keyTime;
        private Vector3 _keyFrom;
        private Quaternion _keyFromRotation;

        /// <summary>The Galio built on <paramref name="rig"/>, or null for any other enemy.</summary>
        public static GalioModel Of(CharacterRig rig) => rig != null ? rig.GetComponent<GalioModel>() : null;

        public CharacterRig Rig => rig;

        /// <summary>1, 2 or 3: Bound (wings tucked); Unbound (wider stance, wings open, hotter seams); Exposed (the arch shell orbiting, the core bare).</summary>
        public int Phase { get; private set; } = 1;

        /// <summary>Seconds after the last clip started at which its blow lands.</summary>
        public float Impact => _actions != null ? _actions.Impact : 0f;

        /// <summary>True while a clip plays (a finished death counts as done).</summary>
        public bool Busy => _actions != null && _actions.Busy && !Crumbled;

        /// <summary>The clip playing now.</summary>
        public GalioActions.Clip Clip => _actions != null ? _actions.Current : GalioActions.Clip.None;

        /// <summary>True once the defeat has run its course: on one knee, dark, the key planted beside him.</summary>
        public bool Crumbled { get; private set; }

        /// <summary>True while the stepped arches are whole on his chest (phases 1 and 2).</summary>
        public bool PlatesOn => _shellOut == 0 && plateRenderers != null && plateRenderers.Length > 0 && plateRenderers[0].enabled;

        /// <summary>0 folded, 1 fully spread, this frame.</summary>
        public float WingSpread { get; private set; }

        /// <summary>0 his bound stance, 1 the wide stance of the later phases, this frame.</summary>
        public float Stance { get; private set; }

        /// <summary>The camera his light faces; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>The round core behind the arches on his chest: the cast origin and the weak spot.</summary>
        public Transform Core => core;

        /// <summary>The gate key down his spine; it falls when he is beaten.</summary>
        public Transform Key => key;

        /// <summary>His mouth, where the little lantern hangs: roars and breath start here.</summary>
        public Transform Mouth => mouth;

        /// <summary>Stone pieces out in the world now (chips, grit, blocks, dust, the orbiting shell, rubble).</summary>
        public int LoosePieces => pieces != null ? pieces.Active : 0;

        /// <summary>Arch sections orbiting him now (phase 3).</summary>
        public int Orbiting => pieces != null ? pieces.Orbiting : 0;

        /// <summary>Floor blocks a slam lifted that are still out.</summary>
        public int BlocksOut => pieces != null ? pieces.Out(GalioPieces.Kind.Block) : 0;

        /// <summary>How lit he is: 1 in the fight, stepping toward 0 as he goes dark in defeat.</summary>
        public float Lit => _douse;

        /// <summary>True when the shoulder stones are still on him (they fall in defeat).</summary>
        public bool StonesOn => !_stonesDown;

        /// <summary>
        /// True when no orbiting arch section comes within <paramref name="clearance"/>
        /// (world units) of the sight line from <paramref name="eye"/> to his core.
        /// </summary>
        public bool CoreInSight(Vector3 eye, float clearance)
        {
            if (pieces == null || shellPoses == null) return true;
            var to = core.position;
            var line = to - eye;
            float length2 = line.sqrMagnitude;
            for (int i = 0; i < shellPoses.Length; i++)
            {
                if (!pieces.FragmentOut(i, out var local)) continue;
                var at = transform.TransformPoint(local);
                float t = Mathf.Clamp01(Vector3.Dot(at - eye, line) / length2);
                if ((eye + line * t - at).magnitude < clearance) return false;
            }

            return true;
        }

        // ---------- Clips ----------

        /// <summary>Rises from a crouch, eye slots and seams kindling, wings flare, and he roars. Impact: the roar.</summary>
        public float Intro()
        {
            if (Crumbled) return 0f;
            return _actions.Intro();
        }

        /// <summary>A roar with fists flung wide and wings half flared. Impact: the roar's peak.</summary>
        public float Roar() => Crumbled ? 0f : _actions.Roar();

        /// <summary>
        /// Phase 2: the stance widens, the wings fan open and the seams burn
        /// hotter. Phase 3: the arches split from his chest and orbit him,
        /// baring the core. Impact: the moment of the change.
        /// </summary>
        public float PhaseShift(int phase)
        {
            if (Crumbled) return 0f;
            phase = Mathf.Clamp(phase, 1, 3);
            return _actions.PhaseShift(phase);
        }

        /// <summary>A hooked backhand with the cuffed right fist.</summary>
        public float Strike() => Crumbled ? 0f : _actions.Strike();

        /// <summary>Both fists raised overhead and planted in the floor on the same frame; blocks lift around them.</summary>
        public float Heavy() => Crumbled ? 0f : _actions.Heavy();

        /// <summary>He pitches into a diagonal, draws light into his core, holds, then drives forward.</summary>
        public float Charge() => Crumbled ? 0f : _actions.Charge();

        /// <summary>The hips twist, the torso follows and the near wing scythes flat across the floor, raising dust.</summary>
        public float Sweep() => Crumbled ? 0f : _actions.Sweep();

        /// <summary>A flinch: chips fly off his chest, the seams flicker.</summary>
        public float Hit(bool heavy) => Crumbled ? 0f : _actions.Hit(heavy);

        /// <summary>A stagger: rocked, a knee gives, the light gutters, he hauls himself up.</summary>
        public float Stagger() => Crumbled ? 0f : _actions.Stagger();

        /// <summary>A last flare, then down on one knee: the lantern fades, the shoulder stones fall, the key slides out and plants itself in the floor. Impact: the fall.</summary>
        public float Death() => Crumbled ? 0f : _actions.Death();

        /// <summary>Goes down on one knee and stays there (the last scene). See <see cref="Offer"/>.</summary>
        public float Kneel() => Crumbled ? 0f : _actions.Kneel();

        /// <summary>The same, already done when the picture opens.</summary>
        public void KneelAtOnce()
        {
            if (!Crumbled) _actions.KneelAtOnce();
        }

        /// <summary>The gate key down his back: hidden once it is in his hand.</summary>
        public void ShowKey(bool shown)
        {
            if (key != null) key.gameObject.SetActive(shown);
        }

        /// <summary>While kneeling: how far his left hand is held out, 0 to 1.</summary>
        public float Offer
        {
            get => _actions != null ? _actions.Offer : 0f;
            set { if (_actions != null) _actions.Offer = value; }
        }

        /// <summary>Where he looks, in degrees over what his clip asks: x lifts his head, y turns it.</summary>
        public Vector2 Look
        {
            get => _actions != null ? _actions.Look : default;
            set { if (_actions != null) _actions.Look = value; }
        }

        /// <summary>Gets up off his knee.</summary>
        public void Stand() => _actions?.Stand();

        /// <summary>His left hand: what he holds out hangs here.</summary>
        public Transform OpenHand => fistLeft;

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
            _weaponRest = rig.weaponRest;
            _legLeftX = legLeft.localPosition.x;
            _legRightX = legRight.localPosition.x;
            _litColors = new Color[litMeshes.Length][];
            _litScratch = new Color[litMeshes.Length][];
            for (int i = 0; i < litMeshes.Length; i++)
            {
                _litColors[i] = litMeshes[i].colors;
                _litScratch[i] = new Color[_litColors[i].Length];
            }

            if (plateRenderers.Length > 0)
            {
                _shellMesh = plateRenderers[0].GetComponent<MeshFilter>().sharedMesh;
                _shellRest = _shellMesh.vertices;
                _shellWork = (Vector3[])_shellRest.Clone();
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

        /// <summary>Poses the jaw, elbows, wings and stance, runs the idle life and the light. Allocates nothing.</summary>
        public void Tick(float dt)
        {
            if (!_sealed || dt <= 0f) return;
            _time += dt;
            var x = _actions.Extra;
            float windup = Mathf.Clamp01(rig.windup);
            bool dying = _actions.Current == GalioActions.Clip.Death;

            DetectKnockBack(dt);

            // Seam light: the phase's level, the clip's, a wind-up's, dimmed as he goes dark.
            float phaseGlow = Phase == 1 ? 1f : Phase == 2 ? 1.3f : 1.6f;
            _glow = Mathf.Max(0f, phaseGlow * x.Glow * (1f + 0.6f * windup) * _douse);
            float tremor = x.Tremor > 0f ? Mathf.Sin(_time * 63f) * x.Tremor : 0f;

            // The stance widens once he is unbound; the legs step out (the rig splays and lowers them).
            _stance = Mathf.MoveTowards(_stance, Phase >= 2 ? 1f : 0f, dt * 1.4f);
            Stance = _stance * _stance * (3f - 2f * _stance);
            if (!rig.IsDead)
            {
                SetX(legLeft, _legLeftX + 0.06f * Stance);
                SetX(legRight, _legRightX - 0.06f * Stance);
                rig.weaponRest = _weaponRest + new Vector3(0, 0, -8f * Stance);
            }

            // Jaw: breathes a little, opens on a roar or a wind-up.
            float breath = Mathf.Sin(_time * Mathf.PI * 2f * 0.22f) * 0.5f + 0.5f;
            jaw.localRotation = _jawRest * Quaternion.Euler(-(x.Jaw * 24f + windup * 8f + breath * 2f), 0, 0);

            // Elbows: a resting bend, what the clip asks, a fist drawn back for a wind-up.
            forearmRight.localRotation = _forearmRightRest * Quaternion.Euler(restElbow + x.ElbowRight + windup * 50f + tremor, 0, 0);
            forearmLeft.localRotation = _forearmLeftRest * Quaternion.Euler(restElbow + x.ElbowLeft + windup * 12f - tremor, 0, 0);

            PoseWings(x, windup);
            if (!dying && !Crumbled) IdleLife(dt);
            pieces.OrbitCentre = transform.InverseTransformPoint(core.position) + new Vector3(0, 0, 0.12f);
            StepShell(dt);
            if (dying || Crumbled) Defeat();
            StepKey(dt);
            StepEmbers(dt);
            Light(x, windup, breath);
            pieces.Tick(dt);
            chains.Tick(dt);
            CommitLight();
        }

        private static void SetX(Transform t, float x)
        {
            var p = t.localPosition;
            if (Mathf.Abs(p.x - x) < 1e-5f) return;
            t.localPosition = new Vector3(x, p.y, p.z);
        }

        private void PoseWings(GalioPose x, float windup)
        {
            float phaseSpread = Phase == 1 ? 0f : Phase == 2 ? 0.8f : 0.9f;
            float spread = Mathf.Lerp(phaseSpread, x.Spread, Mathf.Clamp01(x.SpreadWeight)) + windup * 0.1f;
            spread = Mathf.Clamp01(spread);
            WingSpread = spread;
            float twitch = _twitch > 0f ? Mathf.Sin((1f - _twitch / 0.5f) * Mathf.PI) * 5f : 0f;
            float breathe = Mathf.Sin(_time * 1.38f) * 1f;
            float flapLeft = x.Flap + breathe + (_twitchSide > 0 ? twitch : 0f);
            float flapRight = x.Flap + breathe + (_twitchSide < 0 ? twitch : 0f);
            wingLeft.localRotation = Quaternion.Slerp(wingLeftClosed, wingLeftOpen, spread) * Quaternion.Euler(0, 0, flapLeft);
            var right = Quaternion.Slerp(wingRightClosed, wingRightOpen, spread);
            if (x.Sweep > 0.001f) right = Quaternion.Slerp(right, wingRightSwept, x.Sweep);
            wingRight.localRotation = right * Quaternion.Euler(0, 0, -flapRight);

            // Tucked, the slabs close up like a shut fan; they open out as the wing spreads.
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

            // The eye slots flare from time to time.
            _nextFlare -= dt;
            if (_flare > 0f) _flare = Mathf.Max(0f, _flare - dt * 2.5f);
            if (_nextFlare <= 0f)
            {
                _nextFlare = Random.Range(3f, 7f);
                _flare = 1f;
            }

            // Embers rise out of the amber seams, or off the bare core.
            float rate = Phase == 1 ? 1.6f : Phase == 2 ? 2.8f : 4.5f;
            _emberClock += dt * rate * Mathf.Clamp(_glow, 0.3f, 2f);
            while (_emberClock >= 1f)
            {
                _emberClock -= 1f;
                Vector3 at;
                if (!PlatesOn)
                {
                    at = transform.InverseTransformPoint(core.position) + new Vector3(pieces.Signed() * 0.12f, pieces.Signed() * 0.12f, -0.02f);
                }
                else
                {
                    int r = Random.Range(0, runes.Length);
                    if (runeTeal[r]) continue;
                    at = transform.InverseTransformPoint(runes[r].position);
                }

                Ember(at, new Vector3(pieces.Signed() * 0.06f, 0.3f + pieces.Next01() * 0.25f, pieces.Signed() * 0.06f - 0.05f), 1.4f + pieces.Next01(), 0.045f);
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
                    for (int i = 0; i < 8; i++) Ember(m, new Vector3(pieces.Signed() * 0.5f, 0.3f + pieces.Next01() * 0.5f, -0.7f - pieces.Next01() * 0.6f), 1.0f, 0.06f);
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
                    Slam();
                    break;
                case GalioEvent.ChargeRelease:
                {
                    var orb = OrbCentre();
                    for (int i = 0; i < 14; i++) Ember(orb, new Vector3(pieces.Signed() * 0.7f, pieces.Signed() * 0.5f, -1.4f - pieces.Next01() * 1.2f), 0.7f, 0.07f);
                    Dust(transform.InverseTransformPoint(legLeft.position), 0f, 3);
                    break;
                }

                case GalioEvent.SweepLands:
                    // The wing's edge drags an arc of dust from his right round to the front.
                    for (int i = 0; i < 7; i++)
                    {
                        float a = Mathf.Lerp(200f, 285f, i / 6f) * Mathf.Deg2Rad;
                        var at = new Vector3(Mathf.Cos(a) * 1.35f, 0.04f, Mathf.Sin(a) * 1.1f - 0.1f);
                        var along = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a) * 0.8f);
                        pieces.Throw(GalioPieces.Kind.Dust, at, along * (1.4f + pieces.Next01() * 0.6f) + Vector3.up * (0.5f + pieces.Next01() * 0.4f), 0.9f, 0.8f + pieces.Next01() * 0.5f);
                    }

                    for (int i = 0; i < 6; i++)
                    {
                        var at = new Vector3(-0.9f + i * 0.3f, 0.05f, -0.9f + Mathf.Sin(i) * 0.1f);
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
                    pieces.ScatterOrbit(1.6f);
                    Dust(new Vector3(0, 0, -0.2f), 0.9f, 5);
                    Grit(10);
                    break;
            }
        }

        /// <summary>Both fists hit the floor: seven blocks lift out of it in a ring round them, with chips, grit and dust.</summary>
        private void Slam()
        {
            var r = transform.InverseTransformPoint(fistRight.position);
            var l = transform.InverseTransformPoint(fistLeft.position);
            var at = (r + l) * 0.5f;
            at.y = 0.05f;
            const int blocks = 7;
            for (int i = 0; i < blocks; i++)
            {
                float a = (i / (float)blocks * 300f - 240f + pieces.Signed() * 10f) * Mathf.Deg2Rad;
                var from = at + new Vector3(Mathf.Cos(a) * 0.8f, 0.02f, Mathf.Sin(a) * 0.55f);
                var v = new Vector3(Mathf.Cos(a) * 0.5f, 2.6f + pieces.Next01() * 0.9f, Mathf.Sin(a) * 0.4f);
                pieces.Throw(GalioPieces.Kind.Block, from, v, 1.4f, 1f + pieces.Next01() * 0.35f);
            }

            for (int i = 0; i < 8; i++)
            {
                float a = pieces.Next01() * Mathf.PI * 2f;
                float speed = 1.2f + pieces.Next01() * 1.4f;
                pieces.Throw(GalioPieces.Kind.Chip, at, new Vector3(Mathf.Cos(a) * speed, 1.6f + pieces.Next01() * 1.6f, Mathf.Sin(a) * speed), 1.3f);
            }

            Dust(at, 0.5f, 6);
            for (int i = 0; i < 6; i++) Ember(at + Vector3.up * 0.1f, new Vector3(pieces.Signed() * 0.8f, 0.6f + pieces.Next01() * 0.6f, pieces.Signed() * 0.8f), 0.8f, 0.05f);
            Grit(6);
        }

        /// <summary>Low puffs of stone dust rolling out from <paramref name="at"/>.</summary>
        private void Dust(Vector3 at, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = pieces.Next01() * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var from = at + dir * radius;
                from.y = 0.04f;
                pieces.Throw(GalioPieces.Kind.Dust, from, dir * (0.8f + pieces.Next01() * 0.8f) + Vector3.up * 0.4f, 0.8f, 0.8f + pieces.Next01() * 0.6f);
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
            if (phase >= 3 && from < 3) BreakShell(burst);
            if (phase < 3 && from >= 3) RestoreShell();
            _heat = phase == 1 ? 1f : phase == 2 ? 1.6f : 2.2f;
            Recolour();
            if (burst)
            {
                var c = transform.InverseTransformPoint(core.position);
                for (int i = 0; i < 10; i++) Ember(c, new Vector3(pieces.Signed() * 0.9f, pieces.Next01() * 0.9f, -0.4f - pieces.Next01() * 0.8f), 1.0f, 0.06f);
                Grit(10);
            }
        }

        /// <summary>
        /// The arches split off his chest. In a phase shift the sections go one
        /// after another, outer first, each bursting outward and swinging round
        /// onto its ring; jumping straight to the phase puts them all in orbit.
        /// </summary>
        private void BreakShell(bool burst)
        {
            if (_shellOut != 0 || _shellMesh == null) return;
            if (!burst)
            {
                for (int i = 0; i < shellPoses.Length; i++) Release(i, false);
                return;
            }

            _shellBreaking = true;
            _shellClock = 0f;
            Release(0, true);
            Chips(transform.InverseTransformPoint(core.position), 10, 1.3f);
        }

        private void StepShell(float dt)
        {
            if (!_shellBreaking) return;
            _shellClock += dt;
            for (int i = 0; i < shellPoses.Length; i++)
            {
                if ((_shellOut & (1 << i)) == 0 && _shellClock >= i * ShellStagger) Release(i, true);
            }
        }

        private void Release(int section, bool lift)
        {
            _shellOut |= 1 << section;
            // The section leaves the baked shell: its vertices fold to one point, a one-off upload.
            var range = shellRanges[section];
            var pin = _shellRest[range.x];
            for (int v = range.x; v < range.x + range.y; v++) _shellWork[v] = pin;
            _shellMesh.SetVertices(_shellWork);

            var pose = transform.worldToLocalMatrix * plates.localToWorldMatrix * shellPoses[section];
            pieces.OrbitFragment(section, pose, ShellAngle[section] * Mathf.Deg2Rad, ShellRadius[section], ShellHeight[section], ShellTilt[section], ShellSpeed[section], lift);
            if (lift)
            {
                var at = (Vector3)pose.GetColumn(3);
                for (int i = 0; i < 3; i++) Ember(at, new Vector3(pieces.Signed() * 0.6f, 0.3f + pieces.Next01() * 0.5f, -0.5f - pieces.Next01() * 0.5f), 0.9f, 0.05f);
            }

            if (_shellOut == (1 << shellPoses.Length) - 1)
            {
                // Every section is out: the shell's draw call stops.
                _shellBreaking = false;
                foreach (var r in plateRenderers) r.enabled = false;
            }
        }

        private void RestoreShell()
        {
            _shellBreaking = false;
            _shellOut = 0;
            if (_shellMesh != null)
            {
                System.Array.Copy(_shellRest, _shellWork, _shellRest.Length);
                _shellMesh.SetVertices(_shellWork);
            }

            foreach (var r in plateRenderers) r.enabled = true;
            pieces.Clear();
        }

        /// <summary>
        /// Recolours the baked light: the amber seams run toward white-hot with
        /// the phase (the teal sigils and eye slots stay teal, or red on the secret boss), and everything
        /// dims as he goes dark. Once per change, never per frame.
        /// </summary>
        private void Recolour()
        {
            float heat = Mathf.Clamp01((_heat - 1f) * 0.45f);
            for (int m = 0; m < litMeshes.Length; m++)
            {
                var src = _litColors[m];
                var dst = _litScratch[m];
                for (int v = 0; v < src.Length; v++)
                {
                    var c = src[v];
                    if (c.a < 0.04f)
                    {
                        dst[v] = c;
                        continue;
                    }

                    bool warm = c.r > c.b + 0.1f;
                    var own = c;
                    // The secret boss: eyes and runes are red, core and lantern burn down to embers, until the last scene.
                    if (_wrath) own = Color.Lerp(warm ? Color.Lerp(c, WrathHot, 0.6f) : WrathRed, warm ? c : PeaceGold, _peace);
                    var lit = warm ? Color.Lerp(own, Hot, heat) : own;
                    float level = warm ? 0.6f + 0.4f * _heat : 1f;
                    lit.a = Mathf.Min(1f, c.a * level * _douse);
                    if (_statue)
                    {
                        // A stone whose light has gone out is dark there too, not pale.
                        float tone = Mathf.Lerp(0.14f, 1f, _douse);
                        lit.r *= tone;
                        lit.g *= tone;
                        lit.b *= tone;
                    }

                    dst[v] = lit;
                }

                litMeshes[m].colors = dst;
            }
        }

        // ---------- The defeat ----------

        private void Defeat()
        {
            float u = _actions.Current == GalioActions.Clip.Death ? _actions.Progress : 1f;
            if (u >= 0.34f && !_keyFalling) DropKey();
            if (u >= 0.4f && !_stonesDown) DropStones();
            // The light goes in steps: three recolours in all.
            int step = u >= 0.78f ? 3 : u >= 0.56f ? 2 : u >= 0.3f ? 1 : 0;
            if (step > _douseStep)
            {
                _douseStep = step;
                _douse = step == 1 ? 0.6f : step == 2 ? 0.3f : 0.08f;
                Recolour();
            }

            if (u >= 1f && !Crumbled && _actions.Current == GalioActions.Clip.Death) Crumbled = true;
        }

        /// <summary>His shoulder stones, with their lichen, wax and candle, tip off and land at his sides.</summary>
        private void DropStones()
        {
            _stonesDown = true;
            foreach (var r in shoulderRenderers) r.enabled = false;
            var toRoot = transform.worldToLocalMatrix * shoulderStones.localToWorldMatrix;
            int first = shellPoses.Length;
            for (int i = 0; i < stonePoses.Length; i++)
            {
                var pose = toRoot * stonePoses[i];
                var p = (Vector3)pose.GetColumn(3);
                float side = p.x >= 0f ? 1f : -1f;
                var v = new Vector3(side * (0.7f + pieces.Next01() * 0.5f), 0.6f + pieces.Next01() * 0.5f, -0.2f + pieces.Signed() * 0.3f);
                pieces.Break(first + i, pose, v, 0f, 0.1f);
            }

            for (int i = 0; i < 6; i++)
            {
                var at = transform.InverseTransformPoint(shoulders[i % shoulders.Length].position);
                var v = new Vector3(Mathf.Sign(at.x) * (0.5f + pieces.Next01() * 0.5f), 0.3f + pieces.Next01() * 0.4f, pieces.Signed() * 0.4f);
                pieces.Heap(GalioPieces.Kind.Rubble, at, v, new Vector3(0, 0, -0.1f), 0.12f, 1.4f, 0.7f + pieces.Next01() * 0.4f);
            }

            Grit(10);
        }

        private void DropKey()
        {
            if (key == null || _keyFalling) return;
            key.SetParent(transform, true);
            _keyFalling = true;
            _keyTime = 0f;
            _keyFrom = key.localPosition;
            _keyFromRotation = key.localRotation;
        }

        /// <summary>
        /// The key slides out of his back and drops wards-first: the wards bite
        /// into the floor beside him, then the shaft tips over onto a lean and
        /// rocks to rest. Posed from its own clock, so it settles the same way
        /// at any frame rate.
        /// </summary>
        private void StepKey(float dt)
        {
            if (!_keyFalling) return;
            const float fall = 0.6f;
            const float lean = 22f;
            _keyTime += dt;
            var land = new Vector3(0.8f, -0.04f, 0.4f);
            var axis = Vector3.Cross(Vector3.up, new Vector3(0.55f, 0f, 0.83f)).normalized;
            var turn = Quaternion.Euler(0f, 18f, 0f);
            float f = Mathf.Clamp01(_keyTime / fall);
            if (f < 1f)
            {
                float drop = f * f;
                var at = Vector3.Lerp(_keyFrom, land, drop) + new Vector3(0, Mathf.Sin(f * Mathf.PI) * 0.15f, 0);
                float tip = Mathf.Clamp01((f - 0.25f) / 0.75f);
                var goal = Quaternion.AngleAxis(lean * tip * tip, axis) * turn;
                key.localPosition = at;
                key.localRotation = Quaternion.Slerp(_keyFromRotation, goal, f * (2f - f));
                return;
            }

            if (!_keyLanded)
            {
                _keyLanded = true;
                Chips(land + new Vector3(0, 0.05f, 0), 5, 0.6f);
                Dust(land, 0.1f, 4);
            }

            float t = _keyTime - fall;
            float wobble = t < 3f ? 7f * Mathf.Exp(-t * 3.2f) * Mathf.Sin(t * 14f) : 0f;
            key.localPosition = land;
            key.localRotation = Quaternion.AngleAxis(lean + wobble, axis) * turn;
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

                // While he gathers for a Charge, the embers stream into his core.
                if (gather > 0.05f) _emberVel[i] = Vector3.Lerp(_emberVel[i], (orb - _emberPos[i]) * 3f, dt * 6f * gather);
                _emberVel[i] *= 1f - dt * 0.8f;
                _emberPos[i] += _emberVel[i] * dt + new Vector3(Mathf.Sin(_time * 3f + i) * 0.04f * dt, 0, 0);
            }
        }

        /// <summary>Where a Charge's light gathers: just in front of the core in his chest.</summary>
        private Vector3 OrbCentre() => transform.InverseTransformPoint(core.position) + new Vector3(0, 0.02f, -0.14f);

        private void Light(GalioPose x, float windup, float breath)
        {
            float g = _glow;
            float pulse = 0.88f + 0.12f * Mathf.Sin(_time * 2.3f);

            // Eye slots: pale teal bars, kept soft; the rig's blink squints them.
            float eyes = Mathf.Max(0f, (0.8f + x.Eyes + _flare * 0.5f) * Mathf.Min(g, 1.5f) * (Phase == 3 ? 1.15f : 1f));
            if (Glares) eyes = Mathf.Max(eyes, 1.6f);
            for (int s = 0; s < 2; s++)
            {
                var eye = s == 0 ? eyeLeft : eyeRight;
                var at = transform.InverseTransformPoint(eye.position);
                float open = eye.localScale.y;
                float a = Mathf.Clamp01(eyes * 0.5f) * (Wrath ? 0.95f : 0.55f);
                float wide = Wrath ? 1.25f : 1f;
                sprites.Set(s == 0 ? EyeLeftSlot : EyeRightSlot, at, 0.15f * wide * (0.85f + 0.15f * eyes), 0.05f * wide * open, EyeLight.WithAlpha(a));
                sprites.Set(s == 0 ? EyeHaloLeftSlot : EyeHaloRightSlot, at, 0.26f * (Wrath ? 1.6f : 1f) * (0.8f + 0.2f * open), Teal.WithAlpha((Wrath ? 0.6f : 0.35f) * a));
            }

            // The lantern in his mouth breathes with him and roars with him; it fades as he falls.
            var mouthAt = transform.InverseTransformPoint(mouth.position);
            float lantern = Mathf.Clamp01((0.6f + 0.2f * breath + 0.4f * x.Jaw + 0.2f * windup) * Mathf.Min(g, 1.4f));
            sprites.Set(MouthSlot, mouthAt, 0.11f + 0.04f * x.Jaw, 0.13f + 0.04f * x.Jaw, Hot.WithAlpha(lantern));
            sprites.Set(MouthHaloSlot, mouthAt, 0.36f + 0.2f * x.Jaw, Glow.WithAlpha(0.5f * lantern));

            // The core: hidden behind the arches until they break, then a round yellow sun.
            var coreAt = transform.InverseTransformPoint(core.position);
            if (!PlatesOn)
            {
                float bare = Mathf.Clamp01(g * 0.7f);
                sprites.Set(CoreSlot, coreAt, 0.24f * pulse, CoreLight.WithAlpha(0.45f * bare));
                sprites.Set(CoreHaloSlot, coreAt, 0.62f * (0.9f + 0.1f * pulse), Glow.WithAlpha(0.3f * bare));
                sprites.Set(RecessSlot, coreAt + new Vector3(0, 0.04f, 0.02f), 0.95f, 1.1f, Deep.WithAlpha(0.16f * bare));
            }
            else
            {
                sprites.Hide(CoreSlot);
                sprites.Hide(CoreHaloSlot);
                sprites.Hide(RecessSlot);
            }

            // A Charge's light gathered at his core.
            if (x.Gather > 0.01f)
            {
                var orb = OrbCentre();
                float flick = 0.9f + 0.1f * Mathf.Sin(_time * 31f);
                float orbSize = (0.12f + 0.36f * x.Gather) * flick;
                sprites.Set(OrbSlot, orb, orbSize, orbSize, CoreLight.WithAlpha(Mathf.Clamp01(0.3f + x.Gather)), _time * 2f);
                sprites.Set(OrbHaloSlot, orb, (0.3f + 0.9f * x.Gather) * flick, Glow.WithAlpha(0.6f * x.Gather));
            }
            else
            {
                sprites.Hide(OrbSlot);
                sprites.Hide(OrbHaloSlot);
            }

            // A wind-up from the combat code heats the weapon fist.
            if (windup > 0.02f) sprites.Set(FistSlot, transform.InverseTransformPoint(fistRight.position), 0.2f + 0.45f * windup, Glow.WithAlpha(0.75f * windup));
            else sprites.Hide(FistSlot);

            // Candles on his shoulder, out once the stones fall.
            for (int i = 0; i < CandleSlots; i++)
            {
                int slot = CandleSlot + i;
                if (i >= candles.Length || _stonesDown || Crumbled)
                {
                    sprites.Hide(slot);
                    continue;
                }

                var at = transform.InverseTransformPoint(candles[i].position);
                float level = _candleLevel[i];
                sprites.Set(slot, at + new Vector3(0, 0.03f * level, 0), 0.08f * (2f - level) * 0.6f, 0.14f * level, Palette.Torch.WithAlpha(0.95f));
            }

            // Sigils and seams: a slow wave of light runs along them.
            for (int i = 0; i < RuneSlots; i++)
            {
                int slot = RuneSlot + i;
                if (i >= runes.Length || (!PlatesOn && runes[i].IsChildOf(plates)))
                {
                    sprites.Hide(slot);
                    continue;
                }

                float wave = 0.6f + 0.4f * Mathf.Sin(_time * 1.9f - i * 0.75f);
                var at = transform.InverseTransformPoint(runes[i].position);
                if (runeTeal[i])
                {
                    float a = Mathf.Clamp01(0.32f * Mathf.Min(g, 1.3f) * wave);
                    sprites.Set(slot, at, runeSizes[i] * (0.85f + 0.2f * wave), Teal.WithAlpha(a));
                }
                else
                {
                    float a = Mathf.Clamp01(0.36f * g * wave);
                    sprites.Set(slot, at, runeSizes[i] * (0.8f + 0.25f * wave) * Mathf.Min(1.5f, 0.7f + 0.3f * g), Deep.WithAlpha(a));
                }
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
