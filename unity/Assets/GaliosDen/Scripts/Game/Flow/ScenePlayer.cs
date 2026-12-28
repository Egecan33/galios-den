using System;
using System.Collections;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Plays a scene (unity/DESIGN.md, "Scenes"): the words and their order come
    /// from <see cref="Scenes.Build"/>, the picture is the real 3D Hall or the
    /// real corridor with the real models, and <see cref="SceneView"/> lays the
    /// bars and the line over it.
    /// <para>
    /// One line is one shot. A shot says where everything stands when it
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
    /// It runs on unscaled time and allocates only when a shot begins.
    /// </summary>
    public sealed partial class ScenePlayer
    {
        /// <summary>The screen shape the shots are framed for; a wider window sees more at the sides, a narrower phone the same width.</summary>
        private const float Aspect = 1080f / 1920f;

        /// <summary>Seconds of black (then of the first picture coming up) before the first line.</summary>
        private const float Overture = 1.5f;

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
        private float _veil;
        private float _veilGoal;
        private float _veilRate = 1f;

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

        /// <summary>The next line now, as a tap does. The very first moment of a line ignores it, so a double tap does not lose one.</summary>
        public void Next()
        {
            if (Playing && _t > 0.2f) _next = true;
        }

        /// <summary>Leaves, as a hold does.</summary>
        public void Leave() => Left = true;

        /// <summary>
        /// Seconds a line stays: time to read it at an easy pace and to look
        /// at what it says, never under four and a half. Public so a test can
        /// hold every language to it.
        /// </summary>
        public static float ReadingSeconds(string shown) => Mathf.Clamp(2.5f + (shown ?? string.Empty).Length * 0.05f, 4.5f, 8f);

        /// <summary>
        /// Plays the whole scene. The screen is black when it is called (the
        /// director's fader) and black when it returns, except after an opening
        /// that ran to its end: then the camera stands on the menu's framing
        /// with the usual dusk, and <see cref="HandedOver"/> is true.
        /// </summary>
        public IEnumerator Play(SceneScript script)
        {
            _script = script;
            Id = script.Id;
            Playing = true;
            Left = false;
            HandedOver = false;
            Line = -1;
            _next = false;
            _still = _c.Progression.ReducedMotion;
            _c.Camera.Showcase = false;
            _view.Show(barsIn: true);
            _view.Veil = _veil = 1f;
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
                float lead = i == 0 ? Overture : 0f;
                _seconds = lead + ReadingSeconds(Shown(line.Text));
                _heldAt = _at;
                _heldLook = _look;
                _heldFov = _fov;
                _glide = 0f;
                Enter(line.Shot);
                if (i == 0) Lift(1.8f);
                else if (_still) Lift(0.35f);
                if (title) _view.ShowTitle(line.Text);
                else if (lead <= 0f) _view.Say(line.Text);

                bool said = lead <= 0f;
                while (_t < _seconds && !_next && !Left)
                {
                    Step();
                    if (!said && _t >= lead)
                    {
                        said = true;
                        _view.Say(line.Text);
                    }

                    yield return null;
                }

                if (!_next && !Left && !title && i < script.Lines.Count - 1)
                {
                    // Out of its own accord: the words go first, then the next picture comes.
                    _view.Quiet();
                    float gone = _t + 0.4f;
                    while (_t < gone && !_next && !Left)
                    {
                        Step();
                        yield return null;
                    }
                }
            }

            if (!Left && script.Id == SceneId.Opening) yield return HandOver();
            else yield return FadeAway(Left ? 0.35f : 1.1f);
            Playing = false;
        }

        /// <summary>True when the scene ended on the menu's own framing with the light on: nothing has to be hidden behind black.</summary>
        public bool HandedOver { get; private set; }

        /// <summary>Drops everything at once: for a flow that is cut off from outside.</summary>
        public void Abort()
        {
            if (!Playing) return;
            Playing = false;
            Strike();
            _view.Hide();
        }

        /// <summary>One frame of the scene.</summary>
        private void Step()
        {
            _dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f) * SpeedUp;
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
                t += _dt > 0f ? _dt : Time.unscaledDeltaTime;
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

            _c.Fader.SetBlack(1f);
            Strike();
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

            _c.Camera.SnapTo(new CameraPose(_at, _look, _fov));
        }

        // ---------- Sound ----------

        /// <summary>No music: the first lines of a scene are said into quiet. A track that plays once (the credits song) is left alone.</summary>
        private void Hush() => _c.Sound.Music?.Play("none");

        private void Sound(Sfx sfx, float volume, float pitch = 1f) => _c.Sound.Play(sfx, volume, pitch, 0.01f);

        // ---------- Shots ----------

        private void Enter(SceneShot shot)
        {
            switch (shot)
            {
                case SceneShot.DenAtNight:
                case SceneShot.LanternsCatch:
                case SceneShot.MouthLights:
                case SceneShot.EyesOpen:
                case SceneShot.Title:
                case SceneShot.EyesTurnRed:
                case SceneShot.SomethingWoke:
                case SceneShot.NamesRise:
                case SceneShot.GateOpen:
                    EnterHall(shot);
                    break;
                default:
                    EnterDen(shot);
                    break;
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
            _c.Dungeon.HideStairs();
        }

        /// <summary>Takes everything of the scene's own away and gives the Hall its lights back.</summary>
        private void Strike()
        {
            StrikeDen();
            StrikeHall();
        }
    }
}
