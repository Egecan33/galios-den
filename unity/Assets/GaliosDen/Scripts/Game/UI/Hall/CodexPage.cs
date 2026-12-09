using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex: what the family has learned. Five shelves: the guide (every
    /// rule, attack, trait and room met so far, with its gesture drawn beside
    /// it), genes, combos, heirlooms and the bestiary, where each enemy gives
    /// up more about itself every time it is met. Unseen entries stay sealed
    /// with a hint of their kind so there is always something left to find.
    /// The secret boss is the exception: his lesson and his bestiary entry
    /// have no row until he has been met, and then both show his picture.
    /// </summary>
    public sealed class CodexPage : HallPage
    {
        private enum Shelf
        {
            Guide,
            Genes,
            Combos,
            Heirlooms,
            Bestiary,
            House,
            Pact,
        }

        private static readonly string[] ShelfNames = { "Guide", "Genes", "Combos", "Heirlooms", "Bestiary", "House", "Pact" };
        private static readonly string[] KindNames = { "BASICS", "ATTACK", "ELITE TRAIT", "ROOM", "MODE", "GEAR", "BOSS", "TODAY", "PACT" };

        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _count;
        private readonly CarvedButton[] _shelves = new CarvedButton[7];
        private readonly List<EntryRow> _rows = new List<EntryRow>();
        private Shelf _shelf = Shelf.Guide;
        private int _signature = -1;

        protected override void Build()
        {
            // Seven shelves share the 1080 width: narrower buttons, labels shrink to fit.
            float width = 138f;
            for (int i = 0; i < _shelves.Length; i++)
            {
                var shelf = (Shelf)i;
                _shelves[i] = Ui.Chrome.Button(Root, ShelfNames[i], ShelfNames[i].ToUpperInvariant(), new Vector2(0.5f, 1f), new Vector2((i - (_shelves.Length - 1) * 0.5f) * (width + 6f), -40), new Vector2(width, 96),
                    ButtonKind.Secondary, () => Pick(shelf));
                _shelves[i].Label.enableAutoSizing = true;
                _shelves[i].Label.fontSizeMin = 18;
            }

            _count = Ui.Type.Text(Root, "Count", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(900, 34));
            _count.fontSize = 25;
            _count.color = TypeKit.Parchment;
            _scroll = UiKit.Scroll(Root, "Entries", new Vector4(0, 0, 0, 136), out _content);
        }

        private void Pick(Shelf shelf)
        {
            if (shelf == _shelf) return;
            Ui.Play(UiCue.Tab);
            _shelf = shelf;
            _signature = -1;
            Refresh();
            Shown();
        }

        public override void Refresh()
        {
            if (Family == null) return;
            for (int i = 0; i < _shelves.Length; i++) _shelves[i].SetFace(i == (int)_shelf ? Palette.Hex(0x4A3A22) : Palette.Hex(0x2C2337));

            var codex = Family.Codex;
            int meetings = 0;
            foreach (var pair in codex.AllMeetings) meetings += pair.Value;
            var house = Family.Live;
            int signature = (int)_shelf * 100000 + (_shelf == Shelf.House ? house.Renown * 31 + house.Sigils * 17 + house.Day * 7 + house.Wardrobe.Owned.Count * 3 : 0) + codex.Genes.Count * 1000 + codex.Combos.Count * 100 + codex.Heirlooms.Count * 10 + codex.Enemies.Count
                + codex.Lessons.Count * 7919 + meetings * 104729 + Family.MaxBlight * 13 + Family.Pact.MilestoneIds.Count * 17 + Family.Pact.ClaimedKeys.Count * 31;
            if (signature == _signature) return;
            _signature = signature;

            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            float y = 4f;
            switch (_shelf)
            {
                case Shelf.Guide:
                {
                    int read = 0;
                    var lessons = CodexKnowledge.ListedLessons(codex);
                    foreach (var lesson in lessons)
                    {
                        bool known = Family.HasLearned(lesson);
                        if (known) read++;
                        string kind = KindNames[(int)lesson.Kind];
                        var row = Add(ref y, known ? IconId.Codex : IconId.Lock, known ? Palette.Hex(0x2A2240) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? lesson.Title : "Sealed " + kind.ToLowerInvariant(),
                            known ? kind + "  ·  " + lesson.Verb : kind,
                            known ? string.Join(" ", lesson.Lines) : "Meet it in the den and it is explained here.", known, known ? 132f : 0f);
                        if (!known) continue;
                        // A lesson shows its gesture; the secret boss's shows him; live and pact lessons and rooms with a game of their own show their own pictures.
                        var live = LivePicture.KindOf(lesson);
                        if (IsSecret(lesson.Boss)) WrathPortrait.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), 112f);
                        else if (live.HasValue) LivePicture.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), live.Value, 110f);
                        else if (lesson.Kind == LessonKind.Pact)
                        {
                            var picture = lesson.Id == LessonCatalog.PactId(PactLesson.Bounty) ? PactVisual.Extra.Bounty : PactVisual.Extra.Sigil;
                            PactVisual.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), picture);
                        }
                        else if (RoomDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), 110f, lesson) == null)
                            GestureDemo.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), GestureDemo.For(lesson.Verb), UiColors.Gold);
                    }

                    _count.text = $"{read} of {lessons.Count} lessons learned in the den";
                    break;
                }

                case Shelf.Genes:
                {
                    int seen = 0;
                    foreach (var gene in KnownFirst(GeneCatalog.All, g => codex.HasSeen(g.Id)))
                    {
                        bool known = codex.HasSeen(gene.Id);
                        if (known) seen++;
                        var color = Lexicon.KindColor(gene.Kind);
                        y = Add(y, known ? Lexicon.KindIcon(gene.Kind) : IconId.Lock, known ? Color.Lerp(color, Color.black, 0.55f) : Palette.Hex(0x1A1422), known ? color : TypeKit.Faint,
                            known ? gene.Name : "Unknown " + Lexicon.KindName(gene.Kind).ToLowerInvariant(),
                            Lexicon.KindName(gene.Kind).ToUpperInvariant(),
                            known ? gene.EffectText : "Born to some heir, some day.", known);
                    }

                    _count.text = $"{seen} of {GeneCatalog.All.Count} genes seen in the family";
                    break;
                }

                case Shelf.Combos:
                {
                    int seen = 0;
                    foreach (var combo in KnownFirst(GeneComboCatalog.All, c => codex.HasSeen(c.Id)))
                    {
                        bool known = codex.HasSeen(combo.Id);
                        if (known) seen++;
                        string pair = GeneCatalog.Get(combo.Genes.First).Name + " + " + GeneCatalog.Get(combo.Genes.Second).Name;
                        y = Add(y, known ? IconId.Combo : IconId.Lock, known ? Palette.Hex(0x163C3A) : Palette.Hex(0x1A1422), known ? UiColors.Magic : TypeKit.Faint,
                            known ? combo.Name : "Sealed combo", known ? "COMBO" : string.Empty,
                            known ? pair + ": " + combo.BonusText : "Two genes in one heir make something new.", known);
                    }

                    _count.text = $"{seen} of {GeneComboCatalog.All.Count} combos found";
                    break;
                }

                case Shelf.Heirlooms:
                {
                    int found = 0;
                    foreach (var heirloom in HeirloomCatalog.All)
                    {
                        bool known = Family.Heirlooms.Has(heirloom.Id);
                        if (known) found++;
                        string boss = BossCatalog.Get(heirloom.Source).Name;
                        y = Add(y, known ? IconId.Heirloom : IconId.Lock, known ? Palette.Hex(0x4A3A22) : Palette.Hex(0x1A1422), known ? UiColors.Gold : TypeKit.Faint,
                            known ? heirloom.Name : "Sealed heirloom", "FROM " + boss.ToUpperInvariant(),
                            known ? heirloom.EffectText : $"Beat {boss} to claim it.", known);
                    }

                    _count.text = $"{found} of {HeirloomCatalog.All.Count} heirlooms in the family vault";
                    break;
                }

                case Shelf.House:
                    y = HouseShelf(y);
                    break;

                case Shelf.Pact:
                    y = AddPact(y);
                    break;

                default:
                {
                    int met = 0, total = 0;
                    foreach (var enemy in EnemyCatalog.All()) y = AddEnemy(y, enemy, codex, ref met, ref total);
                    foreach (var enemy in DenRoster.NewEnemies) y = AddEnemy(y, enemy, codex, ref met, ref total);
                    _count.text = $"{met} of {total} creatures met";
                    break;
                }
            }

            _content.sizeDelta = new Vector2(0, y + 16f);
        }

        /// <summary>
        /// The house's side of the Codex: House Rank and its perks, the rule
        /// of the day and every rule there is, this week's theme, the season,
        /// Sigils and the wardrobe, and the two kinds of board. Each row has
        /// the moving picture its lesson uses.
        /// </summary>
        private float HouseShelf(float y)
        {
            var live = Family.Live;
            int rank = live.Rank;
            var (into, need) = live.RankProgress;
            var perks = new System.Text.StringBuilder();
            foreach (int r in new[] { Core.Live.RankPerks.FirstHeartRank, Core.Live.RankPerks.FocusRank, Core.Live.RankPerks.SecondHeartRank, Core.Live.RankPerks.FlaskRank })
            {
                bool has = rank >= r;
                perks.Append(has ? "<color=#E8C467>" : "<color=#6E6280>").Append("Rank ").Append(r).Append(": ").Append(Core.Live.RankPerks.PerkAt(r)).Append(has ? "" : " (sealed)").Append("</color>\n");
            }

            perks.Append("Perks never apply in the Daily Den, so its board stays fair.");
            y = HouseRow(y, IconId.Laurel, Core.Meta.LiveLesson.Rank, "House Rank " + rank, rank >= Core.Live.RankCurve.MaxRank ? "TOP RANK" : $"{into} / {need} RENOWN", perks.ToString());

            var rule = live.Mutator;
            var rules = new System.Text.StringBuilder();
            rules.Append("<b>Today: ").Append(rule.Name).Append(".</b> ").Append(rule.Rule).Append('\n');
            foreach (var m in Core.Live.Mutators.All)
            {
                if (m.Id == rule.Id) continue;
                rules.Append("<color=#B8AE9C>").Append(m.Name).Append(": ").Append(m.Rule).Append("</color>\n");
            }

            y = HouseRow(y, IconId.Twist, Core.Meta.LiveLesson.Mutator, "Rules of the Day", Core.Live.Mutators.All.Count + " RULES", rules.ToString().TrimEnd());

            var theme = live.Theme;
            var season = live.Season;
            y = HouseRow(y, IconId.Daily, Core.Meta.LiveLesson.Today, theme.Name, "THIS WEEK",
                theme.Line + $"\n{season.Name}: {season.LastDay - live.Day + 1} days left.");

            int owned = 0;
            foreach (var id in live.Wardrobe.Owned) if (Core.Live.CosmeticCatalog.Get(id)?.Source != Core.Live.CosmeticSource.Starter) owned++;
            y = HouseRow(y, IconId.Sigil, Core.Meta.LiveLesson.Wardrobe, live.Sigils + " Sigils", $"{owned} OF {Core.Live.CosmeticCatalog.All.Count - StarterCount()} LOOKS",
                "Sigils come from deeds, the Hearth and House Rank, never from a shop. They buy crests, cloaks, trails, titles and Hall ornaments: looks only.");

            y = HouseRow(y, IconId.Podium, Core.Meta.LiveLesson.Boards, "Fair and Open Boards", "BOARDS",
                "<b>Fair:</b> the Daily Den. The same heir, den and rule for everyone; no manor, gear or perks.\n<b>Open:</b> class, week and season boards, from real Bloodline runs with everything the family has built.");
            y = HouseRow(y, IconId.Flame, Core.Meta.LiveLesson.Hearth, "The Hearth", $"STREAK {live.Hearth.ShownStreak(live.Day)}",
                $"A gift a day, 28 in a round. Best streak: {live.Hearth.BestStreak} days. One missed day a week is forgiven; a longer gap halves the streak, never resets it.");
            _count.text = "Your house: rank, rules, looks and boards";
            return y;
        }

        private static int StarterCount()
        {
            int n = 0;
            foreach (var row in Core.Live.CosmeticCatalog.All) if (row.Source == Core.Live.CosmeticSource.Starter) n++;
            return n;
        }

        private float HouseRow(float y, IconId icon, Core.Meta.LiveLesson picture, string title, string kicker, string body)
        {
            var row = Add(ref y, icon, Palette.Hex(0x4A3A22), UiColors.Gold, title, kicker, body, true, 132f);
            LivePicture.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), picture, 110f);
            return y;
        }

        /// <summary>
        /// The pact's shelf: the Blight sigil, the bounties and the trophies,
        /// then every condition with its moving picture and all its ranks.
        /// A condition stays sealed until the boss that unlocks it falls.
        /// </summary>
        private float AddPact(float y)
        {
            var book = Family.Pact;
            bool open = Family.PactOpen;
            var sigil = Add(ref y, open ? IconId.Blight : IconId.Lock, open ? PactArt.Face : Palette.Hex(0x1A1422), open ? PactArt.Blight : TypeKit.Faint,
                open ? "The Blight sigil" : "Sealed pact", open ? "HIGHEST BLIGHT " + book.HighestBlight : "FELL GABALIO TO OPEN IT",
                open
                    ? "Every condition sworn adds its points to the run's Blight. Higher Blight pays up to +35% gold, rarer loot and a higher score; past your skill, it costs more than it pays."
                    : "When Gabalio falls, the Pact of Damnation opens above the DESCEND button.", open, open ? 132f : 0f);
            if (open) PactVisual.Create(Ui, sigil.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), PactVisual.Extra.Sigil);

            if (open)
            {
                var bounty = Add(ref y, IconId.Vault, Palette.Hex(0x4A3A22), UiColors.Gold, "Bounties", book.ClaimedKeys.Count + " CLAIMED",
                    "Fell a boss in a Bloodline run at Blight 2, 4, 6 and on: it pays gold and shards once for each threshold. Raise the Blight and every boss pays again.", true, 132f);
                PactVisual.Create(Ui, bounty.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), PactVisual.Extra.Bounty);

                var titles = new List<string>();
                foreach (var milestone in PactRules.AllMilestones)
                {
                    bool reached = book.HasMilestone(milestone);
                    titles.Add(reached ? $"<b>{milestone.Title}</b> (Blight {milestone.Blight})" : $"<color=#6E6280>Sealed (Blight {milestone.Blight})</color>");
                }

                var trophy = Add(ref y, IconId.Feats, Palette.Hex(0x4A3A22), UiColors.Gold, "Trophies and titles", book.MilestoneIds.Count + " OF " + PactRules.AllMilestones.Count,
                    "Fell a boss at a Blight to earn its title: " + string.Join(", ", titles) + ".", true, 132f);
                PactVisual.Create(Ui, trophy.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), PactVisual.Extra.Trophy);
            }

            int known = 0;
            foreach (var condition in PactCatalog.All)
            {
                bool unlocked = Family.IsPactUnlocked(condition.Id);
                if (unlocked) known++;
                string boss = PactArt.BossName(condition.UnlockedBy);
                var ink = PactArt.Ink(condition.Id);
                var ranks = new List<string>();
                for (int rank = 1; rank <= condition.MaxRank; rank++)
                {
                    ranks.Add((condition.MaxRank > 1 ? "<b>" + Lexicon.Roman(rank) + ".</b> " : string.Empty) + condition.RuleAt(rank) + " (" + condition.PointsAt(rank) + ")");
                }

                var row = Add(ref y, unlocked ? PactArt.Icon(condition.Id) : IconId.Lock, unlocked ? Color.Lerp(ink, Color.black, 0.6f) : Palette.Hex(0x1A1422), unlocked ? ink : TypeKit.Faint,
                    unlocked ? condition.Name : "Sealed condition",
                    unlocked ? "SWORN AFTER " + boss.ToUpperInvariant() + "  ·  " + condition.MaxPoints + " BLIGHT" : "SEALED",
                    unlocked ? "<i>" + condition.Flavor + "</i>\n" + string.Join("\n", ranks) : "Fell " + boss + " to unlock it.", unlocked, unlocked ? 132f : 0f);
                if (unlocked) PactVisual.Create(Ui, row.Rect, new Vector2(1f, 1f), new Vector2(-84f, -68f), condition.Id);
            }

            _count.text = $"{known} of {PactCatalog.Count} pact conditions unlocked";
            return y;
        }

        private static List<T> KnownFirst<T>(IReadOnlyList<T> all, System.Func<T, bool> known)
        {
            var list = new List<T>(all.Count);
            foreach (var item in all) if (known(item)) list.Add(item);
            foreach (var item in all) if (!known(item)) list.Add(item);
            return list;
        }

        private float AddEnemy(float y, EnemyDefinition enemy, Codex codex, ref int met, ref int total)
        {
            // The secret boss has no row, sealed or not, and no place in the count until he has been met.
            if (!CodexKnowledge.IsListed(enemy, codex)) return y;
            total++;
            bool known = codex.HasMet(enemy.Id);
            if (known) met++;
            if (!known)
            {
                return Add(y, IconId.Lock, Palette.Hex(0x1A1422), TypeKit.Faint, "Unmet", string.Empty, "Somewhere below.", false);
            }

            // Every meeting teaches more: a family that met it before the Codex kept count still knows its face.
            int needed = CodexKnowledge.Needed(enemy);
            int meetings = Math.Max(1, codex.Meetings(CodexKnowledge.EnemyKey(enemy.Id)));
            int tier = CodexKnowledge.Tier(meetings, needed);
            var lines = new List<string>();
            foreach (var fact in CodexKnowledge.Facts(enemy, meetings))
            {
                if (fact.Known) lines.Add("<b>" + fact.Label + ".</b> " + fact.Text);
                else
                {
                    int more = CodexKnowledge.MeetingsFor(fact.Tier, needed) - meetings;
                    lines.Add("<color=#6E6280><b>" + fact.Label + ".</b> Sealed: meet it " + more + (more == 1 ? " more time" : " more times") + ".</color>");
                }
            }

            string kicker = tier >= CodexKnowledge.MaxTier ? "FULLY KNOWN" : "MET " + meetings + " OF " + needed;
            if (codex.HasMetElite(enemy.Id)) kicker = "ELITE MET  ·  " + kicker;
            var row = Add(ref y, IconId.Skull, Palette.Hex(0x3A1A1E), tier >= CodexKnowledge.MaxTier ? UiColors.Gold : UiColors.Danger, Title(enemy.Name), kicker, string.Join("\n", lines), true);
            if (IsSecret(BossCatalog.FromEnemyId(enemy.Id)))
            {
                // The secret boss shows his face where the others show a skull.
                row.Medallion.gameObject.SetActive(false);
                WrathPortrait.Create(Ui, row.Rect, new Vector2(0f, 1f), new Vector2(66f, -64f), 100f);
            }

            return y;
        }

        private static bool IsSecret(BossId? boss) => boss.HasValue && BossCatalog.IsSecret(boss.Value);

        private static string Title(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var lower = name.ToLowerInvariant();
            var chars = lower.ToCharArray();
            bool start = true;
            for (int i = 0; i < chars.Length; i++)
            {
                if (start && char.IsLetter(chars[i])) chars[i] = char.ToUpperInvariant(chars[i]);
                start = chars[i] == ' ' || chars[i] == '-';
            }

            return new string(chars);
        }

        private float Add(float y, IconId icon, Color face, Color ink, string title, string kicker, string body, bool known)
        {
            Add(ref y, icon, face, ink, title, kicker, body, known);
            return y;
        }

        private EntryRow Add(ref float y, IconId icon, Color face, Color ink, string title, string kicker, string body, bool known, float rightInset = 0f)
        {
            var row = EntryRow.Create(Ui, _content, y, icon, face, ink, title, kicker, body, rightInset);
            row.Title.color = known ? TypeKit.Ivory : TypeKit.Faint;
            if (!known)
            {
                row.Body.color = TypeKit.Faint;
                row.Body.fontStyle = FontStyles.Italic;
            }

            _rows.Add(row);
            y += row.Height + 10f;
            return row;
        }

        public override void Shown()
        {
            _content.anchoredPosition = Vector2.zero;
            int n = Mathf.Min(_rows.Count, 9);
            for (int i = 0; i < n; i++) _rows[i].Enter(0.03f + i * 0.03f);
        }
    }
}
