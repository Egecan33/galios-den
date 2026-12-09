using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>One person's place in the drawn tree, in slots and rows; or a folded branch.</summary>
    public sealed class TreeNode
    {
        internal TreeNode(Heir person, double x, int row, bool marriedIn, int folded = 0, int foldedBy = -1)
        {
            Person = person;
            X = x;
            Row = row;
            MarriedIn = marriedIn;
            Folded = folded;
            FoldedBy = foldedBy;
        }

        /// <summary>The person; for a folded branch, its eldest (the first child folded away).</summary>
        public Heir Person { get; }

        /// <summary>Centre of the node, in slots from the left edge.</summary>
        public double X { get; }

        /// <summary>Row on screen: 0 is the first row shown (the founder's when nothing is folded above).</summary>
        public int Row { get; }

        /// <summary>Drawn beside their spouse as someone who married in.</summary>
        public bool MarriedIn { get; }

        /// <summary>People in a folded branch (0 for a person): children who left no one alive, their spouses and descendants.</summary>
        public int Folded { get; }

        /// <summary>A folded branch: one tap opens it.</summary>
        public bool IsStub => Folded > 0;

        /// <summary>For a folded branch, the parent whose children it holds (the key to open it); -1 for a person.</summary>
        public int FoldedBy { get; }
    }

    /// <summary>What a line in the tree joins.</summary>
    public enum TreeLinkKind
    {
        /// <summary>A couple, side by side on one row.</summary>
        Couple,

        /// <summary>From a couple (or a lone parent) down to one child.</summary>
        Descent,
    }

    /// <summary>Which part of the family the tree shows (unity/DESIGN.md, "The family at scale").</summary>
    public enum TreeView
    {
        /// <summary>The living, the line down to the heir and whoever joins them; dead side branches folded.</summary>
        Living,

        /// <summary>Only the heir's own line: their forebears, spouses and children; the rest folded.</summary>
        Line,

        /// <summary>Everyone, nothing folded.</summary>
        All,
    }

    /// <summary>A line of the tree, between two points in slots and rows.</summary>
    public sealed class TreeLink
    {
        internal TreeLink(TreeLinkKind kind, double fromX, int fromRow, double toX, int toRow, bool alive, bool fromCouple = false)
        {
            FromCouple = fromCouple;
            Kind = kind;
            FromX = fromX;
            FromRow = fromRow;
            ToX = toX;
            ToRow = toRow;
            Alive = alive;
        }

        public TreeLinkKind Kind { get; }

        public double FromX { get; }

        public int FromRow { get; }

        public double ToX { get; }

        public int ToRow { get; }

        /// <summary>A descent that starts from the middle of a couple's line, not under one face.</summary>
        public bool FromCouple { get; }

        /// <summary>The line leads to someone still alive: drawn brighter.</summary>
        public bool Alive { get; }
    }

    /// <summary>One folded old generation, a short row in the strip above the tree.</summary>
    public sealed class FoldedRow
    {
        internal FoldedRow(int generation, IReadOnlyList<Heir> carriers, int people)
        {
            Generation = generation;
            Carriers = carriers;
            People = people;
        }

        /// <summary>The generation's row in the whole tree (0 is the founder's).</summary>
        public int Generation { get; }

        /// <summary>Who carried the house in that generation: the forebears of the heir and of the living.</summary>
        public IReadOnlyList<Heir> Carriers { get; }

        /// <summary>Everyone of that generation the strip folds away (spouses included).</summary>
        public int People { get; }
    }

    /// <summary>
    /// Lays out the family for the tree screen: generations as rows, each
    /// person of the blood beside their spouse, their children centred under
    /// the couple in birth order, families side by side without overlap,
    /// cadet branches to the right of the founder's on the row their age fits.
    /// A view (<see cref="TreeView"/>) keeps what matters and folds the rest:
    /// the children of a shown person who left no one the view keeps become
    /// one stub that counts them and opens on a tap; generations above the
    /// eldest living person fold into <see cref="FoldedRows"/>. Nothing is
    /// lost: shown people, stubs and the folded rows always add up to
    /// everyone. Engine-free and linear in the size of the family.
    /// </summary>
    public sealed class FamilyTreeLayout
    {
        private readonly List<TreeNode> _nodes = new List<TreeNode>();
        private readonly List<TreeLink> _links = new List<TreeLink>();
        private readonly List<FoldedRow> _foldedRows = new List<FoldedRow>();
        private readonly Dictionary<int, TreeNode> _byId = new Dictionary<int, TreeNode>();
        private readonly Dictionary<int, TreeNode> _stubs = new Dictionary<int, TreeNode>();
        private readonly Bloodline _bloodline;
        private readonly Dictionary<int, double> _widths = new Dictionary<int, double>();
        private readonly Dictionary<int, int> _shift = new Dictionary<int, int>();
        private readonly HashSet<int> _kept = new HashSet<int>();
        private readonly ICollection<int> _opened;
        private readonly TreeView _view;
        private int _top;

        private FamilyTreeLayout(Bloodline bloodline, TreeView view, ICollection<int> opened)
        {
            _bloodline = bloodline;
            _view = view;
            _opened = opened ?? Array.Empty<int>();
        }

        public IReadOnlyList<TreeNode> Nodes => _nodes;

        public IReadOnlyList<TreeLink> Links => _links;

        /// <summary>The old generations folded above the tree, oldest first; empty when none are.</summary>
        public IReadOnlyList<FoldedRow> FoldedRows => _foldedRows;

        /// <summary>The view laid out.</summary>
        public TreeView View => _view;

        /// <summary>Width of the tree in slots.</summary>
        public double Width { get; private set; }

        /// <summary>Number of rows shown.</summary>
        public int Rows { get; private set; }

        /// <summary>The generation of the first row shown (0 is the founder's): the rows above it are in <see cref="FoldedRows"/>.</summary>
        public int FirstRow => _top;

        /// <summary>People drawn as people (not counting the ones inside stubs or folded rows).</summary>
        public int PeopleShown { get; private set; }

        /// <summary>People inside the stubs shown.</summary>
        public int PeopleInStubs { get; private set; }

        /// <summary>People inside the folded rows (their own stubs included).</summary>
        public int PeopleInFoldedRows { get; private set; }

        /// <summary>A person's node; null when they are folded away (or are the eldest of a stub: see <see cref="StubOf"/>).</summary>
        public TreeNode NodeOf(int personId) => _byId.TryGetValue(personId, out var node) ? node : null;

        /// <summary>The stub holding the folded children of <paramref name="parentId"/>, or null.</summary>
        public TreeNode StubOf(int parentId) => _stubs.TryGetValue(parentId, out var node) ? node : null;

        public IEnumerable<TreeNode> Stubs => _stubs.Values;

        /// <summary>The whole family, nothing folded (the layout before views existed).</summary>
        public static FamilyTreeLayout Of(Bloodline bloodline) => Of(bloodline, TreeView.All, null, true);

        /// <summary>
        /// Lays out <paramref name="view"/>. <paramref name="opened"/> holds the
        /// parents whose folded children the player opened; with
        /// <paramref name="oldRowsOpen"/> the old generations are drawn too.
        /// </summary>
        public static FamilyTreeLayout Of(Bloodline bloodline, TreeView view, ICollection<int> opened, bool oldRowsOpen)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var layout = new FamilyTreeLayout(bloodline, view, opened);
            layout.Keep();
            layout.FitCadets();
            layout._top = oldRowsOpen || view == TreeView.All ? 0 : layout.FirstKeptRow();
            double left = 0;
            foreach (var root in layout.ShownRoots())
            {
                if (layout.Kept(root) || layout._opened.Contains(root.Id))
                {
                    double width = layout.Measure(root);
                    layout.Place(root, left, width);
                    left += width;
                    continue;
                }

                // A whole branch with no one the view keeps (a cadet line that died out): one stub on its row.
                int folded = layout.Count(root);
                var stub = new TreeNode(root, left + 0.5, layout.RowOf(root) - layout._top, false, folded, root.Id);
                layout.Rows = Math.Max(layout.Rows, stub.Row + 1);
                layout._nodes.Add(stub);
                layout._stubs[root.Id] = stub;
                layout.PeopleInStubs += folded;
                left += 1;
            }

            layout.Width = left;
            layout.FoldRows();
            return layout;
        }

        // ---------- What the view keeps ----------

        private void Keep()
        {
            _kept.Clear();
            if (_view == TreeView.All) return;
            var heir = _bloodline.Current;
            foreach (var person in _bloodline.All)
            {
                bool keep = _view == TreeView.Living ? person.IsAlive : false;
                if (keep) KeepUp(person.IsBlood ? person : _bloodline.SpouseOf(person));
            }

            if (heir != null)
            {
                KeepUp(heir);
                if (_view == TreeView.Line)
                {
                    foreach (var child in _bloodline.ChildrenOf(heir)) KeepUp(child);
                }
            }
        }

        /// <summary>Keeps a person of the blood and every forebear above them.</summary>
        private void KeepUp(Heir person)
        {
            while (person != null && person.IsBlood && _kept.Add(person.Id)) person = _bloodline.ParentOf(person);
        }

        private bool Kept(Heir person) => _view == TreeView.All || _kept.Contains(person.Id);

        /// <summary>A child is drawn when the view keeps them or their parent's stub was opened.</summary>
        private bool Shown(Heir child) => Kept(child) || _opened.Contains(child.ParentId);

        /// <summary>The eldest row holding someone kept and alive (else the heir's): the rows above it fold.</summary>
        private int FirstKeptRow()
        {
            int top = int.MaxValue;
            foreach (var person in _bloodline.All)
            {
                // A widow who married in keeps her late spouse's row.
                var blood = person.IsBlood ? person : _bloodline.SpouseOf(person);
                if (blood == null || !person.IsAlive || !_kept.Contains(blood.Id)) continue;
                top = Math.Min(top, RowOf(blood));
            }

            if (top == int.MaxValue && _bloodline.Current != null) top = RowOf(_bloodline.Current);
            return top == int.MaxValue ? 0 : top;
        }

        // ---------- Rows ----------

        private int NaturalRow(Heir heir) => Math.Max(0, heir.Generation - LineageTuning.FirstGeneration);

        /// <summary>The person's generation row in the whole tree; a cadet branch is moved to the row its age fits.</summary>
        private int RowOf(Heir heir)
        {
            var root = heir;
            while (root.HasParent)
            {
                var parent = _bloodline.ParentOf(root);
                if (parent == null) break;
                root = parent;
            }

            return NaturalRow(heir) + (_shift.TryGetValue(root.Id, out int shift) ? shift : 0);
        }

        /// <summary>
        /// A cousin of a cadet branch has no parents in the tree: their row is
        /// the one whose people of the blood were born nearest their birth year.
        /// </summary>
        private void FitCadets()
        {
            var sum = new Dictionary<int, long>();
            var count = new Dictionary<int, int>();
            foreach (var person in _bloodline.All)
            {
                if (!person.IsBlood || person.Kin == Kin.Cadet) continue;
                int row = NaturalRow(person);
                sum[row] = (sum.TryGetValue(row, out long s) ? s : 0) + person.BirthYear;
                count[row] = (count.TryGetValue(row, out int c) ? c : 0) + 1;
            }

            foreach (var person in _bloodline.All)
            {
                if (person.Kin != Kin.Cadet || person.HasParent) continue;
                int best = NaturalRow(person);
                double bestGap = double.MaxValue;
                foreach (var pair in count)
                {
                    double gap = Math.Abs(sum[pair.Key] / (double)pair.Value - person.BirthYear);
                    if (gap < bestGap - 1e-9 || (Math.Abs(gap - bestGap) < 1e-9 && pair.Key > best))
                    {
                        bestGap = gap;
                        best = pair.Key;
                    }
                }

                _shift[person.Id] = best - NaturalRow(person);
            }
        }

        /// <summary>The people at the top of what is drawn: the founder and cadets, or, with old rows folded, the kept of the first row shown.</summary>
        private IEnumerable<Heir> ShownRoots()
        {
            foreach (var person in _bloodline.All)
            {
                if (!person.IsBlood || person.HasParent) continue;
                foreach (var root in RootsUnder(person)) yield return root;
            }
        }

        private IEnumerable<Heir> RootsUnder(Heir person)
        {
            int row = RowOf(person);
            if (row >= _top)
            {
                yield return person;
                yield break;
            }

            foreach (var child in _bloodline.ChildrenOf(person))
            {
                if (!Kept(child)) continue;
                foreach (var root in RootsUnder(child)) yield return root;
            }
        }

        // ---------- Placing ----------

        /// <summary>The children drawn under a person, in birth order, and how many people fold into their stub.</summary>
        private List<Heir> ShownChildren(Heir person, out int folded, out Heir eldestFolded)
        {
            var shown = new List<Heir>();
            folded = 0;
            eldestFolded = null;
            foreach (var child in _bloodline.ChildrenOf(person))
            {
                if (Shown(child))
                {
                    shown.Add(child);
                    continue;
                }

                if (eldestFolded == null) eldestFolded = child;
                folded += Count(child);
            }

            return shown;
        }

        /// <summary>A person, their spouse and everyone below them.</summary>
        private int Count(Heir person)
        {
            int count = _bloodline.SpouseOf(person) != null ? 2 : 1;
            foreach (var child in _bloodline.ChildrenOf(person)) count += Count(child);
            return count;
        }

        /// <summary>Slots a person's family takes: one for them, one for a spouse, or the width of their children (a stub takes one).</summary>
        private double Measure(Heir person)
        {
            double self = _bloodline.SpouseOf(person) != null ? 2 : 1;
            double children = 0;
            var shown = ShownChildren(person, out int folded, out _);
            foreach (var child in shown) children += Measure(child);
            if (folded > 0) children += 1;
            double width = Math.Max(self, children);
            _widths[person.Id] = width;
            return width;
        }

        private void Place(Heir person, double left, double width)
        {
            var spouse = _bloodline.SpouseOf(person);
            double centre = left + width / 2;
            int row = RowOf(person) - _top;
            Rows = Math.Max(Rows, row + 1);
            double x = spouse != null ? centre - 0.5 : centre;
            Add(new TreeNode(person, x, row, false));
            PeopleShown++;
            if (spouse != null)
            {
                Add(new TreeNode(spouse, centre + 0.5, row, true));
                PeopleShown++;
                _links.Add(new TreeLink(TreeLinkKind.Couple, x, row, centre + 0.5, row, person.IsAlive || spouse.IsAlive));
            }

            var children = ShownChildren(person, out int folded, out var eldest);
            double total = folded > 0 ? 1 : 0;
            foreach (var child in children) total += _widths[child.Id];
            double next = left + (width - total) / 2;
            foreach (var child in children)
            {
                double childWidth = _widths[child.Id];
                Place(child, next, childWidth);
                var node = _byId[child.Id];
                bool couple = spouse != null && child.OtherParentId == spouse.Id;
                _links.Add(new TreeLink(TreeLinkKind.Descent, couple ? centre : x, row, node.X, node.Row, child.IsAlive, couple));
                next += childWidth;
            }

            if (folded > 0)
            {
                var stub = new TreeNode(eldest, next + 0.5, row + 1, false, folded, person.Id);
                Rows = Math.Max(Rows, row + 2);
                _nodes.Add(stub);
                _stubs[person.Id] = stub;
                PeopleInStubs += folded;
                _links.Add(new TreeLink(TreeLinkKind.Descent, spouse != null ? centre : x, row, stub.X, stub.Row, false, spouse != null));
            }
        }

        private void Add(TreeNode node)
        {
            _nodes.Add(node);
            _byId[node.Person.Id] = node;
        }

        /// <summary>The old generations above the first row shown, one short row each: who carried the house, and how many it holds.</summary>
        private void FoldRows()
        {
            PeopleInFoldedRows = _bloodline.All.Count - PeopleShown - PeopleInStubs;
            if (_top == 0) return;
            var carriers = new List<Heir>[_top];
            var people = new int[_top];
            for (int i = 0; i < _top; i++) carriers[i] = new List<Heir>();
            var drawn = new HashSet<int>();
            foreach (var node in _nodes)
            {
                if (!node.IsStub) drawn.Add(node.Person.Id);
            }

            var inStub = new HashSet<int>();
            foreach (var stub in _stubs)
            {
                if (stub.Value.Person.Id == stub.Key)
                {
                    Mark(stub.Value.Person, inStub);
                    continue;
                }

                var parent = _bloodline.Get(stub.Key);
                foreach (var child in _bloodline.ChildrenOf(parent))
                {
                    if (!Shown(child)) Mark(child, inStub);
                }
            }

            foreach (var person in _bloodline.All)
            {
                if (drawn.Contains(person.Id) || inStub.Contains(person.Id)) continue;
                var blood = person.IsBlood ? person : _bloodline.SpouseOf(person) ?? person;
                int row = Math.Min(_top - 1, Math.Max(0, RowOf(blood)));
                people[row]++;
                if (person.IsBlood && _kept.Contains(person.Id)) carriers[row].Add(person);
            }

            for (int i = 0; i < _top; i++) _foldedRows.Add(new FoldedRow(i, carriers[i], people[i]));
        }

        private void Mark(Heir person, HashSet<int> into)
        {
            into.Add(person.Id);
            var spouse = _bloodline.SpouseOf(person);
            if (spouse != null) into.Add(spouse.Id);
            foreach (var child in _bloodline.ChildrenOf(person)) Mark(child, into);
        }
    }
}
