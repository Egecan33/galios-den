using System;
using GaliosDen.Editor;
using NUnit.Framework;

namespace GaliosDen.Game.EditTests
{
    /// <summary>
    /// Renders the sheets of <see cref="FigureStudio"/> without opening the editor by hand:
    /// <c>GALIOS_FIGURES="heroes; roster:people; close:grump; fight; stats"</c>, into
    /// <c>unity/Gallery/figures</c> or the folder <c>GALIOS_FIGURES_OUT</c> names. Skipped without the first.
    /// </summary>
    public sealed class FigureSheets
    {
        [Test]
        public void Render()
        {
            string request = Environment.GetEnvironmentVariable("GALIOS_FIGURES");
            if (string.IsNullOrEmpty(request)) Assert.Ignore("Set GALIOS_FIGURES to the sheets to render.");
            FigureStudio.Run(request, Environment.GetEnvironmentVariable("GALIOS_FIGURES_OUT") ?? "figures");
        }
    }
}
