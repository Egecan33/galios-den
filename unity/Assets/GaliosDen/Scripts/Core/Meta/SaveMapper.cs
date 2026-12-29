using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The live domain objects behind <see cref="Progression"/>.</summary>
    internal sealed class ProgressionState
    {
        public int Wallet;
        public bool TutorialDone;
        public bool CreditsSeen;
        public readonly HashSet<SceneId> ScenesSeen = new HashSet<SceneId>();
        public int SagaDescents;
        public bool ReducedMotion;
        public bool Muted;
        public int MusicVolume = 100;
        public int EffectsVolume = 100;
        public bool HapticsOff;
        public bool TipsOff;
        public bool VisualCues;
        public int Graphics;
        public string HallMusic = string.Empty;
        public readonly HashSet<string> SkippedLessons = new HashSet<string>();
        public bool OnlineOff;
        public bool OnlineNoticeSeen;

        /// <summary>The saved language code; empty until one is chosen or read from the device.</summary>
        public string Language = string.Empty;
        public Manor Manor;
        public Bloodline Bloodline;
        public readonly Heirlooms Heirlooms = new Heirlooms();
        public readonly Curses Curses = new Curses();
        public readonly FeatBook Feats = new FeatBook();
        public readonly Codex Codex = new Codex();
        public readonly LifetimeStats Stats = new LifetimeStats();
        public readonly GearLocker Gear = new GearLocker();
        public readonly PactBook Pact = new PactBook();
        public readonly LegacyBook Legacy = new LegacyBook();
        public readonly StoryBook Story = new StoryBook();
        public readonly HashSet<GameModeId> UnlockedModes = new HashSet<GameModeId>();
        public readonly SortedDictionary<int, int> DailyBests = new SortedDictionary<int, int>();

        /// <summary>The live side's record, read by <see cref="Progression"/> when it builds its <see cref="Live.HouseLive"/>.</summary>
        public Live.LiveRecord LiveRecord;

        /// <summary>
        /// A new family: an empty manor and a founder rolled from <paramref name="random"/>,
        /// named from the pack of <paramref name="language"/> (the classic pack when it is empty).
        /// </summary>
        public static ProgressionState NewGame(IRandom random, string language = null)
        {
            var manor = new Manor();
            string code = Languages.Normalize(language);
            var state = new ProgressionState
            {
                Manor = manor,
                Language = code,
                Bloodline = Bloodline.Found(manor, random, Lineage.Names.For(code)),
            };

            // The founding household's genes are the family's first entries in the codex.
            foreach (var person in state.Bloodline.All) state.Codex.SeeHeir(person);
            state.Story.Begun = true;
            return state;
        }
    }

    /// <summary>
    /// Converts between the domain and the save records. Reading is
    /// forgiving: unknown names are skipped and levels clamped, so a save
    /// from a later build degrades instead of failing. A broken family tree
    /// still throws, because guessing a family would be worse.
    /// </summary>
    internal static class SaveMapper
    {
        /// <summary>Seed for the founder of a save that has no tree (a hand-written or emptied save).</summary>
        private const ulong EmptyTreeSeed = 0x5EED;

        public static ProgressionState Load(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.version != SaveData.CurrentVersion)
            {
                throw new ArgumentException($"Save version {data.version} is not {SaveData.CurrentVersion}.", nameof(data));
            }

            var manor = LoadManor(data.manor);
            var settings = data.settings ?? new SettingsRecord();
            string language = Languages.Normalize(settings.language);
            var state = new ProgressionState
            {
                Wallet = Math.Max(0, data.wallet),
                Manor = manor,
                Language = language,
                Bloodline = LoadBloodline(data.bloodline, manor, language),
            };

            state.TutorialDone = settings.tutorialDone;
            state.CreditsSeen = settings.creditsSeen;
            state.ReducedMotion = settings.reducedMotion;
            state.Muted = settings.muted;
            state.MusicVolume = Percent(100 - settings.musicCut);
            state.EffectsVolume = Percent(100 - settings.effectsCut);
            state.HapticsOff = settings.hapticsOff;
            state.TipsOff = settings.tipsOff;
            state.VisualCues = settings.visualCues;
            state.Graphics = settings.graphics >= 0 && settings.graphics <= 2 ? settings.graphics : 0;
            state.HallMusic = settings.hallMusic ?? string.Empty;
            foreach (var id in settings.skippedLessons ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id)) state.SkippedLessons.Add(id);
            }
            state.OnlineOff = settings.onlineOff;
            state.OnlineNoticeSeen = settings.onlineNoticeSeen;

            foreach (var record in Items(data.heirlooms))
            {
                if (record == null || !TryParse(record.heirloom, out HeirloomId heirloom)) continue;
                state.Heirlooms.Grant(heirloom, record.foundBy);
                state.Codex.Find(heirloom);
            }

            var curses = data.curses ?? new CursesRecord();
            if (curses.unlocked) state.Curses.Unlock();
            foreach (var name in Items(curses.active))
            {
                if (TryParse(name, out CurseId curse)) state.Curses.SetActive(curse, true);
            }

            foreach (var name in Items(data.feats))
            {
                if (TryParse(name, out FeatId feat)) state.Feats.Earn(feat);
            }

            LoadGear(data.gear ?? new GearRecord(), state.Gear);
            LoadPact(data.pact ?? new PactRecord(), state.Pact);
            state.Legacy.Load(data.legacy);
            LoadStory(data.story ?? new StoryRecord(), state.Story);
            state.Gear.PruneBodies(id => state.Bloodline.TryGet(id, out var fallen) && fallen.Fate == HeirFate.Fell && !fallen.IsLaidToRest);
            LoadCodex(data.codex ?? new CodexRecord(), state.Codex);
            LoadStats(data.stats ?? new StatsRecord(), state.Stats);
            LoadScenes(settings, state);
            state.SagaDescents = Math.Max(0, data.bloodline?.sagaDescents ?? 0);
            var pactRecord = data.pact ?? new PactRecord();
            state.Pact.Opened = pactRecord.opened == 0 ? PactRules.OpenForOldSave(state.Stats.BossesBeaten, state.Pact) : pactRecord.opened == 2;

            foreach (var name in Items(data.unlockedModes))
            {
                if (TryParse(name, out GameModeId mode)) state.UnlockedModes.Add(mode);
            }

            foreach (var record in Items(data.dailyBests))
            {
                if (record != null && record.date > 0) state.DailyBests[record.date] = Math.Max(0, record.score);
            }

            state.LiveRecord = data.live;
            return state;
        }

        public static SaveData Save(ProgressionState state)
        {
            var data = new SaveData
            {
                wallet = state.Wallet,
                settings = new SettingsRecord
                {
                    tutorialDone = state.TutorialDone,
                    creditsSeen = state.CreditsSeen,
                    scenesSeen = Names(Sorted(state.ScenesSeen)),
                    scenesKept = true,
                    reducedMotion = state.ReducedMotion,
                    muted = state.Muted,
                    musicCut = 100 - state.MusicVolume,
                    effectsCut = 100 - state.EffectsVolume,
                    hapticsOff = state.HapticsOff,
                    language = state.Language ?? string.Empty,
                    tipsOff = state.TipsOff,
                    visualCues = state.VisualCues,
                    graphics = state.Graphics,
                    hallMusic = state.HallMusic ?? string.Empty,
                    skippedLessons = state.SkippedLessons.OrderBy(id => id, StringComparer.Ordinal).ToList(),
                    onlineOff = state.OnlineOff,
                    onlineNoticeSeen = state.OnlineNoticeSeen,
                },
                stats = SaveStats(state.Stats),
                manor = SaveManor(state.Manor),
                bloodline = SaveBloodline(state.Bloodline),
                curses = new CursesRecord { unlocked = state.Curses.Unlocked, active = Names(state.Curses.Active) },
                feats = Names(state.Feats.Earned),
                codex = SaveCodex(state.Codex),
                unlockedModes = Names(Sorted(state.UnlockedModes)),
                gear = SaveGear(state.Gear),
                pact = SavePact(state.Pact),
                legacy = state.Legacy.Save(),
                story = SaveStory(state.Story),
            };

            data.bloodline.sagaDescents = state.SagaDescents;
            foreach (var find in state.Heirlooms.Found)
            {
                data.heirlooms.Add(new HeirloomRecord { heirloom = find.Heirloom.ToString(), foundBy = find.HeirId });
            }

            foreach (var best in state.DailyBests) data.dailyBests.Add(new DailyBestRecord { date = best.Key, score = best.Value });
            return data;
        }

        internal static int Percent(int value) => Math.Max(0, Math.Min(100, value));

        /// <summary>
        /// A save from before the scenes has its past behind it: the opening
        /// and whatever its family has already done count as seen, so nothing
        /// plays out of place and every scene it has earned is in the Codex.
        /// </summary>
        private static void LoadScenes(SettingsRecord settings, ProgressionState state)
        {
            foreach (var name in Items(settings.scenesSeen))
            {
                if (TryParse(name, out SceneId scene)) state.ScenesSeen.Add(scene);
            }

            if (settings.scenesKept) return;
            state.ScenesSeen.Add(SceneId.Opening);
            if (state.Bloodline.SagaEnded) state.ScenesSeen.Add(SceneId.KeeperFalls);
            foreach (var scene in Scenes.All)
            {
                var boss = Scenes.BossOf(scene);
                if (boss.HasValue && scene != SceneId.KeeperFalls && state.Stats.HasBeaten(boss.Value)) state.ScenesSeen.Add(scene);
            }
        }

        private static void LoadStory(StoryRecord record, StoryBook book)
        {
            foreach (var line in Items(record.said))
            {
                if (line != null) book.Restore(line.id, line.count);
            }

            foreach (int page in record.pages ?? new List<int>()) book.AddPage(page);
            book.Begun = record.begun;
        }

        private static StoryRecord SaveStory(StoryBook book)
        {
            var record = new StoryRecord { begun = book.Begun, pages = new List<int>(book.Pages) };
            foreach (var line in book.Said.OrderBy(l => l.Value)) record.said.Add(new CountRecord { id = line.Key, count = line.Value });
            return record;
        }

        private static void LoadPact(PactRecord record, PactBook book)
        {
            book.Sworn = Pact.FromEntries(Items(record.sworn));
            foreach (var key in Items(record.bounties)) book.LoadBounty(key);
            foreach (var id in Items(record.milestones)) book.LoadMilestone(id);
            foreach (var entry in Items(record.records)) book.LoadRecord(entry);
            book.HighestBlight = Math.Max(0, Math.Min(PactCatalog.MaxBlight, record.highestBlight));
        }

        private static PactRecord SavePact(PactBook book)
        {
            var record = new PactRecord { sworn = book.Sworn.Entries(), records = book.RecordEntries(), highestBlight = book.HighestBlight, opened = book.Opened ? 2 : 1 };
            record.bounties.AddRange(book.ClaimedKeys);
            record.bounties.Sort(StringComparer.Ordinal);
            foreach (var milestone in PactRules.AllMilestones)
            {
                if (book.HasMilestone(milestone)) record.milestones.Add(milestone.Id);
            }

            return record;
        }

        public static HeirRecord SaveHeir(Heir heir) =>
            new HeirRecord
            {
                id = heir.Id,
                parentId = heir.ParentId,
                generation = heir.Generation,
                name = heir.Name,
                heroClass = heir.Class.ToString(),
                genes = Names(heir.Genes),
                inheritedGenes = Names(heir.InheritedGenes),
                look = heir.Look,
                fate = heir.Fate.ToString(),
                fateFloor = heir.FateFloor,
                killer = heir.Killer ?? string.Empty,
                goldCarried = heir.GoldCarried,
                goldBanked = heir.GoldBanked,
                bossesDefeated = Names(heir.BossesDefeated),
                heirloomsFound = Names(heir.HeirloomsFound),
                laidToRestBy = heir.LaidToRestBy ?? string.Empty,
                kin = heir.Kin.ToString(),
                otherParentId = heir.OtherParentId == Heir.NoParent ? 0 : heir.OtherParentId,
                fromOtherParent = Names(heir.FromOtherParent),
                trueBred = Names(heir.TrueBred),
                house = heir.House ?? string.Empty,
                birthYear = heir.BirthYear,
                lifespan = heir.Lifespan,
                dead = heir.DeathYear.HasValue,
                deathYear = heir.DeathYear ?? 0,
                spouseId = heir.IsWed ? heir.SpouseId : 0,
                descents = heir.Descents,
                seasons = heir.Seasons,
                deepestFloor = heir.DeepestFloor,
                bloodMight = heir.BloodMight,
                renown = heir.Renown,
                dowry = heir.Dowry,
                match = heir.Match == MatchKind.Unknown ? string.Empty : heir.Match.ToString(),
                wedKnown = heir.WedYear.HasValue,
                wedYear = heir.WedYear ?? 0,
                teacherId = heir.TeacherId == Heir.NoParent ? 0 : heir.TeacherId,
                training = heir.Training == TrainingState.None ? string.Empty : heir.Training.ToString(),
                trainingDone = heir.TrainingDone,
                taughtMight = heir.TaughtMight,
                taughtClass = heir.Training == TrainingState.None ? string.Empty : heir.TaughtClass.ToString(),
                techniquePercent = heir.TechniquePercent,
                lessonsEnded = heir.LessonsEnded ?? 0,
            };

        public static Heir LoadHeir(HeirRecord record)
        {
            if (record == null) throw new ArgumentException("An heir record is missing.");
            if (!TryParse(record.heroClass, out HeroClassId heroClass))
            {
                throw new ArgumentException($"Heir {record.id} has an unknown class '{record.heroClass}'.");
            }

            var genes = Parse<GeneId>(record.genes);
            if (!TryParse(record.kin, out Kin kin)) kin = Kin.Blood;
            var heir = new Heir(record.id, record.parentId, record.generation, record.name, heroClass,
                genes, Parse<GeneId>(record.inheritedGenes), record.look, kin,
                record.otherParentId > 0 ? record.otherParentId : Heir.NoParent,
                Carried(Parse<GeneId>(record.fromOtherParent), genes), Carried(Parse<GeneId>(record.trueBred), genes), record.house);
            TryParse(record.fate, out HeirFate fate);
            heir.Restore(fate, record.fateFloor, Renames.Current(record.killer), record.goldCarried, record.goldBanked,
                Parse<BossId>(record.bossesDefeated), Parse<HeirloomId>(record.heirloomsFound), record.laidToRestBy);
            if (record.lifespan > 0)
            {
                heir.RestoreLife(record.birthYear, record.lifespan, record.dead ? record.deathYear : (int?)null,
                    record.spouseId > 0 ? record.spouseId : Heir.NoParent, record.descents, record.seasons, record.deepestFloor,
                    record.bloodMight, record.renown, record.dowry);
            }

            // Family choices: an unknown word or a missing field reads as "none".
            if (TryParse(record.match, out MatchKind match)) heir.Match = match;
            if (record.wedKnown) heir.WedYear = record.wedYear;
            if (record.teacherId > 0 && TryParse(record.training, out TrainingState training) && training != TrainingState.None)
            {
                heir.TeacherId = record.teacherId;
                heir.Training = training;
                heir.TrainingDone = Math.Max(0, Math.Min(FamilyTuning.TrainingSteps, record.trainingDone));
                heir.TaughtMight = Math.Max(0, Math.Min(FamilyTuning.TaughtMightCap, record.taughtMight));
                heir.TechniquePercent = Math.Max(0, Math.Min(100, record.techniquePercent));
                if (record.lessonsEnded > 0) heir.LessonsEnded = record.lessonsEnded;
                if (TryParse(record.taughtClass, out HeroClassId taught)) heir.TaughtClass = taught;
            }

            return heir;
        }

        internal static Manor LoadManor(ManorRecord record)
        {
            var manor = new Manor();
            if (record == null) return manor;
            foreach (var building in Items(record.buildings))
            {
                if (building != null && TryParse(building.building, out BuildingId id)) manor.Restore(id, building.level);
            }

            foreach (var heroClass in Parse<HeroClassId>(record.unlockedClasses)) manor.RestoreClass(heroClass);
            return manor;
        }

        internal static ManorRecord SaveManor(Manor manor)
        {
            var record = new ManorRecord { unlockedClasses = Names(manor.UnlockedClasses) };
            foreach (BuildingId id in Enum.GetValues(typeof(BuildingId)))
            {
                if (id == BuildingId.Barracks) continue;
                record.buildings.Add(new BuildingLevelRecord { building = id.ToString(), level = manor.Level(id) });
            }

            return record;
        }

        private static Bloodline LoadBloodline(BloodlineRecord record, Manor manor, string language)
        {
            if (record == null || record.heirs == null || record.heirs.Count == 0)
            {
                return Bloodline.Found(manor, new SeededRandom(EmptyTreeSeed), Lineage.Names.For(language));
            }

            var heirs = new List<Heir>();
            foreach (var heir in record.heirs) heirs.Add(LoadHeir(heir));
            var offer = new List<Heir>();
            foreach (var child in Items(record.offer)) offer.Add(LoadHeir(child));
            string family = LoadFamilyName(record.familyName, out bool unnamed);
            int? sagaEndedBy = record.sagaEndedById >= 0 ? record.sagaEndedById : (int?)null;
            var bloodline = Bloodline.Restore(manor, family, heirs, record.currentId, offer, record.rerollsUsed, sagaEndedBy,
                record.namePending || unnamed);
            if (record.livingVersion >= LivingVersion) bloodline.ResumeTime(record.year, record.suitorCalls, record.suitorHouse);
            else FamilyMigration.Apply(bloodline, Lineage.Names.For(language));
            bloodline.ResumeChronicle(LoadChronicle(record.chronicle));
            return bloodline;
        }

        /// <summary>Saved chronicle lines; a line with an unknown kind or no words is skipped, never fatal.</summary>
        private static List<ChronicleEvent> LoadChronicle(List<ChronicleRecord> records)
        {
            var lines = new List<ChronicleEvent>();
            foreach (var line in Items(records))
            {
                if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
                if (!Enum.TryParse(line.kind, out ChronicleKind kind)) continue;
                lines.Add(new ChronicleEvent(kind, line.year, line.person, line.other, Renames.Current(line.text)));
            }

            return lines;
        }

        /// <summary>The living family's save format: ages, spouses, the calendar.</summary>
        public const int LivingVersion = 1;

        /// <summary>Only genes the person carries; a hand-edited list must not break the load.</summary>
        private static List<GeneId> Carried(List<GeneId> genes, List<GeneId> carried)
        {
            genes.RemoveAll(gene => !carried.Contains(gene));
            return genes;
        }

        /// <summary>
        /// The saved house name. A name the rules accept loads as it is. One
        /// they refuse (hand-edited, or from a later build with other rules)
        /// is kept, only without rich-text brackets, because losing a chosen
        /// name would be worse. A missing name becomes the first classic one
        /// and the player is asked for a real one.
        /// </summary>
        private static string LoadFamilyName(string saved, out bool unnamed)
        {
            unnamed = false;
            if (HouseName.Clean(saved, out string clean) == HouseNameCheck.Ok) return clean;
            string kept = (saved ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty).Trim();
            if (kept.Length > 0) return kept;
            unnamed = true;
            return Lineage.Names.Families[0];
        }

        private static BloodlineRecord SaveBloodline(Bloodline bloodline)
        {
            var record = new BloodlineRecord
            {
                familyName = bloodline.FamilyName,
                namePending = bloodline.AwaitsName,
                currentId = bloodline.Current.Id,
                rerollsUsed = bloodline.RerollsUsed,
                sagaEndedById = bloodline.SagaEndedById ?? -1,
                livingVersion = LivingVersion,
                year = bloodline.Year,
                suitorCalls = bloodline.SuitorCallsUsed,
                suitorHouse = bloodline.SuitorHouse ?? string.Empty,
            };
            foreach (var heir in bloodline.All) record.heirs.Add(SaveHeir(heir));
            foreach (var child in bloodline.PendingOffer) record.offer.Add(SaveHeir(child));
            foreach (var line in bloodline.History)
            {
                record.chronicle.Add(new ChronicleRecord { kind = line.Kind.ToString(), year = line.Year, person = line.PersonId, other = line.OtherId, text = line.Text });
            }

            return record;
        }

        private static void LoadGear(GearRecord record, GearLocker locker)
        {
            var stash = new List<GearItem>();
            foreach (var entry in Items(record.stash))
            {
                if (entry == null || !GearCatalog.TryGet(entry.baseId, out var info) || !TryParse(entry.rarity, out GearRarity rarity)) continue;
                stash.Add(Load(entry, info, rarity));
            }

            locker.Restore(stash, Items(record.equipped), record.shards, record.pullsSinceEpic, record.pullsSinceLegendary, record.totalPulls);
            foreach (var body in Items(record.bodies))
            {
                if (body == null) continue;
                var held = new List<GearItem>();
                foreach (var entry in Items(body.items))
                {
                    if (entry == null || !GearCatalog.TryGet(entry.baseId, out var info) || !TryParse(entry.rarity, out GearRarity rarity)) continue;
                    held.Add(Load(entry, info, rarity));
                }

                locker.RestoreBody(body.heirId, body.floor, held);
            }
        }

        /// <summary>One item as the save writes it: base, rarity, level and wear.</summary>
        internal static GearItemRecord SaveItem(GearItem item) =>
            new GearItemRecord { baseId = item.Base.Id, rarity = item.Rarity.ToString(), level = item.Level, worn = item.MissingDurability, shiny = item.IsShiny };

        /// <summary>The item a record names, or null for a base or rarity this build does not know.</summary>
        internal static GearItem LoadItem(GearItemRecord entry)
        {
            if (entry == null || !GearCatalog.TryGet(entry.baseId, out var info) || !TryParse(entry.rarity, out GearRarity rarity)) return null;
            return Load(entry, info, rarity);
        }

        private static GearItem Load(GearItemRecord entry, GearBaseInfo info, GearRarity rarity)
        {
            var item = new GearItem(info, rarity, Math.Max(0, Math.Min(GearTuning.MaxLevel, entry.level)), entry.shiny);
            item.SetDurability(item.MaxDurability - Math.Max(0, entry.worn));
            return item;
        }

        private static GearRecord SaveGear(GearLocker locker)
        {
            var record = new GearRecord
            {
                shards = locker.Shards,
                pullsSinceEpic = locker.Pity.SinceEpic,
                pullsSinceLegendary = locker.Pity.SinceLegendary,
                totalPulls = locker.Pity.TotalPulls,
            };
            foreach (var item in locker.Stash)
            {
                record.stash.Add(new GearItemRecord { baseId = item.Base.Id, rarity = item.Rarity.ToString(), level = item.Level, worn = item.MissingDurability, shiny = item.IsShiny });
            }

            foreach (var item in locker.Loadout) record.equipped.Add(item.Key);
            foreach (var body in locker.Bodies)
            {
                var bodyRecord = new GearBodyRecord { heirId = body.HeirId, floor = body.Floor };
                foreach (var item in body.Items) bodyRecord.items.Add(new GearItemRecord { baseId = item.Base.Id, rarity = item.Rarity.ToString(), level = item.Level, worn = item.MissingDurability, shiny = item.IsShiny });
                record.bodies.Add(bodyRecord);
            }

            return record;
        }

        private static void LoadCodex(CodexRecord record, Codex codex)
        {
            foreach (var id in Items(record.enemies))
            {
                if (!string.IsNullOrEmpty(id)) codex.Meet(id);
            }

            foreach (var pattern in Parse<PatternId>(record.patterns)) codex.See(pattern);
            foreach (var pattern in Parse<PatternId>(record.taughtPatterns)) codex.Teach(pattern);
            foreach (var pattern in Parse<PatternId>(record.perfectedPatterns)) codex.Perfect(pattern);
            foreach (var minigame in Parse<MinigameId>(record.minigames)) codex.See(minigame);
            foreach (var minigame in Parse<MinigameId>(record.perfectedMinigames)) codex.Perfect(minigame);
            foreach (var sighting in Items(record.genes))
            {
                if (sighting != null && TryParse(sighting.id, out GeneId gene)) codex.See(gene, sighting.heirId);
            }

            foreach (var sighting in Items(record.combos))
            {
                if (sighting != null && TryParse(sighting.id, out GeneComboId combo)) codex.See(combo, sighting.heirId);
            }

            foreach (var id in Items(record.elites))
            {
                if (!string.IsNullOrEmpty(id)) codex.MeetElite(id);
            }

            foreach (var heirloom in Parse<HeirloomId>(record.heirlooms)) codex.Find(heirloom);
            foreach (var id in Items(record.lessons))
            {
                if (!string.IsNullOrEmpty(id)) codex.Learn(id);
            }

            foreach (var id in Items(record.lessonsAgain))
            {
                if (!string.IsNullOrEmpty(id)) codex.MarkShowAgain(id);
            }

            foreach (var pattern in Parse<PatternId>(record.patternsAgain)) codex.MarkShowAgain(pattern);

            foreach (var meeting in Items(record.meetings))
            {
                if (meeting != null) codex.AddMeetings(meeting.id, meeting.count);
            }
            foreach (var key in Items(record.gear)) codex.FindGear(key);
            foreach (var page in Items(record.pages)) codex.Read(page);
            codex.PagesPredateTracking = !record.pagesKept;
            foreach (var tip in Items(record.tips))
            {
                if (tip != null && !codex.HasLearned(tip.id)) codex.Tip(tip.id, tip.count);
            }
        }

        private static CodexRecord SaveCodex(Codex codex) =>
            new CodexRecord
            {
                enemies = Sorted(codex.Enemies),
                patterns = Names(Sorted(codex.Patterns)),
                taughtPatterns = Names(Sorted(codex.TaughtPatterns)),
                perfectedPatterns = Names(Sorted(codex.PerfectedPatterns)),
                minigames = Names(Sorted(codex.Minigames)),
                perfectedMinigames = Names(Sorted(codex.PerfectedMinigames)),
                genes = Sightings(Sorted(codex.Genes), gene => codex.FirstSeenBy(gene)),
                combos = Sightings(Sorted(codex.Combos), combo => codex.FirstSeenBy(combo)),
                elites = Sorted(codex.Elites),
                heirlooms = Names(Sorted(codex.Heirlooms)),
                lessons = Sorted(codex.Lessons),
                lessonsAgain = Sorted(codex.LessonsToShowAgain),
                patternsAgain = Names(Sorted(codex.PatternsToShowAgain)),
                meetings = Sorted(codex.AllMeetings.Keys).Select(k => new CountRecord { id = k, count = codex.Meetings(k) }).ToList(),
                gear = Sorted(codex.FoundGear),
                pages = Sorted(codex.ReadPages),
                pagesKept = !codex.PagesPredateTracking,
                tips = Sorted(codex.Tips.Keys).Select(k => new CountRecord { id = k, count = codex.TipsShown(k) }).ToList(),
            };

        private static List<SightingRecord> Sightings<T>(IEnumerable<T> entries, Func<T, int?> firstSeenBy)
        {
            var records = new List<SightingRecord>();
            foreach (var entry in entries)
            {
                records.Add(new SightingRecord { id = entry.ToString(), heirId = firstSeenBy(entry) ?? Codex.NoHeir });
            }

            return records;
        }

        private static void LoadStats(StatsRecord record, LifetimeStats stats)
        {
            stats.Runs = Math.Max(0, record.runs);
            stats.Escapes = Math.Max(0, record.escapes);
            stats.Falls = Math.Max(0, record.falls);
            stats.Kills = Math.Max(0, record.kills);
            stats.Perfects = Math.Max(0, record.perfects);
            stats.Parries = Math.Max(0, record.parries);
            stats.Dodges = Math.Max(0, record.dodges);
            stats.Counters = Math.Max(0, record.counters);
            stats.LongestPerfectStreak = Math.Max(0, record.longestPerfectStreak);
            stats.BestScore = Math.Max(0, record.bestScore);
            stats.DeepestFloor = Math.Max(0, record.deepestFloor);
            stats.GoldBanked = Math.Max(0, record.goldBanked);
            stats.BossKills = Math.Max(0, record.bossKills);
            stats.GauntletBestKills = Math.Max(0, record.gauntletBestKills);
            stats.BossRushBestScore = Math.Max(0, record.bossRushBestScore);
            foreach (var boss in Parse<BossId>(record.bossesBeaten)) stats.MarkBeaten(boss);
            foreach (var heroClass in Parse<HeroClassId>(record.classesRun)) stats.MarkClassRun(heroClass);
        }

        private static StatsRecord SaveStats(LifetimeStats stats) =>
            new StatsRecord
            {
                runs = stats.Runs,
                escapes = stats.Escapes,
                falls = stats.Falls,
                kills = stats.Kills,
                perfects = stats.Perfects,
                parries = stats.Parries,
                dodges = stats.Dodges,
                counters = stats.Counters,
                longestPerfectStreak = stats.LongestPerfectStreak,
                bestScore = stats.BestScore,
                deepestFloor = stats.DeepestFloor,
                goldBanked = stats.GoldBanked,
                bossKills = stats.BossKills,
                gauntletBestKills = stats.GauntletBestKills,
                bossRushBestScore = stats.BossRushBestScore,
                bossesBeaten = Names(Sorted(stats.BossesBeaten)),
                classesRun = Names(Sorted(stats.ClassesRun)),
            };

        private static bool TryParse<T>(string text, out T value) where T : struct
        {
            value = default;
            return !string.IsNullOrEmpty(text) && Enum.TryParse(text, false, out value) && Enum.IsDefined(typeof(T), value);
        }

        private static List<T> Parse<T>(IEnumerable<string> names) where T : struct
        {
            var values = new List<T>();
            foreach (var name in Items(names))
            {
                if (TryParse(name, out T value) && !values.Contains(value)) values.Add(value);
            }

            return values;
        }

        private static List<string> Names<T>(IEnumerable<T> values)
        {
            var names = new List<string>();
            foreach (var value in values) names.Add(value.ToString());
            return names;
        }

        private static List<T> Sorted<T>(IEnumerable<T> values)
        {
            var list = new List<T>(values);
            list.Sort();
            return list;
        }

        private static IEnumerable<T> Items<T>(IEnumerable<T> items) => items ?? Array.Empty<T>();
    }
}
