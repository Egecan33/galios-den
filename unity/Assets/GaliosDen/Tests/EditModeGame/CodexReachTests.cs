using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.EditTests
{
    /// <summary>
    /// Every Codex page can be opened by a player in normal play. The pages
    /// are read from the Codex itself (the dev house lists them all, the
    /// secret boss included); a page that is already open for a new family
    /// needs nothing more. Every other page must have a source in the game's
    /// own tables: an enemy in a spawn pool or on a boss floor, a biome with
    /// floors, a gene the breeding roll can draw, a combo of two such genes
    /// that may share a body, an heirloom or pact condition behind a boss
    /// that can be met, an event that can be dealt, a feat whose rule the
    /// tables can meet, a lesson whose trigger exists, a scene that comes
    /// due when its boss falls, and a ledger page that a long-lived house finds.
    /// </summary>
    public sealed class CodexReachTests
    {
        /// <summary>Deep enough to pass every boss floor twice over; the run has no floor cap.</summary>
        private const int Floors = 60;

        private static HashSet<BossId> _bosses;
        private static HashSet<string> _enemies;
        private static HashSet<PatternId> _patterns;
        private static string _gameSource;

        [Test]
        public void Every_codex_page_can_be_opened_in_normal_play()
        {
            var fresh = new Progression();
            var open = new HashSet<string>();
            foreach (var section in CodexBook.Sections)
                foreach (var entry in section.Entries(fresh))
                    if (entry.Known) open.Add(entry.Key);

            var house = DevHouse.Build();
            var pages = new List<string>();
            foreach (var section in CodexBook.Sections)
                foreach (var entry in section.Entries(house))
                    pages.Add(entry.Key);

            Assert.That(pages.Count, Is.GreaterThan(400), "the dev house lists every page");
            var shut = new List<string>();
            foreach (var key in pages.Distinct())
            {
                if (open.Contains(key)) continue;
                if (!Reachable(key)) shut.Add(key);
            }

            Assert.That(shut, Is.Empty, "Codex pages no player can open: " + string.Join(", ", shut));
        }

        [Test]
        public void The_check_refuses_a_page_with_no_source()
        {
            Assert.That(Reachable("enemy:no-such-enemy"), Is.False);
            Assert.That(Reachable("lesson:basics:NoSuchLesson"), Is.False);
            Assert.That(Reachable("nosuch:page"), Is.False);
            Assert.That(Reachable("scene:NoSuchScene"), Is.False);
            Assert.That(Reachable("ledger:99"), Is.False);
            Assert.That(LedgerFound(Bosses.Where(b => b != BossId.Colossus)).Contains("ledger:07"), Is.False, "a page about a boss nobody can meet");
        }

        private static bool Reachable(string key)
        {
            int colon = key.IndexOf(':');
            if (colon < 0) return false;
            string kind = key.Substring(0, colon), id = key.Substring(colon + 1);
            switch (kind)
            {
                case "enemy": return Enemies.Contains(id);
                case "biome": return Enum.TryParse(id, out BiomeId biome) && Enumerable.Range(1, Floors).Any(f => BiomeCatalog.BiomeFor(f) == biome);
                case "gear": return GearCatalog.All.Any(g => g.Id == id);
                case "gene": return Enum.TryParse(id, out GeneId gene) && Rollable(gene);
                case "combo":
                    if (!Enum.TryParse(id, out GeneComboId comboId)) return false;
                    var combo = GeneComboCatalog.Get(comboId);
                    return LineageTuning.MaxGenes >= 2 && Rollable(combo.Genes.First) && Rollable(combo.Genes.Second) && GeneCatalog.Compatible(combo.Genes.First, combo.Genes.Second);
                case "heirloom": return Enum.TryParse(id, out HeirloomId heirloom) && Bosses.Contains(HeirloomCatalog.Get(heirloom).Source);
                case "event": return Enum.TryParse(id, out DenEventId ev) && Enumerable.Range(1, Floors).Any(f => DenEventCatalog.Get(ev).CanAppear(f, BossCatalog.IsBossFloor(f), true));
                case "curse": return Bosses.Contains(BossId.ShadeKnight);
                case "feat": return Enum.TryParse(id, out FeatId feat) && FeatReachable(feat);
                case "pact": return PactReachable(id);
                case "lesson": return LessonReachable(LessonCatalog.Get(id));
                case "scene": return Enum.TryParse(id, out SceneId scene) && SceneReachable(scene);
                case "ledger": return LedgerFound(Bosses).Contains(key);
                default: return false;
            }
        }

        /// <summary>The boss floors from 3 down, and Ultimate Galio when the First Keeper can fall first (<see cref="BossCatalog.WakesUltimate"/>).</summary>
        private static HashSet<BossId> Bosses
        {
            get
            {
                if (_bosses != null) return _bosses;
                _bosses = new HashSet<BossId>();
                for (int f = 1; f <= Floors; f++)
                    if (BossCatalog.IsBossFloor(f)) _bosses.Add(BossCatalog.BossFor(f));
                var keeper = new List<BossId> { BossId.FirstKeeper };
                if (_bosses.Contains(BossId.FirstKeeper) && Enumerable.Range(1, Floors).Any(f => BossCatalog.WakesUltimate(f, keeper)))
                    _bosses.Add(BossId.UltimateGalio);
                return _bosses;
            }
        }

        /// <summary>The biome pools (the Deep and the Gauntlet draw from all of them), the wanderers, the bosses, and the Classic roster when that mode exists.</summary>
        private static HashSet<string> Enemies
        {
            get
            {
                if (_enemies != null) return _enemies;
                _enemies = new HashSet<string>();
                for (int f = 1; f <= Floors; f++)
                    foreach (var set in BiomeCatalog.PoolFor(f)) _enemies.Add(set.EnemyId);
                _enemies.Add(EnemyCatalog.Monk.Id);
                _enemies.Add(EnemyCatalog.Servant.Id);
                foreach (var boss in Bosses) _enemies.Add(BossCatalog.Get(boss).EnemyId);
                if (ModeCatalog.All.Any(m => m.Id == GameModeId.Classic))
                    foreach (var common in EnemyCatalog.Commons) _enemies.Add(common.Id);
                return _enemies;
            }
        }

        /// <summary>Every move a reachable enemy can use: resident and wanderer move sets, every boss phase, the Classic moves.</summary>
        private static HashSet<PatternId> Patterns
        {
            get
            {
                if (_patterns != null) return _patterns;
                _patterns = new HashSet<PatternId>(BiomeCatalog.ClassicMoves);
                foreach (var set in BiomeCatalog.AllResidents) _patterns.UnionWith(set.Moves);
                foreach (var wanderer in new[] { EnemyCatalog.Monk.Id, EnemyCatalog.Servant.Id })
                    for (int f = 1; f <= Floors; f++) _patterns.UnionWith(BiomeCatalog.MovesFor(wanderer, f));
                foreach (var boss in Bosses)
                    for (int phase = 1; phase <= 4; phase++) _patterns.UnionWith(BossCatalog.Moves(boss, phase));
                return _patterns;
            }
        }

        private static bool Rollable(GeneId gene) =>
            GeneCatalog.Get(gene).Tickets > 0 && GeneCatalog.CanJoin(gene, Array.Empty<GeneId>(), true);

        private static bool ModeReachable(GameModeId id)
        {
            var mode = ModeCatalog.All.FirstOrDefault(m => m.Id == id);
            if (mode == null) return false;
            switch (mode.Unlock)
            {
                case ModeUnlock.Start:
                case ModeUnlock.FirstEscape: return true;
                case ModeUnlock.FirstBossBeaten: return Bosses.Count > 0;
                case ModeUnlock.ReachFloor: return mode.UnlockValue <= Floors;
                default: return false;
            }
        }

        private static bool FeatReachable(FeatId feat)
        {
            switch (feat)
            {
                case FeatId.BeatGalio: return Bosses.Contains(BossId.Galio);
                case FeatId.BeatHexmother: return Bosses.Contains(BossId.Hexmother);
                case FeatId.BeatColossus: return Bosses.Contains(BossId.Colossus);
                case FeatId.BeatShadeKnight: return Bosses.Contains(BossId.ShadeKnight);
                case FeatId.BeatFirstKeeper: return Bosses.Contains(BossId.FirstKeeper);
                case FeatId.BeatUltimateGalio: return Bosses.Contains(BossId.UltimateGalio);
                case FeatId.BeatMonk: return Enemies.Contains(EnemyCatalog.Monk.Id);
                case FeatId.ReachFloor13: return Floors >= 13;
                case FeatId.EveryClassRun: return HeroClassCatalog.All.Count == Enum.GetValues(typeof(HeroClassId)).Length;
                case FeatId.PerfectEveryPattern: return Enum.GetValues(typeof(PatternId)).Cast<PatternId>().All(Patterns.Contains);
                case FeatId.PerfectEveryMinigame: return Enum.GetValues(typeof(MinigameId)).Cast<MinigameId>().All(m => MinigameCatalog.All.Any(i => i.Id == m));
                case FeatId.DailyDenFinished: return ModeReachable(GameModeId.DailyDen);
                case FeatId.Gauntlet50Kills: return ModeReachable(GameModeId.Gauntlet);
                case FeatId.BossRushCleared: return ModeReachable(GameModeId.BossRush);
                case FeatId.ThreeCurses: return Bosses.Contains(BossId.ShadeKnight) && CurseCatalog.All.Count >= 3;
                case FeatId.FirstShiny: return GearTuning.ShinyChance > 0;
                case FeatId.ShinyLegendary: return GearTuning.ShinyChance > 0 && ShrineTuning.RatePercent[ShrineTuning.RatePercent.Count - 1] > 0;
                case FeatId.DiscoverSixCombos: return GeneComboCatalog.All.Count(c => Reachable("combo:" + c.Id)) >= 6;
                case FeatId.TwoInheritedGenes: return LineageTuning.MaxGenes >= 2;
                // Counters with no ceiling: generations, streaks, gold carried out, bargains.
                default: return true;
            }
        }

        /// <summary>The opening comes to a family that has never gone down; every other scene comes when its boss falls to a family for the first time.</summary>
        private static bool SceneReachable(SceneId scene)
        {
            if (scene == SceneId.Opening) return Scenes.OpeningDue(new Progression());
            var boss = Scenes.BossOf(scene);
            return boss.HasValue && Bosses.Contains(boss.Value) && Scenes.DueAtFall(new Progression(), GameModeId.Bloodline, boss.Value) == scene;
        }

        /// <summary>The pages a house finds, one descent at a time, once it has lived long and met and beaten every one of <paramref name="bosses"/>.</summary>
        private static HashSet<string> LedgerFound(IEnumerable<BossId> bosses)
        {
            const int many = 1000;
            var facts = new LedgerFacts
            {
                Descents = many, Fallen = many, Escapes = many, Weddings = many, LaidToRest = many, GoldBanked = many * many,
                DeepestFloor = Floors, GalioBeaten = many, HexmotherBeaten = many,
            };
            foreach (var boss in bosses)
            {
                facts.Met.Add(boss);
                facts.Beaten.Add(boss);
            }

            var book = new StoryBook();
            var found = new HashSet<string>();
            for (var page = LedgerPages.Next(facts, book); page != null && book.AddPage(page.Number); page = LedgerPages.Next(facts, book))
            {
                found.Add(page.Key);
                facts.PagesFound++;
            }

            return found;
        }

        private static bool PactReachable(string id)
        {
            bool opens = Bosses.Contains(PactRules.OpeningBoss) && ModeReachable(GameModeId.Bloodline);
            if (id == "sigil" || id == "bounties" || id == "trophies") return opens;
            return opens && Enum.TryParse(id, out PactConditionId condition) && Bosses.Contains(PactCatalog.Get(condition).UnlockedBy);
        }

        private static bool LessonReachable(Lesson lesson)
        {
            if (lesson == null) return false;
            string id = lesson.Id;
            string kind = id.Substring(0, id.IndexOf(':')), name = id.Substring(id.IndexOf(':') + 1);
            switch (kind)
            {
                case "attack": return Enum.TryParse(name, out PatternId pattern) && Patterns.Contains(pattern);
                case "trait": return Enum.TryParse(name, out EliteTrait trait) && EliteRules.AllTraits.Contains(trait);
                case "room": return Enum.TryParse(name, out MinigameId room) && MinigameCatalog.All.Any(i => i.Id == room);
                case "mode": return Enum.TryParse(name, out GameModeId mode) && ModeReachable(mode);
                case "boss": return Enum.TryParse(name, out BossId boss) && Bosses.Contains(boss);
                // A gene's card comes the first time an heir carries the gene down (DenLessons.GenesOf).
                case "gene": return Enum.TryParse(name, out GeneId gene) && Rollable(gene);
                // The events card comes with the first den event (DenLessons.Events).
                case "event": return DenEventCatalog.All.Any(e => Reachable("event:" + e.Id));
                case "basics":
                    // A class active's tip comes with the class (LessonCatalog.For(AbilityId)); the rest are taught by the screens.
                    if (HeroClassCatalog.All.Any(c => c.Ability.ToString() == name)) return true;
                    return Taught("BasicLesson", name);
                case "discovery": return Taught("DiscoveryLesson", name);
                case "live": return Taught("LiveLesson", name);
                case "pact": return Taught("PactLesson", name);
                case "family": return Taught("FamilyLesson", name);
                case "gear": return Taught("GearLesson", name);
                default: return false;
            }
        }

        /// <summary>
        /// A lesson the screens teach: some game script outside the Codex and
        /// the lesson pictures names it, so a moment in play shows it.
        /// </summary>
        private static bool Taught(string type, string member)
        {
            if (_gameSource == null)
            {
                var root = Path.Combine(Application.dataPath, "GaliosDen", "Scripts", "Game");
                var text = new System.Text.StringBuilder();
                foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileName(file);
                    if (name.StartsWith("Codex") || name.EndsWith("Demo.cs") || name.EndsWith("Picture.cs") || name == "LessonCard.cs" || name == "DenArt.cs") continue;
                    text.AppendLine(File.ReadAllText(file));
                }

                _gameSource = text.ToString();
            }

            return Regex.IsMatch(_gameSource, @"\b" + type + @"\." + member + @"\b");
        }
    }
}
