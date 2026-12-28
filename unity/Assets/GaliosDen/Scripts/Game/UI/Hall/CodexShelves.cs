using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex shelves for the catalogs the first shelves did not cover:
    /// biomes, classes and their abilities, family events, the manor's
    /// buildings, the den curses, the feats, the deeds and the rules of the
    /// day. Every item has a page and a picture of its own (the coverage rule
    /// in unity/DESIGN.md, guarded by <c>CodexCoverageTests</c>): a class is
    /// its heir dressed for it, a boss feat the boss, the rest a mark drawn
    /// for that item alone, never one shared across its shelf.
    /// </summary>
    public static class CodexShelves
    {
        public const string Biomes = "biomes";
        public const string Classes = "classes";
        public const string FamilyEvents = "family-events";
        public const string Manor = "manor";
        public const string Curses = "curses";
        public const string Feats = "feats";
        public const string Deeds = "deeds";
        public const string DayRules = "day-rules";

        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        /// <summary>Puts the shelves in <paramref name="all"/>, each beside the shelf it belongs with.</summary>
        internal static void AddTo(List<CodexSection> all)
        {
            Insert(all, CodexBook.Bosses, new CodexSection(Biomes, "Biomes", IconId.Descend, UiColors.Magic, BiomeEntries));
            Insert(all, CodexBook.GearFound, new CodexSection(Classes, "Classes", IconId.Barracks, UiColors.Gold, ClassEntries));
            Insert(all, CodexBook.FamilyRules, new CodexSection(FamilyEvents, "Family Events", IconId.Quill, UiColors.Gold, FamilyEventEntries));
            Insert(all, CodexBook.House, new CodexSection(Manor, "The Manor", IconId.Manor, UiColors.Gold, ManorEntries));
            Insert(all, Manor, new CodexSection(Curses, "Den Curses", IconId.Curses, UiColors.Danger, CurseEntries));
            Insert(all, Curses, new CodexSection(Feats, "Feats", IconId.Feats, UiColors.Gold, FeatEntries));
            Insert(all, CodexBook.Today, new CodexSection(Deeds, "Deeds", IconId.Scroll, UiColors.Gold, DeedEntries));
            Insert(all, Deeds, new CodexSection(DayRules, "Rules of the Day", IconId.Twist, UiColors.Magic, DayRuleEntries));
            Insert(all, CodexBook.Bosses, new CodexSection(CodexSceneShelf.Id, "Scenes", IconId.Eye, UiColors.Gold, CodexSceneShelf.Entries));
            Insert(all, Biomes, new CodexSection(CodexLedgerShelf.Id, "The Torn Ledger", IconId.Quill, UiColors.Parchment, CodexLedgerShelf.Entries));
            Insert(all, Manor, new CodexSection(CodexLegacyShelf.Id, "The Legacy", IconId.Legacy, UiColors.Gold, CodexLegacyShelf.Entries));
        }

        private static void Insert(List<CodexSection> all, string after, CodexSection section)
        {
            int existing = all.FindIndex(s => s.Id == section.Id);
            if (existing >= 0) all.RemoveAt(existing);
            int at = all.FindIndex(s => s.Id == after);
            if (at < 0) all.Add(section);
            else all.Insert(at + 1, section);
        }

        // ---------- Keys ----------

        public static string BiomeKey(BiomeId id) => "biome:" + id;

        public static string ClassKey(HeroClassId id) => "class:" + id;

        public static string AbilityKey(AbilityId id) => "ability:" + id;

        public static string FamilyEventKey(ChronicleKind kind) => "chronicle:" + kind;

        public static string BuildingKey(BuildingId id) => "building:" + id;

        public static string CurseKey(CurseId id) => "curse:" + id;

        public static string FeatKey(FeatId id) => "feat:" + id;

        public static string DeedKey(DeedMetric metric) => "deed:" + metric;

        public static string DayRuleKey(MutatorId id) => "rule:" + id;

        // ---------- Marks ----------

        /// <summary>The older elite traits' marks (the later ones have drawings of their own).</summary>
        public static IconId TraitIcon(EliteTrait trait)
        {
            switch (trait)
            {
                case EliteTrait.Armor: return IconId.Shield;
                case EliteTrait.Evasion: return IconId.Trail;
                case EliteTrait.Thorns: return IconId.Fang;
                case EliteTrait.Regeneration: return IconId.Plus;
                case EliteTrait.LifeDrain: return IconId.Heart;
                default: return IconId.Star;
            }
        }

        public static IconId DiscoveryIcon(DiscoveryLesson lesson)
        {
            switch (lesson)
            {
                case DiscoveryLesson.Classes: return IconId.Barracks;
                case DiscoveryLesson.Genes: return IconId.Gift;
                case DiscoveryLesson.Combos: return IconId.Combo;
                case DiscoveryLesson.Heirlooms: return IconId.Heirloom;
                case DiscoveryLesson.Manor: return IconId.Manor;
                case DiscoveryLesson.Curses: return IconId.Curses;
                case DiscoveryLesson.Feats: return IconId.Feats;
                case DiscoveryLesson.Legacy: return IconId.Legacy;
                case DiscoveryLesson.BossSpoils: return IconId.Spoils;
                case DiscoveryLesson.SecondWind: return IconId.SecondWind;
                default: return IconId.MapRoom;
            }
        }

        public static IconId HeirloomIcon(HeirloomId heirloom)
        {
            switch (heirloom)
            {
                case HeirloomId.Gatekey: return IconId.Lock;
                case HeirloomId.HexThread: return IconId.Sigil;
                case HeirloomId.ColossusMarrow: return IconId.Skull;
                case HeirloomId.ShadeCloak: return IconId.Cloak;
                default: return IconId.Candle;
            }
        }

        public static IconId AbilityIcon(AbilityId ability)
        {
            switch (ability)
            {
                case AbilityId.Bulwark: return IconId.AbilityBulwark;
                case AbilityId.Riposte: return IconId.AbilityRiposte;
                case AbilityId.Quake: return IconId.AbilityQuake;
                case AbilityId.Transmute: return IconId.AbilityTransmute;
                case AbilityId.Lullaby: return IconId.AbilityLullaby;
                default: return IconId.Focus;
            }
        }

        public static IconId BiomeIcon(BiomeId biome)
        {
            switch (biome)
            {
                case BiomeId.Crypt: return IconId.Skull;
                case BiomeId.HexLibrary: return IconId.Book;
                case BiomeId.OssuaryForge: return IconId.Forge;
                case BiomeId.ShadowCourt: return IconId.Cloak;
                default: return IconId.Descend;
            }
        }

        public static IconId CurseIcon(CurseId curse)
        {
            switch (curse)
            {
                case CurseId.SwiftFoes: return IconId.Motion;
                case CurseId.IronHides: return IconId.Shield;
                case CurseId.HeavyHands: return IconId.Burden;
                case CurseId.DryFlasks: return IconId.Flask;
                case CurseId.Fog: return IconId.Eye;
                case CurseId.LeanTimes: return IconId.Coin;
                case CurseId.NoRest: return IconId.Hourglass;
                default: return IconId.Skull;
            }
        }

        public static IconId FeatIcon(FeatId feat)
        {
            switch (feat)
            {
                case FeatId.DiscoverSixCombos: return IconId.Combo;
                case FeatId.TenPerfectsInARow: return IconId.Star;
                case FeatId.TwentyFivePerfectsInARow: return IconId.Laurel;
                case FeatId.EscapeWith1000: return IconId.Coin;
                case FeatId.EscapeWith5000: return IconId.Vault;
                case FeatId.ReachFloor7: return IconId.Descend;
                case FeatId.ReachFloor13: return IconId.MapRoom;
                case FeatId.Generation10: return IconId.Family;
                case FeatId.Generation25: return IconId.Bloodline;
                case FeatId.TwoInheritedGenes: return IconId.Gift;
                case FeatId.EveryClassRun: return IconId.Barracks;
                case FeatId.PerfectEveryPattern: return IconId.Classic;
                case FeatId.PerfectEveryMinigame: return IconId.Candle;
                case FeatId.Bargain: return IconId.Scroll;
                case FeatId.DailyDenFinished: return IconId.Daily;
                case FeatId.Gauntlet50Kills: return IconId.Gauntlet;
                case FeatId.BossRushCleared: return IconId.Crown;
                case FeatId.ThreeCurses: return IconId.Curses;
                case FeatId.BeatGalio: return IconId.Escape;
                case FeatId.BeatHexmother: return IconId.Eye;
                case FeatId.BeatColossus: return IconId.Skull;
                case FeatId.BeatShadeKnight: return IconId.Cloak;
                case FeatId.BeatFirstKeeper: return IconId.Book;
                case FeatId.BeatMonk: return IconId.GearHood;
                case FeatId.BeatUltimateGalio: return IconId.Gatekeeper;
                case FeatId.FirstShiny: return IconId.Shard;
                case FeatId.ShinyLegendary: return IconId.Heirloom;
                default: return IconId.Feats;
            }
        }

        public static IconId DeedIcon(DeedMetric metric)
        {
            switch (metric)
            {
                case DeedMetric.PerfectParries: return IconId.Star;
                case DeedMetric.Parries: return IconId.Shield;
                case DeedMetric.Dodges: return IconId.Trail;
                case DeedMetric.PerfectChainBeats: return IconId.Combo;
                case DeedMetric.Counters: return IconId.Duelist;
                case DeedMetric.Perfects: return IconId.Laurel;
                case DeedMetric.Kills: return IconId.Skull;
                case DeedMetric.ElitesDefeated: return IconId.Fang;
                case DeedMetric.BossesDefeated: return IconId.Crown;
                case DeedMetric.FloorsCleared: return IconId.Descend;
                case DeedMetric.RoomsWon: return IconId.Candle;
                case DeedMetric.RoomsPerfect: return IconId.Check;
                case DeedMetric.Escapes: return IconId.Escape;
                case DeedMetric.BestEscape: return IconId.Coin;
                case DeedMetric.GoldBanked: return IconId.Vault;
                case DeedMetric.ShadesLaidToRest: return IconId.Cloak;
                case DeedMetric.Repairs: return IconId.Forge;
                case DeedMetric.LevelUps: return IconId.Shard;
                case DeedMetric.ClassFloors: return IconId.Barracks;
                case DeedMetric.ModeRuns: return IconId.Classic;
                case DeedMetric.GauntletKills: return IconId.Gauntlet;
                case DeedMetric.DailyEscapes: return IconId.Daily;
                case DeedMetric.DailyDays: return IconId.Hourglass;
                case DeedMetric.TrainingSessions: return IconId.TrainingYard;
                case DeedMetric.PerfectStreak: return IconId.Focus;
                default: return IconId.MapRoom;
            }
        }

        public static IconId DayRuleIcon(MutatorId rule)
        {
            switch (rule)
            {
                case MutatorId.GildedPeril: return IconId.Coin;
                case MutatorId.DryFlasks: return IconId.Flask;
                case MutatorId.IronHides: return IconId.Shield;
                case MutatorId.QuickWindups: return IconId.Hourglass;
                case MutatorId.OpenDoors: return IconId.Candle;
                case MutatorId.NoRest: return IconId.Heart;
                case MutatorId.RestlessBosses: return IconId.Crown;
                case MutatorId.LongCombos: return IconId.Combo;
                case MutatorId.RatTide: return IconId.Satchel;
                case MutatorId.GlassDen: return IconId.Shard;
                case MutatorId.EliteHunt: return IconId.Fang;
                case MutatorId.BrimmingFocus: return IconId.Focus;
                case MutatorId.RageFeast: return IconId.Flame;
                default: return IconId.Eye;
            }
        }

        public static IconId FamilyEventIcon(ChronicleKind kind) => kind == ChronicleKind.YearsPassed ? IconId.Hourglass : ChronicleSheet.Icon(kind);

        private static CodexPicture Mark(IconId icon, Color ink) => CodexPicture.Medallion(icon, Color.Lerp(ink, Color.black, 0.72f), ink);

        /// <summary>
        /// A class active's mark: the class colour, lifted toward white just far enough that the shape reads
        /// against its dark face (<see cref="MarkContrast"/>); a dark class colour (the Duelist's navy) is lifted most.
        /// </summary>
        private static CodexPicture AbilityMark(AbilityId ability, Color classColor)
        {
            var face = AbilityFace(classColor);
            return CodexPicture.Medallion(AbilityIcon(ability), face, AbilityInk(classColor));
        }

        /// <summary>Contrast the main shape of an ability's mark keeps against its face (the WCAG ratio for text).</summary>
        public const float MarkContrast = 4.5f;

        public static Color AbilityFace(Color classColor) => Color.Lerp(classColor, Color.black, 0.72f);

        /// <summary>
        /// The ink of an ability's mark: the class colour made brighter first (same hue and saturation), and only
        /// then paler, in small steps until it reaches <see cref="MarkContrast"/>, so a navy stays a clear blue.
        /// </summary>
        public static Color AbilityInk(Color classColor)
        {
            var face = AbilityFace(classColor);
            Color.RGBToHSV(classColor, out float hue, out float saturation, out float value);
            for (float v = value; v <= 1.001f; v += 0.04f)
            {
                var ink = Color.HSVToRGB(hue, saturation, Mathf.Min(1f, v));
                if (Contrast(ink, face) >= MarkContrast + 0.1f) return ink;
            }

            for (float s = saturation; s >= 0f; s -= 0.04f)
            {
                var ink = Color.HSVToRGB(hue, s, 1f);
                if (Contrast(ink, face) >= MarkContrast + 0.1f) return ink;
            }

            return Color.white;
        }

        /// <summary>The WCAG contrast ratio of two opaque colours.</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static float Luminance(Color c)
        {
            float Channel(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Channel(c.r) + 0.7152f * Channel(c.g) + 0.0722f * Channel(c.b);
        }

        private static void Teach(Progression family, CodexEntry entry, DiscoveryLesson lesson)
        {
            var taught = LessonCatalog.For(lesson);
            if (family.HasLearned(taught)) entry.Link(CodexBook.LessonKey(taught));
        }

        // ---------- Biomes ----------

        private static IEnumerable<CodexEntry> BiomeEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var biome in BiomeCatalog.All)
            {
                bool known = biome.Id == BiomeId.Crypt || family.DeepestFloor >= biome.FirstFloor
                    || biome.Residents.Any(r => codex.HasMet(r.EnemyId)) || codex.HasMet(BossCatalog.Get(biome.Boss).EnemyId);
                var picture = Mark(BiomeIcon(biome.Id), UiColors.Magic);
                string floors = biome.Id == BiomeId.Deep ? "Floor " + biome.FirstFloor + " and every floor below it." : "Floors " + biome.FirstFloor + " to " + (biome.FirstFloor + 2) + ".";
                if (!known)
                {
                    var sealedEntry = new CodexEntry(BiomeKey(biome.Id), "Unseen biome", false, picture) { Kicker = "BIOME" };
                    sealedEntry.Fact("Sealed", floors + " Reach it to open this page.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(BiomeKey(biome.Id), biome.Name, true, picture) { Kicker = "BIOME  ·  " + (biome.Id == BiomeId.Deep ? "FLOOR " + biome.FirstFloor + "+" : "FLOORS " + biome.FirstFloor + "-" + (biome.FirstFloor + 2)) };
                entry.Fact(null, "<i>" + biome.Flavour + "</i>");
                entry.Fact("Floors", floors);
                var met = biome.Residents.Where(r => codex.HasMet(r.EnemyId)).Select(r => EnemyCatalog.Find(r.EnemyId)).Where(e => e != null).ToList();
                entry.Fact("Lives here", met.Count > 0 ? string.Join(", ", met.Select(e => CodexBook.TitleCase(e.Name))) + "." : "Nobody met yet.");
                foreach (var enemy in met.Take(6)) entry.Link(CodexBook.EnemyKey(enemy.Id));
                var boss = BossCatalog.Get(biome.Boss);
                entry.Fact("Guarded by", codex.HasMet(boss.EnemyId) ? boss.Name + "." : "A boss not met yet.", !codex.HasMet(boss.EnemyId));
                if (codex.HasMet(boss.EnemyId)) entry.Link(CodexBook.EnemyKey(boss.EnemyId));
                if (biome.SignatureRooms.Count > 0)
                    entry.Fact("Rooms", Loc.Format("Favours {rooms}.", ("rooms", Loc.Join(", ", biome.SignatureRooms.Select(r => MinigameCatalog.Info(r).RoomName)))));
                entry.Mastered = met.Count == biome.Residents.Count && codex.HasMet(boss.EnemyId);
                Teach(family, entry, DiscoveryLesson.Biomes);
                yield return entry;
            }
        }

        // ---------- Classes and abilities ----------

        private static IEnumerable<CodexEntry> ClassEntries(Progression family)
        {
            foreach (var info in HeroClassCatalog.All)
            {
                bool open = family.Manor.IsUnlocked(info.Id);
                var picture = CodexPicture.Heir(Array.Empty<GeneId>(), Lexicon.ClassIcon(info.Id), Lexicon.ClassColor(info.Id), info.Id);
                var entry = new CodexEntry(ClassKey(info.Id), info.Name, true, picture)
                {
                    Kicker = "CLASS  ·  " + info.BaseHp + " HEALTH",
                    Mastered = open,
                };
                entry.Fact("Gift", info.PassiveText);
                entry.Fact("Ability", info.AbilityName + ": " + info.AbilityText);
                entry.Fact("Born", info.StartsUnlocked ? "From the start." : open ? "Open in the Barracks." :"Build it in the Barracks for " + info.UnlockCost +" gold.");
                entry.Link(AbilityKey(info.Ability));
                Teach(family, entry, DiscoveryLesson.Classes);
                yield return entry;
            }

            foreach (var info in HeroClassCatalog.All)
            {
                if (info.Ability == AbilityId.None) continue;
                var entry = new CodexEntry(AbilityKey(info.Ability), info.AbilityName, true, AbilityMark(info.Ability, Lexicon.ClassColor(info.Id)))
                {
                    Kicker = "ABILITY OF THE " + info.Name.ToUpperInvariant(),
                };
                entry.Fact("Does", info.AbilityText);
                entry.Fact("When", info.Ability == AbilityId.Bulwark
                    ? "In a fight, on your turn. Once per fight."
                    : "In a fight, on your turn, as often as the Focus bar fills.");
                entry.Fact("Cost", Loc.Format("A full Focus bar ({0} pips). A PERFECT parry gives {1}, a PERFECT dodge {2}. Each fight starts the bar over.",
                    ("0", info.FocusNeeded), ("1", AbilityTuning.PerfectParryFocus), ("2", AbilityTuning.PerfectDodgeFocus)));
                entry.Fact("Button", "Bottom right in a fight: gold when ready. Hold it to read this.");
                entry.Link(ClassKey(info.Id));
                var tip = LessonCatalog.For(info.Ability);
                if (tip != null && family.HasLearned(tip)) entry.Link(CodexBook.LessonKey(tip));
                var focus = LessonCatalog.For(BasicLesson.Focus);
                if (family.HasLearned(focus)) entry.Link(CodexBook.LessonKey(focus));
                yield return entry;
            }
        }

        // ---------- Family events ----------

        private static IEnumerable<CodexEntry> FamilyEventEntries(Progression family)
        {
            foreach (ChronicleKind kind in Enum.GetValues(typeof(ChronicleKind)))
            {
                string name, text;
                switch (kind)
                {
                    case ChronicleKind.YearsPassed: name = "The Years"; text = "Every descent takes " + FamilyTuning.YearsPerDescentMin + " to " + FamilyTuning.YearsPerDescentMax + " years. The whole family grows older, the hero who went down too."; break;
                    case ChronicleKind.Wedding: name = "A Wedding"; text = "An unwed adult of the blood may find someone on their own as the years pass, or wed a suitor from the match sheet."; break;
                    case ChronicleKind.Birth: name = "A Birth"; text = "A couple may have a child. The child inherits genes from both parents and is born to a class."; break;
                    case ChronicleKind.ComingOfAge: name = "Coming of Age"; text = "At " + FamilyTuning.ComingOfAge + " a child of the blood may go down into the den."; break;
                    case ChronicleKind.DeathOfAge: name = "Old Age"; text = "The old die at home. Whoever stays home long enough reaches it."; break;
                    case ChronicleKind.LessonsBegun: name = "A Pupil Taken"; text = "Anyone of the blood who has been down may teach one younger member who never has. The Training Yard keeps one pair per level."; break;
                    case ChronicleKind.LessonsFinished: name = "Lessons Learned"; text = Loc.Format("After {0} descents the pupil keeps a little of the teacher's might and a technique of the teacher's class.", ("0", FamilyTuning.TrainingSteps)); break;
                    case ChronicleKind.LessonsCutShort: name = "Unfinished Lessons"; text = "A teacher who dies early, or a pupil who goes down too soon, ends the lessons. The pupil keeps the part already learned."; break;
                    case ChronicleKind.Missed: name = "Not Home Yet"; text = "When someone does not come home from the den, the house writes down one thing about that year."; break;
                    default: name = "A Cousin's Summons"; text = "When no one of the blood is of age, a cousin of a cadet branch answers, so the house never ends. A class opened in the Barracks brings a cousin of that class home too."; break;
                }

                int seen = 0;
                foreach (var line in family.ChronicleKept)
                    if (line.Kind == kind) seen++;
                var entry = new CodexEntry(FamilyEventKey(kind), name, true, Mark(FamilyEventIcon(kind), UiColors.Gold))
                {
                    Kicker = seen > 0 ? "IN THE CHRONICLE " + seen + (seen == 1 ? " TIME" : " TIMES") : "FAMILY EVENT",
                    Mastered = seen > 0,
                };
                entry.Fact(null, text);
                var chronicle = LessonCatalog.For(FamilyLesson.Chronicle);
                if (family.HasLearned(chronicle)) entry.Link(CodexBook.LessonKey(chronicle));
                yield return entry;
            }
        }

        // ---------- The manor ----------

        private static IEnumerable<CodexEntry> ManorEntries(Progression family)
        {
            foreach (var info in ManorCatalog.All)
            {
                int level = family.Manor.Level(info.Id);
                int max = family.Manor.MaxLevel(info.Id);
                var entry = new CodexEntry(BuildingKey(info.Id), info.Name, true, Mark(Lexicon.BuildingIcon(info.Id), UiColors.Gold))
                {
                    Kicker = level > 0 ? "BUILT  ·  LEVEL " + level + " OF " + max : "NOT BUILT YET",
                    Mastered = level >= max,
                };
                entry.Fact("Does", info.Summary);
                var next = info.Id == BuildingId.Barracks ? null : family.Manor.NextCost(info.Id);
                entry.Fact("Next", level >= max ? "Fully built." : next.HasValue ? "Level " + (level + 1) + " costs " + next.Value + " gold." : "Built in the Manor tab.");
                Teach(family, entry, DiscoveryLesson.Manor);
                yield return entry;
            }
        }

        // ---------- Curses ----------

        private static IEnumerable<CodexEntry> CurseEntries(Progression family)
        {
            bool open = family.Curses.Unlocked;
            foreach (var info in CurseCatalog.All)
            {
                var picture = Mark(CurseIcon(info.Id), UiColors.Danger);
                if (!open)
                {
                    var sealedEntry = new CodexEntry(CurseKey(info.Id), "Sealed curse", false, picture) { Kicker = "DEN CURSE" };
                    sealedEntry.Fact("Sealed", "Fell the Shade Knight to unlock the den curses.", true);
                    yield return sealedEntry;
                    continue;
                }

                bool active = family.Curses.IsActive(info.Id);
                var entry = new CodexEntry(CurseKey(info.Id), info.Name, true, picture)
                {
                    Kicker = "DEN CURSE  ·  +" + info.GoldBonusPercent + "% GOLD",
                };
                entry.Fact("Does", info.EffectText);
                entry.Fact("Pays", "+" + info.GoldBonusPercent + "% gold on every run played under it.");
                entry.Fact("Now", active ? "Sworn: the next descent is cursed with it." : "Off. Turn it on in the Curses tab.");
                Teach(family, entry, DiscoveryLesson.Curses);
                yield return entry;
            }
        }

        // ---------- Feats ----------

        private static BossId? BossOf(FeatId feat)
        {
            switch (feat)
            {
                case FeatId.BeatGalio: return BossId.Galio;
                case FeatId.BeatHexmother: return BossId.Hexmother;
                case FeatId.BeatColossus: return BossId.Colossus;
                case FeatId.BeatShadeKnight: return BossId.ShadeKnight;
                case FeatId.BeatFirstKeeper: return BossId.FirstKeeper;
                case FeatId.BeatUltimateGalio: return BossId.UltimateGalio;
                default: return null;
            }
        }

        private static IEnumerable<CodexEntry> FeatEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var info in FeatCatalog.All)
            {
                bool earned = family.Feats.Has(info.Id);
                var boss = BossOf(info.Id);
                string foeId = boss.HasValue ? BossCatalog.Get(boss.Value).EnemyId : info.Id == FeatId.BeatMonk ? EnemyCatalog.Monk.Id : null;
                bool met = foeId == null || codex.HasMet(foeId);
                CodexPicture picture;
                if (boss.HasValue && BossCatalog.IsSecret(boss.Value)) picture = met ? CodexPicture.Wrath() : CodexPicture.Shadow(FeatIcon(info.Id), UiColors.ObsidianRow, TypeKit.Faint);
                else if (foeId != null) picture = CodexPicture.Of(EnemyCatalog.Find(foeId), UiColors.Gold);
                else picture = Mark(FeatIcon(info.Id), earned ? UiColors.Gold : TypeKit.Parchment);

                if (!met && !earned)
                {
                    // A feat against a foe nobody has met keeps the foe's face and name to itself.
                    var sealedEntry = new CodexEntry(FeatKey(info.Id), "Sealed feat", false, picture) { Kicker = "FEAT  ·  +" + info.RewardGold + " GOLD" };
                    sealedEntry.Fact("Sealed", "Against something below that no one of the house has met.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(FeatKey(info.Id), info.Name, true, picture)
                {
                    Kicker = (earned ? "EARNED" : "FEAT") + "  ·  +" + info.RewardGold + " GOLD",
                    Mastered = earned,
                };
                entry.Fact("Goal", info.Description + ".");
                entry.Fact("Pays", info.RewardGold + " gold, once.");
                entry.Fact(earned ? "Earned" : "Not yet", earned ? "The house has done it." : "Still to do. The Feats tab shows how far you are.", !earned);
                if (foeId != null && codex.HasMet(foeId)) entry.Link(CodexBook.EnemyKey(foeId));
                Teach(family, entry, DiscoveryLesson.Feats);
                yield return entry;
            }
        }

        // ---------- Deeds and the rules of the day ----------

        private static IEnumerable<CodexEntry> DeedEntries(Progression family)
        {
            foreach (DeedMetric metric in Enum.GetValues(typeof(DeedMetric)))
            {
                var daily = DeedCatalog.DailyPool.Where(d => d.Metric == metric).ToList();
                var weekly = DeedCatalog.WeeklyPool.Where(d => d.Metric == metric).ToList();
                if (daily.Count + weekly.Count == 0) continue;
                // The deed's own line is the page's first fact; the title is its short name, which fits a phone.
                var entry = new CodexEntry(DeedKey(metric), TileNameOf(metric), true, Mark(DeedIcon(metric), UiColors.Gold))
                {
                    Kicker = "DEED  ·  " + (daily.Count > 0 ? daily.Count + " DAILY" : string.Empty) + (daily.Count > 0 && weekly.Count > 0 ? ", " : string.Empty) + (weekly.Count > 0 ? weekly.Count + " WEEKLY" : string.Empty),
                };
                foreach (var deed in daily) entry.Fact(deed.Hard ? "Hard" : "Daily", deed.Text + ".");
                foreach (var deed in weekly) entry.Fact("Weekly", deed.Text + ".");
                entry.Fact("Pays", "Renown, gold and Sigils; a weekly deed pays more. Real runs fill it, the Training Yard only its own deed.");
                var lesson = LessonCatalog.For(LiveLesson.Deeds);
                if (family.HasLearned(lesson)) entry.Link(CodexBook.LessonKey(lesson));
                yield return entry;
            }
        }

        /// <summary>A deed's short name: its own line ("Land 12 PERFECT chain beats") is too long for a tile or a phone's title.</summary>
        private static string TileNameOf(DeedMetric metric)
        {
            switch (metric)
            {
                case DeedMetric.PerfectParries: return "Perfect Parries";
                case DeedMetric.PerfectChainBeats: return "Chain Beats";
                case DeedMetric.ElitesDefeated: return "Elites";
                case DeedMetric.BossesDefeated: return "Bosses";
                case DeedMetric.FloorsCleared: return "Floors";
                case DeedMetric.RoomsWon: return "Rooms Won";
                case DeedMetric.RoomsPerfect: return "Perfect Rooms";
                case DeedMetric.BestEscape: return "Big Escape";
                case DeedMetric.GoldBanked: return "Gold Banked";
                case DeedMetric.ShadesLaidToRest: return "Shades";
                case DeedMetric.LevelUps: return "Level Ups";
                case DeedMetric.ClassFloors: return "Class Floors";
                case DeedMetric.ModeRuns: return "Other Modes";
                case DeedMetric.GauntletKills: return "Gauntlet";
                case DeedMetric.DailyEscapes: return "Daily Gold";
                case DeedMetric.DailyDays: return "Daily Days";
                case DeedMetric.TrainingSessions: return "Training";
                case DeedMetric.PerfectStreak: return "Streaks";
                case DeedMetric.DeepestFloor: return "Depth";
                default: return metric.ToString();
            }
        }

        private static IEnumerable<CodexEntry> DayRuleEntries(Progression family)
        {
            var today = family.Live.Mutator;
            foreach (var rule in Mutators.All)
            {
                bool now = rule.Id == today.Id;
                var entry = new CodexEntry(DayRuleKey(rule.Id), rule.Name, true, Mark(DayRuleIcon(rule.Id), UiColors.Magic))
                {
                    Kicker = now ? "TODAY'S RULE" : "RULE OF THE DAY",
                };
                entry.Fact("Rule", rule.Rule);
                entry.Fact("When", now ? "Today's Daily Den plays under it." : "Its day comes round with the calendar, the same for everyone.");
                var lesson = LessonCatalog.For(LiveLesson.Mutator);
                if (family.HasLearned(lesson)) entry.Link(CodexBook.LessonKey(lesson));
                yield return entry;
            }
        }
    }
}
