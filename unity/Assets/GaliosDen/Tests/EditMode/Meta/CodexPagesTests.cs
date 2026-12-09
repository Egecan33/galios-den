using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The Codex remembers which pages the player opened, so a known entry can wear a NEW mark until it is read.</summary>
    public sealed class CodexPagesTests
    {
        [Test]
        public void A_page_is_read_once()
        {
            var codex = new Codex();
            Assert.That(codex.HasRead("enemy:gravedigger"), Is.False);
            Assert.That(codex.Read("enemy:gravedigger"), Is.True);
            Assert.That(codex.Read("enemy:gravedigger"), Is.False);
            Assert.That(codex.HasRead("enemy:gravedigger"), Is.True);
            Assert.That(codex.Read(""), Is.False);
            Assert.That(codex.Read(null), Is.False);
            Assert.That(codex.HasRead(null), Is.False);
        }

        [Test]
        public void A_new_family_tracks_pages_from_the_start()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            Assert.That(family.Codex.PagesPredateTracking, Is.False);
            Assert.That(family.Codex.ReadPages, Is.Empty);
        }

        [Test]
        public void Read_pages_survive_a_save()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            family.Codex.Read("gene:Lucky");
            family.Codex.Read("lesson:attack:Strike");
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Codex.HasRead("gene:Lucky"), Is.True);
            Assert.That(loaded.Codex.HasRead("lesson:attack:Strike"), Is.True);
            Assert.That(loaded.Codex.HasRead("enemy:gravedigger"), Is.False);
            Assert.That(loaded.Codex.PagesPredateTracking, Is.False);
        }

        [Test]
        public void A_save_from_before_pages_were_kept_reads_everything_it_knew_once()
        {
            var save = Progression.NewGame(new SeededRandom(3)).ToSaveData();
            save.codex.pages = null;
            save.codex.pagesKept = false;
            var loaded = new Progression(save);
            Assert.That(loaded.Codex.PagesPredateTracking, Is.True);
            Assert.That(loaded.Codex.ReadPages, Is.Empty);

            int added = loaded.Codex.ReadAll(new[] { "enemy:gravedigger", "gene:Lucky", "gene:Lucky" });
            Assert.That(added, Is.EqualTo(2));
            Assert.That(loaded.Codex.PagesPredateTracking, Is.False);
            var again = new Progression(loaded.ToSaveData());
            Assert.That(again.Codex.PagesPredateTracking, Is.False);
            Assert.That(again.Codex.HasRead("enemy:gravedigger"), Is.True);
        }
    }
}
