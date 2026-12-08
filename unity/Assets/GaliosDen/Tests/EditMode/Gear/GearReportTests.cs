using System;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The "Gear" tables of docs/BALANCE.md.</summary>
    public sealed class GearReportTests
    {
        [Test]
        public void The_gear_report_has_every_table()
        {
            string text = GearReport.Markdown(12, 1, 30);
            foreach (string section in new[] { "### Gear power", "### Gear in play", "### Boss bands", "### Gear found per run", "### The shrine", "### Packs", "### Economy with the shrine" })
            {
                Assert.That(text.Contains(section), Is.True, section);
            }
        }

        /// <summary>Prints the gear report (docs/BALANCE.md uses 2000 runs, 16 families and 5000 shrines; a few minutes). GEAR_RUNS, GEAR_FAMILIES and GEAR_SHRINES override the sizes.</summary>
        [Test, Explicit("Prints the gear balance report; slow.")]
        public void Print_the_gear_report()
        {
            TestContext.WriteLine(GearReport.Markdown(Size("GEAR_RUNS", 2000), Size("GEAR_FAMILIES", 16), Size("GEAR_SHRINES", 5000)));
        }

        private static int Size(string name, int fallback)
        {
            string text = Environment.GetEnvironmentVariable(name);
            return int.TryParse(text, out int value) && value > 0 ? value : fallback;
        }
    }
}
