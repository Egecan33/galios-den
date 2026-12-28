using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Runs
{
    public enum RunPhase
    {
        NotStarted,

        /// <summary>An enemy is up; strikes and potions are allowed.</summary>
        Fighting,

        /// <summary>The enemy fell (or was walked past); waiting for <see cref="Run.NextEncounter"/>.</summary>
        EnemyDefeated,

        /// <summary>The floor is clear; waiting for <see cref="Run.Descend"/> or <see cref="Run.Escape"/>.</summary>
        FloorCleared,

        Escaped,
        Fallen,

        /// <summary>An event room: <see cref="Run.OpenRoom"/> builds its minigame, <see cref="Run.ResolveRoom"/> pays it.</summary>
        EventRoom,

        /// <summary>The room is done; waiting for <see cref="Run.NextEncounter"/>.</summary>
        RoomCleared,

        /// <summary>A den event's card is up; waiting for <see cref="Run.Choose"/>.</summary>
        Crossroads,
    }

    public enum RunOutcome
    {
        Escaped,
        Fallen,
    }

    public sealed class RunResult
    {
        public RunResult(RunOutcome outcome, int goldBanked, int goldLost, int floor, int depth, int kills, int bossesDefeated)
        {
            Outcome = outcome;
            GoldBanked = goldBanked;
            GoldLost = goldLost;
            Floor = floor;
            Depth = depth;
            Kills = kills;
            BossesDefeated = bossesDefeated;
        }

        public RunOutcome Outcome { get; }

        public int GoldBanked { get; }

        public int GoldLost { get; }

        public int Floor { get; }

        public int Depth { get; }

        public int Kills { get; }

        public int BossesDefeated { get; }
    }

    /// <summary>
    /// The rules of one descent, as a state machine: floors, slots, who fills
    /// them, event rooms, gold, potions and the run's report. It knows nothing
    /// about time: <see cref="Duel"/> plays the fights and feeds them in.
    /// <para>
    /// Two ways in. <see cref="Run(RunSetup)"/> is the Bloodline den: biomes,
    /// tiers, bosses with phases, the fourth slot's elites and Fallen Kin,
    /// event rooms and the modes. <see cref="Run(HeroLoadout, IRandom)"/> is
    /// the first edition's run (the whole roster everywhere, Galio's rotation,
    /// one swing per exchange), kept for the tap-only <see cref="Duel"/> clock.
    /// </para>
    /// </summary>
    public sealed partial class Run
    {
        /// <summary>The fastest the den's tempo gets: <c>speed = min(1.6, 1 + 0.02 * (depth - 1))</c>.</summary>
        public const double MaxTempo = 1.6;

        public const double TempoPerDepth = 0.02;

        /// <summary>Gear has its own dice (seeded from the den's seed), so finding it never shifts the fights of a seed.</summary>
        private const ulong GearSeedMix = 0x6EA2D12057A9F3C5UL;

        private IRandom _random;
        private IRandom _gearRandom;
        private IRandom _pactRandom;
        private readonly bool _legacy;
        private readonly EventSchedule _schedule;
        private readonly Func<int, IReadOnlyList<Heir>> _shadesOn;
        private readonly Func<int, IReadOnlyList<GearItem>> _bodyOf;
        private readonly HashSet<int> _shadesBeaten = new HashSet<int>();
        private readonly RunReport _report = new RunReport();
        private SwingPlan? _currentSwing;
        private FloorPlan _plan;
        private int _rushIndex;
        private bool _gatekeyUsed;
        private int _perfectStreak;
        private double _floorStartSeconds;

        /// <summary>The first edition's run, as the tap-only clock plays it.</summary>
        public Run(HeroLoadout loadout, IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _legacy = true;
            Hero = new Hero(loadout);
            Profile = Hero.Profile;
            Mode = GameModeId.Classic;
            Rules = ModeCatalog.RulesFor(GameModeId.Classic);
            _schedule = new EventSchedule(false);
        }

        /// <summary>A Bloodline-era run: the hero's profile, the mode's rules, the seeded den.</summary>
        public Run(RunSetup setup)
        {
            Setup = setup ?? throw new ArgumentNullException(nameof(setup));
            Profile = setup.Profile;
            Mode = setup.Mode;
            Rules = ModeCatalog.RulesFor(Mode);
            if (Rules.IsPractice) throw new ArgumentException("The Training Yard has no run: practise challenges on their own.", nameof(setup));

            _random = new SeededRandom(setup.Seed);
            if (Rules.GearDrops) _gearRandom = new SeededRandom(setup.Seed ^ GearSeedMix);
            if (!Profile.Pact.IsEmpty) _pactRandom = new SeededRandom(setup.Seed ^ PactRules.SeedMix);
            _shadesOn = setup.ShadesOn;
            _bodyOf = setup.BodyOf;
            Hero = new Hero(Profile);
            _schedule = new EventSchedule(Rules.HasEvents && !Profile.NoEvents, Profile.EventRoomScale);
            _report.Mode = Mode;
            _report.DailyDate = setup.DailyDate;
            _report.Pact = Profile.Pact;

            if (IsBossRush)
            {
                Floor = RushFloor(0);
            }
            else if (Rules.UsesMapRoom)
            {
                Floor = Math.Max(1, setup.StartFloor);
            }

            Depth = (Floor - 1) * Balance.FloorSize;
        }

        public event Action<Encounter> EncounterStarted;

        public event Action<SwingPlan> SwingStarted;

        public event Action<StrikeOutcome> StrikeResolved;

        public event Action<LootDrop> LootDropped;

        /// <summary>
        /// A kill dropped gear (also carried by <see cref="LootDrop.Gear"/> in
        /// <see cref="LootDropped"/>, which fires right before). The item's
        /// rarity is the drop banner's color; the find is carried like gold.
        /// </summary>
        public event Action<GearItem> GearDropped;

        /// <summary>A fallen kin's shade was laid to rest and gave back part of the body's gear. The items are carried now.</summary>
        public event Action<GearRecovery> GearRecovered;

        /// <summary>The enemy healed: a mending enemy at a windup, a vampiric one after a hit.</summary>
        public event Action<int> EnemyHealed;

        public event Action<PotionResult> HealthPotionDrunk;

        public event Action<PotionResult> RagePotionDrunk;

        public event Action<int> FloorCleared;

        /// <summary>A floor begins: its biome, tier and whether slot 3 is an event room.</summary>
        public event Action<FloorPlan> FloorStarted;

        public event Action<EventRoom> RoomEntered;

        public event Action<RoomResult> RoomResolved;

        public event Action<RunResult> Ended;

        public RunSetup Setup { get; }

        public HeroProfile Profile { get; }

        public GameModeId Mode { get; }

        public ModeRules Rules { get; }

        /// <summary>True for the first edition's run; the Bloodline rules apply otherwise.</summary>
        public bool IsLegacy => _legacy;

        public Hero Hero { get; }

        public RunPhase Phase { get; private set; } = RunPhase.NotStarted;

        public int Floor { get; private set; } = 1;

        public int Slot { get; private set; }

        /// <summary>Slots entered this run, counting from 1 (from the Map Room's floor as if every floor above was played).</summary>
        public int Depth { get; private set; }

        /// <summary>Unbanked gold: kept on escape, lost on a fall.</summary>
        public int Gold { get; private set; }

        /// <summary>Gear found so far: banked in the stash on an escape, lost on a fall.</summary>
        public IReadOnlyList<GearItem> GearFound => Stats.GearFound;

        public int Kills { get; private set; }

        public int BossesDefeated { get; private set; }

        /// <summary>Servants met since the last boss appeared.</summary>
        public int ServantsMet { get; private set; }

        /// <summary>The fight in progress, or the last one while a room or a gate is up.</summary>
        public Encounter Current { get; private set; }

        /// <summary>The event room in progress, or the last one.</summary>
        public EventRoom CurrentRoom { get; private set; }

        /// <summary>The floor being played: biome, tier, event room.</summary>
        public FloorPlan FloorPlan => _plan;

        public SwingPlan? CurrentSwing => _currentSwing;

        public RunResult Result { get; private set; }

        /// <summary>Everything counted so far: kills, parries, rooms… filled live, final once the run is over.</summary>
        public RunStats Stats => _report.Stats;

        /// <summary>The run as <see cref="Progression.Record(RunReport)"/> takes it; null until the run is over.</summary>
        public RunReport Report => IsOver ? _report : null;

        public bool IsOver => Phase == RunPhase.Escaped || Phase == RunPhase.Fallen;

        public bool IsBossRush => !_legacy && Rules.BossRushSequence.Count > 0;

        /// <summary>
        /// True when the boss of <paramref name="floor"/> would be Ultimate
        /// Galio for this run as it stands (<see cref="BossCatalog.WakesUltimate"/>):
        /// the First Keeper has fallen in it and he has not. Only the den's
        /// own floors hide him: never Classic, the Boss Rush or the Gauntlet.
        /// </summary>
        public bool WakesUltimate(int floor) =>
            !_legacy && Rules.UsesBiomes && !IsBossRush && !Rules.Endless
            && BossCatalog.WakesUltimate(floor, Stats.BossesDefeated);

        /// <summary>The den's tempo at this depth (before the hero's speed scales).</summary>
        public double Tempo => TempoAt(Depth);

        public static double TempoAt(int depth) => Math.Min(MaxTempo, 1 + TempoPerDepth * (Math.Max(1, depth) - 1));

        /// <summary>The run's dice. The duel rolls damage and builds challenges from it, so a seed replays a run.</summary>
        internal IRandom Random => _random;

        // ---------- The Pact of Damnation ----------

        /// <summary>The pact sworn for this run (empty for none).</summary>
        public Pact Pact => Profile.Pact;

        /// <summary>The run's Blight level.</summary>
        public int Blight => Profile.Blight;

        /// <summary>The pact's own dice: only a sworn pact rolls them, so a pact-free seed plays as it always did. Null without a pact.</summary>
        internal IRandom PactRandom => _pactRandom;

        /// <summary>Seconds of fighting and rooms on this floor so far (the clock Sands of the Floor reads).</summary>
        public double FloorSeconds => Math.Max(0, Stats.Seconds - _floorStartSeconds);

        /// <summary>Sands of the Floor: seconds a floor allows before every exchange costs health; 0 for no limit.</summary>
        public double SandSeconds => _legacy ? 0 : PactRules.SandSeconds(Profile.Pact);

        /// <summary>Seconds of sand left on this floor; null without the Hourglass.</summary>
        public double? SandLeft => SandSeconds > 0 ? Math.Max(0, SandSeconds - FloorSeconds) : (double?)null;

        /// <summary>True once this floor's sand has run out.</summary>
        public bool SandRanOut => SandSeconds > 0 && FloorSeconds >= SandSeconds;

        /// <summary>Sealed Gate: the gate after a boss stays shut, so the heir must clear one more floor to leave.</summary>
        public bool GateSealed => !_legacy && !IsBossRush && PactRules.GateSealedAfterBoss(Profile.Pact) && Balance.IsBossFloor(Floor);

        /// <summary>The Gate's Toll: gold an escape now would leave at the gate.</summary>
        public int GateToll => Gold - (int)Math.Round(Gold * PactRules.GateKeeps(Profile.Pact), MidpointRounding.AwayFromZero);

        public void Start()
        {
            Require(RunPhase.NotStarted, nameof(Start));
            StartSlot();
        }

        // ---------- The first edition's swing (the tap-only Duel clock) ----------

        public SwingPlan BeginSwing()
        {
            Require(RunPhase.Fighting, nameof(BeginSwing));
            var plan = Current.Enemy.PlanSwing(_random);
            _currentSwing = plan;
            int mended = Current.Enemy.Regenerate();
            if (mended > 0) EnemyHealed?.Invoke(mended);
            SwingStarted?.Invoke(plan);
            return plan;
        }

        public StrikeOutcome ResolveStrike(StrikeJudgement rawJudgement)
        {
            Require(RunPhase.Fighting, nameof(ResolveStrike));
            var swing = _currentSwing ?? BeginSwing();
            _currentSwing = null;

            var enemy = Current.Enemy;
            var judgement = enemy.Filter(rawJudgement, _random);
            int dealt = 0;
            int taken = 0;
            bool critical = false;
            bool raged = false;

            if (judgement.Lands())
            {
                critical = judgement == StrikeJudgement.Perfect;
                raged = Hero.IsRaging;
                int multiplier = (critical ? Balance.CritMultiplier : 1) * Hero.ConsumeRage();
                dealt = enemy.TakeDamage(enemy.AdjustIncoming(Hero.RollAttack(_random, Depth) * multiplier, judgement));
                int thorns = enemy.ThornsDamage(judgement);
                if (thorns > 0) taken = Hero.TakeDamage(thorns);
            }
            else
            {
                // A heavy slam that gets through hits as the Heavy pattern's verdict says: 1.5x.
                double scale = swing.Heavy ? Combat.Patterns.RingStrike.HeavyHitScale : 1;
                int roll = (int)Math.Round(enemy.RollAttack(_random) * scale);
                taken = Hero.TakeDamage(roll);
                int drained = enemy.Drain(taken);
                if (drained > 0) EnemyHealed?.Invoke(drained);
            }

            var outcome = new StrikeOutcome(
                rawJudgement, judgement, dealt, taken, critical, raged, swing.Heavy, enemy.IsDead, Hero.IsDead);
            StrikeResolved?.Invoke(outcome);

            if (Hero.IsDead)
            {
                End(RunOutcome.Fallen, enemy.Name);
            }
            else if (enemy.IsDead)
            {
                DefeatEnemy();
            }

            return outcome;
        }

        // ---------- Potions ----------

        public PotionResult DrinkHealthPotion()
        {
            if (IsOver || Phase == RunPhase.NotStarted) return PotionResult.Refused(PotionRefusal.RunOver);
            var result = _legacy ? Hero.DrinkHealthPotion(Depth) : Hero.DrinkHealthPotion(Depth, _random, DenBalance.PotionHealScale);
            if (result.Accepted)
            {
                Stats.PotionsDrunk++;
                HealthPotionDrunk?.Invoke(result);
            }

            return result;
        }

        public PotionResult DrinkRagePotion()
        {
            if (IsOver || Phase == RunPhase.NotStarted) return PotionResult.Refused(PotionRefusal.RunOver);
            var result = Hero.DrinkRagePotion();
            if (result.Accepted)
            {
                Stats.PotionsDrunk++;
                RagePotionDrunk?.Invoke(result);
            }

            return result;
        }

        // ---------- Moving on ----------

        /// <summary>After a fight or a room, on to the next slot of the floor.</summary>
        public void NextEncounter()
        {
            if (Phase != RunPhase.EnemyDefeated && Phase != RunPhase.RoomCleared)
            {
                throw new InvalidOperationException($"{nameof(NextEncounter)} needs phase {RunPhase.EnemyDefeated} or {RunPhase.RoomCleared}, but the run is {Phase}.");
            }

            if (OfferEvent()) return;
            StartSlot();
        }

        /// <summary>True at a floor gate when the mode lets the hero leave.</summary>
        public bool CanEscape => Phase == RunPhase.FloorCleared && Rules.EscapeAllowed && !GateSealed && !EventGateShut;

        public void Descend()
        {
            Require(RunPhase.FloorCleared, nameof(Descend));
            if (IsBossRush)
            {
                _rushIndex++;
                Floor = RushFloor(_rushIndex);
                // A full belt turns the potion into gold, as everywhere else.
                for (int i = 0; i < Rules.PotionsBetweenBosses; i++) AddGold(GivePotions(1, 0).Gold);
            }
            else
            {
                Floor++;
            }

            Slot = 0;
            StartSlot();
        }

        public RunResult Escape()
        {
            Require(RunPhase.FloorCleared, nameof(Escape));
            if (!Rules.EscapeAllowed) throw new InvalidOperationException($"There is no escape in {Mode}.");
            if (GateSealed) throw new InvalidOperationException("The pact seals the gate after a boss: clear one more floor.");
            if (EventGateShut) throw new InvalidOperationException("This floor's gate is shut: the only way on is down.");
            int toll = GateToll;
            if (toll > 0)
            {
                Gold -= toll;
                _report.GateToll = toll;
            }

            End(RunOutcome.Escaped, null);
            return Result;
        }

        // ---------- Event rooms ----------

        /// <summary>Builds the room's minigame as the hero walks in (once; later calls return the same one).</summary>
        public Challenge OpenRoom()
        {
            Require(RunPhase.EventRoom, nameof(OpenRoom));
            if (CurrentRoom.Challenge == null)
            {
                var context = new MinigameContext(Floor, Tempo * Profile.MinigameSpeedScale, Profile.Timing);
                CurrentRoom.Challenge = MinigameFactory.Create(CurrentRoom.Id, context, _random);
            }

            return CurrentRoom.Challenge;
        }

        /// <summary>Pays the room's prize, or its penalty, for the minigame's one verdict.</summary>
        public RoomResult ResolveRoom(ChallengeVerdict verdict)
        {
            Require(RunPhase.EventRoom, nameof(ResolveRoom));
            var room = CurrentRoom;
            var result = RoomRewards.For(room.Id, verdict, Floor, Hero.MaxHp);
            double goldScale = DenBalance.RoomGoldScale * Profile.RunGoldScale * (room.Id == MinigameId.RatChase ? Profile.GoldRatRewardScale : 1);
            int gold = Scaled(result.Gold, goldScale);

            int health = Profile.NoEventPotions ? 0 : result.HealthPotions;
            int rage = Profile.NoEventPotions ? 0 : result.RagePotions;
            var given = GivePotions(health, rage);
            result.HealthPotions = given.Health;
            result.RagePotions = given.Rage;
            gold += given.Gold;
            result.Gold = gold;
            Gold += gold;
            Stats.RoomGold += gold;

            if (result.AttackBonus > 0) Hero.AddAttack(result.AttackBonus);
            if (result.Damage > 0) result.Damage = Hero.TakeDamage(result.Damage);

            if (room.Challenge != null) Stats.Seconds += room.Challenge.Elapsed;
            if (!Stats.MinigamesPlayed.Contains(room.Id)) Stats.MinigamesPlayed.Add(room.Id);
            if (result.Perfect && !Stats.MinigamesPerfected.Contains(room.Id)) Stats.MinigamesPerfected.Add(room.Id);
            if (verdict.Judgement.Lands()) Stats.RoomsWon++;
            CountJudgement(verdict.Judgement);
            room.Result = result;

            if (Hero.IsDead)
            {
                RoomResolved?.Invoke(result);
                End(RunOutcome.Fallen, room.Info.RoomName);
                return result;
            }

            bool last = Slot >= LastSlot;
            Phase = last ? RunPhase.FloorCleared : RunPhase.RoomCleared;
            RoomResolved?.Invoke(result);
            if (last) ClearFloor();
            return result;
        }

        // ---------- Once-per-run tricks ----------

        /// <summary>Gatekey: once per run, walk past a non-boss enemy (no kill, no loot).</summary>
        public bool CanUseGatekey => Profile.HasGatekey && !_gatekeyUsed && Phase == RunPhase.Fighting && !Current.IsBoss;

        public void UseGatekey()
        {
            if (!CanUseGatekey) throw new InvalidOperationException("The Gatekey cannot open this way now.");
            _gatekeyUsed = true;
            PassCurrent();
        }

        /// <summary>Silver Tongue: a wounded boss (under 50% HP) lets the hero pass for a share of the gold carried.</summary>
        public bool CanBargain =>
            Profile.CanBargain && Phase == RunPhase.Fighting && Current.IsBoss && !Current.Bargained
            && Current.Enemy.HpShare < GeneTuning.BargainBossHpFraction;

        public int BargainCost => (int)Math.Round(Gold * Profile.BargainGoldShare, MidpointRounding.AwayFromZero);

        public void Bargain()
        {
            if (!CanBargain) throw new InvalidOperationException("The boss will not bargain now.");
            Current.Bargained = true;
            Gold -= BargainCost;
            Stats.Bargains++;
            PassCurrent();
        }

        // ---------- For the duel ----------

        /// <summary>The enemy of the current fight fell to the duel.</summary>
        internal void OnEnemyDefeated()
        {
            if (Phase != RunPhase.Fighting) return;
            DefeatEnemy();
        }

        /// <summary>The hero fell in the current fight.</summary>
        internal void OnHeroFell()
        {
            if (IsOver) return;
            End(RunOutcome.Fallen, Current?.Enemy.Name);
        }

        /// <summary>Counts a verdict toward the Perfect streak and the Perfect count.</summary>
        internal void CountJudgement(StrikeJudgement judgement)
        {
            _perfectStreak = PerfectRow.After(_perfectStreak, judgement);
            if (judgement != StrikeJudgement.Perfect) return;
            Stats.Perfects++;
            Stats.LongestPerfectStreak = Math.Max(Stats.LongestPerfectStreak, _perfectStreak);
        }

        /// <summary>Perfects in a row as this run counts them now; the fight shows the row from it (<see cref="PerfectRow"/>).</summary>
        public int PerfectsInARow => _perfectStreak;

        /// <summary>
        /// Puts found potions in the bag. Teetotaler's rage potions and
        /// Glutton's extras turn into gold per floor; returns what was kept and the gold.
        /// </summary>
        internal PotionGift GivePotions(int health, int rage)
        {
            var gift = new PotionGift();
            for (int i = 0; i < health; i++)
            {
                if (Hero.TryAddHealthPotion()) gift.Health++;
                else gift.Gold += Scaled(Profile.CappedPotionGoldPerFloor * Floor, Profile.RunGoldScale);
            }

            Stats.PotionsFound += gift.Health;
            for (int i = 0; i < rage; i++)
            {
                if (Profile.NeverDrinksRage) gift.Gold += Scaled(Profile.RagePotionGoldPerFloor * Floor, Profile.RunGoldScale);
                else if (Hero.TryAddRagePotion()) gift.Rage++;
                else gift.Gold += Scaled(Profile.CappedPotionGoldPerFloor * Floor, Profile.RunGoldScale);
            }

            Stats.PotionsFound += gift.Rage;
            return gift;
        }

        internal void AddGold(int gold)
        {
            if (gold > 0) Gold += gold;
        }

        /// <summary>Hypochondriac: drinks a health potion by itself under its share of max HP.</summary>
        internal PotionResult? AutoDrink()
        {
            if (Profile.AutoDrinkBelowHp <= 0 || Hero.IsDead || Hero.HpShare >= Profile.AutoDrinkBelowHp || Hero.HealthPotions <= 0) return null;
            var result = DrinkHealthPotion();
            return result.Accepted ? result : (PotionResult?)null;
        }

        internal sealed class PotionGift
        {
            public int Health;
            public int Rage;
            public int Gold;
        }

        // ---------- Slots ----------

        private int LastSlot => _legacy ? Balance.FloorSize : IsBossRush ? 1 : Rules.Endless ? int.MaxValue : Balance.FloorSize;

        /// <summary>Rooms on a floor before its gate: five, one in the Boss Rush, and no end (int.MaxValue) in the Gauntlet.</summary>
        public int FloorSlots => LastSlot;

        private void StartSlot()
        {
            Slot++;
            Depth++;
            if (_legacy)
            {
                StartLegacyEncounter();
                return;
            }

            if (IsBossRush) Depth = Floor * Balance.FloorSize;
            if (Slot == 1 || _plan == null || _plan.Floor != Floor)
            {
                _plan = Rules.UsesBiomes && !IsBossRush ? _schedule.Plan(Floor, _random) : new FloorPlan(Floor, null);
                _floorStartSeconds = Stats.Seconds;
                StartFloorEvents();
                FloorStarted?.Invoke(_plan);
            }

            if (_plan.IsEventSlot(Slot))
            {
                CurrentRoom = new EventRoom(_plan.EventRoom.Value, Floor, Slot);
                Phase = RunPhase.EventRoom;
                RoomEntered?.Invoke(CurrentRoom);
                return;
            }

            var encounter = IsBossRush ? RushBoss()
                : Rules.Endless ? GauntletEnemy()
                : Rules.UsesBiomes ? BiomeEnemy()
                : ClassicEnemy();
            Begin(encounter);
        }

        private void StartLegacyEncounter()
        {
            var enemy = EncounterFactory.CreateEnemy(Floor, Slot, Depth, ServantsMet, _random);
            if (enemy.Kind == EnemyKind.Servant) ServantsMet++;
            if (enemy.IsBoss) ServantsMet = 0;
            Begin(new Encounter(Floor, Slot, Depth, enemy));
        }

        private void Begin(Encounter encounter)
        {
            Current = encounter;
            Hero.StartFight();
            if (!Stats.EnemiesMet.Contains(encounter.Enemy.Definition.Id)) Stats.EnemiesMet.Add(encounter.Enemy.Definition.Id);
            Stats.Meet(CodexKnowledge.EnemyKey(encounter.Enemy.Definition.Id));
            if (encounter.IsElite) Stats.ElitesMet.Add(encounter.Enemy.Definition.Id);
            Phase = RunPhase.Fighting;
            EncounterStarted?.Invoke(Current);
        }

        private Encounter BiomeEnemy()
        {
            if (Balance.IsBossSlot(Floor, Slot))
            {
                return BossEncounter(WakesUltimate(Floor) ? BossId.UltimateGalio : BossCatalog.BossFor(Floor), Floor);
            }

            if (Slot == FourthSlot.Slot)
            {
                var plan = Profile.EliteEveryFloor ? new FourthSlotPlan(FourthSlotKind.Elite, null) : FourthSlot.Roll(Floor, ShadeCandidates(), _random, Profile.EliteChanceScale);
                if (plan.Kind == FourthSlotKind.Common && GildedHostCalls()) plan = new FourthSlotPlan(FourthSlotKind.Elite, null);
                if (plan.Kind == FourthSlotKind.FallenKin)
                {
                    var shade = Fight(EnemyCatalog.FallenKin(plan.Shade));
                    shade.UseShadeMoves(plan.Shade, Floor);
                    return Finish(shade);
                }

                if (plan.Kind == FourthSlotKind.Elite) return Finish(GildedElite());
            }

            if (Slot == PactTuning.SecondEliteSlot && PactRules.GildedHostRank(Profile.Pact) >= 2 && Floor >= PactTuning.EliteFirstFloor
                && !Profile.GoldRatEveryFloor && _pactRandom.Percent(PactTuning.SecondElitePercent))
            {
                return Finish(GildedElite());
            }

            if (Profile.GoldRatEveryFloor && Slot == GoldRatSlot)
            {
                var rat = Fight(EnemyCatalog.Find(GoldRatId));
                rat.UseBiomeMoves(GoldRatId, Floor);
                return Finish(rat);
            }

            var wanderer = RollWanderer();
            if (wanderer != null) return Finish(wanderer);

            var definition = PickCommon(eliteOnly: false);
            var encounter = Fight(definition);
            encounter.UseBiomeMoves(definition.Id, Floor);
            return Finish(encounter);
        }

        private Encounter ClassicEnemy()
        {
            if (Balance.IsBossSlot(Floor, Slot))
            {
                var galio = new Encounter(Floor, Slot, Depth, new Boss(Cursed(EnemyCatalog.Galio), Floor, Depth, ServantsMet), LastSlot);
                galio.UseBossMoves(BossId.Galio, Floor, 1, classic: true);
                ServantsMet = 0;
                return galio;
            }

            if (Floor >= 2)
            {
                int roll = _random.Range(1, 100);
                if (roll <= Balance.MonkEncounterPercent) return new Encounter(Floor, Slot, Depth, new OneHitMonk(Floor, Depth), LastSlot);
                if (roll <= Balance.MonkEncounterPercent + Balance.ServantEncounterPercent)
                {
                    ServantsMet++;
                    return new Encounter(Floor, Slot, Depth, new StandardEnemy(Cursed(EnemyCatalog.Servant), Floor, Depth, _random), LastSlot);
                }
            }

            var commons = EnemyCatalog.Commons;
            var definition = commons[_random.Range(0, commons.Count - 1)];
            return new Encounter(Floor, Slot, Depth, new StandardEnemy(Cursed(definition), Floor, Depth, _random), LastSlot);
        }

        private Encounter GauntletEnemy()
        {
            int step = Kills / Math.Max(1, Rules.GauntletStepKills);
            int tier = Math.Min(BiomeCatalog.MaxTier, 1 + step);
            var combo = new ComboRange(1, Math.Min(BiomeCatalog.DeepComboMax, 1 + step));
            var pool = BiomeCatalog.AllResidents;
            var set = pool[_random.Range(0, pool.Count - 1)];
            var encounter = Fight(EnemyCatalog.Find(set.EnemyId));
            encounter.UseTierMoves(set.EnemyId, tier, combo);
            return Finish(encounter);
        }

        private Encounter RushBoss() => BossEncounter(Rules.BossRushSequence[_rushIndex], Floor);

        private Encounter BossEncounter(BossId boss, int floor)
        {
            var enemy = new Boss(Cursed(EnemyCatalog.BossDefinition(boss)), Floor, Depth, ServantsMet);
            var encounter = new Encounter(Floor, Slot, Depth, enemy, LastSlot);
            encounter.UseBossMoves(boss, floor, Profile.BossStartPhase, classic: false, wardensRank: PactRules.WardensRank(Profile.Pact));
            encounter.LengthenCombos(Profile.ComboLengthBonus);
            ServantsMet = 0;
            return encounter;
        }

        /// <summary>The Monk and the Servant roam every floor from 2 on, at their first-edition odds.</summary>
        private Encounter RollWanderer()
        {
            if (Floor < 2) return null;
            int roll = _random.Range(1, 100);
            if (roll <= Balance.MonkEncounterPercent)
            {
                var monk = new Encounter(Floor, Slot, Depth, new OneHitMonk(Floor, Depth), LastSlot);
                monk.UseBiomeMoves(EnemyCatalog.Monk.Id, Floor);
                return monk;
            }

            if (roll <= Balance.MonkEncounterPercent + Balance.ServantEncounterPercent)
            {
                ServantsMet++;
                var servant = Fight(EnemyCatalog.Servant);
                servant.UseBiomeMoves(EnemyCatalog.Servant.Id, Floor);
                return servant;
            }

            return null;
        }

        /// <summary>An elite of the floor's biome; Gilded Host 2 gives it a second extra trait on the pact's dice.</summary>
        private Encounter GildedElite()
        {
            var common = PickCommon(eliteOnly: true);
            var trait = EliteRules.PickTrait(common.Traits, _random);
            var traits = EliteRules.Apply(common.Traits, trait);
            EliteTrait? second = null;
            if (PactRules.GildedHostRank(Profile.Pact) >= 2)
            {
                second = EliteRules.PickTrait(traits, _pactRandom);
                traits = EliteRules.AddTrait(traits, second.Value);
            }

            var elite = Fight(new EnemyDefinition(common.Id, common.Name, common.Archetype, common.Kind, common.Variant, traits));
            elite.UseBiomeMoves(common.Id, Floor);
            elite.MakeElite(trait, second);
            return elite;
        }

        /// <summary>
        /// Gilded Host: an ordinary fourth slot turns elite on the pact's own
        /// dice: from floor 2, and so that <see cref="PactTuning.ElitePercent"/> of fourth slots in all are elites.
        /// </summary>
        private bool GildedHostCalls()
        {
            if (PactRules.GildedHostRank(Profile.Pact) < 1 || Floor < PactTuning.EliteFirstFloor) return false;
            bool baseCanRoll = Floor >= EliteRules.FirstFloor;
            int percent = baseCanRoll
                ? (int)Math.Round(100.0 * (PactTuning.ElitePercent - EliteRules.Percent) / (100 - EliteRules.Percent))
                : PactTuning.ElitePercent;
            return _pactRandom.Percent(percent);
        }

        private const string GoldRatId = "gold-rat";

        /// <summary>Treasure Nose: the slot a Gold Rat takes on every floor.</summary>
        private const int GoldRatSlot = 2;

        /// <summary>A common of the floor's biome; Lucky makes the Gold Rat more likely, and it never turns elite.</summary>
        private EnemyDefinition PickCommon(bool eliteOnly)
        {
            var pool = BiomeCatalog.PoolFor(Floor);
            double total = 0;
            foreach (var set in pool) total += Weight(set.EnemyId, eliteOnly);
            double roll = _random.NextDouble() * total;
            foreach (var set in pool)
            {
                roll -= Weight(set.EnemyId, eliteOnly);
                if (roll < 0) return EnemyCatalog.Find(set.EnemyId);
            }

            for (int i = pool.Count - 1; i >= 0; i--)
            {
                if (Weight(pool[i].EnemyId, eliteOnly) > 0) return EnemyCatalog.Find(pool[i].EnemyId);
            }

            throw new InvalidOperationException("The floor's pool is empty.");
        }

        private double Weight(string enemyId, bool eliteOnly)
        {
            if (eliteOnly) return EliteRules.CanBeElite(enemyId) ? 1 : 0;
            return enemyId == GoldRatId ? Profile.GoldRatScale : 1;
        }

        private IReadOnlyList<Heir> ShadeCandidates()
        {
            if (_shadesOn == null || Floor < FallenKinRules.FirstFloor) return Array.Empty<Heir>();
            var all = _shadesOn(Floor) ?? Array.Empty<Heir>();
            if (_shadesBeaten.Count == 0) return all;
            var left = new List<Heir>();
            foreach (var heir in all)
            {
                if (!_shadesBeaten.Contains(heir.Id)) left.Add(heir);
            }

            return left;
        }

        private Encounter Fight(EnemyDefinition definition) =>
            new Encounter(Floor, Slot, Depth, new StandardEnemy(Cursed(definition), Floor, Depth, _random), LastSlot);

        /// <summary>Cursed Blood lengthens every combo; Beast Friend keeps Rats and Birds to one attack.</summary>
        private Encounter Finish(Encounter encounter)
        {
            encounter.LengthenCombos(Profile.ComboLengthBonus);
            var archetype = encounter.Enemy.Archetype;
            if (Profile.BeastsThrowOneAttack && (archetype == Archetype.Rat || archetype == Archetype.Bird)) encounter.OneAttackPerCombo();
            return encounter;
        }

        /// <summary>The den's scaling for the floor (<see cref="DenBalance"/>) and Iron Hides' HP scale, folded into the definition.</summary>
        private EnemyDefinition Cursed(EnemyDefinition definition)
        {
            double hp = DenBalance.HpScale(definition.Id, definition.Kind, Floor) * Profile.EnemyHpScale * FloorHpScale;
            double attack = DenBalance.AttackScale(definition.Id, definition.Kind) * FloorDamageScale;
            if (Math.Abs(hp - 1) < 1e-9 && Math.Abs(attack - 1) < 1e-9) return definition;
            var traits = definition.Traits.WithStats(definition.Traits.HpScale * hp, definition.Traits.AttackScale * attack);
            return new EnemyDefinition(definition.Id, definition.Name, definition.Archetype, definition.Kind, definition.Variant, traits);
        }

        private int RushFloor(int index) => Balance.BossFloorInterval * (index + 1);

        // ---------- Endings ----------

        private void DefeatEnemy()
        {
            var encounter = Current;
            var enemy = encounter.Enemy;
            Kills++;
            Stats.Kills++;
            Stats.EnemiesDefeated.Add(enemy.Definition.Id);
            if (encounter.IsElite) Stats.ElitesDefeated++;
            if (enemy.IsBoss)
            {
                BossesDefeated++;
                var boss = encounter.Boss ?? BossCatalog.FromKind(enemy.Kind);
                if (boss.HasValue) Stats.BossesDefeated.Add(boss.Value);
                TakeSpoils(boss);
            }

            if (encounter.IsFallenKin)
            {
                _shadesBeaten.Add(encounter.Shade.Id);
                Stats.ShadesLaidToRest.Add(encounter.Shade.Id);
                RecoverGear(encounter.Shade);
            }

            var loot = _legacy ? LootDrop.Roll(enemy, Depth, _random) : RollLoot(encounter);
            Gold += loot.Gold;
            Stats.KillGold += loot.Gold;
            if (_legacy) Hero.Collect(loot);
            var gear = RollGear(encounter);
            if (gear != null)
            {
                Stats.GearFound.Add(gear);
                loot = loot.WithGear(gear);
            }

            LootDropped?.Invoke(loot);
            if (gear != null) GearDropped?.Invoke(gear);

            if (!_legacy && Rules.Endless && Rules.GauntletPotionKills > 0 && Kills % Rules.GauntletPotionKills == 0) AddGold(GivePotions(1, 0).Gold);
            OnFightWon(encounter);
            AfterSlot();
        }

        /// <summary>Laying a shade to rest finds the body: the best item for sure and each other at a chance.</summary>
        private void RecoverGear(Heir fallen)
        {
            if (_gearRandom == null || _bodyOf == null) return;
            var held = _bodyOf(fallen.Id);
            if (held == null || held.Count == 0) return;
            var back = GearBodyRules.Recover(held, _gearRandom);
            if (back.Count == 0) return;
            var recovery = new GearRecovery(fallen, back, held.Count);
            Stats.GearFound.AddRange(back);
            Stats.GearRecoveries.Add(recovery);
            GearRecovered?.Invoke(recovery);
        }

        /// <summary>Gear from the kill: bosses always (Rare or better), elites often (Uncommon or better), the rest rarely.</summary>
        private GearItem RollGear(Encounter encounter)
        {
            if (_gearRandom == null) return null;
            var source = encounter.IsBoss ? DropSource.Boss : encounter.IsElite ? DropSource.Elite : DropSource.Common;
            bool first = GearDrops.FirstKillDrops && Stats.FirstFind == null;
            var item = GearDrops.Roll(source, encounter.Floor, _gearRandom, PactRules.LootShift(Profile.Blight), first, Profile.Blight);
            if (first) Stats.FirstFind = item;
            return item;
        }

        /// <summary>The Gatekey and the Bargain: the slot passes with no kill and no loot.</summary>
        private void PassCurrent()
        {
            OnFightPassed();
            AfterSlot();
        }

        private void AfterSlot()
        {
            if (Current.IsLastOnFloor) ClearFloor();
            else Phase = RunPhase.EnemyDefeated;
        }

        /// <summary>
        /// The floor's last slot is behind the hero, however it was passed (a kill, a
        /// Bargain, the Gatekey, a room): the one place a floor is counted. The Boss
        /// Rush ends here after its last boss.
        /// </summary>
        private void ClearFloor()
        {
            OnFloorEnd();
            Phase = RunPhase.FloorCleared;
            Stats.FloorsCleared++;
            FloorCleared?.Invoke(Floor);
            if (IsBossRush && _rushIndex >= Rules.BossRushSequence.Count - 1) End(RunOutcome.Escaped, null);
        }

        /// <summary>Kill gold after every scale, a potion roll for each kind (an elite always drops a health potion).</summary>
        private LootDrop RollLoot(Encounter encounter)
        {
            var enemy = encounter.Enemy;
            bool bare = encounter.IsElite && PactRules.ElitesBare(Profile.Pact);
            double scale = (bare ? 1 : encounter.GoldMultiplier) * DenBalance.KillGoldScale * Profile.KillGoldScale * Profile.RunGoldScale * KillGoldTwist();
            if (enemy.Kind == EnemyKind.GoldRat) scale *= Profile.GoldRatRewardScale;
            int gold = Scaled(DenBalance.KillGold(enemy.Kind, enemy.GoldReward), scale) + ReturnStolen(encounter);

            double drops = DenBalance.PotionDropScale * Profile.PotionDropScale;
            bool health = (encounter.IsElite && !bare) || _random.Percent(Clamp(Balance.HealthPotionDropPercent(Depth) * drops));
            bool rage = _random.Percent(Clamp(Balance.RagePotionDropPercent * drops));
            var gift = GivePotions(health ? 1 : 0, rage ? 1 : 0);
            return new LootDrop(gold + gift.Gold, gift.Health > 0, gift.Rage > 0);
        }

        private void End(RunOutcome outcome, string killer)
        {
            bool escaped = outcome == RunOutcome.Escaped;
            Result = new RunResult(
                outcome,
                goldBanked: escaped ? Gold : 0,
                goldLost: escaped ? 0 : Gold,
                floor: Floor,
                depth: Depth,
                kills: Kills,
                bossesDefeated: BossesDefeated);
            _report.Outcome = outcome;
            _report.Floor = Math.Max(1, Floor);
            _report.GoldCarried = Gold;
            _report.KillerName = escaped ? null : killer;
            Phase = escaped ? RunPhase.Escaped : RunPhase.Fallen;
            Ended?.Invoke(Result);
        }

        private static int Scaled(int amount, double scale) =>
            amount <= 0 ? 0 : Math.Max(0, (int)Math.Round(amount * scale, MidpointRounding.AwayFromZero));

        private static int Clamp(double percent) => Math.Max(0, Math.Min(100, (int)Math.Round(percent, MidpointRounding.AwayFromZero)));

        private void Require(RunPhase expected, string action)
        {
            if (Phase != expected)
            {
                throw new InvalidOperationException($"{action} needs phase {expected}, but the run is {Phase}.");
            }
        }
    }
}
