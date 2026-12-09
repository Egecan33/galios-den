using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Whose eyes and ears the game is played through, kept right every frame
    /// so no screen has to remember to say so:
    /// <list type="bullet">
    /// <item>the heir picker is open: the highlighted child, so the player sees and hears what they are about to choose;</item>
    /// <item>a run or the Training Yard, from the first step to the summary: the run's heir (the day's heir in the Daily Den);</item>
    /// <item>the Hall: the heir by the fire. When that heir's story is over and no child is chosen yet, nobody, and the senses are off.</item>
    /// </list>
    /// The answer goes to <see cref="HeirSenses"/> on the world camera, which
    /// eases the change and draws sight over the whole screen. What the
    /// camera cannot reach is passed on from here: the sound (Tone-Deaf), the
    /// words on every label (Word-Blind) and the pointer (Topsy-Turvy).
    /// <para>
    /// Some screens must always be legible, or a player could get stuck:
    /// Settings (with its questions, such as Reset tips), the pause panel,
    /// any lesson card, the Codex, the house naming sheet and the credits. While one of them is open, sight, the turn and the words
    /// are put right for the whole screen, and come back when it closes.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class SenseWatch : MonoBehaviour
    {
        private readonly List<Func<bool>> _plainWhile = new List<Func<bool>>();
        private readonly List<LessonCard> _cards = new List<LessonCard>();
        private readonly List<Transform> _labelRoots = new List<Transform>(2);
        private readonly WordScramble _words = new WordScramble();
        private GameDirector _director;
        private GameContext _c;
        private HeirSenses _senses;
        private SenseInput _input;
        private Heir _subject;
        private bool _reduced;
        private bool _plain;
        private bool _lettersReady;
        private int _overlayChildren = -1;

        /// <summary>The heir whose senses are on, or null.</summary>
        public Heir Subject => _subject;

        /// <summary>The Word-Blind heir's reading of every label.</summary>
        public WordScramble Words => _words;

        /// <summary>True while a screen that must stay legible is open and the senses are put right for it.</summary>
        public bool Plain => _plain;

        public static SenseWatch Attach(GameDirector director, GameContext context)
        {
            var watch = director.gameObject.AddComponent<SenseWatch>();
            watch._director = director;
            watch._c = context;
            return watch;
        }

        /// <summary>
        /// One more screen that must always be legible: while
        /// <paramref name="open"/> answers true the senses are put right, as
        /// for Settings and the Codex.
        /// </summary>
        public void KeepPlainWhile(Func<bool> open)
        {
            if (open != null) _plainWhile.Add(open);
        }

        private void LateUpdate()
        {
            if (_director == null || _c == null) return;
            var challenges = _director.Challenges;
            var senses = challenges != null ? challenges.Senses : null;
            if (senses == null) return;

            var heir = Who();
            bool reduced = _c.Progression.ReducedMotion;
            if (senses != _senses || !ReferenceEquals(heir, _subject) || reduced != _reduced)
            {
                bool first = _senses == null;
                _senses = senses;
                _subject = heir;
                _reduced = reduced;
                if (heir != null) senses.Set(heir.Genes, reduced);
                else senses.Clear();
                senses.ReducedMotion = reduced;

                // The game opens behind a fade: there is nothing to ease from.
                if (first) senses.Snap();
            }

            _plain = PlainScreenOpen();
            senses.Suspended = _plain;
            // Menus keep their type readable for a Nearsighted heir; the fight keeps the whole blur.
            senses.InMenu = _director.ScreenName != "Playing";

            if (_c.Sound != null) _c.Sound.Muffle = senses.Muffle;
            Read(senses, challenges);

            // The pointer turns with the picture; the hook is put in the first time an heir needs it and costs nothing after.
            if (_input == null && senses.Active.Upturned) _input = SenseInput.Install();
        }

        private void OnDestroy() => _words.Stop();

        private Heir Who()
        {
            var bloodline = _c.Progression.Bloodline;
            if (_c.Picker != null && _c.Picker.Visible)
            {
                // Whoever is highlighted among the faces shown: the living family ("Who goes down?") or an old save's offered children.
                var person = _c.Picker.SelectedPerson;
                return person != null ? _director.ShownInHall(person) : null;
            }

            // The run is kept until the summary is closed; the Training Yard has no run, only its HUD.
            bool inDen = _director.Run != null || (_c.Hud != null && _c.Hud.gameObject.activeSelf);
            if (inDen) return _director.RunHeir;

            var heir = bloodline.Current;
            return heir != null && heir.Fate == HeirFate.Alive ? _director.ShownInHall(heir) : null;
        }

        private bool PlainScreenOpen()
        {
            if (_c.Settings != null && _c.Settings.Open) return true;
            if (_c.Pause != null && _c.Pause.Visible) return true;
            if (_c.Hall != null && _c.Hall.Visible && _c.Hall.Tab == HallTab.Codex) return true;
            if (_c.HouseName != null && _c.HouseName.Open) return true;
            if (_c.Credits != null && _c.Credits.Open) return true;
            if (LessonOpen()) return true;
            for (int i = 0; i < _plainWhile.Count; i++)
            {
                if (_plainWhile[i]()) return true;
            }

            return false;
        }

        /// <summary>
        /// Lesson cards belong to whoever teaches (the fight, the Hall's pages,
        /// the event rooms) and each sits on the overlay. The list is read
        /// again only when the overlay gains or loses a child.
        /// </summary>
        private bool LessonOpen()
        {
            var overlay = _c.Ui != null ? _c.Ui.Overlay : null;
            if (overlay == null) return false;
            if (overlay.childCount != _overlayChildren)
            {
                _overlayChildren = overlay.childCount;
                overlay.GetComponentsInChildren(true, _cards);
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] != null && _cards[i].Showing) return true;
            }

            return false;
        }

        private void Read(HeirSenses senses, ChallengePresenter challenges)
        {
            bool on = senses.Words;
            if (on)
            {
                if (!_lettersReady) ReadyLetters();
                if (_subject != null) _words.Salt = _subject.Id;
                _labelRoots.Clear();
                if (_c.Fader != null) _labelRoots.Add(_c.Fader.transform.parent);
                if (challenges.Stage != null && challenges.Stage.Canvas != null) _labelRoots.Add(challenges.Stage.Canvas.transform);
            }

            _words.Tick(on, _labelRoots);
        }

        /// <summary>Draws the Greek letters into the type atlases once, so the first gibberish word does not hitch.</summary>
        private void ReadyLetters()
        {
            _lettersReady = true;
            var type = _c.Ui != null ? _c.Ui.Type : null;
            if (type == null) return;
            Ready(type.Ui);
            Ready(type.UiSemi);
            Ready(type.UiBold);
        }

        private static void Ready(TMPro.TMP_FontAsset font)
        {
            if (font == null || font.atlasPopulationMode != TMPro.AtlasPopulationMode.Dynamic) return;
            font.TryAddCharacters(WordScramble.Letters, out string _);
        }
    }
}
