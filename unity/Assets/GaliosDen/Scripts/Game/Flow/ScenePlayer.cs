using System;
using System.Collections;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Story;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Plays a scene (unity/DESIGN.md, "Scenes", which has the shot lists): the
    /// words and their order come from <see cref="Scenes.Build"/>, the picture
    /// is the real 3D Hall or the real corridor with the real models, and
    /// <see cref="SceneView"/> lays the bars and the line over it.
    /// <para>
    /// A shot carries one line, or none for a moment. It says where everything stands when it
    /// <em>begins</em>, whatever came before it, and what then moves; so a
    /// player who taps through at any speed, or leaves at any moment, never
    /// finds a lantern that forgot to catch. <see cref="Play"/> ends with every
    /// model of its own gone and the Hall's lights as they were; the director
    /// then enters the Hall afresh behind the black.
    /// </para>
    /// <para>
    /// With Reduced motion every shot is a still picture: the camera stands
    /// where the shot would have come to rest, the light is already as the
    /// line leaves it, and black fades between them.
    /// </para>
    /// <para>
    /// A line stays as long as it takes to read, or to say, whichever is
    /// longer; when there is a recording for its id (<see cref="VoiceBank"/>)
    /// it is played and waited for.
    /// </para>
    /// It runs on unscaled time and allocates only when a shot begins.
    /// </summary>
    public sealed partial class ScenePlayer
    {
        /// <summary>The screen shape the shots are framed for; a wider window sees more at the sides, a narrower phone the same width.</summary>
        private const float Aspect = 1080f / 1920f;

        /// <summary>Seconds of black (then of the first picture coming up) before the first line.</summary>
        private const float Overture = 1.5f;

        /// <summary>Seconds of picture after a cut before the words come: one looks first, then reads.</summary>
        private const float LookFirst = 0.3f;

        /// <summary>Seconds a line stays after its last word has been said.</summary>
        private const float Afterwards = 0.7f;

        /// <summary>How far the camera sees while a scene plays: the Hall's sky is wider than the den is deep.</summary>
        private const float FarClip = 110f;

        private readonly GameContext _c;
        private readonly Action<Heir> _dress;
        private readonly Func<CameraPose> _menu;
        private readonly Func<string[]> _hallMusic;
        private readonly SceneView _view;

        private SceneScript _script;
        private bool _still;
        private bool _next;
        private float _t;
        private float _before;
        private float _dt;
        private float _seconds;
        private float _wordsAt;
        private float _veil;
        private float _veilGoal;
        private float _veilRate = 1f;
        private float _farBefore;
        private float _quake;
        private Vector3? _subject;
        private bool _here;
        private Action _back;
        private readonly AudioSource _voice;

        // The camera: the shot's two ends, and where it stood when the shot began.
        private CameraPose _from;
        private CameraPose _to;
        private float _glide;
        private Vector3 _heldAt;
        private Vector3 _heldLook;
        private float _heldFov;
        private Vector3 _at;
        private Vector3 _look;
        private float _fov;

        public ScenePlayer(GameContext context, Action<Heir> dress, Func<CameraPose> menu, Func<string[]> hallMusic)
        {
            _c = context;
            _dress = dress;
            _menu = menu;
            _hallMusic = hallMusic;
            _view = context.Scene;
            _voice = _view.gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _view.Next += () => Next();
            _view.Leave += () => Left = true;
        }

        /// <summary>True from the first black frame to the last.</summary>
        public bool Playing { get; private set; }

        /// <summary>The scene playing, or the last one that did.</summary>
        public SceneId Id { get; private set; }

        /// <summary>The line on screen, counted from 0; -1 before the first.</summary>
        public int Line { get; private set; } = -1;

        /// <summary>The shot on screen.</summary>
        public SceneShot Shot { get; private set; }

        /// <summary>Seconds into the shot.</summary>
        public float Clock => _t;

        /// <summary>Seconds this shot stays before the next one comes by itself.</summary>
        public float Seconds => _seconds;

        /// <summary>True once the player held to leave (or pressed Back).</summary>
        public bool Left { get; private set; }

        public SceneScript Script => _script;

        /// <summary>Multiplies the scene's clock; tests hurry with it, and stop a picture at 0.</summary>
        public float SpeedUp { get; set; } = 1f;

        /// <summary>Seconds since the last frame; a picture gallery steps it by hand.</summary>
        public Func<float> Delta
        {
            get => _delta;
            set => _delta = _view.Delta = value;
        }

        private Func<float> _delta = () => Time.unscaledDeltaTime;

        /// <summary>Finds a line's recording by its id, or null. Tests hand in their own.</summary>
        public Func<string, AudioClip> Voices { get; set; } = VoiceBank.Clip;

        /// <summary>The recording being said, or null.</summary>
        public AudioClip Saying { get; private set; }

        /// <summary>
        /// The scene asks for the eye: a point of the world, the metres round it
        /// that stay sharp, how soft the rest may get (0 to 1, 0 lets go) and the
        /// seconds the pull takes. For a picture that has a blur to pull; the
        /// shots are lit to be read without one.
        /// </summary>
        public event Action<Vector3, float, float, float> Focused;

        /// <summary>True while the scene plays in the middle of a run, where its boss fell.</summary>
        public bool InRun => Playing && _here;

        /// <summary>The next line now, as a tap does. The very first moment of a line ignores it, so a double tap does not lose one.</summary>
        public void Next()
        {
            if (Playing && _t > 0.2f) _next = true;
        }

        /// <summary>Leaves, as a hold does.</summary>
        public void Leave() => Left = true;

        /// <summary>
        /// Seconds it takes to read a line at an easy pace with an eye left for
        /// the picture: about fourteen letters a second after a moment to find
        /// it. Public so a test can hold every language to it.
        /// </summary>
        public static float ReadingSeconds(string shown) => Mathf.Clamp(1.3f + (shown ?? string.Empty).Length / 14f, 3f, 9f);

        /// <summary>
        /// Plays the whole scene from the Hall. The screen is black when it is
        /// called (the director's fader) and black when it returns, except
        /// after an opening that ran to its end: then the camera stands on the
        /// menu's framing with the usual dusk, and <see cref="HandedOver"/> is true.
        /// </summary>
        public IEnumerator Play(SceneScript script) => Play(script, null, null);

        /// <summary>
        /// Plays the scene in the middle of a run, where the boss fell: the bars
        /// close over the live picture, behind the black <paramref name="makeRoom"/>
        /// clears the fight away, the scene stands on the run's own floor at the
        /// heir's place, and behind the black at its end <paramref name="back"/>
        /// gives the run its world again before the bars open.
        /// </summary>
        public IEnumerator PlayHere(SceneScript script, Action makeRoom, Action back)
        {
            if (back == null) throw new ArgumentNullException(nameof(back));
            return Play(script, makeRoom, back);
        }

        private IEnumerator Play(SceneScript script, Action makeRoom, Action back)
        {
            _script = script;
            _back = back;
            _here = back != null;
            Id = script.Id;
            Playing = true;
            VoiceBank.Want(script.Lines.Where(l => l.Voiced).Select(l => l.Id));
            Left = false;
            HandedOver = false;
            Line = -1;
            _next = false;
            _still = _c.Progression.ReducedMotion;
            _c.Camera.Showcase = false;
            _view.Show(barsIn: !_here);
            if (_here) yield return Close();
            _view.Veil = _veil = 1f;
            makeRoom?.Invoke();
            _farBefore = _c.Camera.Camera.farClipPlane;
            _c.Camera.Camera.farClipPlane = FarClip;
            Stage();
            _c.Fader.SetBlack(0f);

            for (int i = 0; i < script.Lines.Count && !Left; i++)
            {
                var line = script.Lines[i];
                bool title = line.Shot == SceneShot.Title;
                if (_still && i > 0) yield return Blink();
                if (Left) break;

                Line = i;
                Shot = line.Shot;
                _next = false;
                _t = _before = 0f;
                var voice = line.Voiced ? Voices?.Invoke(line.Id) : null;
                float words = title || line.Silent ? 0f : (i == 0 ? (_here ? 1f : Overture) : 0f) + LookFirst;
                float stay = line.Silent
                    ? (float)line.Seconds
                    : Mathf.Max(ReadingSeconds(Shown(line.Text)), (voice != null ? voice.length : (float)line.Seconds) + Afterwards);
                _seconds = words + stay;
                _wordsAt = words;
                _heldAt = _at;
                _heldLook = _look;
                _heldFov = _fov;
                _glide = 0f;
                Hush(line);
                Enter(line.Shot);
                if (i == 0) Lift(_here ? 0.7f : 1.8f);
                else if (_still) Lift(0.35f);
                if (title) _view.ShowTitle(line.Text);

                bool said = title || line.Silent;
                while (_t < _seconds && !_next && !Left)
                {
                    Step();
                    if (!said && _t >= words)
                    {
                        said = true;
                        if (voice == null && line.Voiced)
                        {
                            // It may have arrived since the picture came up.
                            voice = Voices?.Invoke(line.Id);
                            if (voice != null) _seconds = Mathf.Max(_seconds, words + voice.length + Afterwards);
                        }

                        Say(line, voice);
                    }

                    yield return null;
                }

                if (!_next && !Left && !title && !line.Silent && i < script.Lines.Count - 1)
                {
                    // Out of its own accord: the words go first, then the next picture comes.
                    _view.Quiet();
                    float gone = _t + 0.35f;
                    while (_t < gone && !_next && !Left)
                    {
                        Step();
                        yield return null;
                    }
                }
            }

            StopSaying();
            if (!Left && script.Id == SceneId.Opening) yield return HandOver();
            else yield return FadeAway(Left ? 0.35f : 1.1f);
            Playing = false;
        }

        /// <summary>A line begins: its words, and its voice. A character without a recording murmurs it, as they do in a fight.</summary>
        private void Say(SceneLine line, AudioClip voice)
        {
            _view.Say(line.Text, CodexSceneShelf.SpeakerOf(line.Speaker));
            Saying = voice;
            if (voice != null)
            {
                _voice.clip = voice;
                _voice.volume = 1f;
                _voice.Play();
                _c.Sound.Listen(this, true);
                return;
            }

            float pitch = Murmur(line.Speaker);
            if (pitch > 0f) _c.Sound.Babble(pitch, Mathf.Clamp(line.Text.Length / 9, 3, 6), 0.2f);
        }

        /// <summary>The words of the last line go before a shot without any, and a voice never runs into the next line.</summary>
        private void Hush(SceneLine next)
        {
            StopSaying();
            if (next.Silent || next.Shot == SceneShot.Title) _view.Quiet();
        }

        private void StopSaying()
        {
            if (Saying == null) return;
            Saying = null;
            _voice.Stop();
            _voice.clip = null;
            _c.Sound.Listen(this, false);
        }

        private static float Murmur(SceneSpeaker speaker)
        {
            switch (speaker)
            {
                case SceneSpeaker.Gabalio: return 0.5f;
                case SceneSpeaker.Hexmother: return 0.92f;
                case SceneSpeaker.Colossus: return 0.44f;
                case SceneSpeaker.ShadeKnight: return 0.66f;
                case SceneSpeaker.FirstKeeper: return 0.55f;
                default: return 0f;
            }
        }

        /// <summary>The bars close over the fight's last picture, then it goes black.</summary>
        private IEnumerator Close()
        {
            _veil = 0f;
            _view.Veil = 0f;
            for (float t = 0f; t < 0.5f && !Left; t += Delta() * Mathf.Max(SpeedUp, 0.01f))
            {
                _view.Bars = t / 0.5f;
                yield return null;
            }

            _view.Bars = 1f;
            for (float t = 0f; t < 0.3f && !Left; t += Delta() * Mathf.Max(SpeedUp, 0.01f))
            {
                _view.Veil = t / 0.3f;
                yield return null;
            }
        }

        /// <summary>True when the scene ended on the menu's own framing with the light on: nothing has to be hidden behind black.</summary>
        public bool HandedOver { get; private set; }

        /// <summary>Drops everything at once: for a flow that is cut off from outside.</summary>
        public void Abort()
        {
            if (!Playing) return;
            Playing = false;
            StopSaying();
            Strike();
            _view.Hide();
        }

        /// <summary>One frame of the scene.</summary>
        private void Step()
        {
            _dt = Mathf.Min(Delta(), 0.1f) * SpeedUp;
            _before = _t;
            _t += _dt;
            if (_veil != _veilGoal)
            {
                _veil = Mathf.MoveTowards(_veil, _veilGoal, _dt * _veilRate);
                _view.Veil = _veil * _veil * (3f - 2f * _veil);
            }

            Run(Shot, _t);
            Aim();
        }

        /// <summary>The bars slide away, the title fades, and the Hall is simply there.</summary>
        private IEnumerator HandOver()
        {
            _view.FadeTitle();
            float t = 0f;
            while (t < 0.7f && !Left)
            {
                Step();
                t += _dt > 0f ? _dt : Delta();
                _view.Bars = 1f - t / 0.7f;
                yield return null;
            }

            Strike();
            _view.Hide();
            _c.Camera.SnapTo(_menu());
            HandedOver = true;
        }

        private IEnumerator FadeAway(float seconds)
        {
            _view.Quiet();
            _view.FadeTitle();
            Drop(seconds);
            while (_veil < 1f)
            {
                Step();
                if (_dt <= 0f) _view.Veil = _veil = 1f;
                yield return null;
            }

            if (!_here)
            {
                _c.Fader.SetBlack(1f);
                Strike();
                _view.Hide();
                yield break;
            }

            // In a run: its world stands again behind the black, then the dark lifts and the bars open.
            Strike();
            _back();
            for (float t = 0f; t < 0.55f; t += Delta() * Mathf.Max(SpeedUp, 0.01f))
            {
                _view.Veil = 1f - Smooth(t / 0.4f);
                _view.Bars = 1f - Mathf.InverseLerp(0.15f, 0.55f, t);
                yield return null;
            }

            _view.Hide();
        }

        /// <summary>Black between two still pictures (Reduced motion).</summary>
        private IEnumerator Blink()
        {
            _view.Quiet();
            Drop(0.35f);
            while (_veil < 1f && !Left)
            {
                Step();
                if (_dt <= 0f) _view.Veil = _veil = 1f;
                yield return null;
            }
        }

        private void Lift(float seconds)
        {
            _veilGoal = 0f;
            _veilRate = 1f / Mathf.Max(0.05f, seconds);
        }

        private void Drop(float seconds)
        {
            _veilGoal = 1f;
            _veilRate = 1f / Mathf.Max(0.05f, seconds);
        }

        private static string Shown(string text) => Core.Locale.Loc.T(text);

        // ---------- Time inside a shot ----------

        /// <summary>True on the one frame the shot's clock passes <paramref name="at"/>.</summary>
        private bool Cue(float at) => _before < at && _t >= at;

        /// <summary>0 before <paramref name="a"/>, 1 after <paramref name="b"/>, eased between. With Reduced motion the change has already happened.</summary>
        private float Ramp(float a, float b) => _still ? 1f : Smooth(Mathf.InverseLerp(a, b, _t));

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ---------- The camera ----------

        /// <summary>The shot moves from one framing to another over its whole length. With <paramref name="glide"/> it first flows out of the last shot's; without, it cuts.</summary>
        private void Frame(CameraPose from, CameraPose to, float glide = 0f)
        {
            _from = from;
            _to = to;
            _glide = _still ? 0f : glide;
        }

        private static CameraPose Pose(Vector3 at, Vector3 look, float fov) => new CameraPose(at, look, fov, Aspect, true);

        private void Aim()
        {
            float aspect = _c.Camera.Camera.aspect;
            // Never quite still: it eases out of the last shot and keeps drifting until the line is over.
            float u = _still ? 1f : Mathf.Clamp01(_t / Mathf.Max(0.1f, _seconds));
            float e = Mathf.Lerp(u, Smooth(u), 0.65f);
            _at = Vector3.LerpUnclamped(_from.Position, _to.Position, e);
            _look = Vector3.LerpUnclamped(_from.Focus, _to.Focus, e);
            _fov = Mathf.LerpUnclamped(_from.FovFor(aspect), _to.FovFor(aspect), e);
            if (_glide > 0f && _t < _glide)
            {
                float k = Mathf.Clamp01(_t / _glide);
                k = k * k * k * (k * (k * 6f - 15f) + 10f);
                _at = Vector3.Lerp(_heldAt, _at, k);
                _look = Vector3.Lerp(_heldLook, _look, k);
                _fov = Mathf.Lerp(_heldFov, _fov, k);
            }

            var shake = Vector3.zero;
            if (_quake > 0f)
            {
                _quake = Mathf.Max(0f, _quake - _dt * 1.7f);
                float q = _quake * _quake * 0.07f;
                shake = new Vector3((Mathf.PerlinNoise(_t * 23f, 1.7f) - 0.5f) * q, (Mathf.PerlinNoise(4.1f, _t * 26f) - 0.5f) * 2f * q, 0f);
            }

            _c.Camera.SnapTo(new CameraPose(_at + shake, _look + shake * 0.6f, _fov));
        }

        /// <summary>Something heavy lands: the ground answers, once. Not with Reduced motion.</summary>
        private void Quake(float amount)
        {
            if (!_still) _quake = Mathf.Max(_quake, amount);
        }

        // ---------- Sound ----------

        /// <summary>No music: the first lines of a scene are said into quiet. A track that plays once (the credits song) is left alone.</summary>
        private void Hush() => _c.Sound.Music?.Play("none");

        private void Sound(Sfx sfx, float volume, float pitch = 1f) => _c.Sound.Play(sfx, volume, pitch, 0.01f);

        // ---------- Shots ----------

        private void Enter(SceneShot shot)
        {
            _quake = 0f;
            _subject = null;
            if (AtTheGate(shot))
            {
                EnterHall(shot);
                Hall.Settle();
            }
            else
            {
                EnterDen(shot);
            }

            // A close-up keeps its face; a wide shot keeps everything.
            if (_subject.HasValue) Pull(_subject.Value, 1.1f, 0.7f, 0f);
            else LetGo(0f);
        }

        private void Pull(Vector3 at, float radius, float amount, float seconds)
        {
            if (!_still) Focused?.Invoke(at, radius, amount, seconds);
        }

        private void LetGo(float seconds) => Focused?.Invoke(_look, 4f, 0f, seconds);

        /// <summary>The shots at the den's mouth; every other one is below.</summary>
        private static bool AtTheGate(SceneShot shot)
        {
            switch (shot)
            {
                case SceneShot.DenAtNight:
                case SceneShot.LanternsCatch:
                case SceneShot.MouthLights:
                case SceneShot.EyesOpen:
                case SceneShot.Title:
                case SceneShot.GateHears:
                case SceneShot.EyesTurnRed:
                case SceneShot.LeavesTheGate:
                case SceneShot.KeyInTheStone:
                case SceneShot.KeyTurns:
                case SceneShot.NamesRise:
                case SceneShot.GateOpen:
                case SceneShot.BackDown:
                    return true;
                default:
                    return false;
            }
        }

        private void Run(SceneShot shot, float t)
        {
            if (InHall) RunHall(shot, t);
            else RunDen(shot, t);
        }

        /// <summary>Sets the first place up behind the black.</summary>
        private void Stage()
        {
            Hush();
            InHall = false;
            if (!_here) _c.Dungeon.HideStairs();
            SetThePlace();
        }

        /// <summary>Takes everything of the scene's own away and gives the Hall its lights back.</summary>
        private void Strike()
        {
            LetGo(0f);
            StrikeHall();
            StrikeSet();
            _c.Camera.Camera.farClipPlane = _farBefore;
        }
    }
}
