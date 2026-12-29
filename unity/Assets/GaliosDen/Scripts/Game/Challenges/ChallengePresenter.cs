using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Plays one challenge on screen: it owns the challenge's clock, feeds it
    /// the player's gestures (or the autopilot's, through the same path),
    /// shows the matching view, and raises <see cref="Judged"/> for every
    /// verdict. The integration only creates challenges and waits:
    /// <code>
    /// presenter.Judged += OnVerdict;
    /// yield return presenter.Play(challenge, context);
    /// </code>
    /// Do not advance a challenge yourself while it plays here. The clock
    /// runs on scaled time, so pause, slow motion and hit-stop hold it too;
    /// the views' own motion runs on unscaled time.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ChallengePresenter : MonoBehaviour
    {
        private readonly Dictionary<Type, Stack<ChallengeView>> _pool = new Dictionary<Type, Stack<ChallengeView>>();
        private readonly List<ChallengeView> _retiring = new List<ChallengeView>();
        private readonly ChallengeAutopilot _autopilot = new ChallengeAutopilot();
        private readonly FightFraming _framing = new FightFraming();
        private ChallengeServices _s;
        private ChallengeViewContext _context;
        private PerceptionState _sense = new PerceptionState();
        private PerceptionImageFx _imageFx;
        private HeirSenses _standing;
        private ChallengeView _view;
        private float _lead;
        private int _verdicts;
        private bool _ended;
        private bool _ahead;
        private bool _toldTooSoon;
        private float _judgedAt = -10f;

        /// <summary>For this long after a verdict a touch still belongs to it.</summary>
        private const float AfterVerdictSeconds = 0.3f;

        /// <summary>Raised for every verdict, as it happens: Twin Strike and the slash chain raise it more than once.</summary>
        public event Action<ChallengeVerdict> Judged;

        /// <summary>Raised once when a challenge is over and its last verdict is in.</summary>
        public event Action<Challenge> Finished;

        /// <summary>Raised when a challenge starts on screen.</summary>
        public event Action<Challenge> Started;

        public ChallengeStage Stage => _s.Stage;

        public GestureInput Gestures { get; private set; }

        public Challenge Current { get; private set; }

        public ChallengeView CurrentView => _view;

        /// <summary>The "sound is off" line a sound game shows when it starts muted.</summary>
        public SoundNotice SoundNotice => _s.SoundNotice;

        public bool IsPlaying => Current != null && !_ended;

        private readonly Rect[] _wordProbe = new Rect[1];

        /// <summary>A judgement word (PERFECT, FINISHER…) is still on screen.</summary>
        public bool WordsShowing => _s != null && _s.Popups != null && _s.Popups.Active(_wordProbe) > 0;

        /// <summary>The perception the current (or last) challenge is drawn with.</summary>
        public PerceptionState Perception => _sense;

        /// <summary>
        /// The heir's senses on the world camera: what holds between challenges
        /// (set by the flow for the run, the Hall and the picker) and what is in
        /// effect now. Null when no world camera is attached.
        /// </summary>
        public HeirSenses Senses => _standing;

        /// <summary>Freezes the challenge clock; the views keep drawing (the gallery's stills).</summary>
        public bool Paused { get; set; }

        /// <summary>Multiplies the clock, for fast tests. 1 in the game.</summary>
        public float Rate { get; set; } = 1f;

        /// <summary>The autopilot plays the current challenge.</summary>
        public bool Autopiloting => _autopilot.Active;

        /// <summary>
        /// Builds the stage (its own canvas over everything else), the gesture
        /// input and the shared parts. <paramref name="worldCamera"/> is the 3D
        /// camera the anchors are projected with; the perception pass and the
        /// Seasick sway are added to it.
        /// </summary>
        public static ChallengePresenter Create(UiKit ui, Camera worldCamera, Transform parent = null, int sortingOrder = 20)
        {
            var stage = ChallengeStage.Create(ui, worldCamera, parent, sortingOrder);
            var presenter = stage.gameObject.AddComponent<ChallengePresenter>();
            presenter.Gestures = stage.gameObject.AddComponent<GestureInput>();
            presenter.Gestures.Bind(stage.Stage, null);
            presenter.Gestures.Listening = false;
            presenter.Gestures.Emitted += presenter.OnGesture;

            var s = new ChallengeServices { Stage = stage, Ui = ui };
            s.Overlay = ScreenOverlay.Create(stage.Screen);
            s.Touch = TouchFeedback.Create(stage.Touch);
            s.Pill = VerbPill.Create(ui, stage.Popups);
            s.Popups = JudgementPopups.Create(ui, stage.Popups);
            s.Popups.Ceiling = presenter.WordCeiling;
            s.Popups.KeepClearOf = s.Pill;
            s.Feedback = new ChallengeFeedback(s);
            s.SoundNotice = SoundNotice.Create(ui, stage.Popups);
            presenter._keyCursor = KeyCursor.Create(ui, stage.Touch, presenter.Gestures);
            Controls.DeviceChanged += presenter.OnDevice;
            presenter._s = s;
            presenter.AttachCamera(worldCamera);
            return presenter;
        }

        /// <summary>The same, with the game's fonts from <paramref name="art"/>.</summary>
        public static ChallengePresenter Create(Art.GameArt art, Camera worldCamera, Transform parent = null, int sortingOrder = 20) =>
            Create(new UiKit(art.font, art.fontOutline), worldCamera, parent, sortingOrder);

        /// <summary>Points the anchors and the perception pass at another world camera.</summary>
        public void AttachCamera(Camera worldCamera)
        {
            _s.Stage.WorldCamera = worldCamera;
            if (_standing != null) _standing.Release();
            if (worldCamera == null) return;
            _imageFx = worldCamera.GetComponent<PerceptionImageFx>();
            if (_imageFx == null)
            {
                _imageFx = worldCamera.gameObject.AddComponent<PerceptionImageFx>();
                _imageFx.enabled = false;
            }

            if (worldCamera.GetComponent<PerceptionSway>() == null) worldCamera.gameObject.AddComponent<PerceptionSway>();

            // The heir's standing senses own the pass and the sway from here; a challenge only borrows them.
            _standing = HeirSenses.On(worldCamera);
        }

        /// <summary>Plays <paramref name="challenge"/> to its end; yield on it from the turn loop.</summary>
        public IEnumerator Play(Challenge challenge, ChallengeViewContext context)
        {
            Begin(challenge, context);
            while (IsPlaying) yield return null;
        }

        /// <summary>Starts a challenge on screen without waiting; poll <see cref="IsPlaying"/> or listen to <see cref="Finished"/>.</summary>
        public void Begin(Challenge challenge, ChallengeViewContext context)
        {
            if (challenge == null) throw new ArgumentNullException(nameof(challenge));
            if (IsPlaying) Stop();
            _context = context ?? ChallengeViewContext.Bare();
            _sense = new PerceptionState(_context.Genes, _context.Timing, _context.ReducedMotion, _context.BeatPips);
            Current = challenge;
            _ended = false;
            _verdicts = 0;
            _ahead = false;
            _toldTooSoon = false;
            // The Paranoid gene's early tell and the worn gear's add up in the profile; without one, the gene's alone.
            _lead = Mathf.Max(_sense.TellLead, _context.TellLead);

            ApplyPerception();
            _s.Feedback.Bind(_context, _sense);
            _s.Popups.FadeAll();
            _s.Popups.SetTheme(_sense.Theme);
            _s.Popups.ReducedMotion = _sense.ReducedMotion;
            _s.Touch.SetTheme(_sense.Theme);

            if (_context.FrameFight && _context.Enemy != null && _context.Hero != null) StandApart(_context.Hero, _context.Enemy);
            else _framing.Release(0f);

            _view = Rent(challenge);
            UpdateAnchors();
            _view.Bind(challenge, _context, _sense);

            Gestures.ResetPointers();
            Gestures.Aim(_view);
            Gestures.SingleFinger = _view.SingleFinger;
            Gestures.KeyboardAim = _view.KeyboardAim.HasValue ? (Func<Vector2>)KeyboardAim : null;
            _s.Touch.TrailEnabled = _view.TouchTrail;
            _s.Touch.HoldRing = _view.HoldRing;

            if (_context.Autopilot.HasValue)
            {
                _autopilot.Begin(challenge, _context.Autopilot.Value, _context.AutopilotRandom ?? new SeededRandom((ulong)Environment.TickCount));
                Gestures.Listening = false;
            }
            else
            {
                _autopilot.Stop();
                Gestures.Listening = true;
            }

            if (_context.ShowVerb && !_sense.HideVerbs && !string.IsNullOrEmpty(_view.Verb))
            {
                _s.Pill.Show(_view.Verb, _view.Input, _sense.Theme, _sense.MirrorHanded && Mirrors(challenge), _context.RuleLine, _sense.ReducedMotion, _view.KeySigns, _context.RuleByKeys);
                _s.Pill.Follow(PillPosition());
                _s.Popups.MakeRoom();
            }
            else
            {
                _s.Pill.HideNow();
            }

            // A game that speaks by sound, started with the game muted or its effects turned down to nothing: say so once and offer to turn it on.
            // Its cues also show on screen, so it stays playable either way. A Tone-Deaf heir hears no beats anyway.
            var sound = _context.Sound;
            if (_view.SoundCues && sound != null && sound.EffectsOff && !_sense.ToneDeaf && !_context.Autopilot.HasValue)
                _s.SoundNotice.Show(sound.RequestUnmute);
            else
                _s.SoundNotice.HideNow();

            challenge.Judged += OnJudged;
            Started?.Invoke(challenge);
        }

        /// <summary>Abandons the current challenge without waiting for it (the fight ended, the player quit).</summary>
        public void Stop()
        {
            HearEarly(false, null, null);
            if (Current == null)
            {
                _framing.Release(0f);
                return;
            }

            End(false);
        }

        /// <summary>
        /// The corridor is left: the challenge stops and the two are back on the line at once, not eased there.
        /// Whoever places the heir next (the Hall stands far off to the side) has them to themselves.
        /// </summary>
        public void Leave()
        {
            Stop();
            _framing.Reset();
        }

        /// <summary>
        /// The enemy walks in: the two step apart on the way, so it shows beside the hero from its first step, and
        /// the lesson that points at it points at the enemy, not at a helmet. A figure too wide for this screen
        /// steps out less, so none of it is cut off at the edge.
        /// </summary>
        public void StandApart(HeroView hero, EnemyView enemy)
        {
            if (hero == null || enemy == null || hero.Mover == null || enemy.Mover == null) return;
            if (_framing.Holds(enemy.Mover))
            {
                _framing.Engage(hero.Mover, enemy.Mover);
                return;
            }

            var rig = _s.Stage.WorldCamera != null ? _s.Stage.WorldCamera.GetComponent<Fx.CameraRig>() : null;
            float step = rig != null && !enemy.Enemy.IsBoss ? Mathf.Clamp(FightFraming.Room(enemy, rig, rig.Framed), FightFraming.LeastEnemyStep, FightFraming.EnemyStep) : FightFraming.EnemyStep;
            _framing.Engage(hero.Mover, enemy.Mover, step);
        }

        /// <summary>
        /// <paramref name="enemy"/> squares up and nothing can be answered yet. Fingers are heard all the same: one
        /// that comes now is told so (<see cref="TooSoon"/>) and costs nothing. The attack ends it.
        /// </summary>
        public void HearEarly(bool on, HeroView hero, EnemyView enemy)
        {
            if (IsPlaying || on == _ahead) return;
            _ahead = on;
            _toldTooSoon = false;
            if (on) _context = new ChallengeViewContext { Hero = hero, Enemy = enemy };
            Gestures.ResetPointers();
            Gestures.Listening = on;
        }

        /// <summary>True until the two have finished stepping apart.</summary>
        public bool SteppingApart => _framing.SteppingOut;

        /// <summary>The fight is over: they step back to the line, also when no attack was ever played (a Gatekey, a bargain).</summary>
        public void StandTogether() => _framing.Release(FightFraming.HoldSeconds);

        /// <summary>Moves the clock by hand while <see cref="Paused"/>: the gallery steps to exact moments.</summary>
        public void Step(float dt)
        {
            if (!IsPlaying) return;
            Advance(dt);
        }

        private Vector2 KeyboardAim() => _view != null && _view.KeyboardAim.HasValue ? _view.KeyboardAim.Value : ActionSpace.FromStage(ActionSpace.Thumb);

        /// <summary>The challenges whose arrows a Mirror-Handed heir must answer the other way.</summary>
        private static bool Mirrors(Challenge challenge) =>
            challenge is Core.Combat.Patterns.SweepAttack || challenge is Core.Combat.Patterns.AttackChain || challenge is Core.Combat.Patterns.Stagger
            || challenge is Core.Minigames.DartHall;

        private void ApplyPerception()
        {
            bool shader = _standing != null ? _standing.DrawsSight : _imageFx != null && _imageFx.Available;
            if (_standing != null) _standing.Hold(_sense);
            var haze = _s.Stage.WorldCamera != null ? _s.Stage.WorldCamera.backgroundColor : new Color(0.14f, 0.1f, 0.2f);
            _s.Overlay.SetFallback(_sense.NightBlind && !shader, _sense.Nearsighted && !shader, haze);
        }

        /// <summary>
        /// The challenge is over: the pass and the sway go back to the heir's
        /// standing senses (off only when there are none). The stand-in
        /// overlays and the stage's own sway belong to the challenge and end with it.
        /// </summary>
        private void ClearPerception()
        {
            if (_standing != null) _standing.Release();
            _s.Overlay.SetFallback(false, false, Color.clear);
            _s.Stage.Stage.anchoredPosition = Vector2.zero;
            _s.Stage.Stage.localEulerAngles = Vector3.zero;
        }

        private KeyCursor _keyCursor;

        private void OnDevice() => _s.Pill.DrawKeysAgain();

        private void OnGesture(GestureEvent e)
        {
            if (!IsPlaying)
            {
                if (!_ahead) return;
                _s.Touch.OnGesture(e);
                // The second tap of a hasty parry belongs to that parry: it is not scolded.
                if (Time.unscaledTime - _judgedAt > AfterVerdictSeconds) TooSoon(e);
                return;
            }

            if (!e.Injected && _autopilot.Active) return;
            _s.Touch.OnGesture(e);
            _view.Gesture(e);
            if (e.Lost && Current is Core.Combat.Patterns.ChargeAttack) return; // letting go is the answer: a call must not give it, so the brace holds until the player lets go again
            if (_lead > 0f || _view.NotYet) TooSoon(e);
            if (_lead > 0f) return; // the tell is up but the attack has not started: a touch now is nothing
            Current.Handle(_view.MapInput(e));
            CheckEnd();
        }

        /// <summary>A touch before its time costs nothing, and says so: once for an attack, small, over the enemy.</summary>
        private void TooSoon(in GestureEvent e)
        {
            if (_toldTooSoon || e.Injected || (e.Action.Kind != ActionKind.Press && e.Action.Kind != ActionKind.Swipe)) return;
            _toldTooSoon = true;
            UpdateAnchors();
            _s.Popups.Note("TOO SOON", _s.EnemyAnchored || _view == null ? _s.EnemyStage + new Vector2(0f, 210f) : _view.JudgeAnchor, 0.85f);
            _s.Feedback.Play(Audio.Sfx.Click, 0.3f, 0.85f);
        }

        private void OnJudged(ChallengeVerdict verdict)
        {
            _judgedAt = Time.unscaledTime;
            int index = _verdicts++;
            _view.Judge(verdict, index);
            _s.Feedback.Verdict(_view, verdict, index);
            Judged?.Invoke(verdict);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _framing.Tick(Time.unscaledDeltaTime);
            _s.Feedback.Tick(dt);
            if (!IsPlaying || Paused) return;
            Advance(dt * Rate);
        }

        private void Advance(float dt)
        {
            if (_lead > 0f)
            {
                _lead -= dt;
                if (_lead > 0f) return;
                dt = -_lead;
                _lead = 0f;
            }

            double target = Current.Elapsed + dt;
            while (!Current.IsDone && _autopilot.Due(target, out var scheduled))
            {
                double step = scheduled.At - Current.Elapsed;
                if (step > 0) Current.Advance(step);
                if (Current.IsDone) break;
                Gestures.Inject(scheduled.Action);
                if (!IsPlaying) return;
            }

            if (!Current.IsDone && target > Current.Elapsed) Current.Advance(target - Current.Elapsed);
            CheckEnd();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _retiring.Count - 1; i >= 0; i--)
            {
                if (!_retiring[i].TickRetire(dt)) continue;
                Return(_retiring[i]);
                _retiring.RemoveAt(i);
            }

            if (!IsPlaying || _view == null) return;
            UpdateAnchors();
            _sense.Sway(Time.unscaledTime, out var offset, out var degrees);
            _s.Stage.Stage.anchoredPosition = offset;
            _s.Stage.Stage.localEulerAngles = new Vector3(0f, 0f, degrees);
            _view.Tick(dt);
            _s.Feedback.Listen(_view.Listening);
            _s.Pill.Follow(PillPosition());
            _keyCursor.Tick(_sense.Theme, _sense.ReducedMotion, dt);
        }

        private void UpdateAnchors()
        {
            var focus = _context?.FocusPoint;
            Vector2 at;
            if (focus.HasValue && _s.Stage.WorldToStage(focus.Value, out at))
            {
                _s.EnemyStage = at;
                _s.EnemyAnchored = true;
            }
            else
            {
                _s.EnemyStage = ChallengeServices.DefaultEnemyStage;
                _s.EnemyAnchored = false;
            }

            var hero = _context?.Hero;
            if (hero != null && hero.Alive && _s.Stage.WorldToStage(hero.Focus, out at)) _s.HeroStage = at;
            else _s.HeroStage = new Vector2(0f, -420f);
            _s.Popups.KeepClearOfHero = HeroBox(hero);
        }

        /// <summary>Half the hero's width with the pauldrons and shield, in metres.</summary>
        private const float HeroHalfWidth = 0.75f;

        /// <summary>
        /// The hero's figure on the stage, feet to the top of the head and
        /// shoulder to shoulder, so judgement words stay off it; null when the
        /// hero is not in view (an event room's camera stands in front of them).
        /// </summary>
        private Rect? HeroBox(Actor hero)
        {
            if (hero == null || !hero.Alive || _s.Stage.WorldCamera == null) return null;
            var feet = hero.Mover.position;
            float top = HeadTop(hero, feet.y + 2.2f);
            var side = _s.Stage.WorldCamera.transform.right * HeroHalfWidth;
            var head = new Vector3(feet.x, top, feet.z);
            if (!_s.Stage.WorldToStage(feet - side, out var a) || !_s.Stage.WorldToStage(feet + side, out var b)) return null;
            if (!_s.Stage.WorldToStage(head - side, out var c) || !_s.Stage.WorldToStage(head + side, out var d)) return null;
            return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, b.y), Mathf.Max(b.x, d.x), Mathf.Max(c.y, d.y));
        }

        private Actor _hatOf;
        private Renderer[] _hat;

        /// <summary>
        /// The top of the hero's head with whatever sits on it (a crest, a
        /// turban's jewel), from the renderers under the head bone.
        /// </summary>
        private float HeadTop(Actor hero, float fallback)
        {
            if (hero.Rig == null || hero.Rig.head == null) return fallback;
            if (_hatOf != hero)
            {
                _hatOf = hero;
                _hat = hero.Rig.head.GetComponentsInChildren<Renderer>();
            }
            float top = hero.Rig.head.position.y + 0.45f;
            for (int i = 0; i < _hat.Length; i++)
            {
                var part = _hat[i];
                if (part == null || !part.enabled || part is ParticleSystemRenderer || part is TrailRenderer || part is LineRenderer) continue;
                top = Mathf.Max(top, part.bounds.max.y + 0.1f);
            }
            return top;
        }

        /// <summary>Room a judgement word needs under the pill: its letters over its centre, a short rise and a gap.</summary>
        private const float WordClearance = 100f;

        /// <summary>How far under the top edge the HUD's instruction line reaches now (0 for none), so the verb pill never covers it.</summary>
        public System.Func<float> HudFoot { get; set; }

        /// <summary>How far under the top edge the enemy's name, bar and trait line reach now (0 for none), so no verdict lands on them.</summary>
        public System.Func<float> PlateFoot { get; set; }

        /// <summary>The highest a verdict's word may reach; a room's game has no enemy's plate over it.</summary>
        private float WordCeiling()
        {
            if (_view == null || _view.Turn == ChallengeTurn.Minigame) return float.MaxValue;
            float foot = Mathf.Max(PlateFoot != null ? PlateFoot() : 0f, HudFoot != null ? HudFoot() : 0f);
            return foot > 0f ? _s.Stage.VisibleHalfHeight - foot - 8f : float.MaxValue;
        }

        private Vector2 PillPosition()
        {
            var anchor = _view.PillAnchor;
            var at = anchor ?? _s.EnemyStage + new Vector2(0f, 330f);
            bool raised = !anchor.HasValue;

            // A pill over the spot where the words pop sits high enough for a word
            // to pop and rise under its rule line instead of on it.
            var judge = _view.JudgeAnchor;
            float floor = judge.y + WordClearance + _s.Pill.BelowExtent;
            if (at.y >= judge.y && at.y < floor)
            {
                at.y = floor;
                raised = true;
            }

            if (raised) at.y = Mathf.Min(at.y, ActionSpace.HalfHeight - 210f);
            // In a fight the pill stays under the enemy's name, bar and trait line.
            if (_view.Turn != ChallengeTurn.Minigame) at.y = Mathf.Min(at.y, _s.Stage.VisibleHalfHeight - 420f);
            // In a first fight the instruction line hangs under those: the pill stays under it too, rule line and all.
            float foot = HudFoot != null ? HudFoot() : 0f;
            if (foot > 0f) at.y = Mathf.Min(at.y, _s.Stage.VisibleHalfHeight - foot - VerbPill.AboveExtent - 10f);

            // Keep the pill and its rule line on screen when the enemy stands off centre.
            float reach = ActionSpace.HalfWidth - _s.Pill.HalfWidth - 8f;
            at.x = reach > 0f ? Mathf.Clamp(at.x, -reach, reach) : 0f;
            return at;
        }

        private void CheckEnd()
        {
            if (Current != null && !_ended && Current.IsDone) End(true);
        }

        private void End(bool finished)
        {
            var challenge = Current;
            _ended = true;
            challenge.Judged -= OnJudged;
            _autopilot.Stop();
            Gestures.Listening = false;
            Gestures.ResetPointers();
            _s.Feedback.Listen(false);
            _s.SoundNotice.HideNow();
            _s.Pill.Hide();
            _keyCursor.Hide();
            _framing.Release(FightFraming.HoldSeconds);
            if (_view != null)
            {
                _view.Retire();
                _retiring.Add(_view);
                _view = null;
            }

            ClearPerception();
            Current = null;
            if (finished) Finished?.Invoke(challenge);
        }

        private ChallengeView Rent(Challenge challenge)
        {
            var type = challenge.GetType();
            if (_pool.TryGetValue(type, out var stack) && stack.Count > 0) return stack.Pop();
            var view = ChallengeViewRegistry.Create(challenge);
            view.Build(_s, type);
            return view;
        }

        private void Return(ChallengeView view)
        {
            if (view.Challenge != null) view.Unbind();
            var key = view.PoolKey;
            if (!_pool.TryGetValue(key, out var stack))
            {
                stack = new Stack<ChallengeView>();
                _pool[key] = stack;
            }

            stack.Push(view);
        }

        private void OnDestroy()
        {
            Controls.DeviceChanged -= OnDevice;
            if (Gestures != null) Gestures.Emitted -= OnGesture;
            if (Current != null) Current.Judged -= OnJudged;
            _s?.Feedback.Listen(false);
            _framing.Reset();
        }
    }
}
