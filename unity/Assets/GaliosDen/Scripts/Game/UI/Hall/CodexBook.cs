using GaliosDen.Core.Locale;
using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>The small mark in a tile's corner.</summary>
    public enum CodexMark
    {
        None,

        /// <summary>Known, and its page has not been opened yet.</summary>
        New,

        /// <summary>Fully known: a creature met often enough, an attack or room perfected.</summary>
        Mastered,

        /// <summary>Not met yet: the tile is dark and says how it is found.</summary>
        Sealed,
    }

    /// <summary>What a Codex picture is drawn from.</summary>
    public enum CodexPictureKind
    {
        /// <summary>An icon in a medallion.</summary>
        Icon,

        /// <summary>The gesture an attack, trait or room asks for, drawn as the lesson card draws it.</summary>
        Gesture,

        /// <summary>The enemy's real model, rendered (<see cref="CodexPhotos"/>).</summary>
        Enemy,

        /// <summary>An heir with the given genes, rendered (<see cref="CodexPhotos"/>).</summary>
        Heir,

        /// <summary>The secret boss's portrait (<see cref="WrathPortrait"/>).</summary>
        Wrath,

        /// <summary>
        /// A small looping picture of its own: a room's game (<see cref="RoomDemo"/>), a live lesson
        /// (<see cref="LivePicture"/>), a pact condition (<see cref="PactVisual"/>). Still on a tile,
        /// moving on the sheet.
        /// </summary>
        Demo,

        /// <summary>A gear base's real model, the one the hero wears, rendered (<see cref="CodexPhotos"/>).</summary>
        Gear,
    }

    /// <summary>A picture for a Codex entry. Every entry has one.</summary>
    public readonly struct CodexPicture
    {
        private CodexPicture(CodexPictureKind kind, IconId icon, Color face, Color ink, GestureDemo.Kind gesture, EnemyDefinition enemy, GeneId[] genes, IconId? badge,
            string demoKey = null, Func<UiContext, RectTransform, float, Behaviour> make = null, bool silhouette = false, HeroClassId heroClass = HeroClassId.Knight,
            GearBaseInfo gear = null, GearRarity rarity = GearRarity.Common)
        {
            GearBase = gear;
            GearRarity = rarity;
            HeroClass = heroClass;
            Silhouette = silhouette;
            DemoKey = demoKey;
            Make = make;
            Kind = kind;
            Icon = icon;
            Face = face;
            Ink = ink;
            Gesture = gesture;
            Enemy = enemy;
            Genes = genes;
            Badge = badge;
        }

        public CodexPictureKind Kind { get; }

        /// <summary>The medallion's icon (<see cref="CodexPictureKind.Icon"/>), or the stand-in shown while a photo is taken.</summary>
        public IconId Icon { get; }

        public Color Face { get; }

        public Color Ink { get; }

        public GestureDemo.Kind Gesture { get; }

        public EnemyDefinition Enemy { get; }

        public IReadOnlyList<GeneId> Genes { get; }

        /// <summary>The class an <see cref="CodexPictureKind.Heir"/> photo is dressed as: the founder's Knight unless a class page asks for another.</summary>
        public HeroClassId HeroClass { get; }

        /// <summary>The base a <see cref="CodexPictureKind.Gear"/> photo shows, and the rarity its trim is drawn in.</summary>
        public GearBaseInfo GearBase { get; }

        public GearRarity GearRarity { get; }

        /// <summary>A small icon in the picture's corner: the kind of lesson, the kind of gene.</summary>
        public IconId? Badge { get; }

        /// <summary>Which looping picture a <see cref="CodexPictureKind.Demo"/> is ("room:SkullCups"), so a pooled tile can keep it.</summary>
        public string DemoKey { get; }

        /// <summary>Builds a <see cref="CodexPictureKind.Demo"/> picture centred in the parent, the given size wide.</summary>
        public Func<UiContext, RectTransform, float, Behaviour> Make { get; }

        /// <summary>
        /// A medallion that is itself the sealed picture: a dark shape of the
        /// thing (an unfound gear base), shown as it is instead of the lock.
        /// </summary>
        public bool Silhouette { get; }

        /// <summary>True for the pictures <see cref="CodexPhotos"/> renders from a model.</summary>
        public bool IsPhoto => Kind == CodexPictureKind.Enemy || Kind == CodexPictureKind.Heir || Kind == CodexPictureKind.Gear;

        /// <summary>The photo cache key: one photo per enemy, one per set of genes.</summary>
        public string PhotoKey =>
            Kind == CodexPictureKind.Enemy ? "enemy:" + Enemy.Id
            : Kind == CodexPictureKind.Heir ? "heir:" + (HeroClass == HeroClassId.Knight ? string.Empty : HeroClass + ":") + string.Join("+", Genes)
            : Kind == CodexPictureKind.Gear ? "gear:" + GearBase.Id + ":" + GearRarity
            : null;

        /// <summary>
        /// What the picture shows, as a key: two entries with the same signature
        /// show the same picture. The coverage rule wants a signature of its own
        /// for every item of a catalog (CodexCoverageTests).
        /// </summary>
        public string Signature
        {
            get
            {
                switch (Kind)
                {
                    case CodexPictureKind.Icon: return "icon:" + Icon;
                    case CodexPictureKind.Gesture: return "gesture:" + Gesture;
                    case CodexPictureKind.Enemy:
                    case CodexPictureKind.Heir: return PhotoKey;
                    case CodexPictureKind.Wrath: return "wrath";
                    // The model as the hero wears it: bases cut from the same model in the same material look alike in the game too.
                    case CodexPictureKind.Gear: return "gear:" + GearBase.ModelKey + ":" + GaliosDen.Game.Characters.GearLook.ToneOf(GearBase.Id);
                    default: return "demo:" + DemoKey;
                }
            }
        }

        public static CodexPicture Medallion(IconId icon, Color face, Color ink) =>
            new CodexPicture(CodexPictureKind.Icon, icon, face, ink, GestureDemo.Kind.Pulse, null, null, null);

        /// <summary>The dark shape of something not found yet; a sealed tile shows it in place of the lock.</summary>
        public static CodexPicture Shadow(IconId icon, Color face, Color ink) =>
            new CodexPicture(CodexPictureKind.Icon, icon, face, ink, GestureDemo.Kind.Pulse, null, null, null, silhouette: true);

        public static CodexPicture Of(GestureDemo.Kind gesture, Color ink, IconId badge) =>
            new CodexPicture(CodexPictureKind.Gesture, badge, UiColors.ObsidianRow, ink, gesture, null, null, badge);

        public static CodexPicture Of(EnemyDefinition enemy, Color ink) =>
            new CodexPicture(CodexPictureKind.Enemy, IconId.Skull, UiColors.ObsidianRow, ink, GestureDemo.Kind.Pulse, enemy ?? throw new ArgumentNullException(nameof(enemy)), null, null);

        public static CodexPicture Heir(IReadOnlyList<GeneId> genes, IconId badge, Color ink, HeroClassId heroClass = HeroClassId.Knight)
        {
            var copy = new GeneId[genes.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = genes[i];
            return new CodexPicture(CodexPictureKind.Heir, badge, UiColors.ObsidianRow, ink, GestureDemo.Kind.Pulse, null, copy, badge, heroClass: heroClass);
        }

        /// <summary>
        /// A looping picture of its own: <paramref name="make"/> builds it centred in a parent at a size;
        /// <paramref name="icon"/> stands in where it cannot be drawn.
        /// </summary>
        public static CodexPicture Demo(string key, IconId icon, Color ink, Func<UiContext, RectTransform, float, Behaviour> make) =>
            new CodexPicture(CodexPictureKind.Demo, icon, UiColors.ObsidianRow, ink, GestureDemo.Kind.Pulse, null, null, null, key ?? throw new ArgumentNullException(nameof(key)),
                make ?? throw new ArgumentNullException(nameof(make)));

        /// <summary>A gear base's own model, its trim in <paramref name="rarity"/>'s colour; <paramref name="icon"/> stands in until the photo is taken.</summary>
        public static CodexPicture Gear(GearBaseInfo info, GearRarity rarity, IconId icon, Color ink) =>
            new CodexPicture(CodexPictureKind.Gear, icon, UiColors.ObsidianRow, ink, GestureDemo.Kind.Pulse, null, null, null,
                gear: info ?? throw new ArgumentNullException(nameof(info)), rarity: rarity);

        public static CodexPicture Wrath() =>
            new CodexPicture(CodexPictureKind.Wrath, IconId.Gatekeeper, UiColors.ObsidianRow, UiColors.Danger, GestureDemo.Kind.Pulse, null, null, null);
    }

    /// <summary>One line of a detail sheet: a short gold label and its text, or a sealed line saying how it opens.</summary>
    public readonly struct CodexFact
    {
        public CodexFact(string label, string text, bool sealedFact = false)
        {
            Label = label;
            Text = text;
            Sealed = sealedFact;
        }

        public string Label { get; }

        public string Text { get; }

        public bool Sealed { get; }
    }

    /// <summary>
    /// One tile of the Codex and the sheet it opens. <see cref="Name"/> is short
    /// (the tile shows it); everything long goes in <see cref="Facts"/>, which the
    /// sheet scrolls.
    /// </summary>
    public sealed class CodexEntry
    {
        public CodexEntry(string key, string name, bool known, CodexPicture picture)
        {
            Key = key;
            Name = name;
            Known = known;
            Picture = picture;
        }

        /// <summary>Stable key: "enemy:gravedigger", "gene:Lucky", "lesson:attack:Strike". Also the read-page key (<see cref="Codex.ReadPages"/>).</summary>
        public string Key { get; }

        public string Name { get; }

        public bool Known { get; }

        public CodexPicture Picture { get; }

        /// <summary>Fully known: shows the mastered mark instead of nothing.</summary>
        public bool Mastered { get; set; }

        /// <summary>The family has held a shiny of this gear base: the tile wears a gold star.</summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// A shorter name for the tile when the page's own would have to shrink to fit under the
        /// picture ("The Pact" for "The Pact of Damnation"); null shows <see cref="Name"/>. The sheet
        /// always shows the full name.
        /// </summary>
        public string TileName { get; set; }

        /// <summary>The name under the tile's picture.</summary>
        public string TileLabel => TileName ?? Name;

        /// <summary>The small capitals over the sheet's title ("CREATURE OF THE CRYPT").</summary>
        public string Kicker { get; set; } = string.Empty;

        /// <summary>The gesture, for lessons ("TAP", "SWIPE"); shown in a plate under the title.</summary>
        public string Verb { get; set; }

        /// <summary>The scene this page plays again (<see cref="CodexSceneShelf"/>); null on every other page.</summary>
        public SceneId? Scene { get; set; }

        /// <summary>The ledger page this is: the sheet holds up the leaf itself, or the gap it left. Null on every other entry.</summary>
        public Core.Story.LedgerPage Page { get; set; }

        /// <summary>The keys that make the gesture, drawn beside it while keys or a pad are in use.</summary>
        public GaliosDen.Game.Challenges.KeySign[] Keys { get; set; }

        public List<CodexFact> Facts { get; } = new List<CodexFact>();

        /// <summary>Keys of related entries; the sheet shows them as chips that open their pages.</summary>
        public List<string> Links { get; } = new List<string>();

        /// <summary>The mark the tile wears for a family that has read <paramref name="codex"/>'s pages.</summary>
        public CodexMark MarkFor(Codex codex)
        {
            if (!Known) return CodexMark.Sealed;
            if (codex != null && !codex.HasRead(Key)) return CodexMark.New;
            return Mastered ? CodexMark.Mastered : CodexMark.None;
        }

        public CodexEntry Fact(string label, string text, bool sealedFact = false)
        {
            Facts.Add(new CodexFact(label, text, sealedFact));
            return this;
        }

        public CodexEntry Link(string key)
        {
            if (!string.IsNullOrEmpty(key) && key != Key && !Links.Contains(key)) Links.Add(key);
            return this;
        }
    }

    /// <summary>A shelf of the Codex: a collapsible header and a grid of tiles.</summary>
    public sealed class CodexSection
    {
        public CodexSection(string id, string title, IconId icon, Color tint, Func<Progression, IEnumerable<CodexEntry>> entries)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Title = title;
            Icon = icon;
            Tint = tint;
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
        }

        public string Id { get; }

        public string Title { get; }

        public IconId Icon { get; }

        public Color Tint { get; }

        /// <summary>The section's entries for a family, in order, listed ones only (a secret has no entry until met).</summary>
        public Func<Progression, IEnumerable<CodexEntry>> Entries { get; }
    }

    /// <summary>
    /// The sections the Codex shows, in order, and the entries each holds.
    /// See the comment at the top of <see cref="CodexPage"/> for how another
    /// feature adds its own section.
    /// </summary>
    public static class CodexBook
    {
        public const string Creatures = "creatures";
        public const string Bosses = "bosses";
        public const string Attacks = "attacks";
        public const string Traits = "traits";
        public const string Rooms = "rooms";
        public const string Rules = "rules";
        public const string Modes = "modes";
        public const string GearRules = "gear";
        public const string GearFound = "gear-found";
        public const string Events = "events";
        public const string Genes = "genes";
        public const string Combos = "combos";
        public const string Heirlooms = "heirlooms";
        public const string FamilyRules = "family";
        public const string House = "house";
        public const string Today = "today";
        public const string PactPages = "pact";
        public const string PactConditions = "pact-conditions";

        /// <summary>Small capitals for each <see cref="LessonKind"/>, in its order.</summary>
        public static readonly string[] KindNames = { "BASICS", "ATTACK", "ELITE TRAIT", "ROOM", "MODE", "GEAR", "BOSS", "TODAY", "PACT", "FAMILY", "EVENT", "GENE", "GUIDE" };

        private static readonly List<CodexSection> All = new List<CodexSection>
        {
            new CodexSection(Creatures, "Creatures", IconId.Skull, UiColors.Danger, CreatureEntries),
            new CodexSection(Bosses, "Bosses", IconId.Crown, UiColors.Gold, BossEntries),
            new CodexSection(Attacks, "Attacks", IconId.Classic, UiColors.Gold, f => LessonEntries(f, LessonKind.Attack)),
            new CodexSection(Traits, "Elite Traits", IconId.Star, UiColors.Gift, f => LessonEntries(f, LessonKind.Trait)),
            new CodexSection(Rooms, "Rooms", IconId.Candle, UiColors.Magic, f => LessonEntries(f, LessonKind.Room)),
            new CodexSection(Rules, "Rules of the Den", IconId.Book, UiColors.Ivory, f => LessonEntries(f, LessonKind.Basics, LessonKind.Boss, LessonKind.Discovery)),
            new CodexSection(Modes, "Ways to Play", IconId.Bloodline, UiColors.Gold, f => LessonEntries(f, LessonKind.Mode)),
            new CodexSection(GearRules, "Gear", IconId.Forge, UiColors.Gold, f => LessonEntries(f, LessonKind.Gear)),
            new CodexSection(GearFound, "Gear Found", IconId.Armory, UiColors.Gold, GearEntries),
            new CodexSection(Genes, "Genes", IconId.Gift, UiColors.Gift, f => Concat(GeneEntries(f), LessonEntries(f, LessonKind.Gene))),
            new CodexSection(Combos, "Gene Combos", IconId.Combo, UiColors.Magic, ComboEntries),
            new CodexSection(Heirlooms, "Heirlooms", IconId.Heirloom, UiColors.Gold, HeirloomEntries),
            new CodexSection(Events, "Den Events", IconId.Book, UiColors.Gold, f => Concat(LessonEntries(f, LessonKind.Event), EventEntries(f))),
            new CodexSection(FamilyRules, "The Living Family", IconId.Bloodline, UiColors.Gold, f => LessonEntries(f, LessonKind.Family)),
            new CodexSection(House, "Your House", IconId.Laurel, UiColors.Gold, HouseEntries),
            new CodexSection(Today, "Today", IconId.Daily, UiColors.Gold, f => LessonEntries(f, LessonKind.Live)),
            new CodexSection(PactPages, "The Pact", IconId.Blight, PactArt.Blight, PactEntries),
            new CodexSection(PactConditions, "Pact Conditions", IconId.Curses, PactArt.Blight, PactConditionEntries),
        };

        // The catalogs the first shelves did not cover (classes, biomes, the manor, curses,
        // feats, deeds, the rules of the day, family events) are added by CodexShelves.
        static CodexBook() => CodexShelves.AddTo(All);

        public static IReadOnlyList<CodexSection> Sections => All;

        /// <summary>
        /// Adds a section, after the section <paramref name="after"/> (or at the end).
        /// A section with the same id is replaced in place.
        /// </summary>
        public static void Register(CodexSection section, string after = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            int existing = All.FindIndex(s => s.Id == section.Id);
            if (existing >= 0)
            {
                All[existing] = section;
                return;
            }

            int at = after == null ? -1 : All.FindIndex(s => s.Id == after);
            if (at < 0) All.Add(section);
            else All.Insert(at + 1, section);
        }

        public static CodexSection Get(string id) => All.Find(s => s.Id == id);

        // ---------- Keys ----------

        public static string EnemyKey(string enemyId) => "enemy:" + enemyId;

        public static string LessonKey(Lesson lesson) => "lesson:" + lesson.Id;

        public static string GeneKey(GeneId gene) => "gene:" + gene;

        public static string ComboKey(GeneComboId combo) => "combo:" + combo;

        public static string HeirloomKey(HeirloomId heirloom) => "heirloom:" + heirloom;

        // ---------- Creatures and bosses ----------

        /// <summary>Every enemy the bestiary lists, once each, in catalogue order.</summary>
        public static IEnumerable<EnemyDefinition> Bestiary()
        {
            var seen = new HashSet<string>();
            foreach (var enemy in EnemyCatalog.All())
                if (seen.Add(enemy.Id)) yield return enemy;
            foreach (var enemy in DenRoster.NewEnemies)
                if (seen.Add(enemy.Id)) yield return enemy;
        }

        private static IEnumerable<CodexEntry> CreatureEntries(Progression family)
        {
            foreach (var enemy in Bestiary())
            {
                if (BossCatalog.FromEnemyId(enemy.Id).HasValue) continue;
                if (!CodexKnowledge.IsListed(enemy, family.Codex)) continue;
                yield return EnemyEntry(family, enemy, false);
            }
        }

        private static IEnumerable<CodexEntry> BossEntries(Progression family)
        {
            foreach (var enemy in Bestiary())
            {
                if (!BossCatalog.FromEnemyId(enemy.Id).HasValue) continue;
                if (!CodexKnowledge.IsListed(enemy, family.Codex)) continue;
                yield return EnemyEntry(family, enemy, true);
            }
        }

        private static CodexEntry EnemyEntry(Progression family, EnemyDefinition enemy, bool boss)
        {
            var codex = family.Codex;
            bool known = codex.HasMet(enemy.Id);
            var bossId = BossCatalog.FromEnemyId(enemy.Id);
            bool secret = bossId.HasValue && BossCatalog.IsSecret(bossId.Value);
            var picture = secret ? CodexPicture.Wrath() : CodexPicture.Of(enemy, boss ? UiColors.Gold : UiColors.Danger);
            string home = HomeName(enemy.Id);
            if (!known)
            {
                var sealedEntry = new CodexEntry(EnemyKey(enemy.Id), boss ? "Unmet boss" : "Unmet", false, picture)
                {
                    Kicker = boss ? "A BOSS OF THE DEN" : "A CREATURE OF THE DEN",
                };
                sealedEntry.Fact("Sealed", boss ? "It guards a floor somewhere below. Reach it to open this page." : "Somewhere below. Meet it in the den to open this page.", true);
                return sealedEntry;
            }

            // Every meeting teaches more: a family that met it before the Codex kept count still knows its face.
            int needed = CodexKnowledge.Needed(enemy);
            int meetings = Math.Max(1, codex.Meetings(CodexKnowledge.EnemyKey(enemy.Id)));
            int tier = CodexKnowledge.Tier(meetings, needed);
            var entry = new CodexEntry(EnemyKey(enemy.Id), TitleCase(enemy.Name), true, picture)
            {
                Mastered = tier >= CodexKnowledge.MaxTier,
                Kicker = home != null ? Loc.Format(boss ? "BOSS OF {home}" : "CREATURE OF {home}", ("home", home.ToUpperInvariant())) : boss ? "BOSS" : "CREATURE",
            };

            string met = tier >= CodexKnowledge.MaxTier ? "Fully known: met " + meetings + (meetings == 1 ? " time." : " times.") : "Met " + meetings + " of the " + needed + " times it takes to know it fully.";
            if (codex.HasMetElite(enemy.Id)) met += " Met as an elite too.";
            entry.Fact("Met", met);
            if (home != null) entry.Fact("Lives", bossId.HasValue && !secret ? Loc.Format("{home}, where it guards the floor.", ("home", home)) : home + ".");
            foreach (var fact in CodexKnowledge.Facts(enemy, meetings))
            {
                if (fact.Known && fact.Tier == 1 && home != null && !secret)
                {
                    // The first fact says where it lives, when the den knows.
                    entry.Fact(fact.Label, Loc.Format("{enemy}, " + CodexKnowledge.Kind(enemy.Archetype) + " of the den.", ("enemy", TitleCase(enemy.Name))));
                }
                else if (fact.Known) entry.Fact(fact.Label, fact.Text);
                else
                {
                    int more = CodexKnowledge.MeetingsFor(fact.Tier, needed) - meetings;
                    entry.Fact(fact.Label, "Sealed: meet it " + more + (more == 1 ? " more time." : " more times."), true);
                }
            }

            if (bossId.HasValue)
            {
                var heirloom = HeirloomCatalog.ForBoss(bossId.Value);
                if (heirloom.HasValue)
                {
                    entry.Fact("Leaves", HeirloomCatalog.Get(heirloom.Value).Name + ", an heirloom, the first time it falls.");
                    if (family.Heirlooms.Has(heirloom.Value)) entry.Link(HeirloomKey(heirloom.Value));
                }

                var lesson = LessonCatalog.For(bossId.Value);
                if (lesson != null && Readable(family, lesson)) entry.Link(LessonKey(lesson));
            }

            // Its moves and traits are pages of their own: the sheet links to the ones it has revealed.
            if (tier >= 3)
            {
                foreach (var move in CodexKnowledge.Moves(enemy)) LinkLesson(family, entry, LessonCatalog.Get(LessonCatalog.AttackId(move)));
            }

            if (tier >= 2 && enemy.Traits != null)
            {
                foreach (var lesson in LessonCatalog.TraitsOf(enemy.Traits)) LinkLesson(family, entry, lesson);
            }

            return entry;
        }

        private static void LinkLesson(Progression family, CodexEntry entry, Lesson lesson)
        {
            if (lesson != null && Readable(family, lesson)) entry.Link(LessonKey(lesson));
        }

        private static string HomeName(string enemyId)
        {
            try
            {
                return BiomeCatalog.Get(BiomeCatalog.HomeOf(enemyId)).Name;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        // ---------- Lessons ----------

        /// <summary>
        /// A lesson the Codex opens: one the family has read, one whose tip has
        /// shown (unread, marked new until opened), or, while the Tips switch is
        /// off, every lesson, so a player who skips the cards can still look one
        /// up (its page stays unread until opened).
        /// </summary>
        public static bool Readable(Progression family, Lesson lesson) =>
            lesson != null && (family.Codex.HasLearned(lesson.Id) || !family.Tips || family.Codex.TipsShown(lesson.Id) > 0);

        private static IEnumerable<CodexEntry> LessonEntries(Progression family, params LessonKind[] kinds)
        {
            foreach (var lesson in CodexKnowledge.ListedLessons(family.Codex))
            {
                if (Array.IndexOf(kinds, lesson.Kind) < 0) continue;
                yield return LessonEntry(family, lesson);
            }
        }

        private static CodexEntry LessonEntry(Progression family, Lesson lesson)
        {
            bool known = Readable(family, lesson);
            string kind = KindNames[(int)lesson.Kind];
            var picture = LessonPicture(lesson);
            if (!known)
            {
                var sealedEntry = new CodexEntry(LessonKey(lesson), "Sealed", false, picture) { Kicker = kind };
                bool pactShut = lesson.Kind == LessonKind.Pact && !family.PactOpen;
                sealedEntry.Fact("Sealed", pactShut ? "Beat the Bone Colossus to open the pact." : "Meet it in the den and it is explained here.", true);
                return sealedEntry;
            }

            var entry = new CodexEntry(LessonKey(lesson), lesson.Title, true, picture) { Kicker = kind, Verb = lesson.Verb, Keys = KeyGuide.For(lesson) };
            if (lesson == LessonCatalog.For(PactLesson.Opened)) entry.TileName = "The Pact";
            for (int i = 0; i < lesson.Lines.Count; i++) entry.Fact(null, lesson.Lines[i]);

            var codex = family.Codex;
            if (lesson == LessonCatalog.For(GearLesson.Shiny))
            {
                int shiny = codex.ShinyFound;
                entry.Fact("Found", shiny == 1 ? "1 shiny item held so far." : shiny + " different shiny items held so far.");
                entry.Shiny = shiny > 0;
            }

            if (lesson.Kind == LessonKind.Attack && TryParseAfter(lesson.Id, out PatternId pattern))
            {
                entry.Mastered = codex.HasPerfected(pattern);
                if (entry.Mastered) entry.Fact("Perfected", "Answered without a single mistake.");

                // Who uses it: the creatures the family has met that know this move.
                foreach (var enemy in Bestiary())
                {
                    if (entry.Links.Count >= 8) break;
                    if (!codex.HasMet(enemy.Id) || !CodexKnowledge.IsListed(enemy, codex)) continue;
                    int meetings = Math.Max(1, codex.Meetings(CodexKnowledge.EnemyKey(enemy.Id)));
                    if (CodexKnowledge.Tier(meetings, CodexKnowledge.Needed(enemy)) < 3) continue;
                    foreach (var move in CodexKnowledge.Moves(enemy))
                    {
                        if (move != pattern) continue;
                        entry.Link(EnemyKey(enemy.Id));
                        break;
                    }
                }
            }
            else if (lesson.Kind == LessonKind.Room && TryParseAfter(lesson.Id, out MinigameId room))
            {
                entry.Mastered = codex.HasPerfected(room);
                if (entry.Mastered) entry.Fact("Perfected", "Cleared without a single mistake.");
            }
            else if (lesson.Kind == LessonKind.Boss && lesson.Boss.HasValue)
            {
                var enemyId = BossCatalog.Get(lesson.Boss.Value).EnemyId;
                if (codex.HasMet(enemyId)) entry.Link(EnemyKey(enemyId));
            }

            return entry;
        }

        private static bool TryParseAfter<T>(string id, out T value) where T : struct
        {
            int colon = id.IndexOf(':');
            return Enum.TryParse(colon >= 0 ? id.Substring(colon + 1) : id, out value);
        }

        /// <summary>A lesson's picture: the gesture it teaches with its kind as a badge, a mode's or rule's own icon, the secret boss's face.</summary>
        public static CodexPicture LessonPicture(Lesson lesson)
        {
            switch (lesson.Kind)
            {
                case LessonKind.Boss:
                    if (lesson.Boss.HasValue && BossCatalog.IsSecret(lesson.Boss.Value)) return CodexPicture.Wrath();
                    var boss = EnemyCatalog.Find(BossCatalog.Get(lesson.Boss ?? BossId.Galio).EnemyId);
                    return boss != null ? CodexPicture.Of(boss, UiColors.Gold) : CodexPicture.Medallion(IconId.Crown, Palette.Hex(0x4A3A22), UiColors.Gold);
                case LessonKind.Mode:
                    TryParseAfter(lesson.Id, out GameModeId mode);
                    return CodexPicture.Medallion(Lexicon.ModeIcon(mode), Palette.Hex(0x2A2240), UiColors.Gold);
                case LessonKind.Basics:
                    TryParseAfter(lesson.Id, out BasicLesson basic);
                    // Continuing a descent shows the same moving picture its card showed.
                    if (FamilyDemo.For(lesson.Picture).HasValue)
                        return CodexPicture.Demo("basics:" + lesson.Picture, BasicIcon(basic), UiColors.Gold, (ui, parent, size) => FamilyDemo.Create(ui, parent, Centre, Vector2.zero, size, lesson));
                    return CodexPicture.Medallion(BasicIcon(basic), Palette.Hex(0x2A2240), UiColors.Gold);
                case LessonKind.Gear:
                    TryParseAfter(lesson.Id, out GearLesson gear);
                    // A gear lesson's page shows the same looping picture its card showed.
                    if (GearDemo.TryFor(lesson, out var demo))
                        return CodexPicture.Demo("gear:" + demo, GearIcon(gear), UiColors.Gold, (ui, parent, size) => GearDemo.Create(ui, parent, Centre, Vector2.zero, size, demo));
                    return CodexPicture.Medallion(GearIcon(gear), Palette.Hex(0x4A3A22), UiColors.Gold);
                case LessonKind.Trait:
                    // The later elite traits show their mark in its aura colour; the older ones a mark of their own.
                    if (DenPicture.Has(lesson) && TryParseAfter(lesson.Id, out EliteTrait trait))
                        return LessonDemo(lesson, IconId.Star, DenArt.ColorOf(trait));
                    TryParseAfter(lesson.Id, out EliteTrait older);
                    return CodexPicture.Medallion(CodexShelves.TraitIcon(older), Palette.Hex(0x3A2A14), UiColors.Gift);
                case LessonKind.Event:
                    return LessonDemo(lesson, IconId.Book, UiColors.Gold);
                case LessonKind.Gene:
                    if (DenPicture.Has(lesson) && TryParseAfter(lesson.Id, out GeneId taughtGene))
                    {
                        var kind = GeneCatalog.Get(taughtGene).Kind;
                        return LessonDemo(lesson, Lexicon.KindIcon(kind), Lexicon.KindColor(kind));
                    }

                    return CodexPicture.Of(GestureDemo.For(lesson.Verb), UiColors.Gift, IconId.Gift);
                case LessonKind.Room:
                    if (RoomDemo.Has(lesson))
                        return CodexPicture.Demo("room:" + lesson.Id, IconId.Candle, UiColors.Magic, (ui, parent, size) => RoomDemo.Create(ui, parent, Centre, Vector2.zero, size, lesson));
                    return CodexPicture.Of(TryParseAfter(lesson.Id, out MinigameId sketchRoom) ? GestureDemo.ForRoom(sketchRoom) : GestureDemo.For(lesson.Verb), UiColors.Magic, IconId.Candle);
                case LessonKind.Attack:
                    // Each of the fourteen attacks has a sketch of its own, not only the gesture its verb names.
                    return CodexPicture.Of(TryParseAfter(lesson.Id, out PatternId sketch) ? GestureDemo.ForPattern(sketch) : GestureDemo.For(lesson.Verb), UiColors.Gold, IconId.Classic);
                case LessonKind.Discovery:
                    TryParseAfter(lesson.Id, out DiscoveryLesson discovery);
                    return CodexPicture.Medallion(CodexShelves.DiscoveryIcon(discovery), Palette.Hex(0x2A2240), UiColors.Gold);
                case LessonKind.Live:
                    var live = LivePicture.KindOf(lesson);
                    if (live.HasValue) return LiveDemo(live.Value);
                    return CodexPicture.Medallion(IconId.Daily, Palette.Hex(0x4A3A22), UiColors.Gold);
                case LessonKind.Family:
                    if (FamilyDemo.For(lesson.Picture).HasValue)
                        return CodexPicture.Demo("family:" + lesson.Picture, IconId.Bloodline, UiColors.Gold, (ui, parent, size) => FamilyDemo.Create(ui, parent, Centre, Vector2.zero, size, lesson));
                    return CodexPicture.Of(GestureDemo.For(lesson.Verb), UiColors.Gold, IconId.Bloodline);
                case LessonKind.Pact:
                    return PactDemo(lesson.Id == LessonCatalog.PactId(PactLesson.Bounty) ? PactVisual.Extra.Bounty : PactVisual.Extra.Sigil);
                default:
                    return CodexPicture.Of(GestureDemo.For(lesson.Verb), UiColors.Gold, IconId.Classic);
            }
        }

        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        /// <summary>A live lesson's moving picture.</summary>
        public static CodexPicture LiveDemo(LiveLesson kind) =>
            CodexPicture.Demo("live:" + kind, LivePicture.IconFor(kind), UiColors.Gold, (ui, parent, size) => LivePicture.Create(ui, parent, Centre, Vector2.zero, kind, size));

        /// <summary>The Blight sigil's, a bounty's or a trophy's moving picture.</summary>
        public static CodexPicture PactDemo(PactVisual.Extra extra) =>
            CodexPicture.Demo("pact:" + extra, extra == PactVisual.Extra.Sigil ? IconId.Blight : extra == PactVisual.Extra.Bounty ? IconId.Vault : IconId.Feats,
                extra == PactVisual.Extra.Sigil ? PactArt.Blight : UiColors.Gold, (ui, parent, size) => PactVisual.Create(ui, parent, Centre, Vector2.zero, extra, size));

        /// <summary>A pact condition's moving picture.</summary>
        public static CodexPicture PactDemo(PactConditionId id) =>
            CodexPicture.Demo("pact:" + id, PactArt.Icon(id), PactArt.Ink(id), (ui, parent, size) => PactVisual.Create(ui, parent, Centre, Vector2.zero, id, size));

        private static IconId BasicIcon(BasicLesson basic)
        {
            switch (basic)
            {
                case BasicLesson.YourTurn: return IconId.Classic;
                case BasicLesson.Stagger: return IconId.Star;
                case BasicLesson.Focus: return IconId.Focus;
                case BasicLesson.Potions: return IconId.Flask;
                case BasicLesson.FloorGate: return IconId.Escape;
                case BasicLesson.Boss: return IconId.Crown;
                case BasicLesson.Elite: return IconId.Skull;
                case BasicLesson.Continue: return IconId.Descend;
                case BasicLesson.Bulwark: return CodexShelves.AbilityIcon(AbilityId.Bulwark);
                case BasicLesson.Riposte: return CodexShelves.AbilityIcon(AbilityId.Riposte);
                case BasicLesson.Quake: return CodexShelves.AbilityIcon(AbilityId.Quake);
                case BasicLesson.Transmute: return CodexShelves.AbilityIcon(AbilityId.Transmute);
                case BasicLesson.Lullaby: return CodexShelves.AbilityIcon(AbilityId.Lullaby);
                default: return IconId.Book;
            }
        }

        private static IconId GearIcon(GearLesson gear)
        {
            switch (gear)
            {
                case GearLesson.Shrine: return IconId.Candle;
                case GearLesson.Packs: return IconId.Vault;
                case GearLesson.Durability: return IconId.Forge;
                case GearLesson.Body: return IconId.Skull;
                case GearLesson.Recovery: return IconId.Heirloom;
                case GearLesson.Equipping: return IconId.Knight;
                case GearLesson.Shiny: return IconId.Star;
                default: return IconId.Barracks;
            }
        }

        /// <summary>
        /// A den event's, a later gene's or a later elite trait's lesson: the
        /// picture its card shows (<see cref="DenPicture.ForLesson"/>), still on
        /// the tile and moving on the sheet.
        /// </summary>
        private static CodexPicture LessonDemo(Lesson lesson, IconId icon, Color ink) =>
            CodexPicture.Demo(lesson.Id, icon, ink, (ui, parent, size) => MovingPart(DenPicture.ForLesson(ui, parent, lesson, Vector2.zero, new Vector2(size, size * 0.62f))));

        /// <summary>The moving part of a den picture or a sense preview.</summary>
        private static Behaviour MovingPart(RectTransform picture)
        {
            if (picture == null) return null;
            var den = picture.GetComponent<DenPicture>();
            if (den != null) return den;
            return picture.GetComponent<SensePreview>();
        }

        private static IEnumerable<CodexEntry> Concat(IEnumerable<CodexEntry> first, IEnumerable<CodexEntry> second)
        {
            foreach (var entry in first) yield return entry;
            foreach (var entry in second) yield return entry;
        }

        // ---------- Den events ----------

        public static string EventKey(DenEventId id) => "event:" + id;

        /// <summary>
        /// The ten den events, the met ones first. A met event's page tells its
        /// story, then its choices: a choice some heir has taken is written in
        /// with what came of it (both ways for a gamble); the others stay
        /// sealed until someone tries them.
        /// </summary>
        private static IEnumerable<CodexEntry> EventEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var info in KnownFirst(DenEventCatalog.All, e => codex.Meetings(DenEventCatalog.Key(e.Id)) > 0))
            {
                int times = codex.Meetings(DenEventCatalog.Key(info.Id));
                var id = info.Id;
                var tint = DenArt.ColorOf(id);
                var picture = CodexPicture.Demo("event:" + id, IconId.Book, tint,
                    (ui, parent, size) => DenPicture.Event(ui, parent, id, Centre, Vector2.zero, new Vector2(size, size * 0.8f)));
                if (times <= 0)
                {
                    var sealedEntry = new CodexEntry(EventKey(id), "Sealed event", false, picture) { Kicker = "DEN EVENT" };
                    sealedEntry.Fact("Sealed", "Somewhere below, the den offers a choice.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(EventKey(id), info.Title, true, picture) { Kicker = "MET " + times + (times == 1 ? " TIME" : " TIMES") };
                var story = new System.Text.StringBuilder();
                foreach (var line in info.Story)
                {
                    if (story.Length > 0) story.Append(' ');
                    story.Append(line.Replace("{kin}", "Some delver never came back for it.").Replace("{shade}", "someone you knew"));
                }

                entry.Fact("Story", story.ToString());
                int tried = 0;
                for (int i = 0; i < info.Choices.Count; i++)
                {
                    var choice = info.Choices[i];
                    if (codex.Meetings(DenEventCatalog.Key(id, i)) <= 0)
                    {
                        entry.Fact("Choice " + (i + 1), "Nobody has tried it yet.", true);
                        continue;
                    }

                    tried++;
                    string text = choice.WonText;
                    if (choice.IsRisky && !string.IsNullOrEmpty(choice.LostText) && choice.LostText != choice.WonText) text += " Or: " + choice.LostText;
                    entry.Fact(choice.Label, text);
                }

                entry.Mastered = tried == info.Choices.Count;
                LinkLesson(family, entry, DenLessons.Events);
                yield return entry;
            }
        }

        // ---------- Gear found ----------

        public static string GearKey(string baseId) => "gear:" + baseId;

        /// <summary>What a page says of gear the family has never held.</summary>
        public const string UnfoundGear = "Never held. The den drops it, the shrine gives it, a pack may hold it.";

        /// <summary>
        /// Every base item, slot by slot: its picture in the colour of the best
        /// rarity the family has held, and its five rarities, each in its own
        /// colour once held and dim until then. A base never held is a dark
        /// silhouette of its shape with no name.
        /// </summary>
        private static IEnumerable<CodexEntry> GearEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var slot in GearSlots.All)
            {
                foreach (var info in GearCatalog.For(slot)) yield return GearEntry(family, info);
            }
        }

        /// <summary>How many rarities of <paramref name="info"/> the family has held, and the best of them (-1 for none).</summary>
        public static int GearHeld(Codex codex, GearBaseInfo info, out int best)
        {
            int held = 0;
            best = -1;
            for (int r = 0; r < GearRarities.Count; r++)
            {
                if (!codex.HasFoundGear(GearItem.KeyOf(info.Id, (GearRarity)r))) continue;
                held++;
                best = r;
            }

            return held;
        }

        private static CodexEntry GearEntry(Progression family, GearBaseInfo info)
        {
            var codex = family.Codex;
            int held = GearHeld(codex, info, out int best);
            string slot = GearUi.SlotName(info.Slot);
            var icon = GearUi.IconOf(info);
            if (held == 0)
            {
                // A base never held is its own model's dark silhouette.
                var sealedEntry = new CodexEntry(GearKey(info.Id), "Unfound " + slot.ToLowerInvariant(), false,
                    CodexPicture.Gear(info, GearRarity.Common, icon, Palette.Hex(0x4A4058))) { Kicker = slot.ToUpperInvariant() };
                sealedEntry.Fact("Sealed", UnfoundGear, true);
                return sealedEntry;
            }

            var colour = GearUi.RarityColor((GearRarity)best);
            var rarities = new System.Text.StringBuilder();
            for (int r = 0; r < GearRarities.Count; r++)
            {
                var rarity = (GearRarity)r;
                if (r > 0) rarities.Append("  \u00B7  ");
                bool has = codex.HasFoundGear(GearItem.KeyOf(info.Id, rarity));
                rarities.Append(has ? GearUi.Tinted(GearUi.RarityName(rarity), Color.Lerp(GearUi.RarityColor(rarity), Color.white, 0.2f)) : "<color=#5A5068>" + GearUi.RarityName(rarity) + "</color>");
            }

            var entry = new CodexEntry(GearKey(info.Id), info.Name, true,
                CodexPicture.Gear(info, (GearRarity)best, icon, Color.Lerp(colour, Color.white, 0.35f)))
            {
                Kicker = slot.ToUpperInvariant() + "  \u00B7  " + held + " OF " + GearRarities.Count,
            };
            entry.Fact("Held", rarities.ToString());
            var shiny = new System.Text.StringBuilder();
            for (int r = 0; r < GearRarities.Count; r++)
            {
                if (!codex.HasFoundGear(GearItem.KeyOf(info.Id, (GearRarity)r, true))) continue;
                if (shiny.Length > 0) shiny.Append("  \u00B7  ");
                shiny.Append(GearUi.Tinted("Shiny " + GearUi.RarityName((GearRarity)r), GearUi.ShinyColour));
            }

            if (shiny.Length > 0)
            {
                entry.Shiny = true;
                entry.Fact("Shiny", shiny.ToString());
                LinkLesson(family, entry, LessonCatalog.For(GearLesson.Shiny));
            }

            if (!string.IsNullOrEmpty(info.PerkName)) entry.Fact(info.PerkName, info.PerkText);
            entry.Mastered = held == GearRarities.Count;
            LinkLesson(family, entry, LessonCatalog.For(GearLesson.Equipping));
            return entry;
        }

        // ---------- The house and the pact ----------

        public static string HouseKey(string page) => "house:" + page;

        public static string PactKey(string page) => "pact:" + page;

        public static string PactKey(PactConditionId id) => "pact:" + id;

        /// <summary>
        /// The house's side of the Codex: House Rank and its perks, the rule of
        /// the day and every rule there is, this week's theme and the season,
        /// Sigils and the wardrobe, the two kinds of board and the Hearth. Each
        /// page has the moving picture its lesson uses and links to that lesson.
        /// </summary>
        private static IEnumerable<CodexEntry> HouseEntries(Progression family)
        {
            var live = family.Live;
            int rank = live.Rank;
            var (into, need) = live.RankProgress;
            var entry = HousePage(family, "rank", "House Rank " + rank, LiveLesson.Rank, rank >= GaliosDen.Core.Live.RankCurve.MaxRank ? "TOP RANK" : into + " / " + need + " RENOWN");
            entry.Fact("Renown", rank >= GaliosDen.Core.Live.RankCurve.MaxRank ? "The top rank: " + live.Renown + " renown." : into + " of the " + need + " renown the next rank needs.");
            foreach (int r in new[] { GaliosDen.Core.Live.RankPerks.FirstHeartRank, GaliosDen.Core.Live.RankPerks.FocusRank, GaliosDen.Core.Live.RankPerks.SecondHeartRank, GaliosDen.Core.Live.RankPerks.FlaskRank })
            {
                bool has = rank >= r;
                entry.Fact("Rank " + r, GaliosDen.Core.Live.RankPerks.PerkAt(r) + (has ? "." : " (sealed)."), !has);
            }

            entry.Fact("Fair", "Perks never apply in the Daily Den, so its board stays fair.");
            yield return entry;

            var rule = live.Mutator;
            entry = HousePage(family, "rules", "Rules of the Day", LiveLesson.Mutator, GaliosDen.Core.Live.Mutators.All.Count + " RULES");
            entry.Fact("Today", rule.Name + ". " + rule.Rule);
            foreach (var m in GaliosDen.Core.Live.Mutators.All)
            {
                if (m.Id != rule.Id) entry.Fact(m.Name, m.Rule);
            }

            yield return entry;

            var theme = live.Theme;
            var season = live.Season;
            entry = HousePage(family, "theme", theme.Name, LiveLesson.Today, "THIS WEEK");
            entry.Fact("This week", theme.Line);
            entry.Fact("Season", season.Name + ": " + (season.LastDay - live.Day + 1) + " days left.");
            entry.Link(LessonKey(LessonCatalog.For(LiveLesson.Deeds)));
            yield return entry;

            int owned = 0, looks = 0;
            foreach (var row in GaliosDen.Core.Live.CosmeticCatalog.All)
                if (row.Source != GaliosDen.Core.Live.CosmeticSource.Starter) looks++;
            foreach (var id in live.Wardrobe.Owned)
                if (GaliosDen.Core.Live.CosmeticCatalog.Get(id)?.Source != GaliosDen.Core.Live.CosmeticSource.Starter) owned++;
            entry = HousePage(family, "sigils", live.Sigils + " Sigils", LiveLesson.Wardrobe, owned + " OF " + looks + " LOOKS");
            entry.Fact("Sigils", "They come from deeds, the Hearth and House Rank, never from a shop.");
            entry.Fact("Looks", "They buy crests, cloaks, trails, titles and Hall ornaments: looks only. " + owned + " of " + looks + " owned.");
            yield return entry;

            entry = HousePage(family, "boards", "Fair and Open Boards", LiveLesson.Boards, "BOARDS");
            entry.Fact("Fair", "The Daily Den. The same heir, den and rule for everyone; no manor, gear or perks.");
            entry.Fact("Open", "Class, week and season boards, from real Bloodline runs with everything the family has built.");
            entry.Fact("Online", "Your best on each board is shared with other players: your house name and the run's score, floor and Blight. Nothing else.");
            entry.Fact("Rivals", "Rival houses of Gabalio's Den fill a board until enough players arrive. Without a connection, the board shows this device only.");
            entry.Fact("Off", family.OnlineBoards ? "Settings > Online boards turns sharing off; then nothing is sent or fetched." : "Online boards are off in Settings: nothing is sent or fetched.");
            yield return entry;

            entry = HousePage(family, "hearth", "The Hearth", LiveLesson.Hearth, "STREAK " + live.Hearth.ShownStreak(live.Day));
            entry.Fact("Gifts", "A gift a day, " + GaliosDen.Core.Live.HearthCalendar.Days + " in a round.");
            entry.Fact("Best", "Best streak: " + live.Hearth.BestStreak + (live.Hearth.BestStreak == 1 ? " day." : " days."));
            entry.Fact("Missed", "One missed day a week is forgiven; a longer gap halves the streak, never resets it.");
            yield return entry;
        }

        private static CodexEntry HousePage(Progression family, string page, string name, LiveLesson picture, string kicker)
        {
            var entry = new CodexEntry(HouseKey(page), name, true, LiveDemo(picture)) { Kicker = kicker };
            var lesson = LessonCatalog.For(picture);
            if (Readable(family, lesson)) entry.Link(LessonKey(lesson));
            return entry;
        }

        /// <summary>The pact's lessons, then the Blight sigil, the bounties and the trophies; sealed until the Bone Colossus falls.</summary>
        private static IEnumerable<CodexEntry> PactEntries(Progression family)
        {
            foreach (var entry in LessonEntries(family, LessonKind.Pact)) yield return entry;

            var book = family.Pact;
            bool open = family.PactOpen;
            var sigil = new CodexEntry(PactKey("sigil"), open ? "The Blight Sigil" : "Sealed pact", open, PactDemo(PactVisual.Extra.Sigil))
            {
                Kicker = open ? "HIGHEST BLIGHT " + book.HighestBlight : "BEAT THE BONE COLOSSUS TO OPEN",
            };
            if (open)
            {
                sigil.Fact("Blight", "Every condition sworn adds its points to the run's Blight.");
                sigil.Fact("Pays", "Higher Blight pays up to +35% gold, rarer loot and a higher score; past your skill, it costs more than it pays.");
                sigil.Fact("Highest", "Highest Blight so far: " + book.HighestBlight + " of " + family.MaxBlight + " open now.");
                LinkLessonKey(family, sigil, LessonCatalog.For(PactLesson.Opened));
                LinkLessonKey(family, sigil, LessonCatalog.For(PactLesson.Blight));
            }
            else
            {
                sigil.Fact("Sealed", "Beat the Bone Colossus (floor 9) to open the Pact of Damnation above the DESCEND button.", true);
            }

            yield return sigil;

            var bounty = new CodexEntry(PactKey("bounties"), open ? "Bounties" : "Sealed", open, PactDemo(PactVisual.Extra.Bounty))
            {
                Kicker = open ? book.ClaimedKeys.Count + " CLAIMED" : "BOUNTIES",
            };
            if (open)
            {
                bounty.Fact("Pays", "Fell a boss in a Bloodline run at Blight 2, 4, 6 and on: it pays gold and shards once for each threshold.");
                bounty.Fact("Again", "Raise the Blight and every boss pays again. " + book.ClaimedKeys.Count + " claimed so far.");
                LinkLessonKey(family, bounty, LessonCatalog.For(PactLesson.Bounty));
            }
            else
            {
                bounty.Fact("Sealed", "Opens with the pact: beat the Bone Colossus to open it.", true);
            }

            yield return bounty;

            var trophy = new CodexEntry(PactKey("trophies"), open ? "Trophies" : "Sealed", open, PactDemo(PactVisual.Extra.Trophy))
            {
                Kicker = open ? book.MilestoneIds.Count + " OF " + Core.Meta.PactRules.AllMilestones.Count + " TITLES" : "TROPHIES",
            };
            if (open)
            {
                trophy.Fact("Titles", "Fell a boss at a Blight to earn its title.");
                foreach (var milestone in Core.Meta.PactRules.AllMilestones)
                {
                    bool reached = book.HasMilestone(milestone);
                    trophy.Fact("Blight " + milestone.Blight, reached ? milestone.Title + "." : "Sealed.", !reached);
                }
            }
            else
            {
                trophy.Fact("Sealed", "Opens with the pact: beat the Bone Colossus to open it.", true);
            }

            yield return trophy;
        }

        /// <summary>Every pact condition with its moving picture and all its ranks; sealed until the boss that unlocks it falls.</summary>
        private static IEnumerable<CodexEntry> PactConditionEntries(Progression family)
        {
            foreach (var condition in PactCatalog.All)
            {
                bool unlocked = family.IsPactUnlocked(condition.Id);
                string boss = PactArt.BossName(condition.UnlockedBy);
                var picture = PactDemo(condition.Id);
                if (!unlocked)
                {
                    var sealedEntry = new CodexEntry(PactKey(condition.Id), "Sealed condition", false, picture) { Kicker = "PACT CONDITION" };
                    sealedEntry.Fact("Sealed", family.PactOpen ? "Fell " + boss + " to unlock it." : "Beat the Bone Colossus to open the pact.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(PactKey(condition.Id), condition.Name, true, picture)
                {
                    Kicker = "SWORN AFTER " + boss.ToUpperInvariant() + "  ·  " + condition.MaxPoints + " BLIGHT",
                };
                entry.Fact(null, "<i>" + condition.Flavor + "</i>");
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    entry.Fact(condition.MaxRank > 1 ? "Rank " + Lexicon.Roman(rank) : "Rule", condition.RuleAt(rank) + " (" + condition.PointsAt(rank) + " Blight)");
                }

                var bossEnemy = BossCatalog.Get(condition.UnlockedBy).EnemyId;
                if (family.Codex.HasMet(bossEnemy)) entry.Link(EnemyKey(bossEnemy));
                entry.Link(PactKey("sigil"));
                yield return entry;
            }
        }

        private static void LinkLessonKey(Progression family, CodexEntry entry, Lesson lesson)
        {
            if (lesson != null && Readable(family, lesson)) entry.Link(LessonKey(lesson));
        }

        // ---------- Genes, combos, heirlooms ----------

        private static IEnumerable<CodexEntry> GeneEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var gene in KnownFirst(GeneCatalog.All, g => codex.HasSeen(g.Id)))
            {
                bool known = codex.HasSeen(gene.Id);
                var color = Lexicon.KindColor(gene.Kind);
                string kind = Lexicon.KindName(gene.Kind);
                var picture = CodexPicture.Heir(new[] { gene.Id }, Lexicon.KindIcon(gene.Kind), color);
                if (!known)
                {
                    var sealedEntry = new CodexEntry(GeneKey(gene.Id), "Unknown " + kind.ToLowerInvariant(), false, picture) { Kicker = kind.ToUpperInvariant() };
                    sealedEntry.Fact("Sealed", "Born to some heir, some day. A " + kind.ToLowerInvariant() + ": " + Lexicon.KindHint(gene.Kind) + ".", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(GeneKey(gene.Id), gene.Name, true, picture) { Kicker = string.IsNullOrEmpty(gene.Epithet) ? kind.ToUpperInvariant() : kind.ToUpperInvariant() + "  \u00B7  " + gene.Epithet.ToUpperInvariant() };
                entry.Fact("Does", gene.EffectText);
                if (!string.IsNullOrEmpty(gene.LookText)) entry.Fact("Looks", gene.LookText);
                var excluded = gene.Excludes;
                if (excluded.Count > 0)
                {
                    var names = new List<string>();
                    foreach (var other in excluded) names.Add(GeneCatalog.Get(other).Name);
                    entry.Fact("Never with", string.Join(", ", names) + ".");
                }

                AddFirstSeen(family, entry, codex.FirstSeenBy(gene.Id));
                foreach (var combo in GeneComboCatalog.All)
                {
                    if (combo.Genes.Has(gene.Id) && codex.HasSeen(combo.Id)) entry.Link(ComboKey(combo.Id));
                }

                yield return entry;
            }
        }

        private static IEnumerable<CodexEntry> ComboEntries(Progression family)
        {
            var codex = family.Codex;
            foreach (var combo in KnownFirst(GeneComboCatalog.All, c => codex.HasSeen(c.Id)))
            {
                bool known = codex.HasSeen(combo.Id);
                var picture = CodexPicture.Heir(new[] { combo.Genes.First, combo.Genes.Second }, IconId.Combo, UiColors.Magic);
                if (!known)
                {
                    var sealedEntry = new CodexEntry(ComboKey(combo.Id), "Sealed combo", false, picture) { Kicker = "COMBO" };
                    sealedEntry.Fact("Sealed", "Two genes in one heir make something new.", true);
                    yield return sealedEntry;
                    continue;
                }

                var first = GeneCatalog.Get(combo.Genes.First);
                var second = GeneCatalog.Get(combo.Genes.Second);
                var entry = new CodexEntry(ComboKey(combo.Id), combo.Name, true, picture) { Kicker = "COMBO" };
                entry.Fact("Genes", first.Name + " and " + second.Name + " in one heir.");
                entry.Fact("Does", combo.BonusText);
                AddFirstSeen(family, entry, codex.FirstSeenBy(combo.Id));
                entry.Link(GeneKey(first.Id));
                entry.Link(GeneKey(second.Id));
                yield return entry;
            }
        }

        private static IEnumerable<CodexEntry> HeirloomEntries(Progression family)
        {
            foreach (var heirloom in HeirloomCatalog.All)
            {
                bool known = family.Heirlooms.Has(heirloom.Id);
                var boss = BossCatalog.Get(heirloom.Source);
                var picture = CodexPicture.Medallion(CodexShelves.HeirloomIcon(heirloom.Id), known ? Palette.Hex(0x4A3A22) : UiColors.ObsidianRow, known ? UiColors.Gold : UiColors.Faint);
                if (!known)
                {
                    var sealedEntry = new CodexEntry(HeirloomKey(heirloom.Id), "Sealed", false, picture) { Kicker = "HEIRLOOM" };
                    sealedEntry.Fact("Sealed", "Beat " + boss.Name + " to claim it.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(HeirloomKey(heirloom.Id), heirloom.Name, true, picture) { Kicker = "HEIRLOOM FROM " + boss.Name.ToUpperInvariant() };
                entry.Fact("Does", heirloom.EffectText);
                entry.Fact("From", boss.Name + ", the first time it falls.");
                AddFirstSeen(family, entry, family.Heirlooms.FoundBy(heirloom.Id), "Won by");
                if (family.Codex.HasMet(boss.EnemyId)) entry.Link(EnemyKey(boss.EnemyId));
                yield return entry;
            }
        }

        private static void AddFirstSeen(Progression family, CodexEntry entry, int? heirId, string label = "First seen")
        {
            if (!heirId.HasValue || heirId.Value == Codex.NoHeir) return;
            if (family.Bloodline.TryGet(heirId.Value, out var heir)) entry.Fact(label, heir.Title + ".");
        }

        private static List<T> KnownFirst<T>(IReadOnlyList<T> all, Func<T, bool> known)
        {
            var list = new List<T>(all.Count);
            foreach (var item in all)
                if (known(item)) list.Add(item);
            foreach (var item in all)
                if (!known(item)) list.Add(item);
            return list;
        }

        /// <summary>"THE BONE COLOSSUS" as "The Bone Colossus".</summary>
        public static string TitleCase(string name)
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
