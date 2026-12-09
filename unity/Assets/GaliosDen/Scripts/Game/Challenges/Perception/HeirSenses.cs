using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The heir's senses for as long as that heir is the one on screen, not
    /// only while a blow is coming. It sits on the world camera and owns the
    /// screen pass, the sway and the camera's stand-in pass: the flow sets
    /// the standing state (the run's heir, the heir by the fire, the child
    /// highlighted in the picker), a challenge borrows them with
    /// <see cref="Hold"/> and <see cref="Release"/> gives them back to the
    /// standing state instead of switching them off.
    /// <para>
    /// What "always on" means for each sense. Sight goes through
    /// <see cref="SenseScreenPass"/>, so it covers the interface as well as
    /// the den: a Colorblind heir's whole screen is grey, a Nearsighted
    /// heir's is blurred, a Night-Blind heir's edges are dark and a
    /// Topsy-Turvy heir's picture is upside down, with touches turned to
    /// match (<see cref="ScreenTurn"/>). A Seasick heir's den sways, a little
    /// less between challenges. A Tone-Deaf heir hears everything dulled
    /// (<see cref="Muffle"/>, which the sound bank takes) and a Word-Blind
    /// heir reads gibberish (<see cref="Words"/>, which the interface takes).
    /// </para>
    /// <para>
    /// <see cref="Suspended"/> puts sight and words right while a screen that
    /// must stay legible is open. Changes ease over
    /// <see cref="EaseSeconds"/> on unscaled time; under Reduced Motion the
    /// picture does not spin over, it is simply the other way up. With no
    /// sense set every pass is disabled and nothing here costs a frame.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HeirSenses : MonoBehaviour
    {
        /// <summary>How long a sense takes to come or go, so moving between children in the picker does not pop.</summary>
        public const float EaseSeconds = 0.3f;

        /// <summary>The share of the full sway a Seasick heir's den keeps between challenges.</summary>
        public const float StandingSway = 0.6f;

        /// <summary>The sway left under Reduced Motion, as in a challenge.</summary>
        public const float ReducedSway = 0.35f;

        /// <summary>
        /// The share of a Nearsighted heir's blur the screen pass keeps in the
        /// menus (the Hall and its sheets, the picker, the gate, the summary).
        /// Nearsightedness is about far things: there the 3D backdrop alone is
        /// blurred at full strength, on the world camera's image
        /// (<see cref="PerceptionImageFx"/>), and the interface over it keeps
        /// only this faint softness, so the smallest type stays readable on a
        /// phone. In a fight the whole screen keeps the full blur.
        /// </summary>
        public const float MenuBlur = 0.08f;

        /// <summary>The menu share in use: <see cref="MenuBlur"/>, or 1 under the <c>?menusenses=fight</c> playtest switch (to compare).</summary>
        public static float MenuBlurShare = MenuBlur;

        private static readonly PerceptionState None = new PerceptionState();

        private SenseScreenPass _screen;
        private PerceptionImageFx _imageFx;
        private PerceptionSway _sway;
        private PerceptionState _standing = None;
        private PerceptionState _held;
        private bool _suspended;
        private bool _reducedMotion;
        private float _grey, _blur, _dark, _turn, _rock, _muffle;
        private float _greyTo, _blurTo, _darkTo, _turnTo, _rockTo, _muffleTo;
        private bool _settled = true;
        private bool _onScreen;
        private bool _inMenu;

        /// <summary>
        /// True while a menu is on screen rather than a fight: sight is then
        /// split so the backdrop carries the blur and the interface stays
        /// legible (<see cref="MenuBlur"/>). A challenge always counts as a fight.
        /// </summary>
        public bool InMenu
        {
            get => _inMenu;
            set
            {
                if (value == _inMenu) return;
                _inMenu = value;
                Push();
            }
        }

        /// <summary>True while the menu split is in effect (a menu, and no challenge holds the senses).</summary>
        public bool MenuSplit => _inMenu && _held == null;

        /// <summary>The Nearsighted blur the screen pass (interface included) draws now, 0 to 1.</summary>
        public float ScreenBlur => MenuSplit ? _blur * MenuBlurShare : _blur;

        /// <summary>The Nearsighted blur on the world camera's image alone (the backdrop), 0 to 1; only in the menus.</summary>
        public float WorldBlur => MenuSplit && _onScreen ? _blur : 0f;

        /// <summary>What holds outside a challenge; never null (no senses when nobody is on screen).</summary>
        public PerceptionState Standing => _standing;

        /// <summary>What is in effect now: the challenge's while one plays, else <see cref="Standing"/>.</summary>
        public PerceptionState Active => _held != null ? _held : _standing;

        /// <summary>True while a challenge has borrowed the senses.</summary>
        public bool InChallenge => _held != null;

        /// <summary>True when the standing state has any of the seven senses.</summary>
        public bool Any =>
            _standing.Colorblind || _standing.Nearsighted || _standing.NightBlind || _standing.Seasick || _standing.ToneDeaf ||
            _standing.WordBlind || _standing.Upturned;

        /// <summary>True once every sense has finished easing.</summary>
        public bool Settled => _settled;

        /// <summary>Colorblind, 0 to 1 as it eases.</summary>
        public float Grey => _grey;

        /// <summary>Nearsighted, 0 to 1.</summary>
        public float Blur => _blur;

        /// <summary>Night-Blind, 0 to 1.</summary>
        public float Dark => _dark;

        /// <summary>Topsy-Turvy, 0 to 1: how far round the picture is.</summary>
        public float Turn => _turn;

        /// <summary>Seasick: the sway on the camera, 0 to 1.</summary>
        public float Sway => _rock;

        /// <summary>Tone-Deaf, 0 to 1: how dulled the heir hears the den. The sound bank (and a music player) take it.</summary>
        public float Muffle => _muffle;

        /// <summary>Word-Blind: true while words on screen should be gibberish. The interface takes it.</summary>
        public bool Words => !_suspended && Active.WordBlind;

        /// <summary>
        /// True while a screen that must stay legible is open (Settings, the
        /// pause panel, a lesson card, the Codex): sight is put right, the
        /// picture is the right way up and words are plain. Hearing and the
        /// sway carry on.
        /// </summary>
        public bool Suspended
        {
            get => _suspended;
            set
            {
                if (value == _suspended) return;
                _suspended = value;
                Retarget();
            }
        }

        /// <summary>Reduced Motion: the picture turns over at once instead of spinning.</summary>
        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>The pass over the finished picture, interface included.</summary>
        public SenseScreenPass ScreenPass
        {
            get
            {
                EnsureParts();
                return _screen;
            }
        }

        /// <summary>True when one of the two passes can draw sight; a challenge uses its stand-in overlays when neither can.</summary>
        public bool DrawsSight
        {
            get
            {
                EnsureParts();
                return _screen.Available || _imageFx.Available;
            }
        }

        /// <summary>The genes that change what the heir sees, hears or reads for the whole run.</summary>
        public static bool IsSense(GeneId gene) =>
            gene == GeneId.Colorblind || gene == GeneId.Nearsighted || gene == GeneId.NightBlind || gene == GeneId.Seasick || gene == GeneId.ToneDeaf ||
            gene == GeneId.WordBlind || gene == GeneId.TopsyTurvy;

        /// <summary>The senses on <paramref name="worldCamera"/>, added when it has none.</summary>
        public static HeirSenses On(Camera worldCamera)
        {
            if (worldCamera == null) return null;
            var senses = worldCamera.GetComponent<HeirSenses>();
            if (senses == null) senses = worldCamera.gameObject.AddComponent<HeirSenses>();
            return senses;
        }

        /// <summary>Sets the standing state; null clears it. It eases in unless a challenge holds the senses.</summary>
        public void Set(PerceptionState state)
        {
            _standing = state != null ? state : None;
            Retarget();
        }

        /// <summary>The standing state of an heir with <paramref name="genes"/>.</summary>
        public void Set(IReadOnlyList<GeneId> genes, bool reducedMotion)
        {
            _reducedMotion = reducedMotion;
            Set(new PerceptionState(genes, null, reducedMotion, false));
        }

        /// <summary>Nobody is on screen: every sense eases off.</summary>
        public void Clear() => Set(None);

        /// <summary>
        /// A challenge begins with <paramref name="challenge"/>'s senses. What
        /// the eyes get changes at once, as it always has (the heir's own
        /// standing senses are the same, so in a run nothing moves).
        /// </summary>
        public void Hold(PerceptionState challenge)
        {
            _held = challenge;
            Retarget();
            _grey = _greyTo;
            _blur = _blurTo;
            _dark = _darkTo;
            _turn = _turnTo;
            Push();
        }

        /// <summary>The challenge is over: back to the standing state, not to clear sight.</summary>
        public void Release()
        {
            if (_held == null) return;
            _held = null;
            Retarget();
        }

        /// <summary>Finishes the ease now (the first frame of a scene, tests).</summary>
        public void Snap()
        {
            _grey = _greyTo;
            _blur = _blurTo;
            _dark = _darkTo;
            _turn = _turnTo;
            _rock = _rockTo;
            _muffle = _muffleTo;
            Push();
            _settled = true;
        }

        private void Awake()
        {
            EnsureParts();
            Push();
        }

        private void EnsureParts()
        {
            if (_screen == null) _screen = GetComponent<SenseScreenPass>();
            if (_screen == null) _screen = gameObject.AddComponent<SenseScreenPass>();
            if (_imageFx == null) _imageFx = GetComponent<PerceptionImageFx>();
            if (_imageFx == null) _imageFx = gameObject.AddComponent<PerceptionImageFx>();
            if (_sway == null) _sway = GetComponent<PerceptionSway>();
            if (_sway == null) _sway = gameObject.AddComponent<PerceptionSway>();
        }

        private void Retarget()
        {
            var state = Active;
            bool sight = !_suspended;
            _greyTo = sight && state.Colorblind ? 1f : 0f;
            _blurTo = sight && state.Nearsighted ? 1f : 0f;
            _darkTo = sight && state.NightBlind ? 1f : 0f;
            _turnTo = sight && state.Upturned ? 1f : 0f;
            float motion = state.ReducedMotion ? ReducedSway : 1f;
            _rockTo = state.Seasick ? motion * (_held != null ? 1f : StandingSway) : 0f;

            // Hearing follows the heir's gene. A challenge can also be silent by a timing rule; that drops its cues, as before, and dulls nothing.
            bool deaf = _standing.ToneDeaf || (_held != null && _held.ToneDeaf && !_held.Timing.Silent);
            _muffleTo = deaf ? 1f : 0f;
            _settled = false;
        }

        private void Update()
        {
            if (_settled)
            {
                // The screen pass can stand down after its first frames (a platform whose screen cannot be read back);
                // hand sight to the camera's pass when it does.
                if (_onScreen && !_screen.Available) Push();
                return;
            }

            float step = Time.unscaledDeltaTime / EaseSeconds;
            _grey = Mathf.MoveTowards(_grey, _greyTo, step);
            _blur = Mathf.MoveTowards(_blur, _blurTo, step);
            _dark = Mathf.MoveTowards(_dark, _darkTo, step);
            _rock = Mathf.MoveTowards(_rock, _rockTo, step);
            _muffle = Mathf.MoveTowards(_muffle, _muffleTo, step);

            // Being upside down is not motion; spinning there is.
            bool still = _reducedMotion || Active.ReducedMotion;
            _turn = still ? _turnTo : Mathf.MoveTowards(_turn, _turnTo, step);
            Push();
            _settled = _grey == _greyTo && _blur == _blurTo && _dark == _darkTo && _turn == _turnTo && _rock == _rockTo && _muffle == _muffleTo;
        }

        /// <summary>
        /// Sight goes to the screen pass, which covers the interface too. Only
        /// when its shader is missing does the camera pass draw instead, for
        /// the world alone and without the turn; never both.
        /// </summary>
        private void Push()
        {
            EnsureParts();
            _onScreen = _screen.Available;
            if (_onScreen)
            {
                // In a menu the far blur goes on the world camera's image only, and the interface keeps a faint share of it.
                bool split = MenuSplit;
                _imageFx.Configure(0f, split ? _blur : 0f, 0f);
                _screen.Configure(_grey, split ? _blur * MenuBlurShare : _blur, _dark, _turn);
            }
            else
            {
                _screen.Configure(0f, 0f, 0f, 0f);
                _imageFx.Configure(_grey, _blur, _dark);
            }

            _sway.Amount = _rock;
        }
    }
}
