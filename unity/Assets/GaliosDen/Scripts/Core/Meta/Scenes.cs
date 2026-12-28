using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>The short scenes of the family's story. Saved by name, so new ones go at the end.</summary>
    public enum SceneId
    {
        /// <summary>A new family's first launch, before the house is named: what the den is and why anyone goes down.</summary>
        Opening,

        /// <summary>The First Keeper's first fall, before the credits.</summary>
        KeeperFalls,

        /// <summary>The secret boss's first fall: he gives up the key, and the ones the den kept are named.</summary>
        UltimateFalls,
    }

    /// <summary>What stands before the camera while a line is up. The screen stages it; the order lives here.</summary>
    public enum SceneShot
    {
        // The opening, at the den's mouth.
        DenAtNight,
        LanternsCatch,
        MouthLights,
        EyesOpen,
        Title,

        // The First Keeper's floor, then the gate far above it.
        LanternGoesOut,
        HeirStands,
        WayDown,
        EyesTurnRed,
        SomethingWoke,

        // The last floor, then the gate again.
        Kneels,
        RedLeaves,
        KeyOffered,
        KeyTaken,
        NamesRise,
        GateOpen,
    }

    /// <summary>One line of a scene and the shot it belongs to.</summary>
    public sealed class SceneLine
    {
        internal SceneLine(SceneShot shot, string text)
        {
            Shot = shot;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public SceneShot Shot { get; }

        /// <summary>The words, in English; the screen translates them where they are drawn.</summary>
        public string Text { get; }
    }

    /// <summary>A scene for one family: its lines in order, and the names that rise in it.</summary>
    public sealed class SceneScript
    {
        internal SceneScript(SceneId id, IReadOnlyList<SceneLine> lines, IReadOnlyList<Heir> names = null, int unnamed = 0, Heir hero = null)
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
    /// stages them, so the words and the order can be tested without it.
    /// Each scene plays by itself once per family
    /// (<see cref="Progression.HasSeen"/>) and can be watched again from its
    /// page in the Codex.
    /// </summary>
    public static class Scenes
    {
        /// <summary>The most names that rise; a longer list ends with a count, as the credits do.</summary>
        public const int MaxNames = Credits.MaxHeirsListed;

        private static readonly SceneId[] Everything = { SceneId.Opening, SceneId.KeeperFalls, SceneId.UltimateFalls };

        public static IReadOnlyList<SceneId> All => Everything;

        /// <summary>A scene the Codex must not mention before it has been seen, like the boss it is about.</summary>
        public static bool IsSecret(SceneId id) => id == SceneId.UltimateFalls;

        /// <summary>The scene's name on its Codex page.</summary>
        public static string TitleOf(SceneId id)
        {
            switch (id)
            {
                case SceneId.Opening: return "The Gate";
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
                case SceneId.KeeperFalls: return "The First Keeper's fall, and what it woke.";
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
        /// The scenes the family has earned and not seen, in the order they
        /// happened. Both can wait at once: the secret boss wakes in the very
        /// run that beat the First Keeper. Read from the save, not from the
        /// last run, so a game closed on the summary still owes the scene.
        /// </summary>
        public static IReadOnlyList<SceneId> Due(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var due = new List<SceneId>();
            if (Happened(family, SceneId.KeeperFalls) && !family.HasSeen(SceneId.KeeperFalls)) due.Add(SceneId.KeeperFalls);
            if (Happened(family, SceneId.UltimateFalls) && !family.HasSeen(SceneId.UltimateFalls)) due.Add(SceneId.UltimateFalls);
            return due;
        }

        /// <summary>Whether what the scene tells has happened to this family.</summary>
        public static bool Happened(Progression family, SceneId id)
        {
            switch (id)
            {
                case SceneId.Opening: return true;
                case SceneId.KeeperFalls: return family.Bloodline.SagaEnded;
                case SceneId.UltimateFalls: return family.Stats.HasBeaten(BossId.UltimateGalio);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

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

        /// <summary>The scene as it plays for this family now.</summary>
        public static SceneScript Build(Progression family, SceneId id)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            switch (id)
            {
                case SceneId.Opening: return Opening();
                case SceneId.KeeperFalls: return KeeperFalls(family);
                case SceneId.UltimateFalls: return UltimateFalls(family);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static SceneScript Opening() => new SceneScript(SceneId.Opening, new[]
        {
            new SceneLine(SceneShot.DenAtNight, "The First Keeper dug a den under the mountain and filled it with the valley's gold."),
            new SceneLine(SceneShot.LanternsCatch, "He left the gate to his own blood. Gabalio has stood at it ever since."),
            new SceneLine(SceneShot.MouthLights, "Many went down for the gold. The den kept most of them."),
            new SceneLine(SceneShot.EyesOpen, "Now it is your family's turn. When one of you falls, the next one goes."),
            new SceneLine(SceneShot.Title, Credits.Title),
        });

        private static SceneScript KeeperFalls(Progression family)
        {
            var bloodline = family.Bloodline;
            Heir hero = null;
            if (bloodline.SagaEndedById.HasValue) bloodline.TryGet(bloodline.SagaEndedById.Value, out hero);
            int generations = Math.Max(1, hero != null ? hero.Generation : bloodline.Generation);
            int descents = Math.Max(1, DescentsTo(family, hero));
            return new SceneScript(SceneId.KeeperFalls, new[]
            {
                new SceneLine(SceneShot.LanternGoesOut, "The First Keeper falls, and his lantern goes out."),
                new SceneLine(SceneShot.HeirStands, hero != null
                    ? Loc.Format("{heir} beat him, for the House of {house}.", ("heir", hero.Title), ("house", bloodline.FamilyName))
                    : Loc.Format("The House of {house} beat him.", ("house", bloodline.FamilyName))),
                new SceneLine(SceneShot.WayDown, Loc.Format(
                    "It took {g, plural, one {# generation} other {# generations}} and {d, plural, one {# descent} other {# descents}} to get this far.",
                    ("g", generations), ("d", descents))),
                new SceneLine(SceneShot.EyesTurnRed, "Far above, at the gate, the stone eyes turn red."),
                new SceneLine(SceneShot.SomethingWoke, "Below the Keeper's floor, something else has woken."),
            }, hero: hero);
        }

        private static SceneScript UltimateFalls(Progression family)
        {
            var bloodline = family.Bloodline;
            Heir hero = null;
            var names = new List<Heir>();
            int fallen = 0;
            foreach (var heir in bloodline.All)
            {
                if (hero == null && Contains(heir.BossesDefeated, BossId.UltimateGalio)) hero = heir;
                if (heir.Fate != HeirFate.Fell) continue;
                fallen++;
                if (names.Count < MaxNames) names.Add(heir);
            }

            string count = fallen == 0
                ? Loc.Format("Everyone the House of {house} sent down came back.", ("house", bloodline.FamilyName))
                : fallen == 1
                    ? Loc.Format("One of the House of {house} did not come back.", ("house", bloodline.FamilyName))
                    : Loc.Format("{n} of the House of {house} did not come back.", ("n", fallen), ("house", bloodline.FamilyName));
            return new SceneScript(SceneId.UltimateFalls, new[]
            {
                new SceneLine(SceneShot.Kneels, "Gabalio goes down on one knee."),
                new SceneLine(SceneShot.RedLeaves, "The red leaves his eyes. He has kept this gate since the First Keeper left it to him."),
                new SceneLine(SceneShot.KeyOffered, "He holds out the key."),
                new SceneLine(SceneShot.KeyTaken, hero != null
                    ? Loc.Format("{heir} takes it, for the House of {house}.", ("heir", hero.Title), ("house", bloodline.FamilyName))
                    : Loc.Format("The House of {house} takes it.", ("house", bloodline.FamilyName))),
                new SceneLine(SceneShot.NamesRise, count),
                new SceneLine(SceneShot.GateOpen, fallen == 0
                    ? "The gate is open now, and the key is yours."
                    : fallen == 1
                        ? "The gate is open now. The one it kept can go home."
                        : "The gate is open now. The ones it kept can go home."),
            }, names, fallen - names.Count, hero);
        }

        /// <summary>
        /// How many descents the family had made when the saga ended. Written
        /// down when it happened; a save from before that is counted from the
        /// tree up to the generation of the heir who did it.
        /// </summary>
        private static int DescentsTo(Progression family, Heir hero)
        {
            if (family.SagaDescents > 0) return family.SagaDescents;
            int sum = 0;
            foreach (var heir in family.Bloodline.All)
            {
                if (hero == null || heir.Generation <= hero.Generation) sum += heir.Descents;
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
