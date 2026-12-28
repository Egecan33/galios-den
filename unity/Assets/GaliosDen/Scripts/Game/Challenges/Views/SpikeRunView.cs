using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Trap Corridor: three lanes run down the screen, split where the rules
    /// split them. Each row appears at the top as its warning shows and runs
    /// down to the hero's row as it arrives: red spikes in one or two lanes,
    /// a coin in the gap. The hero token slides to the lane under the finger
    /// (or the arrow keys). Coins and hits are counted at the top.
    /// </summary>
    public sealed class SpikeRunView : MinigameView
    {
        private const int RowPool = 6;
        private const float TopY = 460f;
        private const float HudY = 534f;
        private const float BottomY = -800f;
        private const float AfterSeconds = 0.35f;

        private readonly Image[] _laneBacks = new Image[3];
        private readonly Image[] _dividers = new Image[2];
        private Image _heroRow;
        private Image _laneGlow;
        private RectTransform _hero;
        private Image _heroDisc;
        private Image _heroIcon;
        private ArcGraphic _heroRing;
        private TimeBar _time;
        private TextMeshProUGUI _coinsLabel;
        private Image _coinIcon;
        private Image _hud;
        private PipRow _hits;
        private RingBursts _bursts;
        private readonly Row[] _rows = new Row[RowPool];

        private SpikeRun _run;
        private Transform[] _worldLanes;
        private float _heroX;
        private int _coins = -1;
        private int _hitsShown = -1;
        private int _passed;

        protected override MinigameId Id => MinigameId.SpikeRun;

        public override KeyboardStyle Keyboard => KeyboardStyle.Lanes;

        public override bool SingleFinger => true;

        public override Vector2 JudgeAnchor => new Vector2(0f, 300f);

        private static float HeroY => (float)(Lanes.HeroY * ActionSpace.HalfHeight);

        private static float LaneX(int lane) => (float)(Lanes.CenterOf(lane) * ActionSpace.HalfWidth);

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (!verdict.Landed) return "SPIKED";
            return verdict.Hits == 0 ? "UNTOUCHED" : "GRAZED";
        }

        protected override void OnBuild()
        {
            float laneWidth = (float)(Lanes.Threshold * 2 * ActionSpace.HalfWidth) - 18f;
            float height = TopY - BottomY + 60f;
            float midY = (TopY + BottomY) * 0.5f;
            for (int i = 0; i < 3; i++)
                _laneBacks[i] = Draw.Sliced(Back, "Lane" + i, Color.white, new Vector2(LaneX(i - 1), midY), new Vector2(laneWidth, height));
            for (int i = 0; i < 2; i++)
            {
                float x = (float)((i == 0 ? -Lanes.Threshold : Lanes.Threshold) * ActionSpace.HalfWidth);
                _dividers[i] = Draw.Image(Back, "Divider" + i, null, Color.white, new Vector2(x, midY), new Vector2(4f, height));
            }

            _heroRow = Draw.Sliced(Back, "HeroRow", Color.white, new Vector2(0f, HeroY), new Vector2(ActionSpace.HalfWidth * 2f - 40f, 12f));
            _time = new TimeBar(Cues, "Time", new Vector2(0f, HudY), 420f, 22f);
            _hud = Draw.Sliced(Back, "Hud", ChallengeTheme.Plate, new Vector2(0f, HudY), new Vector2(980f, 80f));
            _coinIcon = Draw.Image(Back, "CoinIcon", Art.SpriteFactory.Coin, Color.white, new Vector2(-436f, HudY), new Vector2(62f, 62f));
            _coinsLabel = Draw.Text(S.Ui, Back, "Coins", "0", 48f, Color.white, new Vector2(-310f, HudY), new Vector2(160f, 64f));
            _coinsLabel.alignment = TextAlignmentOptions.Left;
            _hits = new PipRow(Back, "Hit", 3, ChallengeSprites.Spike, 56f);

            _laneGlow = Draw.Sliced(Cues, "LaneGlow", Color.white, Vector2.zero, new Vector2(laneWidth, 150f));
            for (int i = 0; i < RowPool; i++) _rows[i] = new Row(Cues, i);
            _hero = Draw.Group(Cues, "Hero");
            _heroDisc = Draw.Image(_hero, "Disc", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(140f, 140f));
            _heroRing = Draw.Arc(_hero, "Ring", 72f, 8f, Color.white);
            _heroRing.Halo = 5f;
            _heroIcon = Draw.Image(_hero, "Icon", ChallengeSprites.Shield, Color.white, Vector2.zero, new Vector2(78f, 78f));
            _bursts = new RingBursts(Cues, "Burst", 7);
        }

        protected override void OnBind()
        {
            _run = (SpikeRun)Challenge;
            var room = Room;
            _worldLanes = room != null ? room.Lanes : null;
            _heroX = LaneX(_run.HeroLane);
            _coins = -1;
            _hitsShown = -1;
            _passed = _run.RowsPassed;
            _bursts.Clear();
            for (int i = 0; i < RowPool; i++) _rows[i].Hide();

            for (int i = 0; i < 3; i++) _laneBacks[i].color = ChallengeTheme.Fade(ChallengeTheme.Obsidian, 0.45f);
            for (int i = 0; i < 2; i++) _dividers[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.25f);
            _heroRow.color = ChallengeTheme.Fade(Theme.Gold, 0.45f);
            _heroDisc.color = ChallengeTheme.Obsidian;
            _heroIcon.color = Theme.Gold;
            _heroRing.color = Theme.GoldPale;
            _coinsLabel.color = Theme.GoldPale;
            _hits.Layout(3, new Vector2(360f, HudY), 64f);
            _hits.Set(0, Theme.Danger, ChallengeTheme.Fade(Theme.Ivory, 0.35f));
            _time.Set(1f, Theme.Ivory);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _hits.Tick(dt);
            if (_run == null || Challenge == null) return;
            float now = (float)_run.Elapsed;

            // The hero slides to the finger's lane.
            float target = LaneX(_run.HeroLane);
            _heroX = Mathf.Lerp(_heroX, target, 1f - Mathf.Exp(-dt * 22f));
            _hero.anchoredPosition = new Vector2(_heroX, HeroY);
            _laneGlow.rectTransform.anchoredPosition = new Vector2(target, HeroY);
            _laneGlow.color = ChallengeTheme.Fade(Theme.GoldPale, 0.18f);

            // Rows on their way, by row index into a small ring of visuals.
            var rows = _run.Rows;
            for (int slot = 0; slot < RowPool; slot++) _rows[slot].Used = false;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (now < row.MarkerAt || now > row.ArrivesAt + AfterSeconds) continue;
                var visual = _rows[i % RowPool];
                visual.Used = true;
                float lead = (float)_run.MarkerLead;
                float toGo = (float)(row.ArrivesAt - now);
                float progress = Mathf.Clamp01(1f - toGo / lead);
                float y = HeroY + (TopY - HeroY) * (toGo / lead);
                float alpha = Mathf.Clamp01((now - (float)row.MarkerAt) * 10f) * Sense.CueAlpha(progress);
                if (toGo < 0f) alpha *= Mathf.Clamp01(1f + toGo / AfterSeconds);
                visual.Show(i, row, y, alpha, Theme, i < _run.RowsPassed, _run.HeroLane);
            }

            for (int slot = 0; slot < RowPool; slot++)
            {
                if (!_rows[slot].Used) _rows[slot].Hide();
            }

            // What the rows did as they passed.
            if (_run.RowsPassed != _passed)
            {
                for (int i = _passed; i < _run.RowsPassed && i < rows.Count; i++) Passed(rows[i]);
                _passed = _run.RowsPassed;
            }

            if (_run.Coins != _coins)
            {
                _coins = _run.Coins;
                _coinsLabel.SetText("{0}", _coins);
            }

            if (_run.Hits != _hitsShown)
            {
                _hitsShown = _run.Hits;
                _hits.Set(Mathf.Min(_hitsShown, 3), Theme.Danger, ChallengeTheme.Fade(Theme.Ivory, 0.35f));
            }

            float left = _run.Duration > 0 ? 1f - now / (float)_run.Duration : 0f;
            _time.Set(left, left < 0.2f ? Theme.Amber : Theme.Ivory);
        }

        private void Passed(SpikeRow row)
        {
            int lane = _run.HeroLane;
            var at = new Vector2(LaneX(lane), HeroY);
            if (row.HasSpike(lane))
            {
                _bursts.Fire(at, 40f, 160f, Theme.Danger, 0.35f, 12f);
                S.Overlay.Flash(Theme.Danger, 0.4f, 0.25f);
                S.Feedback.Play(Sfx.Hurt, 0.6f);
                S.Feedback.HeroFlinch(false);
                LightLane(lane, Theme.Danger);
            }
            else if (row.CoinLane == lane)
            {
                _bursts.Rays(at, 60f, 150f, Theme.Gold, 10, 0.35f, 40f);
                S.Feedback.Play(Sfx.Coin, 0.55f, 1f + 0.04f * _run.Coins);
                LightLane(lane, Theme.Gold);
            }
            else
            {
                S.Feedback.Play(Sfx.Whiff, 0.25f, 1.2f);
            }
        }

        private void LightLane(int lane, Color color)
        {
            if (_worldLanes == null) return;
            int index = lane - Lanes.Left;
            if (index >= 0 && index < _worldLanes.Length) Light(_worldLanes[index], color, 1f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(new Vector2(_heroX, HeroY), 60f, 260f, c, 0.45f, 16f);
            if (verdict.Landed) _bursts.Rays(new Vector2(_heroX, HeroY), 100f, 330f, Theme.GoldPale, 16, 0.55f, 80f);
        }

        protected override void OnUnbind()
        {
            _run = null;
            _worldLanes = null;
            _bursts.Clear();
            for (int i = 0; i < RowPool; i++) _rows[i].Hide();
        }

        /// <summary>One row's visuals: a spike or a coin in each lane.</summary>
        private sealed class Row
        {
            private readonly RectTransform _root;
            private readonly Image[] _pads = new Image[3];
            private readonly Image[] _shades = new Image[3];
            private readonly Image[] _spikes = new Image[3];
            private readonly Image[] _coins = new Image[3];
            private readonly Image _band;
            private int _shown = -1;

            public bool Used;

            public Row(Transform parent, int index)
            {
                _root = Draw.Group(parent, "Row" + index);
                _band = Draw.Sliced(_root, "Band", Color.white, Vector2.zero, new Vector2(ActionSpace.HalfWidth * 2f - 40f, 16f));
                for (int lane = 0; lane < 3; lane++)
                {
                    var at = new Vector2(LaneX(lane - 1), 0f);
                    // A red pad across the lane and a dark edge under the spike: danger reads over any floor.
                    _pads[lane] = Draw.Sliced(_root, "Pad" + lane, Color.white, at, new Vector2(300f, 96f));
                    _shades[lane] = Draw.Image(_root, "Shade" + lane, ChallengeSprites.Spike, Color.white, at + new Vector2(0f, 4f), new Vector2(186f, 162f));
                    _spikes[lane] = Draw.Image(_root, "Spike" + lane, ChallengeSprites.Spike, Color.white, at, new Vector2(150f, 130f));
                    _coins[lane] = Draw.Image(_root, "Coin" + lane, Art.SpriteFactory.Coin, Color.white, at, new Vector2(100f, 100f));
                }

                _root.gameObject.SetActive(false);
            }

            public void Show(int rowIndex, SpikeRow row, float y, float alpha, ChallengeTheme theme, bool passed, int heroLane)
            {
                if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
                _root.anchoredPosition = new Vector2(0f, y);
                bool fresh = _shown != rowIndex;
                _shown = rowIndex;
                for (int lane = 0; lane < 3; lane++)
                {
                    int l = lane + Lanes.Left;
                    bool spike = row.HasSpike(l);
                    bool coin = row.CoinLane == l && !(passed && heroLane == l);
                    if (fresh || passed)
                    {
                        Draw.Show(_spikes[lane], spike);
                        Draw.Show(_shades[lane], spike);
                        Draw.Show(_pads[lane], spike);
                        Draw.Show(_coins[lane], coin);
                    }

                    if (spike)
                    {
                        Draw.Alpha(_spikes[lane], theme.Danger, alpha);
                        Draw.Alpha(_shades[lane], ChallengeTheme.Halo, alpha);
                        Draw.Alpha(_pads[lane], theme.Danger, alpha * 0.3f);
                    }

                    if (coin) _coins[lane].color = new Color(1f, 1f, 1f, alpha);
                }

                Draw.Alpha(_band, theme.Danger, alpha * 0.25f);
            }

            public void Hide()
            {
                _shown = -1;
                if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
            }
        }
    }
}
