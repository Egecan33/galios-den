using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The house key: sixteen letters nobody can guess, easy to read out, and read back however they were written down.</summary>
    public sealed class HouseKeyTests
    {
        private const string Key = "7K3MQ9TZ4B8XW2NC";

        [Test]
        public void A_new_key_has_sixteen_letters_of_the_alphabet_and_never_comes_twice()
        {
            var seen = new HashSet<string>();
            var letters = new HashSet<char>();
            for (int i = 0; i < 400; i++)
            {
                string key = HouseKey.Make();
                Assert.That(HouseKey.IsKey(key), Is.True, key);
                Assert.That(seen.Add(key), Is.True, "the same key twice");
                letters.UnionWith(key);
            }

            Assert.That(letters.Count, Is.EqualTo(32), "every letter of the alphabet is used");
            Assert.That(letters.Overlaps("ILOU"), Is.False, "letters that read as others are left out");
        }

        [Test]
        public void It_is_shown_in_fours_and_that_reads_back_as_the_same_key()
        {
            Assert.That(HouseKey.Show(Key), Is.EqualTo("7K3M-Q9TZ-4B8X-W2NC"));
            Assert.That(HouseKey.TryRead(HouseKey.Show(Key), out string back), Is.True);
            Assert.That(back, Is.EqualTo(Key));
            Assert.That(HouseKey.Show(null), Is.Empty);
            Assert.That(HouseKey.Show("short"), Is.Empty);
        }

        [TestCase("7K3M-Q9TZ-4B8X-W2NC")]
        [TestCase("7k3m-q9tz-4b8x-w2nc")]
        [TestCase("  7K3MQ9TZ4B8XW2NC\n")]
        [TestCase("7K3M Q9TZ 4B8X W2NC")]
        [TestCase("7K3M – Q9TZ — 4B8X ‑ W2NC")]
        [TestCase("7K3M-Q9TZ-\n4B8X-W2NC")]
        [TestCase("7K3M\u200B-Q9TZ-4B8X-W2NC\uFEFF")]
        [TestCase("7K3MQ9TZ 4B8XW2NC")]
        [TestCase("7K 3M Q9 TZ 4B 8X W2 NC")]
        [TestCase("The key of my house: 7K3M-Q9TZ-4B8X-W2NC. Do not lose it!")]
        [TestCase("anahtar (7k3m-q9tz-4b8x-w2nc) şifre değil")]
        [TestCase("key 7K3MQ9TZ4B8XW2NC ok")]
        [TestCase("house key 7K3M Q9TZ 4B8X W2NC thanks")]
        public void It_is_read_back_however_it_was_written_down(string text)
        {
            Assert.That(HouseKey.TryRead(text, out string key), Is.True);
            Assert.That(key, Is.EqualTo(Key));
        }

        [Test]
        public void Letters_that_look_like_a_digit_are_read_as_that_digit()
        {
            Assert.That(HouseKey.TryRead("OK3M-Q9TZ-4I8X-LlNo", out string key), Is.True);
            Assert.That(key, Is.EqualTo("0K3MQ9TZ418X11N0"));
            Assert.That(HouseKey.TryRead("OK3M-Q9TZ-4\u01308X-\u01311NO", out key), Is.True, "a Turkish keyboard's dotted and dotless i");
            Assert.That(key, Is.EqualTo("0K3MQ9TZ418X11N0"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("hello")]
        [TestCase("7K3M-Q9TZ-4B8X")]
        [TestCase("7K3M-Q9TZ-4B8X-W2N")]
        [TestCase("7K3M-Q9TZ-4B8X-W2NU")]
        [TestCase("7K3M-Q9TZ-4B8X-W2NCA")]
        [TestCase("7K3M-Q9TZ-4B8X-W2NÇ")]
        [TestCase("3f2a9c1e-7b4d-4e8a-9c3b-1d2e3f4a5b6c")]
        [TestCase("I told them that then they went home and slept")]
        [TestCase("Our responsibilities are many")]
        [TestCase("https://example.com/7K3MQ9TZ4B8XW2NC==")]
        public void Other_text_holds_no_key(string text)
        {
            Assert.That(HouseKey.TryRead(text, out string key), Is.False, key);
            Assert.That(key, Is.Null);
        }

        [Test]
        public void A_house_code_is_never_taken_for_a_key()
        {
            for (int i = 0; i < 40; i++)
            {
                string code = BackupCode.Write("{\"version\":2,\"n\":\"" + string.Join(" ", Enumerable.Range(i, 90).Select(n => (n * 7919).ToString("x"))) + "\"}");
                Assert.That(HouseKey.TryRead(code, out _), Is.False, code);
            }
        }
    }
}
