using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Game.Platform
{
    /// <summary>What the autopilot does between two challenges.</summary>
    public enum AutopilotMove
    {
        None,
        DrinkHealth,
        Bargain,
        Gatekey,
        DrinkRage,
        Ability,
    }

    /// <summary>
    /// Plays the real build with the same pilots and bot the balance runs use,
    /// so a browser playtest (<c>?autopilot=human</c>) exercises every screen:
    /// a challenge pilot (<see cref="PilotSkill"/>) plays each challenge through
    /// the views' own gesture path, and a <see cref="BotPolicy"/> drinks, rages,
    /// uses the ability, the Gatekey and the bargain, and picks Descend or
    /// Escape at the gates, as <see cref="RunSimulator"/>'s bot does.
    /// </summary>
    public sealed class Autopilot
    {
        private bool _gatekeyUsed;

        private Autopilot(PilotSkill skill, BotPolicy policy, ulong seed)
        {
            Skill = skill;
            Policy = policy;
            ChallengeRandom = new SeededRandom(seed * 31 + 7);
        }

        /// <summary>How well the challenges are played.</summary>
        public PilotSkill Skill { get; }

        /// <summary>When to drink, leave and use the tricks.</summary>
        public BotPolicy Policy { get; }

        /// <summary>The pilot's dice for the challenges, one stream per session so a seed replays.</summary>
        public IRandom ChallengeRandom { get; private set; }

        /// <summary>
        /// "perfect" plays every challenge Perfect and pushes to floor 4;
        /// "human" plays like DESIGN's Human pilot and leaves as the sensible
        /// bot does after floor 3; "novice" (or the old "masher") plays like a
        /// beginner and never leaves. Anything else is a person.
        /// </summary>
        public static Autopilot Create(string mode, ulong seed)
        {
            switch (mode)
            {
                case "perfect": return new Autopilot(PilotSkill.Perfect, new BotPolicy { TargetFloor = 4 }, seed);
                case "human":
                    var sensible = BotPolicy.Sensible();
                    sensible.TargetFloor = 3;
                    return new Autopilot(PilotSkill.Human, sensible, seed);
                case "novice":
                case "masher": return new Autopilot(PilotSkill.Novice, BotPolicy.Greedy(), seed);
                default: return null;
            }
        }

        /// <summary>Forgets the once-per-run choices for a new run.</summary>
        public void NewRun() => _gatekeyUsed = false;

        /// <summary>Writes the pilot's hand into a run's snapshot, so a continued playtest plays on with the same dice.</summary>
        public void Save(GaliosDen.Core.Runs.RunSnapshot snapshot)
        {
            if (snapshot == null) return;
            snapshot.pilot = ChallengeRandom is SeededRandom seeded ? seeded.State.ToString("X16", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            snapshot.pilotGatekeyUsed = _gatekeyUsed;
        }

        /// <summary>Takes the pilot's hand back from a snapshot (a player's snapshot has none: the dice stay as they are).</summary>
        public void Restore(string pilot, bool gatekeyUsed)
        {
            _gatekeyUsed = gatekeyUsed;
            if (!string.IsNullOrEmpty(pilot) && ulong.TryParse(pilot, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out ulong state))
                ChallengeRandom = new SeededRandom(state);
        }

        /// <summary>The bot's choice before the next challenge of a fight, in RunSimulator's order.</summary>
        public AutopilotMove Decide(Run run, Duel duel)
        {
            var hero = run.Hero;
            var encounter = run.Current;
            if (run.Phase != RunPhase.Fighting || encounter == null) return AutopilotMove.None;
            if (hero.HpShare < Policy.DrinkThreshold(hero.HealthPotions) && hero.HealthPotions > 0 && hero.Hp < hero.MaxHp) return AutopilotMove.DrinkHealth;
            if (run.CanBargain && hero.HpShare < Policy.BargainBelowHp) return AutopilotMove.Bargain;
            if (Policy.GatekeyOnElites && !_gatekeyUsed && encounter.IsElite && run.CanUseGatekey)
            {
                _gatekeyUsed = true;
                return AutopilotMove.Gatekey;
            }

            if (Policy.RagesAtBosses && (encounter.IsBoss || encounter.IsElite) && !hero.IsRaging && hero.RagePotions > 0 && duel.Turn == DuelTurn.Hero)
            {
                return AutopilotMove.DrinkRage;
            }

            if (Policy.UsesAbility && duel.CanUseAbility && AbilityHelps(hero)) return AutopilotMove.Ability;
            return AutopilotMove.None;
        }

        /// <summary>At a gate: drink while under the top-up share.</summary>
        public bool ShouldTopUp(Run run) => run.Hero.HpShare < Policy.TopUpBelowHp && run.Hero.HealthPotions > 0;

        /// <summary>At a gate, after topping up: leave with the gold?</summary>
        public bool ShouldEscape(Run run)
        {
            var hero = run.Hero;
            return run.CanEscape && (
                run.Floor >= Policy.TargetFloor
                || hero.HpShare < Policy.EscapeBelowHp
                || (Policy.EscapeAfterBossWithGold > 0 && Balance.IsBossFloor(run.Floor) && run.Gold >= Policy.EscapeAfterBossWithGold));
        }

        /// <summary>At a den event: the choice this pilot takes, by its own skill and policy.</summary>
        public int ChooseEvent(Run run) => DenEventBot.Choose(run, Skill, Policy);

        /// <summary>A sensible player does not re-arm what is still armed.</summary>
        private static bool AbilityHelps(Hero hero)
        {
            switch (hero.Profile.Ability)
            {
                case AbilityId.Bulwark: return hero.BulwarkBlocks == 0;
                case AbilityId.Riposte: return !hero.RiposteReady;
                case AbilityId.Lullaby: return hero.LullabyAttacks == 0;
                case AbilityId.Transmute: return hero.HealthPotions < RunSimulator.TransmuteBelowPotions;
                default: return true;
            }
        }

        public static ulong SeedFromClock() => (ulong)System.DateTime.UtcNow.Ticks;
    }
}
