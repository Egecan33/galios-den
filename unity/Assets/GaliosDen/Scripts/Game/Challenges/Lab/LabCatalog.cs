using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Game.Challenges.Lab
{
    public enum LabKind
    {
        Pattern,
        Chain,
        Stagger,
        Minigame,
    }

    /// <summary>One thing the lab can play: a pattern, a slash chain style, the stagger or a minigame.</summary>
    public sealed class LabEntry
    {
        public LabEntry(string name, LabKind kind, PatternId pattern = default, AttackChainStyle chain = null, bool allPerfect = false, MinigameId minigame = default)
        {
            Name = name;
            Kind = kind;
            Pattern = pattern;
            Chain = chain;
            AllPerfect = allPerfect;
            Minigame = minigame;
        }

        public string Name { get; }
        public LabKind Kind { get; }
        public PatternId Pattern { get; }
        public AttackChainStyle Chain { get; }
        public bool AllPerfect { get; }
        public MinigameId Minigame { get; }

        public bool IsMinigame => Kind == LabKind.Minigame;

        /// <summary>The hero's own turn: no enemy attack to answer.</summary>
        public bool IsOffense => Kind == LabKind.Chain || Kind == LabKind.Stagger || (Kind == LabKind.Pattern && Pattern == PatternId.WeakSpot);

        /// <summary>The how-to line shown under the pill.</summary>
        public string Rule
        {
            get
            {
                switch (Kind)
                {
                    case LabKind.Pattern: return PatternCatalog.Info(Pattern).HowTo;
                    case LabKind.Minigame: return MinigameCatalog.Info(Minigame).RuleLine;
                    case LabKind.Chain: return "Swipe each arrow as it crosses the line.";
                    default: return AllPerfect ? "Slash freely, then swipe the three arrows." : "Slash freely before it recovers.";
                }
            }
        }
    }

    /// <summary>
    /// Everything the Challenge Lab and the view tests can play, and how to
    /// build each at a depth with an heir's timing: every pattern, the three
    /// slash chain styles, both staggers and the nine minigames.
    /// </summary>
    public static class LabCatalog
    {
        private static readonly List<LabEntry> Entries = Build();

        public static IReadOnlyList<LabEntry> All => Entries;

        /// <summary>The entry named <paramref name="name"/> (case ignored), or -1.</summary>
        public static int IndexOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            for (int i = 0; i < Entries.Count; i++)
                if (string.Equals(Entries[i].Name, name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public static Challenge Create(LabEntry entry, int depth, TimingProfile timing, double tempo, IRandom random)
        {
            depth = Math.Max(1, depth);
            tempo = tempo <= 0 ? 1 : tempo;
            double speed = Math.Min(1.6, 1 + 0.02 * (depth - 1)) * tempo;
            double windup = Math.Max(Balance.MinSwingSeconds, Balance.WindupSeconds(depth) / tempo);
            switch (entry.Kind)
            {
                case LabKind.Pattern:
                    return PatternFactory.Create(entry.Pattern, new PatternContext(windup, speed, timing, depth), random);
                case LabKind.Chain:
                    return PatternFactory.CreateAttackChain(entry.Chain, new PatternContext(windup, speed, timing, depth), random);
                case LabKind.Stagger:
                    return PatternFactory.CreateStagger(entry.AllPerfect, new PatternContext(windup, speed, timing, depth), random);
                default:
                    return MinigameFactory.Create(entry.Minigame, new MinigameContext(depth, speed, timing), random);
            }
        }

        private static List<LabEntry> Build()
        {
            var list = new List<LabEntry>();
            foreach (PatternId id in Enum.GetValues(typeof(PatternId))) list.Add(new LabEntry(id.ToString(), LabKind.Pattern, pattern: id));
            list.Add(new LabEntry("Chain", LabKind.Chain, chain: AttackChainStyle.Standard));
            list.Add(new LabEntry("ChainLight", LabKind.Chain, chain: AttackChainStyle.Light));
            list.Add(new LabEntry("ChainHeavy", LabKind.Chain, chain: AttackChainStyle.Heavy));
            list.Add(new LabEntry("Stagger", LabKind.Stagger));
            list.Add(new LabEntry("StaggerFinisher", LabKind.Stagger, allPerfect: true));
            foreach (MinigameId id in Enum.GetValues(typeof(MinigameId))) list.Add(new LabEntry(id.ToString(), LabKind.Minigame, minigame: id));
            return list;
        }
    }

    /// <summary>
    /// The lab's stand-in for the heir's timing: the genes' rules from DESIGN
    /// turned into a <see cref="TimingProfile"/>. The real run builds its
    /// profile elsewhere; this one only has to be close enough to feel each gene.
    /// </summary>
    public static class LabProfile
    {
        /// <summary>The genes whose rules or looks the challenge views show; the lab offers these.</summary>
        public static readonly GeneId[] Perception =
        {
            GeneId.Colorblind, GeneId.Nearsighted, GeneId.NightBlind, GeneId.EagleEye, GeneId.ToneDeaf, GeneId.PerfectPitch,
            GeneId.MirrorHanded, GeneId.Seasick, GeneId.Daydreamer, GeneId.GhostTouched, GeneId.Paranoid, GeneId.ShakyHands,
            GeneId.SteadyHands, GeneId.Clumsy, GeneId.Bookworm, GeneId.Lightfoot, GeneId.OldSoul, GeneId.Giant,
            GeneId.HeavyStep, GeneId.Restless, GeneId.Sleepy, GeneId.Squeamish, GeneId.Optimist,
        };

        public static TimingProfile For(IReadOnlyList<GeneId> genes)
        {
            var t = new TimingProfile();
            if (Has(genes, GeneId.EagleEye)) t.PerfectScale *= 1.4;
            if (Has(genes, GeneId.OldSoul))
            {
                t.PerfectScale *= 1.25;
                t.GoodScale *= 1.15;
            }

            if (Has(genes, GeneId.Giant))
            {
                t.GoodScale *= 0.8;
                t.DodgeScale *= 0.8;
            }

            if (Has(genes, GeneId.Lightfoot)) t.DodgeScale *= 1.4;
            if (Has(genes, GeneId.HeavyStep)) t.DodgeScale *= 0.75;
            if (Has(genes, GeneId.Bookworm)) t.ExtraTimeScale *= 1.4;
            if (Has(genes, GeneId.SteadyHands)) t.TraceRadiusScale *= 1.4;
            if (Has(genes, GeneId.ShakyHands)) t.TraceRadiusScale *= 0.7;
            if (Has(genes, GeneId.PerfectPitch)) t.ChainPerfectScale = 1.25;
            t.AlwaysFadeRings = Has(genes, GeneId.NightBlind);
            t.NeverFadeRings = Has(genes, GeneId.GhostTouched);
            t.MirrorSwipes = Has(genes, GeneId.MirrorHanded);
            if (Has(genes, GeneId.Paranoid)) t.DecoyChance = 0.35;
            if (Has(genes, GeneId.Clumsy)) t.SlipChance = 0.1;
            t.Silent = Has(genes, GeneId.ToneDeaf);
            return t;
        }

        /// <summary>Restless heirs face faster enemies, Sleepy ones slower.</summary>
        public static double Tempo(IReadOnlyList<GeneId> genes) =>
            (Has(genes, GeneId.Restless) ? 1.15 : 1) * (Has(genes, GeneId.Sleepy) ? 0.9 : 1);

        public static List<GeneId> Parse(string csv)
        {
            var genes = new List<GeneId>();
            if (string.IsNullOrEmpty(csv)) return genes;
            foreach (var part in csv.Split(',', ' ', ';'))
            {
                if (part.Length == 0) continue;
                if (string.Equals(part, "all", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var gene in Perception) if (!genes.Contains(gene)) genes.Add(gene);
                    continue;
                }

                if (Enum.TryParse(part, true, out GeneId id) && !genes.Contains(id)) genes.Add(id);
            }

            return genes;
        }

        /// <summary>"perfect", "human" or "novice"; null (a person plays) for anything else.</summary>
        public static PilotSkill? Skill(string mode)
        {
            switch ((mode ?? string.Empty).ToLowerInvariant())
            {
                case "perfect": return PilotSkill.Perfect;
                case "human": return PilotSkill.Human;
                case "novice": return PilotSkill.Novice;
                default: return null;
            }
        }

        private static bool Has(IReadOnlyList<GeneId> genes, GeneId gene) => PerceptionState.Has(genes, gene);
    }
}
