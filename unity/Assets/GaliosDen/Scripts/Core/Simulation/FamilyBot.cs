using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// How a sensible player runs the living family between descents, for
    /// the simulator and the autopilot: send the strongest living adult of
    /// the blood down (might, and the gold a Burden pays, then the younger), and arrange a match
    /// for every unwed adult with the best suitor (worth less the dowry in
    /// hundreds) whose dowry is a small share of the wallet.
    /// </summary>
    public static class FamilyBot
    {
        /// <summary>A dowry is paid only when it is at most this share of the wallet.</summary>
        public const double DowryShare = 0.05;

        /// <summary>
        /// The strongest living adult of the blood: the highest might, where
        /// a Burden's gold counts a point of might for every 5% it pays (a
        /// sensible player sends the heir who brings the most home), then the
        /// younger.
        /// </summary>
        public static Heir Strongest(Progression progression)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            Heir best = null;
            int bestScore = int.MinValue;
            foreach (var person in progression.Candidates)
            {
                int score = Score(progression, person);
                if (best == null || score > bestScore || (score == bestScore && person.BirthYear > best.BirthYear))
                {
                    best = person;
                    bestScore = score;
                }
            }

            return best;
        }

        private static int Score(Progression progression, Heir person)
        {
            int gold = 0;
            foreach (var gene in person.Genes) gold += GeneCatalog.Get(gene).GoldBonusPercent;
            return progression.Might(person) * GoldPerMight + gold;
        }

        /// <summary>A point of might is worth this much gold bonus in percent when the bot weighs who goes down.</summary>
        public const int GoldPerMight = 5;

        /// <summary>Sends <see cref="Strongest"/> down.</summary>
        public static Heir SendStrongest(Progression progression)
        {
            var heir = Strongest(progression);
            return heir == null ? null : progression.SendDown(heir);
        }

        /// <summary>How much a suitor is worth to the house: gifts and renown, less burdens.</summary>
        public static int Worth(Heir suitor)
        {
            if (suitor == null) throw new ArgumentNullException(nameof(suitor));
            int worth = suitor.Renown * 2;
            foreach (var gene in suitor.Genes)
            {
                switch (GeneCatalog.Get(gene).Kind)
                {
                    case GeneKind.Gift: worth += 3; break;
                    case GeneKind.Burden: worth -= 2; break;
                }
            }

            return worth;
        }

        /// <summary>
        /// Arranges the best affordable match for every unwed adult of the
        /// blood, never touching the <paramref name="reserve"/> (gold set
        /// aside for the shrine). Returns the dowries paid.
        /// </summary>
        public static int ArrangeMatches(Progression progression, int reserve = 0)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            int paid = 0;
            foreach (var person in new List<Heir>(progression.Bloodline.Living))
            {
                if (progression.Bloodline.CheckMatch(person) != MatchCheck.Ok) continue;
                var suitors = progression.Suitors(person);
                int best = -1;
                for (int i = 0; i < suitors.Count; i++)
                {
                    // The bot keeps to outsiders, as before the house suitor came, so the balance probes measure the same house.
                    if (suitors[i].Match == MatchKind.House) continue;
                    if (suitors[i].Dowry > (progression.Wallet - reserve) * DowryShare) continue;
                    if (best < 0 || Worth(suitors[i]) - suitors[i].Dowry / 100 > Worth(suitors[best]) - suitors[best].Dowry / 100) best = i;
                }

                if (best < 0) continue;
                var spouse = progression.ArrangeMatch(person, best);
                if (spouse != null) paid += spouse.Dowry;
            }

            return paid;
        }
    }
}
