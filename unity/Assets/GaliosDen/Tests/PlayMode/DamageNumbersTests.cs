using System.Collections;
using System.Linq;
using System.Reflection;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>The damage an enemy takes: lanes, weight, the finisher's sum, and the heirs who do not see it.</summary>
    public sealed class DamageNumbersTests
    {
        private static GameDirector Director => GameDirector.Current;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        [Test]
        public void A_heavier_blow_prints_larger()
        {
            float side = DamageNumbers.SizeOf(6, 200, false, false, false);
            float slash = DamageNumbers.SizeOf(6, 200, true, false, false);
            float crit = DamageNumbers.SizeOf(6, 200, true, true, false);
            float finisher = DamageNumbers.SizeOf(6, 200, true, true, true);
            Assert.That(side, Is.LessThan(slash));
            Assert.That(slash, Is.LessThan(crit));
            Assert.That(crit, Is.LessThan(finisher));
            Assert.That(DamageNumbers.SizeOf(50, 200, true, false, false), Is.GreaterThan(slash), "a large bite out of its health shows");
        }

        /// <summary>The report behind this: 25, 26 and 28 of one chain were printed on the same spot at the right edge.</summary>
        [UnityTest]
        public IEnumerator Numbers_that_come_fast_never_stand_on_each_other()
        {
            foreach (var size in new[] { new Vector2Int(780, 1688), new Vector2Int(780, 1328), new Vector2Int(1080, 1920) })
            {
                yield return GearDenTests.Descend(family => family.TutorialDone = true);
                yield return UiHarness.Resolution(size.x, size.y);
                var damage = UiHarness.Context.Popups.Damage;
                var root = (RectTransform)UiHarness.Context.Popups.transform;
                var at = Director.Presenter.Enemy.Focus + Vector3.right * 0.7f;
                var rects = new Rect[10];
                for (int i = 0; i < 6; i++)
                {
                    damage.Show((21 + i * 13).ToString(), 21 + i * 13, at, Color.white, i % 2 == 0 ? 72f : 96f);
                    yield return UiHarness.Wait(CombatPresenter.NumberSpacing);
                    int n = damage.Active(rects);
                    Assert.That(n, Is.GreaterThan(0));
                    for (int a = 0; a < n; a++)
                    {
                        Assert.That(rects[a].xMin, Is.GreaterThanOrEqualTo(0f), "cut on the left");
                        Assert.That(rects[a].xMax, Is.LessThanOrEqualTo(root.rect.width), "cut on the right");
                        for (int b = a + 1; b < n; b++) Assert.That(rects[a].Overlaps(rects[b]), Is.False, $"{size}: number {a} {rects[a]} stands on number {b} {rects[b]}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator The_finisher_of_a_stagger_sums_its_slashes()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var damage = UiHarness.Context.Popups.Damage;
            var at = Director.Presenter.Enemy.Focus + Vector3.right * 0.7f;
            damage.BeginRow();
            foreach (int slash in new[] { 12, 13, 12 })
            {
                damage.Show(slash.ToString(), slash, at, Color.white, 64f, true);
                yield return UiHarness.Wait(0.15f);
            }

            damage.Finish("40", 40, at, Color.yellow, 110f);
            Assert.That(damage.LastTotal, Is.EqualTo(77));
            var labels = UiHarness.Context.Popups.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Damage").ToArray();
            Assert.That(labels.Any(t => t.isActiveAndEnabled && t.text == "40"), Is.True, "the finisher's own number is read first");
            yield return UiHarness.Wait(0.62f);
            Assert.That(labels.Where(t => t.isActiveAndEnabled).Select(t => t.GetParsedText()), Is.EqualTo(new[] { "77" }), "only the sum is left");

            damage.Clear();
            damage.Finish("40", 40, at, Color.yellow, 110f);
            Assert.That(damage.LastTotal, Is.EqualTo(0), "a finisher alone has nothing to add");
        }

        /// <summary>Two genes promised this on their cards and nothing did it.</summary>
        [UnityTest]
        public IEnumerator A_Squeamish_heir_sees_no_damage_and_an_Optimist_no_wound_of_their_own()
        {
            yield return GearDenTests.Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var presenter = Director.Presenter;
            var heir = c.Progression.Bloodline.Current;
            var enemy = presenter.Enemy;
            var hit = new DuelEvent(DuelEventKind.EnemyHit, 9, BlowSource.Chain);
            var show = typeof(CombatPresenter).GetMethod("ShowEnemyHit", BindingFlags.Instance | BindingFlags.NonPublic);

            Bind(presenter, heir);
            c.Hud.ShowEnemy(enemy.Enemy, "note");
            show.Invoke(presenter, new object[] { enemy, hit, true, false });
            Assert.That(c.Popups.Damage.Active(new Rect[4]), Is.EqualTo(1));
            Assert.That(EnemyBar(c).activeSelf, Is.True);
            c.Hud.SetHero(10, 100);
            Assert.That(c.Hud.ShownHp, Is.EqualTo(10));
            c.Popups.Damage.Clear();

            Bind(presenter, heir, GeneId.Squeamish);
            c.Hud.ShowEnemy(enemy.Enemy, "note");
            show.Invoke(presenter, new object[] { enemy, hit, true, false });
            Assert.That(c.Popups.Damage.Active(new Rect[4]), Is.EqualTo(0), "Squeamish: no damage numbers");
            Assert.That(EnemyBar(c).activeSelf, Is.False, "Squeamish: no enemy health bar");
            yield return UiHarness.Wait(0.4f);
            yield return UiHarness.Capture("feel-squeamish");

            Bind(presenter, heir, GeneId.Optimist);
            c.Hud.SetHero(10, 100);
            Assert.That(c.Hud.ShownHp, Is.EqualTo(100), "Optimist: the bar always looks full");
            Assert.That(c.Hud.HeartRate, Is.GreaterThan(1.5f), "only the heart tells");
            c.Hud.SetHero(100, 100);
            Assert.That(c.Hud.HeartRate, Is.EqualTo(0f));
        }

        private static void Bind(CombatPresenter presenter, Heir heir, params GeneId[] genes)
        {
            var profile = new HeroProfileBuilder().WithGenes(genes).Build();
            presenter.BindRun(new Run(new RunSetup(profile, 5)), heir);
        }

        private static GameObject EnemyBar(GameContext c) => c.Hud.transform.GetComponentsInChildren<Transform>(true).First(t => t.name == "Enemy").Find("Bar").gameObject;
    }
}
