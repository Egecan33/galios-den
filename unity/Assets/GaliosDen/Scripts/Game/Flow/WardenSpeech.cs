using System;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Lets the wardens and the family's dead speak in a fight (unity/DESIGN.md,
    /// "Wardens talk"). The rules pick the line (<see cref="StoryPicker"/>);
    /// this gives it a moment and a voice. A line is shown inside the time the
    /// fight already takes at that point and may keep it at most
    /// <see cref="MostWait"/> longer; a tap sends it away.
    /// </summary>
    public sealed class WardenSpeech
    {
        /// <summary>The most a line may add to the entrance it is said in.</summary>
        public const float MostWait = 1.2f;

        private const float MeetAt = 0.2f, TurnAt = 0.3f, FallAt = 0.75f, WonAt = 0.35f;

        private readonly GameContext _c;
        private bool _waits;
        private bool _atTheGate;

        public WardenSpeech(GameContext context)
        {
            _c = context;
        }

        /// <summary>The flow waits for a line that is still up. Off under the autopilot: it plays as it always did.</summary>
        public bool Patient { get; set; } = true;

        /// <summary>
        /// Asked as a boss falls: true when a scene of its own follows, which
        /// has the last word. Null: no scenes.
        /// </summary>
        public Func<BossId, bool> SceneHasTheWord { get; set; }

        /// <summary>The id of the last line said, for tests and the playtest bridge.</summary>
        public string LastId { get; private set; }

        /// <summary>True while the flow should wait for the line on the plate.</summary>
        public bool Waits => Patient && _waits && _c.Speech.Busy;

        /// <summary>A tap: the line has been read.</summary>
        public void MoveOn()
        {
            if (!_c.Speech.Busy || _atTheGate || _c.Time.Stopped) return;
            _waits = false;
            _c.Speech.Leave();
            _c.Sound.Hush();
        }

        /// <summary>The recordings of whoever may speak on <paramref name="floor"/> are fetched before they are needed.</summary>
        public void Expect(Run run, int floor)
        {
            if (run == null) return;
            var rush = run.Rules.BossRushSequence;
            var speaker = StorySpeaker.Shade;
            if (run.IsBossRush) speaker = StorySpeakers.Of(rush[Mathf.Clamp(floor - 1, 0, rush.Count - 1)]);
            else if (!run.Rules.Endless && run.WakesUltimate(floor)) speaker = StorySpeaker.UltimateGalio;
            else if (!run.Rules.Endless && Balance.IsBossFloor(floor)) speaker = StorySpeakers.Of(BossCatalog.BossFor(floor));
            VoiceBank.Want(WardenLines.All.Where(l => l.Speaker == speaker && l.Voiced).Select(l => l.Id));
        }

        /// <summary>The next challenge begins, or the run is over: nothing is left on the plate.</summary>
        public void Clear()
        {
            _waits = false;
            _atTheGate = false;
            _c.Speech.Hide();
        }

        /// <summary>
        /// Somebody the family knows walks in. Returns the words, or null when
        /// this enemy has no voice of its own. <paramref name="busy"/> is how
        /// long the entrance takes without them.
        /// </summary>
        public string Greet(Run run, Heir heir, Encounter encounter, EnemyView view, float busy, string insteadOfAll = null)
        {
            LastId = null;
            if (!Speaker(run, heir, encounter, 1, out var speaker, out var facts)) return null;
            if (insteadOfAll != null)
            {
                Show(encounter, view, insteadOfAll, null, MeetAt, busy + MostWait, true);
                return insteadOfAll;
            }

            return Speak(speaker, StoryMoment.Meet, facts, encounter, view, MeetAt, busy + MostWait, true);
        }

        /// <summary>The entrance turned out to take <paramref name="busy"/> more seconds: the line may use them.</summary>
        public void Entrance(float busy) => _c.Speech.GoneWithin(busy + MostWait);

        /// <summary>A boss changes its ways, and may say something in the time that takes.</summary>
        public void Turn(Run run, Heir heir, Encounter encounter, EnemyView view, int phase, float busy)
        {
            if (!Speaker(run, heir, encounter, phase, out var speaker, out var facts) || !StoryPicker.SpeaksAt(speaker, facts)) return;
            Speak(speaker, StoryMoment.Phase, facts, encounter, view, TurnAt, busy, false);
        }

        /// <summary>Beaten, or laid to rest: the last word. The spoils and the stairs do not wait for it.</summary>
        public void Beaten(Run run, Heir heir, Encounter encounter, EnemyView view)
        {
            if (encounter?.Boss != null && SceneHasTheWord != null && SceneHasTheWord(encounter.Boss.Value)) return;
            if (!Speaker(run, heir, encounter, 1, out var speaker, out var facts)) return;
            Speak(speaker, StoryMoment.Defeat, facts, encounter, view, FallAt, float.MaxValue, false);
        }

        /// <summary>The heir has fallen: what the one who did it says over them.</summary>
        public void Won(Run run, Heir heir, Encounter encounter, EnemyView view, float busy)
        {
            if (!Speaker(run, heir, encounter, 1, out var speaker, out var facts)) return;
            Speak(speaker, StoryMoment.Victory, facts, encounter, view, WonAt, busy + MostWait, true);
        }

        /// <summary>A line nobody says, over the gate's card: who stopped at the next door.</summary>
        public void Remember(string line)
        {
            _waits = false;
            _atTheGate = !string.IsNullOrEmpty(line);
            _c.Speech.Say(null, line, Palette.Gold, 0.45f, 3600f, float.MaxValue, SpeechPlate.OverTheGate);
        }

        private bool Speaker(Run run, Heir heir, Encounter encounter, int phase, out StorySpeaker speaker, out StoryFacts facts)
        {
            speaker = StorySpeaker.Shade;
            facts = null;
            if (run == null || encounter == null) return false;
            bool family = run.Rules.HeirSource == HeirSource.CurrentHeir;
            if (encounter.IsFallenKin)
            {
                facts = StoryFacts.OfShade(_c.Progression, encounter.Shade, heir);
                return true;
            }

            if (!encounter.Boss.HasValue) return false;
            var boss = encounter.Boss.Value;
            speaker = StorySpeakers.Of(boss);
            facts = family ? StoryFacts.Of(_c.Progression, boss, heir, run.Stats) : StoryFacts.Guest(heir);
            facts.Phase = Mathf.Max(phase, encounter.Phase);
            facts.Phases = Mathf.Max(1, encounter.PhaseCount);
            facts.HealthLeft = encounter.Enemy.MaxHp > 0 ? (double)encounter.Enemy.Hp / encounter.Enemy.MaxHp : 0;
            return true;
        }

        private string Speak(StorySpeaker speaker, StoryMoment moment, StoryFacts facts, Encounter encounter, EnemyView view, float delay, float latest, bool waits)
        {
            var line = _c.Progression.Speak(speaker, moment, facts);
            if (line == null) return null;
            LastId = line.Id;
            string words = line.Words(facts);
            Show(encounter, view, words, line, delay, latest, waits);
            return words;
        }

        private void Show(Encounter encounter, EnemyView view, string words, StoryLine line, float delay, float latest, bool waits)
        {
            var clip = line != null && line.Voiced ? VoiceBank.Clip(line.Id) : null;
            string name = encounter.IsFallenKin ? encounter.Shade.Name : BossCatalog.Get(encounter.Boss.Value).Name;
            var color = encounter.IsFallenKin ? Palette.MonkOnly : EnemyView.AuraColor(encounter.Enemy.Kind);
            float life = ReadingTime(Loc.T(words));
            if (clip != null) life = Mathf.Max(life, clip.length + 0.15f);
            float pitch = view != null ? view.VoicePitch : 1f;
            _waits = waits;
            _atTheGate = false;
            _c.Speech.Say(name, words, color, delay, life, latest, SpeechPlate.Low, () =>
            {
                // The den's own mumble stands in for a voice until there is one.
                if (!_c.Sound.Speak(clip)) _c.Sound.Babble(pitch, words.Split(' ').Length, 0.45f);
            });
        }

        /// <summary>How long a line stays: about eighteen letters a second, and a moment to find it.</summary>
        public static float ReadingTime(string words) => Mathf.Clamp(0.8f + (words ?? string.Empty).Length / 18f, 1.8f, 4.2f);
    }
}
