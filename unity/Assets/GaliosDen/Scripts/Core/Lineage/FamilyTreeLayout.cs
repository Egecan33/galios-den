using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>One person's place in the drawn tree, in slots and rows.</summary>
    public sealed class TreeNode
    {
        internal TreeNode(Heir person, double x, int row, bool marriedIn)
        {
            Person = person;
            X = x;
            Row = row;
            MarriedIn = marriedIn;
        }

        public Heir Person { get; }

        /// <summary>Centre of the node, in slots from the left edge.</summary>
        public double X { get; }

        /// <summary>Generation row: 0 is the founder's.</summary>
        public int Row { get; }

        /// <summary>Drawn beside their spouse as someone who married in.</summary>
        public bool MarriedIn { get; }
    }

    /// <summary>What a line in the tree joins.</summary>
    public enum TreeLinkKind
    {
        /// <summary>A couple, side by side on one row.</summary>
        Couple,

        /// <summary>From a couple (or a lone parent) down to one child.</summary>
        Descent,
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

    /// <summary>
    /// Lays out the whole family for the tree screen: generations as rows,
    /// each person of the blood beside their spouse, their children centred
    /// under the couple, families side by side without overlap, cadet
    /// branches to the right of the founder's. Engine-free and linear in the
    /// size of the family, so a tree of hundreds lays out at once; the screen
    /// only builds the nodes it shows.
    /// </summary>
    public sealed class FamilyTreeLayout
    {
        private readonly List<TreeNode> _nodes = new List<TreeNode>();
        private readonly List<TreeLink> _links = new List<TreeLink>();
        private readonly Dictionary<int, TreeNode> _byId = new Dictionary<int, TreeNode>();
        private readonly Bloodline _bloodline;
        private readonly Dictionary<int, double> _widths = new Dictionary<int, double>();

        private FamilyTreeLayout(Bloodline bloodline)
        {
            _bloodline = bloodline;
        }

        public IReadOnlyList<TreeNode> Nodes => _nodes;

        public IReadOnlyList<TreeLink> Links => _links;

        /// <summary>Width of the tree in slots.</summary>
        public double Width { get; private set; }

        /// <summary>Number of generation rows.</summary>
        public int Rows { get; private set; }

        public TreeNode NodeOf(int personId) => _byId.TryGetValue(personId, out var node) ? node : null;

        public static FamilyTreeLayout Of(Bloodline bloodline)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var layout = new FamilyTreeLayout(bloodline);
            double left = 0;
            foreach (var root in Roots(bloodline))
            {
                double width = layout.Measure(root);
                layout.Place(root, left, width);
                left += width;
            }

            layout.Width = left;
            return layout;
        }

        /// <summary>The founder first, then cadets in the order they were summoned.</summary>
        private static IEnumerable<Heir> Roots(Bloodline bloodline)
        {
            foreach (var heir in bloodline.All)
            {
                if (heir.IsBlood && !heir.HasParent) yield return heir;
            }
        }

        private static int RowOf(Heir heir) => Math.Max(0, heir.Generation - LineageTuning.FirstGeneration);

        /// <summary>Slots a person's family takes: one for them, one for a spouse, or the width of their children.</summary>
        private double Measure(Heir person)
        {
            double self = _bloodline.SpouseOf(person) != null ? 2 : 1;
            double children = 0;
            foreach (var child in _bloodline.ChildrenOf(person)) children += Measure(child);
            double width = Math.Max(self, children);
            _widths[person.Id] = width;
            return width;
        }

        private void Place(Heir person, double left, double width)
        {
            var spouse = _bloodline.SpouseOf(person);
            double centre = left + width / 2;
            int row = RowOf(person);
            Rows = Math.Max(Rows, row + 1);
            double x = spouse != null ? centre - 0.5 : centre;
            Add(new TreeNode(person, x, row, false));
            if (spouse != null)
            {
                Add(new TreeNode(spouse, centre + 0.5, row, true));
                _links.Add(new TreeLink(TreeLinkKind.Couple, x, row, centre + 0.5, row, person.IsAlive || spouse.IsAlive));
            }

            var children = _bloodline.ChildrenOf(person);
            double total = 0;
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
        }

        private void Add(TreeNode node)
        {
            _nodes.Add(node);
            _byId[node.Person.Id] = node;
        }
    }
}
