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
        /// As <see cref="SummonDevCadet"/>, without genes: a sound heir for the developer house to open on
        /// (<see cref="GaliosDen.Core.Meta.DevHouse.SoundHeirs"/>), and the depth tables' measuring Knight.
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

        /// <summary>
        /// A child of the house, twenty years old, with exactly these genes: the heir the developer
        /// house opens on. A cousin when nobody of the blood was of an age to have one.
        /// </summary>
        internal Heir SummonGiftedChild(HeroClassId heroClass, IRandom random, NamePack names, params GeneId[] genes)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            const int age = FamilyTuning.CadetAge;
            Heir parent = null;
            foreach (var person in _heirs)
            {
                int then = Year - age - person.BirthYear;
                if (person.IsBlood && then >= FamilyTuning.MarriageAge && then <= FamilyTuning.LastMarriageAge
                    && (!person.DeathYear.HasValue || person.DeathYear.Value >= Year - age) && (person.IsAlive || person.DeathYear.HasValue)) parent = person;
            }

            var drawn = FamilyBreeding.Cadet(NextId, Generations, Year, Founder.Look.crestColor, new List<HeroClassId> { heroClass }, random, names, TakenNames());
            var child = parent == null
                ? new Heir(drawn.Id, Heir.NoParent, drawn.Generation, drawn.Name, heroClass, genes, null, drawn.Look, Kin.Cadet)
                : new Heir(drawn.Id, parent.Id, parent.Generation + 1, drawn.Name, heroClass, genes, null, drawn.Look);
            child.BirthYear = Year - age;
            child.Lifespan = FamilyTuning.LifespanMax;
            Add(child);
            return child;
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
