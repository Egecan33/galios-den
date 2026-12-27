using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.World
{
    /// <summary>The den events of unity/DESIGN.md: choice cards met between fights. Saved by name, so new ones go at the end.</summary>
    public enum DenEventId
    {
        ShutGate,
        CarvedHall,
        OpenLedger,
        LingeringShade,
        RankDeeper,
        BuckledPack,
        QuenchingTrough,
        HoodedTrader,
        WhisperingIdol,
        TitheBowl,
    }

    /// <summary>One thing a choice does. The number's meaning is given per kind.</summary>
    public enum DenEffectKind
    {
        /// <summary>Gain <c>n * floor</c> gold, through the heir's run-gold scale.</summary>
        Gold,

        /// <summary>Pay <c>n * floor</c> gold. Silver Tongue haggles a quarter off.</summary>
        Pay,

        /// <summary>Lose n% of the gold carried.</summary>
        GoldShare,

        /// <summary>Heal n% of max HP.</summary>
        Heal,

        /// <summary>Lose n% of max HP. Never kills: it stops at 1 HP.</summary>
        Hurt,

        HealthPotion,

        RagePotion,

        /// <summary>+n attack for the rest of the run.</summary>
        Attack,

        /// <summary>The next fight starts with n more Focus.</summary>
        Focus,

        /// <summary>Kills on the rest of this floor pay n% more.</summary>
        FloorGold,

        /// <summary>Enemies on the rest of this floor have n% more HP and hit n/2 % harder.</summary>
        FloorDanger,

        /// <summary>Enemies on the rest of this floor hit n% harder.</summary>
        FloorDamage,

        /// <summary>This floor's gate has no ESCAPE: the only way on is down.</summary>
        SealGate,

        /// <summary>Enemies hit n% harder until the run ends.</summary>
        RunDamage,

        /// <summary>Kills pay n% more until the run ends.</summary>
        RunKillGold,

        /// <summary>The shade of the strongest thing killed this run opens the next n fights with a blow.</summary>
        BindShade,

        /// <summary>The Carved Hall's three orders, to be done in order before the floor ends.</summary>
        Vow,

        /// <summary>A line of the Ledger for the next fight; n is a <see cref="DenTrialKind"/>.</summary>
        Trial,
    }

    /// <summary>What a carved order asks for.</summary>
    public enum DenDeed
    {
        Parry,
        PerfectSlash,
        Stagger,
        Kill,
    }

    /// <summary>The Ledger's lines.</summary>
    public enum DenTrialKind
    {
        /// <summary>Win the next fight without taking a blow.</summary>
        Untouched,

        /// <summary>Land <see cref="DenEventTuning.TrialPerfects"/> Perfects in the next fight.</summary>
        Perfects,
    }

    public readonly struct DenEffect
    {
        public DenEffect(DenEffectKind kind, int amount = 1)
        {
            Kind = kind;
            Amount = amount;
        }

        public DenEffectKind Kind { get; }

        public int Amount { get; }

        public override string ToString() => $"{Kind} {Amount}";
    }

    /// <summary>The numbers of the events that are not on a catalog row.</summary>
    public static class DenEventTuning
    {
        /// <summary>The first floor that can hold an event.</summary>
        public const int FirstFloor = 2;

        /// <summary>
        /// A prize written <c>n * floor</c> on a card, in coins: through
        /// <see cref="GaliosDen.Core.Rules.DenBalance.RoomGoldScale"/> like the event
        /// rooms' gold, so a card pays on the scale of the rest of the den (1 at
        /// least). Prices (<c>Pay</c>) are written in coins and are not scaled.
        /// </summary>
        public static int Gold(int perFloor, int floor) =>
            perFloor <= 0 ? 0 : Math.Max(1, (int)Math.Round(perFloor * Math.Max(1, floor) * GaliosDen.Core.Rules.DenBalance.RoomGoldScale, MidpointRounding.AwayFromZero));

        /// <summary>The card comes up after this slot's fight.</summary>
        public const int AfterSlot = 1;

        /// <summary>Share of floors with an event; never two floors in a row without one.</summary>
        public const int Percent = 50;

        /// <summary>The Tithe Bowl's coins, <c>n * floor</c> on the rooms' gold scale: 70, up from 25 when prizes took that scale, so a whole heir still finds them worth the blood.</summary>
        public const int BowlGoldPerFloor = 70;

        /// <summary>The Tithe Bowl's bite in percent of max HP: 5, down from 10.</summary>
        public const int BowlHurtPercent = 5;

        /// <summary>An event is this many times as likely in its home biome.</summary>
        public const int HomeWeight = 3;

        /// <summary>Silver Tongue: what a haggled price costs, in percent.</summary>
        public const int HagglePercent = 75;

        /// <summary>A share of the purse paid as a price is never less than this much gold, so a thin purse buys nothing for free.</summary>
        public const int ShareMinGold = 5;

        /// <summary>The Carved Hall: orders in a vow, the prize for keeping it and the price of breaking it.</summary>
        public const int VowDeeds = 3;

        public const int VowGoldPerFloor = 45;

        public const int VowHealthPotions = 1;

        public const int VowBrokenHurtPercent = 20;

        /// <summary>The Ledger's hard line: no blow taken in the next fight.</summary>
        public const int UntouchedGoldPerFloor = 50;

        public const int UntouchedRagePotions = 1;

        /// <summary>The Ledger's easy line: this many Perfects in the next fight.</summary>
        public const int TrialPerfects = 3;

        public const int PerfectsGoldPerFloor = 20;

        /// <summary>The Lingering Shade: share of the enemy's max HP its blow takes, in percent, when it was an elite, a boss or kin…</summary>
        public const int StrongShadePercent = 20;

        /// <summary>…and when it was only a common.</summary>
        public const int WeakShadePercent = 10;

        /// <summary>A bound shade's blow against a boss is cut to this share.</summary>
        public const double ShadeBossScale = 0.5;
    }

    /// <summary>One choice on a card: what it costs, the odds if it has any, and what follows.</summary>
    public sealed class DenChoiceInfo
    {
        private static readonly DenEffect[] Nothing = new DenEffect[0];

        internal DenChoiceInfo(string label, string wonText, DenEffect[] cost = null, DenEffect[] win = null, int odds = 100, DenEffect[] lose = null, string lostText = null)
        {
            if (odds < 1 || odds > 100) throw new ArgumentOutOfRangeException(nameof(odds));
            Label = label;
            Cost = cost ?? Nothing;
            Odds = odds;
            Win = win ?? Nothing;
            Lose = lose ?? Nothing;
            WonText = wonText;
            LostText = lostText ?? wonText;
        }

        public string Label { get; }

        /// <summary>Paid up front. A choice whose cost cannot be paid cannot be taken.</summary>
        public IReadOnlyList<DenEffect> Cost { get; }

        /// <summary>Chance of the good outcome in percent; 100 is certain.</summary>
        public int Odds { get; }

        public bool IsRisky => Odds < 100;

        public IReadOnlyList<DenEffect> Win { get; }

        public IReadOnlyList<DenEffect> Lose { get; }

        /// <summary>The line the card shows after the choice, for each outcome.</summary>
        public string WonText { get; }

        public string LostText { get; }
    }

    /// <summary>One row of the den events table.</summary>
    public sealed class DenEventInfo
    {
        internal DenEventInfo(DenEventId id, string title, BiomeId? home, string[] story, DenChoiceInfo[] choices,
            bool oncePerRun = false, bool notOnBossFloors = false, bool needsEscape = false, int fromFloor = DenEventTuning.FirstFloor)
        {
            Id = id;
            Title = title;
            Home = home;
            Story = story;
            Choices = choices;
            OncePerRun = oncePerRun;
            NotOnBossFloors = notOnBossFloors;
            NeedsEscape = needsEscape;
            FromFloor = fromFloor;
        }

        public DenEventId Id { get; }

        public string Title { get; }

        /// <summary>The biome where it is <see cref="DenEventTuning.HomeWeight"/> times as likely; null when it belongs nowhere.</summary>
        public BiomeId? Home { get; }

        /// <summary>Two or three short lines. "{kin}" and "{shade}" are filled in when the card is dealt.</summary>
        public IReadOnlyList<string> Story { get; }

        public IReadOnlyList<DenChoiceInfo> Choices { get; }

        /// <summary>The Ledger: at most once in a run, even when every other event has come round again.</summary>
        public bool OncePerRun { get; }

        public bool NotOnBossFloors { get; }

        /// <summary>The Shut Gate only means something where the mode has an escape.</summary>
        public bool NeedsEscape { get; }

        /// <summary>The first floor it can be dealt on.</summary>
        public int FromFloor { get; }

        public bool CanAppear(int floor, bool bossFloor, bool escapeAllowed) =>
            floor >= FromFloor && !(NotOnBossFloors && bossFloor) && !(NeedsEscape && !escapeAllowed);

        public int WeightOn(int floor)
        {
            var biome = BiomeCatalog.BiomeFor(floor);
            return Home.HasValue && Home.Value == biome ? DenEventTuning.HomeWeight : 1;
        }
    }

    /// <summary>The ten den events of unity/DESIGN.md, indexed by <see cref="DenEventId"/>.</summary>
    public static class DenEventCatalog
    {
        private static readonly DenEventInfo[] Events =
        {
            new DenEventInfo(DenEventId.ShutGate, "The Shut Gate", null,
                new[] { "Stone grinds behind you: the way up is closing.", "The den pays double to those it keeps." },
                new[]
                {
                    new DenChoiceInfo("Let it shut", "The gate slams. Nothing down here is hiding any more.",
                        win: new[] { E(DenEffectKind.FloorGold, 100), E(DenEffectKind.SealGate) }),
                    new DenChoiceInfo("Hold it open", "You wedge a bone in the gap. The way up stays yours."),
                },
                notOnBossFloors: true, needsEscape: true),

            new DenEventInfo(DenEventId.CarvedHall, "The Carved Hall", null,
                new[] { "Three statues face the far door.", "Each has an order cut into its chest, and they are numbered." },
                new[]
                {
                    new DenChoiceInfo("Swear to obey", "The statues turn their heads to watch you go.",
                        win: new[] { E(DenEffectKind.Vow) }),
                    new DenChoiceInfo("Pry out their eyes", "The gems come loose. The floor does not forgive it.",
                        win: new[] { E(DenEffectKind.Gold, 15), E(DenEffectKind.FloorDamage, 15) }),
                    new DenChoiceInfo("Bow and pass", "You bow. Nothing moves."),
                }),

            new DenEventInfo(DenEventId.OpenLedger, "The Open Ledger", BiomeId.HexLibrary,
                new[] { "A ledger lies open at your family's name.", "Today's line is blank, and the pen is already wet." },
                new[]
                {
                    new DenChoiceInfo("Sign the hard line", "The ink dries red. The ledger is watching the next fight.",
                        win: new[] { E(DenEffectKind.Trial, (int)DenTrialKind.Untouched) }),
                    new DenChoiceInfo("Sign the easy line", "The ink dries black. The ledger is watching the next fight.",
                        win: new[] { E(DenEffectKind.Trial, (int)DenTrialKind.Perfects) }),
                    new DenChoiceInfo("Shut the book", "The ledger fines idle hands. Your purse is lighter.",
                        win: new[] { E(DenEffectKind.GoldShare, 10) }),
                },
                oncePerRun: true),

            new DenEventInfo(DenEventId.LingeringShade, "The Lingering Shade", BiomeId.ShadowCourt,
                new[] { "Something has followed you down:", "the shade of {shade}. It has not decided whose it is." },
                new[]
                {
                    new DenChoiceInfo("Bind it with blood", "It drinks, and falls in behind you.",
                        cost: new[] { E(DenEffectKind.Hurt, 12) }, win: new[] { E(DenEffectKind.BindShade, 3) }),
                    new DenChoiceInfo("Bind it with gold", "It counts the coins twice, and falls in behind you.",
                        cost: new[] { E(DenEffectKind.Pay, 25) }, win: new[] { E(DenEffectKind.BindShade, 3) }),
                    new DenChoiceInfo("Lay it to rest", "It thins out like breath. You feel lighter.",
                        win: new[] { E(DenEffectKind.Heal, 10), E(DenEffectKind.Focus, 2) }),
                }),

            new DenEventInfo(DenEventId.RankDeeper, "A Rank Deeper", null,
                new[] { "The air is wrong. These halls are a rank worse", "than the stair promised, and the things here know it." },
                new[]
                {
                    new DenChoiceInfo("Push through", "You draw. Deeper things pay better.",
                        win: new[] { E(DenEffectKind.FloorDanger, 30), E(DenEffectKind.FloorGold, 75) }),
                    new DenChoiceInfo("Go quiet", "Not a sound. The floor never learns you were here.",
                        odds: 60, lose: new[] { E(DenEffectKind.FloorDanger, 30) }, lostText: "A buckle rings on stone. They heard."),
                    new DenChoiceInfo("Throw them your purse", "Coins scatter down a side hall, and the floor follows them.",
                        cost: new[] { E(DenEffectKind.GoldShare, 20) }),
                }),

            new DenEventInfo(DenEventId.BuckledPack, "The Buckled Pack", BiomeId.Crypt,
                new[] { "A pack against the wall, still buckled.", "{kin}" },
                new[]
                {
                    new DenChoiceInfo("Take the flask", "Still sealed. Still good.",
                        win: new[] { E(DenEffectKind.HealthPotion) }),
                    new DenChoiceInfo("Take the purse", "Heavier than it looks.",
                        win: new[] { E(DenEffectKind.Gold, 30) }),
                    new DenChoiceInfo("Empty it out", "Flask, purse, and a red vial rolled in a sock.",
                        odds: 50, win: new[] { E(DenEffectKind.HealthPotion), E(DenEffectKind.Gold, 30), E(DenEffectKind.RagePotion) },
                        lose: new[] { E(DenEffectKind.Hurt, 15) }, lostText: "A needle in the lining. The pack was trapped."),
                }),

            new DenEventInfo(DenEventId.QuenchingTrough, "The Quenching Trough", BiomeId.OssuaryForge,
                new[] { "Black water hisses in a trough under the anvils.", "Smiths quenched blades here, and now and then themselves." },
                new[]
                {
                    new DenChoiceInfo("Quench your blade", "The edge comes out darker, and it holds.",
                        cost: new[] { E(DenEffectKind.Hurt, 15) }, win: new[] { E(DenEffectKind.Attack, 4) }),
                    new DenChoiceInfo("Drink", "Cold, and clean enough.",
                        odds: 65, win: new[] { E(DenEffectKind.Heal, 30) },
                        lose: new[] { E(DenEffectKind.Hurt, 10) }, lostText: "It was not water."),
                    new DenChoiceInfo("Walk on", "You leave the trough to its hissing."),
                }),

            new DenEventInfo(DenEventId.HoodedTrader, "The Hooded Trader", null,
                new[] { "A hooded thing squats by a tray of bottles.", "It does not look up. The prices are chalked on the floor." },
                new[]
                {
                    new DenChoiceInfo("Buy the lot", "It pockets the gold without counting.",
                        cost: new[] { E(DenEffectKind.Pay, 40) }, win: new[] { E(DenEffectKind.HealthPotion), E(DenEffectKind.RagePotion) }),
                    new DenChoiceInfo("Rob it", "You are gone before the hood turns.",
                        odds: 50, win: new[] { E(DenEffectKind.HealthPotion), E(DenEffectKind.RagePotion) },
                        lose: new[] { E(DenEffectKind.Hurt, 20) }, lostText: "There are teeth under the hood."),
                    new DenChoiceInfo("Walk on", "It does not look up."),
                }),

            new DenEventInfo(DenEventId.WhisperingIdol, "The Whispering Idol", BiomeId.HexLibrary,
                new[] { "A small idol hums on a shelf: one of the den's curses, asleep.", "It would pay to carry it. It would also hurt." },
                new[]
                {
                    new DenChoiceInfo("Carry it", "It is warm in the pack, and it does not stop humming.",
                        win: new[] { E(DenEffectKind.RunDamage, 10), E(DenEffectKind.RunKillGold, 30) }),
                    new DenChoiceInfo("Smash it", "It was hollow, and full of coins.",
                        odds: 70, win: new[] { E(DenEffectKind.Gold, 40) },
                        lose: new[] { E(DenEffectKind.Hurt, 15) }, lostText: "The curse wakes up on the way out."),
                    new DenChoiceInfo("Leave it", "The humming fades behind you."),
                }),

            new DenEventInfo(DenEventId.TitheBowl, "The Tithe Bowl", BiomeId.Crypt,
                new[] { "A stone bowl, and a slot for coins.", "Someone still tends it. The candles are new." },
                new[]
                {
                    new DenChoiceInfo("Tithe", "The candles lean toward you. The aches go.",
                        cost: new[] { E(DenEffectKind.GoldShare, 15) }, win: new[] { E(DenEffectKind.Heal, 35) }),
                    new DenChoiceInfo("Take from the bowl", "The coins are cold, and so is the hand that was not there.",
                        win: new[] { E(DenEffectKind.Gold, DenEventTuning.BowlGoldPerFloor), E(DenEffectKind.Hurt, DenEventTuning.BowlHurtPercent) }),
                    new DenChoiceInfo("Pass", "You leave the bowl as it was."),
                }),
        };

        public static IReadOnlyList<DenEventInfo> All => Events;

        public static DenEventInfo Get(DenEventId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Events.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Events[index];
        }

        /// <summary>Codex key of an event: how many times the family has met it.</summary>
        public static string Key(DenEventId id) => "event:" + id;

        /// <summary>Codex key of one choice of an event: how many times the family has taken it.</summary>
        public static string Key(DenEventId id, int choice) => "event:" + id + ":" + choice;

        private static DenEffect E(DenEffectKind kind, int amount = 1) => new DenEffect(kind, amount);
    }

    /// <summary>
    /// Which floors hold a den event and which one. It rolls on dice of its
    /// own, seeded from the run's seed, and draws the same number of times
    /// for every floor: the same seed gives the same events whatever the
    /// player does, and the fights' dice are never touched.
    /// </summary>
    public sealed class DenEventSchedule
    {
        private readonly bool _enabled;
        private readonly int _percent;
        private SeededRandom _random;

        // In the order they were dealt: the last one is the event that may not come next.
        private readonly List<DenEventId> _seen = new List<DenEventId>();
        private readonly HashSet<DenEventId> _spent = new HashSet<DenEventId>();
        private bool _previousHadEvent = true;

        public DenEventSchedule(bool enabled, double chanceScale, ulong seed)
        {
            _enabled = enabled;
            _percent = Math.Max(0, Math.Min(100, (int)Math.Round(DenEventTuning.Percent * chanceScale, MidpointRounding.AwayFromZero)));
            _random = new SeededRandom(SeedFor(seed));
        }

        /// <summary>The event dice of a run seed: far from the run's own stream.</summary>
        public static ulong SeedFor(ulong runSeed) => unchecked(runSeed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL);

        // A saved descent keeps the schedule where it stands: its dice, the events seen and spent, the chain.
        internal ulong DiceState => _random.State;

        internal IEnumerable<DenEventId> Seen => _seen;

        internal IEnumerable<DenEventId> Spent => _spent;

        internal bool PreviousHadEvent => _previousHadEvent;

        internal void Restore(ulong dice, IEnumerable<DenEventId> seen, IEnumerable<DenEventId> spent, bool previousHadEvent)
        {
            _random = new SeededRandom(dice);
            _seen.Clear();
            foreach (var id in seen)
            {
                if (!_seen.Contains(id)) _seen.Add(id);
            }

            _spent.Clear();
            _spent.UnionWith(spent);
            _previousHadEvent = previousHadEvent;
        }

        /// <summary>Plans the next floor: its event, or null. Call once per floor, in the order the floors are played.</summary>
        public DenEventId? Plan(int floor, bool bossFloor, bool escapeAllowed)
        {
            if (!_enabled || floor < DenEventTuning.FirstFloor) return null;
            bool rolled = _random.Percent(_percent);
            double pick = _random.NextDouble();
            bool has = rolled || !_previousHadEvent;
            _previousHadEvent = has;
            if (!has) return null;

            var pool = Eligible(floor, bossFloor, escapeAllowed);
            if (pool.Count == 0)
            {
                // Every event has had its turn: they come round again, except the once-per-run
                // ones, and never with the one just met.
                var last = _seen.Count > 0 ? _seen[_seen.Count - 1] : (DenEventId?)null;
                _seen.Clear();
                pool = Eligible(floor, bossFloor, escapeAllowed);
                if (pool.Count == 0) return null;
                if (pool.Count > 1) pool.RemoveAll(info => info.Id == last);
            }

            int total = 0;
            foreach (var info in pool) total += info.WeightOn(floor);
            double at = pick * total;
            var chosen = pool[pool.Count - 1];
            foreach (var info in pool)
            {
                at -= info.WeightOn(floor);
                if (at < 0)
                {
                    chosen = info;
                    break;
                }
            }

            _seen.Add(chosen.Id);
            if (chosen.OncePerRun) _spent.Add(chosen.Id);
            return chosen.Id;
        }

        private List<DenEventInfo> Eligible(int floor, bool bossFloor, bool escapeAllowed)
        {
            var pool = new List<DenEventInfo>();
            foreach (var info in DenEventCatalog.All)
            {
                if (_seen.Contains(info.Id) || _spent.Contains(info.Id)) continue;
                if (info.CanAppear(floor, bossFloor, escapeAllowed)) pool.Add(info);
            }

            return pool;
        }
    }
}
