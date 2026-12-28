using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>A player with a keyboard or a controller is never told to use a finger.</summary>
    public sealed class InstructionsByKeysTests
    {
        private static readonly Regex Finger = new Regex(@"\b(tap|swipe|drag|finger|trace|draw)\b", RegexOptions.IgnoreCase);

        private static IEnumerable<string> Lines() =>
            PatternCatalog.All.Select(p => p.HowToByKeys).Concat(MinigameCatalog.All.Select(m => m.RuleByKeys));

        [Test]
        public void No_instruction_for_keys_asks_for_a_finger()
        {
            Assert.That(Lines().Where(l => string.IsNullOrEmpty(l) || Finger.IsMatch(l)), Is.Empty);
        }

        [Test]
        public void An_instruction_that_asks_for_a_finger_has_one_for_keys()
        {
            foreach (var pattern in PatternCatalog.All.Where(p => Finger.IsMatch(p.HowTo))) Assert.That(pattern.HowToByKeys, Is.Not.EqualTo(pattern.HowTo), pattern.Name);
            foreach (var game in MinigameCatalog.All.Where(m => Finger.IsMatch(m.RuleLine))) Assert.That(game.RuleByKeys, Is.Not.EqualTo(game.RuleLine), game.GameName);
        }
    }
}
