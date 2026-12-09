using System.IO;
using System.Linq;
using GaliosDen.Core.Locale;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// After a PlayMode run in a pinned language (GALIOSDEN_LANG=tr), writes the
/// English texts that reached the screen without an entry, and those that
/// were translated only in parts, to Gallery/LocReport/runtime-&lt;lang&gt;-*.txt:
/// the runtime half of the missing report.
/// </summary>
[SetUpFixture]
public sealed class LocCapture
{
    [OneTimeTearDown]
    public void AtEnd() => Write();

    /// <summary>Writes what the active translator has met so far (the overflow pass calls it after every screen).</summary>
    public static void Write()
    {
        var active = Loc.Active;
        if (active == null || Loc.Pinned == null) return;
        string dir = Path.Combine(Application.dataPath, "..", "Gallery", "LocReport");
        Directory.CreateDirectory(dir);
        string Esc(string t) => t.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t");
        File.WriteAllLines(Path.Combine(dir, "runtime-" + active.Language + "-missing.txt"), active.Misses.OrderBy(t => t).Select(Esc));
        File.WriteAllLines(Path.Combine(dir, "runtime-" + active.Language + "-assembled.txt"), active.Assembled.OrderBy(t => t).Select(Esc));
    }
}
