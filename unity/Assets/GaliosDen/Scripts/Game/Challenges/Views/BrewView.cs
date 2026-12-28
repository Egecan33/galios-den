using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Alchemist's Table: four flask buttons in a row, exactly where the rules
    /// take the taps. First the table plays the recipe (WATCH): each flask
    /// flares and sings its own note in turn. Then YOUR TURN: tap them back in
    /// order. Pips count the recipe, and the time bar shows how long the
    /// brew stays Perfect (the gold part) before it is only Good.
    /// </summary>
    public sealed class BrewView : MinigameView
    {
        private const int Flasks = Brew.FlaskCount;
        private const int MaxSequence = 8;
        private const float ButtonSize = 186f;

        /// <summary>Each flask's note on the Hicaz scale.</summary>
        private static readonly int[] Degrees = CueLevels.FlaskDegrees;

        private readonly Image[] _glows = new Image[Flasks];
        private readonly Image[] _discs = new Image[Flasks];
        private readonly ArcGraphic[] _rings = new ArcGraphic[Flasks];
        private readonly Image[] _icons = new Image[Flasks];
        private readonly float[] _flare = new float[Flasks];
        private readonly float[] _dip = new float[Flasks];
        private readonly float[] _shake = new float[Flasks];
        private readonly Color[] _colors = new Color[Flasks];
        private readonly Vector2[] _at = new Vector2[Flasks];
        private readonly Transform[] _world = new Transform[Flasks];
        private TextMeshProUGUI _title;
        private Image _titlePlate;
        private Image _tray;
        private PipRow _pips;
        private TimeBar _time;
        private RingBursts _bursts;

        private Brew _brew;
        private int _flashesSeen;
        private int _progress;
        private int _pressed = -1;
        private bool _open;
        private float _titlePop = -1f;

        protected override MinigameId Id => MinigameId.Brew;

        public override KeyboardStyle Keyboard => KeyboardStyle.Spots;

        public override int KeySpots => _brew != null && !_brew.IsShowing && !_brew.IsDone ? Flasks : 0;

        public override Vector2 KeySpot(int index) => _at[index];

        public override float KeySpotRadius => ButtonSize * 0.56f;

        public override Vector2 JudgeAnchor => new Vector2(0f, 430f);

        /// <summary>Each flask sings its own note as it flares.</summary>
        public override bool SoundCues => true;

        /// <summary>While the recipe plays.</summary>
        public override bool Listening => _brew != null && _brew.IsShowing && !_brew.IsDone;

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (verdict.Landed) return verdict.Judgement == StrikeJudgement.Perfect ? "SWIFT BREW" : "BREWED";
            return verdict.Judgement == StrikeJudgement.Whiff ? "WRONG FLASK" : "TOO SLOW";
        }

        protected override void OnBuild()
        {
            for (int i = 0; i < Flasks; i++)
            {
                var at = ActionSpace.ToStage(Brew.FlaskPosition(i));
                _at[i] = at;
                _glows[i] = Draw.Image(Cues, "Glow" + i, ChallengeSprites.SoftDot, Color.white, at, new Vector2(300f, 300f));
                _discs[i] = Draw.Image(Cues, "Disc" + i, ChallengeSprites.Dot, Color.white, at, new Vector2(ButtonSize, ButtonSize));
                _rings[i] = Draw.Arc(Cues, "Ring" + i, ButtonSize * 0.5f, 9f, Color.white);
                _rings[i].Halo = 5f;
                _rings[i].rectTransform.anchoredPosition = at;
                _icons[i] = Draw.Image(Cues, "Flask" + i, ChallengeSprites.Flask, Color.white, at, new Vector2(118f, 118f));
            }

            _tray = Draw.Sliced(Back, "Tray", ChallengeTheme.Plate, new Vector2(0f, -284f), new Vector2(720f, 158f));
            _titlePlate = Draw.Sliced(Cues, "TitlePlate", ChallengeTheme.Plate, new Vector2(0f, 214f), new Vector2(480f, 92f));
            _title = Draw.Display(S.Ui, Cues, "Title", "WATCH", 60f, new Vector2(0f, 214f), new Vector2(800f, 90f));
            _pips = new PipRow(Back, "Pip", MaxSequence, ChallengeSprites.Diamond, 48f);
            _time = new TimeBar(Cues, "Time", new Vector2(0f, -320f), 640f, 26f);
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        protected override void OnBind()
        {
            _brew = (Brew)Challenge;
            _flashesSeen = 0;
            _progress = _brew.Progress;
            _pressed = -1;
            _open = !_brew.IsShowing;
            _titlePop = 0f;
            _bursts.Clear();

            _colors[0] = Theme.Gold;
            _colors[1] = Theme.Teal;
            _colors[2] = Theme.Ember;
            _colors[3] = Theme.Feint;
            for (int i = 0; i < Flasks; i++)
            {
                _flare[i] = -1f;
                _dip[i] = -1f;
                _shake[i] = -1f;
                _discs[i].color = ChallengeTheme.Obsidian;
            }

            Title(_open ? "YOUR TURN" : "WATCH");
            Draw.GoldFill(_title, Theme);
            _pips.Layout(Mathf.Min(MaxSequence, _brew.Sequence.Count), new Vector2(0f, -250f), 64f);
            _pips.Set(0, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.3f));
            float total = (float)(_brew.InputClosesAt - _brew.InputOpensAt);
            _time.Mark(total > 0f ? 1f - (float)(_brew.PerfectBy - _brew.InputOpensAt) / total : 1f, Theme.Gold);
            _time.Set(1f, Theme.Gold);
            MapWorldFlasks();
        }

        /// <summary>
        /// The table's flasks stand two by two; the buttons are a row. Each button
        /// lights the world flask that sits the same rank from the left on screen.
        /// </summary>
        /// <summary>A touch on a world flask is a touch on its button: both are the same flask.</summary>
        public override PlayerAction MapInput(in GestureEvent e)
        {
            if (e.Injected || e.Action.Kind != ActionKind.Press || _world[0] == null) return e.Action;
            if (Brew.FlaskAt(e.Action.X, e.Action.Y).HasValue) return e.Action;
            int best = -1;
            float bestDistance = 110f * 110f;
            for (int i = 0; i < Flasks; i++)
            {
                if (_world[i] == null || !S.Stage.WorldToStage(_world[i].position, out var at)) continue;
                float d = (e.Stage - at).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = i;
            }

            if (best < 0) return e.Action;
            var flask = Brew.FlaskPosition(best);
            return PlayerAction.Press(flask.X, flask.Y);
        }

        private void MapWorldFlasks()
        {
            for (int i = 0; i < Flasks; i++) _world[i] = null;
            var room = Room;
            var flasks = room != null ? room.Flasks : null;
            if (flasks == null || flasks.Length < Flasks) return;
            var xs = new float[Flasks];
            for (int i = 0; i < Flasks; i++)
            {
                _world[i] = flasks[i];
                xs[i] = flasks[i] != null && S.Stage.WorldToStage(flasks[i].position, out var at) ? at.x : i;
            }

            for (int i = 1; i < Flasks; i++)
            {
                for (int j = i; j > 0 && xs[j] < xs[j - 1]; j--)
                {
                    float x = xs[j];
                    xs[j] = xs[j - 1];
                    xs[j - 1] = x;
                    var t = _world[j];
                    _world[j] = _world[j - 1];
                    _world[j - 1] = t;
                }
            }
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _pips.Tick(dt);
            if (_brew == null || Challenge == null) return;
            double now = _brew.Elapsed;

            // The recipe plays: each flash flares its flask and sings.
            var times = _brew.FlashTimes;
            while (_flashesSeen < times.Count && now >= times[_flashesSeen])
            {
                int flask = _brew.Sequence[_flashesSeen];
                _flare[flask] = 0f;
                S.Feedback.BeatNote(Degrees[flask], CueLevels.FlaskNote);
                Light(_world[flask], _colors[flask], 1.1f);
                Pulse(flask);
                _flashesSeen++;
                if (_brew.IsShowing) _pips.Set(_flashesSeen, ChallengeTheme.Fade(Theme.Ivory, 0.8f), ChallengeTheme.Fade(Theme.Ivory, 0.3f));
            }

            if (!_open && !_brew.IsShowing)
            {
                _open = true;
                Title("YOUR TURN");
                _titlePop = 0f;
                _pips.Set(0, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.3f));
                S.Feedback.Play(Sfx.Click, 0.5f, 1.2f);
            }

            if (_brew.Progress != _progress)
            {
                for (int step = _progress; step < _brew.Progress; step++) Poured(_brew.Sequence[step]);
                _progress = _brew.Progress;
                _pips.Set(_progress, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.3f));
            }

            int? flashing = _brew.IsShowing ? _brew.FlashingAt(now) : null;
            for (int i = 0; i < Flasks; i++) PaintFlask(i, dt, flashing.HasValue && flashing.Value == i);

            float title = 1f;
            if (_titlePop >= 0f)
            {
                _titlePop += dt;
                title = Draw.EaseOutBack(_titlePop / 0.25f);
                if (_titlePop > 0.25f) _titlePop = -1f;
            }

            _title.rectTransform.localScale = new Vector3(title, title, 1f);
            _titlePlate.rectTransform.localScale = new Vector3(title, title, 1f);

            if (_open)
            {
                float total = (float)(_brew.InputClosesAt - _brew.InputOpensAt);
                float left = total > 0f ? (float)((_brew.InputClosesAt - now) / total) : 0f;
                _time.Set(left, now <= _brew.PerfectBy ? Theme.Gold : left < 0.2f ? Theme.Danger : Theme.Ivory);
            }
        }

        /// <summary>WATCH or YOUR TURN, on a plate as wide as its words.</summary>
        private void Title(string text)
        {
            _title.SetText(text);
            _title.alpha = 1f;
            _titlePlate.enabled = true;
            _titlePlate.rectTransform.sizeDelta = new Vector2(_title.GetPreferredValues().x + 80f, 92f);
        }

        private void PaintFlask(int i, float dt, bool flashing)
        {
            float flare = 0f;
            if (_flare[i] >= 0f)
            {
                _flare[i] += dt;
                float k = _flare[i] / 0.4f;
                flare = 1f - Mathf.Clamp01(k);
                if (k >= 1f) _flare[i] = -1f;
            }

            if (flashing) flare = Mathf.Max(flare, 0.85f);

            float scale = 1f + 0.22f * flare;
            if (_dip[i] >= 0f)
            {
                _dip[i] += dt;
                scale *= 1f - 0.1f * Mathf.Sin(Mathf.Clamp01(_dip[i] / 0.16f) * Mathf.PI);
                if (_dip[i] > 0.16f) _dip[i] = -1f;
            }
            else if (_open && !flashing && flare <= 0f)
            {
                scale *= 1f + 0.025f * Mathf.Sin(Age * 3f + i);
            }

            var offset = Vector2.zero;
            if (_shake[i] >= 0f)
            {
                _shake[i] += dt;
                offset.x = Mathf.Sin(_shake[i] * 70f) * 14f * (1f - Mathf.Clamp01(_shake[i] / 0.4f));
                if (_shake[i] > 0.4f) _shake[i] = -1f;
            }

            var at = _at[i] + offset;
            var s = new Vector3(scale, scale, 1f);
            _discs[i].rectTransform.anchoredPosition = at;
            _discs[i].rectTransform.localScale = s;
            _icons[i].rectTransform.anchoredPosition = at;
            _icons[i].rectTransform.localScale = s;
            _rings[i].rectTransform.anchoredPosition = at;
            _rings[i].rectTransform.localScale = s;
            _glows[i].rectTransform.anchoredPosition = at;

            var color = _colors[i];
            float rest = _open ? 0.95f : 0.55f;
            Draw.Alpha(_icons[i], Color.Lerp(color, Color.white, flare * 0.5f), Mathf.Max(rest, flare));
            Draw.Alpha(_rings[i], color, Mathf.Max(_open ? 0.8f : 0.4f, flare));
            Draw.Show(_glows[i], flare > 0.01f);
            if (flare > 0.01f) Draw.Alpha(_glows[i], color, flare * 0.9f);
        }

        private void Poured(int flask)
        {
            _flare[flask] = 0f;
            _bursts.Fire(_at[flask], ButtonSize * 0.45f, ButtonSize * 0.85f, _colors[flask], 0.3f, 8f);
            S.Feedback.Note(Degrees[flask], 0.65f);
            Light(_world[flask], _colors[flask], 1.1f);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (e.Action.Kind != ActionKind.Press || _brew == null) return;
            var a = MapInput(e);
            int? flask = Brew.FlaskAt(a.X, a.Y);
            _pressed = flask.HasValue ? flask.Value : -1;
            if (_pressed >= 0 && !_brew.IsShowing) _dip[_pressed] = 0f;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            if (verdict.Landed)
            {
                // The verdict speaks now: the plate steps aside for the rays.
                _title.alpha = 0f;
                _titlePlate.enabled = false;
                for (int i = 0; i < Flasks; i++) _bursts.Fire(_at[i], 40f, ButtonSize, ChallengeTheme.Fade(Theme.Gold, 0.85f), 0.45f, 10f);
                _bursts.Rays(new Vector2(0f, _at[0].y), 160f, 480f, Theme.GoldPale, 20, 0.6f, 100f);
                var room = Room;
                if (room != null) Light(room.Cauldron, Theme.Gold, 1.8f);
            }
            else if (verdict.Judgement == StrikeJudgement.Whiff && _pressed >= 0)
            {
                _shake[_pressed] = 0f;
                _bursts.Fire(_at[_pressed], ButtonSize * 0.4f, ButtonSize, Theme.Danger, 0.4f, 12f);
                S.Feedback.Play(Sfx.Shatter, 0.5f, 1.2f);
            }
        }

        protected override void OnUnbind()
        {
            _brew = null;
            _bursts.Clear();
            for (int i = 0; i < Flasks; i++) _world[i] = null;
        }
    }
}
