using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Live;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// Everything that survives between runs, behind one façade: the wallet,
    /// the manor, the family tree, heirlooms, curses, feats, the codex, the
    /// lifetime records and the settings. Screens read it and call its verbs;
    /// <see cref="Record(RunReport)"/> folds a finished run in and says what
    /// changed. <see cref="Changed"/> fires after every change, so the caller
    /// can save.
    /// <para>
    /// The first Unity edition's API (Sword, Heart and Flask upgrades, a
    /// <see cref="HeroLoadout"/>, <see cref="Record(RunResult)"/> and the v1
    /// <see cref="Snapshot"/>) is kept as a thin layer over the manor until the
    /// game layer moves to the new verbs.
    /// </para>
    /// </summary>
    public sealed partial class Progression
    {
        // Replaced whole only by StartOver (reset all progress) and Restore (a backup code); everything else changes it in place.
        private ProgressionState _state;

        // A language for this session only (the lang= launch option); never saved.
        private string _sessionLanguage;

        /// <summary>A new family, founded from the clock.</summary>
        public Progression()
            : this(ProgressionState.NewGame(ClockRandom()))
        {
        }

        /// <summary>
        /// From a v1 save, migrated on the spot (see <see cref="SaveMigration.FromV1"/>);
        /// null starts a new family, as the first edition did.
        /// </summary>
        public Progression(ProgressionSnapshot legacy)
            : this(legacy == null ? ProgressionState.NewGame(ClockRandom()) : SaveMapper.Load(SaveMigration.FromV1(legacy)))
        {
        }

        /// <summary>From a v2 save.</summary>
        public Progression(SaveData save)
            : this(SaveMapper.Load(save ?? throw new ArgumentNullException(nameof(save))))
        {
        }

        private Progression(ProgressionState state)
        {
            _state = state;
            Live = new HouseLive(this);
            LiveMapper.Load(state.LiveRecord, Live, ClockRandom);
            state.LiveRecord = null;

            // A save from before open classes came home: each class bought but never in the blood brings its cousin once.
            foreach (var heroClass in Manor.UnlockedClasses) WelcomeClass(heroClass);
            RefreshUnlocks();
            BeginStory();
        }

        /// <summary>
        /// A new family with its founder rolled from <paramref name="random"/>.
        /// With a <paramref name="language"/> the founder and the suggested
        /// house name come from that language's pack and the language is
        /// stored; without one the classic pack names them and
        /// <see cref="Language"/> stays empty.
        /// </summary>
        public static Progression NewGame(IRandom random, string language = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return new Progression(ProgressionState.NewGame(random, language));
        }

        /// <summary>Raised after anything here changes.</summary>
        public event Action Changed;

        /// <summary>
        /// Raised with the new code when <see cref="Language"/> changes (a
        /// choice or a session override), before <see cref="Changed"/>. The
        /// place for text to re-translate itself.
        /// </summary>
        public event Action<string> LanguageChanged;

        // State

        /// <summary>
        /// The house's gold. With <see cref="BottomlessPurse"/> on it reads
        /// <see cref="BottomlessGold"/> every time, so a purchase never fails
        /// and the purse never runs dry.
        /// </summary>
        public int Wallet
        {
            get
            {
                if (BottomlessPurse) _state.Wallet = BottomlessGold;
                return _state.Wallet;
            }
        }

        /// <summary>What a bottomless purse always holds: more than any one purchase costs.</summary>
        public const int BottomlessGold = 99999;

        /// <summary>
        /// Developer mode's purse (<see cref="DevHouse"/>): refilled to
        /// <see cref="BottomlessGold"/> whenever it is read. Set by the launch
        /// for this session only, never saved, and survives a reset.
        /// </summary>
        public bool BottomlessPurse { get; set; }

        /// <summary>The half-built developer house's finite purse (<see cref="DevHouse.HalfPurse"/>), set once when it is built.</summary>
        internal void SetWalletForDevHouse(int gold) => _state.Wallet = Math.Max(0, gold);

        public Manor Manor => _state.Manor;

        public Bloodline Bloodline => _state.Bloodline;

        public Heirlooms Heirlooms => _state.Heirlooms;

        public Curses Curses => _state.Curses;

        /// <summary>The Pact of Damnation's book: the pact last sworn, bounties claimed, milestones and records.</summary>
        public PactBook Pact => _state.Pact;

        public FeatBook Feats => _state.Feats;

        public Codex Codex => _state.Codex;

        public LifetimeStats Stats => _state.Stats;

        /// <summary>The family's gear: stash, loadout, shards and shrine pity. Change it with the verbs below.</summary>
        public GearLocker Gear => _state.Gear;

        public bool TutorialDone
        {
            get => _state.TutorialDone;
            set => Set(ref _state.TutorialDone, value);
        }

        /// <summary>
        /// The ending credits have rolled for this family. They roll on their
        /// own once, when the saga ends; the Settings sheet replays them any time.
        /// </summary>
        public bool CreditsSeen
        {
            get => _state.CreditsSeen;
            set => Set(ref _state.CreditsSeen, value);
        }

        /// <summary>
        /// Whether a scene of the story has played for this family (or, in a
        /// save from before the scenes, was already behind it). Each plays by
        /// itself once; its Codex page plays it again.
        /// </summary>
        public bool HasSeen(SceneId scene) => _state.ScenesSeen.Contains(scene);

        /// <summary>Marks a scene as seen; a second time changes nothing.</summary>
        public void MarkSeen(SceneId scene)
        {
            if (_state.ScenesSeen.Add(scene)) Changed?.Invoke();
        }

        /// <summary>Descents the family had made when the First Keeper fell, that one included; 0 until then and in a save from before it was written down.</summary>
        public int SagaDescents => _state.SagaDescents;

        /// <summary>
        /// The secret boss gave up his key: from then on the stone eyes at the
        /// gate are gold and the key hangs beside them. Read from the family's
        /// record, so an older save that beat him has it at once, and Reset all
        /// progress takes it away with everything else.
        /// </summary>
        public bool HoldsTheKey => Stats.HasBeaten(BossId.UltimateGalio);

        public bool ReducedMotion
        {
            get => _state.ReducedMotion;
            set => Set(ref _state.ReducedMotion, value);
        }

        public bool Muted
        {
            get => _state.Muted;
            set => Set(ref _state.Muted, value);
        }

        /// <summary>The Music slider of Settings, 0 to 100. A device preference; <see cref="Muted"/> silences it without moving it.</summary>
        public int MusicVolume
        {
            get => _state.MusicVolume;
            set => SetPercent(ref _state.MusicVolume, value);
        }

        /// <summary>The Effects slider of Settings, 0 to 100: every sound that is not a music track. A device preference.</summary>
        public int EffectsVolume
        {
            get => _state.EffectsVolume;
            set => SetPercent(ref _state.EffectsVolume, value);
        }

        private void SetPercent(ref int field, int value)
        {
            value = SaveMapper.Percent(value);
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }

        /// <summary>
        /// "Visual sound cues" (Settings): a game played by ear shows its beats on screen even with the sound
        /// on, for a phone whose silent switch mutes the page unseen and for players who cannot hear. A
        /// device preference: off by default, kept by Reset all progress.
        /// </summary>
        public bool VisualCues
        {
            get => _state.VisualCues;
            set => Set(ref _state.VisualCues, value);
        }

        /// <summary>Graphics, as chosen in Settings: 0 Auto, 1 High, 2 Light. A device preference: starting over keeps it.</summary>
        public int Graphics
        {
            get => _state.Graphics;
            set
            {
                if (value < 0 || value > 2 || _state.Graphics == value) return;
                _state.Graphics = value;
                Changed?.Invoke();
            }
        }

        /// <summary>Phone vibration on a Perfect and on a hit taken; on unless the player turns it off.</summary>
        public bool Haptics
        {
            get => !_state.HapticsOff;
            set => Set(ref _state.HapticsOff, !value);
        }

        /// <summary>
        /// Online (the boards and the cloud save): on unless the player turns it off in Settings.
        /// Off, nothing is sent or fetched and every board is this device's own.
        /// </summary>
        public bool OnlineBoards
        {
            get => !_state.OnlineOff;
            set => Set(ref _state.OnlineOff, !value);
        }

        /// <summary>The board has said once that the house name and score are shared online.</summary>
        public bool OnlineNoticeSeen
        {
            get => _state.OnlineNoticeSeen;
            set => Set(ref _state.OnlineNoticeSeen, value);
        }

        // Language

        /// <summary>
        /// The language the game is played in, as a code of
        /// <see cref="Languages"/> ("en", "tr"...). Empty means "never
        /// chosen": the game resolves it once from the device and stores it.
        /// Setting it stores the choice (an unknown code is ignored), drops
        /// any session override, and from then on new heirs and house
        /// suggestions are named from that language's pack. While the house
        /// still awaits its name the founder is renamed too.
        /// </summary>
        public string Language
        {
            get => _sessionLanguage ?? _state.Language;
            set
            {
                string code = Languages.Normalize(value);
                if (code.Length == 0) return;
                string before = Language;
                if (_sessionLanguage == null && _state.Language == code) return;
                _sessionLanguage = null;
                _state.Language = code;
                if (before != code)
                {
                    Bloodline.RenameFounder(Lineage.Names.For(before), Lineage.Names.For(code));
                    LanguageChanged?.Invoke(code);
                }

                Changed?.Invoke();
            }
        }

        /// <summary>The stored language, whatever this session shows; empty until one is chosen.</summary>
        public string SavedLanguage => _state.Language;

        /// <summary>True when the language was never chosen or resolved: the game should resolve it from the device.</summary>
        public bool NeedsLanguage => _state.Language.Length == 0 && _sessionLanguage == null;

        /// <summary>
        /// Plays this session in <paramref name="code"/> without storing it
        /// (the <c>lang=</c> launch option, for tests and screenshots). An
        /// unknown code is ignored. The saved choice comes back next session.
        /// </summary>
        public void UseLanguageForSession(string code)
        {
            string wanted = Languages.Normalize(code);
            if (wanted.Length == 0 || wanted == Language) return;
            _sessionLanguage = wanted;
            LanguageChanged?.Invoke(wanted);
        }

        /// <summary>The names of the current language: <see cref="Lineage.Names.Classic"/> while none is set.</summary>
        public NamePack Names => Lineage.Names.For(Language);

        // The house's name

        /// <summary>The house has only the name rolled at its founding: ask the player for one.</summary>
        public bool AwaitsHouseName => Bloodline.AwaitsName;

        /// <summary>
        /// Names the house what the player typed (or confirmed). An invalid
        /// name is refused with the reason and nothing changes; see
        /// <see cref="HouseName"/> for the rules. Free and unlimited.
        /// </summary>
        public HouseNameCheck RenameHouse(string typed)
        {
            var check = Bloodline.Rename(typed, Language);
            if (check == HouseNameCheck.Ok) Changed?.Invoke();
            return check;
        }

        /// <summary>
        /// A house name from the current language's pack, never
        /// <paramref name="not"/> (the one on screen), so "Another" always
        /// shows a different one.
        /// </summary>
        public string SuggestHouseName(IRandom random, string not = null) => Names.PickFamily(random, not);

        /// <summary>The live side: House Rank, Sigils, the wardrobe, deeds, the Hearth, rotations and the family's board entries.</summary>
        public HouseLive Live { get; private set; }

        /// <summary>The clock the live side reads; the device's UTC clock unless a test sets one.</summary>
        public ILiveClock Clock { get; set; } = SystemClock.Instance;

        public SaveData ToSaveData()
        {
            var data = SaveMapper.Save(_state);
            data.live = LiveMapper.Save(Live);
            return data;
        }

        internal void NotifyChanged() => Changed?.Invoke();

        /// <summary>Gold from a live reward (already capped by the ledger).</summary>
        internal void AddLiveGold(int gold) => _state.Wallet += Math.Max(0, gold);

        /// <summary>An item from a live reward: into the stash (a copy turns into shards) and the codex.</summary>
        internal GearGrant GrantLiveItem(GearItem item) => Grant(item);

        // Manor

        public BuildCheck CheckBuild(BuildingId id) => Manor.Check(id, Wallet, Stats.BossesBeaten);

        public bool TryBuild(BuildingId id)
        {
            if (CheckBuild(id) != BuildCheck.Ok) return false;
            _state.Wallet -= Manor.NextCost(id).Value;
            Manor.Build(id);
            Changed?.Invoke();
            return true;
        }

        public BuildCheck CheckUnlock(HeroClassId heroClass) => Manor.Check(heroClass, Wallet);

        /// <summary>Buys a class in the Barracks.</summary>
        public bool TryUnlock(HeroClassId heroClass) => TryUnlock(heroClass, out _);

        /// <summary>
        /// Buys a class in the Barracks. <paramref name="cousin"/> is the cousin
        /// trained in it who comes home at once (see <see cref="Bloodline.WelcomeClass"/>),
        /// or null when the blood already had the class.
        /// </summary>
        public bool TryUnlock(HeroClassId heroClass, out Heir cousin)
        {
            cousin = null;
            if (CheckUnlock(heroClass) != BuildCheck.Ok) return false;
            _state.Wallet -= Manor.NextCost(heroClass).Value;
            Manor.Unlock(heroClass);
            cousin = WelcomeClass(heroClass);
            Changed?.Invoke();
            return true;
        }

        private Heir WelcomeClass(HeroClassId heroClass)
        {
            var cousin = Bloodline.WelcomeClass(heroClass, Names);
            if (cousin != null) Codex.SeeHeir(cousin);
            return cousin;
        }

        /// <summary>Floors a Bloodline run may start on: 1, then 4, 7 and 10 with the Map Room.</summary>
        public IReadOnlyList<int> StartFloors => Manor.StartFloors;

        // Family

        /// <summary>The current heir's story ended: children must be offered and one chosen before the next Bloodline run.</summary>
        public bool NeedsHeir => Bloodline.AwaitingChoice;

        /// <summary>
        /// The children on offer, rolled on the first call and stable after.
        /// Their genes and combos enter the codex; <see cref="Codex.NewGenesOf"/>
        /// tells which ones each child brought first.
        /// </summary>
        public IReadOnlyList<Heir> OfferChildren(IRandom random)
        {
            bool fresh = Bloodline.PendingOffer.Count == 0;
            var offer = Bloodline.Offer(random, Names);
            if (fresh) SeeOffer(offer);
            return offer;
        }

        public bool CanReroll => Bloodline.CanReroll;

        public IReadOnlyList<Heir> RerollChildren(IRandom random)
        {
            var offer = Bloodline.Reroll(random, Names);
            SeeOffer(offer);
            return offer;
        }

        public Heir ChooseHeir(int index)
        {
            var heir = Bloodline.Choose(index);
            Changed?.Invoke();
            return heir;
        }

        /// <summary>The living heir steps aside so the next can be chosen.</summary>
        public void RetireHeir()
        {
            Bloodline.Retire();
            Changed?.Invoke();
        }

        // The living family

        /// <summary>The house's calendar.</summary>
        public int Year => Bloodline.Year;

        /// <summary>Who may go down: every living person of the blood who has come of age. Never a spouse.</summary>
        public IReadOnlyList<Heir> Candidates => Bloodline.Candidates();

        /// <summary>Whether <paramref name="person"/> may go down, and why not (a spouse is not of the blood).</summary>
        public SendCheck CheckSend(Heir person) => Bloodline.CheckSend(person);

        /// <summary>
        /// Chooses who goes down next (see <see cref="Bloodline.Send"/>). Any
        /// time between runs; a spouse, the dead and children are refused.
        /// </summary>
        public Heir SendDown(Heir person)
        {
            var heir = Bloodline.Send(person);
            Changed?.Invoke();
            return heir;
        }

        /// <summary>A person's might in percent: blood and veteran (see <see cref="Bloodline.MightOf"/>).</summary>
        public int Might(Heir person) => Bloodline.MightOf(person);

        /// <summary>What the last years brought: "Meanwhile at the manor".</summary>
        public IReadOnlyList<ChronicleEvent> Chronicle => Bloodline.Chronicle;

        /// <summary>The latest forty lines of the chronicle, kept and saved with the family.</summary>
        public IReadOnlyList<ChronicleEvent> ChronicleKept => Bloodline.History;

        /// <summary>Suitors for an unwed adult of the blood, stable until the years pass or new ones are called.</summary>
        public IReadOnlyList<Heir> Suitors(Heir person) => Bloodline.SuitorsFor(person, Names);

        /// <summary>Whether the suitor at <paramref name="index"/> can be wed to <paramref name="person"/>: the person's state, then the dowry against the wallet.</summary>
        public MatchCheck CheckMatch(Heir person, int index)
        {
            var check = Bloodline.CheckMatch(person);
            if (check != MatchCheck.Ok) return check;
            var suitors = Suitors(person);
            if (index < 0 || index >= suitors.Count) return MatchCheck.Unknown;
            return suitors[index].Dowry > Wallet ? MatchCheck.NeedsGold : MatchCheck.Ok;
        }

        /// <summary>Arranges the match: pays the dowry, weds the pair and shows the spouse's genes in the codex. Null when refused.</summary>
        public Heir ArrangeMatch(Heir person, int index)
        {
            if (CheckMatch(person, index) != MatchCheck.Ok) return null;
            var spouse = Bloodline.Match(person, index, Names);
            _state.Wallet -= spouse.Dowry;
            Codex.SeeHeir(spouse);
            Changed?.Invoke();
            return spouse;
        }

        /// <summary>Teacher and pupil pairs the house can keep at once: one, or the Training Yard's level.</summary>
        public int TrainingPlaces => Math.Max(1, Manor.Level(BuildingId.TrainingYard));

        /// <summary>Whether <paramref name="teacher"/> can take <paramref name="pupil"/> now.</summary>
        public TeachCheck CheckTeach(Heir teacher, Heir pupil) => Bloodline.CheckTeach(teacher, pupil, TrainingPlaces);

        /// <summary>Starts lessons (unity/DESIGN.md, "Family choices"); false when <see cref="CheckTeach"/> says no.</summary>
        public bool Teach(Heir teacher, Heir pupil)
        {
            if (CheckTeach(teacher, pupil) != TeachCheck.Ok) return false;
            Bloodline.Teach(teacher, pupil, TrainingPlaces);
            Changed?.Invoke();
            return true;
        }

        public bool CanCallNewSuitors => Bloodline.CanCallNewSuitors;

        /// <summary>The Nursery's reroll: new suitors for everyone, once between two steps of years.</summary>
        public void CallNewSuitors()
        {
            Bloodline.CallNewSuitors();
            Changed?.Invoke();
        }

        /// <summary>The shades walking <paramref name="floor"/>, for the run's fourth slot.</summary>
        public IReadOnlyList<Heir> ShadesOn(int floor) => FallenKinRules.Candidates(Bloodline, floor);

        // Gear, the shrine and packs

        /// <summary>Gold for 1 or 10 pulls at the shrine.</summary>
        public int ShrineCost(int pulls) => ShrineTuning.CostFor(pulls);

        public ShrineCheck CheckShrine(int pulls) => Wallet >= ShrineTuning.CostFor(pulls) ? ShrineCheck.Ok : ShrineCheck.NeedsGold;

        /// <summary>
        /// Pays gold for 1 or 10 pulls and returns what came out, in order
        /// (duplicates already turned into shards); null, and nothing taken,
        /// when the wallet is short. All chance is <paramref name="random"/>'s.
        /// </summary>
        public ShrineResult PullShrine(int pulls, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (CheckShrine(pulls) != ShrineCheck.Ok) return null;
            _state.Wallet -= ShrineTuning.CostFor(pulls);
            var result = Shrine.Pull(Gear, pulls, random);
            foreach (var pull in result.Pulls) Codex.FindGear(pull.Item);
            Changed?.Invoke();
            return result;
        }

        public PackCheck CheckPack(PackId id)
        {
            var pack = PackCatalog.Get(id);
            if (!Stats.HasBeaten(pack.RequiredBoss)) return PackCheck.Locked;
            return Wallet >= pack.Price ? PackCheck.Ok : PackCheck.NeedsGold;
        }

        /// <summary>Packs the family has unlocked by beating their boss, in catalog order.</summary>
        public IReadOnlyList<PackInfo> UnlockedPacks
        {
            get
            {
                var list = new List<PackInfo>();
                foreach (var pack in PackCatalog.All)
                {
                    if (Stats.HasBeaten(pack.RequiredBoss)) list.Add(pack);
                }

                return list;
            }
        }

        /// <summary>Buys a pack: its gold is taken and its items go to the stash (duplicates to shards). Null, nothing taken, unless <see cref="CheckPack"/> is Ok.</summary>
        public PackResult BuyPack(PackId id, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (CheckPack(id) != PackCheck.Ok) return null;
            var pack = PackCatalog.Get(id);
            _state.Wallet -= pack.Price;
            var grants = new List<GearGrant>();
            foreach (var item in PackCatalog.Roll(pack, random)) grants.Add(Grant(item));
            Changed?.Invoke();
            return new PackResult(pack, grants);
        }

        private GearGrant Grant(GearItem item, bool fromTheDen = false)
        {
            // A piece carried out of the den keeps its level over an owned copy that is lower.
            var grant = fromTheDen ? Gear.Bank(item) : Gear.Add(item);
            Codex.FindGear(item);
            return grant;
        }

        /// <summary>
        /// True while a descent is under way or waits to be continued: the heir
        /// is in the den wearing the gear, so what is worn cannot be taken off,
        /// swapped, sold or salvaged until the run ends (unity/DESIGN.md,
        /// "Continuing a descent"). Not saved: the game sets it from the
        /// descent it is playing or holding.
        /// </summary>
        public bool InTheDen { get; set; }

        /// <summary>The words the Armory shows for a worn item it will not touch while the heir is below.</summary>
        public const string InTheDenLine = "Worn in the den. It comes off when the descent ends.";

        /// <summary>True when <paramref name="item"/> is worn by the heir who is below (<see cref="InTheDen"/>).</summary>
        public bool WornBelow(GearItem item) => InTheDen && item != null && Gear.IsEquipped(Gear.Owned(item) ?? item);

        /// <summary>Sells an owned item for gold (less when it is worn out). Returns the gold, or -1 when it is not owned.</summary>
        public int Sell(GearItem item)
        {
            if (WornBelow(item)) return -1;
            int gold = Gear.Sell(item);
            if (gold < 0) return -1;
            _state.Wallet += gold;
            Changed?.Invoke();
            return gold;
        }

        /// <summary>Whether an owned item can be repaired now.</summary>
        public RepairCheck CheckRepair(GearItem item)
        {
            var owned = Gear.Owned(item);
            if (owned == null) return RepairCheck.NotOwned;
            if (owned.MissingDurability <= 0) return RepairCheck.Whole;
            return Wallet >= owned.RepairCost ? RepairCheck.Ok : RepairCheck.NeedsGold;
        }

        /// <summary>Gold to repair every worn item that is damaged.</summary>
        public int RepairAllCost
        {
            get
            {
                int total = 0;
                foreach (var item in Gear.Loadout) total += item.RepairCost;
                return total;
            }
        }

        /// <summary>Pays gold to bring an owned item back to full durability. False, nothing taken, unless <see cref="CheckRepair"/> is Ok.</summary>
        public bool Repair(GearItem item)
        {
            if (CheckRepair(item) != RepairCheck.Ok) return false;
            var owned = Gear.Owned(item);
            _state.Wallet -= owned.RepairCost;
            Gear.Repair(owned);
            Live.Note(DeedMetric.Repairs);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Repairs the worn items, cheapest first, as far as the wallet reaches. Returns the gold spent.</summary>
        public int RepairWorn()
        {
            var worn = new List<GearItem>(Gear.Loadout);
            worn.Sort((a, b) => a.RepairCost.CompareTo(b.RepairCost));
            int spent = 0;
            foreach (var item in worn)
            {
                int cost = item.RepairCost;
                if (cost <= 0 || cost > Wallet) continue;
                _state.Wallet -= cost;
                Gear.Repair(item);
                spent += cost;
            }

            if (spent > 0)
            {
                Live.Note(DeedMetric.Repairs);
                Changed?.Invoke();
            }

            return spent;
        }

        /// <summary>Gives the family an item (a reward, a gift, a test): a copy of one it owns turns into shards.</summary>
        public GearGrant Receive(GearItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var grant = Grant(item);
            Changed?.Invoke();
            return grant;
        }

        /// <summary>Wears an owned item in its slot, replacing what was there. False when it is not owned.</summary>
        public bool Equip(GearItem item)
        {
            if (InTheDen || !Gear.Equip(item)) return false;
            Changed?.Invoke();
            return true;
        }

        public bool Unequip(GearSlot slot)
        {
            if (InTheDen || !Gear.Unequip(slot)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Wears the strongest owned item of every slot. Returns how many slots changed.</summary>
        public int EquipBest()
        {
            if (InTheDen) return 0;
            int changed = 0;
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var best = Gear.BestFor(slot);
                if (best == null || ReferenceEquals(Gear.Equipped(slot), best)) continue;
                Gear.Equip(best);
                changed++;
            }

            if (changed > 0) Changed?.Invoke();
            return changed;
        }

        /// <summary>
        /// The rule at the start of every descent: each EMPTY slot gets the
        /// strongest owned item for it; a slot that already wears something
        /// keeps it, so an item the player chose is never swapped out.
        /// Returns how many slots were filled.
        /// </summary>
        public int FillEmptySlots()
        {
            if (InTheDen) return 0;
            int filled = 0;
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                if (Gear.Equipped(slot) != null) continue;
                var best = Gear.BestFor(slot);
                if (best == null || !Gear.Equip(best)) continue;
                filled++;
            }

            if (filled > 0) Changed?.Invoke();
            return filled;
        }

        /// <summary>Breaks an owned item into shards (a share of its levels comes back). Returns the shards, or -1 when it is not owned.</summary>
        public int Salvage(GearItem item)
        {
            if (WornBelow(item)) return -1;
            int shards = Gear.Salvage(item);
            if (shards >= 0) Changed?.Invoke();
            return shards;
        }

        public GearCheck CheckLevelUp(GearItem item) => Gear.CheckLevelUp(item);

        /// <summary>Spends shards to raise an owned item one level (+8 at most).</summary>
        public bool TryLevelUp(GearItem item)
        {
            if (!Gear.LevelUp(item)) return false;
            Live.Note(DeedMetric.LevelUps);
            Changed?.Invoke();
            return true;
        }

        // Curses and modes

        /// <summary>Turns a curse on or off; false while curses are locked.</summary>
        public bool SetCurse(CurseId curse, bool active)
        {
            bool changed = Curses.SetActive(curse, active);
            if (changed) Changed?.Invoke();
            return changed;
        }

        // The Pact of Damnation

        /// <summary>True once the Gatekeeper has fallen to the family: the pact can be sworn.</summary>
        public bool PactOpen => Pact.Opened;

        /// <summary>A condition can be sworn: the pact is open and the boss of its chapter has fallen.</summary>
        public bool IsPactUnlocked(PactConditionId id) => PactOpen && PactRules.IsUnlocked(id, Stats.BossesBeaten);

        /// <summary>The highest Blight the family's unlocked conditions reach.</summary>
        public int MaxBlight => PactOpen ? PactRules.MaxBlight(Stats.BossesBeaten) : 0;

        /// <summary>The pact the next descent is sworn under: the remembered pact, unlocked conditions only.</summary>
        public Pact SwornPact => Pact.Sworn.Where(IsPactUnlocked);

        /// <summary>Swears a condition at a rank (0 lifts it). False, changing nothing, while it is locked.</summary>
        public bool SetPactRank(PactConditionId id, int rank)
        {
            if (!IsPactUnlocked(id)) return false;
            var next = Pact.Sworn.With(id, rank);
            if (next.Rank(id) == Pact.Sworn.Rank(id)) return true;
            Pact.Sworn = next;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Swears a whole pact; locked conditions in it are dropped. False while the pact is closed.</summary>
        public bool Swear(Pact pact)
        {
            if (!PactOpen) return false;
            Pact.Sworn = (pact ?? new Pact()).Where(IsPactUnlocked);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// A pact for playtests and the autopilot (<c>?blight=12</c>): sworn on
        /// every run whatever the family has unlocked, and never saved.
        /// </summary>
        public Pact PlaytestPact { get; set; }

        /// <summary>Lifts every condition: the next descent is at Blight 0.</summary>
        public void ClearPact()
        {
            if (Pact.Sworn.IsEmpty) return;
            Pact.Sworn = new Pact();
            Changed?.Invoke();
        }

        /// <summary>A pact bounty's gold and shards; only <see cref="PactRewards.Pay(Progression, PactBounty)"/> calls it.</summary>
        internal void GrantBountyGoldAndShards(int gold, int shards)
        {
            if (gold > 0)
            {
                _state.Wallet += gold;
                Stats.GoldBanked += gold;
            }

            Gear.AddShards(shards);
        }

        public bool IsModeUnlocked(GameModeId mode) => _state.UnlockedModes.Contains(mode);

        public IReadOnlyCollection<GameModeId> UnlockedModes => _state.UnlockedModes;

        /// <summary>The best Daily Den score for a yyyymmdd date, or 0.</summary>
        public int DailyBest(int dateKey) => _state.DailyBests.TryGetValue(dateKey, out int score) ? score : 0;

        /// <summary>Whether the family has finished a Daily Den run on a yyyymmdd date (a fall that banked 0 counts).</summary>
        public bool PlayedDaily(int dateKey) => _state.DailyBests.ContainsKey(dateKey);

        // Codex

        /// <summary>The first-sight card for a pattern was shown.</summary>
        public void MarkTaught(PatternId pattern)
        {
            if (Codex.Teach(pattern)) Changed?.Invoke();
        }

        public bool IsTaught(PatternId pattern) => Codex.IsTaught(pattern);

        /// <summary>The first-meeting card of a mechanic was read: it never stops the game again.</summary>
        public void MarkLearned(Lesson lesson)
        {
            if (lesson == null) throw new ArgumentNullException(nameof(lesson));
            if (!Tips)
            {
                // The Tips switch is off: the card is not shown (LessonCard.Show), so the lesson stays
                // unread; it is only noted, and shows at its next natural moment once the tips are on.
                if (_state.SkippedLessons.Add(lesson.Id)) Changed?.Invoke();
                return;
            }

            _state.SkippedLessons.Remove(lesson.Id);
            // The pacer may hold the card back (a good-to-know lesson becomes a tip, a card too soon after another
            // waits): then nothing is learned and nothing changes; the card's Show stands down.
            if (Admit != null && !Admit(lesson)) return;
            if (Codex.Learn(lesson.Id)) Changed?.Invoke();
        }

        /// <summary>
        /// The pacing gate (unity/DESIGN.md, "Pacing the lessons"), asked by <see cref="MarkLearned"/> just before a
        /// card would show: false holds the card back and leaves the lesson unread. Null (tests, tools) admits all.
        /// </summary>
        public Func<Lesson, bool> Admit { get; set; }

        /// <summary>A tip for an unread good-to-know lesson has shown: its Codex page opens, marked new.</summary>
        public void TipShown(Lesson lesson)
        {
            if (lesson == null) throw new ArgumentNullException(nameof(lesson));
            if (Codex.HasLearned(lesson.Id)) return;
            Codex.Tip(lesson.Id);
            Changed?.Invoke();
        }

        /// <summary>How many tips an unread lesson has had.</summary>
        public int TipsShown(Lesson lesson) => lesson == null ? 0 : Codex.TipsShown(lesson.Id);

        /// <summary>
        /// The one question every first-time card asks before it shows: has
        /// the family read it? With the Tips switch off an unread lesson
        /// answers yes for the asker (no card, no dim, no pause) and is noted
        /// in <see cref="SkippedLessons"/>; the Codex's own record
        /// (<see cref="Codex.HasLearned"/>) keeps it unread, so once the tips
        /// are on again it shows at its next natural moment.
        /// </summary>
        public bool HasLearned(Lesson lesson)
        {
            if (lesson == null) return false;
            if (Codex.HasLearned(lesson.Id)) return true;
            if (!Tips)
            {
                // Saved with the next change; no Changed here, this is asked while screens refresh.
                _state.SkippedLessons.Add(lesson.Id);
                return true;
            }

            return false;
        }

        /// <summary>
        /// The Tips switch: off, no first-time card interrupts play or the
        /// Hall. A device preference, kept by <see cref="StartOver"/>.
        /// </summary>
        public bool Tips
        {
            get => !_state.TipsOff;
            set => Set(ref _state.TipsOff, !value);
        }

        /// <summary>Lessons that would have been shown while the tips were off.</summary>
        public IReadOnlyCollection<string> SkippedLessons => _state.SkippedLessons;

        /// <summary>The Hall's music: empty for its own track, <c>"shuffle"</c>, or a track key. A device preference.</summary>
        public string HallMusic
        {
            get => _state.HallMusic ?? string.Empty;
            set
            {
                string v = value ?? string.Empty;
                if (v == HallMusic) return;
                _state.HallMusic = v;
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Reset all progress: the family, its history, gold, shards, manor,
        /// gear, heirlooms, the Codex, feats, curses, the pact, lessons, daily
        /// and board records all go, and a new family is founded from
        /// <paramref name="random"/> as on a first launch (its house awaits a
        /// name). The device's preferences stay: sound, reduced motion,
        /// haptics, language, the Tips and Online switches and the Hall's music. In place,
        /// so everything bound to this object sees the new family.
        /// </summary>
        public void StartOver(IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            Become(ProgressionState.NewGame(random, _state.Language), () => random);
        }

        /// <summary>
        /// Another house takes this one's place (a backup code read back): its
        /// family and everything it owns, in place like <see cref="StartOver"/>.
        /// The device's preferences stay as they are here. Throws, with nothing
        /// changed, when <paramref name="save"/> cannot be read.
        /// </summary>
        public void Restore(SaveData save)
        {
            // Read whole once first: a family that cannot be read must fail before anything here changes.
            var read = new Progression(save).ToSaveData();
            Become(SaveMapper.Load(read), ClockRandom);
        }

        /// <summary>Takes on another family, keeping what belongs to the device: sound, reduced motion, haptics, language, the Tips switch and the Hall's music.</summary>
        private void Become(ProgressionState fresh, Func<IRandom> random)
        {
            var old = _state;
            fresh.Language = old.Language;
            fresh.ReducedMotion = old.ReducedMotion;
            fresh.Muted = old.Muted;
            fresh.MusicVolume = old.MusicVolume;
            fresh.EffectsVolume = old.EffectsVolume;
            fresh.HapticsOff = old.HapticsOff;
            fresh.TipsOff = old.TipsOff;
            fresh.OnlineOff = old.OnlineOff;
            fresh.VisualCues = old.VisualCues;
            fresh.Graphics = old.Graphics;
            fresh.HallMusic = old.HallMusic;
            _state = fresh;
            InTheDen = false;
            Live = new HouseLive(this);
            LiveMapper.Load(fresh.LiveRecord, Live, random);
            fresh.LiveRecord = null;
            RefreshUnlocks();
            Changed?.Invoke();
        }

        /// <summary>
        /// Reset tips: every first-time card and the opening hints show again, as
        /// if the family were seeing them for the first time. Gold, heirs, the
        /// manor and the Codex's record are not touched.
        /// </summary>
        public void ShowTipsAgain()
        {
            Codex.ShowAllAgain();
            _state.TutorialDone = false;
            Changed?.Invoke();
        }

        // Hero

        /// <summary>The current heir's profile for <paramref name="mode"/>.</summary>
        public HeroProfile BuildProfile(GameModeId mode = GameModeId.Bloodline) => BuildProfile(Bloodline.Current, mode);

        /// <summary>A profile for any heir (the Daily Den's guest, a child on offer) with the family's manor, heirlooms and curses.</summary>
        public HeroProfile BuildProfile(Heir heir, GameModeId mode)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            string parentName = Bloodline.TryGet(heir.Id, out var member) && member == heir
                ? Bloodline.GhostOf(heir)?.Name
                : Bloodline.TryGet(heir.ParentId, out var parent) ? parent.Name : null;
            int might = Bloodline.TryGet(heir.Id, out var known) && known == heir ? Bloodline.MightOf(heir) : 0;
            string score = Bloodline.TryGet(heir.Id, out var kin) && kin == heir ? Bloodline.ScoreOf(heir) : null;
            return HeroProfileBuilder.For(heir, parentName)
                .WithMight(might)
                .WithScore(score)
                .WithManor(Manor)
                .WithHeirlooms(Heirlooms.Owned())
                .WithGear(Gear.Loadout)
                .WithCurses(Curses.Active)
                .WithRankPerks(Live.Rank)
                .WithPact(PlaytestPact ?? SwornPact)
                .ForMode(mode)
                .Build()
                .WithLegacy(Legacy, mode);
        }

        /// <summary>
        /// Everything <see cref="BuildProfile(Heir, GameModeId)"/> reads, written down:
        /// a saved descent rebuilds its hero from this (<see cref="BuildProfile(ProfileSourceRecord)"/>)
        /// and never from the Hall as it stands later, so gear changed or a building bought
        /// while the heir waits below does not change the hero in the den.
        /// </summary>
        public ProfileSourceRecord ProfileSource(Heir heir, GameModeId mode)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            string parentName = Bloodline.TryGet(heir.Id, out var member) && member == heir
                ? Bloodline.GhostOf(heir)?.Name
                : Bloodline.TryGet(heir.ParentId, out var parent) ? parent.Name : null;
            int might = Bloodline.TryGet(heir.Id, out var known) && known == heir ? Bloodline.MightOf(heir) : 0;
            var source = new ProfileSourceRecord
            {
                mode = mode.ToString(),
                heir = SaveMapper.SaveHeir(heir),
                parentName = parentName ?? string.Empty,
                might = might,
                score = (Bloodline.TryGet(heir.Id, out var kin) && kin == heir ? Bloodline.ScoreOf(heir) : null) ?? string.Empty,
                manor = SaveMapper.SaveManor(Manor),
                rank = Live.Rank,
                pact = (PlaytestPact ?? SwornPact).Entries(),
            };
            foreach (var heirloom in Heirlooms.Owned()) source.heirlooms.Add(heirloom.ToString());
            foreach (var item in Gear.Loadout) source.gear.Add(SaveMapper.SaveItem(item));
            foreach (var curse in Curses.Active) source.curses.Add(curse.ToString());
            return source.KeepLegacy(Legacy);
        }

        /// <summary>
        /// The hero a <see cref="ProfileSourceRecord"/> describes, built the way
        /// <see cref="BuildProfile(Heir, GameModeId)"/> builds it, with the Daily
        /// Den's mutators for its date. Throws on a record it cannot read.
        /// </summary>
        public static HeroProfile BuildProfile(ProfileSourceRecord source)
        {
            if (source == null || source.heir == null) throw new ArgumentException("The profile's source is missing.");
            if (!Enum.TryParse(source.mode, out GameModeId mode) || !Enum.IsDefined(typeof(GameModeId), mode)) throw new ArgumentException($"Unknown mode '{source.mode}'.");
            var heir = SaveMapper.LoadHeir(source.heir);
            var heirlooms = new List<HeirloomId>();
            foreach (var name in source.heirlooms ?? new List<string>())
            {
                if (Enum.TryParse(name, out HeirloomId id) && Enum.IsDefined(typeof(HeirloomId), id)) heirlooms.Add(id);
                else throw new ArgumentException($"Unknown heirloom '{name}'.");
            }

            var curses = new List<CurseId>();
            foreach (var name in source.curses ?? new List<string>())
            {
                if (Enum.TryParse(name, out CurseId id) && Enum.IsDefined(typeof(CurseId), id)) curses.Add(id);
                else throw new ArgumentException($"Unknown curse '{name}'.");
            }

            var gear = new List<GearItem>();
            foreach (var record in source.gear ?? new List<GearItemRecord>())
            {
                gear.Add(SaveMapper.LoadItem(record) ?? throw new ArgumentException($"Unknown gear '{record?.baseId}'."));
            }

            var profile = HeroProfileBuilder.For(heir, string.IsNullOrEmpty(source.parentName) ? null : source.parentName)
                .WithMight(source.might)
                .WithScore(source.score)
                .WithManor(SaveMapper.LoadManor(source.manor))
                .WithHeirlooms(heirlooms)
                .WithGear(gear)
                .WithCurses(curses)
                .WithRankPerks(source.rank)
                .WithPact(GaliosDen.Core.Meta.Pact.FromEntries(source.pact ?? new List<string>()))
                .ForMode(mode)
                .Build()
                .WithLegacy(source, mode);
            if (source.dailyDate > 0)
            {
                int date = source.dailyDate;
                GaliosDen.Core.Live.Mutators.Apply(GaliosDen.Core.Live.Mutators.ForDate(date / 10000, date / 100 % 100, date % 100), profile);
            }

            return profile;
        }

        // The end of a run

        /// <summary>
        /// Folds a finished run in, in this order: practice runs only teach the
        /// codex. Otherwise gold (all of it on an escape, the Family Vault's
        /// share on a fall, into the wallet in paying modes); Fallen Kin laid to
        /// rest and their gold; heirlooms for first boss kills by a family heir;
        /// the saga's end when the First Keeper falls; the heir's fate and
        /// story; the codex; lifetime records; the daily best; curses after the
        /// Shade Knight; feats and their gold; mode unlocks.
        /// </summary>
        public RunSummary Record(RunReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var rules = ModeCatalog.RulesFor(report.Mode);
            var stats = report.Stats;
            var summary = new RunSummary { Mode = report.Mode };

            if (rules.IsPractice)
            {
                Codex.Absorb(stats);
                summary.Live = Live.OnRun(report, summary, null, 0, false);
                Changed?.Invoke();
                return summary;
            }

            bool familyRun = rules.HeirSource == HeirSource.CurrentHeir;
            if (familyRun && rules.EndsHeir && Bloodline.AwaitingChoice)
            {
                throw new InvalidOperationException("Choose the next heir before recording another Bloodline run.");
            }

            var heir = familyRun ? Bloodline.Current : null;
            bool escaped = report.Outcome == RunOutcome.Escaped;
            var beatenBefore = new HashSet<BossId>(Stats.BossesBeaten);
            bool pactWasOpen = PactOpen;
            summary.Pact = report.Pact ?? new Pact();
            summary.GateToll = report.GateToll;

            // Gold.
            int carried = Math.Max(0, report.GoldCarried);
            int vaultKept = !escaped && rules.ManorApplies && rules.PaysWallet ? Manor.VaultShare(carried) : 0;
            int banked = escaped ? carried : vaultKept;
            summary.GoldCarried = carried;
            summary.GoldBanked = banked;
            summary.VaultKept = vaultKept;
            summary.GoldLost = carried - banked;
            if (rules.PaysWallet)
            {
                _state.Wallet += banked;
                Stats.GoldBanked += banked;
            }

            // Worn gear wears down on every run it was worn.
            if (familyRun && rules.GearApplies)
            {
                double wear = PactRules.WearScale(report.Pact);
                summary.GearBroke = Gear.WearDown(Worn(stats.Kills, wear), Worn(stats.HitsTaken, wear), Worn(stats.FloorsCleared, wear));
            }

            // Gear: banked on an escape like gold, lost on a fall.
            if (rules.GearDrops)
            {
                if (escaped)
                {
                    var grants = new List<GearGrant>();
                    foreach (var item in stats.GearFound) grants.Add(Grant(item, true));
                    summary.GearBanked = grants;
                    foreach (var grant in grants) summary.GearShards += grant.ShardsGained;
                }
                else
                {
                    // The first find goes home whatever happens; the rest stays on the body.
                    var onBody = new List<GearItem>(stats.GearFound);
                    if (stats.FirstFind != null && onBody.Remove(stats.FirstFind))
                    {
                        var kept = Grant(stats.FirstFind);
                        summary.GearBanked = new List<GearGrant> { kept };
                        summary.GearShards += kept.ShardsGained;
                        summary.FirstFindKept = kept;
                    }

                    summary.GearLost = onBody;
                    if (familyRun && heir != null) LeaveGearOnTheBody(report, heir, summary, onBody);
                }

                summary.GearRecovered = stats.GearRecoveries;
            }

            if (familyRun)
            {
                // Read before the run is written into the tree: it speaks of those who fell before.
                if (rules.EndsHeir) summary.Echo = FamilyEcho.OnSummary(this, heir, report);
                LayShadesToRest(stats, rules, summary);
                summary.NewHeirlooms = GrantHeirlooms(stats, heir);
                if (stats.BeatFirstKeeper && !Bloodline.SagaEnded)
                {
                    Bloodline.EndSaga();
                    // The descent being recorded counts: its heir's own tally is only raised below.
                    _state.SagaDescents = 1 + Bloodline.All.Sum(h => h.Descents);
                    summary.SagaEnded = true;
                }

                if (rules.EndsHeir)
                {
                    Bloodline.EndRun(new HeirEnding(
                        escaped ? HeirFate.Escaped : HeirFate.Fell,
                        Math.Max(1, report.Floor),
                        report.KillerName,
                        carried,
                        banked,
                        stats.BossesDefeated,
                        summary.NewHeirlooms));
                    summary.ChildrenAwait = true;
                    int yearBefore = Bloodline.Year;
                    summary.Chronicle = PassYears(heir);
                    summary.YearsPassed = Bloodline.Year - yearBefore;
                    summary.Year = Bloodline.Year;
                }

                summary.Heir = heir;
                summary.Story = heir.Story();
            }

            int codexBefore = CodexSize();
            bool firstDaily = report.Mode == GameModeId.DailyDen && report.DailyDate > 0 && !PlayedDaily(report.DailyDate);
            Codex.Absorb(stats);
            RecordStats(report, rules, heir, summary);
            summary.FirstFalls = Stats.BossesBeaten.Where(b => !beatenBefore.Contains(b)).ToList();
            RecordDaily(report, summary);

            if (stats.BossesDefeated.Contains(BossId.ShadeKnight)) summary.CursesUnlocked = Curses.Unlock();
            if (!pactWasOpen && PactRules.Opens(report.Mode, stats.BossesDefeated))
            {
                Pact.Opened = true;
                summary.PactOpened = true;
            }

            if (familyRun) RecordPact(report, heir, beatenBefore, summary);

            if (familyRun) summary.Page = FindPage();
            AwardFeats(report, rules, heir, summary);
            summary.ModesUnlocked = RefreshUnlocks();
            summary.Live = Live.OnRun(report, summary, heir != null && rules.ClassesApply ? heir.Class : (HeroClassId?)null, CodexSize() - codexBefore, firstDaily);
            Changed?.Invoke();
            return summary;
        }

        // The first edition's API

        public int BestScore => Stats.BestScore;

        public int DeepestFloor => Stats.DeepestFloor;

        public int Runs => Stats.Runs;

        /// <summary>The v1 view of the family for the old save service: upgrades from the manor, records from the stats.</summary>
        public ProgressionSnapshot Snapshot => SaveMigration.ToV1(_state);

        public int Level(UpgradeType type) => Manor.Level(SaveMigration.BuildingFor(type));

        public bool IsMaxed(UpgradeType type) => Manor.IsMaxed(SaveMigration.BuildingFor(type));

        /// <summary>Price of the next level, or null when maxed. The manor's prices.</summary>
        public int? NextCost(UpgradeType type) => Manor.NextCost(SaveMigration.BuildingFor(type));

        public bool CanBuy(UpgradeType type) => CheckBuild(SaveMigration.BuildingFor(type)) == BuildCheck.Ok;

        public bool TryBuy(UpgradeType type) => TryBuild(SaveMigration.BuildingFor(type));

        /// <summary>The Classic hero: a Knight's body with the Forge, Infirmary, Apothecary and heirlooms.</summary>
        public HeroLoadout CreateLoadout()
        {
            var profile = BuildProfile(GameModeId.Classic);
            return new HeroLoadout(profile.MaxHp, profile.StartingHealthPotions, Manor.Level(BuildingId.Forge));
        }

        /// <summary>
        /// Records a run of the first edition: banks its gold (with the
        /// Family Vault's share of a fall), counts it and keeps the records.
        /// The family tree is left alone. Returns true on a new best score.
        /// </summary>
        public bool Record(RunResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            int banked = Math.Max(0, result.GoldBanked) + Manor.VaultShare(result.GoldLost);
            _state.Wallet += banked;
            Stats.GoldBanked += banked;
            Stats.Runs++;
            if (result.Outcome == RunOutcome.Escaped) Stats.Escapes++;
            else Stats.Falls++;
            Stats.Kills += Math.Max(0, result.Kills);
            Stats.BossKills += Math.Max(0, result.BossesDefeated);
            Stats.DeepestFloor = Math.Max(Stats.DeepestFloor, result.Floor);
            bool best = result.GoldBanked > Stats.BestScore;
            if (best) Stats.BestScore = result.GoldBanked;
            RefreshUnlocks();
            Changed?.Invoke();
            return best;
        }

        // Steps of Record

        private static int Worn(int count, double scale) => (int)Math.Round(count * scale, MidpointRounding.AwayFromZero);

        /// <summary>
        /// The pact's part of a run: what the run's first boss kills unlocked;
        /// then, in Bloodline only, one bounty per boss felled at this Blight's
        /// threshold (once ever per boss and threshold), the class's highest
        /// Blight per boss, and the milestones a boss kill at this Blight reaches.
        /// </summary>
        private void RecordPact(RunReport report, Heir heir, HashSet<BossId> beatenBefore, RunSummary summary)
        {
            var unlocked = new List<PactConditionId>();
            foreach (var condition in PactCatalog.All)
            {
                if (!beatenBefore.Contains(condition.UnlockedBy) && Stats.HasBeaten(condition.UnlockedBy)) unlocked.Add(condition.Id);
            }

            summary.ConditionsUnlocked = PactOpen ? unlocked : new List<PactConditionId>();

            int blight = report.Blight;
            if (!PactRules.PaysBounties(report.Mode) || blight <= 0 || heir == null) return;
            var felled = new List<BossId>();
            foreach (var boss in report.Stats.BossesDefeated)
            {
                if (!felled.Contains(boss)) felled.Add(boss);
            }

            if (felled.Count == 0) return;
            int threshold = PactRules.ThresholdFor(blight);
            var bounties = new List<PactBounty>();
            var records = new List<BossId>();
            foreach (var boss in felled)
            {
                if (threshold > 0 && Pact.Claim(boss, threshold))
                {
                    var bounty = PactRules.Bounty(boss, threshold);
                    PactRewards.Pay(this, bounty);
                    bounties.Add(bounty);
                }

                if (Pact.SetRecord(heir.Class, boss, blight)) records.Add(boss);
            }

            Pact.HighestBlight = Math.Max(Pact.HighestBlight, blight);
            var milestones = new List<PactMilestone>();
            foreach (var milestone in PactRules.MilestonesUpTo(blight))
            {
                if (!Pact.Reach(milestone)) continue;
                milestones.Add(milestone);
                PactRewards.Pay(this, milestone);
            }

            summary.Bounties = bounties;
            summary.NewRecords = records;
            summary.NewMilestones = milestones;
        }

        /// <summary>
        /// The years of a descent pass at the manor, rolled from the family's
        /// state so the same save always ages the same way. Everyone new (a
        /// child, a spouse, a cadet) enters the codex.
        /// </summary>
        private IReadOnlyList<ChronicleEvent> PassYears(Heir below)
        {
            int before = Bloodline.NextId;
            var random = new SeededRandom(unchecked((ulong)(Bloodline.Year * 2654435761L + below.Id * 40503L + Stats.Runs * 2246822519L + before * 3266489917L)));
            string missed = below.Fate == HeirFate.Fell ? FamilyEcho.ForChronicle(below, FallenBefore(below)) : null;
            var chronicle = Bloodline.PassYears(random, Names, below, missed: missed);
            foreach (var person in Bloodline.All)
            {
                if (person.Id >= before) Codex.SeeHeir(person);
            }

            return new List<ChronicleEvent>(chronicle);
        }

        private void SeeOffer(IReadOnlyList<Heir> offer)
        {
            foreach (var child in offer) Codex.SeeHeir(child);
            Changed?.Invoke();
        }

        /// <summary>
        /// A fall leaves the loot carried this run and the worn items that
        /// roll a loss on the heir's body, on the floor where the heir fell.
        /// </summary>
        private void LeaveGearOnTheBody(RunReport report, Heir heir, RunSummary summary, IReadOnlyList<GearItem> carried)
        {
            var random = new SeededRandom(unchecked((ulong)(heir.Id * 7919 + report.Floor * 104729 + Gear.Pity.TotalPulls * 15485863 + Stats.Runs * 32452843 + Gear.Stash.Count)));
            var lost = GearBodyRules.RollLosses(Gear, random);
            summary.GearLeftEquipped = lost;
            summary.GearBody = Gear.LeaveBody(heir.Id, report.Floor, carried, lost);
        }

        /// <summary>What a fallen heir's body still holds, or null: for the shade's introduction and the family tree.</summary>
        public GearBody BodyOf(int heirId) => Gear.BodyOf(heirId);

        /// <summary>The bodies of unlaid heirs on a floor.</summary>
        public IReadOnlyList<GearBody> BodiesOn(int floor) => Gear.BodiesOn(floor);

        /// <summary>The items a body holds, for a run to recover from; empty when none.</summary>
        public IReadOnlyList<GearItem> BodyItems(int heirId) => Gear.BodyOf(heirId)?.Items ?? (IReadOnlyList<GearItem>)Array.Empty<GearItem>();

        private void LayShadesToRest(RunStats stats, ModeRules rules, RunSummary summary)
        {
            var laid = new List<Heir>();
            int gold = 0;
            foreach (int id in stats.ShadesLaidToRest)
            {
                if (!Bloodline.TryGet(id, out var fallen) || fallen == Bloodline.Current) continue;
                if (fallen.Fate != HeirFate.Fell || fallen.IsLaidToRest) continue;
                Bloodline.LayToRest(id);
                Gear.RemoveBody(id);
                laid.Add(fallen);
                gold += FallenKinRules.GoldReturned(fallen);
            }

            if (rules.PaysWallet) _state.Wallet += gold;
            else gold = 0;
            summary.ShadesLaidToRest = laid;
            summary.ShadeGold = gold;
        }

        private List<HeirloomId> GrantHeirlooms(RunStats stats, Heir heir)
        {
            var found = new List<HeirloomId>();
            foreach (var boss in stats.BossesDefeated)
            {
                var heirloom = HeirloomCatalog.ForBoss(boss);
                if (!heirloom.HasValue || !Heirlooms.Grant(heirloom.Value, heir.Id)) continue;
                Codex.Find(heirloom.Value);
                found.Add(heirloom.Value);
            }

            return found;
        }

        private void RecordStats(RunReport report, ModeRules rules, Heir heir, RunSummary summary)
        {
            Stats.Runs++;
            if (report.Outcome == RunOutcome.Escaped) Stats.Escapes++;
            else Stats.Falls++;
            Stats.Add(report.Stats);
            if (heir != null && rules.ClassesApply) Stats.MarkClassRun(heir.Class);

            int score = ModeCatalog.Score(report);
            summary.Score = score;
            if (rules.TracksDepth)
            {
                summary.NewDeepestFloor = report.Floor > Stats.DeepestFloor;
                Stats.DeepestFloor = Math.Max(Stats.DeepestFloor, report.Floor);
                summary.NewBestScore = score > Stats.BestScore;
                if (summary.NewBestScore) Stats.BestScore = score;
            }

            if (report.Mode == GameModeId.Gauntlet) Stats.GauntletBestKills = Math.Max(Stats.GauntletBestKills, score);
            if (report.Mode == GameModeId.BossRush) Stats.BossRushBestScore = Math.Max(Stats.BossRushBestScore, score);
        }

        private void RecordDaily(RunReport report, RunSummary summary)
        {
            if (report.Mode != GameModeId.DailyDen || report.DailyDate <= 0) return;
            int score = ModeCatalog.Score(report);
            bool played = _state.DailyBests.TryGetValue(report.DailyDate, out int best);
            if (!played || score > best)
            {
                _state.DailyBests[report.DailyDate] = score;
                summary.NewDailyBest = true;
            }

            DailyDen.Prune(_state.DailyBests, report.DailyDate);
        }

        private void AwardFeats(RunReport report, ModeRules rules, Heir heir, RunSummary summary)
        {
            var family = new FamilyState(
                heir?.Generation ?? 0,
                heir?.InheritedGenes.Count ?? 0,
                Stats.ClassesRun,
                Codex.PerfectedPatterns,
                Codex.PerfectedMinigames,
                rules.CursesApply ? Curses.Active.Count : 0,
                Codex.Combos.Count,
                Codex.ShinyFound,
                Codex.ShinyFoundOf(GearRarity.Legendary));
            var met = FeatTracker.Evaluate(report, family, Feats.Earned);
            int gold = 0;
            foreach (var feat in met)
            {
                if (!Feats.Earn(feat)) continue;
                gold += FeatCatalog.Get(feat).RewardGold;
            }

            _state.Wallet += gold;
            summary.NewFeats = met;
            summary.FeatGold = gold;
        }

        /// <summary>Opens every mode whose condition is now met; returns the ones opened just now.</summary>
        private IReadOnlyList<GameModeId> RefreshUnlocks()
        {
            var opened = new List<GameModeId>();
            foreach (var mode in ModeCatalog.All)
            {
                if (ModeCatalog.IsUnlocked(mode, Stats) && _state.UnlockedModes.Add(mode.Id)) opened.Add(mode.Id);
            }

            return opened;
        }

        private void Set(ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }

        /// <summary>Entries the codex holds: enemies, elites, patterns, rooms, genes, combos, heirlooms and gear, for the Renown of discoveries.</summary>
        private int CodexSize() =>
            Codex.Enemies.Count + Codex.Elites.Count + Codex.Patterns.Count + Codex.Minigames.Count
            + Codex.Genes.Count + Codex.Combos.Count + Codex.Heirlooms.Count + Codex.FoundGear.Count;

        private static IRandom ClockRandom() => new SeededRandom((ulong)DateTime.UtcNow.Ticks);
    }
}
