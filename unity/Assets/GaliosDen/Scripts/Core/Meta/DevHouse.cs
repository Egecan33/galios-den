using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>Which developer house a launch builds: <c>?dev=1</c> everything open, <c>?dev=2</c> half-built.</summary>
    public enum DevPreset
    {
        Maxed = 1,
        Half = 2,
    }

    /// <summary>
    /// Developer mode's house (<c>?dev=1</c>, unity/README.md): a seeded, old
    /// family with everything open, kept in a save slot of its own so the
    /// player's house is never read or written. Every class bought and an
    /// adult of each ready to go down at full might; the Manor at its top;
    /// every boss beaten (the secret one too), so every mode, curse, pack,
    /// heirloom, Pact condition and the full Blight are open; every feat
    /// earned; the Codex filled to its last fact; every lesson learned; the
    /// best gear of every kind; House Rank at its top and the whole wardrobe.
    /// The purse is bottomless (<see cref="Progression.BottomlessPurse"/>).
    /// </summary>
    public static class DevHouse
    {
        /// <summary>The seed of the developer house when the launch names none.</summary>
        public const ulong DefaultSeed = 1337;

        /// <summary>Descents of its history at least, and generations it reaches at least, before the last great one.</summary>
        public const int MinDescents = 12;

        public const int MinGenerations = 4;

        private const int MaxDescents = 30;

        /// <summary>Years at home after each descent of the history, on top of the descent's own.</summary>
        private const int QuietYears = 4;

        /// <summary>A bottomless gold count for the den's other currencies (Sigils, shards).</summary>
        public const int Plenty = 99999;

        // ---------- The half-built house (?dev=2) ----------

        /// <summary>Classes the half-built house has open (the first ones of the Barracks).</summary>
        public const int HalfClasses = 3;

        /// <summary>Descents of the half-built house's history at least, and generations it reaches at least.</summary>
        public const int HalfMinDescents = 3;

        public const int HalfMinGenerations = 3;

        /// <summary>The deepest floor of the half-built house's history: the Bone Colossus (floor 9) is its wall.</summary>
        public const int HalfDeepest = 8;

        /// <summary>The bosses the half-built house has beaten: the first two of the rotation.</summary>
        public static readonly IReadOnlyList<BossId> HalfBosses = new[] { BossId.Galio, BossId.Hexmother };

        /// <summary>The half-built house's purse: finite, so buying still matters.</summary>
        public const int HalfPurse = 1500;

        public static Progression Build(ulong seed = DefaultSeed, string language = null) => Build(seed, language, DevPreset.Maxed);

        public static Progression Build(ulong seed, string language, DevPreset preset)
        {
            if (preset == DevPreset.Half) return BuildHalf(seed, language);
            var family = Progression.NewGame(new SeededRandom(seed), language);
            var random = new SeededRandom(seed * 7919UL + 17);
            family.BottomlessPurse = true;
            family.RenameHouse(family.SuggestHouseName(random));

            // Every class bought before the history, so the children are born into all of them; the Manor as far as it goes.
            foreach (var info in HeroClassCatalog.All) family.TryUnlock(info.Id);
            BuildAll(family);

            WriteHistory(family, random, History.Maxed);
            GreatEscape(family);
            BuildAll(family);
            OpenEverything(family, random);
            ReadyEveryClass(family, random);
            foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, boon.MaxSteps);
            return family;
        }

        /// <summary>
        /// The half-built house (<c>?dev=2</c>): the depth tests' half-built house
        /// (<see cref="DepthReport.Half"/>) as a family. The Manor of
        /// <see cref="DepthReport.HalfRaisedManor"/>, <see cref="SimFamilies.MidGear"/> worn,
        /// <see cref="DepthReport.HalfLegacy"/> bought, <see cref="HalfClasses"/> classes open,
        /// three generations or more with weddings of both kinds and a teacher pair, the first two
        /// bosses beaten (their heirlooms come with them), the Codex filled with what the first
        /// floors hold, their lessons learned, and a finite purse of <see cref="HalfPurse"/>.
        /// </summary>
        private static Progression BuildHalf(ulong seed, string language)
        {
            var family = Progression.NewGame(new SeededRandom(seed), language);
            var random = new SeededRandom(seed * 7919UL + 17);
            family.BottomlessPurse = true;
            family.RenameHouse(family.SuggestHouseName(random));

            foreach (var info in HeroClassCatalog.All)
            {
                if (OpenClasses(family) >= HalfClasses) break;
                if (!family.Manor.IsUnlocked(info.Id)) family.TryUnlock(info.Id);
            }

            WriteHistory(family, random, History.Half);
            HalfEscape(family);

            // The Manor at the half-built house's levels (built straight, as the depth tests' house is).
            var half = DepthReport.HalfRaisedManor();
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                while (family.Manor.Level(info.Id) < half.Level(info.Id)) family.Manor.Build(info.Id);
            }

            var legacy = DepthReport.HalfLegacy();
            foreach (var boon in LegacyCatalog.All) family.Legacy.Restore(boon.Id, legacy.Steps(boon.Id));
            foreach (var item in SimFamilies.MidGear()) family.Receive(item);
            family.EquipBest();
            LearnWhatWasMet(family);

            family.Bloodline.HoneEveryAdult();
            bool Sound(Heir p) => family.Might(p) == FamilyTuning.MightCap && HeirChoice.Flaws(p) == 0;
            int clean = family.Candidates.Count(Sound);
            for (int i = 0; clean < SoundHeirs; i++, clean++)
            {
                family.Bloodline.SummonPlainCadet(i % 2 == 0 ? HeroClassId.Knight : HeroClassId.Duelist, random, family.Names);
            }

            family.Bloodline.HoneEveryAdult();
            RankTheSoundFirst(family, random);
            if (family.NeedsHeir) family.SendDown(HeirChoice.Strongest(family));
            family.BottomlessPurse = false;
            family.SetWalletForDevHouse(HalfPurse);
            foreach (var scene in Scenes.All)
            {
                if (Scenes.Happened(family, scene)) family.MarkSeen(scene);
            }

            return family;
        }

        private static int OpenClasses(Progression family) => HeroClassCatalog.All.Count(c => family.Manor.IsUnlocked(c.Id));

        /// <summary>The enemies of the half-built house's floors (the biome pools down to <see cref="HalfDeepest"/>).</summary>
        private static IEnumerable<EnemyMoveSet> HalfPools()
        {
            for (int floor = 1; floor <= HalfDeepest; floor++)
            {
                foreach (var set in BiomeCatalog.PoolFor(floor)) yield return set;
            }
        }

        /// <summary>The half-built house's best descent: past the first two bosses, home from floor <see cref="HalfDeepest"/>.</summary>
        private static void HalfEscape(Progression family)
        {
            if (family.NeedsHeir) FamilyBot.SendStrongest(family);
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = HalfDeepest, GoldCarried = 600 };
            var stats = report.Stats;
            foreach (var boss in HalfBosses)
            {
                stats.BossesDefeated.Add(boss);
                stats.EnemiesMet.Add(BossCatalog.Get(boss).EnemyId);
                stats.EnemiesDefeated.Add(BossCatalog.Get(boss).EnemyId);
            }

            foreach (var set in HalfPools())
            {
                stats.EnemiesMet.Add(set.EnemyId);
                stats.EnemiesDefeated.Add(set.EnemyId);
                foreach (var move in set.Moves) stats.PatternsMet.Add(move);
            }

            stats.FloorsCleared = report.Floor;
            family.Record(report);

            // The Codex holds what those floors hold, met often enough to know it well; the deeper pages stay closed.
            var codex = family.Codex;
            foreach (var id in stats.EnemiesMet)
            {
                var enemy = EnemyCatalog.Find(id);
                if (enemy == null) continue;
                codex.Meet(id);
                string key = CodexKnowledge.EnemyKey(id);
                int needed = CodexKnowledge.Needed(enemy);
                if (codex.Meetings(key) < needed) codex.AddMeetings(key, needed - codex.Meetings(key));
            }

            foreach (var move in stats.PatternsMet) codex.See(move);
        }

        /// <summary>The lessons of what the half-built house has met: the basics, the family, its gear, the moves and bosses it fought.</summary>
        private static void LearnWhatWasMet(Progression family)
        {
            var codex = family.Codex;
            foreach (var lesson in LessonCatalog.All)
            {
                if (lesson.Kind == LessonKind.Basics || lesson.Kind == LessonKind.Family) codex.Learn(lesson.Id);
            }

            foreach (var gear in new[] { GearLesson.FirstDrop, GearLesson.Equipping, GearLesson.Durability }) codex.Learn(LessonCatalog.For(gear).Id);
            foreach (var set in HalfPools())
            {
                foreach (var move in set.Moves) codex.Learn(LessonCatalog.For(move).Id);
            }

            foreach (var boss in HalfBosses)
            {
                var lesson = LessonCatalog.For(boss);
                if (lesson != null) codex.Learn(lesson.Id);
            }

            family.TutorialDone = true;
            family.FindPagesForDevHouse(all: false);
            codex.PagesPredateTracking = true;
        }

        /// <summary>
        /// What is still closed in <paramref name="family"/>, one line each;
        /// empty for a developer house (its guard tests read this).
        /// </summary>
        public static IReadOnlyList<string> Closed(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var closed = new List<string>();
            foreach (var info in ManorCatalog.All)
            {
                if (!family.Manor.IsMaxed(info.Id)) closed.Add("manor " + info.Id + " at " + family.Manor.Level(info.Id) + "/" + family.Manor.MaxLevel(info.Id));
            }

            foreach (var page in Story.LedgerPages.All)
            {
                if (!family.Story.HasPage(page.Number)) closed.Add("ledger page " + page.Number + " not found");
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (!family.Manor.IsUnlocked(info.Id)) closed.Add("class " + info.Id + " not bought");
                if (!family.Candidates.Any(p => p.Class == info.Id && family.Might(p) == FamilyTuning.MightCap)) closed.Add("class " + info.Id + " has no adult at full might");
            }

            foreach (GameModeId mode in Enum.GetValues(typeof(GameModeId)))
            {
                if (!family.IsModeUnlocked(mode)) closed.Add("mode " + mode);
            }

            if (!family.Curses.Unlocked) closed.Add("curses");
            if (!family.PactOpen) closed.Add("pact");
            if (family.MaxBlight != PactCatalog.MaxBlight) closed.Add("blight " + family.MaxBlight + "/" + PactCatalog.MaxBlight);
            foreach (var boss in BossCatalog.All)
            {
                if (!family.Stats.HasBeaten(boss.Id)) closed.Add("boss " + boss.Id + " not beaten");
            }

            foreach (var pack in PackCatalog.All)
            {
                if (family.CheckPack(pack.Id) == PackCheck.Locked) closed.Add("pack " + pack.Id);
            }

            foreach (var feat in FeatCatalog.All)
            {
                if (!family.Feats.Has(feat.Id)) closed.Add("feat " + feat.Id);
            }

            foreach (var heirloom in HeirloomCatalog.All)
            {
                if (!family.Heirlooms.Has(heirloom.Id)) closed.Add("heirloom " + heirloom.Id);
            }

            var codex = family.Codex;
            foreach (var enemy in Enemies())
            {
                if (CodexKnowledge.Tier(codex.Meetings(CodexKnowledge.EnemyKey(enemy.Id)), CodexKnowledge.Needed(enemy)) < CodexKnowledge.MaxTier) closed.Add("codex enemy " + enemy.Id);
            }

            foreach (var lesson in LessonCatalog.All.Concat(LessonCatalog.Secrets))
            {
                if (!family.HasLearned(lesson)) closed.Add("lesson " + lesson.Id);
            }

            foreach (var pattern in PatternCatalog.All)
            {
                if (!codex.HasPerfected(pattern.Id)) closed.Add("pattern " + pattern.Id);
            }

            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId)))
            {
                if (!codex.HasPerfected(room)) closed.Add("room " + room);
            }

            foreach (var gene in GeneCatalog.All)
            {
                if (!codex.HasSeen(gene.Id)) closed.Add("gene " + gene.Id);
            }

            foreach (var combo in GeneComboCatalog.All)
            {
                if (!codex.HasSeen(combo.Id)) closed.Add("combo " + combo.Id);
            }

            foreach (var denEvent in DenEventCatalog.All)
            {
                if (codex.Meetings(DenEventCatalog.Key(denEvent.Id)) == 0) closed.Add("event " + denEvent.Id);
                for (int i = 0; i < denEvent.Choices.Count; i++)
                {
                    if (codex.Meetings(DenEventCatalog.Key(denEvent.Id, i)) == 0) closed.Add("event " + denEvent.Id + " choice " + i);
                }
            }

            foreach (var item in EveryGearKey())
            {
                if (!codex.HasFound(item)) closed.Add("gear " + item.Key);
            }

            foreach (var boon in LegacyCatalog.All)
            {
                if (!family.Legacy.IsMaxed(boon.Id)) closed.Add("legacy " + boon.Id + " at " + family.Legacy.Steps(boon.Id) + "/" + boon.MaxSteps);
            }

            if (family.Live.Rank < RankCurve.MaxRank) closed.Add("rank " + family.Live.Rank);
            foreach (var look in CosmeticCatalog.All)
            {
                if (!family.Live.Wardrobe.Owns(look.Id)) closed.Add("look " + look.Id);
            }

            if (family.NeedsHeir) closed.Add("no heir chosen");
            if (family.AwaitsHouseName) closed.Add("house unnamed");
            return closed;
        }

        // ---------- The steps ----------

        /// <summary>Every Manor level the bosses beaten allow (the purse pays).</summary>
        private static void BuildAll(Progression family)
        {
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id == BuildingId.Barracks) continue;
                while (family.TryBuild(info.Id))
                {
                }
            }
        }

        /// <summary>
        /// The house's past: heirs go down one after another, most fall and
        /// some come home, matches are made and years pass, until the tree is
        /// several generations deep with its dead, spouses and children. On the
        /// way it shows every family choice once (unity/DESIGN.md, "Family
        /// choices"): matches of both kinds, a teacher pair that finished and
        /// one cut short, a score to settle and a child raised by the house.
        /// </summary>
        private static void WriteHistory(Progression family, IRandom years, History history)
        {
            var killers = history.Killers();
            var bloodline = family.Bloodline;
            // The half-built house shows one finished teacher pair and no more: the other scenes count as done from the start.
            bool finishedPair = false, cutPair = !history.AllScenes, orphaned = !history.AllScenes;
            bool houseWed = history.AllScenes, outsiderWed = history.AllScenes;
            Heir cutTeacher = null;
            for (int i = 0; i < MaxDescents; i++)
            {
                if (i >= history.MinDescents && bloodline.Generations >= history.MinGenerations && finishedPair && cutPair && orphaned && houseWed && outsiderWed) break;
                bool fell = i % 3 != 2;
                if (family.NeedsHeir) SendNext(family, fell, ref cutTeacher, ref orphaned);
                var sent = bloodline.Current;

                // About every third descent an unwed adult weds the house's cousin; the bot never picks one.
                // The half-built house arranges one match of each kind and leaves the rest to its people, so it stays small.
                if (history.AllScenes)
                {
                    if (i % 3 == 0) WedTheHouse(family);
                    FamilyBot.ArrangeMatches(family);
                }
                else if (!houseWed) houseWed = Wed(family, MatchKind.House);
                else if (!outsiderWed) outsiderWed = Wed(family, MatchKind.Outsider);

                int floor = 2 + (i * 5) % (history.Deepest - 1);
                var report = new RunReport
                {
                    Mode = GameModeId.Bloodline,
                    Outcome = fell ? RunOutcome.Fallen : RunOutcome.Escaped,
                    Floor = floor,
                    GoldCarried = 150 + 35 * i,
                    KillerName = fell ? killers[(i * 7) % killers.Count].Name : null,
                };
                report.Stats.FloorsCleared = floor - 1;
                family.Record(report);

                // An heir who came home takes a pupil: the first pair finishes, the second is cut short when the teacher falls next.
                if (!fell && sent != null && sent.IsAlive)
                {
                    if (!finishedPair) finishedPair = TeachAndFinish(family, sent, years);
                    else if (!cutPair && TakePupil(family, sent) != null)
                    {
                        cutTeacher = sent;
                        cutPair = true;
                    }
                }

                // Some quiet years at home between two descents, so the tree grows deep in a few of them.
                bloodline.PassYears(years, family.Names, null, history.QuietYears);
            }
        }

        /// <summary>
        /// Who goes down next: the teacher of the pair to be cut short when this descent falls; else, once, a
        /// wed parent of a young child whose spouse dies in the same years (the child is raised by the house);
        /// else the strongest.
        /// </summary>
        private static void SendNext(Progression family, bool fell, ref Heir cutTeacher, ref bool orphaned)
        {
            var bloodline = family.Bloodline;
            if (cutTeacher != null && !cutTeacher.IsAlive) cutTeacher = null;
            if (fell && cutTeacher != null && family.CheckSend(cutTeacher) == SendCheck.Ok)
            {
                family.SendDown(cutTeacher);
                cutTeacher = null;
                return;
            }

            if (fell && !orphaned && cutTeacher == null)
            {
                foreach (var parent in bloodline.Living)
                {
                    if (family.CheckSend(parent) != SendCheck.Ok || !parent.IsWed) continue;
                    var spouse = bloodline.SpouseOf(parent);
                    if (spouse == null || !spouse.IsAlive) continue;
                    bool young = false;
                    foreach (var child in bloodline.ChildrenOf(parent))
                    {
                        if (child.IsAlive && child.IsBlood && bloodline.AgeOf(child) < FamilyTuning.ComingOfAge - QuietYears * 2) young = true;
                    }

                    if (!young) continue;
                    family.SendDown(parent);
                    spouse.Lifespan = Math.Max(1, bloodline.AgeOf(spouse) + 1);
                    orphaned = true;
                    return;
                }
            }

            FamilyBot.SendStrongest(family);
        }

        /// <summary>The first unwed adult of the blood weds the house's own suitor, the last one offered.</summary>
        private static void WedTheHouse(Progression family) => Wed(family, MatchKind.House);

        /// <summary>The first unwed adult of the blood weds a suitor of <paramref name="kind"/>, the last one offered.</summary>
        private static bool Wed(Progression family, MatchKind kind)
        {
            foreach (var person in family.Bloodline.Unwed())
            {
                var suitors = family.Suitors(person);
                for (int index = suitors.Count - 1; index >= 0; index--)
                {
                    if (suitors[index].Match != kind) continue;
                    if (family.CheckMatch(person, index) == MatchCheck.Ok && family.ArrangeMatch(person, index) != null) return true;
                }
            }

            return false;
        }

        /// <summary>Starts lessons between <paramref name="teacher"/> and the youngest who may learn; null when nobody can.</summary>
        private static Heir TakePupil(Progression family, Heir teacher)
        {
            Heir pupil = null;
            foreach (var person in family.Bloodline.Living)
            {
                if (person == teacher || family.CheckTeach(teacher, person) != TeachCheck.Ok) continue;
                if (pupil == null || person.BirthYear > pupil.BirthYear) pupil = person;
            }

            return pupil != null && family.Teach(teacher, pupil) ? pupil : null;
        }

        /// <summary>A pair that runs its whole course: the years pass at home until the pupil has learned the technique.</summary>
        private static bool TeachAndFinish(Progression family, Heir teacher, IRandom years)
        {
            var pupil = TakePupil(family, teacher);
            if (pupil == null) return false;
            for (int step = 0; step < FamilyTuning.TrainingSteps + 2 && pupil.Training == TrainingState.Training; step++)
            {
                family.Bloodline.PassYears(years, family.Names, null, QuietYears);
            }

            return pupil.Training == TrainingState.Finished;
        }

        /// <summary>One last descent past every boss, the secret one too: opens the modes, the curses, the Pact, the packs and the heirlooms.</summary>
        private static void GreatEscape(Progression family)
        {
            if (family.NeedsHeir) FamilyBot.SendStrongest(family);
            // The secret boss wakes on the Galio floor past the last one.
            int deepest = BossCatalog.FinalBossFloor + Balance.BossFloorInterval;
            var report = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = deepest, GoldCarried = 5000 };
            var stats = report.Stats;
            foreach (var boss in BossCatalog.All)
            {
                stats.BossesDefeated.Add(boss.Id);
                stats.EnemiesMet.Add(boss.EnemyId);
                stats.EnemiesDefeated.Add(boss.EnemyId);
            }

            foreach (var enemy in EnemyCatalog.AllCommons)
            {
                stats.EnemiesMet.Add(enemy.Id);
                stats.EnemiesDefeated.Add(enemy.Id);
                stats.ElitesMet.Add(enemy.Id);
            }

            foreach (var pattern in PatternCatalog.All)
            {
                stats.PatternsMet.Add(pattern.Id);
                stats.PatternsPerfected.Add(pattern.Id);
            }

            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId)))
            {
                stats.MinigamesPlayed.Add(room);
                stats.MinigamesPerfected.Add(room);
            }

            stats.FloorsCleared = report.Floor;
            family.Record(report);
            if (family.NeedsHeir) FamilyBot.SendStrongest(family);
        }

        private static void OpenEverything(Progression family, IRandom random)
        {
            var codex = family.Codex;
            family.Curses.Unlock();
            foreach (var feat in FeatCatalog.All) family.Feats.Earn(feat.Id);
            foreach (var heirloom in HeirloomCatalog.All)
            {
                if (!family.Heirlooms.Has(heirloom.Id)) family.Heirlooms.Grant(heirloom.Id, family.Bloodline.Current.Id);
                codex.Find(heirloom.Id);
            }

            // The Codex to its last fact.
            foreach (var enemy in Enemies())
            {
                codex.Meet(enemy.Id);
                string key = CodexKnowledge.EnemyKey(enemy.Id);
                int needed = CodexKnowledge.Needed(enemy);
                if (codex.Meetings(key) < needed) codex.AddMeetings(key, needed - codex.Meetings(key));
            }

            foreach (var enemy in EnemyCatalog.AllCommons) codex.MeetElite(enemy.Id);
            foreach (var pattern in PatternCatalog.All)
            {
                codex.See(pattern.Id);
                codex.Teach(pattern.Id);
                codex.Perfect(pattern.Id);
            }

            foreach (MinigameId room in Enum.GetValues(typeof(MinigameId)))
            {
                codex.See(room);
                codex.Perfect(room);
            }

            foreach (var gene in GeneCatalog.All) codex.See(gene.Id);
            foreach (var combo in GeneComboCatalog.All) codex.See(combo.Id);
            foreach (var denEvent in DenEventCatalog.All)
            {
                if (codex.Meetings(DenEventCatalog.Key(denEvent.Id)) == 0) codex.AddMeetings(DenEventCatalog.Key(denEvent.Id), 1);
                for (int i = 0; i < denEvent.Choices.Count; i++)
                {
                    if (codex.Meetings(DenEventCatalog.Key(denEvent.Id, i)) == 0) codex.AddMeetings(DenEventCatalog.Key(denEvent.Id, i), 1);
                }
            }

            foreach (var item in EveryGearKey()) codex.FindGear(item);

            // Every lesson learned, so no card or tip chip stands in the way (the Tips switch still works).
            foreach (var lesson in LessonCatalog.All.Concat(LessonCatalog.Secrets)) codex.Learn(lesson.Id);
            family.TutorialDone = true;
            family.CreditsSeen = true;
            foreach (var scene in Scenes.All)
            {
                if (Scenes.Happened(family, scene)) family.MarkSeen(scene);
            }

            // Pages known before the read marks: the Codex marks them read on first open instead of a NEW on every one.
            codex.PagesPredateTracking = true;
            family.FindPagesForDevHouse(all: true);

            // The best of every piece of gear, at its top level and shining; the best of them worn; shards to spare.
            foreach (var info in GearCatalog.All) family.Receive(GearItem.Create(info.Id, GearRarity.Legendary, GearTuning.MaxLevel, shiny: true));
            family.Gear.AddShards(Plenty);
            family.EquipBest();

            // House Rank at its top, Sigils to spare, every look in the wardrobe.
            family.Live.Renown = Math.Max(family.Live.Renown, RankCurve.TotalFor(RankCurve.MaxRank));
            family.Live.Sigils = Plenty;
            foreach (var look in CosmeticCatalog.All) family.Live.Wardrobe.Add(look.Id);
        }

        /// <summary>An adult of every class ready to go down, everyone of age at the top of their might.</summary>
        private static void ReadyEveryClass(Progression family, IRandom random)
        {
            // Honed, an adult reaches full might; one just come of age may still fall short, so a class with
            // nobody at full might gets a cousin of age (which adults the history left depends on the seed and the names).
            family.Bloodline.HoneEveryAdult();
            bool Full(Heir p) => family.Might(p) == FamilyTuning.MightCap;
            foreach (var info in HeroClassCatalog.All)
            {
                if (!family.Candidates.Any(p => p.Class == info.Id && Full(p))) family.Bloodline.SummonDevCadet(info.Id, random, family.Names);
            }

            // The house opens on a sound heir, and the next pick after a fall is sound too: at least two adults
            // at full might without burdens or quirks (gene-free cousins when the history left fewer). The
            // flawed stay in the family for variety, but the picker ranks them after (RankTheSoundFirst).
            family.Bloodline.HoneEveryAdult();
            int clean = family.Candidates.Count(p => Full(p) && HeirChoice.Flaws(p) == 0);
            for (int i = 0; clean < SoundHeirs; i++, clean++)
            {
                family.Bloodline.SummonPlainCadet(i % 2 == 0 ? HeroClassId.Knight : HeroClassId.Duelist, random, family.Names);
            }

            family.Bloodline.HoneEveryAdult();
            RankTheSoundFirst(family, random);
            family.SendDown(HeirChoice.Strongest(family));
        }

        /// <summary>
        /// The picker's first is the highest Power, and a quirk can carry someone past the plain cousins:
        /// then children with two strong gifts are raised, until the strongest are sound.
        /// </summary>
        private static void RankTheSoundFirst(Progression family, IRandom random)
        {
            for (int i = 0; i < SoundHeirs; i++)
            {
                var strongest = HeirChoice.Sorted(family, family.Candidates.ToList(), CandidateSort.Power, true).Take(SoundHeirs);
                if (strongest.All(p => HeirChoice.Flaws(p) == 0 && family.Might(p) == FamilyTuning.MightCap)) return;
                family.Bloodline.SummonGiftedChild(i % 2 == 0 ? HeroClassId.Knight : HeroClassId.Duelist, random, family.Names, GeneId.ThickSkull, GeneId.Stonehide);
                family.Bloodline.HoneEveryAdult();
            }
        }

        /// <summary>How many adults without burdens or quirks the developer house keeps ready at full might.</summary>
        public const int SoundHeirs = 2;

        /// <summary>How a developer house's past is written: how long, how deep, and which family scenes it must show.</summary>
        private sealed class History
        {
            public int MinDescents;
            public int MinGenerations;

            /// <summary>The deepest floor a descent of the history reaches.</summary>
            public int Deepest;

            /// <summary>Every family scene (both teacher pairs, a score to settle, a child raised by the house), not just one finished pair.</summary>
            public bool AllScenes;

            /// <summary>Years at home after each descent, on top of the descent's own.</summary>
            public int QuietYears;

            public static readonly History Maxed = new History { MinDescents = DevHouse.MinDescents, MinGenerations = DevHouse.MinGenerations, Deepest = 13, AllScenes = true, QuietYears = DevHouse.QuietYears };

            public static readonly History Half = new History { MinDescents = HalfMinDescents, MinGenerations = HalfMinGenerations, Deepest = HalfDeepest, AllScenes = false, QuietYears = 1 };

            /// <summary>Who the fallen fell to: any common, or for a shallow history the commons of its own floors.</summary>
            public IReadOnlyList<EnemyDefinition> Killers()
            {
                if (AllScenes) return EnemyCatalog.AllCommons;
                var ids = new HashSet<string>(HalfPools().Select(s => s.EnemyId));
                var killers = EnemyCatalog.AllCommons.Where(e => ids.Contains(e.Id)).ToList();
                return killers.Count > 0 ? killers : EnemyCatalog.AllCommons;
            }
        }

        // ---------- Catalogs ----------

        private static IEnumerable<EnemyDefinition> Enemies()
        {
            // The bestiary's own list (the Codex's Creatures and Bosses shelves): every common, the Servant and the Monk, every boss.
            var seen = new HashSet<string>();
            foreach (var enemy in EnemyCatalog.All().Concat(EnemyCatalog.NewCommons))
            {
                if (seen.Add(enemy.Id)) yield return enemy;
            }
        }

        private static IEnumerable<GearItem> EveryGearKey()
        {
            foreach (var info in GearCatalog.All)
            {
                foreach (GearRarity rarity in Enum.GetValues(typeof(GearRarity)))
                {
                    yield return GearItem.Create(info.Id, rarity);
                    yield return GearItem.Create(info.Id, rarity, shiny: true);
                }
            }
        }
    }
}
