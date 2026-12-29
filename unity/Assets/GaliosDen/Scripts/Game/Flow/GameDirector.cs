using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The screen flow around the family: the Hall (tabs, the heir by the
    /// fire), a run (Playing and Gate, plus pause), the run summary, the
    /// lineage moment on the tree, and the heir picker. It owns the current
    /// <see cref="Run"/> and its <see cref="Duel"/>: each step's challenge
    /// plays on the <see cref="ChallengePresenter"/> (by the player's hand or
    /// the autopilot's), its verdicts go back to the duel, and the
    /// <see cref="CombatPresenter"/> shows what the duel decided.
    /// </summary>
    public sealed class GameDirector : MonoBehaviour
    {
        private enum Screen
        {
            Hall,
            Playing,
            Gate,
            Result,
            Growth,
            Picker,
            Scene,
        }

        /// <summary>The bot gets this many choices (potions, tricks, the ability) between two challenges.</summary>
        private const int MaxDecisionsPerStep = 3;

        private readonly PlayerInput _input = new PlayerInput();
        private readonly List<HeroModel> _children = new List<HeroModel>();
        private GameContext _c;
        private CombatPresenter _presenter;
        private ChallengePresenter _challenges;
        private Autopilot _autopilot;
        private Run _run;
        private Duel _duel;
        private DuelStep _step;
        private int _decisions;
        private bool _abilityQueued;
        private string _trickShown;
        private Screen _screen;
        private bool _paused;
        private bool? _gateChoice;
        private int _eventChoice = -1;
        private bool _eventContinue;
        private Coroutine _flow;
        private int _segment = int.MinValue;
        private float _publishIn;
        private float _screenFor;
        private int _runIndex;
        private string _lastOutcome = string.Empty;
        private GameModeId _mode = GameModeId.Bloodline;
        private Heir _runHeir;

        /// <summary>A descent saved when the game closed, waiting in the Hall to be continued or abandoned.</summary>
        private RunSnapshot _waiting;

        /// <summary>What the last snapshot written for the run in play will do first when continued.</summary>
        private RunPending _savedPending;

        /// <summary>Snapshots written this session (the playtest bridge shows it).</summary>
        private int _snapshots;
        private IRandom _nursery;
        private IRandom _houseNames;
        private bool _founding;

        private ScenePlayer _scenes;

        /// <summary>The story's scenes: what plays now, for tests and the gallery.</summary>
        public ScenePlayer ScenePlayer => _scenes;

        private Progression Family => _c.Progression;

        /// <summary>The live director (tests and the playtest bridge read the run through it).</summary>
        public static GameDirector Current { get; private set; }

        public Run Run => _run;

        public Duel Duel => _duel;

        public ChallengePresenter Challenges => _challenges;

        public CombatPresenter Presenter => _presenter;

        /// <summary>The bot playing for the player, or null; tests swap it (a weaker hand for a fall, none to let a room time out).</summary>
        public Autopilot Autopilot
        {
            get => _autopilot;
            set => _autopilot = value;
        }

        /// <summary>Seeds the next run once instead of the launch seed (tests pick a seed whose first floor has an event room).</summary>
        public ulong? NextRunSeed { get; set; }

        /// <summary>The Training Yard's next sparring partner instead of a rolled one, used once (tests set it).</summary>
        public Enemy NextSparringEnemy { get; set; }

        /// <summary>The heir of the run being played (the day's heir in the Daily Den).</summary>
        public Heir RunHeir => _runHeir;

        /// <summary>The descent that waits in the Hall to be continued, or null.</summary>
        public RunSnapshot WaitingRun => _waiting;

        /// <summary>The last snapshot written for the run in play (tests read it); null before the first.</summary>
        public RunSnapshot LastSnapshot { get; private set; }

        /// <summary>The run in play, or null.</summary>
        public Run CurrentRun => _run;

        /// <summary>The last run's report, as recorded on the family.</summary>
        public RunReport LastReport { get; private set; }

        public RunSummary LastSummary { get; private set; }

        /// <summary>The Map Room floor the next run starts on, when the manor has opened it (the Hall offers no choice yet).</summary>
        public int StartFloor { get; set; } = 1;

        /// <summary>Challenges started this session, fights only.</summary>
        public int StepsPlayed { get; private set; }

        /// <summary>Event rooms played this session.</summary>
        public int RoomsPlayed { get; private set; }

        /// <summary>Den events resolved this session.</summary>
        public int EventsPlayed { get; private set; }

        public string ScreenName => _screen.ToString();

        private static readonly string[] ScreenKeys = Enum.GetNames(typeof(Screen));

        /// <summary>True in the den. Read every frame, so without <see cref="ScreenName"/>'s text.</summary>
        public bool IsPlaying => _screen == Screen.Playing;

        public void Initialise(GameContext context, bool founding)
        {
            _c = context;
            _founding = founding;
            Current = this;
            _presenter = new CombatPresenter(context, this) { SceneFollows = boss => SceneWhereItFell(boss).HasValue };
            _presenter.Speech.SceneHasTheWord = _presenter.SceneFollows; // whoever has a scene to say it in does not say it twice
            _challenges = ChallengePresenter.Create(context.Art, context.Camera.Camera);
            _challenges.Judged += OnJudged;
            _challenges.HudFoot = () => _c.Hud.HintFoot;
            _challenges.PlateFoot = () => _c.Hud.EnemyFoot;
            SenseWatch.Attach(this, context); // the heir's senses hold for the whole run, in the Hall and in the picker
            _autopilot = Autopilot.Create(context.Options.Autopilot, context.Options.Seed ?? Autopilot.SeedFromClock());
            _nursery = new SeededRandom((context.Options.Seed ?? Autopilot.SeedFromClock()) ^ 0x5EEDF00Dul);
            // House-name suggestions have their own stream, so pressing "Another" never moves the children's rolls.
            _houseNames = new SeededRandom((context.Options.Seed ?? Autopilot.SeedFromClock()) ^ 0x40B5EFA3E5ul);

            _scenes = new ScenePlayer(context, heir => RebuildHero(heir), MenuPose, () => HallTrackKeys(reshuffle: true));
            // A scene pulls the eye to who is speaking, and a heavy blow shakes the picture: both live in the last pass.
            _scenes.Focused += SceneGrade.Focus;
            context.Fx.HeavyBlow += SceneGrade.Blow;

            var family = context.Progression;
            // The online boards and the cloud save, when this session has a server.
            var line = OnlineConfig.TestLine;
            if (line == null && OnlineConfig.TryGet(context.Options, out string server)) line = BoardTransport.Create(server);
            if (line != null)
            {
                _boardsAreOurs = true;
                LiveBoards.RemoteFor = f => new OnlineLeaderboards(line, f.Live);
                // Only a house that is kept here is kept there too: never a throwaway one, a developer's or the autopilot's.
                if (OnlineConfig.TestLine != null ? !context.Options.Fresh : OnlineConfig.IsPlayers(context.Options))
                    Cloud = new CloudWatch(context, line, InTheHall, QuietHall, ReplaceHouse, lesson => _tipChip.Offer(lesson, null));
            }

            HouseStyle.Use(family.Live.Wardrobe);
            _presenter.WalkingIn = _challenges.StandApart;
            HeroLooks.Year = () => Family.Bloodline.Year;
            HouseStyle.Changed += OnHouseStyle;
            // A playtest's pact (?blight=12 or ?pact=...): sworn on every run, never saved.
            family.PlaytestPact = context.Options.PlaytestPact;
            GrantTestShiny(family, context.Options.Shiny);
            family.Changed += () =>
            {
                if (!context.Options.Fresh) context.Saves.Save(family);
                Cloud?.Save.Changed();
                HouseStyle.Apply();
                if (context.Hall.Visible)
                {
                    context.Hall.Refresh();
                    // Gear put on, taken off, mended or sold in the Armory shows on the heir by the fire at once.
                    if (_screen == Screen.Hall) DressHero(true);
                }
            };

            context.Ui.Cue += PlayCue;
            // Codex pages read go to disk when their sheet or the Codex closes (CodexPage.SaveWanted).
            if (context.Hall.CodexPage != null)
            {
                context.Hall.CodexPage.SaveWanted += SaveNow;
                context.Hall.CodexPage.EntryShown += entry => ReadAloud(entry != null && entry.Known ? LedgerPages.WithKey(entry.Key) : null);
            }

            context.Summary.Reading += ReadOnTheSummary;
            context.Ui.CueAt += PlayCue;
            context.Hall.Bind(family);
            context.Summary.Bind(family);
            bool lessons = _autopilot == null || context.Options.Lessons;
            // ?lessons=1 with the autopilot: the cards show and the bot reads each a moment, as a new player would.
            LessonCard.AutoRead = _autopilot != null && context.Options.Lessons ? 2.5f : 0f;
            context.Hall.DescendPage.LessonsOn = lessons;
            context.Picker.LessonsOn = lessons;
            context.Hall.Chronicle.LessonsOn = lessons;
            context.Hall.LessonsOn = lessons;
            context.Hall.ArmoryPage.LessonsOn = lessons;
            context.Hall.ArmoryPage.Dice = new SeededRandom((context.Options.Seed ?? Autopilot.SeedFromClock()) ^ 0x5A7C4E11D1CEul);
            context.Hall.Descend += mode => Begin(StartRun(mode));
            context.Hall.DescendPage.ContinueRun += ContinueWaiting;
            context.Hall.DescendPage.AbandonRun += AbandonWaiting;
            // The page hidden or closed: the family and the descent go to disk (IndexedDB on the web) at once.
            WebBridge.PageHidden += OnPageHidden;
            _c.Sideways.Turned += OnSideways;
            WebBridge.WatchPage();
            context.Hall.ChooseHeir += () => Begin(ToPicker());
            context.Hall.GrowthContinue += () => Begin(ToPicker());
            context.Hall.OpenSettings += () => context.Settings.Show(!Muted, family.ReducedMotion, family.Haptics, family.Tips, family.VisualCues, family.MusicVolume, family.EffectsVolume, family.OnlineBoards);
            context.Settings.TipsChanged += on => family.Tips = on;
            LessonCard.TipsOn = () => family.Tips;
            // Pacing the lessons (DESIGN, "Pacing the lessons"): one budget at the one gate every card passes.
            LessonCard.Pacer = new LessonPacer();
            LessonCard.Family = family;
            LessonCard.Moment = LessonMomentNow;
            CodexPhotos.Busy = FightRuns;
            family.Admit = LessonCard.Admit;
            _tipChip = TipChip.Create(context.Ui, family);
            // Over a Hall page the chip takes the page's heading strip: the pages are cards and buttons to their edges.
            _tipChip.Lane = () => context.Hall != null ? context.Hall.TipLane : null;
            _tipChip.InDen = () => _screen == Screen.Playing || _screen == Screen.Gate;
            // Reset all progress: from the Hall only, never while a descent is on screen.
            context.Settings.ResetAllowed = () => _screen == Screen.Hall && _flow == null && _run == null;
            context.Settings.FounderName = () => family.Bloodline.Founder.Name;
            // One language for names and text, saved with the house; the text changes on screen at once.
            context.Settings.CurrentLanguage = () => family.Language;
            context.Settings.LanguageChosen += code => family.Language = code;
            context.Settings.ProgressReset += ResetProgress;
            context.Settings.Backup.Present = () => HouseCard.Of(family);
            context.Settings.Backup.WriteCode = () => context.Saves.WriteCode(family);
            context.Settings.Backup.ReadCode = context.Saves.ReadCode;
            context.Settings.Backup.KeptHouse = context.Saves.KeptHouse;
            context.Settings.Backup.DescentWaits = () => _waiting != null;
            context.Settings.Backup.Replace = ReplaceHouse;
            context.Settings.Backup.Cloud = Cloud;
            context.Settings.MusicRequested += () => context.Settings.Music.Show(context.Sound.Music, family.HallMusic);
            context.Settings.Music.ChoiceChanged += ChooseHallMusic;
            if (context.Sound.Music != null)
            {
                // Shuffle needs the track list, which arrives after the first Hall has asked for its music.
                context.Sound.Music.IndexRead += () =>
                {
                    if (family.HallMusic == MusicKeys.Shuffle && _screen == Screen.Hall && _flow == null) context.Sound.Music.Play(HallTrackKeys(reshuffle: true));
                };
            }
            context.Hall.DescendPage.HeirTapped += heir => context.Hall.FamilyPage.OpenCard(heir);
            // The house line in the header renames the house: the same sheet as the founding, in its other wording.
            context.Hall.RenameHouse += () =>
            {
                if (_flow == null && _screen == Screen.Hall && !context.HouseName.Open) context.HouseName.Show(family, _houseNames, founding: false);
            };
            context.HouseName.Named += (name, first) =>
            {
                // The family's Changed has already saved the name and refreshed the Hall.
                if (first) context.Hall.Founding(name, family.Bloodline.Founder.Title);
                else context.Ui.Toast("The House of " + name, UiColors.Gold);
            };
            context.Settings.SoundChanged += SetSound;
            context.Pause.SoundWanted += SetSound;
            // A slider is heard while it moves and saved once, when the finger lifts; either way it ends a mute.
            context.Settings.LevelsMoving += (music, effects) =>
            {
                context.Sound.SetLevels(music, effects);
                context.Sound.SetMuted(false);
            };
            context.Settings.MusicLevelChanged += level => SetLevel(() => family.MusicVolume = level);
            context.Settings.EffectsLevelChanged += level => SetLevel(() => family.EffectsVolume = level);
            // "SOUND ON" on the notice a sound game shows when it starts muted: the same setting.
            GaliosDen.Game.Audio.SoundBank.UnmuteRequested += UnmuteFromFight;
            context.Settings.ReducedMotionChanged += on =>
            {
                family.ReducedMotion = on;
                ApplySettings();
            };
            context.Settings.TipsReset += () => family.ShowTipsAgain();
            context.Settings.VisualCuesChanged += on =>
            {
                family.VisualCues = on;
                ApplySettings();
            };
            context.Settings.CurrentGraphics = () => (GraphicsChoice)family.Graphics;
            context.Settings.GraphicsChosen += choice =>
            {
                family.Graphics = (int)choice;
                GraphicsQuality.Choose(choice);
            };
            // Off, the boards are this device's own and the copy online is deleted: nothing else is sent or fetched from then on.
            context.Settings.OnlineChanged += on =>
            {
                family.OnlineBoards = on;
                Cloud?.Save.Switched();
            };
            context.Settings.HapticsChanged += on =>
            {
                family.Haptics = on;
                ApplySettings();
                Haptics.Light(); // the switch answers with the tap it turns on
            };

            context.Settings.CreditsRequested += () => Begin(ReplayCredits());
            context.Hall.CodexPage.WatchScene += WatchAgain;
            context.Credits.Rolled += progress =>
            {
                // The camera drifts through the Hall with the roll; with Reduced Motion it holds still.
                if (!family.ReducedMotion) context.Camera.SnapTo(CreditsPose(progress));
            };

            context.Picker.Selected += index => context.Dungeon.Hall.LightChild(index < _children.Count ? SpotFor(index, _children.Count) : -1);
            context.Picker.Chosen += index => Begin(Choose(index));
            context.Picker.Reroll += Reroll;
            context.Summary.Continue += () => ContinueAfter(LastSummary);
            context.Summary.ShareRequested += ShareRun;

            context.Gate.Descend += () => _gateChoice = true;
            context.Gate.Escape += () =>
            {
                if (_run == null || (!_run.GateSealed && !_run.EventGateShut)) _gateChoice = false;
            };
            context.Events.Chosen += choice => _eventChoice = choice;
            context.Events.Continued += () => _eventContinue = true;
            context.Pause.Resume += Resume;
            context.Pause.HeirName = () => _runHeir?.Name;
            context.Pause.Abandon += () =>
            {
                Resume();
                // Abandoned: nothing is recorded and nothing waits to be continued.
                TellPage(DescentNote.Left);
                DropRun();
                Begin(ToHall());
            };
            context.Focus.Hud = context.Hud.transform;
            // A fight's keys are the challenge's own, and the credits' keys hurry them and leave.
            context.Focus.Asleep = () => (_challenges.IsPlaying && !_paused && !BackStack.AnyOpen) || context.Credits.Open;
            context.Focus.Screen = () => _paused ? "Paused" : _screen == Screen.Hall || _screen == Screen.Growth ? _c.Hall.PageKey : ScreenKeys[(int)_screen];
            Controls.PadLost += OnPadLost;
            context.Hud.PausePressed += PauseGame;
            context.Hud.HealthPressed += DrinkHealth;
            context.Hud.RagePressed += DrinkRage;
            context.Hud.AbilityPressed += RequestAbility;
            context.Hud.TrickPressed += RequestTrick;
            context.Hud.SatchelPressed += OpenSatchel;

            ApplySettings();
            context.Hud.gameObject.SetActive(false);
            context.Fader.SetBlack(1);
            LoadWaiting();
            if (!Application.isEditor) CodexPhotos.Shared.WarmUp(family.Bloodline.Current, things: !founding);
            EnterHall(instant: true);
            if (!founding) WarmPages();
            if (OpeningDue) Begin(OpenWithScene(fromBlack: true));
            else if (ScenesDue.Count > 0) Begin(OweScenes());
            else
            {
                Settle(founding);
                StartCoroutine(context.Fader.FadeIn(0.8f));
            }
        }

        private bool _pagesWarm;

        /// <summary>
        /// Once, behind a black screen: a known house as the game starts, a new one after its first run, so that
        /// its first loading is no longer than it has to be (as with the photographs).
        /// </summary>
        private void WarmPages()
        {
            if (_pagesWarm || Application.isEditor) return;
            _pagesWarm = true;
            _c.Hall.Warm(HallTab.Family);
            _c.Hall.Warm(HallTab.Manor);
        }

        /// <summary>
        /// The Hall as the game opens on it. A house that was never named asks the player first; the
        /// founding banner then plays with the chosen name. The autopilot keeps the rolled name, and the
        /// launch options can switch the sheet off.
        /// </summary>
        private void Settle(bool founding)
        {
            ShowHall(HallTab.Descend);
            bool naming = Family.AwaitsHouseName && _c.Options.NameHouse && _autopilot == null;
            if (naming) _c.HouseName.Show(Family, _houseNames, founding: true);
            else if (founding) _c.Hall.Founding(Family.Bloodline.FamilyName, Family.Bloodline.Founder.Title);
        }

        // ---------- The scenes ----------

        /// <summary>Scenes play for a player: never for the autopilot, and the launch options can switch them off.</summary>
        private bool ScenesOn => _autopilot == null && _c.Options.Scenes;

        /// <summary>The opening belongs before the naming sheet of a house that has just been founded, and nowhere else.</summary>
        private bool OpeningDue => ScenesOn && _c.Options.NameHouse && !_c.Options.Dev && _waiting == null && Scenes.OpeningDue(Family);

        private static readonly SceneId[] NoScenes = new SceneId[0];

        private IReadOnlyList<SceneId> ScenesDue => ScenesOn ? Scenes.Due(Family) : NoScenes;

        /// <summary>The opening, then the naming sheet over the same picture: there is no black between them.</summary>
        private IEnumerator OpenWithScene(bool fromBlack)
        {
            SetScreen(Screen.Scene);
            if (!fromBlack) yield return _c.Fader.FadeOut(0.4f);
            _c.Hall.Hide();
            Family.MarkSeen(SceneId.Opening);
            yield return _scenes.Play(Scenes.Build(Family, SceneId.Opening));
            if (!_scenes.HandedOver) EnterHall(instant: true);
            Settle(founding: false);
            if (!_scenes.HandedOver) yield return _c.Fader.FadeIn(0.5f);
        }

        /// <summary>The game was closed on the summary of a run that earned a scene: it plays now, with its credits, before the Hall.</summary>
        private IEnumerator OweScenes()
        {
            yield return PlayDueScenes(null);
            Settle(founding: false);
            yield return _c.Fader.FadeIn(0.5f);
        }

        // ---------- A scene in the middle of a run ----------

        /// <summary>The scene of <paramref name="boss"/>'s fall, when this run's heir is the first of the family to beat it.</summary>
        private SceneId? SceneWhereItFell(BossId boss) => ScenesOn ? Scenes.DueAtFall(Family, _mode, boss) : null;

        /// <summary>
        /// The floor's boss has fallen for the first time: its scene plays on
        /// the spot, before the spoils and the gate. The run is saved and
        /// waiting; it knows nothing of the scene, and nothing in it is rolled.
        /// </summary>
        private IEnumerator PlaySceneWhereItFell()
        {
            if (_run == null || !Balance.IsBossFloor(_run.Floor)) yield break;
            var beaten = _run.Stats.BossesDefeated;
            var scene = beaten.Count > 0 ? SceneWhereItFell(beaten[beaten.Count - 1]) : null;
            if (!scene.HasValue) yield break;
            // The finisher's words are still up: they are read first.
            float until = Time.unscaledTime + 3f;
            while (Time.unscaledTime < until && SpoilsWordsUp()) yield return null;
            SetScreen(Screen.Scene);
            // Seen from its first frame: a scene closed half-way does not come back uninvited.
            Family.MarkSeen(scene.Value);
            yield return _scenes.PlayHere(Scenes.Build(Family, scene.Value, _runHeir), MakeRoomForScene, BackToTheFloor);
            SetScreen(Screen.Playing);
        }

        private void MakeRoomForScene()
        {
            _presenter.MakeRoomForScene();
            _c.Hud.gameObject.SetActive(false);
        }

        /// <summary>Behind the last black of the scene: the corridor, the camera and the bars of the run as they were.</summary>
        private void BackToTheFloor()
        {
            _c.Dungeon.Hall.Hide(true);
            _presenter.ComeBackFromScene();
            _c.Camera.Showcase = false;
            _c.Camera.FollowTarget(0.01f);
            _c.Camera.SnapToTarget();
            _segment = int.MinValue;
            _c.Hud.gameObject.SetActive(true);
        }

        private readonly List<SceneId> _played = new List<SceneId>(2);

        /// <summary>Behind the black: the scenes the family has earned and not seen, then the credits that belong to them. Ends in the black Hall.</summary>
        private IEnumerator PlayDueScenes(RunSummary summary)
        {
            _played.Clear();
            var due = ScenesDue;
            for (int i = 0; i < due.Count; i++)
            {
                SetScreen(Screen.Scene);
                _c.Hall.Hide();
                // Seen from its first frame: a scene that was closed half-way does not come back uninvited.
                Family.MarkSeen(due[i]);
                _played.Add(due[i]);
                yield return _scenes.Play(Scenes.Build(Family, due[i]));
            }

            if (_played.Count > 0) EnterHall(instant: true);
            var credits = CreditsFor(summary, _played);
            if (credits.HasValue) yield return RollCredits(credits.Value, fromBlack: true);
        }

        /// <summary>A scene's page in the Codex: the scene again, then the Codex as it was.</summary>
        public void WatchAgain(SceneId id)
        {
            if (_screen != Screen.Hall || _flow != null || !Scenes.CanWatch(Family, id)) return;
            Begin(ReplayScene(id));
        }

        private IEnumerator ReplayScene(SceneId id)
        {
            var tab = _c.Hall.Tab;
            SetScreen(Screen.Scene);
            yield return _c.Fader.FadeOut(0.35f);
            _c.Hall.Hide();
            // A warden's scene the family missed (an older save) counts as seen once it has been watched.
            Family.MarkSeen(id);
            yield return _scenes.Play(Scenes.Build(Family, id));
            EnterHall(instant: true);
            ShowHall(tab);
            if (tab == HallTab.Codex) _c.Hall.CodexPage.OpenEntry(CodexSceneShelf.KeyOf(id));
            if (!_scenes.HandedOver) yield return _c.Fader.FadeIn(0.4f);
        }

        // ---------- Frame ----------

        private void Update()
        {
            _screenFor += Mathf.Min(Time.unscaledDeltaTime, 0.1f); // the time it has been seen: a launch's long first frame is not a wait
            _c.Fx.Tick();
            _input.Poll();
            if (_input.Strike || _input.Confirm) _presenter.Speech.MoveOn();

            if (_run != null && !_run.IsOver && _screen == Screen.Playing) _c.Hud.SetSand(_run.SandLeft);

            int segment = Mathf.FloorToInt(_c.Hero.Z / 4f);
            if (segment != _segment && (_screen == Screen.Playing || _screen == Screen.Gate))
            {
                _segment = segment;
                _c.Dungeon.Follow(_c.Hero.Z);
            }

            // Escape (and Android's back, which sends it) closes the sheet on top first, wherever it is open;
            // only with no sheet up does it pause a fight, or, outside a run on Android, go home.
            if (_input.Back && BackStack.CloseTop())
            {
            }
            else if ((_input.Pause || (_input.Back && _paused)) && (_screen == Screen.Playing || _screen == Screen.Gate))
            {
                if (_paused) Resume();
                else if (!LessonCard.AnyShowing) PauseGame();
            }
            else if (_input.Back && _screen == Screen.Growth && _flow == null && _c.Hall.BackFromGrowth())
            {
                // The tree after a run: Back goes on to WHO GOES DOWN? instead of leaving the app.
            }
            else if (_input.Back && Phone.IsAndroid && Phone.Back(false, false) == BackAction.LeaveApp)
            {
                LeaveApp();
            }

            if (!_paused)
            {
                switch (_screen)
                {
                    case Screen.Playing:
                        PlayingFrame();
                        break;
                    case Screen.Hall:
                        // While the house is being named the Return key belongs to the sheet, never to the descent behind it.
                        if (_c.HouseName.Open)
                        {
                            if (_input.Confirm) _c.HouseName.KeyConfirm();
                        }
                        else if (_flow == null && _waiting != null && !_c.Hall.Teaching)
                        {
                            // A descent waits: the card stays up a while for the playtest's camera, then it is continued.
                            if (_input.Confirm || AutopilotWaited(4f)) _c.Hall.DescendPage.PressContinue();
                        }
                        else if (_flow == null && !_c.Hall.Teaching && (_input.Confirm || AutopilotWaited(1.5f)))
                        {
                            if (_autopilot != null) AutopilotGear();
                            // ?mode=BossRush: the autopilot plays that mode (when the family has it) instead of the Bloodline.
                            if (_autopilot != null && Enum.TryParse(_c.Options.Mode ?? string.Empty, true, out GameModeId pilotMode)
                                && Enum.IsDefined(typeof(GameModeId), pilotMode) && Family.IsModeUnlocked(pilotMode))
                                _c.Hall.DescendPage.Choose(pilotMode);
                            _c.Hall.PressDescend();
                        }

                        break;
                    case Screen.Gate:
                        if (_input.Confirm) _gateChoice = true;
                        break;
                    case Screen.Result:
                        if (_input.Confirm && _c.Summary.PageSheet != null && _c.Summary.PageSheet.Open) _c.Summary.PageSheet.Close();
                        else if (_flow == null && (_input.Confirm || AutopilotWaited(3f))) _c.Summary.ContinueButton.Press();
                        break;
                    case Screen.Growth:
                        if (_flow == null && !LessonCard.AnyShowing && (_input.Confirm || AutopilotWaited(2f))) Begin(ToPicker());
                        break;
                    case Screen.Picker:
                        // Never under a lesson card: choosing closed the picker under its card and left the game frozen.
                        if (_flow == null && !LessonCard.AnyShowing && (_input.Confirm || AutopilotWaited(1.5f))) _c.Picker.Choose();
                        break;
                }
            }

            LiveBoards.Tick(Time.unscaledTimeAsDouble);
            Cloud?.Tick(Time.unscaledTimeAsDouble);
            _publishIn -= Time.unscaledDeltaTime;
            if (_publishIn <= 0)
            {
                _publishIn = 0.25f;
                Publish();
            }
        }

        /// <summary>
        /// A frame of a run: the challenges take taps and swipes themselves,
        /// so here only the potion, ability and trick keys, and the trick
        /// button following what the run allows.
        /// </summary>
        private void PlayingFrame()
        {
            if (_run == null) return;
            if (_autopilot == null && _run.Phase == RunPhase.Fighting)
            {
                if (_input.Health) DrinkHealth();
                if (_input.Rage) DrinkRage();
                if (_input.Ability) RequestAbility();
                if (_input.Trick) RequestTrick();
            }

            if (_autopilot == null)
            {
                // Keys for two buttons of the HUD: like the buttons, there only when there is something to read.
                if (_input.Satchel && _c.Hud.SatchelShown) OpenSatchel();
                if (_input.Pact) _c.Hud.TogglePactList();
            }

            RefreshTrick();
        }

        private int _bargainCost;
        private string _bargainLabel;

        /// <summary>Shows the Gatekey or the bargain on the HUD while the run allows it.</summary>
        private void RefreshTrick()
        {
            string label = null;
            bool bargain = false;
            if (_run != null && _run.Phase == RunPhase.Fighting)
            {
                if (_run.CanBargain)
                {
                    bargain = true;
                    if (_bargainLabel == null || _run.BargainCost != _bargainCost)
                    {
                        _bargainCost = _run.BargainCost;
                        _bargainLabel = "BARGAIN " + _bargainCost;
                    }

                    label = _bargainLabel;
                }
                else if (_run.CanUseGatekey)
                {
                    label = "GATEKEY";
                }
            }

            if (label == _trickShown) return;
            _trickShown = label;
            _c.Hud.SetTrick(label, bargain);
        }

        private bool AutopilotWaited(float seconds) => _autopilot != null && _screenFor > seconds;

        /// <summary>
        /// Between runs the autopilot looks after its gear as a careful player
        /// would: it wears the strongest it owns and mends what it wears as
        /// far as the wallet reaches. It leaves the shrine and the packs alone.
        /// </summary>
        private void AutopilotGear()
        {
            if (Family.Gear.Stash.Count == 0) return;
            // Mend first: the strongest pick passes over broken gear.
            if (Family.RepairAllCost > 0) Family.RepairWorn();
            Family.EquipBest();
            if (Family.RepairAllCost > 0) Family.RepairWorn();
        }

        // ---------- Flow ----------

        private void Begin(IEnumerator routine)
        {
            if (_flow != null) StopCoroutine(_flow);
            _flow = StartCoroutine(Wrap(routine));
        }

        private IEnumerator Wrap(IEnumerator routine)
        {
            yield return routine;
            _flow = null;
        }

        private void SetScreen(Screen screen)
        {
            _screen = screen;
            _screenFor = 0f;
            KeepAwake();
        }

        /// <summary>The phone's screen stays on through a run and a scene, and may sleep in the menus and on the pause sheet.</summary>
        private void KeepAwake() => Phone.KeepAwake(!_paused && (_screen == Screen.Playing || _screen == Screen.Gate || _screen == Screen.Scene));

        /// <summary>The Hall in 3D: the heir by the fire, the crest on the banners, the camera on its pose.</summary>
        private void EnterHall(bool instant)
        {
            var hall = _c.Dungeon.Hall;
            hall.Show(instant);
            _c.Sound.Music?.Play(HallTrackKeys(reshuffle: true));
            var bloodline = Family.Bloodline;
            hall.SetCrestColor(HeroLooks.Crest(bloodline.Current.Look));
            hall.SetDecor(HouseStyle.Decor);
            hall.SetKeyTaken(Family.HoldsTheKey);
            hall.LightChild(-1);
            ClearChildren();

            var heir = bloodline.Current;
            bool standing = heir.Fate == HeirFate.Alive;
            _c.Hero.Mover.gameObject.SetActive(standing);
            if (standing)
            {
                RebuildHero(heir);
                _c.Hero.Mover.SetPositionAndRotation(hall.HeirSpot.position, hall.HeirSpot.rotation);
            }

            _c.Camera.Showcase = false;
            if (instant) _c.Camera.SnapTo(MenuPose);
            else _c.Camera.GoTo(MenuPose);
        }

        /// <summary>
        /// The Hall framed for the menu, after the key art: between the header
        /// and the Descend card the den's carved face stands large and centred,
        /// the tent on the left, and the heir small at lower right beside the
        /// fire: his feet stay over the mode strip and the eyes under the Today
        /// banner. Set for 1080x1920; a taller phone keeps the width and shows
        /// more sky and ground (see <see cref="CameraPose.FovFor"/>).
        /// </summary>
        public CameraPose MenuPose()
        {
            var hall = _c.Dungeon.Hall.transform;
            float aspect = _c.Camera.Camera.aspect;
            if (aspect >= UI.SafeArea.AsideAspect) return WideMenuPose(hall, aspect);
            return new CameraPose(hall.TransformPoint(new Vector3(-1.0f, 5.45f, -15.75f)), hall.TransformPoint(new Vector3(-1.2f, -0.52f, 2.65f)), 45.9f, MenuAspect);
        }

        /// <summary>
        /// The same place in a window wide enough for the Hall's column to
        /// step aside: closer and lower, the den, the fire and the heir in
        /// the middle of the open ground beside it.
        /// </summary>
        private static CameraPose WideMenuPose(Transform hall, float aspect)
        {
            UI.SafeArea.Open(aspect, out float middle, out float shape);
            // The open ground of a 16:10 window; a squarer one opens the view until the same width fits.
            float half = Mathf.Tan(WideFov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 0.87f / shape);
            float turn = Mathf.Atan(-middle * half * aspect) * Mathf.Rad2Deg;
            var look = Quaternion.AngleAxis(turn, Vector3.up) * (WideFocus - WideAt);
            return new CameraPose(hall.TransformPoint(WideAt), hall.TransformPoint(WideAt + look), 2f * Mathf.Atan(half) * Mathf.Rad2Deg);
        }

        private static readonly Vector3 WideAt = new Vector3(-0.2f, 2.4f, -7.5f);
        private static readonly Vector3 WideFocus = new Vector3(-1.1f, 2.0f, 5f);
        private const float WideFov = 40f;

        /// <summary>The screen shape the menu pose is framed for (1080x1920).</summary>
        public const float MenuAspect = 1080f / 1920f;

        /// <summary>The picker framed so the children stand between the row of faces and the card.</summary>
        private CameraPose PickerFraming()
        {
            var pose = _c.Dungeon.Hall.PickerPose;
            return new CameraPose(pose.Position + new Vector3(0f, -0.4f, -0.6f), pose.Focus + new Vector3(0f, -0.95f, 0f), 54f);
        }

        /// <summary>The wardrobe changed what is drawn (or a preview did): recolour the Hall and dress the heir again.</summary>
        private void OnHouseStyle()
        {
            if (_c == null || _screen != Screen.Hall) return;
            var hall = _c.Dungeon.Hall;
            var heir = Family.Bloodline.Current;
            hall.SetCrestColor(HeroLooks.Crest(heir.Look));
            hall.SetDecor(HouseStyle.Decor);
            if (_c.Hero.Mover.gameObject.activeSelf && heir.Fate == HeirFate.Alive)
            {
                RebuildHero(heir);
                _c.Hero.Mover.SetPositionAndRotation(hall.HeirSpot.position, hall.HeirSpot.rotation);
            }

            if (_c.Hall.Visible) _c.Hall.Refresh();
        }

        private void RebuildHero(Heir heir, bool gear = true)
        {
            var parent = Family.Bloodline.TryGet(heir.ParentId, out var p) ? p : null;
            // ?hallgenes=1 dresses the heir at home in the ?genes= list too (display only).
            var genes = _screen == Screen.Hall ? ShownInHall(heir).Genes : heir.Genes;
            _c.Hero.Rebuild(heir.Class, genes, heir.Look, parent?.Look, HeroLooks.AgeOf(heir));
            DressHero(gear);
        }

        private int _wornLook = -1;

        /// <summary>
        /// The heir wears what the family has equipped (nothing where the
        /// mode sets gear aside). The model is only dressed again when what
        /// it shows has changed: an item, its rarity, or whether it is broken.
        /// </summary>
        private void DressHero(bool gear)
        {
            var loadout = gear ? Family.Gear.Loadout : null;
            int look = 17;
            if (loadout != null)
            {
                for (int i = 0; i < loadout.Count; i++)
                {
                    var item = loadout[i];
                    look = look * 31 + item.Key.GetHashCode() * 2 + (item.IsBroken ? 1 : 0);
                }
            }

            if (look == _wornLook && _c.Hero.Model != null && _wornModel == _c.Hero.Model) return;
            _wornLook = look;
            _c.Hero.Wear(loadout);
            _wornModel = _c.Hero.Model;
        }

        private HeroModel _wornModel;

        /// <summary>The tip chip of good-to-know lessons.</summary>
        public TipChip Tips => _tipChip;

        private TipChip _tipChip;

        /// <summary>A fight or a room's game is being played, not paused: the frame is all theirs, so no photograph is taken.</summary>
        private bool FightRuns() =>
            _screen == Screen.Playing && !_paused && ((_run != null && !_run.IsOver && _run.Phase == RunPhase.Fighting) || _challenges.IsPlaying);

        /// <summary>
        /// Where the player is, for the lesson pacer: a fight on screen, the Hall, or a calm moment between. The run's
        /// end and an open event card count as a fight: a fall or a choice is not the time for a tip, and both screens
        /// are full to their edges on a short phone.
        /// </summary>
        private LessonMoment LessonMomentNow()
        {
            if (_c.Events != null && _c.Events.Visible) return LessonMoment.Fight;
            if (_screen == Screen.Hall) return LessonMoment.Hall;
            if (_screen == Screen.Result || _screen == Screen.Scene) return LessonMoment.Fight;
            if (_screen == Screen.Playing && _run != null && (_run.IsOver || _run.Phase == RunPhase.Fighting)) return LessonMoment.Fight;
            return LessonMoment.Calm;
        }

        private void ShowHall(HallTab tab)
        {
            if (_screen != Screen.Hall) LessonCard.Pacer?.EnterHall();
            SetScreen(Screen.Hall);
            _c.Hall.Show(tab);
        }

        // ===== Run start: the one entry point for a run (see StartRun below) =====
        /// <summary>
        /// At the start of every descent each empty gear slot is filled with
        /// the strongest owned item for it; what the player put on in the
        /// Armory is never swapped out (DESIGN.md, "Equipping"). The bosses
        /// past the gatekeeper are tuned for a geared heir.
        /// </summary>
        public static bool FillEmptySlots = true;

        private IEnumerator StartRun(GameModeId mode)
        {
            // While a descent waits below, no other run starts (DESCEND is locked; this is the guard behind it).
            if (_waiting != null)
            {
                ShowHall(HallTab.Descend);
                yield break;
            }

            if (!Family.IsModeUnlocked(mode)) mode = GameModeId.Bloodline;
            var rules = ModeCatalog.RulesFor(mode);
            if (mode != GameModeId.DailyDen && rules.HeirSource == HeirSource.CurrentHeir && Family.NeedsHeir)
            {
                yield return ToPicker();
                yield break;
            }

            _mode = mode;
            yield return LeaveHall();

            ulong seed = NextRunSeed ?? (_c.Options.Seed ?? Autopilot.SeedFromClock()) + (ulong)_runIndex;
            _runIndex++;
            NextRunSeed = null;
            _runHeir = Family.Bloodline.Current;
            RunSetup setup = null;
            if (mode == GameModeId.DailyDen)
            {
                var today = Family.Live.Today;
                setup = RunSetup.ForDaily(Family, today.Year, today.Month, today.Day);
                _runHeir = DailyDen.HeirFor(setup.Seed, Family.Names);
            }
            else if (!rules.IsPractice)
            {
                // Empty slots take the best the family owns; chosen items stay on.
                if (FillEmptySlots) Family.FillEmptySlots();
                // A playtest's forced genes (?genes=) ride on this run's heir only; the snapshot keeps them.
                _runHeir = WithForcedGenes(_runHeir);
                setup = RunSetup.ForFamily(Family, mode, seed, PickStartFloor(rules), _runHeir);
            }

            PrepareWorld();
            if (setup == null)
            {
                // The Training Yard has no run (Run refuses practice modes): it is its own short loop.
                yield return Practice(seed);
                yield break;
            }

            _run = new Run(setup);
            ForceEvent(_run);
            _autopilot?.NewRun();
            yield return PlayRun(RunPending.Start);
        }

        /// <summary>The Hall folds away for a run.</summary>
        private IEnumerator LeaveHall()
        {
            SetScreen(Screen.Playing);
            _c.Hall.Hide();
            _c.Summary.Hide();
            _c.Gate.Hide();
            _c.Events.Close();
            yield return _c.Fader.FadeOut(0.3f);
        }

        // ---------- Continuing a descent (unity/DESIGN.md, "Continuing a descent") ----------

        /// <summary>
        /// At launch: the descent saved when the game last closed, if this
        /// family can take it back. One that cannot be read, from another
        /// version, or stale (the family has recorded a run since) is dropped.
        /// </summary>
        private void LoadWaiting()
        {
            _waiting = null;
            if (!_c.Options.Fresh)
            {
                var snapshot = _c.Saves.LoadRun();
                if (snapshot != null)
                {
                    try
                    {
                        RunSetup.Resume(Family, snapshot);
                        _waiting = snapshot;
                    }
                    catch (ArgumentException exception)
                    {
                        Debug.Log("Galio's Den: a saved descent was dropped. " + exception.Message);
                        _c.Saves.ClearRun();
                    }
                }
            }

            ShowWaiting();
        }

        private void ShowWaiting()
        {
            Family.InTheDen = _waiting != null || (_run != null && !_run.IsOver);
            _c.Hall.DescendPage.SetWaiting(_waiting, _waiting != null ? RunSetup.HeirOf(Family, _waiting) : null);
        }

        /// <summary>The Hall's CONTINUE.</summary>
        private void ContinueWaiting()
        {
            if (_waiting == null || _flow != null || _screen != Screen.Hall) return;
            Begin(ResumeRun());
        }

        /// <summary>The Hall's ABANDON, confirmed: the pause menu's rule, nothing recorded and nothing kept.</summary>
        private void AbandonWaiting()
        {
            if (_waiting == null) return;
            DropRun();
            _c.Ui.Toast("The descent is abandoned", UiColors.Parchment);
            if (_c.Hall.Visible) _c.Hall.Refresh();
        }

        /// <summary>Takes the waiting descent up where it was saved.</summary>
        private IEnumerator ResumeRun()
        {
            var snapshot = _waiting;
            if (snapshot == null) yield break;
            RunSetup setup;
            Run run;
            try
            {
                setup = RunSetup.Resume(Family, snapshot);
                run = Run.Resume(setup, snapshot);
            }
            catch (ArgumentException exception)
            {
                Debug.Log("Galio's Den: the saved descent could not be continued. " + exception.Message);
                DropRun();
                _c.Ui.Toast("The descent could not be continued", UiColors.Danger);
                yield break;
            }

            _mode = setup.Mode;
            _runHeir = RunSetup.HeirOf(Family, snapshot) ?? Family.Bloodline.Current;
            _waiting = null;
            _c.Hall.DescendPage.SetWaiting(null, null);
            yield return LeaveHall();
            PrepareWorld();
            _run = run;
            _autopilot?.Restore(snapshot.pilot, snapshot.pilotGatekeyUsed);
            yield return PlayRun(snapshot.PendingAction());
        }

        /// <summary>
        /// Writes the run in play at a safe point (before it starts, between
        /// rooms, at the gate, with the stairs chosen). Nothing is written in
        /// a fight, a room or on a den event's card, nor in a fresh playtest.
        /// </summary>
        private void SaveRun(RunPending pending)
        {
            if (_run == null || _run.IsOver || !_run.CanSnapshot || !_run.AtSafePoint) return;
            if (pending == RunPending.None && _savedPending == RunPending.Descend && _run.Phase == RunPhase.FloorCleared) return;
            var snapshot = _run.Snapshot(pending);
            _autopilot?.Save(snapshot);
            LastSnapshot = snapshot;
            _savedPending = pending;
            _snapshots++;
            if (!_c.Options.Fresh) _c.Saves.SaveRun(snapshot);
        }

        /// <summary>Nothing waits any more: the run was recorded, abandoned, or could not be read.</summary>
        /// <summary>
        /// Settings' "Reset all progress", after its three questions: the save,
        /// its backup and any waiting descent are erased, a new family is
        /// founded in place (the device's preferences stay), it goes to disk at
        /// once, and the Hall opens as on a first launch: the house asks for
        /// its name and the first lessons wait for their moments.
        /// </summary>
        private string _shuffled;
        private readonly System.Random _shuffle = new System.Random();

        /// <summary>
        /// The tracks the Hall asks for, best first, by the Hall's music choice
        /// (Settings, Music): its own track by default, the chosen one (with
        /// its own as the fallback), or with Shuffle a track other than the
        /// last, drawn again each time the Hall opens (<paramref name="reshuffle"/>).
        /// Shuffle never draws the credits song.
        /// </summary>
        public string[] HallTrackKeys(bool reshuffle)
        {
            string hall = MusicKeys.Hall;
            string choice = Family.HallMusic;
            if (choice == MusicKeys.Shuffle)
            {
                if (reshuffle || _shuffled == null)
                {
                    var known = _c.Sound.Music != null ? _c.Sound.Music.Known : (IReadOnlyCollection<string>)System.Array.Empty<string>();
                    var pool = new List<string>();
                    foreach (var key in known)
                    {
                        if (key != MusicKeys.Credits && key != _shuffled) pool.Add(key);
                    }

                    if (pool.Count > 0) _shuffled = pool[_shuffle.Next(pool.Count)];
                }

                return _shuffled != null ? new[] { _shuffled, hall } : new[] { hall };
            }

            return string.IsNullOrEmpty(choice) || choice == hall ? new[] { hall } : new[] { choice, hall };
        }

        /// <summary>The Hall's music was chosen in the music list: saved, and in the Hall it plays at once (after a credits song still sounding).</summary>
        private void ChooseHallMusic(string choice)
        {
            Family.HallMusic = choice;
            if (_screen == Screen.Hall && _flow == null) _c.Sound.Music?.Play(HallTrackKeys(reshuffle: true));
        }

        /// <summary>The house saved online; null in a session without a server or without a house to keep.</summary>
        public CloudWatch Cloud { get; private set; }

        private bool _boardsAreOurs;

        /// <summary>In the Hall with no descent, scene or picker under way.</summary>
        private bool InTheHall() => _screen == Screen.Hall && _flow == null && _run == null;

        /// <summary>Nothing in the Hall asks for the player's eyes: a question may come.</summary>
        private bool QuietHall() =>
            InTheHall() && !_paused && _autopilot == null && _c.Hall.Tab == HallTab.Descend && !_c.Hall.Teaching && !_c.HouseName.Open
            && !_tipChip.Visible && !LessonCard.AnyShowing && !BackStack.AnyOpen;

        /// <summary>
        /// A house from a backup code takes this one's place. The disk first:
        /// without room for both nothing changes here either, and the answer is
        /// false. A game that never saves (?fresh=1) takes it for the session.
        /// </summary>
        private bool ReplaceHouse(SaveService.BackupHouse house)
        {
            if (_screen != Screen.Hall || _flow != null || _run != null) return false;
            if (_c.Options.Fresh) Family.Restore(house.Save);
            else if (!_c.Saves.Replace(Family, house.Save)) return false;
            ForgetDescent();
            _c.Settings.CloseNow();
            MeetHouse();
            _c.Ui.Toast(Core.Locale.Loc.Format("The House of {house}", ("house", Family.Bloodline.FamilyName)), UiColors.Gold);
            HouseReplaced?.Invoke();
            return true;
        }

        /// <summary>Raised after a backup code has brought another house in (tests wait for it).</summary>
        public event Action HouseReplaced;

        /// <summary>Nothing of the descents of the house that goes stays in the game.</summary>
        private void ForgetDescent()
        {
            _waiting = null;
            _savedPending = RunPending.None;
            LastSnapshot = null;
            LastReport = null;
            LastSummary = null;
        }

        /// <summary>Another family lives here now: the Hall is built again around it.</summary>
        private void MeetHouse()
        {
            LessonCard.Pacer = new LessonPacer();
            FlushSaves();
            HouseStyle.Use(Family.Live.Wardrobe);
            _c.Hall.DescendPage.SetWaiting(null, null);
            EnterHall(instant: true);
            ShowHall(HallTab.Descend);
            _c.Hall.Refresh();
        }

        /// <summary>SHARE on the run summary: the picture is drawn now, and shown before anything leaves the game.</summary>
        private void ShareRun()
        {
            var end = _c.Summary.End;
            var heir = _c.Summary.Heir;
            var facts = new RunPictureFacts
            {
                Escaped = end.Escaped,
                Floor = end.Floor,
                Gold = end.GoldCarried,
                Kills = end.Kills,
                Killer = end.Killer,
                Heir = heir != null ? heir.Title : ModeCatalog.Get(end.Mode).Name,
                Class = HeroClassCatalog.Get(_c.Hero.Spec.HeroClass).Name,
                Generation = heir != null && end.Mode != GameModeId.DailyDen ? heir.Generation : 0, // the Daily Den's guest is of no house
                House = Family.Bloodline.FamilyName,
                // The year of the descent itself, not the one the family has lived on to since.
                Year = Mathf.Max(1, Family.Year - _c.Summary.YearsSince),
                Crest = HeroLooks.HouseCrest ?? Palette.Cape,
                Look = _c.Hero.Spec,
                Loadout = _c.Hero.Loadout,
            };
            _c.Share.Show(RunPicture.Draw(_c.Ui, facts), ShareSheet.FileNameOf(facts));
        }

        private void ResetProgress()
        {
            if (_screen != Screen.Hall || _flow != null || _run != null) return;
            ForgetDescent();
            if (!_c.Options.Fresh) _c.Saves.EraseAll();
            Cloud?.Save.Erased(); // after the disk: it writes down which copy is still to be deleted
            Family.StartOver(new SeededRandom(Autopilot.SeedFromClock() ^ 0x0E5E7A11ul));
            MeetHouse();
            if (OpeningDue)
            {
                // A new house begins the way the first one did.
                Begin(OpenWithScene(fromBlack: false));
            }
            else
            {
                Settle(founding: false);
                _c.Ui.Toast("The house is forgotten. A new one begins.", UiColors.Gold);
            }

            ProgressWasReset?.Invoke();
        }

        /// <summary>Raised after "Reset all progress" has founded the new family (tests wait for it).</summary>
        public event Action ProgressWasReset;

        private void DropRun()
        {
            _waiting = null;
            if (!_c.Options.Fresh) _c.Saves.ClearRun();
            Family.InTheDen = false;
            _c.Hall.DescendPage.SetWaiting(null, null);
        }

        /// <summary>
        /// Plays the run in <see cref="_run"/> to its end: a new one from its
        /// start, a continued one from where its snapshot stood.
        /// </summary>
        private IEnumerator PlayRun(RunPending pending)
        {
            _savedPending = RunPending.None;
            LastSnapshot = null;
            Family.InTheDen = true;
            _run.FloorStarted += plan => _presenter.EnterFloor(plan.Floor);
            _run.FloorStarted += plan => _presenter.Speech.Expect(_run, plan.Floor);
            _presenter.Tutorial = !Family.TutorialDone;
            _presenter.LessonsOn = _autopilot == null || _c.Options.Lessons;
            _presenter.Speech.Patient = _autopilot == null;
            // The run first, so the encounter's view exists before the duel speaks about it (a Haunted ghost strikes as it starts).
            _presenter.BindRun(_run, _runHeir);
            _duel = new Duel(_run);
            _presenter.BindDuel(_duel);
            _c.Hud.gameObject.SetActive(true);
            _c.Hud.SetHeir(_runHeir);
            _c.Hud.SetTrick(null, false);
            _c.Hud.SetPact(_run.Pact);
            _c.Hud.SetSand(_run.SandLeft);
            _trickShown = null;
            _presenter.RefreshHero();

            switch (pending)
            {
                case RunPending.Start:
                    SaveRun(RunPending.Start);
                    _run.Start();
                    break;
                case RunPending.Descend:
                    // The stairs were already chosen: the next floor starts (and themes itself) as the dark lifts.
                    _run.Descend();
                    break;
                default:
                    // Between rooms or at the gate: the floor is dressed as it was.
                    _presenter.EnterFloor(_run.Floor);
                    break;
            }

            yield return _c.Fader.FadeIn(0.35f);
            if (pending == RunPending.Start) yield return TeachGenes();

            while (!_run.IsOver)
            {
                if (_paused)
                {
                    yield return null;
                    continue;
                }

                switch (_run.Phase)
                {
                    case RunPhase.Fighting:
                        yield return FightStep();
                        if (_run.Phase != RunPhase.Fighting) _challenges.StandTogether();
                        break;
                    case RunPhase.EventRoom:
                        yield return PlayRoom();
                        break;
                    case RunPhase.Crossroads:
                        yield return WaitHold();
                        yield return PlayEvent();
                        break;
                    case RunPhase.EnemyDefeated:
                    case RunPhase.RoomCleared:
                        SaveRun(RunPending.None);
                        yield return WaitHold();
                        yield return _presenter.ShowSpoils(SpoilsWordsUp);
                        yield return _presenter.TeachGear();
                        yield return new WaitForSeconds(0.35f);
                        if (!Family.TutorialDone) Family.TutorialDone = true;
                        // The first kill teaches the verbs: the hint goes with it, not at the end of the run.
                        _presenter.Tutorial = false;
                        _run.NextEncounter();
                        break;
                    case RunPhase.FloorCleared:
                        SaveRun(RunPending.None);
                        yield return WaitHold();
                        yield return PlaySceneWhereItFell();
                        yield return _presenter.ShowSpoils(SpoilsWordsUp);
                        yield return _presenter.TeachGear();
                        yield return FloorGate();
                        break;
                    default:
                        yield return null;
                        break;
                }
            }

            // A run that ends on a boss's fall still shows its spoils before the summary.
            yield return _presenter.ShowSpoils(SpoilsWordsUp);
            yield return Finish();
        }

        /// <summary>The challenge's judgement words (FINISHER, PERFECT…) are still on screen.</summary>
        private bool SpoilsWordsUp() => _challenges != null && _challenges.WordsShowing;

        /// <summary>
        /// The playtest switch <c>?genes=</c>: this run's heir carrying those
        /// genes instead of its own (the ones that can sit together, up to
        /// the limit). The family's heir is not changed.
        /// </summary>
        private Heir WithForcedGenes(Heir heir)
        {
            string csv = _c.Options.Genes;
            if (string.IsNullOrEmpty(csv) || heir == null) return heir;
            var genes = new List<GeneId>();
            foreach (var part in csv.Split(',', ' ', ';'))
            {
                if (genes.Count >= LineageTuning.MaxGenes) break;
                if (part.Length == 0 || !Enum.TryParse(part, true, out GeneId gene) || !Enum.IsDefined(typeof(GeneId), gene)) continue;
                if (genes.Contains(gene) || !GeneCatalog.CanJoin(gene, genes, heir.HasParent)) continue;
                genes.Add(gene);
            }

            // Kin travels along: a cadet cousin or a spouse has no parent at any generation.
            return genes.Count == 0 ? heir : new Heir(heir.Id, heir.ParentId, heir.Generation, heir.Name, heir.Class, genes, null, heir.Look, heir.Kin);
        }

        private Heir _hallShown;
        private Heir _hallShownFor;

        /// <summary>
        /// The heir by the fire as the Hall shows them: under the playtest
        /// switch <c>?genes=…&amp;hallgenes=1</c> with those genes, looks and
        /// senses both (the same object each frame, so the senses do not
        /// restart their ease); otherwise <paramref name="heir"/> itself.
        /// </summary>
        public Heir ShownInHall(Heir heir)
        {
            if (heir == null || _c == null || !_c.Options.HallGenes || string.IsNullOrEmpty(_c.Options.Genes)) return heir;
            if (!ReferenceEquals(heir, _hallShownFor))
            {
                _hallShownFor = heir;
                _hallShown = WithForcedGenes(heir);
            }

            return _hallShown;
        }

        /// <summary>The playtest switch <c>?event=</c>: every floor of this run deals that den event after its first fight.</summary>
        private void ForceEvent(Run run)
        {
            string name = _c.Options.Event;
            if (string.IsNullOrEmpty(name) || !Enum.TryParse(name, true, out DenEventId id) || !Enum.IsDefined(typeof(DenEventId), id)) return;
            try
            {
                run.ForceEvent(id);
            }
            catch (InvalidOperationException)
            {
                // Classic plays the first edition, which has no den events.
            }
        }

        /// <summary>The later genes and the senses each get their card once, the first time an heir carries one into the den.</summary>
        private IEnumerator TeachGenes()
        {
            if (_runHeir == null || !_presenter.LessonsOn) yield break;
            foreach (var lesson in DenLessons.GenesOf(_runHeir.Genes))
            {
                if (Family.HasLearned(lesson)) continue;
                yield return WaitHold();
                yield return _presenter.Teach(lesson, LessonCard.AroundWorld(Camera.main, _c.Hero.Focus, UnityEngine.Screen.height * 0.16f));
            }
        }

        /// <summary>The world for a run or the yard: the Hall folds away, the heir stands in the corridor.</summary>
        private void PrepareWorld()
        {
            _c.Dungeon.Hall.Hide(true);
            _c.Hero.Mover.gameObject.SetActive(true);
            // Back from the Hall, which stands far off to the side: a walk only moves along the corridor.
            _c.Hero.Place(_c.Hero.Z);
            _c.Hero.Mover.rotation = Quaternion.identity;
            // Worn gear shows in the modes where it counts; the yard, the daily den and the like set it aside.
            RebuildHero(_runHeir, ModeCatalog.RulesFor(_mode).GearApplies);
            _challenges.Stop();
            _step = null;
            _abilityQueued = false;
            _presenter.Clear();
            _c.Camera.Showcase = false;
            _c.Camera.FollowTarget(0.01f);
            _c.Camera.SnapToTarget();
            _c.Time.Clear();
            _segment = int.MinValue;
        }

        /// <summary>
        /// The Map Room's start floor. The Hall does not offer the choice yet,
        /// so it is <see cref="StartFloor"/> when the manor has opened that
        /// floor, else the first one it has.
        /// </summary>
        private int PickStartFloor(ModeRules rules)
        {
            if (!rules.UsesMapRoom) return 1;
            var floors = Family.StartFloors;
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i] == StartFloor) return StartFloor;
            }

            return floors.Count > 0 ? floors[0] : 1;
        }

        private IEnumerator WaitHold()
        {
            while (_presenter.Holding || _paused) yield return null;
        }

        /// <summary>
        /// One step of a fight: the bot's (or the player's queued) choice, or
        /// the next challenge of the duel played on the stage. Each verdict
        /// reaches the duel as it is judged (<see cref="OnJudged"/>); the
        /// step is completed when the challenge is over.
        /// </summary>
        private IEnumerator FightStep()
        {
            yield return WaitHold();
            if (_run.Phase != RunPhase.Fighting) yield break;

            if (_autopilot != null && _decisions < MaxDecisionsPerStep)
            {
                var move = _autopilot.Decide(_run, _duel);
                if (move != AutopilotMove.None)
                {
                    _decisions++;
                    Act(move);
                    yield return null;
                    yield break;
                }
            }

            var step = _duel.NextChallenge();
            if (step == null)
            {
                yield return null;
                yield break;
            }

            _challenges.StandApart(_c.Hero, _presenter.Enemy);
            if (_abilityQueued && step.IsHeroTurn)
            {
                _abilityQueued = false;
                if (_duel.CanUseAbility)
                {
                    UseAbility();
                    yield return null;
                    yield break;
                }
            }

            // While the enemy squares up a finger is already heard: a tap before the attack gets a word instead of silence.
            if (step.Kind == DuelStepKind.Attack && _autopilot == null) _challenges.HearEarly(true, _c.Hero, _presenter.Enemy);
            if (step.LeadIn > 0 && step.Resolved == 0) yield return new WaitForSeconds((float)step.LeadIn);
            yield return WaitHold();
            _challenges.HearEarly(false, null, null);
            if (_run.Phase != RunPhase.Fighting || step.IsComplete) yield break;

            // The first meeting with anything in this step stops the game and explains it, once the enemy stands clear of the hero.
            if (_presenter.LessonsOn) while (_challenges.SteppingApart) yield return null;
            yield return _presenter.TeachStep(step);
            if (_run.Phase != RunPhase.Fighting || step.IsComplete) yield break;

            _step = step;
            _decisions = 0;
            var context = _presenter.ContextFor(step, _autopilot?.Skill, _autopilot?.ChallengeRandom);
            _challenges.Begin(step.Challenge, context);
            _presenter.StepStarting(step);
            StepsPlayed++;
            while (_challenges.IsPlaying && _run.Phase == RunPhase.Fighting && !step.IsComplete) yield return null;

            // The fight ended mid-challenge (a fall, the last blow, a Gatekey) or the ability replaced the chain.
            if (_challenges.IsPlaying) _challenges.Stop();
            _step = null;
            if (!step.IsComplete) _duel.Complete();
        }

        /// <summary>Each verdict reaches the duel the moment it is judged, so damage, Focus and the HP bars land with the blow.</summary>
        private void OnJudged(ChallengeVerdict verdict)
        {
            var step = _step;
            if (step == null || _duel == null || step.IsComplete || _duel.Current != step) return;
            if (_challenges.Current != step.Challenge || _run.Phase != RunPhase.Fighting) return;
            _duel.Resolve(verdict);
        }

        private void Act(AutopilotMove move)
        {
            switch (move)
            {
                case AutopilotMove.DrinkHealth: DrinkHealth(); break;
                case AutopilotMove.DrinkRage: DrinkRage(); break;
                case AutopilotMove.Bargain: Bargain(); break;
                case AutopilotMove.Gatekey: Gatekey(); break;
                case AutopilotMove.Ability: UseAbility(); break;
            }
        }

        /// <summary>An event room: walk in, play its minigame, take the prize or the penalty, walk out.</summary>
        private IEnumerator PlayRoom()
        {
            var room = _run.CurrentRoom;
            var challenge = _run.OpenRoom();
            yield return _presenter.EnterRoom(room);
            while (_paused) yield return null;
            yield return _presenter.TeachRoom(room);

            var context = _presenter.RoomContext(room, _autopilot?.Skill, _autopilot?.ChallengeRandom);
            _challenges.Begin(challenge, context);
            RoomsPlayed++;
            while (_challenges.IsPlaying) yield return null;

            var verdict = challenge.Verdicts.Count > 0 ? challenge.Verdicts[0] : new ChallengeVerdict(StrikeJudgement.Late, 1);
            var result = _run.ResolveRoom(verdict);
            yield return _presenter.ShowRoomResult(result);
            if (_run.IsOver) yield break;
            yield return _presenter.LeaveRoom();
            yield return new WaitForSeconds(0.1f);
        }

        /// <summary>
        /// A den event: the card comes up, a choice is taken (by the player,
        /// or by the bot once the card has been up long enough to read), the
        /// card shows what the choice did, and CONTINUE lets the run go on.
        /// The waits are in real seconds, like the gate's, so a fast-forwarded
        /// playtest still leaves each card up long enough to be seen.
        /// </summary>
        /// <summary>How long the autopilot leaves a den event's card up before it picks, and its result before it goes on.</summary>
        public const float EventReadSeconds = 1.5f;

        public const float EventResultSeconds = 1f;

        private IEnumerator PlayEvent()
        {
            var card = _run.CurrentEvent;
            if (card == null)
            {
                yield return null;
                yield break;
            }

            _eventChoice = -1;
            _eventContinue = false;
            _c.Hud.Hint(null);
            _c.Events.Show(card);
            yield return _presenter.Teach(DenLessons.Events, null);

            float shown = 0f;
            while (_eventChoice < 0)
            {
                if (!_paused)
                {
                    shown += Time.unscaledDeltaTime;
                    if (_autopilot != null && shown >= EventReadSeconds) _eventChoice = _autopilot.ChooseEvent(_run);
                }

                yield return null;
                // A tap on a choice that has since become unavailable (it never should) is not a choice.
                if (_eventChoice >= card.Options.Count || (_eventChoice >= 0 && !card.Options[_eventChoice].Available)) _eventChoice = -1;
            }

            var result = _run.Choose(_eventChoice);
            EventsPlayed++;
            _presenter.EventResolved(result);
            _c.Events.ShowResult(card, result);

            shown = 0f;
            _eventContinue = false;
            while (!_eventContinue)
            {
                if (!_paused)
                {
                    shown += Time.unscaledDeltaTime;
                    if (_autopilot != null ? shown >= EventResultSeconds : shown >= 0.4f && _input.Confirm) _eventContinue = true;
                }

                yield return null;
            }

            _c.Events.Close();
        }

        private IEnumerator FloorGate()
        {
            yield return new WaitForSeconds(0.7f);
            yield return _presenter.WalkToStairs(NextBossName());

            if (!_run.Rules.EscapeAllowed)
            {
                // No gate in this mode (Boss Rush, the Gauntlet): straight down.
                yield return Down();
                yield break;
            }

            if (_autopilot != null)
            {
                while (_autopilot.ShouldTopUp(_run))
                {
                    if (!_run.DrinkHealthPotion().Accepted) break;
                    yield return new WaitForSeconds(0.35f);
                }
            }

            yield return _presenter.Teach(LessonCatalog.For(BasicLesson.FloorGate), null);
            // Between floors, never in a fight: the first time the next floor lies in another biome.
            if (BiomeCatalog.BiomeFor(_run.Floor + 1) != BiomeCatalog.BiomeFor(_run.Floor)) yield return _presenter.Teach(LessonCatalog.For(DiscoveryLesson.Biomes), null);
            if (_run.SpoilsCount > 0) yield return _presenter.Teach(LessonCatalog.For(DiscoveryLesson.BossSpoils), null);
            if (_run.Hero.SecondWindUsed) yield return _presenter.Teach(LessonCatalog.For(DiscoveryLesson.SecondWind), null);
            var hero = _run.Hero;
            _gateChoice = null;
            SetScreen(Screen.Gate);
            // A den event may shut this floor's gate; the pact may seal it after a boss.
            bool shut = _run.EventGateShut;
            _c.Gate.Show(_run.Floor, _run.Gold, hero.Hp, hero.MaxHp, NextBossName(), _run.ServantsMet, _run.Stats.GearFound.Count, shut);
            _c.Gate.SetPact(_run.GateToll, _run.GateSealed);
            RememberAtTheGate();
            _presenter.Speech.Expect(_run, _run.Floor + 1);
            while (_gateChoice == null)
            {
                if (_autopilot != null && !_paused && _screenFor > 1.2f) _gateChoice = !_autopilot.ShouldEscape(_run) || !_run.CanEscape;
                // A shut or sealed gate offers no way up, whatever was pressed.
                if (_gateChoice == false && !_run.CanEscape) _gateChoice = null;
                yield return null;
            }

            _c.Gate.Hide();
            _presenter.Speech.Clear();
            SetScreen(Screen.Playing);
            if (_gateChoice == true)
            {
                Click();
                yield return Down();
            }
            else
            {
                _c.Sound.Play(Sfx.Escape, 1f);
                _run.Escape();
                string toll = _run.Report.GateToll > 0 ? $"  ·  the gate took {_run.Report.GateToll}" : string.Empty;
                _c.Popups.Banner("ESCAPED!", $"{_run.Gold} gold banked{toll}", Palette.Gold, 0.8f);
            }
        }

        /// <summary>The next floor's boss took a parent of this heir, or the last of the house to fall: one line over the gate's card.</summary>
        private void RememberAtTheGate()
        {
            int next = _run.Floor + 1;
            if (_run.Rules.HeirSource != HeirSource.CurrentHeir || NextBossName() == null) return;
            _presenter.Speech.Remember(FamilyEcho.AtTheDoor(Family, _run.WakesUltimate(next) ? BossId.UltimateGalio : BossCatalog.BossFor(next), _runHeir));
        }

        /// <summary>Down the stairs: the next floor's theme is set as it starts (<see cref="Run.FloorStarted"/>).</summary>
        private IEnumerator Down()
        {
            SaveRun(RunPending.Descend);
            yield return _c.Fader.FadeOut(0.35f);
            _run.Descend();
            yield return _c.Fader.FadeIn(0.35f);
        }

        /// <summary>The boss waiting on the next floor, as the gate names it, or null.</summary>
        private string NextBossName() => _run == null ? null : BossNameFor(_run, _run.Floor + 1);

        /// <summary>What the stairs and the gate call Ultimate Galio before he is met: "… waits below", "… guards floor 18".</summary>
        public const string SecretBossName = "Something red-eyed";

        /// <summary>
        /// The name the gate gives the boss of <paramref name="floor"/>, or null
        /// for a floor or a mode without one. The secret boss is not named:
        /// when the floor would wake him (<see cref="Run.WakesUltimate"/>),
        /// the gate only says that something is down there.
        /// </summary>
        public static string BossNameFor(Run run, int floor)
        {
            if (run == null || run.IsBossRush || run.Rules.Endless || !Balance.IsBossFloor(floor)) return null;
            return run.WakesUltimate(floor) ? SecretBossName : BossCatalog.Get(BossCatalog.BossFor(floor)).Name;
        }

        // ===== Run end: the one exit point for a run =====
        private IEnumerator Finish()
        {
            var report = _run.Report;
            bool fell = report.Outcome == RunOutcome.Fallen;
            if (_challenges.IsPlaying) _challenges.Stop();
            _step = null;
            // Recorded as soon as the run ends, then the snapshot goes: a game closed during the fall
            // finds the death already written and nothing to continue (the stamp drops a stale snapshot too).
            Family.InTheDen = false;
            var summary = Record(report);
            TellPage(fell ? DescentNote.Fell : DescentNote.Escaped);
            DropRun();
            yield return new WaitForSeconds(fell ? CombatPresenter.FallSeconds : 1.0f);
            yield return WaitHold();

            _lastOutcome = fell ? "fallen" : "escaped";
            _c.Events.Close();
            _presenter.Clear();
            _c.Time.Clear();
            _c.Hud.gameObject.SetActive(false);
            SetScreen(Screen.Result);
            var end = new RunEnd
            {
                Escaped = !fell,
                Floor = report.Floor,
                GoldCarried = report.GoldCarried,
                Kills = _run.Kills,
                Killer = fell ? report.KillerName : null,
                Mode = _mode,
                Events = _run.EventsMet,
                EventGold = _run.EventGold,
                Resumes = report.Resumes,
            };
            _c.Summary.Show(end, summary, _runHeir);
            if (!fell) _c.Sound.Play(Sfx.Coin, 0.8f, 1.2f);
            // One lesson at a time: two cards at once would each wait for the other's tap.
            if (summary != null && summary.Bounties.Count > 0) yield return TeachBounty();
            yield return TeachSummary(summary);
        }

        /// <summary>The page found with this descent was opened on the summary: it counts as read in the Codex too.</summary>
        private void ReadOnTheSummary(LedgerPage page)
        {
            if (page != null && Family.Codex.Read(page.Key)) SaveNow();
            ReadAloud(page);
        }

        private LedgerPage _aloud;

        /// <summary>A ledger page is up and is read aloud where a recording exists; null hushes it.</summary>
        private void ReadAloud(LedgerPage page)
        {
            _c.Sound.Hush();
            _aloud = page;
            if (page == null) return;
            VoiceBank.When(page.VoiceId, clip =>
            {
                if (_aloud == page) _c.Sound.Speak(clip);
            });
        }

        /// <summary>
        /// The gear lessons the end of a run brings the first time: gear left
        /// on a body, and worn gear that broke. Each waits for its line to
        /// arrive on the summary and points at it.
        /// </summary>
        public IEnumerator TeachSummary(RunSummary summary)
        {
            if (summary == null || !_presenter.LessonsOn) yield break;
            var body = LessonCatalog.For(GearLesson.Body);
            var durability = LessonCatalog.For(GearLesson.Durability);
            bool teachBody = _c.Summary.BodyRow != null && !Family.HasLearned(body);
            bool teachBroke = _c.Summary.BrokeRow != null && !Family.HasLearned(durability);
            if (!teachBody && !teachBroke) yield break;
            yield return new WaitForSecondsRealtime(2.2f);
            if (!_c.Summary.Visible) yield break;
            if (teachBody && _c.Summary.BodyRow != null) yield return _presenter.Teach(body, LessonCard.AroundUi(_c.Summary.BodyRow, 10f));
            if (teachBroke && _c.Summary.Visible && _c.Summary.BrokeRow != null) yield return _presenter.Teach(durability, LessonCard.AroundUi(_c.Summary.BrokeRow, 10f));
        }

        /// <summary>The first bounty paid: its lesson, with the summary's bounty line in the spotlight.</summary>
        private IEnumerator TeachBounty()
        {
            if (!_presenter.LessonsOn || Family.HasLearned(LessonCatalog.For(PactLesson.Bounty))) yield break;
            yield return new WaitForSecondsRealtime(1.8f);
            if (_c.Summary.Visible && _c.Summary.BountyRow != null)
                yield return _presenter.Teach(LessonCatalog.For(PactLesson.Bounty), LessonCard.AroundUi(_c.Summary.BountyRow, 10f));
        }

        /// <summary>
        /// ============================================================
        /// CORE INTEGRATION POINT: RunReport.
        /// The run keeps its own <see cref="RunReport"/> (<see cref="Run.Report"/>):
        /// outcome, floor, gold carried, the killer's name, and the full
        /// stats (enemies met and defeated, bosses by id, shades laid to rest,
        /// perfects, parries, patterns, minigames, bargains, seconds). It is
        /// recorded on the family here, which saves through the family's
        /// Changed hook (<see cref="SaveService"/>); the summary, the tree and
        /// the picker all read the RunSummary.
        /// ============================================================
        /// </summary>
        private RunSummary Record(RunReport report)
        {
            if (_mode == GameModeId.DailyDen && report.DailyDate == 0) report.DailyDate = DescendPage.TodayKey(Family);
            LastReport = report;
            LastSummary = null;
            try
            {
                LastSummary = Family.Record(report);
                // The house has a past now: the browser is asked to keep it (GaliosDenKeep.jslib asks a player at most once).
                if (_autopilot == null && !_c.Options.Fresh) DeviceFiles.Current.AskToKeep();
                SubmitBoards(LastSummary);
            }
            catch (InvalidOperationException exception)
            {
                // A Bloodline run recorded while children wait (should not happen: the Hall routes to the picker).
                Debug.LogWarning("Galio's Den: run not recorded on the family. " + exception.Message);
            }

            return LastSummary;
        }
        // ===== end of the integration point =====

        /// <summary>The browser page adds the descent to the day's totals. A machine's run and the developer house are left out.</summary>
        private void TellPage(string ending)
        {
            if (_run == null || _runHeir == null || _autopilot != null || _c.Options.Dev || _c.Options.Fresh) return;
            WebBridge.RunEnded(DescentNote.Of(_mode, _runHeir.Class, _run.Floor, ending));
        }

        /// <summary>
        /// Sends the run's new bests to the online boards when there are any
        /// (the local boards already kept them in the family's save). Offline,
        /// the entries wait in the family's outbox for the next try.
        /// </summary>
        private void SubmitBoards(RunSummary summary)
        {
            if (summary == null) return;
            var boards = LiveBoards.For(Family);
            if (!boards.HasRemote) return;
            boards.Flush();
            foreach (var move in summary.Live.Boards)
            {
                if (move.NewBest) boards.Submit(move.Entry, null);
            }
        }

        // ---------- The Training Yard ----------

        /// <summary>
        /// Practice on a sparring partner: each pattern the family has met
        /// (Strike and Heavy before any), its rule line always shown, then a
        /// slash chain. Nothing is at stake; only the codex learns.
        /// </summary>
        private IEnumerator Practice(ulong seed)
        {
            var random = new SeededRandom(seed);
            var profile = Family.BuildProfile(_runHeir, GameModeId.TrainingYard);
            var partner = NextSparringEnemy ?? EncounterFactory.CreateEnemy(1, 1, 0, 0, random);
            NextSparringEnemy = null;
            _presenter.Spar(partner, _runHeir, profile);
            _c.Hud.gameObject.SetActive(true);
            _c.Hud.SetHeir(_runHeir);
            _c.Hud.SetTrick(null, false);
            yield return _c.Fader.FadeIn(0.35f);

            var report = new RunReport { Mode = GameModeId.TrainingYard, Outcome = RunOutcome.Escaped };
            var context = new PatternContext(Balance.WindupSeconds(1), profile.PatternSpeedScale, profile.Timing, 1);
            foreach (var pattern in PracticePatterns())
            {
                yield return WaitHold();
                var challenge = PatternFactory.Create(pattern, context, random);
                _challenges.Begin(challenge, _presenter.PracticeContext(pattern, profile, _autopilot?.Skill, _autopilot?.ChallengeRandom));
                while (_challenges.IsPlaying) yield return null;
                if (!report.Stats.PatternsMet.Contains(pattern)) report.Stats.PatternsMet.Add(pattern);
                if (AllPerfect(challenge) && !report.Stats.PatternsPerfected.Contains(pattern)) report.Stats.PatternsPerfected.Add(pattern);
                yield return new WaitForSeconds(0.6f);
            }

            var chain = PatternFactory.CreateAttackChain(Duel.ChainStyleFor(profile), context, random);
            _challenges.Begin(chain, _presenter.PracticeContext(null, profile, _autopilot?.Skill, _autopilot?.ChallengeRandom));
            while (_challenges.IsPlaying) yield return null;

            Record(report);
            _c.Popups.Banner("PRACTICE DONE", "The den will not be so patient", Palette.Gold, 1.0f);
            yield return new WaitForSeconds(1.4f);
            yield return ToHall();
        }

        /// <summary>Up to five met patterns, in the catalog's order; Strike and Heavy for a family that has met none.</summary>
        private IEnumerable<PatternId> PracticePatterns()
        {
            var codex = Family.Codex;
            int count = 0;
            foreach (PatternId pattern in Enum.GetValues(typeof(PatternId)))
            {
                if (pattern == PatternId.WeakSpot || !codex.HasSeen(pattern)) continue;
                count++;
                yield return pattern;
                if (count == 5) yield break;
            }

            if (count > 0) yield break;
            yield return PatternId.Strike;
            yield return PatternId.Heavy;
        }

        private static bool AllPerfect(Challenge challenge)
        {
            var verdicts = challenge.Verdicts;
            if (verdicts.Count == 0) return false;
            for (int i = 0; i < verdicts.Count; i++)
            {
                if (verdicts[i].Judgement != StrikeJudgement.Perfect) return false;
            }

            return true;
        }

        /// <summary>The summary screen's Continue for <paramref name="summary"/>: back to the Hall, with the credits first when the run ended the saga.</summary>
        public void ContinueAfter(RunSummary summary) => Begin(AfterSummary(summary));

        private IEnumerator AfterSummary(RunSummary summary)
        {
            Click();
            yield return _c.Fader.FadeOut(0.3f);
            _c.Summary.Hide();
            _challenges.Leave();
            _step = null;
            _run = null;
            _duel = null;
            if (!Application.isEditor) CodexPhotos.Shared.WarmUp(null, things: true);
            EnterHall(instant: true);
            WarmPages();
            yield return PlayDueScenes(summary);
            if (Family.NeedsHeir)
            {
                SetScreen(Screen.Growth);
                _c.Hall.ShowGrowth(summary?.Chronicle);
                yield return _c.Fader.FadeIn(0.4f);
            }
            else
            {
                ShowHall(HallTab.Descend);
                yield return _c.Fader.FadeIn(0.35f);
            }
        }

        // ---------- The credits ----------

        /// <summary>
        /// The credits a finished run and the scenes just played call for, or
        /// null for none: the whole sequence the first time the saga ends (the
        /// First Keeper falls), once per save, and the short reprise when the
        /// secret boss falls for the first time. The autopilot never rolls
        /// them, so automated runs cannot stall.
        /// </summary>
        public CreditsKind? CreditsFor(RunSummary summary, IReadOnlyCollection<SceneId> played = null)
        {
            if (_autopilot != null) return null;
            return Scenes.CreditsAfter(Family, summary, played);
        }

        /// <summary>
        /// Rolls the credits over the Hall and waits until they are left. The
        /// track plays once through and carries on afterwards (see
        /// <see cref="MusicPlayer.PlayOnce"/>). From black (after a run) they
        /// fade up out of it and back into it; from the Hall they simply open.
        /// </summary>
        private IEnumerator RollCredits(CreditsKind kind, bool fromBlack)
        {
            if (kind == CreditsKind.Ending) Family.CreditsSeen = true;
            _c.Hall.Hide();
            _c.Camera.Showcase = false;
            _c.Camera.SnapTo(CreditsPose(0f));
            _c.Sound.Music?.PlayOnce(MusicKeys.Credits);
            var music = _c.Sound.Music;
            _c.Credits.Show(Family, kind, music != null && music.HasTrack(MusicKeys.Credits) ? music.TitleOf(MusicKeys.Credits) : null);
            if (fromBlack) yield return _c.Fader.FadeIn(0.8f);
            while (_c.Credits.Open) yield return null;
            if (fromBlack)
            {
                yield return _c.Fader.FadeOut(0.4f);
                _c.Camera.SnapTo(MenuPose);
            }
            else
            {
                _c.Camera.GoTo(MenuPose, Family.ReducedMotion ? 0.01f : 1.2f);
            }
        }

        /// <summary>The Settings sheet's Credits row: the whole sequence again, then the Hall as it was.</summary>
        private IEnumerator ReplayCredits()
        {
            var tab = _c.Hall.Tab;
            bool growth = _c.Hall.InGrowth;
            yield return RollCredits(CreditsKind.Replay, fromBlack: false);
            if (growth) _c.Hall.ShowGrowth();
            else _c.Hall.Show(tab);
        }

        private static readonly Vector3[] CreditsAt =
        {
            new Vector3(-1.0f, 5.45f, -15.75f), new Vector3(0.3f, 2.3f, -5.6f), new Vector3(2.4f, 1.5f, -1.4f),
            new Vector3(-4.8f, 1.9f, 2.2f), new Vector3(-0.5f, 3.6f, -9.5f),
        };

        private static readonly Vector3[] CreditsLook =
        {
            new Vector3(-1.2f, 0f, 2.65f), new Vector3(-0.7f, 2.9f, 6f), new Vector3(-0.75f, 0.9f, 1.1f),
            new Vector3(-1.45f, 2.6f, 8.8f), new Vector3(-0.9f, 1.6f, 2.5f),
        };

        private static readonly float[] CreditsFov = { 40.5f, 54f, 44f, 48f, 46f };

        /// <summary>
        /// The camera's drift through the Hall over the credits (0 to 1): it
        /// starts on the menu's framing, passes the banners, the fire and the
        /// den's mouth, and settles wide behind the heir for the last words.
        /// Allocation-free: it runs every frame.
        /// </summary>
        public CameraPose CreditsPose(float t)
        {
            var hall = _c.Dungeon.Hall.transform;
            float scaled = Mathf.Clamp01(t) * (CreditsAt.Length - 1);
            int i = Mathf.Min(CreditsAt.Length - 2, Mathf.FloorToInt(scaled));
            float f = scaled - i;
            f = f * f * f * (f * (f * 6f - 15f) + 10f);
            var position = Vector3.Lerp(CreditsAt[i], CreditsAt[i + 1], f);
            var focus = Vector3.Lerp(CreditsLook[i], CreditsLook[i + 1], f);
            return new CameraPose(hall.TransformPoint(position), hall.TransformPoint(focus), Mathf.Lerp(CreditsFov[i], CreditsFov[i + 1], f), MenuAspect);
        }

        private IEnumerator ToHall()
        {
            Click();
            _c.Summary.Hide();
            _c.Gate.Hide();
            _c.Events.Close();
            _c.Picker.Hide();
            yield return _c.Fader.FadeOut(0.25f);
            _challenges.Leave();
            _step = null;
            _abilityQueued = false;
            _presenter.Clear();
            _c.Time.Clear();
            _run = null;
            _duel = null;
            _c.Hud.gameObject.SetActive(false);
            EnterHall(instant: true);
            ShowHall(HallTab.Descend);
            yield return _c.Fader.FadeIn(0.3f);
        }

        // ---------- The heir picker ----------

        private IEnumerator ToPicker()
        {
            if (!Family.NeedsHeir)
            {
                ShowHall(HallTab.Descend);
                yield break;
            }

            SetScreen(Screen.Picker);
            _c.Hall.Hide();
            _c.Ui.Play(UiCue.Reveal);
            _c.Hero.Mover.gameObject.SetActive(false);
            _c.Camera.GoTo(PickerFraming(), Family.ReducedMotion ? 0.01f : 1.1f);
            if (Family.Bloodline.PendingOffer.Count > 0)
            {
                // An old save stopped mid-choice among offered children: finish it the old way.
                var offer = Family.Bloodline.PendingOffer;
                BuildChildren(offer);
                _c.Picker.Show(Family, offer, false);
            }
            else
            {
                // Who goes down? The living family; those who may go stand in the Hall.
                var people = HeirChoice.LineUp(Family);
                int ready = Family.Candidates.Count;
                var standing = new List<Heir>(ready);
                for (int i = 0; i < ready && i < people.Count; i++) standing.Add(people[i]);
                BuildChildren(standing);
                _c.Picker.ShowLiving(Family, people, HeirChoice.Strongest(Family));
            }

            yield return null;
        }

        private void BuildChildren(IReadOnlyList<Heir> offer)
        {
            ClearChildren();
            var hall = _c.Dungeon.Hall;
            int count = Mathf.Min(offer.Count, hall.ChildSpots.Length);
            for (int i = 0; i < count; i++)
            {
                var spot = hall.ChildSpots[SpotFor(i, count)];
                var child = offer[i];
                var parent = Family.Bloodline.ParentOf(child) ?? child;
                var model = _c.Cast.Heroes.Build(spot, child.Class, child.Genes, child.Look, parent.Look);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 0.86f;
                _children.Add(model);
            }
        }

        /// <summary>Children stand in the middle spots first, so three children fill places 1-3, not 0-2.</summary>
        private static int SpotFor(int index, int count)
        {
            int first = Mathf.Max(0, (HallView.ChildCount - count) / 2);
            return Mathf.Clamp(first + index, 0, HallView.ChildCount - 1);
        }

        private void ClearChildren()
        {
            foreach (var child in _children)
            {
                if (child != null) Destroy(child.gameObject);
            }

            _children.Clear();
        }

        private void Reroll()
        {
            if (!Family.CanReroll) return;
            var offer = Family.RerollChildren(_nursery);
            _c.Sound.Play(Sfx.Feint, 0.7f);
            BuildChildren(offer);
            _c.Picker.Show(Family, offer, false);
        }

        private IEnumerator Choose(int index)
        {
            var person = _c.Picker.People != null && index >= 0 && index < _c.Picker.People.Count ? _c.Picker.People[index] : null;
            bool legacy = Family.Bloodline.PendingOffer.Count > 0;
            if (!legacy && (person == null || Family.CheckSend(person) != SendCheck.Ok)) yield break;
            var heir = legacy ? Family.ChooseHeir(index) : Family.SendDown(person);
            _c.Dungeon.Hall.LightChild(-1);
            _c.Sound.Play(Sfx.FloorClear, 0.7f);
            _c.Picker.Hide();
            EnterHall(instant: false);
            ShowHall(HallTab.Descend);
            _c.Ui.Toast(legacy ? heir.Title + " leads the family" : heir.Title + " goes down next", UiColors.Gold, high: true);
            yield return null;
        }

        // ---------- Actions ----------

        private void DrinkHealth()
        {
            if (_run == null || _paused) return;
            var result = _run.DrinkHealthPotion();
            if (!result.Accepted) _presenter.Refused(result.Refusal);
            else SaveRun(RunPending.None);
        }

        private void DrinkRage()
        {
            if (_run == null || _paused) return;
            var result = _run.DrinkRagePotion();
            if (!result.Accepted) _presenter.Refused(result.Refusal);
            else SaveRun(RunPending.None);
        }

        /// <summary>The ability button: used now on the hero's turn, or held for it.</summary>
        private void RequestAbility()
        {
            if (_run == null || _duel == null || _paused || _run.Phase != RunPhase.Fighting) return;
            if (!_run.Hero.AbilityReady)
            {
                _c.Sound.Play(Sfx.Click, 0.6f, 0.7f);
                return;
            }

            if (_duel.CanUseAbility)
            {
                UseAbility();
                return;
            }

            _abilityQueued = true;
            _presenter.AbilityQueued();
        }

        private void UseAbility()
        {
            if (_duel == null || !_duel.CanUseAbility) return;
            _abilityQueued = false;
            _duel.UseAbility();
        }

        /// <summary>The trick button: a bargain with a wounded boss, or the Gatekey past anything else.</summary>
        private void RequestTrick()
        {
            if (_run == null || _paused || _run.Phase != RunPhase.Fighting) return;
            if (_run.CanBargain) Bargain();
            else if (_run.CanUseGatekey) Gatekey();
        }

        private void Bargain()
        {
            if (_run == null || !_run.CanBargain) return;
            int cost = _run.BargainCost;
            _run.Bargain();
            _presenter.Passed(true, cost);
        }

        private void Gatekey()
        {
            if (_run == null || !_run.CanUseGatekey) return;
            _run.UseGatekey();
            _presenter.Passed(false, 0);
        }

        private void PauseGame()
        {
            if (_paused || (_screen != Screen.Playing && _screen != Screen.Gate)) return;
            _paused = true;
            _c.Time.Paused = true;
            // The stage draws over every canvas; hide it (and its input) under the pause sheet.
            _challenges.Stage.Canvas.enabled = false;
            _challenges.Gestures.Listening = false;
            _c.Pause.Show();
            Click();
            KeepAwake();
        }

        /// <summary>The pad in the player's hands went away (a flat battery, a pulled cable): the fight waits.</summary>
        private void OnPadLost()
        {
            if (_autopilot != null || LessonCard.AnyShowing) return;
            bool stops = !_paused && (_screen == Screen.Playing || _screen == Screen.Gate);
            PauseGame();
            if (stops) _c.Ui.Toast("Controller disconnected. The fight waits for you.");
        }

        private SatchelSheet _satchel;
        private bool _satchelOpen;

        /// <summary>The list of carried gear, once the satchel has been opened (tests read it).</summary>
        public SatchelSheet Satchel => _satchel;

        /// <summary>The satchel on the HUD was tapped: the fight waits while the carried gear is read.</summary>
        private void OpenSatchel()
        {
            if (_run == null || _paused || _screen != Screen.Playing) return;
            if (_satchel == null)
            {
                _satchel = SatchelSheet.Create(_c.Ui);
                _satchel.Closed += CloseSatchel;
            }

            _paused = true;
            _satchelOpen = true;
            _c.Time.Paused = true;
            // The stage draws over every canvas; hide it (and its input) under the list, as the pause sheet does.
            _challenges.Stage.Canvas.enabled = false;
            _challenges.Gestures.Listening = false;
            _satchel.Open(_run.Stats.GearFound);
        }

        private void CloseSatchel()
        {
            if (!_satchelOpen) return;
            _satchelOpen = false;
            _paused = false;
            _c.Time.Paused = false;
            _challenges.Stage.Canvas.enabled = true;
            _challenges.Gestures.Listening = _challenges.IsPlaying && !_challenges.Autopiloting;
        }

        private void Resume()
        {
            if (_satchelOpen)
            {
                _satchel.Close();
                return;
            }

            if (!_paused) return;
            _paused = false;
            _c.Time.Paused = false;
            _challenges.Stage.Canvas.enabled = true;
            _challenges.Gestures.Listening = _challenges.IsPlaying && !_challenges.Autopiloting;
            _c.Pause.Hide();
            Click();
            KeepAwake();
        }

        private void Click() => _c.Sound.Play(Sfx.Click, 0.5f);

        private void PlayCue(UiCue cue)
        {
            switch (cue)
            {
                case UiCue.Click: _c.Sound.Play(Sfx.Click, 0.5f); break;
                case UiCue.Tab: _c.Sound.Play(Sfx.Tab, 0.45f); break;
                case UiCue.Buy: _c.Sound.Play(Sfx.Coin, 0.9f); break;
                case UiCue.Deny: _c.Sound.Play(Sfx.Click, 0.6f, 0.7f); break;
                case UiCue.Reveal: _c.Sound.Play(Sfx.Reveal, 0.45f); break;
                case UiCue.Coin: _c.Sound.Play(Sfx.Coin, 0.7f, 1.1f); break;
                case UiCue.Unlock: _c.Sound.Play(Sfx.FloorClear, 0.6f); break;
                case UiCue.Toggle: _c.Sound.Play(Sfx.Toggle, 0.45f); break;
                case UiCue.Deed: _c.Sound.Play(Sfx.DeedDone, 0.7f, 1f, 0f); break;
                case UiCue.Gift: _c.Sound.Play(Sfx.GiftClaimed, 0.7f, 1f, 0f); break;
                case UiCue.RankUp: _c.Sound.Play(Sfx.RankUp, 0.8f, 1f, 0f); break;
                case UiCue.Overtaken: _c.Sound.Play(Sfx.Overtaken, 0.6f, 1f, 0f); break;
                case UiCue.Swear: _c.Sound.Play(Sfx.Swear, 0.7f); break;
                case UiCue.Bounty: _c.Sound.Play(Sfx.Bounty, 0.8f); break;
                case UiCue.Wedding: _c.Sound.Play(Sfx.Wedding, 0.8f); break;
                case UiCue.Birth: _c.Sound.Play(Sfx.Birth, 0.7f); break;
                case UiCue.Toll: _c.Sound.Play(Sfx.Toll, 0.6f); break;
                case UiCue.Page: _c.Sound.Play(Sfx.Page, 0.6f); break;
                case UiCue.Equip: _c.Sound.Play(Sfx.Equip, 0.8f); break;
                case UiCue.Repair: _c.Sound.Play(Sfx.Repair, 0.8f); break;
                case UiCue.LevelUp: _c.Sound.Play(Sfx.LevelUp, 0.85f); break;
                case UiCue.Shards: _c.Sound.Play(Sfx.Shards, 0.7f); break;
                case UiCue.PackTear: _c.Sound.Play(Sfx.PackTear, 0.85f); break;
                case UiCue.GearDrop:
                case UiCue.ShrineBuild:
                case UiCue.ShrineReveal:
                case UiCue.Shiny:
                    PlayCue(cue, 0);
                    break;
            }
        }

        /// <summary>Semitones above a sound's written pitch for each step of rarity: a climb through the Hicaz scale to the octave.</summary>
        private static readonly int[] RarityClimb = { 0, 4, 7, 10, 12 };

        /// <summary>The ?shiny= test switch: a shiny weapon of the asked rarity (Rare by default) and a plain copy beside it.</summary>
        private static void GrantTestShiny(Progression family, string rarityName)
        {
            if (string.IsNullOrEmpty(rarityName)) return;
            if (int.TryParse(rarityName, out _) || !System.Enum.TryParse(rarityName, true, out GearRarity rarity)) rarity = GearRarity.Rare;
            var info = GearCatalog.For(GearSlot.Weapon)[0];
            family.Receive(new GearItem(info, rarity, 0, true));
            family.Receive(new GearItem(info, rarity));
        }

        /// <summary>The cues that climb: the drop chime and the shrine's light and answer play higher at each step of rarity.</summary>
        private void PlayCue(UiCue cue, int step)
        {
            float pitch = SoundSynth.Semitone(RarityClimb[Mathf.Clamp(step, 0, RarityClimb.Length - 1)]);
            switch (cue)
            {
                case UiCue.GearDrop: _c.Sound.Play(Sfx.GearDrop, 0.6f + 0.08f * step, pitch, 0f); break;
                case UiCue.ShrineBuild: _c.Sound.Play(Sfx.ShrineBuild, 0.55f, pitch, 0f); break;
                case UiCue.ShrineReveal: _c.Sound.Play(Sfx.ShrineReveal, 0.7f + 0.06f * step, pitch, 0f); break;
                case UiCue.Shiny: _c.Sound.Play(Sfx.Shiny, 0.7f + 0.07f * step, pitch, 0f); break;
                default: PlayCue(cue); break;
            }
        }

        private void ApplySettings()
        {
            bool reduced = Family.ReducedMotion;
            _c.Camera.ReducedMotion = reduced;
            _c.Time.ReducedMotion = reduced;
            _c.Fx.ReducedMotion = reduced;
            WorldAtmosphere.Calm = SceneGrade.Calm = reduced;
            _c.Popups.ReducedMotion = reduced;
            _c.Speech.ReducedMotion = reduced;
            _c.Popups.Damage.ReducedMotion = reduced;
            Motion.Reduced = reduced;
            MagicText.Reduced = reduced;
            _c.Sound.SetLevels(Family.MusicVolume, Family.EffectsVolume);
            _c.Sound.SetMuted(Muted);
            _c.Pause.SetSound(!Muted && (Family.MusicVolume > 0 || Family.EffectsVolume > 0));
            if (_c.Settings.Open) _c.Settings.ShowLevels(!Muted, Family.MusicVolume, Family.EffectsVolume);
            _c.Sound.VisualCues = Family.VisualCues;
            Haptics.Enabled = Family.Haptics && _autopilot == null;
        }

        private bool Muted => Family.Muted || _c.Options.Muted;

        /// <summary>The mute button of Settings and of the pause sheet. On with both sliders at zero would change nothing, so they go back to full.</summary>
        private void SetSound(bool on)
        {
            Family.Muted = !on;
            _c.Options.Muted = false; // the player's own choice ends ?muted=1
            if (on && Family.MusicVolume == 0 && Family.EffectsVolume == 0) Family.MusicVolume = Family.EffectsVolume = 100;
            ApplySettings();
        }

        private void SetLevel(Action set)
        {
            set();
            Family.Muted = false;
            _c.Options.Muted = false;
            ApplySettings();
        }

        /// <summary>"SOUND ON" on a sound game's notice: its beats are effects, so those must be heard.</summary>
        private void UnmuteFromFight()
        {
            if (Family.EffectsVolume == 0) Family.EffectsVolume = 100;
            SetSound(true);
        }

        private void OnDestroy()
        {
            GaliosDen.Game.Audio.SoundBank.UnmuteRequested -= UnmuteFromFight;
            HouseStyle.Changed -= OnHouseStyle;
            Controls.PadLost -= OnPadLost;
            if (_c != null && _c.Hall != null && _c.Hall.CodexPage != null) _c.Hall.CodexPage.SaveWanted -= SaveNow;
            WebBridge.PageHidden -= OnPageHidden;
            if (Current == this)
            {
                Current = null;
                CodexPhotos.Busy = null;
                if (_boardsAreOurs) LiveBoards.RemoteFor = null;
            }
            Haptics.Enabled = false;
            Phone.KeepAwake(false);
        }

        // ---------- The app's life on a phone ----------

        private void OnApplicationFocus(bool focused)
        {
            Phone.OnFocus(focused);
            if (!focused) Background();
        }

        /// <summary>iOS and Android pause the app for a call, the home gesture or the app switcher, and may never give it back.</summary>
        private void OnApplicationPause(bool paused)
        {
            Phone.OnPause(paused);
            if (paused && Phone.IsHandheld) Background(); // elsewhere losing focus already pauses, as it always has
        }

        /// <summary>
        /// Leaving the foreground: the run's clock stops on the pause sheet,
        /// and on a phone the family goes to disk, because the system may end
        /// a backgrounded app without another word.
        /// </summary>
        private void Background()
        {
            if (_c == null) return;
            // A lesson card already holds the fight still; a pause sheet would open underneath it.
            if (_autopilot == null && !LessonCard.AnyShowing) PauseGame();
            if (!Phone.IsHandheld) return;
            SaveNow();
            Cloud?.Leave(Time.unscaledTimeAsDouble);
        }

        private void SaveNow()
        {
            if (!_c.Options.Fresh) _c.Saves.Save(Family);
        }

        /// <summary>The phone was laid on its side: the fight stops under the card that asks for it upright, and stays on its pause sheet after.</summary>
        private void OnSideways()
        {
            Background();
            _c.Sideways.SetPaused(_paused);
        }

        /// <summary>The browser tab went to the background: pause the fight and write the save.</summary>
        private void OnPageHidden()
        {
            Background();
            FlushSaves();
            Cloud?.Leave(Time.unscaledTimeAsDouble);
        }

        /// <summary>
        /// The page is hidden or going away: the family is written again when it
        /// changed (the store flushes itself); the page then syncs IndexedDB. The descent's
        /// snapshot was already written at its last safe point and stays as it is.
        /// </summary>
        public void FlushSaves()
        {
            if (_c == null || _c.Options.Fresh) return;
            SaveNow();
        }

        /// <summary>Back with nothing left to close: save, then hand the screen to the home screen. The app is not killed.</summary>
        private void LeaveApp()
        {
            SaveNow();
            Phone.LeaveApp();
        }

        // ---------- Playtest bridge ----------

        [Serializable]
        private sealed class State
        {
            public string screen;
            public bool paused;
            public bool autopilot;
            public int floor;
            public int slot;
            public int gold;
            public int hp;
            public int maxHp;
            public int healthPotions;
            public int ragePotions;
            public string enemy;
            public int enemyHp;
            public string duel;
            public string phase;
            public string step;
            public string room;
            public int focus;
            public int focusNeeded;
            public bool abilityReady;
            public int phaseBanners;
            public int steps;
            public int kills;
            public int wallet;
            public int best;
            public int runs;
            public string lastOutcome;
            public float fps;
            public float frameP95Ms;
            public string family;
            public int generation;
            public string heir;
            public string heirClass;
            public bool needsHeir;
            public string mode;
            public string tab;
            public int children;
            public string language;
            public bool naming;
            public bool eventUp;
            public string eventId;
            public int eventChoices;
            public bool eventResult;
            public int eventsMet;
            public bool gateSealed;
            public string elite;
            public bool runWaiting;
            public string runWhere;
            public int resumes;
            public int snapshots;
            public bool dev;
            public int people;
        }

        private readonly State _state = new State();
        private bool? _watched;

        private void Publish()
        {
            // window.galiosDen is for playtests: a plain visit builds none of this text.
            if (!_watched.HasValue) _watched = Application.isEditor || WebBridge.Parameters().Count > 0;
            if (!_watched.Value) return;
            var state = _state;
            var bloodline = Family.Bloodline;
            state.screen = _screen.ToString();
            state.paused = _paused;
            state.autopilot = _autopilot != null;
            state.wallet = Family.Wallet;
            state.dev = _c.Options.Dev;
            state.people = bloodline.All.Count;
            state.best = Family.BestScore;
            state.runs = Family.Runs;
            state.lastOutcome = _lastOutcome;
            state.fps = Mathf.Round(_c.Frames.AverageFps * 10f) / 10f;
            state.frameP95Ms = Mathf.Round(_c.Frames.P95Milliseconds * 10f) / 10f;
            state.duel = _duel != null ? _duel.Turn.ToString() : "None";
            state.phase = _run != null ? _run.Phase.ToString() : "None";
            state.step = _duel != null && _duel.Current != null ? _duel.Current.ToString() : string.Empty;
            state.room = _run != null && _run.CurrentRoom != null && _run.Phase == RunPhase.EventRoom ? _run.CurrentRoom.Info.RoomName : string.Empty;
            state.phaseBanners = _presenter.PhaseBanners;
            state.steps = StepsPlayed;
            state.enemy = string.Empty;
            state.elite = string.Empty;
            state.enemyHp = 0;
            state.family = bloodline.FamilyName;
            state.generation = bloodline.Generation;
            state.heir = bloodline.Current.Title;
            state.heirClass = bloodline.Current.ClassInfo.Name;
            state.needsHeir = Family.NeedsHeir;
            state.mode = _mode.ToString();
            state.tab = _c.Hall.Tab.ToString();
            state.children = Family.NeedsHeir ? bloodline.PendingOffer.Count : 0;
            state.language = Family.Language;
            state.naming = _c.HouseName.Open;
            state.floor = 0;
            state.slot = 0;
            state.gold = 0;
            state.hp = 0;
            state.maxHp = 0;
            state.healthPotions = 0;
            state.ragePotions = 0;
            state.kills = 0;
            state.focus = 0;
            state.focusNeeded = 0;
            state.abilityReady = false;
            state.eventUp = _c.Events.Visible;
            state.eventId = _c.Events.Visible && _c.Events.EventId.HasValue ? _c.Events.EventId.Value.ToString() : string.Empty;
            state.eventChoices = _c.Events.Visible ? _c.Events.ChoiceCount : 0;
            state.eventResult = _c.Events.Visible && _c.Events.ShowingResult;
            state.eventsMet = 0;
            state.gateSealed = false;
            state.runWaiting = _waiting != null;
            state.runWhere = _waiting != null ? DescendPage.WhereOf(_waiting) : string.Empty;
            state.resumes = _run != null ? _run.Resumes : LastReport?.Resumes ?? 0;
            state.snapshots = _snapshots;
            if (_run != null)
            {
                state.eventsMet = _run.EventsMet;
                state.gateSealed = _run.GateSealed || _run.EventGateShut;
                state.floor = _run.Floor;
                state.slot = _run.Slot;
                state.gold = _run.Gold;
                state.hp = _run.Hero.Hp;
                state.maxHp = _run.Hero.MaxHp;
                state.healthPotions = _run.Hero.HealthPotions;
                state.ragePotions = _run.Hero.RagePotions;
                state.kills = _run.Kills;
                state.focus = _run.Hero.Focus;
                state.focusNeeded = _run.Hero.FocusNeeded;
                state.abilityReady = _run.Hero.AbilityReady;
                if (_run.Current != null)
                {
                    state.enemy = _run.Current.Enemy.Name;
                    state.elite = _run.Current.IsElite && _run.Current.EliteTrait.HasValue ? _run.Current.EliteTrait.Value.ToString() : string.Empty;
                    state.enemyHp = _run.Current.Enemy.Hp;
                }
            }

            WebBridge.Publish(JsonUtility.ToJson(state));
        }
    }
}
