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
    /// eases the change; what comes back is passed on to the two things the
    /// camera cannot reach, the sound (Tone-Deaf) and the interface's grey
    /// film (Colorblind).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class SenseWatch : MonoBehaviour
    {
        private GameDirector _director;
        private GameContext _c;
        private HeirSenses _senses;
        private SenseFilm _film;
        private Heir _subject;
        private bool _reduced;

        /// <summary>The heir whose senses are on, or null.</summary>
        public Heir Subject => _subject;

        /// <summary>The interface's grey film for a Colorblind heir.</summary>
        public SenseFilm Film => _film;

        public static SenseWatch Attach(GameDirector director, GameContext context)
        {
            var watch = director.gameObject.AddComponent<SenseWatch>();
            watch._director = director;
            watch._c = context;
            if (context.Fader != null) watch._film = SenseFilm.Create(context.Fader.transform.parent, context.Fader.transform);
            return watch;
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

                // The game opens behind a fade: there is nothing to ease from.
                if (first) senses.Snap();
            }

            if (_c.Sound != null) _c.Sound.Muffle = senses.Muffle;
            if (_film != null) _film.Strength = senses.Grey;
        }

        private Heir Who()
        {
            var bloodline = _c.Progression.Bloodline;
            if (_c.Picker != null && _c.Picker.Visible)
            {
                var offer = bloodline.PendingOffer;
                int index = _c.Picker.SelectedIndex;
                return index >= 0 && index < offer.Count ? offer[index] : null;
            }

            // The run is kept until the summary is closed; the Training Yard has no run, only its HUD.
            bool inDen = _director.Run != null || (_c.Hud != null && _c.Hud.gameObject.activeSelf);
            if (inDen) return _director.RunHeir;

            var heir = bloodline.Current;
            return heir != null && heir.Fate == HeirFate.Alive ? heir : null;
        }
    }
}
