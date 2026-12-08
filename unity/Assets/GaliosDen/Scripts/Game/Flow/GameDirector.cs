using System;
using System.Collections;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Platform;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The screen flow: Home, Playing, Gate, Result, plus pause. It owns the
    /// current <see cref="Run"/> and its <see cref="Duel"/>, feeds them input
    /// (or the autopilot) and frame time, and asks the presenter to show what
    /// happened.
    /// </summary>
    public sealed class GameDirector : MonoBehaviour
    {
        private enum Screen
        {
            Home,
            Playing,
            Gate,
            Result,
        }

        private readonly PlayerInput _input = new PlayerInput();
        private GameContext _c;
        private CombatPresenter _presenter;
        private Autopilot _autopilot;
        private Run _run;
        private Duel _duel;
        private Screen _screen;
        private bool _paused;
        private bool? _gateChoice;
        private Coroutine _flow;
        private int _segment = int.MinValue;
        private float _publishIn;
        private float _screenSince;
        private int _runIndex;
        private string _lastOutcome = string.Empty;

        public void Initialise(GameContext context)
        {
            _c = context;
            _presenter = new CombatPresenter(context, this);
            _autopilot = Autopilot.Create(context.Options.Autopilot, context.Options.Seed ?? Autopilot.SeedFromClock());

            var progression = context.Progression;
            progression.Changed += () =>
            {
                if (!context.Options.Fresh) context.Saves.Save(progression.Snapshot);
                context.Home.Refresh();
            };

            context.Home.Bind(progression);
            context.Home.Descend += () => Begin(StartRun());
            context.Home.Buy += Buy;
            context.Home.ToggleSound += () =>
            {
                progression.Muted = !progression.Muted;
                ApplySettings();
                Click();
            };
            context.Home.ToggleMotion += () =>
            {
                progression.ReducedMotion = !progression.ReducedMotion;
                ApplySettings();
                Click();
            };
            context.Gate.Descend += () => _gateChoice = true;
            context.Gate.Escape += () => _gateChoice = false;
            context.Result.Again += () => Begin(StartRun());
            context.Result.Home += () => Begin(ToHome());
            context.Pause.Resume += Resume;
            context.Pause.Abandon += () =>
            {
                Resume();
                Begin(ToHome());
            };
            context.Hud.PausePressed += PauseGame;
            context.Hud.HealthPressed += DrinkHealth;
            context.Hud.RagePressed += DrinkRage;

            ApplySettings();
            context.Hud.gameObject.SetActive(false);
            context.Hero.Place(0);
            context.Dungeon.Follow(0);
            context.Camera.Showcase = true;
            context.Camera.SnapToTarget();
            context.Fader.SetBlack(1);
            ShowHome();
            StartCoroutine(context.Fader.FadeIn(0.8f));
        }

        // ---------- Frame ----------

        private void Update()
        {
            _c.Fx.Tick();
            _input.Poll();

            int segment = Mathf.FloorToInt(_c.Hero.Z / 4f);
            if (segment != _segment)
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
                    case Screen.Home:
                        if (_input.Confirm || _input.Strike || AutopilotWaited(1.5f)) Begin(StartRun());
                        break;
                    case Screen.Gate:
                        if (_input.Confirm) _gateChoice = true;
                        break;
                    case Screen.Result:
                        if (_input.Confirm) Begin(StartRun());
                        else if (AutopilotWaited(3f)) Begin(ToHome());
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
            _flow = StartCoroutine(routine);
        }

        private IEnumerator StartRun()
        {
            Click();
            _screen = Screen.Playing;
            _screenSince = Time.unscaledTime;
            _c.Home.Hide();
            _c.Result.Hide();
            _c.Gate.Hide();
            yield return _c.Fader.FadeOut(0.25f);

            _presenter.Clear();
            if (!_c.Hero.Alive) _c.Hero.Rebuild();
            _presenter.EnterFloor(1);
            _c.Camera.Showcase = false;
            _c.Camera.SnapToTarget();
            _c.Time.Clear();

            ulong seed = (_c.Options.Seed ?? Autopilot.SeedFromClock()) + (ulong)_runIndex++;
            _run = new Run(_c.Progression.CreateLoadout(), new SeededRandom(seed));
            _duel = new Duel(_run);
            if (_autopilot != null) _duel.WindupStarted += _ => _autopilot.OnWindup(_duel);
            _presenter.Tutorial = !_c.Progression.TutorialDone;
            _presenter.Bind(_run, _duel);
            _c.Hud.gameObject.SetActive(true);
            _c.Hud.SetFloor(1, 1, Balance.IsBossFloor(1), _c.Dungeon.Theme.Name);

            _run.Start();
            yield return _c.Fader.FadeIn(0.3f);

            while (!_run.IsOver)
            {
                switch (_run.Phase)
                {
                    case RunPhase.EnemyDefeated:
                        yield return new WaitForSeconds(0.55f);
                        if (!_c.Progression.TutorialDone) _c.Progression.TutorialDone = true;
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
            _screen = Screen.Gate;
            _screenSince = Time.unscaledTime;
            int next = _run.Floor + 1;
            string boss = Balance.IsBossFloor(next) ? EnemyCatalog.BossDefinition(Balance.BossFor(next)).Name : null;
            _c.Gate.Show(_run.Floor, _run.Gold, hero.Hp, hero.MaxHp, boss, _run.ServantsMet);
            while (_gateChoice == null)
            {
                if (_autopilot != null && !_paused && Time.unscaledTime - _screenSince > 1.2f) _gateChoice = _autopilot.ShouldDescend(_run);
                yield return null;
            }

            _c.Gate.Hide();
            _screen = Screen.Playing;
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

        private IEnumerator Finish()
        {
            var result = _run.Result;
            bool fell = result.Outcome == RunOutcome.Fallen;
            yield return new WaitForSeconds(fell ? 1.5f : 1.0f);

            bool best = _c.Progression.Record(result);
            _lastOutcome = fell ? "fallen" : "escaped";
            _presenter.Clear();
            _c.Time.Clear();
            _c.Hud.gameObject.SetActive(false);
            _screen = Screen.Result;
            _screenSince = Time.unscaledTime;
            _c.Result.Show(result, best);
            if (!fell) _c.Sound.Play(Sfx.Coin, 0.8f, 1.2f);
        }

        private IEnumerator ToHome()
        {
            Click();
            _c.Result.Hide();
            _c.Gate.Hide();
            yield return _c.Fader.FadeOut(0.25f);
            _presenter.Clear();
            _c.Time.Clear();
            _run = null;
            _duel = null;
            if (!_c.Hero.Alive) _c.Hero.Rebuild();
            _presenter.EnterFloor(1);
            _c.Hud.gameObject.SetActive(false);
            _c.Camera.Showcase = true;
            ShowHome();
            yield return _c.Fader.FadeIn(0.3f);
        }

        private void ShowHome()
        {
            _screen = Screen.Home;
            _screenSince = Time.unscaledTime;
            _c.Home.Refresh();
            _c.Home.Show();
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

        private void Buy(Core.Meta.UpgradeType type)
        {
            if (_c.Progression.TryBuy(type))
            {
                _c.Sound.Play(Sfx.Coin, 0.9f);
                _c.Hero.Drink(Palette.Gold);
            }
            else
            {
                _c.Sound.Play(Sfx.Click, 0.6f, 0.7f);
            }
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

        private void ApplySettings()
        {
            bool reduced = _c.Progression.ReducedMotion;
            _c.Camera.ReducedMotion = reduced;
            _c.Time.ReducedMotion = reduced;
            _c.Fx.ReducedMotion = reduced;
            _c.Popups.ReducedMotion = reduced;
            _c.Sound.SetMuted(_c.Progression.Muted);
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
        }

        private void Publish()
        {
            var state = new State
            {
                screen = _screen.ToString(),
                paused = _paused,
                autopilot = _autopilot != null,
                wallet = _c.Progression.Wallet,
                best = _c.Progression.BestScore,
                runs = _c.Progression.Runs,
                lastOutcome = _lastOutcome,
                fps = Mathf.Round(_c.Frames.AverageFps * 10f) / 10f,
                frameP95Ms = Mathf.Round(_c.Frames.P95Milliseconds * 10f) / 10f,
                duel = _duel != null ? _duel.State.ToString() : "None",
                enemy = string.Empty,
            };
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
