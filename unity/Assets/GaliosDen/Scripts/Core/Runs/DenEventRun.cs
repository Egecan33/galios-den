using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Runs
{
    /// <summary>One choice as this heir sees it on this floor: the label, the stakes in real numbers, and whether it can be taken.</summary>
    public sealed class DenOption
    {
        internal DenOption(DenChoiceInfo info, string stakes, string locked)
        {
            Info = info;
            Stakes = stakes;
            Locked = locked;
        }

        public DenChoiceInfo Info { get; }

        public string Label => Info.Label;

        /// <summary>Cost, odds and outcomes in this floor's numbers: what the button shows under its label.</summary>
        public string Stakes { get; }

        /// <summary>Why the choice cannot be taken ("Not enough gold"); null when it can.</summary>
        public string Locked { get; }

        public bool Available => Locked == null;
    }

    /// <summary>What a choice did, for the card's result line and the bots.</summary>
    public sealed class DenEventResult
    {
        private readonly List<string> _changes = new List<string>();

        internal DenEventResult(int choice, bool risky)
        {
            Choice = choice;
            Risky = risky;
        }

        public int Choice { get; }

        /// <summary>True when the choice had odds.</summary>
        public bool Risky { get; }

        /// <summary>The good outcome; always true for a choice without odds.</summary>
        public bool Won { get; internal set; }

        /// <summary>The story line of the outcome.</summary>
        public string Text { get; internal set; }

        /// <summary>What changed, in numbers: "+90 gold", "-14 HP", "a health potion".</summary>
        public IReadOnlyList<string> Changes => _changes;

        /// <summary>Net gold, HP and potions of the choice.</summary>
        public int Gold { get; internal set; }

        public int Hp { get; internal set; }

        public int HealthPotions { get; internal set; }

        public int RagePotions { get; internal set; }

        internal void Add(string change) => _changes.Add(change);
    }

    /// <summary>The Carved Hall's orders and how far the heir has got.</summary>
    public sealed class DenVow
    {
        internal DenVow(IReadOnlyList<DenDeed> deeds, int floor)
        {
            Deeds = deeds;
            Floor = floor;
        }

        public IReadOnlyList<DenDeed> Deeds { get; }

        /// <summary>The floor it must be kept on.</summary>
        public int Floor { get; }

        /// <summary>Orders obeyed so far.</summary>
        public int Done { get; internal set; }

        public bool IsKept => Done >= Deeds.Count;

        /// <summary>The order to obey next; meaningless once kept.</summary>
        public DenDeed Next => Deeds[Math.Min(Done, Deeds.Count - 1)];

        /// <summary>"PARRY &gt; PERFECT SLASH &gt; KILL".</summary>
        public string Line
        {
            get
            {
                var names = new string[Deeds.Count];
                for (int i = 0; i < names.Length; i++) names[i] = NameOf(Deeds[i]);
                return Loc.Join(" > ", names);
            }
        }

        public static string NameOf(DenDeed deed)
        {
            switch (deed)
            {
                case DenDeed.Parry: return "PARRY";
                case DenDeed.PerfectSlash: return "PERFECT SLASH";
                case DenDeed.Stagger: return "STAGGER";
                default: return "KILL";
            }
        }
    }

    /// <summary>A den event dealt to this run: the card, with its story and choices in this floor's numbers.</summary>
    public sealed class DenEvent
    {
        internal DenEvent(DenEventInfo info, int floor, IReadOnlyList<string> story, DenVow vow)
        {
            Info = info;
            Floor = floor;
            Story = story;
            Vow = vow;
        }

        public DenEventInfo Info { get; }

        public DenEventId Id => Info.Id;

        public string Title => Info.Title;

        public int Floor { get; }

        public IReadOnlyList<string> Story { get; }

        public IReadOnlyList<DenOption> Options { get; internal set; }

        /// <summary>The Carved Hall: the orders on offer.</summary>
        public DenVow Vow { get; }

        /// <summary>Null until a choice is made.</summary>
        public DenEventResult Result { get; internal set; }
    }

    /// <summary>Things the run wants said out loud that are not part of a duel step.</summary>
    public enum RunNoteKind
    {
        /// <summary>Gambler: the kill paid double.</summary>
        TossWon,

        /// <summary>Gambler: the kill paid a quarter.</summary>
        TossLost,

        /// <summary>A Thieving elite died and the gold came back. Amount: the gold.</summary>
        GoldReturned,

        /// <summary>An order of the vow was obeyed. Amount: orders done.</summary>
        VowStep,

        /// <summary>The vow was kept. Amount: gold paid.</summary>
        VowKept,

        /// <summary>The floor ended with the vow unkept. Amount: HP lost.</summary>
        VowBroken,

        /// <summary>The Ledger's line was met. Amount: gold paid.</summary>
        TrialWon,

        TrialLost,
    }

    public readonly struct RunNote
    {
        public RunNote(RunNoteKind kind, int amount = 0)
        {
            Kind = kind;
            Amount = amount;
        }

        public RunNoteKind Kind { get; }

        public int Amount { get; }
    }

    /// <summary>
    /// The den events' half of the run (unity/DESIGN.md, "Den events"): the
    /// card after a floor's first fight, what a choice leaves behind (a
    /// richer or meaner floor, a sealed gate, a bound shade, a vow, a line of
    /// the Ledger), and the few hooks the later genes and elite traits need.
    /// </summary>
    public sealed partial class Run
    {
        private DenEventSchedule _denSchedule;
        private IRandom _denDice;
        private DenEventId? _floorEvent;
        private DenEventId? _forcedEvent;
        private bool _floorEventDone;
        private double _floorGoldScale = 1;
        private double _floorHpScale = 1;
        private double _floorDamageScale = 1;
        private double _runDamageScale = 1;
        private double _runKillGoldScale = 1;
        private int _sealedFloor;
        private int _shadeStrikes;
        private int _shadePercent;
        private string _trophyName;
        private bool _trophyStrong;
        private int _eventFocus;
        private DenTrialKind? _trial;
        private int _trialPerfectsBefore;
        private Encounter _stolenFrom;
        private int _stolen;

        /// <summary>A card is dealt: the run waits in <see cref="RunPhase.Crossroads"/> for <see cref="Choose"/>.</summary>
        public event Action<DenEvent> EventOffered;

        public event Action<DenEventResult> EventResolved;

        /// <summary>A vow step, a kept trial, the Gambler's toss.</summary>
        public event Action<RunNote> Noted;

        /// <summary>The card in play, or the last one.</summary>
        public DenEvent CurrentEvent { get; private set; }

        /// <summary>Cards dealt this run.</summary>
        public int EventsMet { get; private set; }

        /// <summary>Gold the events gave, less what they took.</summary>
        public int EventGold { get; private set; }

        /// <summary>The Carved Hall's vow while it is still open; null otherwise.</summary>
        public DenVow Vow { get; private set; }

        /// <summary>The Ledger's line for the next fight; null when none is signed.</summary>
        public DenTrialKind? Trial => _trial;

        /// <summary>The Shut Gate: this floor's gate has no ESCAPE, only the stairs down.</summary>
        public bool EventGateShut => _sealedFloor > 0 && _sealedFloor == Floor;

        /// <summary>Fights the bound shade will still open.</summary>
        public int ShadeStrikesLeft => _shadeStrikes;

        /// <summary>The strongest thing killed so far, as the Lingering Shade names it; null before the first kill.</summary>
        public string TrophyName => _trophyName;

        /// <summary>Enemies of this floor hit this much harder and have this much more HP (1 is unchanged).</summary>
        public double FloorDamageScale => _floorDamageScale * _runDamageScale;

        public double FloorHpScale => _floorHpScale;

        public double FloorGoldScale => _floorGoldScale * _runKillGoldScale;

        private bool EventsOn => !_legacy && Rules.HasEvents && !Profile.NoEvents;

        private IRandom DenDice => _denDice ?? (_denDice = new SeededRandom(DenEventSchedule.SeedFor(Setup.Seed) ^ 0x5DEECE66DUL));

        /// <summary>
        /// Playtests and tests: every floor from now on deals this event
        /// after its first fight, whatever the schedule and the mode say.
        /// </summary>
        public void ForceEvent(DenEventId id)
        {
            if (_legacy) throw new InvalidOperationException("The first edition's run has no events.");
            _forcedEvent = id;
        }

        /// <summary>Tests and galleries: the card <paramref name="id"/> would be on this floor, built but not dealt (the run does not wait on it).</summary>
        internal DenEvent Preview(DenEventId id) => Deal(DenEventCatalog.Get(id));

        /// <summary>Takes a choice of the card in play, pays its cost, rolls its odds if it has any, and moves the run on.</summary>
        public DenEventResult Choose(int choice)
        {
            Require(RunPhase.Crossroads, nameof(Choose));
            var card = CurrentEvent;
            if (choice < 0 || choice >= card.Options.Count) throw new ArgumentOutOfRangeException(nameof(choice));
            var option = card.Options[choice];
            if (!option.Available) throw new InvalidOperationException($"\"{option.Label}\" cannot be taken: {option.Locked}.");

            var info = option.Info;
            var result = new DenEventResult(choice, info.IsRisky);
            foreach (var cost in info.Cost)
            {
                if (cost.Kind == DenEffectKind.GoldShare) LoseGold(ShareCost(cost.Amount), result);
                else Apply(cost, card, result);
            }

            result.Won = !info.IsRisky || DenDice.Percent(info.Odds);
            foreach (var effect in result.Won ? info.Win : info.Lose) Apply(effect, card, result);
            result.Text = result.Won ? info.WonText : info.LostText;

            card.Result = result;
            EventGold += result.Gold;
            Stats.Meet(DenEventCatalog.Key(card.Id, choice));
            Phase = RunPhase.RoomCleared;
            EventResolved?.Invoke(result);
            return result;
        }

        // ---------- Hooks from Run.cs ----------

        /// <summary>A new floor: last floor's leftovers go, and the schedule says whether this one has a card.</summary>
        private void StartFloorEvents()
        {
            _floorGoldScale = 1;
            _floorHpScale = 1;
            _floorDamageScale = 1;
            _floorEventDone = false;
            _floorEvent = null;
            if (!EventsOn) return;
            if (_denSchedule == null) _denSchedule = new DenEventSchedule(true, Profile.EventRoomScale, Setup.Seed);
            _floorEvent = _denSchedule.Plan(Floor, Balance.IsBossFloor(Floor), Rules.EscapeAllowed);
        }

        /// <summary>After the floor's first fight: deals the floor's card, once. True when the run now waits on it.</summary>
        private bool OfferEvent()
        {
            if (_legacy || _floorEventDone || Phase != RunPhase.EnemyDefeated || Slot != DenEventTuning.AfterSlot) return false;
            var id = _forcedEvent ?? _floorEvent;
            if (!id.HasValue) return false;
            _floorEventDone = true;
            CurrentEvent = Deal(DenEventCatalog.Get(id.Value));
            EventsMet++;
            Stats.Meet(DenEventCatalog.Key(id.Value));
            Phase = RunPhase.Crossroads;
            EventOffered?.Invoke(CurrentEvent);
            return true;
        }

        /// <summary>Kill gold on top of the usual scales: the floor's and the idol's bonus, and the Gambler's toss.</summary>
        private double KillGoldTwist()
        {
            double scale = _floorGoldScale * _runKillGoldScale;
            if (Profile.KillTossDoublePercent <= 0) return scale;
            bool won = _random.Percent(Profile.KillTossDoublePercent);
            Noted?.Invoke(new RunNote(won ? RunNoteKind.TossWon : RunNoteKind.TossLost));
            return scale * (won ? GeneTuning.GamblerWinScale : GeneTuning.GamblerLoseScale);
        }

        /// <summary>Gold a Thieving elite took in this fight, handed back as it dies.</summary>
        private int ReturnStolen(Encounter encounter)
        {
            if (_stolenFrom != encounter || _stolen <= 0) return 0;
            int back = _stolen;
            _stolen = 0;
            Noted?.Invoke(new RunNote(RunNoteKind.GoldReturned, back));
            return back;
        }

        /// <summary>A fight was won: the trophy, the Ledger's line and the vow's KILL.</summary>
        private void OnFightWon(Encounter encounter)
        {
            if (_legacy) return;
            bool strong = encounter.IsElite || encounter.IsBoss || encounter.IsFallenKin;
            if (strong || !_trophyStrong)
            {
                _trophyName = TitleCase(encounter.Enemy.Name);
                _trophyStrong = strong;
            }

            if (_trial.HasValue)
            {
                var trial = _trial.Value;
                _trial = null;
                bool met = trial == DenTrialKind.Untouched
                    ? encounter.DamageToHero == 0
                    : Stats.Perfects - _trialPerfectsBefore >= DenEventTuning.TrialPerfects;
                if (met)
                {
                    int gold = EventGoldFor(trial == DenTrialKind.Untouched ? DenEventTuning.UntouchedGoldPerFloor : DenEventTuning.PerfectsGoldPerFloor, encounter.Floor);
                    if (trial == DenTrialKind.Untouched && !Profile.NoEventPotions) gold += GivePotions(0, DenEventTuning.UntouchedRagePotions).Gold;
                    Gold += gold;
                    EventGold += gold;
                    Noted?.Invoke(new RunNote(RunNoteKind.TrialWon, gold));
                }
                else
                {
                    Noted?.Invoke(new RunNote(RunNoteKind.TrialLost));
                }
            }

            NoteDeed(DenDeed.Kill);
        }

        /// <summary>A fight was walked past (the Gatekey, a Bargain): the Ledger's line asked for a win in this one, so it is lost.</summary>
        private void OnFightPassed()
        {
            if (!_trial.HasValue) return;
            _trial = null;
            Noted?.Invoke(new RunNote(RunNoteKind.TrialLost));
        }

        /// <summary>The floor is over: a vow still open is broken, and the statues take their due (never the last HP).</summary>
        private void OnFloorEnd()
        {
            if (Vow == null) return;
            Vow = null;
            int loss = Math.Min(Hero.Hp - 1, HpFor(DenEventTuning.VowBrokenHurtPercent));
            if (loss > 0) Hero.TakeDamage(loss);
            Noted?.Invoke(new RunNote(RunNoteKind.VowBroken, Math.Max(0, loss)));
        }

        // ---------- For the duel ----------

        /// <summary>The duel saw a deed; the vow moves on when it is the one asked for next.</summary>
        internal void NoteDeed(DenDeed deed)
        {
            var vow = Vow;
            if (vow == null || vow.Next != deed) return;
            vow.Done++;
            if (!vow.IsKept)
            {
                Noted?.Invoke(new RunNote(RunNoteKind.VowStep, vow.Done));
                return;
            }

            Vow = null;
            int gold = EventGoldFor(DenEventTuning.VowGoldPerFloor, vow.Floor);
            if (!Profile.NoEventPotions) gold += GivePotions(DenEventTuning.VowHealthPotions, 0).Gold;
            Gold += gold;
            EventGold += gold;
            Noted?.Invoke(new RunNote(RunNoteKind.VowKept, gold));
        }

        /// <summary>Focus an event promised the next fight; taken once.</summary>
        internal int TakeEventFocus()
        {
            int focus = _eventFocus;
            _eventFocus = 0;
            return focus;
        }

        /// <summary>The bound shade's blow for this fight as a share of the enemy's max HP; 0 when no shade is bound.</summary>
        internal double TakeShadeStrike(Encounter encounter)
        {
            if (_shadeStrikes <= 0) return 0;
            _shadeStrikes--;
            return _shadePercent / 100.0 * (encounter.IsBoss ? DenEventTuning.ShadeBossScale : 1);
        }

        /// <summary>A Thieving elite's blow: takes a share of the carried gold and holds it until the fight ends.</summary>
        internal int Steal(Encounter encounter, int percent)
        {
            if (_stolenFrom != encounter)
            {
                _stolenFrom = encounter;
                _stolen = 0;
            }

            int take = Math.Min(Gold, (int)Math.Round(Gold * percent / 100.0, MidpointRounding.AwayFromZero));
            if (take <= 0) return 0;
            Gold -= take;
            _stolen += take;
            return take;
        }

        // ---------- Dealing a card ----------

        private DenEvent Deal(DenEventInfo info)
        {
            DenVow vow = null;
            if (info.Id == DenEventId.CarvedHall) vow = new DenVow(DrawDeeds(), Floor);

            var story = new List<string>(info.Story.Count);
            foreach (var line in info.Story) story.Add(line.Replace("{kin}", KinLine()).Replace("{shade}", _trophyName ?? "something you never saw"));

            var card = new DenEvent(info, Floor, story, vow);
            var options = new List<DenOption>(info.Choices.Count);
            foreach (var choice in info.Choices) options.Add(new DenOption(choice, StakesOf(choice, card), LockOf(choice)));
            card.Options = options;
            return card;
        }

        /// <summary>Three different deeds in a drawn order.</summary>
        private IReadOnlyList<DenDeed> DrawDeeds()
        {
            var pool = new List<DenDeed> { DenDeed.Parry, DenDeed.PerfectSlash, DenDeed.Stagger, DenDeed.Kill };
            var deeds = new List<DenDeed>(DenEventTuning.VowDeeds);
            for (int i = 0; i < DenEventTuning.VowDeeds; i++)
            {
                int at = DenDice.Range(0, pool.Count - 1);
                deeds.Add(pool[at]);
                pool.RemoveAt(at);
            }

            return deeds;
        }

        private string KinLine()
        {
            var kin = ShadeCandidates();
            return kin.Count > 0
                ? "The crest on it is yours. " + kin[0].Title + " fell near here."
                : "Some delver never came back for it.";
        }

        /// <summary>Why a choice cannot be taken now, or null.</summary>
        private string LockOf(DenChoiceInfo choice)
        {
            foreach (var cost in choice.Cost)
            {
                if (cost.Kind == DenEffectKind.Pay && Gold < PriceFor(cost.Amount)) return "Not enough gold";
                if (cost.Kind == DenEffectKind.GoldShare && Gold < ShareCost(cost.Amount)) return Gold <= 0 ? "You carry no gold" : "Not enough gold";
                if (cost.Kind == DenEffectKind.Hurt && Hero.Hp <= HpFor(cost.Amount)) return "Too hurt for this";
            }

            if (Profile.NoEventPotions && choice.Cost.Count > 0 && OnlyPotions(choice.Win)) return "A Magpie takes no potions";
            return null;
        }

        private static bool OnlyPotions(IReadOnlyList<DenEffect> effects)
        {
            if (effects.Count == 0) return false;
            foreach (var effect in effects)
            {
                if (effect.Kind != DenEffectKind.HealthPotion && effect.Kind != DenEffectKind.RagePotion) return false;
            }

            return true;
        }

        /// <summary>"Pay 80 gold: a health potion, a rage potion" or "60%: nothing changes. 40%: …".</summary>
        private string StakesOf(DenChoiceInfo choice, DenEvent card)
        {
            // Joined with Loc.Join so the sink translates each phrase on its own; the line's first letter is a capital.
            string cost = CostPhrases(choice.Cost, card);
            string body;
            if (choice.IsRisky)
            {
                body = Loc.Join(". ", new[]
                {
                    Loc.Join(": ", new[] { choice.Odds + "%", Phrases(choice.Win, card, false) ?? "nothing changes" }),
                    Loc.Join(": ", new[] { (100 - choice.Odds) + "%", Phrases(choice.Lose, card, false) ?? "nothing" }),
                });
            }
            else
            {
                body = Phrases(choice.Win, card, cost == null) ?? (cost == null ? "Nothing changes" : "nothing changes");
            }

            return cost == null ? body : Loc.Join(": ", new[] { cost, body });
        }

        /// <summary>What a choice costs up front. A share of the purse is a price here, with its floor.</summary>
        private string CostPhrases(IReadOnlyList<DenEffect> costs, DenEvent card)
        {
            if (costs.Count == 0) return null;
            var parts = new string[costs.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = costs[i].Kind == DenEffectKind.GoldShare ? "pay " + ShareCost(costs[i].Amount) + " gold" : Phrase(costs[i], card);
            }

            return JoinPhrases(parts, true);
        }

        private string Phrases(IReadOnlyList<DenEffect> effects, DenEvent card, bool capital)
        {
            if (effects.Count == 0) return null;
            var parts = new string[effects.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = Phrase(effects[i], card);
            return JoinPhrases(parts, capital);
        }

        private static string JoinPhrases(string[] parts, bool capital)
        {
            if (capital) parts[0] = char.ToUpperInvariant(parts[0][0]) + parts[0].Substring(1);
            return Loc.Join(", ", parts);
        }

        private string Phrase(DenEffect effect, DenEvent card)
        {
            int n = effect.Amount;
            switch (effect.Kind)
            {
                case DenEffectKind.Gold: return "+" + EventGoldFor(n, Floor) + " gold";
                case DenEffectKind.Pay: return "pay " + PriceFor(n) + " gold";
                case DenEffectKind.GoldShare:
                    // An empty purse has nothing to count out, so the card gives the share instead of "0 gold".
                    return ShareOfGold(n) > 0 ? "lose " + ShareOfGold(n) + " gold" : "lose " + n + "% of your gold";
                case DenEffectKind.Heal: return "heal " + HpFor(n) + " HP";
                case DenEffectKind.Hurt: return "lose " + HpFor(n) + " HP";
                case DenEffectKind.HealthPotion: return PotionPhrase(n, health: true);
                case DenEffectKind.RagePotion: return PotionPhrase(n, health: false);
                case DenEffectKind.Attack: return "+" + n + " attack for the run";
                case DenEffectKind.Focus: return "start the next fight with " + n + " Focus";
                case DenEffectKind.FloorGold: return n == 100 ? "kills pay double on this floor" : "kills pay " + n + "% more on this floor";
                case DenEffectKind.FloorDanger: return "this floor's enemies get +" + n + "% HP and hit " + n / 2 + "% harder";
                case DenEffectKind.FloorDamage: return "this floor's enemies hit " + n + "% harder";
                case DenEffectKind.SealGate: return "no ESCAPE at this floor's gate";
                case DenEffectKind.RunDamage: return "enemies hit " + n + "% harder until the run ends";
                case DenEffectKind.RunKillGold: return "kills pay " + n + "% more until the run ends";
                case DenEffectKind.BindShade:
                    return "it opens your next " + n + " fights with a blow for " + ShadePercent() + "% of the enemy's HP";
                case DenEffectKind.Vow:
                    return Loc.Format(Profile.NoEventPotions
                            ? "{vow} in that order, before this floor ends. Kept: +{0} gold. Broken: lose {1} HP"
                            : "{vow} in that order, before this floor ends. Kept: +{0} gold and a health potion. Broken: lose {1} HP",
                        ("vow", card.Vow.Line), ("0", EventGoldFor(DenEventTuning.VowGoldPerFloor, Floor)), ("1", HpFor(DenEventTuning.VowBrokenHurtPercent)));
                case DenEffectKind.Trial:
                    bool bottle = !Profile.NoEventPotions && !Profile.NeverDrinksRage;
                    int prize = EventGoldFor(DenEventTuning.UntouchedGoldPerFloor, Floor);
                    if (!Profile.NoEventPotions && Profile.NeverDrinksRage) prize += DenEventTuning.UntouchedRagePotions * PotionGold(health: false);
                    return (DenTrialKind)n == DenTrialKind.Untouched
                        ? "win the next fight without taking a blow: +" + prize + " gold" + (bottle ? " and a rage potion" : string.Empty)
                        : "land " + DenEventTuning.TrialPerfects + " PERFECTs in the next fight: +" + EventGoldFor(DenEventTuning.PerfectsGoldPerFloor, Floor) + " gold";
                default: throw new ArgumentOutOfRangeException(nameof(effect), effect.Kind, null);
            }
        }

        /// <summary>
        /// Potions as this heir gets them: the bottles there is room for, and in
        /// gold the ones a Teetotaler or a full Glutton trades away (<see cref="GivePotions"/>).
        /// </summary>
        private string PotionPhrase(int n, bool health)
        {
            if (Profile.NoEventPotions) return "no potion (Magpie)";
            int kept = !health && Profile.NeverDrinksRage ? 0 : n;
            if (Profile.PotionCap > 0) kept = Math.Min(kept, Math.Max(0, Profile.PotionCap - (health ? Hero.HealthPotions : Hero.RagePotions)));
            string bottles = health
                ? kept == 1 ? "a health potion" : kept + " health potions"
                : kept == 1 ? "a rage potion" : kept + " rage potions";
            string gold = "+" + (n - kept) * PotionGold(health) + " gold";
            return kept == n ? bottles : kept == 0 ? gold : Loc.Join(", ", new[] { bottles, gold });
        }

        /// <summary>What a potion this heir cannot keep pays on this floor.</summary>
        private int PotionGold(bool health) =>
            Scaled((!health && Profile.NeverDrinksRage ? Profile.RagePotionGoldPerFloor : Profile.CappedPotionGoldPerFloor) * Floor, Profile.RunGoldScale);

        // ---------- Resolving a choice ----------

        private void Apply(DenEffect effect, DenEvent card, DenEventResult result)
        {
            int n = effect.Amount;
            switch (effect.Kind)
            {
                case DenEffectKind.Gold:
                    GainGold(EventGoldFor(n, Floor), result);
                    break;
                case DenEffectKind.Pay:
                    LoseGold(PriceFor(n), result);
                    break;
                case DenEffectKind.GoldShare:
                    LoseGold(ShareOfGold(n), result);
                    break;
                case DenEffectKind.Heal:
                {
                    int before = Hero.Hp;
                    Hero.Heal(HpFor(n));
                    result.Hp += Hero.Hp - before;
                    result.Add("+" + (Hero.Hp - before) + " HP");
                    break;
                }

                case DenEffectKind.Hurt:
                {
                    int loss = Math.Max(0, Math.Min(Hero.Hp - 1, HpFor(n)));
                    if (loss > 0) Hero.TakeDamage(loss);
                    result.Hp -= loss;
                    result.Add("-" + loss + " HP");
                    break;
                }

                case DenEffectKind.HealthPotion:
                case DenEffectKind.RagePotion:
                {
                    if (Profile.NoEventPotions)
                    {
                        result.Add("no potion (Magpie)");
                        break;
                    }

                    bool health = effect.Kind == DenEffectKind.HealthPotion;
                    var gift = GivePotions(health ? n : 0, health ? 0 : n);
                    result.HealthPotions += gift.Health;
                    result.RagePotions += gift.Rage;
                    if (gift.Health > 0) result.Add(gift.Health == 1 ? "a health potion" : gift.Health + " health potions");
                    if (gift.Rage > 0) result.Add(gift.Rage == 1 ? "a rage potion" : gift.Rage + " rage potions");
                    if (gift.Gold > 0) GainGold(gift.Gold, result);
                    break;
                }

                case DenEffectKind.Attack:
                    Hero.AddAttack(n);
                    result.Add("+" + n + " attack");
                    break;
                case DenEffectKind.Focus:
                    _eventFocus += n;
                    result.Add("+" + n + " Focus next fight");
                    break;
                case DenEffectKind.FloorGold:
                    _floorGoldScale *= 1 + n / 100.0;
                    result.Add(n == 100 ? "floor gold x2" : "floor gold +" + n + "%");
                    break;
                case DenEffectKind.FloorDanger:
                    _floorHpScale *= 1 + n / 100.0;
                    _floorDamageScale *= 1 + n / 200.0;
                    result.Add("a meaner floor");
                    break;
                case DenEffectKind.FloorDamage:
                    _floorDamageScale *= 1 + n / 100.0;
                    result.Add("enemies +" + n + "% damage");
                    break;
                case DenEffectKind.SealGate:
                    _sealedFloor = Floor;
                    result.Add("the gate is shut");
                    break;
                case DenEffectKind.RunDamage:
                    _runDamageScale *= 1 + n / 100.0;
                    result.Add("enemies +" + n + "% damage");
                    break;
                case DenEffectKind.RunKillGold:
                    _runKillGoldScale *= 1 + n / 100.0;
                    result.Add("kill gold +" + n + "%");
                    break;
                case DenEffectKind.BindShade:
                    _shadePercent = ShadePercent();
                    _shadeStrikes = n;
                    result.Add("a shade for " + n + " fights");
                    break;
                case DenEffectKind.Vow:
                    Vow = card.Vow;
                    result.Add(Loc.Format("sworn: {vow}", ("vow", card.Vow.Line)));
                    break;
                case DenEffectKind.Trial:
                    _trial = (DenTrialKind)n;
                    _trialPerfectsBefore = Stats.Perfects;
                    result.Add("signed");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect), effect.Kind, null);
            }
        }

        private void GainGold(int gold, DenEventResult result)
        {
            if (gold <= 0) return;
            Gold += gold;
            result.Gold += gold;
            result.Add("+" + gold + " gold");
        }

        private void LoseGold(int gold, DenEventResult result)
        {
            gold = Math.Max(0, Math.Min(Gold, gold));
            Gold -= gold;
            result.Gold -= gold;
            result.Add("-" + gold + " gold");
        }

        private int ShadePercent() => _trophyStrong ? DenEventTuning.StrongShadePercent : DenEventTuning.WeakShadePercent;

        /// <summary>
        /// An event's prize: <c>n * floor</c> through the event rooms' scale
        /// (<see cref="DenEventTuning.Gold"/>, the same as a room's
        /// <c>40 * floor</c>) and the heir's run-gold scale. Prices are not
        /// scaled: what a card asks for stays steep.
        /// </summary>
        private int EventGoldFor(int perFloor, int floor) => Scaled(DenEventTuning.Gold(perFloor, floor), Profile.RunGoldScale);

        /// <summary>A price on this floor; Silver Tongue haggles a quarter off.</summary>
        private int PriceFor(int perFloor)
        {
            int price = perFloor * Floor;
            return Profile.CanBargain ? price * DenEventTuning.HagglePercent / 100 : price;
        }

        private int ShareOfGold(int percent) => (int)Math.Round(Gold * percent / 100.0, MidpointRounding.AwayFromZero);

        /// <summary>A share of the purse paid as a price: the share, or the least the den takes if that is more.</summary>
        internal int ShareCost(int percent) => Math.Max(ShareOfGold(percent), DenEventTuning.ShareMinGold);

        private int HpFor(int percent) => Math.Max(1, (int)Math.Round(Hero.MaxHp * percent / 100.0, MidpointRounding.AwayFromZero));

        private static string TitleCase(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var chars = name.ToLowerInvariant().ToCharArray();
            bool start = true;
            for (int i = 0; i < chars.Length; i++)
            {
                if (start && char.IsLetter(chars[i])) chars[i] = char.ToUpperInvariant(chars[i]);
                start = chars[i] == ' ' || chars[i] == '-';
            }

            return new string(chars);
        }
    }
}
