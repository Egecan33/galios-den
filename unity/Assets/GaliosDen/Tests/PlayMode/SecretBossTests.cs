using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Ultimate Galio in the game layer: the gate does not name him before he
    /// is met, and his catalogue entry builds the red-eyed Galio.
    /// </summary>
    public sealed class SecretBossTests
    {
        private static Run NewRun(GameModeId mode = GameModeId.Bloodline) =>
            new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), 1, mode));

        [Test]
        public void The_gate_names_the_rotation_boss_but_not_the_one_the_Keepers_fall_wakes()
        {
            var run = NewRun();
            Assert.That(GameDirector.BossNameFor(run, 18), Is.EqualTo("Gatekeeper Galio"));
            Assert.That(GameDirector.BossNameFor(run, 17), Is.Null);

            run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            string name = GameDirector.BossNameFor(run, 18);
            Assert.That(name, Is.EqualTo(GameDirector.SecretBossName));
            Assert.That(name.Contains("Galio"), Is.False, name);
            Assert.That(name.Contains("Ultimate"), Is.False, name);
            Assert.That(GameDirector.BossNameFor(run, 3), Is.EqualTo("Gatekeeper Galio"));
            Assert.That(GameDirector.BossNameFor(run, 21), Is.EqualTo("The Hexmother"));

            run.Stats.BossesDefeated.Add(BossId.UltimateGalio);
            Assert.That(GameDirector.BossNameFor(run, 33), Is.EqualTo("Gatekeeper Galio"), "he wakes once per run");
        }

        [Test]
        public void Modes_without_a_gate_boss_still_name_none()
        {
            Assert.That(GameDirector.BossNameFor(null, 18), Is.Null);
            foreach (var mode in new[] { GameModeId.BossRush, GameModeId.Gauntlet })
            {
                var run = NewRun(mode);
                run.Stats.BossesDefeated.Add(BossId.FirstKeeper);
                Assert.That(GameDirector.BossNameFor(run, 18), Is.Null, mode.ToString());
            }

            var classic = NewRun(GameModeId.Classic);
            classic.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            Assert.That(GameDirector.BossNameFor(classic, 18), Is.EqualTo("Gatekeeper Galio"), "Classic never wakes him");
        }

        [Test]
        public void His_catalogue_entry_builds_Galio_in_wrath_and_taller()
        {
            var art = Resources.Load<GameArt>("GameArt");
            Assert.That(art, Is.Not.Null, "GameArt should load from Resources.");
            var cast = new CastBuilder(new ModelKit(art));
            var holder = new GameObject("SecretBossTests").transform;
            try
            {
                var gatekeeper = cast.Enemy(holder, EnemyCatalog.Galio);
                var ultimate = cast.Enemy(holder, EnemyCatalog.UltimateGalio);
                var model = GalioModel.Of(ultimate);
                Assert.That(model, Is.Not.Null, "Ultimate Galio is built as a GalioModel.");
                Assert.That(model.Wrath, Is.True);
                Assert.That(GalioModel.Of(gatekeeper).Wrath, Is.False);
                Assert.That(ultimate.transform.localScale.y, Is.GreaterThan(gatekeeper.transform.localScale.y * 1.05f));
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
        }
    }
}
