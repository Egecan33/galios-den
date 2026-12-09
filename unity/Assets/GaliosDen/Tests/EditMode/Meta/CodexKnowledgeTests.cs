using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The Codex learns an enemy by meeting it: a little each fight, all of it after 5 to 8.</summary>
    public class CodexKnowledgeTests
    {
        [Test]
        public void Knowledge_grows_in_tiers_and_is_full_at_the_needed_meetings()
        {
            Assert.That(CodexKnowledge.Tier(0, 8), Is.EqualTo(0));
            Assert.That(CodexKnowledge.Tier(1, 8), Is.EqualTo(1));
            Assert.That(CodexKnowledge.Tier(3, 8), Is.EqualTo(2));
            Assert.That(CodexKnowledge.Tier(6, 8), Is.EqualTo(3));
            Assert.That(CodexKnowledge.Tier(8, 8), Is.EqualTo(4));
            Assert.That(CodexKnowledge.Tier(5, 5), Is.EqualTo(4));
            for (int tier = 1; tier <= 4; tier++) Assert.That(CodexKnowledge.Tier(CodexKnowledge.MeetingsFor(tier, 8), 8), Is.EqualTo(tier));
        }

        [Test]
        public void Each_meeting_tier_reveals_one_more_fact_about_every_enemy()
        {
            foreach (var enemy in EnemyCatalog.All().Concat(DenRoster.NewEnemies))
            {
                int needed = CodexKnowledge.Needed(enemy);
                Assert.That(needed >= 5 && needed <= 10, Is.True, enemy.Id);
                int known = -1;
                for (int tier = 1; tier <= 4; tier++)
                {
                    var facts = CodexKnowledge.Facts(enemy, CodexKnowledge.MeetingsFor(tier, needed));
                    int now = facts.Count(f => f.Known);
                    Assert.That(now, Is.GreaterThan(known), enemy.Id + " tier " + tier);
                    known = now;
                }

                Assert.That(CodexKnowledge.Facts(enemy, needed).All(f => f.Known && f.Text.Length > 0), Is.True, enemy.Id + " is not fully known at " + needed);
                Assert.That(CodexKnowledge.Facts(enemy, 0).Any(f => f.Known), Is.False, enemy.Id);
            }
        }

        [Test]
        public void The_seen_line_names_the_creature_and_never_shows_its_id()
        {
            foreach (var enemy in EnemyCatalog.All().Concat(DenRoster.NewEnemies))
            {
                var seen = CodexKnowledge.Facts(enemy, 1).First(f => f.Label == "Seen");
                Assert.That(seen.Known, Is.True, enemy.Id);
                Assert.That(seen.Text, Does.StartWith(enemy.Name), enemy.Id + " says " + seen.Text);
                Assert.That(seen.Text, Does.Contain(" "), enemy.Id + " says only " + seen.Text);
            }

            Assert.That(CodexKnowledge.Facts(EnemyCatalog.Find("gravedigger"), 1)[0].Text, Is.EqualTo("Gravedigger, a humanoid of the den."));
            Assert.That(CodexKnowledge.Kind(Archetype.Undead), Is.EqualTo("an undead"));
        }

        [Test]
        public void Meetings_add_up_across_runs_and_survive_a_save()
        {
            var family = Progression.NewGame(new SeededRandom(5));
            string key = CodexKnowledge.EnemyKey("gravedigger");
            for (int run = 0; run < 3; run++)
            {
                var stats = new RunStats();
                stats.Meet(key);
                stats.Meet(key);
                family.Codex.Absorb(stats);
            }

            Assert.That(family.Codex.Meetings(key), Is.EqualTo(6));
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Codex.Meetings(key), Is.EqualTo(6));
            Assert.That(loaded.Codex.Meetings(CodexKnowledge.EnemyKey("bone-hound")), Is.EqualTo(0));
        }
    }
}
