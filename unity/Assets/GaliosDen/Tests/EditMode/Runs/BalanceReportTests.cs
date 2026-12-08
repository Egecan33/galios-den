using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The balance report behind docs/BALANCE.md.</summary>
    public sealed class BalanceReportTests
    {
        [Test]
        public void The_report_has_every_table()
        {
            string text = BalanceReport.Markdown(12, 1);
            foreach (string section in new[] { "### Bands", "### Runs", "### Biomes", "### Enemies", "### Classes", "### Genes", "### Economy" })
            {
                Assert.That(text.Contains(section), Is.True, section);
            }
        }

        /// <summary>Prints the full report (docs/BALANCE.md uses 2000 runs and 16 families; a few minutes).</summary>
        [Test, Explicit("Prints the full balance report; slow.")]
        public void Print_the_balance_report()
        {
            TestContext.WriteLine(BalanceReport.Markdown(2000, 16));
        }
    }
}
