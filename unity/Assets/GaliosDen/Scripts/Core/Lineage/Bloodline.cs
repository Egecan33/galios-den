using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// What the family's offer depends on. The Manor implements it (Nursery
    /// and Barracks); the tree only asks, so it never needs to know about gold.
    /// </summary>
    public interface INursery
    {
        /// <summary>Children offered when an heir's story ends: 3, 4 or 5.</summary>
        int ChildrenPerGeneration { get; }

        /// <summary>Times the offer may be rerolled before choosing.</summary>
        int RerollsPerGeneration { get; }

        /// <summary>Classes a child may be born into, in catalog order.</summary>
        IReadOnlyList<HeroClassId> UnlockedClasses { get; }
    }

    /// <summary>
    /// The family tree. One heir is current at a time. When its story ends
    /// (fall, escape or retirement) its children are offered; choosing one
    /// makes it current and the others stay home. Nothing is ever removed,
    /// so the tree is the whole family history.
    /// </summary>
    public sealed partial class Bloodline
    {
        private readonly INursery _nursery;
        private readonly List<Heir> _heirs = new List<Heir>();
        private readonly Dictionary<int, Heir> _byId = new Dictionary<int, Heir>();
        private readonly Dictionary<int, List<Heir>> _children = new Dictionary<int, List<Heir>>();
        private List<Heir> _offer;

        private Bloodline(INursery nursery, string familyName)
        {
            _nursery = nursery ?? throw new ArgumentNullException(nameof(nursery));
            if (string.IsNullOrWhiteSpace(familyName)) throw new ArgumentException("The family needs a name.", nameof(familyName));
            FamilyName = familyName;
        }

        /// <summary>Id of the founder in a new tree; later heirs count up from it.</summary>
        public const int FounderId = 1;

        /// <summary>The house's name ("Bayrak" in "The House of Bayrak"). Changed only through <see cref="Rename"/>.</summary>
        public string FamilyName { get; private set; }

        /// <summary>
        /// True while the house still carries the name rolled at its founding:
        /// the player has not chosen or confirmed one. The game asks for it on
        /// entry until <see cref="Rename"/> succeeds once. Saves from before
        /// houses could be named load as false and keep their name.
        /// </summary>
        public bool AwaitsName { get; private set; }

        /// <summary>
        /// Gives the house the name the player typed, cleaned by
        /// <see cref="HouseName.Clean"/>. An invalid name is refused: the
        /// reason comes back and the house keeps the name it had. Free and
        /// unlimited. <paramref name="language"/> only decides the first
        /// capital in Turkish.
        /// </summary>
        public HouseNameCheck Rename(string typed, string language = null)
        {
            var check = HouseName.Clean(typed, out string name, language);
            if (check != HouseNameCheck.Ok) return check;
            // The first name is the house's own; a later one must not call new suitors.
            if (!AwaitsName && name != FamilyName) SuitorHouse = SuitorHouse ?? FamilyName;
            FamilyName = name;
            AwaitsName = false;
            return HouseNameCheck.Ok;
        }

        /// <summary>
        /// Until the house is named nothing has happened to the family yet, so
        /// its founder may still take the name at the same place in another
        /// pack (the player changed the names' language on the naming sheet).
        /// False, and nothing changes, once the house has its name, the founder
        /// has children or an ended story, or the name is not from
        /// <paramref name="from"/>.
        /// </summary>
        public bool RenameFounder(NamePack from, NamePack to)
        {
            if (from == null || to == null || from == to) return false;
            if (!AwaitsName || _offer != null || Founder.Fate != HeirFate.Alive || Founder.Descents > 0 || Year != FamilyTuning.FoundingYear) return false;
            int place = from.IndexOfGiven(Founder.Name);
            if (place < 0 || place >= to.Given.Count) return false;

            // The founding household (the founder's spouse and small children) takes its names in the same places.
            foreach (var person in _heirs)
            {
                int given = from.IndexOfGiven(person.Name);
                if (given >= 0 && given < to.Given.Count) person.TakeName(to.Given[given]);
                int house = person.House == null ? -1 : from.IndexOfFamily(person.House);
                if (house >= 0 && house < to.Families.Count) person.TakeHouse(to.Families[house]);
            }

            return true;
        }

        public Heir Founder => _heirs[0];

        public Heir Current { get; private set; }

        public int Generation => Current.Generation;

        /// <summary>Every heir in the tree, chosen or not, oldest first. Children on offer are not in it yet.</summary>
        public IReadOnlyList<Heir> All => _heirs;

        /// <summary>The current heir's story has ended and the next heir must be chosen before the next run.</summary>
        public bool AwaitingChoice => Current.Fate != HeirFate.Alive;

        /// <summary>The children on offer, or an empty list until <see cref="Offer"/> is called.</summary>
        public IReadOnlyList<Heir> PendingOffer => (IReadOnlyList<Heir>)_offer ?? Array.Empty<Heir>();

        public int RerollsUsed { get; private set; }

        public bool CanReroll => _offer != null && RerollsUsed < _nursery.RerollsPerGeneration;

        /// <summary>
        /// Starts a family: a generation 1 Knight with no genes, a rolled look
        /// and a family name. Both names come from <paramref name="names"/>
        /// (the pack of the game's language; <see cref="Names.Classic"/> when
        /// null). The family name is only a suggestion until the player
        /// confirms or changes it: see <see cref="AwaitsName"/>.
        /// </summary>
        public static Bloodline Found(INursery nursery, IRandom random, NamePack names = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var pack = names ?? Names.Classic;
            var founder = HeirGenerator.Founder(FounderId, random, pack);
            var bloodline = new Bloodline(nursery, pack.PickFamily(random));
            bloodline.Add(founder);
            bloodline.Current = founder;
            bloodline.AwaitsName = true;
            bloodline.FoundHousehold(founder, random, pack);
            return bloodline;
        }

        /// <summary>
        /// Rebuilds a tree read from a save and checks that it is one: a single
        /// founder, every parent present and one generation older, ids unique.
        /// </summary>
        public static Bloodline Restore(
            INursery nursery,
            string familyName,
            IEnumerable<Heir> heirs,
            int currentId,
            IEnumerable<Heir> offer = null,
            int rerollsUsed = 0,
            int? sagaEndedById = null,
            bool awaitsName = false)
        {
            if (heirs == null) throw new ArgumentNullException(nameof(heirs));
            var bloodline = new Bloodline(nursery, familyName) { AwaitsName = awaitsName };
            var sorted = new List<Heir>(heirs);
            sorted.Sort((a, b) => a.Id.CompareTo(b.Id));
            if (sorted.Count == 0) throw new ArgumentException("A family has at least its founder.", nameof(heirs));

            foreach (var heir in sorted)
            {
                if (bloodline._byId.ContainsKey(heir.Id)) throw new ArgumentException($"Heir id {heir.Id} appears twice.", nameof(heirs));
                if (bloodline._heirs.Count == 0)
                {
                    if (heir.HasParent || heir.Kin != Kin.Blood) throw new ArgumentException("The oldest heir must be the founder.", nameof(heirs));
                }
                else if (heir.Kin != Kin.Blood && !heir.HasParent)
                {
                    // A married-in spouse or a cadet cousin: no parent in the tree.
                }
                else
                {
                    if (!heir.HasParent) throw new ArgumentException($"Heir {heir.Id} has no parent but is not the founder.", nameof(heirs));
                    if (!bloodline._byId.TryGetValue(heir.ParentId, out var parent))
                    {
                        throw new ArgumentException($"Heir {heir.Id}'s parent {heir.ParentId} is not in the tree.", nameof(heirs));
                    }

                    bloodline.RequireChildOf(parent, heir);
                }

                bloodline.Add(heir);
            }

            if (!bloodline._byId.TryGetValue(currentId, out var current))
            {
                throw new ArgumentException($"Current heir {currentId} is not in the tree.", nameof(currentId));
            }

            bloodline.Current = current;
            bloodline.CheckCouples();

            var pending = offer == null ? new List<Heir>() : new List<Heir>(offer);
            if (pending.Count > 0)
            {
                if (!bloodline.AwaitingChoice) throw new ArgumentException("Children are on offer while the current heir still lives.", nameof(offer));
                int nextId = bloodline.NextId;
                for (int i = 0; i < pending.Count; i++)
                {
                    bloodline.RequireChildOf(current, pending[i]);
                    if (pending[i].Id != nextId + i) throw new ArgumentException("Offered children must take the next ids.", nameof(offer));
                }

                bloodline._offer = pending;
                bloodline.RerollsUsed = Math.Max(0, rerollsUsed);
            }

            if (sagaEndedById.HasValue && bloodline._byId.ContainsKey(sagaEndedById.Value)) bloodline.SagaEndedById = sagaEndedById;
            return bloodline;
        }

        /// <summary>The id the next new heir will take.</summary>
        public int NextId => _heirs[_heirs.Count - 1].Id + 1;

        public Heir Get(int id)
        {
            if (_byId.TryGetValue(id, out var heir)) return heir;
            throw new KeyNotFoundException($"No heir with id {id}.");
        }

        public bool TryGet(int id, out Heir heir) => _byId.TryGetValue(id, out heir);

        /// <summary>The heir's parent, or null for the founder. Works for children on offer too.</summary>
        public Heir ParentOf(Heir heir)
        {
            if (heir == null) throw new ArgumentNullException(nameof(heir));
            return heir.HasParent && _byId.TryGetValue(heir.ParentId, out var parent) ? parent : null;
        }

        /// <summary>The children of an heir that are in the tree: the chosen one and the siblings who stayed home.</summary>
        public IReadOnlyList<Heir> Children(int id)
        {
            if (!_byId.ContainsKey(id)) throw new KeyNotFoundException($"No heir with id {id}.");
            return _children.TryGetValue(id, out var children) ? (IReadOnlyList<Heir>)children : Array.Empty<Heir>();
        }

        /// <summary>The chosen line from the founder down to the current heir: the bold path in the tree.</summary>
        public IReadOnlyList<Heir> MainLine()
        {
            var line = new List<Heir>();
            for (var heir = Current; heir != null; heir = ParentOf(heir)) line.Add(heir);
            line.Reverse();
            return line;
        }

        /// <summary>
        /// The heir who beat the First Keeper and ended the family's saga,
        /// written at the top of the tree with the founder; null until then.
        /// </summary>
        public int? SagaEndedById { get; private set; }

        public bool SagaEnded => SagaEndedById.HasValue;

        /// <summary>Records the current heir as the one who ended the saga. Only the first time counts.</summary>
        public void EndSaga()
        {
            if (!SagaEnded) SagaEndedById = Current.Id;
        }

        /// <summary>
        /// Ancestors whose shades walk <paramref name="floor"/>: heirs who fell
        /// there and were not yet laid to rest, oldest first.
        /// </summary>
        public IReadOnlyList<Heir> ShadesOn(int floor)
        {
            var shades = new List<Heir>();
            foreach (var heir in _heirs)
            {
                if (heir.Fate == HeirFate.Fell && heir.FateFloor == floor && !heir.IsLaidToRest) shades.Add(heir);
            }

            return shades;
        }

        /// <summary>The current heir beat the shade of <paramref name="fallenId"/>: it is laid to rest, once.</summary>
        public Heir LayToRest(int fallenId)
        {
            var fallen = Get(fallenId);
            if (fallen == Current) throw new InvalidOperationException("An heir cannot lay their own shade to rest.");
            fallen.LayToRest(Current.Title);
            return fallen;
        }

        /// <summary>Writes the end of the current heir's run into the tree.</summary>
        public void EndRun(HeirEnding ending)
        {
            if (ending == null) throw new ArgumentNullException(nameof(ending));
            if (AwaitingChoice) throw new InvalidOperationException($"{Current.Title} is not below: choose who goes down first.");
            Current.End(ending);
        }

        /// <summary>Lets the current heir step aside alive, so the next can be chosen.</summary>
        public void Retire() => Current.Retire();

        /// <summary>
        /// The children of the current heir. The first call rolls them; later
        /// calls return the same children until one is chosen, so leaving the
        /// screen cannot reroll the offer for free. New children are named from
        /// <paramref name="names"/> (<see cref="Names.Classic"/> when null).
        /// </summary>
        public IReadOnlyList<Heir> Offer(IRandom random, NamePack names = null)
        {
            if (!AwaitingChoice) throw new InvalidOperationException($"{Current.Title} is still alive; nothing is offered yet.");
            if (_offer == null) _offer = Breed(random, names);
            return _offer;
        }

        /// <summary>Rolls the offer again. Needs Nursery 2 and is allowed once per generation.</summary>
        public IReadOnlyList<Heir> Reroll(IRandom random, NamePack names = null)
        {
            if (!CanReroll) throw new InvalidOperationException("No reroll is available.");
            RerollsUsed++;
            _offer = Breed(random, names);
            return _offer;
        }

        /// <summary>Makes the child at <paramref name="index"/> the current heir; the others stay home.</summary>
        public Heir Choose(int index)
        {
            if (_offer == null) throw new InvalidOperationException("No children are on offer.");
            if (index < 0 || index >= _offer.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var chosen = _offer[index];
            foreach (var child in _offer)
            {
                if (child != chosen) child.StayHome();
                JoinAsOffered(child);
                Add(child);
            }

            Current = chosen;
            _offer = null;
            RerollsUsed = 0;
            return chosen;
        }

        private List<Heir> Breed(IRandom random, NamePack names)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return new List<Heir>(HeirGenerator.Children(
                Current, _nursery.ChildrenPerGeneration, NextId, _nursery.UnlockedClasses, random, names));
        }

        private void Add(Heir heir)
        {
            _heirs.Add(heir);
            _byId.Add(heir.Id, heir);
            if (!heir.HasParent) return;
            if (!_children.TryGetValue(heir.ParentId, out var siblings))
            {
                siblings = new List<Heir>();
                _children.Add(heir.ParentId, siblings);
            }

            siblings.Add(heir);
        }

        private void RequireChildOf(Heir parent, Heir child)
        {
            if (child.ParentId != parent.Id || child.Generation != parent.Generation + 1)
            {
                throw new ArgumentException($"Heir {child.Id} is not a child of heir {parent.Id}.");
            }
        }
    }
}
