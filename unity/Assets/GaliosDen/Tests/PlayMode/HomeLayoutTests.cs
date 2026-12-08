using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>Layout checks for the home screen: nothing overlaps and the vignette frames the whole screen.</summary>
    public sealed class HomeLayoutTests
    {
        [TearDown]
        public void TearDown() => LaunchOptions.Override = null;

        [UnityTest]
        public IEnumerator Vignette_covers_the_whole_screen()
        {
            yield return LoadHome();
            var vignette = Find("Vignette").GetComponent<Image>();
            Assert.That(vignette.preserveAspect, Is.False,
                "A square vignette with preserved aspect draws as a dark square in the middle of a portrait screen.");
        }

        [UnityTest]
        public IEnumerator Home_buttons_and_cards_do_not_overlap()
        {
            yield return LoadHome();
            var home = Find("Home").GetComponent<RectTransform>();
            var names = new[] { "Upgrade Sword", "Upgrade Heart", "Upgrade Flask", "Descend", "Sound", "Motion", "Stats" };
            var rects = names.ToDictionary(n => n, n => LocalRect(home, Find("Home/" + n).GetComponent<RectTransform>()));

            var overlaps = new List<string>();
            for (int i = 0; i < names.Length; i++)
            {
                for (int j = i + 1; j < names.Length; j++)
                {
                    if (rects[names[i]].Overlaps(rects[names[j]])) overlaps.Add($"{names[i]} x {names[j]}");
                }
            }

            Assert.That(overlaps, Is.Empty);
        }

        private static IEnumerator LoadHome()
        {
            LaunchOptions.Override = LaunchOptions.Create(null, speed: 1f, seed: 1);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            yield return null;
        }

        private static GameObject Find(string path)
        {
            var parts = path.Split('/');
            string rest = string.Join("/", parts.Skip(1));
            var match = Object.FindObjectsOfType<Transform>(true)
                .Where(t => t.name == parts[0])
                .Select(t => rest.Length == 0 ? t : t.Find(rest))
                .FirstOrDefault(t => t != null);
            Assert.That(match, Is.Not.Null, $"Nothing at {path}");
            return match.gameObject;
        }

        private static Rect LocalRect(RectTransform space, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var min = space.InverseTransformPoint(corners[0]);
            var max = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
