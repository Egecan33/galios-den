using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The <c>?stock=1</c> playtest switch: turns a fresh family into one that
    /// has been down a while, so a tester can reach the late screens (curses,
    /// the pact, the manor, feats, Boss Rush and the Gauntlet) without
    /// playing to floor 15 first. Never used on a saved family.
    /// </summary>
    public static class PlaytestStock
    {
        public static void Apply(Progression family, ulong seed)
        {
            var random = new SeededRandom(seed + 101);
            family.TutorialDone = true;
            foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);

            // One long escape past every boss but the secret one: unlocks the modes, the curses and the pact, and pays.
            var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 15, GoldCarried = 30000 };
            foreach (var boss in BossCatalog.All)
            {
                if (BossCatalog.IsSecret(boss.Id)) continue;
                past.Stats.BossesDefeated.Add(boss.Id);
                past.Stats.EnemiesMet.Add(boss.EnemyId);
                past.Stats.EnemiesDefeated.Add(boss.EnemyId);
            }

            foreach (var enemy in EnemyCatalog.AllCommons)
            {
                past.Stats.EnemiesMet.Add(enemy.Id);
                past.Stats.EnemiesDefeated.Add(enemy.Id);
            }

            family.Record(past);
            // This family's story was never played, so its scenes are not owed: they wait in the Codex.
            foreach (var scene in Scenes.All)
            {
                if (Scenes.Happened(family, scene)) family.MarkSeen(scene);
            }

            family.OfferChildren(random);
            family.ChooseHeir(0);

            // Part of the manor, a second class, and a satchel of gear from the shrine.
            foreach (var building in new[] { BuildingId.Forge, BuildingId.Forge, BuildingId.Infirmary, BuildingId.Apothecary, BuildingId.Nursery, BuildingId.TrainingYard })
                family.TryBuild(building);
            family.TryUnlock(HeroClassId.Duelist);
            family.PullShrine(10, random);
            family.EquipBest();
        }
    }
}
