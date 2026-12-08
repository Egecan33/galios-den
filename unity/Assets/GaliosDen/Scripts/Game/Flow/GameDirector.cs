using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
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
    /// <see cref="Run"/> and its <see cref="Duel"/>, feeds them input (or the
    /// autopilot) and frame time, and asks the presenter to show what
    /// happened.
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
        }

        private readonly PlayerInput _input = new PlayerInput();
        private readonly List<HeroModel> _children = new List<HeroModel>();
        private readonly List<string> _enemiesMet = new List<string>();
        private GameContext _c;
        private CombatPresenter _presenter;
        private Autopilot _autopilot;
        private Run _run;
        private Duel _duel;
        private Encounter _lastEncounter;
        private Screen _screen;
        private bool _paused;
        private bool? _gateChoice;
        private Coroutine _flow;
        private int _segment = int.MinValue;
        private float _publishIn;
        private float _screenSince;
        private int _runIndex;
        private string _lastOutcome = string.Empty;
        private GameModeId _mode = GameModeId.Bloodline;
        private Heir _runHeir;
        private IRandom _nursery;
        private bool _founding;

        private Progression Family => _c.Progression;

        public void Initialise(GameContext context, bool founding)
        {
            _c = context;
            _founding = founding;
            _presenter = new CombatPresenter(context, this);
            _autopilot = Autopilot.Create(context.Options.Autopilot, context.Options.Seed ?? Autopilot.SeedFromClock());
            _nursery = new SeededRandom((context.Options.Seed ?? Autopilot.SeedFromClock()) ^ 0x5EEDF00Dul);

            var family = context.Progression;
            family.Changed += () =>
            {
                if (!context.Options.Fresh) context.Saves.Save(family);
                if (context.Hall.Visible) context.Hall.Refresh();
            };

            context.Ui.Cue += PlayCue;
            context.Hall.Bind(family);
            context.Hall.Descend += mode => Begin(StartRun(mode));
            context.Hall.ChooseHeir += () => Begin(ToPicker());
            context.Hall.GrowthContinue += () => Begin(ToPicker());
            context.Hall.OpenSettings += () => context.Settings.Show(!family.Muted, family.ReducedMotion);
            context.Hall.DescendPage.HeirTapped += heir => context.Hall.FamilyPage.OpenCard(heir);
            context.Settings.SoundChanged += on =>
            {
                family.Muted = !on;
                ApplySettings();
            };
            context.Settings.ReducedMotionChanged += on =>
            {
                family.ReducedMotion = on;
                ApplySettings();
            };

            context.Picker.Selected += index => context.Dungeon.Hall.LightChild(SpotFor(index, family.Bloodline.PendingOffer.Count));
            context.Picker.Chosen += index => Begin(Choose(index));
            context.Picker.Reroll += Reroll;
            context.Summary.Continue += () => Begin(AfterSummary());

            context.Gate.Descend += () => _gateChoice = true;
            context.Gate.Escape += () => _gateChoice = false;
            context.Pause.Resume += Resume;
            context.Pause.Abandon += () =>
            {
                Resume();
                Begin(ToHall());
            };
            context.Hud.PausePressed += PauseGame;
            context.Hud.HealthPressed += DrinkHealth;
            context.Hud.RagePressed += DrinkRage;

            ApplySettings();
            context.Hud.gameObject.SetActive(false);
            context.Fader.SetBlack(1);
            EnterHall(instant: true);
            ShowHall(HallTab.Descend);
            if (founding) context.Hall.Founding(family.Bloodline.FamilyName, family.Bloodline.Founder.Title);
            StartCoroutine(context.Fader.FadeIn(0.8f));
        }

        // ---------- Frame ----------

        private void Update()
        {
            _c.Fx.Tick();
            _input.Poll();

            int segment = Mathf.FloorToInt(_c.Hero.Z / 4f);
            if (segment != _segment && (_screen == Screen.Playing || _screen == Screen.Gate))
            {
                _segment = segment;
                _c.Dungeon.Follow(_c.Hero.Z);
            }

            if (_input.Pause && (_screen == Screen.Playing || _screen == Screen.Gate))
            {
                if (_paused) Resume();
                else PauseGame();
            }

            if (!_paused)
            {
                switch (_screen)
                {
                    case Screen.Playing:
                        Fight();
                        break;
                    case Screen.Hall:
                        if (_flow == null && (_input.Confirm || AutopilotWaited(1.5f))) _c.Hall.PressDescend();
                        break;
                    case Screen.Gate:
                        if (_input.Confirm) _gateChoice = true;
                        break;
                    case Screen.Result:
                        if (_flow == null && (_input.Confirm || AutopilotWaited(3f))) _c.Summary.ContinueButton.Press();
                        break;
                    case Screen.Growth:
                        if (_flow == null && (_input.Confirm || AutopilotWaited(2f))) Begin(ToPicker());
                        break;
                    case Screen.Picker:
                        if (_flow == null && (_input.Confirm || AutopilotWaited(1.5f))) _c.Picker.Choose();
                        break;
                }
            }

            _publishIn -= Time.unscaledDeltaTime;
            if (_publishIn <= 0)
            {
                _publishIn = 0.25f;
                Publish();
            }
        }

        private void Fight()
        {
            if (_run == null) return;
            if (_run.Current != _lastEncounter)
            {
                _lastEncounter = _run.Current;
                if (_lastEncounter != null) _enemiesMet.Add(_lastEncounter.Enemy.Definition.Id);
            }

            if (_run.Phase == RunPhase.Fighting)
            {
                _duel.Advance(Time.deltaTime);
                if (_autopilot != null)
                {
                    if (_autopilot.ShouldDrinkHealth(_run)) DrinkHealth();
                    if (_autopilot.ShouldDrinkRage(_run)) DrinkRage();
                    if (_autopilot.ShouldTap(_duel)) _duel.Tap();
                }
                else
                {
                    if (_input.Strike) _duel.Tap();
                    if (_input.Health) DrinkHealth();
                    if (_input.Rage) DrinkRage();
                }
            }

            _presenter.Tick();
        }

        private bool AutopilotWaited(float seconds) => _autopilot != null && Time.unscaledTime - _screenSince > seconds;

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
            _screenSince = Time.unscaledTime;
        }

        /// <summary>The Hall in 3D: the heir by the fire, the crest on the banners, the camera on its pose.</summary>
        private void EnterHall(bool instant)
        {
            var hall = _c.Dungeon.Hall;
            hall.Show(instant);
            var bloodline = Family.Bloodline;
            hall.SetCrestColor(HeroLooks.Crest(bloodline.Current.Look));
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
            if (instant) _c.Camera.SnapTo(MenuPose());
            else _c.Camera.GoTo(MenuPose());
        }

        /// <summary>
        /// The Hall framed for the menu: the heir stands by the fire between
        /// the header and the Descend card, the den's mouth behind them.
        /// </summary>
        private CameraPose MenuPose()
        {
            var hall = _c.Dungeon.Hall.transform;
            return new CameraPose(hall.TransformPoint(new Vector3(0.7f, 0.9f, -5.9f)), hall.TransformPoint(new Vector3(0.45f, 0.36f, 0.7f)), 56f);
        }

        /// <summary>The picker framed so the children stand between the row of faces and the card.</summary>
        private CameraPose PickerFraming()
        {
            var pose = _c.Dungeon.Hall.PickerPose;
            return new CameraPose(pose.Position + new Vector3(0f, -0.4f, -0.6f), pose.Focus + new Vector3(0f, -0.95f, 0f), 54f);
        }

        private void RebuildHero(Heir heir)
        {
            var parent = Family.Bloodline.TryGet(heir.ParentId, out var p) ? p : null;
            _c.Hero.Rebuild(heir.Class, heir.Genes, heir.Look, parent?.Look);
        }

        private void ShowHall(HallTab tab)
        {
            SetScreen(Screen.Hall);
            _c.Hall.Show(tab);
        }

        // ===== Run start: the one entry point for a run (see StartRun below) =====
        private IEnumerator StartRun(GameModeId mode)
        {
            if (!Family.IsModeUnlocked(mode)) mode = GameModeId.Bloodline;
            if (mode != GameModeId.DailyDen && ModeCatalog.RulesFor(mode).HeirSource == HeirSource.CurrentHeir && Family.NeedsHeir)
            {
                yield return ToPicker();
                yield break;
            }

            _mode = mode;
            SetScreen(Screen.Playing);
            _c.Hall.Hide();
            _c.Summary.Hide();
            _c.Gate.Hide();
            yield return _c.Fader.FadeOut(0.3f);

            ulong seed = (_c.Options.Seed ?? Autopilot.SeedFromClock()) + (ulong)_runIndex++;
            _runHeir = Family.Bloodline.Current;
            if (mode == GameModeId.DailyDen)
            {
                var now = DateTime.Now;
                seed = DailyDen.SeedFor(now.Year, now.Month, now.Day);
                _runHeir = DailyDen.HeirFor(seed);
            }

            _c.Dungeon.Hall.Hide(true);
            _c.Hero.Mover.gameObject.SetActive(true);
            _c.Hero.Mover.rotation = Quaternion.identity;
            RebuildHero(_runHeir);
            _presenter.Clear();
            _presenter.EnterFloor(1);
            _c.Camera.Showcase = false;
            _c.Camera.FollowTarget(0.01f);
            _c.Camera.SnapToTarget();
            _c.Time.Clear();
            _segment = int.MinValue;
            _enemiesMet.Clear();
            _lastEncounter = null;

            // The first edition's run takes a loadout; the heir's profile gives its numbers.
            var profile = Family.BuildProfile(_runHeir, mode);
            var loadout = new HeroLoadout(profile.MaxHp, profile.StartingHealthPotions, Family.Manor.Level(BuildingId.Forge));
            _run = new Run(loadout, new SeededRandom(seed));
            _duel = new Duel(_run);
            if (_autopilot != null) _duel.WindupStarted += _ => _autopilot.OnWindup(_duel);
            _presenter.Tutorial = !Family.TutorialDone;
            _presenter.Bind(_run, _duel);
            _c.Hud.gameObject.SetActive(true);
            _c.Hud.SetHeir(_runHeir);
            _c.Hud.SetFocus(0, 0);
            _c.Hud.SetAbility(null, null, 0f);
            _c.Hud.SetFloor(1, 1, Balance.IsBossFloor(1), _c.Dungeon.Theme.Name);

            _run.Start();
            yield return _c.Fader.FadeIn(0.35f);

            while (!_run.IsOver)
            {
                switch (_run.Phase)
                {
                    case RunPhase.EnemyDefeated:
                        yield return new WaitForSeconds(0.55f);
                        if (!Family.TutorialDone) Family.TutorialDone = true;
                        _run.NextEncounter();
                        break;
                    case RunPhase.FloorCleared:
                        yield return FloorGate();
                        break;
                    default:
                        yield return null;
                        break;
                }
            }

            yield return Finish();
        }

        private IEnumerator FloorGate()
        {
            yield return new WaitForSeconds(0.7f);
            yield return _presenter.WalkToStairs();

            var hero = _run.Hero;
            _gateChoice = null;
            SetScreen(Screen.Gate);
            int next = _run.Floor + 1;
            string boss = Balance.IsBossFloor(next) ? EnemyCatalog.BossDefinition(Balance.BossFor(next)).Name : null;
            _c.Gate.Show(_run.Floor, _run.Gold, hero.Hp, hero.MaxHp, boss, _run.ServantsMet);
            while (_gateChoice == null)
            {
                if (_autopilot != null && !_paused && Time.unscaledTime - _screenSince > 1.2f) _gateChoice = _autopilot.ShouldDescend(_run);
                yield return null;
            }

            _c.Gate.Hide();
            SetScreen(Screen.Playing);
            if (_gateChoice == true)
            {
                Click();
                yield return _c.Fader.FadeOut(0.35f);
                _presenter.EnterFloor(_run.Floor + 1);
                _run.Descend();
                yield return _c.Fader.FadeIn(0.35f);
            }
            else
            {
                _c.Sound.Play(Sfx.Escape, 1f);
                _c.Popups.Banner("ESCAPED!", $"{_run.Gold} gold banked", Palette.Gold, 0.8f);
                _run.Escape();
            }
        }

        // ===== Run end: the one exit point for a run =====
        private IEnumerator Finish()
        {
            var result = _run.Result;
            bool fell = result.Outcome == RunOutcome.Fallen;
            string killer = fell && _run.Current != null ? _run.Current.Enemy.Name : null;
            yield return new WaitForSeconds(fell ? 1.5f : 1.0f);

            var summary = Record(result, killer);
            _lastOutcome = fell ? "fallen" : "escaped";
            _presenter.Clear();
            _c.Time.Clear();
            _c.Hud.gameObject.SetActive(false);
            SetScreen(Screen.Result);
            var end = new RunEnd
            {
                Escaped = !fell,
                Floor = result.Floor,
                GoldCarried = result.GoldBanked + result.GoldLost,
                Kills = result.Kills,
                Killer = killer,
                Mode = _mode,
            };
            _c.Summary.Show(end, summary, _runHeir);
            if (!fell) _c.Sound.Play(Sfx.Coin, 0.8f, 1.2f);
        }

        /// <summary>
        /// ============================================================
        /// CORE INTEGRATION POINT: RunReport.
        /// The run is still the first edition's <see cref="Run"/>, so the
        /// report is built from its <see cref="RunResult"/> plus what the
        /// director saw (the killer, the enemies met). When the rebuilt turn
        /// loop lands, fill <see cref="RunReport.Stats"/> here from it
        /// (bosses by id, shades laid to rest, perfects, parries, patterns,
        /// minigames, bargains, seconds) and nothing else in the UI changes:
        /// the summary, the tree and the picker all read the RunSummary.
        /// ============================================================
        /// </summary>
        private RunSummary Record(RunResult result, string killer)
        {
            var report = RunReport.From(result, _mode);
            report.KillerName = killer;
            if (_mode == GameModeId.DailyDen) report.DailyDate = DescendPage.TodayKey();
            foreach (var id in _enemiesMet)
            {
                if (!report.Stats.EnemiesMet.Contains(id)) report.Stats.EnemiesMet.Add(id);
            }

            try
            {
                return Family.Record(report);
            }
            catch (InvalidOperationException exception)
            {
                // A Bloodline run recorded while children wait (should not happen: the Hall routes to the picker).
                Debug.LogWarning("Galio's Den: run not recorded on the family. " + exception.Message);
                return null;
            }
        }
        // ===== end of the integration point =====

        private IEnumerator AfterSummary()
        {
            Click();
            yield return _c.Fader.FadeOut(0.3f);
            _c.Summary.Hide();
            _run = null;
            _duel = null;
            EnterHall(instant: true);
            if (Family.NeedsHeir)
            {
                SetScreen(Screen.Growth);
                _c.Hall.ShowGrowth();
                yield return _c.Fader.FadeIn(0.4f);
            }
            else
            {
                ShowHall(HallTab.Descend);
                yield return _c.Fader.FadeIn(0.35f);
            }
        }

        private IEnumerator ToHall()
        {
            Click();
            _c.Summary.Hide();
            _c.Gate.Hide();
            _c.Picker.Hide();
            yield return _c.Fader.FadeOut(0.25f);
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

            var offer = Family.OfferChildren(_nursery);
            SetScreen(Screen.Picker);
            _c.Hall.Hide();
            _c.Ui.Play(UiCue.Reveal);
            _c.Hero.Mover.gameObject.SetActive(false);
            BuildChildren(offer);
            _c.Camera.GoTo(PickerFraming(), Family.ReducedMotion ? 0.01f : 1.1f);
            _c.Picker.Show(Family, offer, false);
            yield return null;
        }

        private void BuildChildren(IReadOnlyList<Heir> offer)
        {
            ClearChildren();
            var hall = _c.Dungeon.Hall;
            var parent = Family.Bloodline.Current;
            for (int i = 0; i < offer.Count && i < hall.ChildSpots.Length; i++)
            {
                var spot = hall.ChildSpots[SpotFor(i, offer.Count)];
                var child = offer[i];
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
            var heir = Family.ChooseHeir(index);
            _c.Dungeon.Hall.LightChild(-1);
            _c.Sound.Play(Sfx.FloorClear, 0.7f);
            _c.Picker.Hide();
            EnterHall(instant: false);
            ShowHall(HallTab.Descend);
            _c.Ui.Toast(heir.Title + " leads the family", UiColors.Gold);
            yield return null;
        }

        // ---------- Actions ----------

        private void DrinkHealth()
        {
            if (_run == null || _paused) return;
            var result = _run.DrinkHealthPotion();
            if (!result.Accepted) _presenter.Refused(result.Refusal);
        }

        private void DrinkRage()
        {
            if (_run == null || _paused) return;
            var result = _run.DrinkRagePotion();
            if (!result.Accepted) _presenter.Refused(result.Refusal);
        }

        private void PauseGame()
        {
            if (_paused || (_screen != Screen.Playing && _screen != Screen.Gate)) return;
            _paused = true;
            _c.Time.Paused = true;
            _c.Pause.Show();
            Click();
        }

        private void Resume()
        {
            if (!_paused) return;
            _paused = false;
            _c.Time.Paused = false;
            _c.Pause.Hide();
            Click();
        }

        private void Click() => _c.Sound.Play(Sfx.Click, 0.5f);

        private void PlayCue(UiCue cue)
        {
            switch (cue)
            {
                case UiCue.Click: _c.Sound.Play(Sfx.Click, 0.5f); break;
                case UiCue.Tab: _c.Sound.Play(Sfx.Tek, 0.35f, 1.25f); break;
                case UiCue.Buy: _c.Sound.Play(Sfx.Coin, 0.9f); break;
                case UiCue.Deny: _c.Sound.Play(Sfx.Click, 0.6f, 0.7f); break;
                case UiCue.Reveal: _c.Sound.Play(Sfx.Dum, 0.45f, 1.15f); break;
                case UiCue.Coin: _c.Sound.Play(Sfx.Coin, 0.7f, 1.1f); break;
                case UiCue.Unlock: _c.Sound.Play(Sfx.FloorClear, 0.6f); break;
                case UiCue.Toggle: _c.Sound.Play(Sfx.Tek, 0.45f); break;
            }
        }

        private void ApplySettings()
        {
            bool reduced = Family.ReducedMotion;
            _c.Camera.ReducedMotion = reduced;
            _c.Time.ReducedMotion = reduced;
            _c.Fx.ReducedMotion = reduced;
            _c.Popups.ReducedMotion = reduced;
            Motion.Reduced = reduced;
            MagicText.Reduced = reduced;
            _c.Sound.SetMuted(Family.Muted);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _autopilot == null) PauseGame();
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
        }

        private readonly State _state = new State();

        private void Publish()
        {
            var state = _state;
            var bloodline = Family.Bloodline;
            state.screen = _screen.ToString();
            state.paused = _paused;
            state.autopilot = _autopilot != null;
            state.wallet = Family.Wallet;
            state.best = Family.BestScore;
            state.runs = Family.Runs;
            state.lastOutcome = _lastOutcome;
            state.fps = Mathf.Round(_c.Frames.AverageFps * 10f) / 10f;
            state.frameP95Ms = Mathf.Round(_c.Frames.P95Milliseconds * 10f) / 10f;
            state.duel = _duel != null ? _duel.State.ToString() : "None";
            state.enemy = string.Empty;
            state.enemyHp = 0;
            state.family = bloodline.FamilyName;
            state.generation = bloodline.Generation;
            state.heir = bloodline.Current.Title;
            state.heirClass = bloodline.Current.ClassInfo.Name;
            state.needsHeir = Family.NeedsHeir;
            state.mode = _mode.ToString();
            state.tab = _c.Hall.Tab.ToString();
            state.children = Family.NeedsHeir ? bloodline.PendingOffer.Count : 0;
            state.floor = 0;
            state.slot = 0;
            state.gold = 0;
            state.hp = 0;
            state.maxHp = 0;
            state.healthPotions = 0;
            state.ragePotions = 0;
            state.kills = 0;
            if (_run != null)
            {
                state.floor = _run.Floor;
                state.slot = _run.Slot;
                state.gold = _run.Gold;
                state.hp = _run.Hero.Hp;
                state.maxHp = _run.Hero.MaxHp;
                state.healthPotions = _run.Hero.HealthPotions;
                state.ragePotions = _run.Hero.RagePotions;
                state.kills = _run.Kills;
                if (_run.Current != null)
                {
                    state.enemy = _run.Current.Enemy.Name;
                    state.enemyHp = _run.Current.Enemy.Hp;
                }
            }

            WebBridge.Publish(JsonUtility.ToJson(state));
        }
    }
}
