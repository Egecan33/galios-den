using System.Globalization;
using NUnit.Framework;

namespace GaliosDen.Game.Tests
{
    /// <summary>The started game runs in the invariant culture, whatever this device is set to.</summary>
    public sealed class CultureBootTests
    {
        [Test]
        public void The_boot_puts_the_den_culture_in_force() =>
            Assert.That(CultureInfo.CurrentCulture, Is.EqualTo(CultureInfo.InvariantCulture));
    }
}
