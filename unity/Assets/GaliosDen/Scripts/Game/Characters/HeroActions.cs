using GaliosDen.Core.Combat;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The class ability's flourish.</summary>
    public enum CastStyle
    {
        RaiseShield,
        Salute,
        Stomp,
        Throw,
        Strum,
    }

    /// <summary>A short idle flourish a gene plays now and then while nothing else is happening.</summary>
    public enum HeroGesture
    {
        None,
        Yawn,
        Cough,
        GlanceBack,
        HeadShake,
        Flourish,
        Stretch,
        Stomp,
        Hop,
        Stumble,
        LookDown,
        Hitch,
        Sip,
        Twirl,
        Peer,
        Flinch,
        PatBelly,
        LookAtPet,
        Crow,
        Fumble,
    }

    /// <summary>
    /// How a gene moves the idle, on top of the rig's breathing and bob.
    /// Amounts add up across genes and are clamped; gestures queue up to three.
    /// </summary>
    public struct HeroIdle
    {
        /// <summary>Degrees of slow side-to-side roll (a boat, a daydream, a doze).</summary>
        public float Sway;

        /// <summary>Sway cycles per second; 0 uses 0.3.</summary>
        public float SwayRate;

        /// <summary>Metres of springy bounce on the toes.</summary>
        public float Bounce;

        /// <summary>Degrees of hand tremor (1 is Shaky Hands).</summary>
        public float Tremor;

        /// <summary>Degrees of a fast whole-body shiver.</summary>
        public float Shiver;

        /// <summary>How often (per second) the head snaps to look somewhere else.</summary>
        public float Dart;

        /// <summary>Nodding off: the head sinks and jerks back up (1 is a deep doze).</summary>
        public float Nod;

        /// <summary>Head bobbing to a beat only the heir hears.</summary>
        public float Beat;

        /// <summary>Heavy, angry or tired breathing through the shoulders.</summary>
        public float Huff;

        /// <summary>A tapping foot (1 is Restless).</summary>
        public float Tap;

        public HeroGesture Gesture1;
        public HeroGesture Gesture2;
        public HeroGesture Gesture3;

        /// <summary>Adds another gene's idle: amounts add, gestures fill the free places.</summary>
        public void Add(HeroIdle other)
        {
            Sway += other.Sway;
            SwayRate = Mathf.Max(SwayRate, other.SwayRate);
            Bounce += other.Bounce;
            Tremor += other.Tremor;
            Shiver += other.Shiver;
            Dart += other.Dart;
            Nod += other.Nod;
            Beat += other.Beat;
            Huff += other.Huff;
            Tap += other.Tap;
            AddGesture(other.Gesture1);
            AddGesture(other.Gesture2);
            AddGesture(other.Gesture3);
        }

        public void AddGesture(HeroGesture gesture)
        {
            if (gesture == HeroGesture.None || gesture == Gesture1 || gesture == Gesture2 || gesture == Gesture3) return;
            if (Gesture1 == HeroGesture.None) Gesture1 = gesture;
            else if (Gesture2 == HeroGesture.None) Gesture2 = gesture;
            else if (Gesture3 == HeroGesture.None) Gesture3 = gesture;
        }

        /// <summary>Keeps three genes together from shaking the heir apart.</summary>
        public void Clamp()
        {
            Sway = Mathf.Min(Sway, 6f);
            Bounce = Mathf.Min(Bounce, 0.035f);
            Tremor = Mathf.Min(Tremor, 1.5f);
            Shiver = Mathf.Min(Shiver, 1f);
            Dart = Mathf.Min(Dart, 1.2f);
            Nod = Mathf.Min(Nod, 1f);
            Beat = Mathf.Min(Beat, 1f);
            Huff = Mathf.Min(Huff, 1.2f);
            Tap = Mathf.Min(Tap, 1f);
        }

        public int GestureCount => (Gesture1 != HeroGesture.None ? 1 : 0) + (Gesture2 != HeroGesture.None ? 1 : 0) + (Gesture3 != HeroGesture.None ? 1 : 0);

        public HeroGesture GestureAt(int index) => index == 0 ? Gesture1 : index == 1 ? Gesture2 : Gesture3;
    }

    /// <summary>
    /// A class's weapon-arm poses (Euler degrees, right-handed; Mirror-Handed
    /// mirrors them at play time) and how heavy its swings are.
    /// </summary>
    public sealed class HeroMoves
    {
        public bool ParryWithShield;
        public Vector3 Parry;
        public Vector3 CutLeftFrom;
        public Vector3 CutLeftTo;
        public Vector3 CutRightFrom;
        public Vector3 CutRightTo;
        public Vector3 RiseFrom;
        public Vector3 RiseTo;
        public Vector3 ChopFrom;
        public Vector3 ChopTo;
        public Vector3 Flail = new Vector3(-40, 0, 70);

        /// <summary>Above 1 swings quicker (rapier), below 1 heavier (axe).</summary>
        public float Tempo = 1f;

        /// <summary>The Brute only ever chops, whatever the swipe.</summary>
        public bool AlwaysChop;

        public float Lunge = 1f;
        public CastStyle Cast;

        public static HeroMoves Sword => new HeroMoves
        {
            Parry = new Vector3(0, -60, 130),
            CutLeftFrom = new Vector3(-10, 45, 95), CutLeftTo = new Vector3(-10, -105, 90),
            CutRightFrom = new Vector3(-10, -110, 90), CutRightTo = new Vector3(-10, 40, 95),
            RiseFrom = new Vector3(25, 0, 20), RiseTo = new Vector3(-150, 0, -10),
            ChopFrom = new Vector3(-170, 0, -15), ChopTo = new Vector3(5, 0, 0),
            Cast = CastStyle.RaiseShield,
        };

        public static HeroMoves ShortSword
        {
            get
            {
                var m = Sword;
                m.Tempo = 1.1f;
                m.Cast = CastStyle.Strum;
                return m;
            }
        }

        public static HeroMoves Rapier => new HeroMoves
        {
            Parry = new Vector3(-75, -35, 0),
            CutLeftFrom = new Vector3(-80, 40, 0), CutLeftTo = new Vector3(-80, -60, 0),
            CutRightFrom = new Vector3(-80, -60, 0), CutRightTo = new Vector3(-80, 40, 0),
            RiseFrom = new Vector3(-20, 0, 0), RiseTo = new Vector3(-120, 0, 0),
            ChopFrom = new Vector3(-150, 0, -10), ChopTo = new Vector3(-60, 0, 0),
            Tempo = 1.35f,
            Lunge = 1.5f,
            Cast = CastStyle.Salute,
        };

        public static HeroMoves Axe => new HeroMoves
        {
            Parry = new Vector3(-105, -10, 60),
            CutLeftFrom = new Vector3(-185, 0, -10), CutLeftTo = new Vector3(-40, 0, 4),
            CutRightFrom = new Vector3(-185, 0, -10), CutRightTo = new Vector3(-40, 0, 4),
            RiseFrom = new Vector3(-185, 0, -10), RiseTo = new Vector3(-40, 0, 4),
            ChopFrom = new Vector3(-185, 0, -10), ChopTo = new Vector3(-40, 0, 4),
            Tempo = 0.7f,
            AlwaysChop = true,
            Lunge = 1.2f,
            Cast = CastStyle.Stomp,
        };

        public static HeroMoves Staff => new HeroMoves
        {
            Parry = new Vector3(-60, -50, 100),
            CutLeftFrom = new Vector3(-30, 50, 80), CutLeftTo = new Vector3(-30, -100, 80),
            CutRightFrom = new Vector3(-30, -100, 80), CutRightTo = new Vector3(-30, 50, 80),
            RiseFrom = new Vector3(10, 0, 10), RiseTo = new Vector3(-140, 0, -10),
            ChopFrom = new Vector3(-160, 0, -10), ChopTo = new Vector3(-20, 0, 0),
            Cast = CastStyle.Throw,
        };
    }

    /// <summary>
    /// Plays the hero's combat clips on top of the idle: parries, dodges,
    /// counters, slashes, the finisher, flinches and the class ability. Each
    /// clip is a function of its normalised time, and the result is eased
    /// toward with a short exponential follow, so a new clip can cut into an
    /// old one at any moment (five slashes a second) without a pop. Every
    /// public call returns the clip's length in seconds of game time;
    /// <see cref="Impact"/> says when, after the call, its blow lands.
    /// Nothing here allocates per frame.
    /// </summary>
    public sealed class HeroActions : RigActions
    {
        private enum Clip
        {
            None,
            Parry,
            Dodge,
            Counter,
            Slash,
            Finisher,
            Hit,
            Cast,
            Yawn,
            Gesture,
        }

        /// <summary>How fast the output follows the clip: higher is snappier, lower is smoother.</summary>
        private const float Follow = 34f;

        private readonly HeroMoves _moves;
        private readonly bool _mirrored;
        private readonly Transform _prop;
        private readonly Quaternion _propRest;
        private readonly Transform _eyes;
        private readonly Vector3 _eyesRest;

        private Clip _clip;
        private float _time;
        private float _duration;
        private float _prevU;
        private bool _perfect;
        private bool _heavy;
        private SwipeDirection _direction;
        private float _slashStart;
        private RigPose _target;
        private RigPose _out;
        private float _propBlend;
        private float _propTarget;

        private float _quirkClock;
        private float _nextQuirk = 6f;
        private float _dart;
        private float _dartTarget;
        private float _tremor;
        private float _headDart;
        private float _headDartTarget;
        private float _nextHeadDart = 1.5f;
        private float _nodPhase;
        private HeroGesture _gesture;
        private int _gestureTurn;

        public HeroActions(HeroMoves moves, bool mirrored, Transform prop, Transform eyes)
        {
            _moves = moves;
            _mirrored = mirrored;
            _prop = prop;
            _propRest = prop != null ? prop.localRotation : Quaternion.identity;
            _eyes = eyes;
            _eyesRest = eyes != null ? eyes.localPosition : Vector3.zero;
        }

        /// <summary>Gene quirks that show in the idle (kept for callers; <see cref="Idle"/> carries the full set).</summary>
        public bool Restless;
        public bool Shaky;
        public bool Paranoid;
        public bool Sleepy;
        public bool Squeamish;

        /// <summary>The genes' idle motion: sway, bounce, tremor, darting looks, nodding, gestures.</summary>
        public HeroIdle Idle;

        /// <summary>
        /// A standing offset the genes give the body at all times, under every
        /// clip: a cocked hip (BodyEuler.z), legs set wide or pigeon-toed
        /// (LeftLeg, RightLeg). Written in right-handed terms; mirrored here.
        /// </summary>
        public RigPose Stance;

        /// <summary>Seconds after the last call at which its blow, release or note happens.</summary>
        public float Impact { get; private set; }

        public bool Busy => _clip != Clip.None && _clip != Clip.Yawn && _clip != Clip.Gesture;

        public HeroMoves Moves => _moves;

        // ---------- Starting clips ----------

        public float Parry(bool perfect)
        {
            _perfect = perfect;
            Impact = 0f;
            return Start(Clip.Parry, perfect ? 0.24f : 0.32f);
        }

        public float Dodge(SwipeDirection direction)
        {
            _direction = direction == SwipeDirection.None ? SwipeDirection.Right : direction;
            Impact = 0f;
            float length = _direction == SwipeDirection.Up ? 0.52f : _direction == SwipeDirection.Down ? 0.46f : 0.42f;
            return Start(Clip.Dodge, length);
        }

        public float Counter()
        {
            float length = 0.55f / Mathf.Sqrt(_moves.Tempo);
            Impact = length * 0.3f;
            return Start(Clip.Counter, length);
        }

        public float Slash(SwipeDirection direction, bool heavy)
        {
            if (_moves.AlwaysChop) direction = SwipeDirection.Down;
            if (direction == SwipeDirection.None) direction = SwipeDirection.Left;
            // The swipe is a screen direction; a left-handed body cuts it with the other stroke.
            if (_mirrored && direction == SwipeDirection.Left) direction = SwipeDirection.Right;
            else if (_mirrored && direction == SwipeDirection.Right) direction = SwipeDirection.Left;

            float length = (heavy ? 0.42f : 0.28f) / _moves.Tempo;
            float anticipation = SlashAnticipation(heavy);
            // Chained fast, a slash skips half its wind-up: the arm is already moving.
            bool chained = _clip == Clip.Slash && _prevU > _slashStart;
            _direction = direction;
            _heavy = heavy;
            float duration = Start(Clip.Slash, length);
            _slashStart = chained ? anticipation * 0.5f : 0f;
            _time = _slashStart * length;
            _prevU = _slashStart;
            Impact = (anticipation + 0.07f - _slashStart) * length;
            return duration - _time;
        }

        public float Finisher()
        {
            Impact = 0.66f;
            return Start(Clip.Finisher, 1.0f);
        }

        public float Hit(bool heavy)
        {
            _heavy = heavy;
            Impact = 0f;
            return Start(Clip.Hit, heavy ? 0.5f : 0.32f);
        }

        public float Cast()
        {
            switch (_moves.Cast)
            {
                case CastStyle.Stomp: Impact = 0.45f; return Start(Clip.Cast, 0.9f);
                case CastStyle.Throw: Impact = 0.36f; return Start(Clip.Cast, 0.8f);
                case CastStyle.Strum: Impact = 0.36f; return Start(Clip.Cast, 1.2f);
                case CastStyle.Salute: Impact = 0.45f; return Start(Clip.Cast, 1.0f);
                default: Impact = 0.3f; return Start(Clip.Cast, 1.0f);
            }
        }

        private float Start(Clip clip, float duration)
        {
            _clip = clip;
            _duration = duration;
            _time = 0f;
            _prevU = 0f;
            return duration;
        }

        private float SlashAnticipation(bool heavy) => _moves.AlwaysChop ? 0.38f : heavy ? 0.32f : 0.2f;

        // ---------- Ticking ----------

        public override void Tick(CharacterRig rig, float dt)
        {
            _target = default;
            _propTarget = 0f;
            if (_clip != Clip.None)
            {
                _time += dt;
                float u = Mathf.Clamp01(_time / _duration);
                Evaluate(rig, u);
                Fire(rig, _prevU, u);
                _prevU = u;
                if (_time >= _duration) _clip = Clip.None;
            }

            Quirks(rig, dt);
            _target.BodyEuler += new Vector3(Stance.BodyEuler.x, Mirror1(Stance.BodyEuler.y), Mirror1(Stance.BodyEuler.z));
            _target.HeadEuler += new Vector3(Stance.HeadEuler.x, Mirror1(Stance.HeadEuler.y), Mirror1(Stance.HeadEuler.z));
            // Legs: the left pivot is always on screen left, so a mirrored stance swaps them.
            var left = _mirrored ? Mirror(Stance.RightLeg) : Stance.LeftLeg;
            var right = _mirrored ? Mirror(Stance.LeftLeg) : Stance.RightLeg;
            _target.LeftLeg += left;
            _target.RightLeg += right;

            float k = 1f - Mathf.Exp(-dt * Follow);
            _out.Root = Vector3.Lerp(_out.Root, _target.Root, k);
            _out.RootYaw = Mathf.LerpAngle(_out.RootYaw, _target.RootYaw, k);
            _out.BodyEuler = Vector3.Lerp(_out.BodyEuler, _target.BodyEuler, k);
            _out.Crouch = Mathf.Lerp(_out.Crouch, _target.Crouch, k);
            _out.HeadEuler = Vector3.Lerp(_out.HeadEuler, _target.HeadEuler, k);
            _out.LeftLeg = Vector3.Lerp(_out.LeftLeg, _target.LeftLeg, k);
            _out.RightLeg = Vector3.Lerp(_out.RightLeg, _target.RightLeg, k);
            _out.Windup = Mathf.Lerp(_out.Windup, _target.Windup, k);
            // A tremor is faster than the follow; it goes straight through.
            _out.WeaponAdd = _target.WeaponAdd;
            // Poses only move while they carry weight, so a fading pose does not drift.
            if (_target.WeaponWeight > 0f) _out.Weapon = Vector3.Lerp(_out.Weapon, _target.Weapon, k);
            _out.WeaponWeight = Mathf.Lerp(_out.WeaponWeight, _target.WeaponWeight, k);
            if (_target.OffWeight > 0f) _out.Off = Vector3.Lerp(_out.Off, _target.Off, k);
            _out.OffWeight = Mathf.Lerp(_out.OffWeight, _target.OffWeight, k);
            rig.act = _out;

            if (_prop != null)
            {
                _propBlend = Mathf.Lerp(_propBlend, _propTarget, 1f - Mathf.Exp(-dt * 14f));
                var turned = Quaternion.Euler(Mirror(new Vector3(0, 179, -50)));
                _prop.localRotation = Quaternion.Slerp(_propRest, turned, _propBlend);
            }
        }

        private void Evaluate(CharacterRig rig, float u)
        {
            switch (_clip)
            {
                case Clip.Parry: EvaluateParry(u); break;
                case Clip.Dodge: EvaluateDodge(u); break;
                case Clip.Counter: EvaluateCounter(u); break;
                case Clip.Slash: EvaluateSlash(u); break;
                case Clip.Finisher: EvaluateFinisher(u); break;
                case Clip.Hit: EvaluateHit(u); break;
                case Clip.Cast: EvaluateCast(u); break;
                case Clip.Yawn: EvaluateYawn(u); break;
                case Clip.Gesture: EvaluateGesture(u); break;
            }
        }

        private void EvaluateParry(float u)
        {
            float w = Envelope(u, _perfect ? 0.1f : 0.16f, 0.55f);
            if (_moves.ParryWithShield)
            {
                _target.Off = Mirror(new Vector3(-88, 30, 8));
                _target.OffWeight = w;
                _target.Weapon = Mirror(new Vector3(-40, 0, -20));
                _target.WeaponWeight = w * 0.5f;
            }
            else
            {
                _target.Weapon = Mirror(_moves.Parry);
                _target.WeaponWeight = w;
            }

            float knock = Bump(u, 0.08f, 0.45f);
            _target.BodyEuler = new Vector3(-7f * knock, 0, 0);
            _target.Root = new Vector3(0, 0, -0.08f * knock);
            _target.Crouch = 0.18f * w;
        }

        private void EvaluateDodge(float u)
        {
            switch (_direction)
            {
                case SwipeDirection.Up:
                {
                    float air = Window(u, 0.14f, 0.84f);
                    float hop = 4f * air * (1f - air);
                    _target.Root = new Vector3(0, 0.72f * hop, 0);
                    _target.Crouch = 0.45f * (Bump(u, 0f, 0.16f) + Bump(u, 0.82f, 1f));
                    float tuck = Mathf.Sin(air * Mathf.PI);
                    _target.LeftLeg = new Vector3(-55f * tuck, 0, 0);
                    _target.RightLeg = new Vector3(-30f * tuck, 0, 0);
                    _target.Weapon = Mirror(new Vector3(-100, 0, -40));
                    _target.WeaponWeight = 0.6f * tuck;
                    break;
                }

                case SwipeDirection.Down:
                {
                    float duck = Envelope(u, 0.18f, 0.62f);
                    _target.Crouch = duck;
                    _target.BodyEuler = new Vector3(22f * duck, 0, 0);
                    _target.HeadEuler = new Vector3(12f * duck, 0, 0);
                    _target.Weapon = Mirror(new Vector3(-130, 0, -30));
                    _target.WeaponWeight = 0.5f * duck;
                    break;
                }

                default:
                {
                    // Screen directions: the root's X is never mirrored.
                    float side = _direction == SwipeDirection.Left ? -1f : 1f;
                    float shape = Envelope(u, 0.28f, 0.52f);
                    float hop = Mathf.Sin(Window(u, 0f, 0.32f) * Mathf.PI);
                    _target.Root = new Vector3(side * 0.85f * shape, 0.1f * hop, -0.06f * shape);
                    _target.BodyEuler = new Vector3(4f * shape, 0, -side * 16f * shape);
                    _target.HeadEuler = new Vector3(0, 0, side * 8f * shape);
                    _target.Crouch = 0.25f * shape;
                    _target.LeftLeg = new Vector3(0, 0, -side * 10f * shape);
                    _target.RightLeg = new Vector3(0, 0, -side * 10f * shape);
                    break;
                }
            }
        }

        private void EvaluateCounter(float u)
        {
            const float strike = 0.3f;
            float wind = u < strike ? Envelope(u / strike, 0.6f, 1f) : 0f;
            float follow = Envelope(Window(u, strike, 1f), 0.12f, 0.45f);
            _target.Windup = wind;
            _target.Crouch = 0.25f * wind + 0.2f * follow;
            _target.BodyEuler = new Vector3(-9f * wind + 16f * follow, Mirror1(-12f * follow), 0);
            _target.Root = new Vector3(0, 0, 0.5f * _moves.Lunge * follow);
        }

        private void EvaluateSlash(float u)
        {
            float a = SlashAnticipation(_heavy);
            const float stroke = 0.16f;
            float w = Envelope(Window(u, 0f, 1f), Mathf.Max(0.05f, a * 0.7f), 0.64f);
            float p = EaseOutCubic(Window(u, a, a + stroke));
            Vector3 from;
            Vector3 to;
            float twistFrom = 0f;
            float twistTo = 0f;
            float leanFrom = 0f;
            float leanTo = 0f;
            switch (_direction)
            {
                case SwipeDirection.Right:
                    from = _moves.CutRightFrom; to = _moves.CutRightTo; twistFrom = -20f; twistTo = 22f;
                    break;
                case SwipeDirection.Up:
                    from = _moves.RiseFrom; to = _moves.RiseTo; leanFrom = 10f; leanTo = -10f;
                    break;
                case SwipeDirection.Down:
                    from = _moves.ChopFrom; to = _moves.ChopTo; leanFrom = -10f; leanTo = 18f;
                    break;
                default:
                    from = _moves.CutLeftFrom; to = _moves.CutLeftTo; twistFrom = 20f; twistTo = -22f;
                    break;
            }

            float weight = _heavy || _moves.AlwaysChop ? 1.3f : 1f;
            _target.Weapon = Mirror(Vector3.Lerp(from, to, p));
            _target.WeaponWeight = w;
            _target.BodyEuler = new Vector3(Mathf.Lerp(leanFrom, leanTo, p) * w * weight, Mirror1(Mathf.Lerp(twistFrom, twistTo, p) * w), 0);
            _target.Root = new Vector3(0, 0, (_heavy ? 0.22f : 0.12f) * _moves.Lunge * Bump(u, a, 0.85f));
            _target.Crouch = (_direction == SwipeDirection.Down ? 0.3f : 0.1f) * weight * Bump(u, a + 0.05f, 0.9f);
        }

        private void EvaluateFinisher(float u)
        {
            float crouch = Bump(u, 0f, 0.2f) * 0.55f + Bump(u, 0.62f, 1f) * 0.65f;
            float air = Window(u, 0.18f, 0.66f);
            float spin = EaseInOut(Window(u, 0.2f, 0.58f));
            float slam = EaseOutCubic(Window(u, 0.58f, 0.68f));
            float w = Envelope(u, 0.12f, 0.8f);
            _target.Crouch = crouch;
            _target.Windup = Bump(u, 0f, 0.22f);
            _target.Root = new Vector3(0, 0.7f * 4f * air * (1f - air), 0.55f * EaseInOut(Window(u, 0.18f, 0.6f)) * (1f - Window(u, 0.78f, 1f)));
            _target.RootYaw = Mirror1(360f * spin);
            var spinPose = _moves.AlwaysChop ? _moves.ChopFrom : _moves.CutLeftTo;
            var pose = u < 0.58f ? Vector3.Lerp(_moves.ChopFrom, spinPose, spin) : Vector3.Lerp(_moves.ChopFrom, _moves.ChopTo, slam);
            _target.Weapon = Mirror(pose);
            _target.WeaponWeight = w;
            _target.BodyEuler = new Vector3(-10f * Bump(u, 0.1f, 0.5f) + 22f * Bump(u, 0.6f, 0.95f), 0, 0);
            _target.LeftLeg = new Vector3(-40f * Mathf.Sin(air * Mathf.PI), 0, 0);
            _target.RightLeg = new Vector3(-20f * Mathf.Sin(air * Mathf.PI), 0, 0);
        }

        private void EvaluateHit(float u)
        {
            float w = Envelope(u, 0.08f, 0.4f);
            float size = _heavy ? 1.6f : 1f;
            _target.BodyEuler = new Vector3(-15f * size * w, 0, Mirror1(6f * w));
            _target.HeadEuler = new Vector3(-14f * size * w, 0, 0);
            _target.Root = new Vector3(0, 0, -0.12f * size * w);
            _target.Weapon = Mirror(_moves.Flail);
            _target.WeaponWeight = 0.45f * w;
            _target.Crouch = 0.15f * size * w;
            if (Squeamish)
            {
                // Hand over the mouth.
                _target.Off = Mirror(new Vector3(0, -30, 135));
                _target.OffWeight = Envelope(u, 0.12f, 0.75f);
            }
        }

        private void EvaluateCast(float u)
        {
            switch (_moves.Cast)
            {
                case CastStyle.Salute:
                {
                    float raise = Envelope(u, 0.25f, 0.5f);
                    float sweep = Bump(u, 0.45f, 0.95f);
                    _target.Weapon = Mirror(u < 0.5f ? new Vector3(-110, 0, -20) : new Vector3(-10, 0, 40));
                    _target.WeaponWeight = Mathf.Max(raise, sweep);
                    _target.Off = Mirror(new Vector3(25, 0, 25));
                    _target.OffWeight = Envelope(u, 0.2f, 0.85f);
                    _target.HeadEuler = new Vector3(14f * Bump(u, 0.35f, 0.6f), 0, 0);
                    _target.BodyEuler = new Vector3(-4f * raise + 10f * Bump(u, 0.45f, 0.7f), 0, 0);
                    break;
                }

                case CastStyle.Stomp:
                {
                    float lift = Envelope(Window(u, 0.05f, 0.5f), 0.7f, 1f) * (u < 0.5f ? 1f : 0f);
                    float slam = Bump(u, 0.48f, 0.85f);
                    // The right leg pivot sits on the weapon side even when mirrored.
                    _target.RightLeg = new Vector3(-72f * lift, 0, 0);
                    _target.Windup = 0.8f * lift;
                    _target.Off = Mirror(new Vector3(-150, 0, -25));
                    _target.OffWeight = lift;
                    _target.BodyEuler = new Vector3(-12f * lift + 14f * slam, 0, Mirror1(-6f * lift));
                    _target.Crouch = 0.6f * slam;
                    _target.Root = new Vector3(0, 0.12f * lift, 0);
                    break;
                }

                case CastStyle.Throw:
                {
                    float wind = Envelope(Window(u, 0f, 0.45f), 0.8f, 1f) * (u < 0.45f ? 1f : 0f);
                    float toss = Bump(u, 0.42f, 0.95f);
                    _target.Off = Mirror(u < 0.45f ? new Vector3(45, 0, -25) : new Vector3(-155, 0, 10));
                    _target.OffWeight = Mathf.Max(wind, toss);
                    _target.BodyEuler = new Vector3(-6f * wind + 10f * toss, Mirror1(22f * wind - 18f * toss), 0);
                    _target.Weapon = Mirror(new Vector3(-30, 0, -10));
                    _target.WeaponWeight = 0.4f * Envelope(u, 0.2f, 0.8f);
                    break;
                }

                case CastStyle.Strum:
                {
                    float play = Envelope(u, 0.22f, 0.8f);
                    _propTarget = play;
                    float strum = Mathf.Sin(Window(u, 0.25f, 0.8f) * Mathf.PI * 8f) * 12f;
                    _target.Weapon = Mirror(new Vector3(-42f + strum, 0, -28));
                    _target.WeaponWeight = play;
                    _target.Off = Mirror(new Vector3(-80, -20, 22));
                    _target.OffWeight = play;
                    _target.HeadEuler = new Vector3(10f * play, 0, Mirror1(8f * Mathf.Sin(u * Mathf.PI * 4f) * play));
                    _target.BodyEuler = new Vector3(0, 0, Mirror1(3f * Mathf.Sin(u * Mathf.PI * 4f) * play));
                    break;
                }

                default:
                {
                    float up = Envelope(u, 0.2f, 0.72f);
                    _target.Off = Mirror(new Vector3(-172, 0, 12));
                    _target.OffWeight = up;
                    _target.Weapon = Mirror(new Vector3(-35, 0, -30));
                    _target.WeaponWeight = 0.6f * up;
                    _target.BodyEuler = new Vector3(-7f * up, 0, 0);
                    _target.HeadEuler = new Vector3(-14f * up, 0, 0);
                    _target.Root = new Vector3(0, 0.05f * up, 0);
                    break;
                }
            }
        }

        private void EvaluateYawn(float u)
        {
            float w = Envelope(u, 0.3f, 0.7f);
            _target.HeadEuler = new Vector3(-20f * w, 0, Mirror1(6f * w));
            _target.Off = Mirror(new Vector3(-165, 0, 20));
            _target.OffWeight = 0.8f * w;
            _target.BodyEuler = new Vector3(-6f * w, 0, 0);
        }

        private static float GestureLength(HeroGesture gesture)
        {
            switch (gesture)
            {
                case HeroGesture.Hop:
                case HeroGesture.Flinch: return 0.6f;
                case HeroGesture.Cough:
                case HeroGesture.HeadShake:
                case HeroGesture.Fumble: return 1.1f;
                case HeroGesture.Stretch:
                case HeroGesture.LookDown:
                case HeroGesture.Sip:
                case HeroGesture.PatBelly: return 1.8f;
                default: return 1.4f;
            }
        }

        /// <summary>The genes' idle flourishes: each a small pose that eases in and out.</summary>
        private void EvaluateGesture(float u)
        {
            float w = Envelope(u, 0.25f, 0.7f);
            switch (_gesture)
            {
                case HeroGesture.Cough:
                {
                    float hack = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI * 6f)) * w;
                    _target.HeadEuler = new Vector3(14f * hack, 0, 0);
                    _target.BodyEuler = new Vector3(8f * hack, 0, 0);
                    _target.Off = Mirror(new Vector3(-120, -30, 60));
                    _target.OffWeight = 0.8f * w;
                    break;
                }

                case HeroGesture.GlanceBack:
                    _target.HeadEuler = new Vector3(-4f * w, Mirror1(-75f * w), 0);
                    _target.BodyEuler = new Vector3(0, Mirror1(-18f * w), 0);
                    break;
                case HeroGesture.HeadShake:
                    _target.HeadEuler = new Vector3(4f * w, Mathf.Sin(u * Mathf.PI * 6f) * 20f * w, 0);
                    break;
                case HeroGesture.Flourish:
                    _target.Weapon = Mirror(new Vector3(-140, 0, -50));
                    _target.WeaponWeight = w;
                    _target.HeadEuler = new Vector3(-12f * w, 0, Mirror1(-6f * w));
                    _target.BodyEuler = new Vector3(-6f * w, Mirror1(10f * w), 0);
                    break;
                case HeroGesture.Stretch:
                    _target.Weapon = Mirror(new Vector3(-165, 0, -25));
                    _target.WeaponWeight = 0.8f * w;
                    _target.Off = Mirror(new Vector3(-170, 0, 20));
                    _target.OffWeight = 0.8f * w;
                    _target.BodyEuler = new Vector3(-9f * w, 0, 0);
                    _target.HeadEuler = new Vector3(-14f * w, 0, 0);
                    break;
                case HeroGesture.Stomp:
                {
                    float lift = Bump(u, 0.05f, 0.55f);
                    _target.RightLeg = new Vector3(-45f * lift, 0, 0);
                    _target.BodyEuler = new Vector3(-5f * lift + 8f * Bump(u, 0.5f, 0.8f), 0, Mirror1(-4f * lift));
                    _target.Crouch = 0.25f * Bump(u, 0.5f, 0.85f);
                    break;
                }

                case HeroGesture.Hop:
                {
                    float air = Window(u, 0.15f, 0.75f);
                    _target.Root = new Vector3(0, 0.16f * 4f * air * (1f - air), 0);
                    _target.Crouch = 0.3f * (Bump(u, 0f, 0.18f) + Bump(u, 0.72f, 1f));
                    break;
                }

                case HeroGesture.Stumble:
                {
                    float wobble = Mathf.Sin(u * Mathf.PI * 3f) * (1f - u);
                    _target.BodyEuler = new Vector3(6f * Bump(u, 0f, 0.4f), 0, Mirror1(12f * wobble));
                    _target.Root = new Vector3(0.06f * wobble, 0, 0.04f * Bump(u, 0f, 0.5f));
                    _target.Weapon = Mirror(new Vector3(-60, 0, 55));
                    _target.WeaponWeight = 0.5f * Bump(u, 0f, 0.6f);
                    break;
                }

                case HeroGesture.LookDown:
                    _target.HeadEuler = new Vector3(26f * w, Mirror1(-12f * w), 0);
                    _target.Off = Mirror(new Vector3(-55, 25, 25));
                    _target.OffWeight = 0.6f * w;
                    break;
                case HeroGesture.Hitch:
                {
                    float shrug = Bump(u, 0.1f, 0.6f);
                    _target.Root = new Vector3(0, 0.05f * shrug, 0);
                    _target.BodyEuler = new Vector3(-6f * shrug + 4f * Bump(u, 0.55f, 0.9f), 0, Mirror1(4f * shrug));
                    break;
                }

                case HeroGesture.Sip:
                    _target.Off = Mirror(new Vector3(-150, -35, 45));
                    _target.OffWeight = 0.85f * w;
                    _target.HeadEuler = new Vector3(-14f * Bump(u, 0.3f, 0.75f), 0, 0);
                    break;
                case HeroGesture.Twirl:
                {
                    float a = u * Mathf.PI * 4f;
                    _target.Weapon = Mirror(new Vector3(-70f + Mathf.Sin(a) * 35f, 0, -20f + Mathf.Cos(a) * 35f));
                    _target.WeaponWeight = w;
                    break;
                }

                case HeroGesture.Peer:
                    _target.HeadEuler = new Vector3(-6f * w, 0, Mirror1(5f * w));
                    _target.BodyEuler = new Vector3(9f * w, 0, 0);
                    _target.Root = new Vector3(0, 0, 0.05f * w);
                    break;
                case HeroGesture.Flinch:
                {
                    float jerk = Bump(u, 0f, 0.35f);
                    _target.BodyEuler = new Vector3(-10f * jerk, 0, Mirror1(5f * jerk));
                    _target.HeadEuler = new Vector3(8f * jerk, 0, 0);
                    _target.Root = new Vector3(0, 0, -0.05f * jerk);
                    break;
                }

                case HeroGesture.PatBelly:
                    _target.Off = Mirror(new Vector3(-40f + Mathf.Sin(u * Mathf.PI * 8f) * 10f * w, 10, 55));
                    _target.OffWeight = 0.8f * w;
                    _target.BodyEuler = new Vector3(-5f * w, 0, 0);
                    break;
                case HeroGesture.LookAtPet:
                    _target.HeadEuler = new Vector3(8f * w, Mirror1(-48f * w), Mirror1(-10f * w));
                    break;
                case HeroGesture.Crow:
                    _target.HeadEuler = new Vector3(-28f * w, 0, 0);
                    _target.BodyEuler = new Vector3(-10f * w, 0, 0);
                    _target.Off = Mirror(new Vector3(-30, 0, -70));
                    _target.OffWeight = 0.6f * w;
                    break;
                case HeroGesture.Fumble:
                {
                    float juggle = Mathf.Sin(u * Mathf.PI * 5f) * w;
                    _target.Weapon = Mirror(new Vector3(-70f + juggle * 35f, 0, -15f));
                    _target.WeaponWeight = 0.9f * w;
                    _target.BodyEuler = new Vector3(4f * w, 0, Mirror1(-5f * juggle));
                    break;
                }
            }
        }

        /// <summary>One-off kicks at moments inside a clip: the rig's springs give them their snap.</summary>
        private void Fire(CharacterRig rig, float from, float to)
        {
            switch (_clip)
            {
                case Clip.Parry:
                    if (Crossed(from, to, 0f))
                    {
                        rig.Recoil(_perfect ? 0.3f : 0.5f);
                        rig.Squash(_perfect ? -0.1f : -0.18f);
                        if (_perfect)
                        {
                            rig.Flash(Palette.Perfect, 0.35f);
                            rig.Shudder(0.25f);
                        }
                    }

                    break;
                case Clip.Counter:
                    if (Crossed(from, to, 0.3f))
                    {
                        rig.Swing(1.5f);
                        rig.Lunge(1.4f * _moves.Lunge);
                        rig.Squash(0.35f);
                    }

                    break;
                case Clip.Slash:
                    if (Crossed(from, to, SlashAnticipation(_heavy)))
                    {
                        float heavy = _heavy || _moves.AlwaysChop ? 1.5f : 1f;
                        rig.Lunge(0.45f * heavy * _moves.Lunge);
                        rig.Squash(0.15f * heavy);
                    }

                    break;
                case Clip.Finisher:
                    if (Crossed(from, to, 0.18f)) rig.Squash(-0.4f);
                    if (Crossed(from, to, 0.66f))
                    {
                        rig.Squash(0.6f);
                        rig.Lunge(1.2f);
                        rig.Flash(Palette.Perfect, 0.4f);
                    }

                    break;
                case Clip.Hit:
                    if (Crossed(from, to, 0f))
                    {
                        rig.Recoil(_heavy ? 1.4f : 1f);
                        rig.Squash(_heavy ? -0.6f : -0.35f);
                        rig.Flash(Palette.Miss);
                        rig.Shudder(_heavy ? 0.8f : 0.4f);
                        rig.windup = 0f;
                    }

                    break;
                case Clip.Cast:
                    if (_moves.Cast == CastStyle.Stomp && Crossed(from, to, 0.5f)) rig.Squash(0.7f);
                    if (_moves.Cast == CastStyle.Throw && Crossed(from, to, 0.45f)) rig.Squash(0.2f);
                    if (_moves.Cast == CastStyle.RaiseShield && Crossed(from, to, 0.3f)) rig.Flash(Palette.Perfect, 0.3f);
                    break;
            }
        }

        /// <summary>Folds the old quirk switches into <see cref="Idle"/>, once.</summary>
        private void MergeLegacyQuirks()
        {
            _merged = true;
            if (Shaky) Idle.Tremor = Mathf.Max(Idle.Tremor, 1f);
            if (Restless) Idle.Tap = Mathf.Max(Idle.Tap, 1f);
            if (Paranoid) Idle.Dart = Mathf.Max(Idle.Dart, 0.8f);
            if (Sleepy) Idle.AddGesture(HeroGesture.Yawn);
        }

        private bool _merged;

        /// <summary>
        /// Idle life for the genes that have it: a tremor always; sway,
        /// bounce, shivers, nods, beats, huffs and darting looks while no
        /// combat clip plays; a gesture every few seconds while idle.
        /// </summary>
        private void Quirks(CharacterRig rig, float dt)
        {
            if (!_merged) MergeLegacyQuirks();
            _quirkClock += dt;
            float t = _quirkClock;
            if (Idle.Tremor > 0f)
            {
                // A fast, small tremor in both hands.
                _tremor = (Mathf.Sin(t * 47f) * 1.8f + Mathf.Sin(t * 31f) * 1.2f) * Idle.Tremor;
                _target.WeaponAdd = Mirror(new Vector3(_tremor, 0, _tremor * 0.6f));
            }

            bool calm = _clip == Clip.None || _clip == Clip.Yawn || _clip == Clip.Gesture;
            if (calm)
            {
                if (Idle.Tap > 0f)
                {
                    // A foot taps and the weight never settles.
                    float tap = Mathf.Max(0f, Mathf.Sin(t * 9f)) * (Mathf.Sin(t * 0.7f) > 0.2f ? 1f : 0f);
                    _target.RightLeg += new Vector3(-8f * tap * Idle.Tap, 0, 0);
                    _target.Root += new Vector3(Mathf.Sin(t * 1.9f) * 0.02f * Idle.Tap, 0, 0);
                }

                if (Idle.Sway > 0f)
                {
                    float rate = Idle.SwayRate > 0f ? Idle.SwayRate : 0.3f;
                    float s = Mathf.Sin(t * rate * Mathf.PI * 2f);
                    _target.BodyEuler += new Vector3(0, 0, s * Idle.Sway);
                    _target.HeadEuler += new Vector3(0, 0, s * Idle.Sway * 0.6f);
                }

                if (Idle.Bounce > 0f) _target.Root += new Vector3(0, Mathf.Abs(Mathf.Sin(t * 2.6f * Mathf.PI)) * Idle.Bounce, 0);
                if (Idle.Shiver > 0f) _target.BodyEuler += new Vector3(0, 0, Mathf.Sin(t * 41f) * 1.4f * Idle.Shiver);
                if (Idle.Nod > 0f)
                {
                    // The head sinks over a few seconds and jerks back up.
                    _nodPhase += dt / 4.5f;
                    if (_nodPhase > 1f) _nodPhase -= 1f;
                    float sink = _nodPhase < 0.85f ? EaseInOut(_nodPhase / 0.85f) : 1f - (_nodPhase - 0.85f) / 0.15f;
                    _target.HeadEuler += new Vector3(16f * sink * Idle.Nod, 0, 0);
                }

                if (Idle.Beat > 0f) _target.HeadEuler += new Vector3(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 3.6f)) * 7f * Idle.Beat, 0, 0);
                if (Idle.Huff > 0f)
                {
                    float huff = Mathf.Sin(t * 9f);
                    _target.BodyEuler += new Vector3(huff * 1.8f * Idle.Huff, 0, 0);
                    _target.Root += new Vector3(0, Mathf.Max(0f, huff) * 0.01f * Idle.Huff, 0);
                }

                if (Idle.Dart > 0f)
                {
                    _nextHeadDart -= dt;
                    if (_nextHeadDart <= 0f)
                    {
                        _nextHeadDart = Random.Range(0.6f, 2.2f) / Idle.Dart;
                        _headDartTarget = Random.value < 0.3f ? 0f : Random.Range(-1f, 1f) * 38f;
                    }
                }
                else
                {
                    _headDartTarget = 0f;
                }

                _headDart = Mathf.Lerp(_headDart, _headDartTarget, 1f - Mathf.Exp(-dt * 16f));
                _target.HeadEuler += new Vector3(0, _headDart, 0);
            }

            int gestures = Idle.GestureCount;
            if (gestures > 0 && _clip == Clip.None)
            {
                _nextQuirk -= dt;
                if (_nextQuirk <= 0f)
                {
                    _nextQuirk = Random.Range(6f, 11f);
                    _gesture = Idle.GestureAt(_gestureTurn++ % gestures);
                    if (_gesture == HeroGesture.Yawn) Start(Clip.Yawn, 1.6f);
                    else Start(Clip.Gesture, GestureLength(_gesture));
                }
            }

            if (Idle.Dart >= 0.5f && _eyes != null)
            {
                if (Random.value < dt * 2.2f) _dartTarget = Random.Range(-1f, 1f) * 0.018f;
                _dart = Mathf.Lerp(_dart, _dartTarget, 1f - Mathf.Exp(-dt * 40f));
                _eyes.localPosition = _eyesRest + new Vector3(_dart, 0, 0);
            }
        }

        // ---------- Curves ----------

        private Vector3 Mirror(Vector3 euler) => _mirrored ? new Vector3(euler.x, -euler.y, -euler.z) : euler;

        private float Mirror1(float angle) => _mirrored ? -angle : angle;

        private static bool Crossed(float from, float to, float at) => (from < at || (from == 0f && at == 0f)) && to >= at;

        /// <summary>0 before <paramref name="a"/>, 1 after <paramref name="b"/>, linear between.</summary>
        private static float Window(float u, float a, float b) => Mathf.Clamp01((u - a) / Mathf.Max(0.0001f, b - a));

        /// <summary>Rises fast to 1 by <paramref name="attack"/>, holds, eases back to 0 from <paramref name="release"/>.</summary>
        private static float Envelope(float u, float attack, float release)
        {
            if (u < attack) return EaseOutCubic(u / Mathf.Max(0.0001f, attack));
            if (u < release) return 1f;
            return 1f - EaseInOut((u - release) / Mathf.Max(0.0001f, 1f - release));
        }

        /// <summary>A smooth hump that is 0 at <paramref name="a"/> and <paramref name="b"/> and 1 halfway.</summary>
        private static float Bump(float u, float a, float b)
        {
            float t = Window(u, a, b);
            return t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
        }

        private static float EaseOutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        private static float EaseInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
