using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// A new family's first descents with the lesson cards on: the autopilot plays and reads each card for a
    /// moment, and every card is written down with its time of play (paused time, while a card is up, does
    /// not count). <c>GALIOS_LESSONS=1</c> writes the whole timeline of three descents to Gallery/lessons.
    /// </summary>
    public sealed class LessonTimelineTests
    {
        [Serializable]
        private sealed class State
        {
            public string screen;
            public int runs;
            public int floor;
        }

        /// <summary>One card or tip as it opened.</summary>
        public struct Entry
        {
            public float Play;
            public string Id;
            public string Kind;
            public string Screen;
            public int Descent;
            public int HallVisit;
            public bool Chip;
        }

        [TearDown]
        public void TearDown()
        {
            LaunchOptions.Override = null;
            LessonCard.AutoRead = 0f;
            Time.timeScale = 1f;
        }

        /// <summary>Plays a fresh family with the cards on until <paramref name="descents"/> descents have ended and the Hall is back.</summary>
        public static IEnumerator Play(int descents, List<Entry> log, float realSeconds, ulong seed = 11)
        {
            LaunchOptions.Override = LaunchOptions.Create("human", speed: 3f, seed: seed);
            LaunchOptions.Override.Lessons = true;
            string screen = "";
            int runs = 0, hallVisits = 0;
            bool played = false;
            float start = Time.time;
            void Card(Lesson lesson) => log.Add(new Entry
            {
                Play = Time.time - start, Id = lesson.Id, Kind = lesson.Kind.ToString(), Screen = screen, Descent = runs + 1, HallVisit = hallVisits,
            });

            void Tip(Lesson lesson) => log.Add(new Entry
            {
                Play = Time.time - start, Id = lesson.Id, Kind = lesson.Kind.ToString(), Screen = screen, Descent = runs + 1, HallVisit = hallVisits, Chip = true,
            });

            LessonCard.Opened += Card;
            TipChip.Opened += Tip;
            try
            {
                yield return SceneManager.LoadSceneAsync("Main");
                start = Time.time;
                float until = Time.realtimeSinceStartup + realSeconds;
                while (Time.realtimeSinceStartup < until)
                {
                    var state = JsonUtility.FromJson<State>(WebBridge.LastState);
                    if (state != null)
                    {
                        if (state.screen == "Hall" && screen != "Hall") hallVisits++;
                        screen = state.screen;
                        runs = state.runs;
                        // The state a scene publishes can be the last test's until this one's first frame: count from a descent seen.
                        played |= screen == "Playing";
                        if (played && runs >= descents && screen == "Hall") break;
                    }

                    yield return null;
                }
            }
            finally
            {
                LessonCard.Opened -= Card;
                TipChip.Opened -= Tip;
            }
        }

        /// <summary>The numbers the brief asks for, as lines of text.</summary>
        public static List<string> Summary(List<Entry> log)
        {
            var lines = new List<string>();
            var cards = log.Where(e => !e.Chip).ToList();
            var chips = log.Where(e => e.Chip).ToList();
            lines.Add($"cards {cards.Count}, tips {chips.Count}");
            lines.Add($"cards in the first 2 min of play {cards.Count(e => e.Play <= 120f)}, first 5 min {cards.Count(e => e.Play <= 300f)}");
            foreach (var g in cards.Where(e => e.Screen != "Hall").GroupBy(e => e.Descent)) lines.Add($"descent {g.Key}: {g.Count()} cards");
            foreach (var g in cards.Where(e => e.Screen == "Hall").GroupBy(e => e.HallVisit)) lines.Add($"Hall visit {g.Key}: {g.Count()} cards");
            float shortest = float.MaxValue;
            int backToBack = 0;
            for (int i = 1; i < cards.Count; i++)
            {
                float gap = cards[i].Play - cards[i - 1].Play;
                shortest = Mathf.Min(shortest, gap);
                if (gap < 1f) backToBack++;
            }

            lines.Add($"shortest gap between two cards {(cards.Count > 1 ? shortest.ToString("0.0") : "-")} s; back to back (under 1 s of play apart) {backToBack}");
            return lines;
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Timeline_of_a_new_familys_first_three_descents()
        {
            if (Environment.GetEnvironmentVariable("GALIOS_LESSONS") != "1") Assert.Ignore("GALIOS_LESSONS=1 writes the lesson timeline.");
            var log = new List<Entry>();
            yield return Play(3, log, 3000f);
            var folder = Path.Combine(Application.dataPath, "..", "Gallery", "lessons");
            Directory.CreateDirectory(folder);
            var lines = new List<string>();
            foreach (var e in log) lines.Add($"{e.Play,7:0.0}\t{(e.Chip ? "tip" : "card")}\t{e.Id}\t{e.Kind}\t{e.Screen}\tdescent {e.Descent}\thall {e.HallVisit}");
            lines.Add("");
            lines.AddRange(Summary(log));
            File.WriteAllLines(Path.Combine(folder, "timeline.txt"), lines);
            foreach (var line in Summary(log)) TestContext.WriteLine(line);
        }
    }
}
