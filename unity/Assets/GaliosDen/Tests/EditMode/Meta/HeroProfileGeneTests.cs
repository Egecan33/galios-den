using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Every gene and every combo, table-driven, on a Knight with an empty
    /// manor. The Knight's own passive is Good and dodge x1.25, so window
    /// numbers below include it.
    /// </summary>
    public sealed class HeroProfileGeneTests
    {
        private static HeroProfile Knight(params GeneId[] genes) =>
            new HeroProfileBuilder().WithGenes(genes).WithParentName("Kaan").Build();

        private static readonly Dictionary<GeneId, Action<HeroProfile>> GeneTable = new Dictionary<GeneId, Action<HeroProfile>>
        {
            [GeneId.EagleEye] = p => Assert.That(p.Timing.PerfectScale, Is.EqualTo(1.4).Within(1e-9)),
            [GeneId.IronGut] = p => { Assert.That(p.PotionHealScale, Is.EqualTo(1.5)); Assert.That(p.StartingHealthPotions, Is.EqualTo(4)); },
            [GeneId.Lucky] = p => { Assert.That(p.PotionDropScale, Is.EqualTo(1.5)); Assert.That(p.GoldRatScale, Is.EqualTo(2)); },
            [GeneId.Stonehide] = p => Assert.That(p.IncomingScale, Is.EqualTo(0.9).Within(1e-9)),
            [GeneId.SilverTongue] = p => { Assert.That(p.CanBargain, Is.True); Assert.That(p.BargainGoldShare, Is.EqualTo(0.4)); },
            [GeneId.Haunted] = p =>
            {
                Assert.That(p.HauntStrikeFraction, Is.EqualTo(0.15));
                Assert.That(p.HauntStrikes, Is.EqualTo(1));
                Assert.That(p.GhostName, Is.EqualTo("Kaan"));
            },
            [GeneId.Lightfoot] = p => Assert.That(p.Timing.DodgeScale, Is.EqualTo(1.25 * 1.4).Within(1e-9)),
            [GeneId.Bookworm] = p => Assert.That(p.Timing.ExtraTimeScale, Is.EqualTo(1.25).Within(1e-9)),
            [GeneId.PerfectPitch] = p => { Assert.That(p.ShowBeatPips, Is.True); Assert.That(p.Timing.ChainPerfectScale, Is.EqualTo(1.25)); },
            [GeneId.BeastFriend] = p => { Assert.That(p.BeastsThrowOneAttack, Is.True); Assert.That(p.GoldRatRewardScale, Is.EqualTo(2)); },
            [GeneId.EmberBlood] = p => Assert.That(p.EmberBurnFraction, Is.EqualTo(0.5)),
            [GeneId.Prodigy] = p => Assert.That(p.FocusNeeded, Is.EqualTo(2)),
            [GeneId.EchoBlade] = p => Assert.That(p.EchoSlashScale, Is.EqualTo(0.5)),
            [GeneId.SteadyHands] = p => { Assert.That(p.Timing.TraceRadiusScale, Is.EqualTo(1.4)); Assert.That(p.WeakSpotRadiusScale, Is.EqualTo(1.4)); },
            [GeneId.Stubborn] = p => { Assert.That(p.IncomingScaleAt(0.6), Is.EqualTo(0.6).Within(1e-9)); Assert.That(p.IncomingScaleAt(0.7), Is.EqualTo(1)); },

            [GeneId.ToneDeaf] = p => { Assert.That(p.Timing.Silent, Is.True); Assert.That(p.Perceives(Perception.ToneDeaf), Is.True); Gold(p, 25); },
            [GeneId.NightBlind] = p => { Assert.That(p.Timing.AlwaysFadeRings, Is.True); Gold(p, 45); },
            [GeneId.Butterfingers] = p => { Assert.That(p.PotionSlipPercent, Is.EqualTo(25)); Assert.That(p.PotionDropScale, Is.EqualTo(1.6)); Gold(p, 10); },
            [GeneId.MirrorHanded] = p => { Assert.That(p.Timing.MirrorSwipes, Is.True); Gold(p, 20); },
            [GeneId.Colorblind] = p => { Assert.That(p.Perceives(Perception.Colorblind), Is.True); Gold(p, 20); },
            [GeneId.Nearsighted] = p => { Assert.That(p.Perceives(Perception.Nearsighted), Is.True); Gold(p, 40); },
            [GeneId.Optimist] = p => { Assert.That(p.Perceives(Perception.Optimist), Is.True); Gold(p, 25); },
            [GeneId.Squeamish] = p => { Assert.That(p.Perceives(Perception.Squeamish), Is.True); Gold(p, 15); },
            [GeneId.Clumsy] = p => { Assert.That(p.Timing.SlipChance, Is.EqualTo(0.10)); Gold(p, 15); },
            [GeneId.Daydreamer] = p => { Assert.That(p.Perceives(Perception.Daydreamer), Is.True); Gold(p, 20); },
            [GeneId.Seasick] = p => { Assert.That(p.Perceives(Perception.Seasick), Is.True); Gold(p, 20); },
            [GeneId.CursedBlood] = p => { Assert.That(p.ComboLengthBonus, Is.EqualTo(1)); Gold(p, 60); },
            [GeneId.ThinSkinned] = p => { Assert.That(p.ChipThornHeavyScale, Is.EqualTo(1.5)); Gold(p, 30); },
            [GeneId.ShakyHands] = p => { Assert.That(p.Timing.TraceRadiusScale, Is.EqualTo(0.8).Within(1e-9)); Assert.That(p.WeakSpotRadiusScale, Is.EqualTo(0.8).Within(1e-9)); Gold(p, 35); },
            [GeneId.Restless] = p => { Assert.That(p.PatternSpeedScale, Is.EqualTo(1.05).Within(1e-9)); Assert.That(p.MinigameSpeedScale, Is.EqualTo(1.05).Within(1e-9)); Gold(p, 80); },

            [GeneId.Giant] = p =>
            {
                Assert.That(p.MaxHp, Is.EqualTo(115));
                Assert.That(p.Timing.GoodScale, Is.EqualTo(1.0).Within(1e-9));
                Assert.That(p.Timing.DodgeScale, Is.EqualTo(1.0).Within(1e-9));
                Assert.That(p.ModelScale, Is.EqualTo(1.3));
            },
            [GeneId.Tiny] = p => { Assert.That(p.MaxHp, Is.EqualTo(85)); Assert.That(p.WhiffPercent, Is.EqualTo(25)); Assert.That(p.ModelScale, Is.EqualTo(0.72)); },
            [GeneId.GlassCannon] = p => { Assert.That(p.MaxHp, Is.EqualTo(85)); Assert.That(p.OutgoingScale, Is.EqualTo(2)); },
            [GeneId.OldSoul] = p =>
            {
                Assert.That(p.MaxHp, Is.EqualTo(92));
                Assert.That(p.Timing.PerfectScale, Is.EqualTo(1.25).Within(1e-9));
                Assert.That(p.Timing.GoodScale, Is.EqualTo(1.25 * 1.15).Within(1e-9));
            },
            [GeneId.Hothead] = p =>
            {
                Assert.That(p.StartingRagePotions, Is.EqualTo(1));
                Assert.That(p.RageChargeBonus, Is.EqualTo(2));
                Assert.That(p.IncomingScale, Is.EqualTo(1.08).Within(1e-9));
            },
            [GeneId.Sleepy] = p => { Assert.That(p.PatternSpeedScale, Is.EqualTo(0.97).Within(1e-9)); Gold(p, -15); },
            [GeneId.HeavyStep] = p =>
            {
                Assert.That(p.Timing.DodgeScale, Is.EqualTo(1.25 * 0.75).Within(1e-9));
                Assert.That(p.FocusForParry(true), Is.EqualTo(3));
                Assert.That(p.FocusForParry(false), Is.EqualTo(2));
            },
            [GeneId.Berserker] = p =>
            {
                Assert.That(p.OutgoingScaleAt(1, 0.4), Is.EqualTo(1.5));
                Assert.That(p.OutgoingScaleAt(1, 0.6), Is.EqualTo(1));
                Assert.That(p.PotionHealScale, Is.EqualTo(0.8).Within(1e-9));
            },
            [GeneId.Glutton] = p =>
            {
                Assert.That(p.PotionHealScale, Is.EqualTo(2));
                Assert.That(p.PotionCap, Is.EqualTo(3));
                Assert.That(p.CappedPotionGoldPerFloor, Is.EqualTo(10));
            },
            [GeneId.Teetotaler] = p => { Assert.That(p.NeverDrinksRage, Is.True); Assert.That(p.RagePotionGoldPerFloor, Is.EqualTo(12)); },
            [GeneId.Hypochondriac] = p => { Assert.That(p.AutoDrinkBelowHp, Is.EqualTo(0.30)); Assert.That(p.PotionDropScale, Is.EqualTo(1.2)); },
            [GeneId.Magpie] = p => { Assert.That(p.KillGoldScale, Is.EqualTo(1.15).Within(1e-9)); Assert.That(p.NoEventPotions, Is.True); },
            [GeneId.Paranoid] = p => { Assert.That(p.TellLeadSeconds, Is.EqualTo(0.15)); Assert.That(p.Timing.DecoyChance, Is.EqualTo(0.15)); },
            [GeneId.GhostTouched] = p => { Assert.That(p.Timing.NeverFadeRings, Is.True); Assert.That(p.PotionHealScale, Is.EqualTo(0.85).Within(1e-9)); },
            [GeneId.Collector] = p => { Assert.That(p.EventRoomScale, Is.EqualTo(2)); Assert.That(p.KillGoldScale, Is.EqualTo(0.9).Within(1e-9)); },
            [GeneId.LateBloomer] = p => { Assert.That(p.OutgoingScaleAt(6, 1), Is.EqualTo(0.9).Within(1e-9)); Assert.That(p.OutgoingScaleAt(7, 1), Is.EqualTo(1.3)); },
            [GeneId.EarlyRiser] = p => { Assert.That(p.OutgoingScaleAt(6, 1), Is.EqualTo(1.15).Within(1e-9)); Assert.That(p.OutgoingScaleAt(7, 1), Is.EqualTo(0.85)); },
            [GeneId.Hoarder] = p => { Assert.That(p.StartingHealthPotions, Is.EqualTo(5)); Gold(p, -15); },
            [GeneId.Showboat] = p =>
            {
                Assert.That(p.FocusForParry(true), Is.EqualTo(4));
                Assert.That(p.FocusForParry(false), Is.Zero);
                Assert.That(p.FocusForDodge(true), Is.EqualTo(2));
            },
            [GeneId.Gentle] = p => { Assert.That(p.NeverCrits, Is.True); Assert.That(p.IncomingScale, Is.EqualTo(0.75)); },

            // The later genes (51-60).
            [GeneId.ThickSkull] = p => { Assert.That(p.FirstBlowScale, Is.EqualTo(0.5)); Gold(p, 0); },
            [GeneId.Grudge] = p => Assert.That(p.GrudgeSlashScale, Is.EqualTo(2)),
            [GeneId.Hiccups] = p => { Assert.That(p.HiccupEverySlashes, Is.EqualTo(4)); Gold(p, 20); },
            [GeneId.StageFright] = p =>
            {
                Assert.That(p.BigFightPerfectScale, Is.EqualTo(0.7));
                Assert.That(p.Timing.PerfectScale, Is.EqualTo(1), "the window only shrinks in front of a boss or an elite");
                Gold(p, 30);
            },
            [GeneId.Sleepwalker] = p => { Assert.That(p.SleepwalkParries, Is.EqualTo(1)); Assert.That(p.SleepwalkMisses, Is.EqualTo(1)); },
            [GeneId.Pacifist] = p => { Assert.That(p.QuietTurns, Is.EqualTo(1)); Assert.That(p.OpeningFocus, Is.EqualTo(2)); },
            [GeneId.NightOwl] = p =>
            {
                Assert.That(p.OutgoingScaleAt(2, 1), Is.EqualTo(1.25));
                Assert.That(p.OutgoingScaleAt(3, 1), Is.EqualTo(0.85));
            },
            [GeneId.Fanged] = p => { Assert.That(p.KillHealFraction, Is.EqualTo(0.08)); Assert.That(p.PotionHealScale, Is.EqualTo(0.7)); },
            [GeneId.Gambler] = p => Assert.That(p.KillTossDoublePercent, Is.EqualTo(50)),
            [GeneId.Loudmouth] = p => Assert.That(p.EliteChanceScale, Is.EqualTo(2)),

            // The rare senses (61-62).
            [GeneId.WordBlind] = p => { Assert.That(p.Perceives(Perception.WordBlind), Is.True); Gold(p, 45); },
            [GeneId.TopsyTurvy] = p => { Assert.That(p.Perceives(Perception.Upturned), Is.True); Gold(p, 50); },
        };

        private static readonly Dictionary<GeneComboId, Action<HeroProfile>> ComboTable = new Dictionary<GeneComboId, Action<HeroProfile>>
        {
            [GeneComboId.Mountain] = p => Assert.That(p.MaxHp, Is.EqualTo(138)),
            [GeneComboId.Sparrow] = p =>
            {
                Assert.That(p.Timing.DodgeScale, Is.EqualTo(1.25 * 1.4 * 1.2).Within(1e-9));
                Assert.That(p.WhiffPercent, Is.EqualTo(30));
            },
            [GeneComboId.Virtuoso] = p => Assert.That(p.ChainCritMultiplier, Is.EqualTo(2.5)),
            [GeneComboId.SecondSight] = p =>
            {
                Assert.That(p.Timing.NeverFadeRings, Is.True);
                Assert.That(p.Timing.AlwaysFadeRings, Is.False);
                Gold(p, 45);
            },
            [GeneComboId.LostInFog] = p => Gold(p, 60),
            [GeneComboId.Wildfire] = p => Assert.That(p.RageChargeBonus, Is.EqualTo(4)),
            [GeneComboId.Elder] = p =>
            {
                Assert.That(p.Timing.PerfectScale, Is.EqualTo(1.25 * 1.1).Within(1e-9));
                Assert.That(p.Timing.GoodScale, Is.EqualTo(1.25 * 1.15 * 1.1).Within(1e-9));
            },
            [GeneComboId.LastStand] = p => { Assert.That(p.OutgoingScaleAt(1, 0.2), Is.EqualTo(6)); Assert.That(p.OutgoingScaleAt(1, 0.3), Is.EqualTo(2)); },
            [GeneComboId.Medium] = p => Assert.That(p.HauntStrikes, Is.EqualTo(2)),
            [GeneComboId.TreasureNose] = p => Assert.That(p.GoldRatEveryFloor, Is.True),
            [GeneComboId.Charmer] = p => Assert.That(p.BargainGoldShare, Is.EqualTo(0.25)),
            [GeneComboId.Scribe] = p => Assert.That(p.SigilAlwaysReflects, Is.True),

            // The later combos.
            [GeneComboId.Dreamwalker] = p => { Assert.That(p.SleepwalkParries, Is.EqualTo(2)); Assert.That(p.SleepwalkMisses, Is.EqualTo(1)); },
            [GeneComboId.BloodFeud] = p => Assert.That(p.GrudgeSlashScale, Is.EqualTo(3)),
            [GeneComboId.HighRoller] = p => Assert.That(p.KillTossDoublePercent, Is.EqualTo(65)),
            [GeneComboId.Saint] = p => Assert.That(p.OpeningFocus, Is.GreaterThanOrEqualTo(p.FocusNeeded), "a full bar for any class"),
        };

        private static void Gold(HeroProfile profile, int percent) =>
            Assert.That(profile.RunGoldScale, Is.EqualTo(1 + percent / 100.0).Within(1e-9));

        private static IEnumerable<TestCaseData> Genes() =>
            ((GeneId[])Enum.GetValues(typeof(GeneId))).Select(g => new TestCaseData(g));

        private static IEnumerable<TestCaseData> Combos() =>
            ((GeneComboId[])Enum.GetValues(typeof(GeneComboId))).Select(c => new TestCaseData(c));

        [TestCaseSource(nameof(Genes))]
        public void A_gene_reaches_the_profile(GeneId gene)
        {
            Assert.That(GeneTable.ContainsKey(gene), Is.True, $"{gene} has no row in the table");
            var profile = Knight(gene);
            Assert.That(profile.Genes, Is.EqualTo(new[] { gene }));
            Assert.That(profile.Combos, Is.Empty);
            GeneTable[gene](profile);
        }

        [TestCaseSource(nameof(Combos))]
        public void A_combo_adds_its_bonus_on_top_of_its_genes(GeneComboId combo)
        {
            Assert.That(ComboTable.ContainsKey(combo), Is.True, $"{combo} has no row in the table");
            var genes = GeneComboCatalog.Get(combo).Genes;
            var profile = Knight(genes.First, genes.Second);
            Assert.That(profile.Combos, Is.EqualTo(new[] { combo }));
            ComboTable[combo](profile);
        }

        [TestCaseSource(nameof(Genes))]
        public void A_gene_changes_rules_unless_it_is_view_only(GeneId gene)
        {
            var info = GeneCatalog.Get(gene);
            string baseline = RulesFingerprint(Knight());
            string carrier = RulesFingerprint(Knight(gene));
            if (info.IsViewOnly) Assert.That(carrier, Is.EqualTo(baseline), "a view gene changes only what the player sees and the gold");
            else Assert.That(carrier, Is.Not.EqualTo(baseline), "the gene must change something the rules read");
        }

        [TestCaseSource(nameof(Combos))]
        public void A_combo_changes_something_its_genes_alone_do_not(GeneComboId combo)
        {
            var info = GeneComboCatalog.Get(combo);
            var first = GeneCatalog.Get(info.Genes.First).Effects;
            var second = GeneCatalog.Get(info.Genes.Second).Effects;
            string apart = Fingerprint(HeroModifier.Combine(first, second));
            string together = Fingerprint(HeroModifier.Combine(first, second, info.Effects));
            if (combo == GeneComboId.SecondSight)
            {
                // Ghost-Touched already wins over Night-Blind's fade; the combo names that and keeps the gold.
                Assert.That(together, Is.EqualTo(apart));
                return;
            }

            Assert.That(together, Is.Not.EqualTo(apart));
        }

        /// <summary>Every public number and flag of a modifier, for the combo check.</summary>
        private static string Fingerprint(HeroModifier modifier) => Describe(modifier, new HashSet<string>());

        /// <summary>
        /// Every public value the rules read: the profile's and its timing's,
        /// leaving out who the hero is, the run gold and what is only seen.
        /// </summary>
        private static string RulesFingerprint(HeroProfile profile)
        {
            var skip = new HashSet<string> { "Name", "Genes", "Combos", "Look", "ModelScale", "Perception", "RunGoldScale", "Silent" };
            return Describe(profile, skip) + "|" + Describe(profile.Timing, skip);
        }

        private static string Describe(object value, HashSet<string> skip)
        {
            var text = new StringBuilder();
            foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name))
            {
                if (skip.Contains(property.Name) || property.GetIndexParameters().Length > 0) continue;
                var type = property.PropertyType;
                if (!(type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal))) continue;
                text.Append(property.Name).Append('=')
                    .Append(Convert.ToString(property.GetValue(value), CultureInfo.InvariantCulture)).Append(';');
            }

            return text.ToString();
        }
    }
}
