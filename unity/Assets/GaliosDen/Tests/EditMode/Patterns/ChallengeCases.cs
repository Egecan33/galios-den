using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Tests.Patterns
{
    internal enum CaseTurn
    {
        /// <summary>An enemy attack: success is not being hit (a parry or a dodge).</summary>
        Defense,

        /// <summary>A beat of the hero's turn: success is landing it.</summary>
        Offense,

        /// <summary>A stagger: success is landing the finisher.</summary>
        Stagger,
    }

    /// <summary>One combat challenge the contract tests run, built the way the fight builds it.</summary>
    internal sealed class ChallengeCase
    {
        private readonly Func<PatternContext, IRandom, Challenge> _create;

        private ChallengeCase(string name, CaseTurn turn, Func<PatternContext, IRandom, Challenge> create)
        {
            Name = name;
            Turn = turn;
            _create = create;
        }

        public string Name { get; }

        public CaseTurn Turn { get; }

        public static IEnumerable<ChallengeCase> Patterns =>
            Enum.GetValues(typeof(PatternId)).Cast<PatternId>().Select(id => new ChallengeCase(
                id.ToString(),
                id == PatternId.WeakSpot ? CaseTurn.Offense : CaseTurn.Defense,
                (context, random) => PatternFactory.Create(id, context, random)));

        public static IEnumerable<ChallengeCase> HeroTurn => new[]
        {
            new ChallengeCase("ChainStandard", CaseTurn.Offense, (c, r) => PatternFactory.CreateAttackChain(AttackChainStyle.Standard, c, r)),
            new ChallengeCase("ChainLight", CaseTurn.Offense, (c, r) => PatternFactory.CreateAttackChain(AttackChainStyle.Light, c, r)),
            new ChallengeCase("ChainHeavy", CaseTurn.Offense, (c, r) => PatternFactory.CreateAttackChain(AttackChainStyle.Heavy, c, r)),
            new ChallengeCase("Stagger", CaseTurn.Stagger, (c, r) => PatternFactory.CreateStagger(false, c, r)),
            new ChallengeCase("StaggerAllPerfect", CaseTurn.Stagger, (c, r) => PatternFactory.CreateStagger(true, c, r)),
        };

        public static IEnumerable<ChallengeCase> All => Patterns.Concat(HeroTurn);

        public Challenge Create(PatternContext context, ulong seed) => _create(context, new SeededRandom(seed));

        /// <summary>Each unit of success in a finished challenge: one per verdict, or one per stagger.</summary>
        public IEnumerable<bool> Successes(Challenge challenge)
        {
            if (Turn == CaseTurn.Stagger) return new[] { ((Stagger)challenge).FinisherLanded };
            return challenge.Verdicts.Select(v => v.Landed);
        }

        public override string ToString() => Name;
    }
}
