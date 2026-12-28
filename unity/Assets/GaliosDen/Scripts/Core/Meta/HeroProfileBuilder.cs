using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Meta
{
    /// <summary>
    /// Computes a <see cref="HeroProfile"/> from everything that shapes a hero.
    /// The order is fixed and is the contract:
    /// <list type="number">
    /// <item>The mode decides what applies. Classic: a Knight with no ability,
    /// no genes (so no combos), no curses. Daily Den: no manor, no heirlooms.
    /// Curses apply in Bloodline only.</item>
    /// <item>Flat HP: class HP + Infirmary + Colossus Marrow.</item>
    /// <item>Modifiers: the class passive, each gene, each combo the genes
    /// form, each active curse, folded by <see cref="HeroModifier.Combine"/>
    /// (scales multiply, bonuses add, chances take the largest). Max HP is the
    /// flat HP times every HP scale (Tiny and Glass Cannon: x0.7 then x0.5).</item>
    /// <item>The Training Yard multiplies the Perfect, Good and dodge windows
    /// by 1 + 0.06 per level, so windows are class x genes x combos x Training Yard.</item>
    /// <item>Heirlooms: Hex Thread sets the feint tell and multiplies extra
    /// time by 1.25 (on top of Bookworm); Keeper's Lantern fills one Focus pip
    /// and adds 10% run gold; Gatekey and Shade Cloak set their flags.</item>
    /// <item>Gear (Bloodline, Boss Rush, Gauntlet and the Training Yard; not
    /// Classic or the Daily Den): max HP joins the flat HP, attack joins the
    /// Forge's, damage reduction multiplies incoming damage, gold find joins
    /// the run gold percents, potion healing and the Perfect window scale
    /// theirs, starting Focus joins the Lantern's, and each perk applies
    /// once. Every stat is capped (see <see cref="Gear.GearTuning.Cap"/>).</item>
    /// <item>Curses on the den: enemy HP, damage, tempo (times the genes'
    /// tempo), events, boss phase.</item>
    /// <item>The Pact of Damnation (Bloodline, Boss Rush, Gauntlet): Cold
    /// Hearth puts manor buildings to sleep and Sleeping Relics the heirlooms
    /// before anything else is counted; Tainted Blood folds one more burden in
    /// with the modifiers (without its gold); then enemy HP, damage and tempo,
    /// max HP, the windows, fading and false rings, potion healing, combo
    /// length and GOOD blows, and the Blight's gold bonus joins the run gold.
    /// The den-side rules (elites, bosses, fury, feints, the gate, the sand,
    /// wear and loot) are read from <see cref="HeroProfile.Pact"/>.</item>
    /// </list>
    /// Max HP rounds half away from zero and is never below 1; the ability
    /// never needs fewer than one pip; run gold is never below x0. Rings that
    /// never fade (Ghost-Touched) win over Night-Blind and Fog.
    /// </summary>
    public sealed class HeroProfileBuilder
    {
        private readonly List<GeneId> _genes = new List<GeneId>();
        private readonly HashSet<HeirloomId> _heirlooms = new HashSet<HeirloomId>();
        private readonly List<CurseId> _curses = new List<CurseId>();
        private readonly List<GearItem> _gear = new List<GearItem>();
        private Pact _pact = new Pact();
        private int _heirId;
        private HeroClassId _class = HeroClassId.Knight;
        private string _name = "Hero";
        private string _parentName;
        private int _might;
        private Look _look;
        private Manor _manor;
        private ModeRules _mode = ModeCatalog.RulesFor(GameModeId.Bloodline);
        private int _rank;

        /// <summary>Starts from an heir: class, genes, name and look.</summary>
        public static HeroProfileBuilder For(Heir heir, string parentName = null)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            var builder = new HeroProfileBuilder
            {
                _class = heir.Class,
                _name = heir.Name,
                _look = heir.Look,
                _parentName = parentName,
                _heirId = heir.Id,
                _technique = FamilyChoices.TechniqueOf(heir),
            };
            builder._genes.AddRange(heir.Genes);
            return builder;
        }

        private HeroModifier _technique = HeroModifier.None;
        private string _score;

        /// <summary>
        /// A score to settle (unity/DESIGN.md, "Family choices"): blows against
        /// the foe named <paramref name="foe"/> deal <see cref="FamilyTuning.ScorePercent"/>% more.
        /// </summary>
        public HeroProfileBuilder WithScore(string foe)
        {
            _score = string.IsNullOrWhiteSpace(foe) ? null : foe;
            return this;
        }

        public HeroProfileBuilder WithClass(HeroClassId heroClass)
        {
            HeroClassCatalog.Get(heroClass);
            _class = heroClass;
            return this;
        }

        public HeroProfileBuilder WithGenes(params GeneId[] genes) => WithGenes((IEnumerable<GeneId>)genes);

        public HeroProfileBuilder WithGenes(IEnumerable<GeneId> genes)
        {
            _genes.Clear();
            if (genes != null) _genes.AddRange(genes);
            return this;
        }

        /// <summary>
        /// The living family's might in percent (blood and veteran, see
        /// <see cref="Bloodline.MightOf"/>): max HP and damage dealt are both
        /// scaled by 1 + might / 100. Applies only where genes apply.
        /// </summary>
        public HeroProfileBuilder WithMight(int percent)
        {
            _might = Math.Max(FamilyTuning.MightFloor, Math.Min(FamilyTuning.MightCap, percent));
            return this;
        }

        /// <summary>The parent's name, for a Haunted heir's ghost.</summary>
        public HeroProfileBuilder WithParentName(string parentName)
        {
            _parentName = parentName;
            return this;
        }

        public HeroProfileBuilder WithManor(Manor manor)
        {
            _manor = manor;
            return this;
        }

        public HeroProfileBuilder WithHeirlooms(params HeirloomId[] heirlooms) => WithHeirlooms((IEnumerable<HeirloomId>)heirlooms);

        public HeroProfileBuilder WithHeirlooms(IEnumerable<HeirloomId> heirlooms)
        {
            _heirlooms.Clear();
            if (heirlooms != null) _heirlooms.UnionWith(heirlooms);
            return this;
        }

        /// <summary>The equipped gear (at most one item per slot is meant; the caps cut anything beyond).</summary>
        public HeroProfileBuilder WithGear(IEnumerable<GearItem> gear)
        {
            _gear.Clear();
            if (gear != null) _gear.AddRange(gear);
            return this;
        }

        public HeroProfileBuilder WithGear(params GearItem[] gear) => WithGear((IEnumerable<GearItem>)gear);

        public HeroProfileBuilder WithCurses(params CurseId[] curses) => WithCurses((IEnumerable<CurseId>)curses);

        public HeroProfileBuilder WithCurses(IEnumerable<CurseId> curses)
        {
            _curses.Clear();
            if (curses == null) return this;
            foreach (var curse in curses)
            {
                if (!_curses.Contains(curse)) _curses.Add(curse);
            }

            return this;
        }

        /// <summary>The family's House Rank: its perks apply in open modes only (<see cref="ModeRules.RankPerksApply"/>).</summary>
        public HeroProfileBuilder WithRankPerks(int rank)
        {
            _rank = Math.Max(0, rank);
            return this;
        }

        /// <summary>The pact sworn for the run; a mode keeps only the conditions that can act in it (<see cref="PactRules.Acts"/>).</summary>
        public HeroProfileBuilder WithPact(Pact pact)
        {
            _pact = pact ?? new Pact();
            return this;
        }

        public HeroProfileBuilder ForMode(GameModeId mode)
        {
            _mode = ModeCatalog.RulesFor(mode);
            return this;
        }

        /// <summary>1 + might / 100 where genes apply (Bloodline and the modes that carry the family), else 1.</summary>
        private double MightScale => _mode.GenesApply ? 1 + _might / 100.0 : 1;

        public HeroProfile Build()
        {
            // 1. What the mode lets through.
            var heroClass = HeroClassCatalog.Get(_mode.ClassesApply ? _class : HeroClassId.Knight);
            var genes = _mode.GenesApply ? _genes.ToArray() : Array.Empty<GeneId>();
            var combos = GeneComboCatalog.CombosFor(genes);
            var manor = _mode.ManorApplies ? _manor : null;
            var pact = PactRules.InMode(_pact, _mode);
            var heirlooms = _mode.HeirloomsApply && !PactRules.RelicsSleep(pact) ? _heirlooms : new HashSet<HeirloomId>();
            bool manorSleeps = PactRules.ManorSleeps(pact);
            int manorHp = manorSleeps ? 0 : manor?.BonusMaxHp ?? 0;
            int manorAttack = manorSleeps ? 0 : manor?.AttackBonus ?? 0;
            int manorPotions = PactRules.ApothecarySleeps(pact) ? 0 : manor?.BonusHealthPotions ?? 0;
            double manorWindow = manorSleeps ? 1 : manor?.WindowScale ?? 1;
            var curses = _mode.CursesApply ? _curses.ToArray() : Array.Empty<CurseId>();
            var gear = _mode.GearApplies ? GearBonus.Of(_gear) : GearBonus.None;
            var perks = _mode.RankPerksApply ? new Live.RankPerks(_rank) : Live.RankPerks.None;

            // 2. Flat HP.
            double flatHp = heroClass.BaseHp
                + manorHp
                + (heirlooms.Contains(HeirloomId.ColossusMarrow) ? HeirloomCatalog.ColossusMarrowHp : 0)
                + PactRules.Rusted(pact, gear.MaxHp)
                + perks.BonusMaxHp;

            // 3. Class passive, genes, combos, curses.
            var parts = new List<HeroModifier> { heroClass.Passive };
            double modelScale = 1;
            foreach (var gene in genes)
            {
                var info = GeneCatalog.Get(gene);
                parts.Add(info.Effects);
                modelScale *= info.ModelScale;
            }

            foreach (var combo in combos) parts.Add(GeneComboCatalog.Get(combo).Effects);
            // A taught technique belongs to the family, like the genes.
            if (_mode.GenesApply) parts.Add(_technique);
            foreach (var curse in curses) parts.Add(CurseCatalog.Get(curse).HeroEffects);
            GeneId? burden = PactRules.TaintedBlood(pact) && _mode.GenesApply ? PactRules.BurdenFor(_heirId, genes) : null;
            if (burden.HasValue)
            {
                var taint = GeneCatalog.Get(burden.Value).Effects.Clone();
                taint.RunGoldPercent = 0;
                parts.Add(taint);
            }

            var sum = HeroModifier.Combine(parts);

            // 4. Training Yard.
            double window = manorWindow * PactRules.WindowScale(pact);

            // 5. Heirlooms.
            bool hexThread = heirlooms.Contains(HeirloomId.HexThread);
            bool lantern = heirlooms.Contains(HeirloomId.KeepersLantern);
            var timing = new TimingProfile
            {
                PerfectScale = sum.PerfectScale * window * (1 + gear.PerfectWindowPercent / 100.0),
                GoodScale = sum.GoodScale * window,
                DodgeScale = sum.DodgeWindowScale * window,
                ChainPerfectScale = sum.ChainPerfectScale,
                TraceRadiusScale = sum.TargetRadiusScale,
                ExtraTimeScale = sum.ExtraTimeScale * (hexThread ? HeirloomCatalog.HexThreadTimeScale : 1),
                FeintTell = hexThread,
                AlwaysFadeRings = (sum.FadeRings || PactRules.FadeRings(pact)) && !sum.NeverFadeRings,
                NeverFadeRings = sum.NeverFadeRings,
                MirrorSwipes = sum.MirrorSwipes,
                Silent = (sum.Perception & Perception.ToneDeaf) != 0,
                DecoyChance = Math.Max(sum.DecoyChance, PactRules.FalseRingChance(pact)),
                SlipChance = sum.SlashSlipChance,
            };

            double goldPercent = sum.RunGoldPercent + (lantern ? HeirloomCatalog.LanternRunGoldPercent : 0) + gear.GoldFindPercent
                + 100 * PactRules.GoldBonus(pact.Blight);
            var profile = new HeroProfile
            {
                Name = _name,
                ScoreFoe = _mode.GenesApply ? _score : null,
                ScoreScale = _mode.GenesApply && _score != null ? 1 + FamilyTuning.ScorePercent / 100.0 : 1,
                Class = heroClass.Id,
                Genes = genes,
                Combos = combos,
                Look = _look,
                ModelScale = modelScale,
                Perception = sum.Perception,

                MaxHp = Math.Max(1, (int)Math.Round(flatHp * sum.MaxHpScale * PactRules.MaxHpScale(pact) * MightScale, MidpointRounding.AwayFromZero)),
                StartingHealthPotions = Math.Max(0, Balance.StartingHealthPotions + manorPotions + sum.BonusHealthPotions + perks.BonusHealthPotions - PactRules.FewerPotions(pact)),
                StartingRagePotions = sum.StartingRagePotions + perks.BonusRagePotions,
                AttackBonus = manorAttack + PactRules.Rusted(pact, gear.Attack),
                StartingFocus = (lantern ? HeirloomCatalog.LanternStartingFocus : 0) + gear.StartingFocus + perks.BonusFocus,

                OutgoingScale = sum.OutgoingScale * MightScale,
                Might = _mode.GenesApply ? _might : 0,
                EarlyFloorsOutgoingScale = sum.EarlyFloorsOutgoingScale,
                LateFloorsOutgoingScale = sum.LateFloorsOutgoingScale,
                BerserkerOutgoingScale = sum.BerserkerOutgoingScale,
                LastStandOutgoingScale = sum.LastStandOutgoingScale,
                ChainCritMultiplier = sum.ChainCritMultiplier,
                NeverCrits = sum.NeverCrits,
                EchoSlashScale = sum.EchoSlashScale,
                EmberBurnFraction = sum.EmberBurnFraction,
                HauntStrikeFraction = sum.HauntStrikeFraction,
                HauntStrikes = sum.HauntStrikeFraction > 0 ? sum.HauntStrikes : 0,
                GhostName = sum.HauntStrikeFraction > 0 ? _parentName : null,
                EvenFloorsOutgoingScale = sum.EvenFloorsOutgoingScale,
                OddFloorsOutgoingScale = sum.OddFloorsOutgoingScale,
                GrudgeSlashScale = sum.GrudgeSlashScale,
                HiccupEverySlashes = sum.HiccupEverySlashes,
                SleepwalkParries = sum.SleepwalkParries,
                SleepwalkMisses = sum.SleepwalkMisses,
                QuietTurns = sum.QuietTurns,
                OpeningFocus = sum.OpeningFocus,
                KillHealFraction = sum.KillHealFraction,
                FirstBlowScale = sum.FirstBlowScale,
                BigFightPerfectScale = sum.BigFightPerfectScale,
                KillTossDoublePercent = sum.KillTossDoublePercent,
                EliteChanceScale = sum.EliteChanceScale,

                IncomingScale = sum.IncomingScale * gear.IncomingScale,
                StubbornIncomingScale = sum.StubbornIncomingScale,
                ChipThornHeavyScale = sum.ChipThornHeavyScale,
                WhiffPercent = sum.WhiffPercent,

                Ability = _mode.ClassesApply ? heroClass.Ability : AbilityId.None,
                FocusNeeded = Math.Max(AbilityTuning.MinFocusNeeded, heroClass.FocusNeeded - sum.FocusDiscount),
                PerfectFocusScale = sum.PerfectFocusScale,
                GoodGivesFocus = !sum.GoodGivesNoFocus,
                ParryFocusBonus = sum.ParryFocusBonus,
                ChainBeats = heroClass.ChainBeats,
                ChainHitScale = heroClass.ChainHitScale,
                Timing = timing,
                WeakSpotRadiusScale = sum.TargetRadiusScale,
                TellLeadSeconds = sum.TellLeadSeconds,
                ShowBeatPips = sum.ShowsBeat,
                SigilAlwaysReflects = sum.SigilAlwaysReflects,

                PatternSpeedScale = sum.WorldSpeedScale,
                MinigameSpeedScale = sum.WorldSpeedScale,
                ComboLengthBonus = sum.ComboLengthBonus + PactRules.ComboBonus(pact),
                BeastsThrowOneAttack = sum.BeastsThrowOneAttack,

                PotionHealScale = sum.PotionHealScale * (1 + gear.PotionHealPercent / 100.0) * perks.PotionHealScale * PactRules.PotionHealScale(pact),
                PotionSlipPercent = sum.PotionSlipPercent,
                PotionDropScale = sum.PotionDropScale,
                PotionCap = sum.PotionCap,
                CappedPotionGoldPerFloor = sum.CappedPotionGoldPerFloor,
                NeverDrinksRage = sum.NeverDrinksRage,
                RagePotionGoldPerFloor = sum.RagePotionGoldPerFloor,
                AutoDrinkBelowHp = sum.AutoDrinkBelowHp,
                RageChargeBonus = sum.RageChargeBonus,
                GoldRatScale = sum.GoldRatScale,
                GoldRatRewardScale = sum.GoldRatRewardScale,
                GoldRatEveryFloor = sum.GoldRatEveryFloor,
                KillGoldScale = sum.KillGoldScale,
                NoEventPotions = sum.NoEventPotions,
                EventRoomScale = sum.EventRoomScale,
                RunGoldScale = Math.Max(0, 1 + goldPercent / 100.0),

                CanBargain = sum.CanBargain,
                BargainGoldShare = sum.BargainGoldShare,
                HasGatekey = heirlooms.Contains(HeirloomId.Gatekey),
                HasShadeCloak = heirlooms.Contains(HeirloomId.ShadeCloak),
                Curses = curses,
                Gear = gear,
                Pact = pact,
                PactBurden = burden,
                GoodBlowScale = PactRules.GoodBlowScale(pact),
            };

            // 5b. Gear perks, each once.
            ApplyPerks(profile, gear);

            // 6. Curses on the den.
            foreach (var curse in curses)
            {
                var info = CurseCatalog.Get(curse);
                profile.EnemyHpScale *= info.EnemyHpScale;
                profile.EnemyDamageScale *= info.EnemyDamageScale;
                profile.PatternSpeedScale *= info.AttackSpeedScale;
                profile.NoEvents |= info.NoEvents;
                profile.BossStartPhase = Math.Max(profile.BossStartPhase, info.BossStartPhase);
            }

            // 7. The pact on the den.
            profile.EnemyHpScale *= PactRules.EnemyHpScale(pact);
            profile.EnemyDamageScale *= PactRules.EnemyDamageScale(pact);
            profile.PatternSpeedScale *= PactRules.TempoScale(pact);

            return profile;
        }

        private static void ApplyPerks(HeroProfile profile, GearBonus gear)
        {
            foreach (var perk in gear.Perks)
            {
                switch (perk)
                {
                    case GearPerkEffect.KillGold: profile.KillGoldScale *= 1.06; break;
                    case GearPerkEffect.ChainCrit: profile.ChainCritMultiplier += 0.15; break;
                    case GearPerkEffect.LastStand: profile.LastStandOutgoingScale *= 1.12; break;
                    case GearPerkEffect.EarlyBird: profile.EarlyFloorsOutgoingScale *= 1.08; break;
                    case GearPerkEffect.Hardened: profile.StubbornIncomingScale *= 0.9; break;
                    case GearPerkEffect.TellLead: profile.TellLeadSeconds += 0.03; break;
                    case GearPerkEffect.GoldRat: profile.GoldRatScale *= 1.3; break;
                    case GearPerkEffect.EventRooms: profile.EventRoomScale *= 1.12; break;
                    case GearPerkEffect.PotionDrop: profile.PotionDropScale *= 1.12; break;
                    case GearPerkEffect.StartingRage: profile.StartingRagePotions += 1; break;
                    default: throw new ArgumentOutOfRangeException(nameof(perk), perk, null);
                }
            }
        }
    }
}
