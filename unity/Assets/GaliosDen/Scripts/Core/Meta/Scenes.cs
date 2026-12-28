using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The scenes of the family's story. Saved by name, so new ones go at the end; <see cref="Scenes.All"/> has them in the order of the story.</summary>
    public enum SceneId
    {
        /// <summary>A new family's first launch, before the house is named: what the den is and why anyone goes down.</summary>
        Opening,

        /// <summary>The First Keeper's first fall: he tells the heir what the den was for.</summary>
        KeeperFalls,

        /// <summary>The secret boss's first fall: he gives up the key, and the ones the den kept go home.</summary>
        UltimateFalls,

        /// <summary>Gabalio's first fall on floor 3.</summary>
        GalioFalls,

        /// <summary>The Hexmother's first fall.</summary>
        HexmotherFalls,

        /// <summary>The Bone Colossus's first fall.</summary>
        ColossusFalls,

        /// <summary>The Shade Knight's first fall.</summary>
        ShadeKnightFalls,
    }

    /// <summary>
    /// What stands before the camera. The screen stages it (the shot list is
    /// in unity/DESIGN.md, "Scenes"); the order lives here. A shot either
    /// carries one line or is a silent beat of its own length.
    /// </summary>
    public enum SceneShot
    {
        // The opening, at the den's mouth.
        DenAtNight,
        LanternsCatch,
        MouthLights,
        EyesOpen,
        Title,

        // Floor 3.
        PastTheStatue,
        BehindYou,
        StoneGetsUp,

        // Floor 6.
        PagesFall,
        SheLooksUp,
        TheOtherOne,

        // Floor 9.
        WhatItIsMadeOf,
        TheyLeave,
        OneStops,

        // Floor 12.
        SameStance,
        UnderTheHelmet,
        NeverHeard,
        CourtEmpties,

        // The First Keeper's floor, then the gate far above it.
        KeeperStands,
        KeeperFace,
        HeirListens,
        KeeperLeans,
        LanternOffered,
        HeirRefuses,
        LanternGoesOut,
        WayDown,
        GateHears,
        EyesTurnRed,
        LeavesTheGate,

        // The last floor, then the gate again.
        Kneels,
        HeadBowed,
        RedLeaves,
        KeyOffered,
        KeyTaken,
        KeyInTheStone,
        KeyTurns,
        NamesRise,
        GateOpen,
        BackDown,
    }

    /// <summary>One shot of a scene with the line it carries, or a silent beat.</summary>
    public sealed class SceneLine
    {
        /// <summary>A line a voice can say, from the table.</summary>
        internal SceneLine(SceneShot shot, string wordsId)
        {
            var words = SceneLines.Get(wordsId);
            Shot = shot;
            Id = words.Id;
            Speaker = words.Speaker;
            Seconds = words.Seconds;
            Text = words.Text;
        }

        /// <summary>A line that is only read: it holds a name or a number of this family.</summary>
        internal SceneLine(SceneShot shot, string id, string text)
        {
            Shot = shot;
            Id = id;
            Speaker = SceneSpeaker.Text;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        /// <summary>A shot without words.</summary>
        internal SceneLine(SceneShot shot, double seconds)
        {
            Shot = shot;
            Speaker = SceneSpeaker.Text;
            Seconds = seconds;
            Text = string.Empty;
        }

        public SceneShot Shot { get; }

        /// <summary>The line's id, by which a recording is found (<c>keeper.fall.1</c>); null for a silent beat.</summary>
        public string Id { get; }

        public SceneSpeaker Speaker { get; }

        /// <summary>The words, in English; the screen translates them where they are drawn. Empty for a silent beat.</summary>
        public string Text { get; }

        /// <summary>Seconds the line takes to say, or a silent beat lasts; 0 for a line that is only read.</summary>
        public double Seconds { get; }

        /// <summary>A silent beat: a picture that needs no words.</summary>
        public bool Silent => Text.Length == 0;

        /// <summary>A line a voice may be recorded for.</summary>
        public bool Voiced => Id != null && Speaker != SceneSpeaker.Text;
    }

    /// <summary>A scene for one family: its shots in order, and the names that rise in it.</summary>
    public sealed class SceneScript
    {
        internal SceneScript(SceneId id, IReadOnlyList<SceneLine> lines, Heir hero = null, IReadOnlyList<Heir> names = null, int unnamed = 0)
        {
            Id = id;
            Lines = lines;
            Names = names ?? Array.Empty<Heir>();
            Unnamed = unnamed;
            Hero = hero;
        }

        public SceneId Id { get; }

        public IReadOnlyList<SceneLine> Lines { get; }

        /// <summary>The heirs whose names rise as lights, oldest first: at most <see cref="Scenes.MaxNames"/>.</summary>
        public IReadOnlyList<Heir> Names { get; }

        /// <summary>How many more did not come back than <see cref="Names"/> holds; they rise as lights without a name.</summary>
        public int Unnamed { get; }

        /// <summary>The heir whose deed this is, or null when the save does not say.</summary>
        public Heir Hero { get; }
    }

    /// <summary>
    /// The words of the scenes and when each is due, built from the family's
    /// save and nothing else, as <see cref="Credits"/> are: the screen only
    /// stages them, so the words and the order can be tested without it. The
    /// spoken lines are in <see cref="SceneLines"/>.
    /// <para>
    /// Each scene plays by itself once per family
    /// (<see cref="Progression.HasSeen"/>). A warden's plays where he fell,
    /// before the stairs (<see cref="DueAtFall"/>); one of the two great ones
    /// that was missed there still waits in the Hall (<see cref="Due"/>). All
    /// of them can be watched again from their pages in the Codex.
    /// </para>
    /// </summary>
    public static class Scenes
    {
        /// <summary>The most names that rise; a longer list ends with a count, as the credits do.</summary>
        public const int MaxNames = Credits.MaxHeirsListed;

        private static readonly SceneId[] Everything =
        {
            SceneId.Opening, SceneId.GalioFalls, SceneId.HexmotherFalls, SceneId.ColossusFalls,
            SceneId.ShadeKnightFalls, SceneId.KeeperFalls, SceneId.UltimateFalls,
        };

        /// <summary>Every scene, in the order the story meets them.</summary>
        public static IReadOnlyList<SceneId> All => Everything;

        /// <summary>A scene the Codex must not mention before it has been seen, like the boss it is about.</summary>
        public static bool IsSecret(SceneId id) => id == SceneId.UltimateFalls;

        /// <summary>The boss whose fall the scene tells, or null for the opening.</summary>
        public static BossId? BossOf(SceneId id)
        {
            switch (id)
            {
                case SceneId.GalioFalls: return BossId.Galio;
                case SceneId.HexmotherFalls: return BossId.Hexmother;
                case SceneId.ColossusFalls: return BossId.Colossus;
                case SceneId.ShadeKnightFalls: return BossId.ShadeKnight;
                case SceneId.KeeperFalls: return BossId.FirstKeeper;
                case SceneId.UltimateFalls: return BossId.UltimateGalio;
                default: return null;
            }
        }

        /// <summary>The scene's name on its Codex page.</summary>
        public static string TitleOf(SceneId id)
        {
            switch (id)
            {
                case SceneId.Opening: return "The Gate";
                case SceneId.GalioFalls: return "Past the Statue";
                case SceneId.HexmotherFalls: return "Dry Ink";
                case SceneId.ColossusFalls: return "Crowded";
                case SceneId.ShadeKnightFalls: return "The First to Go Down";
                case SceneId.KeeperFalls: return "The Lantern Goes Out";
                case SceneId.UltimateFalls: return "The Key";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        /// <summary>One line on the page about what the scene shows.</summary>
        public static string AboutOf(SceneId id)
        {
            switch (id)
            {
                case SceneId.Opening: return "Who dug the den, who stands at its gate, and why the family goes down.";
                case SceneId.GalioFalls: return "Gabalio falls for the first time, and does not stay down.";
                case SceneId.HexmotherFalls: return "The Hexmother has a name to write and a son nobody asks about.";
                case SceneId.ColossusFalls: return "The Bone Colossus comes apart, and the ones inside it leave.";
                case SceneId.ShadeKnightFalls: return "The Shade Knight tells whose house he came from.";
                case SceneId.KeeperFalls: return "The First Keeper says what the den was for. Somebody else hears it too.";
                case SceneId.UltimateFalls: return "Gabalio gives up the key. The stone eyes at the gate are gold since that day, and the key hangs beside them.";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        /// <summary>
        /// The opening is due: a family whose house has no name yet, that has
        /// never gone down and has not seen it.
        /// </summary>
        public static bool OpeningDue(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            return !family.HasSeen(SceneId.Opening) && family.AwaitsHouseName && family.Stats.Runs == 0;
        }

        /// <summary>
        /// The scene that plays where <paramref name="boss"/> has just fallen,
        /// or null: only on the family's own descents, and only the first
        /// time. The run is not recorded yet, so the script is built with the
        /// heir who is down there (<see cref="Build(Progression, SceneId, Heir)"/>).
        /// </summary>
        public static SceneId? DueAtFall(Progression family, GameModeId mode, BossId boss)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            if (mode != GameModeId.Bloodline) return null;
            foreach (var id in Everything)
            {
                if (BossOf(id) == boss) return family.HasSeen(id) ? (SceneId?)null : id;
            }

            return null;
        }

        /// <summary>
        /// The great scenes the family has earned and not seen, in the order
        /// they happened. They play where they happen; this is for a family
        /// that missed one there (the secret boss beaten in the Daily Den, or a
        /// descent played with the scenes off). A smaller one that was missed
        /// waits on its Codex page instead.
        /// </summary>
        public static IReadOnlyList<SceneId> Due(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var due = new List<SceneId>();
            if (Happened(family, SceneId.KeeperFalls) && !family.HasSeen(SceneId.KeeperFalls)) due.Add(SceneId.KeeperFalls);
            if (Happened(family, SceneId.UltimateFalls) && !family.HasSeen(SceneId.UltimateFalls)) due.Add(SceneId.UltimateFalls);
            return due;
        }

        /// <summary>Whether what the scene tells has happened to this family, as far as the save says.</summary>
        public static bool Happened(Progression family, SceneId id)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            if (id == SceneId.Opening) return true;
            if (id == SceneId.KeeperFalls) return family.Bloodline.SagaEnded;
            var boss = BossOf(id);
            return boss.HasValue && family.Stats.HasBeaten(boss.Value);
        }

        /// <summary>
        /// The Codex may show the scene: it has been seen, or what it tells has
        /// happened. The opening will never come by itself for a family that has
        /// already gone down, so theirs is open too.
        /// </summary>
        public static bool CanWatch(Progression family, SceneId id) =>
            family != null && (family.HasSeen(id) || (id == SceneId.Opening ? family.Stats.Runs > 0 : Happened(family, id)));

        /// <summary>
        /// The credits that follow the scenes just played (or the finished run
        /// itself, when scenes are off): the ending once per family, the short
        /// reprise when the secret boss fell for the first time.
        /// </summary>
        public static CreditsKind? CreditsAfter(Progression family, RunSummary summary, IReadOnlyCollection<SceneId> played)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            bool keeper = summary != null && summary.SagaEnded;
            bool ultimate = summary != null && Contains(summary.FirstFalls, BossId.UltimateGalio);
            if (played != null)
            {
                foreach (var id in played)
                {
                    keeper |= id == SceneId.KeeperFalls;
                    ultimate |= id == SceneId.UltimateFalls;
                }
            }

            return Credits.WhenSagaEnds(keeper, family.CreditsSeen, ultimate);
        }

        /// <summary>
        /// The scene as it plays for this family now. <paramref name="down"/>
        /// is the heir in the den when it plays where it happens; left out, the
        /// save tells who did it.
        /// </summary>
        public static SceneScript Build(Progression family, SceneId id, Heir down = null)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            switch (id)
            {
                case SceneId.Opening:
                    return new SceneScript(id, new[]
                    {
                        new SceneLine(SceneShot.DenAtNight, "narrator.open.1"),
                        new SceneLine(SceneShot.LanternsCatch, "narrator.open.2"),
                        new SceneLine(SceneShot.MouthLights, "narrator.open.3"),
                        new SceneLine(SceneShot.EyesOpen, "narrator.open.4"),
                        new SceneLine(SceneShot.Title, "title", Credits.Title),
                    });
                case SceneId.GalioFalls:
                    return new SceneScript(id, new[]
                    {
                        new SceneLine(SceneShot.PastTheStatue, "galio.fall.1"),
                        new SceneLine(SceneShot.BehindYou, "galio.fall.2"),
                        new SceneLine(SceneShot.StoneGetsUp, 2.4),
                    }, down ?? FirstToBeat(family, BossId.Galio));
                case SceneId.HexmotherFalls:
                    return new SceneScript(id, new[]
                    {
                        new SceneLine(SceneShot.PagesFall, "hex.fall.1"),
                        new SceneLine(SceneShot.SheLooksUp, "hex.fall.2"),
                        new SceneLine(SceneShot.TheOtherOne, "hex.fall.3"),
                    }, down ?? FirstToBeat(family, BossId.Hexmother));
                case SceneId.ColossusFalls:
                    return new SceneScript(id, new[]
                    {
                        new SceneLine(SceneShot.WhatItIsMadeOf, "narrator.colossus.1"),
                        new SceneLine(SceneShot.TheyLeave, "colossus.fall.1"),
                        new SceneLine(SceneShot.OneStops, "narrator.colossus.2"),
                    }, down ?? FirstToBeat(family, BossId.Colossus));
                case SceneId.ShadeKnightFalls:
                    return new SceneScript(id, new[]
                    {
                        new SceneLine(SceneShot.SameStance, "knight.fall.1"),
                        new SceneLine(SceneShot.UnderTheHelmet, "knight.fall.2"),
                        new SceneLine(SceneShot.NeverHeard, "knight.fall.3"),
                        new SceneLine(SceneShot.CourtEmpties, 3.0),
                    }, down ?? FirstToBeat(family, BossId.ShadeKnight));
                case SceneId.KeeperFalls: return KeeperFalls(family, down);
                case SceneId.UltimateFalls: return UltimateFalls(family, down);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static SceneScript KeeperFalls(Progression family, Heir down)
        {
            var bloodline = family.Bloodline;
            var hero = down;
            if (hero == null && bloodline.SagaEndedById.HasValue) bloodline.TryGet(bloodline.SagaEndedById.Value, out hero);
            int generations = Math.Max(1, hero != null ? hero.Generation : bloodline.Generation);
            int descents = Math.Max(1, DescentsTo(family, hero, down != null));
            return new SceneScript(SceneId.KeeperFalls, new[]
            {
                new SceneLine(SceneShot.KeeperStands, "keeper.fall.1"),
                new SceneLine(SceneShot.KeeperFace, "keeper.fall.2"),
                new SceneLine(SceneShot.HeirListens, "keeper.fall.3"),
                new SceneLine(SceneShot.KeeperLeans, "keeper.fall.4"),
                new SceneLine(SceneShot.LanternOffered, "keeper.fall.5"),
                new SceneLine(SceneShot.HeirRefuses, "keeper.refused", hero != null
                    ? Loc.Format("{heir} leaves it in his hand.", ("heir", hero.Title))
                    : "The lantern stays in his hand."),
                new SceneLine(SceneShot.LanternGoesOut, 3.0),
                new SceneLine(SceneShot.WayDown, "keeper.count", Loc.Format(
                    "It took the House of {house} {g, plural, one {# generation} other {# generations}} and {d, plural, one {# descent} other {# descents}} to get here.",
                    ("house", bloodline.FamilyName), ("g", generations), ("d", descents))),
                new SceneLine(SceneShot.GateHears, "narrator.keeper.1"),
                new SceneLine(SceneShot.EyesTurnRed, 2.6),
                new SceneLine(SceneShot.LeavesTheGate, "narrator.keeper.2"),
            }, hero);
        }

        private static SceneScript UltimateFalls(Progression family, Heir down)
        {
            var bloodline = family.Bloodline;
            var hero = down ?? FirstToBeat(family, BossId.UltimateGalio);
            var names = new List<Heir>();
            int fallen = 0;
            foreach (var heir in bloodline.All)
            {
                if (heir.Fate != HeirFate.Fell) continue;
                fallen++;
                if (names.Count < MaxNames) names.Add(heir);
            }

            string home = fallen == 0
                ? Loc.Format("Nobody of the House of {house} was down there. Plenty of others were.", ("house", bloodline.FamilyName))
                : fallen == 1
                    ? Loc.Format("One of the House of {house} goes home tonight.", ("house", bloodline.FamilyName))
                    : Loc.Format("{n} of the House of {house} go home tonight.", ("n", fallen), ("house", bloodline.FamilyName));
            return new SceneScript(SceneId.UltimateFalls, new[]
            {
                new SceneLine(SceneShot.Kneels, 3.6),
                new SceneLine(SceneShot.HeadBowed, "galio.end.1"),
                new SceneLine(SceneShot.RedLeaves, "galio.end.2"),
                new SceneLine(SceneShot.KeyOffered, "galio.end.3"),
                new SceneLine(SceneShot.KeyTaken, "end.taken", hero != null
                    ? Loc.Format("{heir} takes the key, for the House of {house}.", ("heir", hero.Title), ("house", bloodline.FamilyName))
                    : Loc.Format("The House of {house} takes the key.", ("house", bloodline.FamilyName))),
                new SceneLine(SceneShot.KeyInTheStone, 2.6),
                new SceneLine(SceneShot.KeyTurns, "narrator.end.1"),
                new SceneLine(SceneShot.NamesRise, "end.names", home),
                new SceneLine(SceneShot.GateOpen, "narrator.end.2"),
                new SceneLine(SceneShot.BackDown, "narrator.end.3"),
            }, hero, names, fallen - names.Count);
        }

        /// <summary>The first heir in the tree who beat <paramref name="boss"/>, or null.</summary>
        private static Heir FirstToBeat(Progression family, BossId boss)
        {
            foreach (var heir in family.Bloodline.All)
            {
                if (Contains(heir.BossesDefeated, boss)) return heir;
            }

            return null;
        }

        /// <summary>
        /// How many descents the family had made when the saga ended. Written
        /// down when it happened; while it is happening, the ones before and
        /// this one; a save from before that is counted from the tree up to
        /// the generation of the heir who did it.
        /// </summary>
        private static int DescentsTo(Progression family, Heir hero, bool now)
        {
            if (family.SagaDescents > 0) return family.SagaDescents;
            int sum = now ? 1 : 0;
            foreach (var heir in family.Bloodline.All)
            {
                if (now || hero == null || heir.Generation <= hero.Generation) sum += heir.Descents;
            }

            return sum;
        }

        private static bool Contains(IReadOnlyList<BossId> bosses, BossId boss)
        {
            for (int i = 0; i < bosses.Count; i++)
            {
                if (bosses[i] == boss) return true;
            }

            return false;
        }
    }
}
