using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Put on something that takes a tap but is not a <see cref="UnityEngine.UI.Button"/>
    /// (a switch, the seal that is held down), so the focus ring can stand on
    /// it like on any button. Buttons need nothing: the ring finds them itself.
    /// </summary>
    public sealed class FocusMark : MonoBehaviour
    {
        internal static readonly List<FocusMark> All = new List<FocusMark>(32);

        /// <summary>It is held, not tapped: the finger goes down with the key and up with it.</summary>
        public bool Holds;

        /// <summary>It lies on a button that does the same (a switch on its settings row): the ring stands on the row.</summary>
        internal bool OnButton => transform.parent != null && transform.parent.GetComponentInParent<UnityEngine.UI.Selectable>() != null;

        /// <summary>Marks <paramref name="target"/> once.</summary>
        public static FocusMark On(GameObject target, bool holds = false)
        {
            if (!target.TryGetComponent<FocusMark>(out var mark)) mark = target.AddComponent<FocusMark>();
            mark.Holds = holds;
            return mark;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);
    }

    /// <summary>What lies under it (a page's header) is only where the ring starts when the page itself has nothing.</summary>
    public sealed class FocusLast : MonoBehaviour
    {
    }

    /// <summary>
    /// A row of tabs that Q and E, or a pad's shoulders, walk through. Put on
    /// the row's own object: it works while that object is on screen and no
    /// sheet lies over it.
    /// </summary>
    public sealed class FocusTabs : MonoBehaviour
    {
        internal static readonly List<FocusTabs> All = new List<FocusTabs>(4);

        /// <summary>Asked for the next tab (1) or the one before (-1).</summary>
        public Action<int> Step;

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);
    }
}
