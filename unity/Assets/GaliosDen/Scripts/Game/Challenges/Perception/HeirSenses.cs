using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The heir's senses for as long as that heir is the one on screen, not
    /// only while a blow is coming. It sits on the world camera beside the
    /// perception pass and the sway and owns both: the flow sets the standing
    /// state (the run's heir, the heir by the fire, the child highlighted in
    /// the picker), a challenge borrows them with <see cref="Hold"/> and
    /// <see cref="Release"/> gives them back to the standing state instead of
    /// switching them off.
    /// <para>
    /// What "always on" means for each sense: a Colorblind heir's den is grey,
    /// a Nearsighted heir's far hall is blurred and a Night-Blind heir's edges
    /// are dark from the first step to the summary; a Seasick heir's den
    /// sways, a little less between challenges; a Tone-Deaf heir hears
    /// everything dulled (<see cref="Muffle"/>, which the sound bank takes).
    /// The interface is drawn after the camera, so text and buttons stay
    /// sharp and bright whatever the heir sees.
    /// </para>
    /// Changes ease over <see cref="EaseSeconds"/> on unscaled time. With no
    /// sense set the pass is disabled and nothing here costs a frame.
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

        private static readonly PerceptionState None = new PerceptionState();

        private PerceptionImageFx _imageFx;
        private PerceptionSway _sway;
        private PerceptionState _standing = None;
        private PerceptionState _held;
        private float _grey, _blur, _dark, _rock, _muffle;
        private float _greyTo, _blurTo, _darkTo, _rockTo, _muffleTo;
        private bool _settled = true;

        /// <summary>What holds outside a challenge; never null (no senses when nobody is on screen).</summary>
        public PerceptionState Standing => _standing;

        /// <summary>What is in effect now: the challenge's while one plays, else <see cref="Standing"/>.</summary>
        public PerceptionState Active => _held != null ? _held : _standing;

        /// <summary>True while a challenge has borrowed the senses.</summary>
        public bool InChallenge => _held != null;

        /// <summary>True when the standing state has any of the five senses.</summary>
        public bool Any => _standing.Colorblind || _standing.Nearsighted || _standing.NightBlind || _standing.Seasick || _standing.ToneDeaf;

        /// <summary>True once every sense has finished easing.</summary>
        public bool Settled => _settled;

        /// <summary>Colorblind, 0 to 1 as it eases. The interface's grey film follows it.</summary>
        public float Grey => _grey;

        /// <summary>Nearsighted, 0 to 1.</summary>
        public float Blur => _blur;

        /// <summary>Night-Blind, 0 to 1.</summary>
        public float Dark => _dark;

        /// <summary>Seasick: the sway on the camera, 0 to 1.</summary>
        public float Sway => _rock;

        /// <summary>Tone-Deaf, 0 to 1: how dulled the heir hears the den. The sound bank (and a music player) take it.</summary>
        public float Muffle => _muffle;

        /// <summary>The genes that change what the heir sees or hears for the whole run.</summary>
        public static bool IsSense(GeneId gene) =>
            gene == GeneId.Colorblind || gene == GeneId.Nearsighted || gene == GeneId.NightBlind || gene == GeneId.Seasick || gene == GeneId.ToneDeaf;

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
        public void Set(IReadOnlyList<GeneId> genes, bool reducedMotion) =>
            Set(new PerceptionState(genes, null, reducedMotion, false));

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
            if (_imageFx == null) _imageFx = GetComponent<PerceptionImageFx>();
            if (_imageFx == null) _imageFx = gameObject.AddComponent<PerceptionImageFx>();
            if (_sway == null) _sway = GetComponent<PerceptionSway>();
            if (_sway == null) _sway = gameObject.AddComponent<PerceptionSway>();
        }

        private void Retarget()
        {
            var state = Active;
            _greyTo = state.Colorblind ? 1f : 0f;
            _blurTo = state.Nearsighted ? 1f : 0f;
            _darkTo = state.NightBlind ? 1f : 0f;
            float motion = state.ReducedMotion ? ReducedSway : 1f;
            _rockTo = state.Seasick ? motion * (_held != null ? 1f : StandingSway) : 0f;

            // Hearing follows the heir's gene. A challenge can also be silent by a timing rule; that drops its cues, as before, and dulls nothing.
            bool deaf = _standing.ToneDeaf || (_held != null && _held.ToneDeaf && !_held.Timing.Silent);
            _muffleTo = deaf ? 1f : 0f;
            _settled = false;
        }

        private void Update()
        {
            if (_settled) return;
            float step = Time.unscaledDeltaTime / EaseSeconds;
            _grey = Mathf.MoveTowards(_grey, _greyTo, step);
            _blur = Mathf.MoveTowards(_blur, _blurTo, step);
            _dark = Mathf.MoveTowards(_dark, _darkTo, step);
            _rock = Mathf.MoveTowards(_rock, _rockTo, step);
            _muffle = Mathf.MoveTowards(_muffle, _muffleTo, step);
            Push();
            _settled = _grey == _greyTo && _blur == _blurTo && _dark == _darkTo && _rock == _rockTo && _muffle == _muffleTo;
        }

        private void Push()
        {
            EnsureParts();
            _imageFx.Configure(_grey, _blur, _dark);
            _sway.Amount = _rock;
        }
    }
}
