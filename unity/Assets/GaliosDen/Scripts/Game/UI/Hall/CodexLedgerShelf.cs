using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Story;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex shelf of the torn ledger (unity/DESIGN.md, "The ledger"): all
    /// twenty-four pages in their order, a gap for each that is still missing
    /// with a word on when it turns up, and her words on the ones the family
    /// has found.
    /// </summary>
    public static class CodexLedgerShelf
    {
        public const string Id = "ledger";

        internal static IEnumerable<CodexEntry> Entries(Progression family)
        {
            foreach (var page in LedgerPages.All)
            {
                bool found = family.Story.HasPage(page.Number);
                var entry = new CodexEntry(page.Key, found ? page.Title : Loc.Format("Page {0}", ("0", page.Number)), found, LedgerLeaf.PictureOf(page))
                {
                    Page = page,
                };
                if (found) entry.Fact(string.Empty, page.Text);
                else entry.Fact(string.Empty, page.Hint, true);
                yield return entry;
            }
        }
    }
}
