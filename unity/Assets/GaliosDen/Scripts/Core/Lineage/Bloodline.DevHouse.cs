using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>The developer house's helpers (<see cref="GaliosDen.Core.Meta.DevHouse"/>); never used by a player's family.</summary>
    public sealed partial class Bloodline
    {
        /// <summary>
        /// A cadet cousin of <paramref name="heroClass"/>, of age and alive,
        /// joins the tree (no chronicle line: the developer house only).
        /// </summary>
        internal Heir SummonDevCadet(HeroClassId heroClass, IRandom random, NamePack names)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var cadet = FamilyBreeding.Cadet(NextId, Generations, Year, Founder.Look.crestColor, new List<HeroClassId> { heroClass }, random, names, TakenNames());
            Add(cadet);
            return cadet;
        }

        /// <summary>
        /// As <see cref="SummonDevCadet"/>, without genes: the measuring heir of the depth tables
        /// (<see cref="GaliosDen.Core.Simulation.DepthReport.Maxed"/>), so they measure the house and not a gene draw.
        /// </summary>
        internal Heir SummonPlainCadet(HeroClassId heroClass, IRandom random, NamePack names)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var drawn = FamilyBreeding.Cadet(NextId, Generations, Year, Founder.Look.crestColor, new List<HeroClassId> { heroClass }, random, names, TakenNames());
            var cadet = new Heir(drawn.Id, Heir.NoParent, drawn.Generation, drawn.Name, heroClass, null, null, drawn.Look, Kin.Cadet)
            {
                BirthYear = drawn.BirthYear,
                Lifespan = FamilyTuning.LifespanMax,
            };
            Add(cadet);
            return cadet;
        }

        /// <summary>Every living adult of the blood at the top of their might: full blood and a veteran's seasons.</summary>
        internal void HoneEveryAdult()
        {
            foreach (var person in _heirs)
            {
                if (CheckSend(person) != SendCheck.Ok) continue;
                person.RestoreLife(person.BirthYear, person.Lifespan, person.DeathYear, person.SpouseId, person.Descents,
                    Math.Max(person.Seasons, FamilyTuning.VeteranCap), person.DeepestFloor, FamilyTuning.BloodCap, person.Renown, person.Dowry);
            }
        }
    }
}
