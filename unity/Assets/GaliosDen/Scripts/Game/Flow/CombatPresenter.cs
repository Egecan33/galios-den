using System.Collections;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Turns the rules' events into what the player sees and hears: walks,
    /// rings, hits, numbers, coins, shakes and sounds. It never changes game
    /// state; <see cref="GameDirector"/> owns the run.
    /// </summary>
    public sealed class CombatPresenter
    {
        private const float Stride = 3.2f;
        private const float WalkSeconds = 0.85f;

        private readonly GameContext _c;
        private readonly MonoBehaviour _host;
        private Run _run;
        private Duel _duel;
        private int _landedStrikes;
        private int _streak;
        private int _beats;

        public CombatPresenter(GameContext context, MonoBehaviour host)
        {
            _c = context;
            _host = host;
        }

        public EnemyView Enemy { get; private set; }

        public bool Tutorial { get; set; }

        private bool Reduced => _c.Progression.ReducedMotion;

        public void Bind(Run run, Duel duel)
        {
            _run = run;
            _duel = duel;
            _landedStrikes = 0;
            _streak = 0;
            run.EncounterStarted += OnEncounter;
            run.LootDropped += OnLoot;
            run.HealthPotionDrunk += r => OnPotion(true, r);
            run.RagePotionDrunk += r => OnPotion(false, r);
            duel.WindupStarted += OnWindup;
            duel.Resolved += OnResolved;
            duel.Feinted += OnFeint;
            run.EnemyHealed += OnEnemyHealed;
            RefreshHero();
            _c.Hud.SetGold(0, false);
        }

        public void Clear()
        {
            Enemy?.Destroy();
            Enemy = null;
            _c.Ring.Hide();
            _c.Hud.HideEnemy();
            _c.Hud.Hint(null);
            _c.Camera.Frame(0);
        }

        /// <summary>Called every frame while a run is on screen.</summary>
        public void Tick()
        {
            if (_duel == null || Enemy == null || !Enemy.Alive) return;
            if (_duel.State == DuelState.WindingUp)
            {
                float progress = (float)_duel.WindupProgress;
                // The darbuka keeps time: dum at the windup, tek, tek, strike on three.
                if (_beats < 2 && progress >= (_beats + 1) / 3f)
                {
                    _beats++;
                    _c.Sound.Play(Sfx.Tek, 0.55f + 0.15f * _beats, 1f + 0.04f * _beats, 0.01f);
                }

                Enemy.WindUp(progress);
                _c.Hero.Brace(progress);
                _c.Ring.Tick(_c.Popups.WorldToCanvas(Enemy.Focus), progress, (float)_duel.TimeToImpact);
            }
        }

        // ---------- Encounters ----------

        private void OnEncounter(Encounter encounter)
        {
            if (Enemy != null) Enemy.Destroy();
            var enemy = encounter.Enemy;
            Enemy = new EnemyView(_c.Cast, _c.Fx, enemy);
            Enemy.Mover.SetParent(_c.Dungeon.transform.parent, true);

            float heroTarget = _c.Hero.Z + Stride;
            float meet = heroTarget + Enemy.Gap;
            Enemy.Place(meet + 7f);
            _host.StartCoroutine(_c.Hero.Walk(heroTarget, WalkSeconds));
            _host.StartCoroutine(Enemy.Walk(meet, WalkSeconds));

            _c.Hud.SetFloor(encounter.Floor, encounter.Slot, Balance.IsBossFloor(encounter.Floor), _c.Dungeon.Theme.Name);
            _c.Hud.ShowEnemy(enemy, NoteFor(enemy));
            _c.Hud.SetEnemyHp(enemy.Hp, enemy.MaxHp);
            _c.Camera.Frame(enemy.IsBoss ? 1f : Enemy.Gap > 2.4f ? 0.45f : 0f);

            if (enemy.IsBoss)
            {
                _c.Sound.Play(Sfx.Roar, 0.9f, Enemy.VoicePitch * 0.9f, 0f);
                _c.Camera.Shake(0.35f);
                _c.Popups.Banner(enemy.Name.ToUpperInvariant(), enemy.Traits.Tell, EnemyView.AuraColor(enemy.Kind), 1.4f);
            }
            else if (enemy.Kind == EnemyKind.Monk)
            {
                _c.Popups.Banner("ONE-HIT MONK", enemy.Traits.Tell, Palette.MonkOnly, 1.0f);
            }

            // Every character says its line on the way in.
            _host.StartCoroutine(Say(enemy.Traits.Quote, enemy.IsBoss ? 1.5f : 0.35f));

            _c.Hud.Hint(Tutorial ? "Tap when the ring closes on the circle" : null);
        }

        private static string NoteFor(Enemy enemy)
        {
            string tag = $"<color=#FFD23F>{enemy.Traits.Trait}</color>  {enemy.Traits.Tell}";
            if (enemy is Boss boss && boss.ServantsMet > 0)
            {
                tag += $"\n<color=#FF5D73>+{boss.ServantsMet * Balance.GalioServantBonusHp} HP from servants</color>";
            }

            return tag;
        }

        private IEnumerator Say(string quote, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Enemy == null || !Enemy.Alive || string.IsNullOrEmpty(quote)) yield break;
            _c.Sound.Babble(Enemy.VoicePitch, quote.Split(' ').Length, 0.45f);
            _c.Popups.Float($"\u201C{quote}\u201D", Enemy.Focus + Vector3.up * (0.9f * Enemy.Mover.localScale.y + 0.5f), Palette.InkSoft, 40, 70f, 2.4f);
        }

        private void OnWindup(SwingPlan plan)
        {
            if (Enemy == null) return;
            _c.Ring.Show(plan.Heavy, Enemy.Enemy.Traits.DodgePercent >= 100, plan.Hidden, Enemy.RingScale);
            _beats = 0;
            _c.Sound.Play(plan.Heavy ? Sfx.Slam : Sfx.Dum, plan.Heavy ? 0.9f : 0.75f, 1f, 0.01f);
            if (plan.Heavy) Enemy.Rig.Flash(Palette.Heavy, 0.5f);
        }

        // ---------- Strikes ----------

        private void OnResolved(StrikeOutcome outcome)
        {
            _c.Ring.Hide();
            if (Enemy == null) return;
            var hero = _c.Hero;
            var enemy = Enemy;
            var enemyAt = enemy.Focus;

            if (outcome.Landed)
            {
                _landedStrikes++;
                if (Tutorial && _landedStrikes >= 3) _c.Hud.Hint(null);

                hero.Strike(outcome.Critical ? 1.3f : 1f);
                enemy.TakeHit(false, Color.white);
                _streak++;
                _c.Sound.Play(Sfx.Swing, 0.5f);
                _c.Sound.Play(outcome.Critical ? Sfx.Crit : Sfx.Hit, 0.9f, outcome.Raged ? 0.85f : 1f);
                // Each strike in a row climbs the Hicaz scale; a Perfect rings an octave up.
                _c.Sound.Note(_streak - 1, outcome.Critical ? 0.85f : 0.6f, outcome.Critical ? 1 : 0);
                var color = outcome.Raged ? Palette.Rage : outcome.Critical ? Palette.Perfect : Color.white;
                _c.Fx.Sparks(enemyAt, color, outcome.Critical ? 26 : 14, outcome.Critical ? 9f : 6f);
                _c.Fx.SlashArc(enemyAt, Quaternion.LookRotation(Vector3.forward), color);
                if (outcome.Critical) _c.Fx.Shockwave(enemyAt, Palette.Perfect, 2.6f);

                string word = outcome.Critical ? "PERFECT!" : "GOOD";
                if (_streak > 1) word += $" x{_streak}";
                _c.Popups.Float(word, enemyAt + Vector3.up * 0.9f,
                    outcome.Critical ? Palette.Perfect : Palette.Good, outcome.Critical ? 84 : 64, 150f, 0.75f);
                string number = outcome.DamageDealt.ToString() + (outcome.Raged ? "  RAGE" : "");
                _c.Popups.Float(number, enemyAt + Vector3.right * 0.6f, outcome.Raged ? Palette.Rage : Palette.Ink,
                    outcome.Critical ? 96 : 72, 220f, 0.9f);

                _c.Time.Hitstop(outcome.Critical ? 0.09f : 0.05f);
                _c.Camera.Shake(outcome.Critical ? 0.4f : 0.22f);
                if (outcome.Critical) _c.Camera.Punch(3f);
                _c.Hud.SetEnemyHp(enemy.Enemy.Hp, enemy.Enemy.MaxHp);

                if (outcome.DamageTaken > 0)
                {
                    // Thorns: a Good hit on a spiky enemy pricks back.
                    hero.TakeHit(false, Palette.Miss);
                    _c.Popups.Float($"-{outcome.DamageTaken} THORNS", hero.Focus + Vector3.left * 0.5f, Palette.Miss, 56, 150f, 0.9f);
                    _c.Fader.Hurt(0.3f);
                    _c.Sound.Play(Sfx.Hurt, 0.6f, 1.2f);
                }

                if (outcome.HeroFell) Fall();
                else if (outcome.EnemyDefeated) Defeat(enemy, outcome.Critical);
            }
            else
            {
                _streak = 0;
                if (outcome.Dodged)
                {
                    enemy.Dodge();
                    _c.Popups.Float("DODGED!", enemyAt + Vector3.up * 0.9f, Palette.MonkOnly, 72, 150f, 0.8f);
                }
                else
                {
                    string label = outcome.RawJudgement == StrikeJudgement.Whiff ? "TOO EARLY" : "TOO LATE";
                    _c.Popups.Float(label, enemyAt + Vector3.up * 0.9f, Palette.Miss, 64, 150f, 0.75f);
                    if (outcome.RawJudgement == StrikeJudgement.Whiff)
                    {
                        hero.Strike(0.6f);
                        _c.Sound.Play(Sfx.Whiff, 0.8f);
                    }
                }

                enemy.Strike(outcome.Heavy ? 1.4f : 1f);
                hero.TakeHit(outcome.Heavy, Palette.Miss);
                var heroAt = hero.Focus;
                _c.Sound.Play(Sfx.Hurt, 1f, outcome.Heavy ? 0.8f : 1f);
                _c.Fx.Sparks(heroAt, Palette.Miss, outcome.Heavy ? 22 : 12, 6f);
                if (outcome.Heavy) _c.Fx.Shockwave(hero.Mover.position + Vector3.up * 0.05f, Palette.Heavy, 3.2f);
                _c.Popups.Float("-" + outcome.DamageTaken, heroAt + Vector3.left * 0.5f, Palette.Miss, outcome.Heavy ? 92 : 72, 180f, 0.9f);
                _c.Fader.Hurt(outcome.Heavy ? 0.9f : 0.55f);
                _c.Time.Hitstop(outcome.Heavy ? 0.1f : 0.06f);
                _c.Camera.Shake(outcome.Heavy ? 0.6f : 0.35f);

                if (outcome.HeroFell) Fall();
            }

            RefreshHero();
        }

        private void Defeat(EnemyView enemy, bool critical)
        {
            var at = enemy.Focus;
            enemy.Shatter(Vector3.forward, critical ? 7f : 5f);
            _c.Sound.Play(Sfx.Shatter, 1f);
            _c.Fx.Poof(at, Palette.InkSoft, enemy.Enemy.IsBoss ? 2.2f : 1.2f);
            _c.Hud.HideEnemy();
            if (enemy.Enemy.IsBoss)
            {
                _c.Time.SlowMotion(0.25f, 0.6f);
                _c.Camera.Shake(0.7f);
                _c.Popups.Banner("GALIO FALLS", "The gate is yours", Palette.Gold, 1.1f);
            }
            else if (critical)
            {
                _c.Time.SlowMotion(0.4f, 0.25f);
            }
        }

        private void Fall()
        {
            _c.Hero.Shatter(Vector3.back, 5f);
            _c.Sound.Play(Sfx.Fall, 1f);
            _c.Time.SlowMotion(0.3f, 0.8f);
            _c.Camera.Shake(0.8f);
            _c.Ring.Hide();
            _c.Hud.HideEnemy();
        }

        private void OnFeint(SwingPlan feint)
        {
            if (Enemy == null || !Enemy.Alive) return;
            _c.Ring.Hide();
            Enemy.Rig.windup = 0;
            Enemy.Rig.Shudder(0.8f);
            Enemy.Rig.Flash(Palette.MonkOnly, 0.5f);
            _c.Sound.Play(Sfx.Feint, 0.8f);
            _c.Popups.Float("FEINT!", Enemy.Focus + Vector3.up * 0.9f, Palette.MonkOnly, 64, 140f, 0.7f);
        }

        private void OnEnemyHealed(int amount)
        {
            if (Enemy == null || !Enemy.Alive) return;
            _c.Popups.Float("+" + amount, Enemy.Focus + Vector3.right * 0.7f, Palette.Good, 56, 140f, 0.8f);
            _c.Sound.Play(Sfx.Heal, 0.45f, Enemy.VoicePitch);
            _c.Fx.Sparkle(Enemy.Focus, Palette.Good, 0.6f, 10);
            _c.Hud.SetEnemyHp(Enemy.Enemy.Hp, Enemy.Enemy.MaxHp);
        }

        // ---------- Loot and potions ----------

        private void OnLoot(LootDrop loot)
        {
            var at = Enemy != null ? Enemy.Focus : _c.Hero.Focus + Vector3.forward * 2f;
            int coins = Mathf.Clamp(loot.Gold / 10, 4, 14);
            _c.Fx.Coins(at, coins);
            int gold = _run.Gold;
            int arrived = 0;
            _c.Popups.Fly(SpriteFactory.Coin, at, _c.Hud.GoldTarget, Mathf.Min(coins, 8), () =>
            {
                arrived++;
                _c.Sound.Play(arrived == 1 ? Sfx.Coin : Sfx.Tink, arrived == 1 ? 0.6f : 0.3f, 1f + arrived * 0.03f);
                if (arrived == 1) _c.Hud.SetGold(gold, true);
                _c.Hud.Bump(_c.Hud.GoldTarget);
            });
            _c.Popups.Float($"+{loot.Gold}", at + Vector3.up * 1.2f, Palette.Gold, 70, 160f, 1f);

            if (loot.HealthPotion)
            {
                _c.Popups.Fly(SpriteFactory.HealthFlask, at, _c.Hud.HealthTarget, 1, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.HealthTarget); });
                _c.Popups.Float("+1 HEALTH POTION", at + Vector3.up * 1.8f, Palette.Health, 48, 140f, 1.2f);
            }

            if (loot.RagePotion)
            {
                _c.Popups.Fly(SpriteFactory.RageFlask, at, _c.Hud.RageTarget, 1, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.RageTarget); });
                _c.Popups.Float("+1 RAGE POTION", at + Vector3.up * 2.3f, Palette.Rage, 48, 140f, 1.2f);
            }
        }

        private void OnPotion(bool health, PotionResult result)
        {
            var hero = _c.Hero;
            _c.Sound.Play(health ? Sfx.Potion : Sfx.Rage, 0.9f);
            hero.Drink(health ? Palette.Health : Palette.Rage);
            if (health)
            {
                _c.Popups.Float("+" + result.Amount, hero.Focus + Vector3.left * 0.4f, Palette.Good, 76, 180f, 0.9f);
            }
            else
            {
                _c.Popups.Float("RAGE x2", hero.Focus + Vector3.up * 0.5f, Palette.Rage, 76, 180f, 0.9f);
                _c.Camera.Shake(0.15f);
            }

            RefreshHero();
        }

        public void Refused(PotionRefusal why)
        {
            _c.Hero.Refuse();
            _c.Sound.Play(Sfx.Click, 0.6f, 0.7f);
            string text = why == PotionRefusal.FullHealth ? "ALREADY FULL" : why == PotionRefusal.NoPotion ? "NO POTIONS" : "";
            if (text.Length > 0) _c.Popups.Float(text, _c.Hero.Focus + Vector3.up * 0.4f, Palette.InkSoft, 52, 120f, 0.8f);
        }

        public void RefreshHero()
        {
            if (_run == null) return;
            var h = _run.Hero;
            _c.Hud.SetHero(h.Hp, h.MaxHp);
            _c.Hud.SetPotions(h.HealthPotions, h.RagePotions, h.RageCharges, h.Hp < h.MaxHp);
            _c.Hero.SetAura(h.IsRaging, Palette.Rage);
        }

        // ---------- Floors ----------

        public IEnumerator WalkToStairs()
        {
            float stairs = _c.Hero.Z + Stride + 1.5f;
            _c.Dungeon.ShowStairs(stairs);
            _c.Camera.Frame(0);
            _c.Sound.Play(Sfx.FloorClear, 0.9f);
            _c.Popups.Banner($"FLOOR {_run.Floor} CLEARED", Balance.IsBossFloor(_run.Floor + 1) ? "Galio waits below..." : "Stairs lead down", Palette.Gold, 1.0f);
            yield return _c.Hero.Walk(stairs - 1.2f, 1.1f);
        }

        public void EnterFloor(int floor)
        {
            _c.Dungeon.HideStairs();
            _c.Dungeon.ApplyTheme(FloorTheme.For(floor));
            _c.Dungeon.Follow(_c.Hero.Z);
        }
    }
}
