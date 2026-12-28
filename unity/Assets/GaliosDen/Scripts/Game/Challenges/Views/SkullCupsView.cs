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
    /// Gambler's Table: three skull cups in a row, exactly where the rules take
    /// the taps. A round opens with the coin's cup lifted, then the cups come
    /// down and trade places: the one going right passes in front, the one
    /// going left behind, so a swap reads as a swap. When they stop, thin
    /// rings ask for a pick and a short bar runs out. Every cup lifts for the
    /// reveal. Three pips keep the rounds.
    /// </summary>
    public sealed class SkullCupsView : MinigameView
    {
        private const int Cups = SkullCups.CupCount;
        private const float CupSize = 236f;
        private const float LiftHeight = 170f;
        private const float LiftSeconds = 0.16f;

        /// <summary>The coin's cup starts down this long before the show ends, so it lands before the first swap.</summary>
        private const float LowerLead = 0.22f;

        private const float ArcHeight = 62f;
        private const float ArcScale = 0.09f;
        private const float TitleBelow = 190f;
        private const float PipsBelow = 318f;

        private static readonly Color Bone = new Color(0.93f, 0.88f, 0.76f);
        private static readonly Color Hollow = new Color(0.1f, 0.06f, 0.12f, 0.92f);

        private RectTransform _cupLayer;
        private readonly RectTransform[] _cups = new RectTransform[Cups];
        private readonly Image[] _bodies = new Image[Cups];
        private readonly Image[] _shadows = new Image[Cups];
        private readonly ArcGraphic[] _rings = new ArcGraphic[Cups];
        private readonly float[] _lift = new float[Cups];
        private Image _coin;
        private Image _coinMark;
        private Image _coinGlow;
        private TextMeshProUGUI _title;
        private PipRow _rounds;
        private TimeBar _time;
        private RingBursts _bursts;

        private SkullCups _game;
        private int _round = -1;
        private int _swap = -1;
        private bool _landed;
        private bool _picking;
        private bool _revealing;
        private float _titlePop = -1f;
        private float _coinPop = -1f;
        private float _baseY;

        protected override MinigameId Id => MinigameId.SkullCups;

        public override KeyboardStyle Keyboard => KeyboardStyle.Spots;

        /// <summary>Nothing to pick while the cups move; then the ring starts in the middle, wherever the coin went.</summary>
        public override int KeySpots => _game != null && !_game.IsDone && _game.IsPicking ? Cups : 0;

        public override int KeySpotStart => 1;

        public override Vector2 KeySpot(int index) => Slot(index);

        public override float KeySpotRadius => ActionSpace.Radius(0.22);

        /// <summary>The verdict lands on the felt under the lifted cups and the coin, so they and the dealer's nod stay in view.</summary>
        public override Vector2 JudgeAnchor => new Vector2(0f, _baseY - 230f);

        /// <summary>Each swap whooshes; the music steps back while the cups move (the eyes still do the work).</summary>
        public override bool Listening => _game != null && !_game.IsDone && !_game.IsPicking;

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (!verdict.Landed) return "THE TABLE WINS";
            return verdict.Judgement == StrikeJudgement.Perfect ? "ALL THREE" : "TWO OF THREE";
        }

        protected override void OnBuild()
        {
            _baseY = ActionSpace.ToStage(SkullCups.SlotPosition(0)).y;
            for (int i = 0; i < Cups; i++)
            {
                var at = Slot(i);
                _shadows[i] = Draw.Image(Back, "Shadow" + i, ChallengeSprites.SoftDot, Color.black, at + new Vector2(0f, -CupSize * 0.4f), new Vector2(CupSize * 1.25f, CupSize * 0.42f));
                _rings[i] = Draw.Arc(Back, "Ring" + i, ActionSpace.Radius(0.22), 3f, Color.white);
                _rings[i].rectTransform.anchoredPosition = at;
            }

            _coinGlow = Draw.Image(Cues, "CoinGlow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(240f, 240f));
            _coin = Draw.Image(Cues, "Coin", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(96f, 96f));
            _coinMark = Draw.Image(_coin.transform, "Mark", ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(44f, 44f));

            // The cups have a layer of their own: their order in it is who passes in front.
            _cupLayer = Draw.Group(Cues, "Cups");
            for (int i = 0; i < Cups; i++)
            {
                _cups[i] = Draw.Group(_cupLayer, "Cup" + i);
                _bodies[i] = Draw.Image(_cups[i], "Skull", ChallengeSprites.SkullCup, Bone, Vector2.zero, new Vector2(CupSize, CupSize));
                Draw.Image(_cups[i], "Face", ChallengeSprites.SkullFace, Hollow, Vector2.zero, new Vector2(CupSize, CupSize));
            }

            _title = Draw.Display(S.Ui, Cues, "Title", "WATCH", 56f, new Vector2(0f, _baseY - TitleBelow), new Vector2(800f, 90f));
            Draw.Sliced(Back, "RoundPlate", ChallengeTheme.Plate, new Vector2(0f, _baseY - PipsBelow), new Vector2(SkullCups.RoundCount * 64f + 44f, 62f));
            _rounds = new PipRow(Back, "Round", SkullCups.RoundCount, ChallengeSprites.Dot, 40f);
            _time = new TimeBar(Cues, "Time", new Vector2(0f, _baseY - 258f), 520f, 16f);
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        private Vector2 Slot(double place) => new Vector2((float)SkullCups.SlotX(place) * ActionSpace.HalfWidth, _baseY);

        protected override void OnBind()
        {
            _game = (SkullCups)Challenge;
            _round = -1;
            _bursts.Clear();
            _coinPop = -1f;
            for (int i = 0; i < Cups; i++)
            {
                _lift[i] = 0f;
                _bodies[i].color = Bone;
                _shadows[i].color = new Color(0f, 0f, 0f, 0.4f);
            }

            _coin.color = Theme.Gold;
            _coinMark.color = Theme.GoldPale;
            _rounds.Layout(SkullCups.RoundCount, new Vector2(0f, _baseY - PipsBelow), 64f);
            PaintRounds();
            _time.Show(false);
            StartRound();
            Pose(0f);
        }

        private void StartRound()
        {
            _round = _game.RoundIndex;
            _swap = -1;
            _landed = false;
            _picking = false;
            _revealing = false;
            _time.Show(false);
            SetTitle("WATCH");
            for (int i = 0; i < Cups; i++) _cups[i].SetSiblingIndex(i);
        }

        private void SetTitle(string words)
        {
            _title.SetText(words);
            Draw.GoldFill(_title, Theme);
            _titlePop = 0f;
        }

        private void PaintRounds()
        {
            for (int i = 0; i < SkullCups.RoundCount; i++)
            {
                bool? found = _game.Found[i];
                _rounds.Paint(i, !found.HasValue ? ChallengeTheme.Fade(Theme.Ivory, 0.45f) : found.Value ? Theme.Gold : Theme.Danger);
            }
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _rounds.Tick(dt);
            if (_game == null || Challenge == null) return;
            if (_game.RoundIndex != _round) StartRound();
            if (_game.IsRevealing && !_revealing) Reveal();
            else if (_game.IsPicking && !_picking) OpenPick();

            var round = _game.Round;
            if (!_landed && !_revealing && _game.RoundTime >= round.ShowSeconds - LowerLead && _lift[round.CoinSlot] <= 0f)
            {
                // The coin's cup is down: from here on the eyes do the work.
                _landed = true;
                S.Feedback.Play(Sfx.Click, 0.45f, 0.8f);
            }

            int swap = _revealing ? -1 : round.SwapAt(_game.RoundTime);
            if (swap >= 0 && swap != _swap) StartSwap(round.Swaps[swap]);
            _swap = swap;
            Pose(dt);

            if (_picking && !_revealing)
            {
                float left = 1f - (float)((_game.RoundTime - round.PickOpensAt) / (round.PickClosesAt - round.PickOpensAt));
                _time.Set(left, left < 0.3f ? Theme.Amber : Theme.Ivory);
            }

            float title = 1f;
            if (_titlePop >= 0f)
            {
                _titlePop += dt;
                title = Draw.EaseOutBack(_titlePop / 0.25f);
                if (_titlePop > 0.25f) _titlePop = -1f;
            }

            _title.rectTransform.localScale = new Vector3(title, title, 1f);
            _title.alpha = _revealing ? 0f : 1f;
        }

        /// <summary>Places every cup, its shadow, the coin and the pick rings for this moment of the round.</summary>
        private void Pose(float dt)
        {
            var round = _game.Round;
            double t = _game.RoundTime;
            bool showing = !_revealing && t < round.ShowSeconds - LowerLead;
            float arc = Sense.ReducedMotion ? 0.3f : 1f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 7f);
            for (int c = 0; c < Cups; c++)
            {
                float target = _revealing || (showing && c == round.CoinSlot) ? 1f : 0f;
                _lift[c] = Mathf.MoveTowards(_lift[c], target, dt / LiftSeconds);
                float lift = Draw.EaseOutCubic(_lift[c]);

                double place = round.CupPlace(c, _revealing ? round.PickOpensAt : t, out double travel, out bool toRight);
                var at = Slot(place);
                float swing = Mathf.Sin((float)travel * Mathf.PI);
                float side = toRight ? -1f : 1f;
                float scale = 1f - side * ArcScale * swing * arc;
                _cups[c].anchoredPosition = at + new Vector2(0f, side * ArcHeight * swing * arc + LiftHeight * lift);
                _cups[c].localScale = new Vector3(scale, scale, 1f);
                _cups[c].localEulerAngles = new Vector3(0f, 0f, Sense.ReducedMotion ? 0f : -9f * lift + (toRight ? -7f : 7f) * swing);

                _shadows[c].rectTransform.anchoredPosition = at + new Vector2(0f, -CupSize * 0.4f + side * ArcHeight * swing * arc);
                float shade = 1f - 0.45f * lift;
                _shadows[c].rectTransform.localScale = new Vector3(shade * scale, shade, 1f);

                bool ask = _picking && !_revealing;
                Draw.Show(_rings[c], ask || (_revealing && _game.PickedSlot == c));
                if (ask) _rings[c].color = ChallengeTheme.Fade(Theme.Ivory, 0.3f + 0.3f * pulse);
            }

            int coinSlot = _revealing ? round.CoinEndSlot : round.CoinSlot;
            int coinCup = _revealing ? CupOn(round, round.CoinEndSlot) : round.CoinSlot;
            bool coin = _lift[coinCup] > 0.04f && (_revealing || t < round.ShowSeconds);
            Draw.Show(_coin, coin);
            Draw.Show(_coinGlow, coin);
            if (!coin) return;
            float pop = 1f;
            if (_coinPop >= 0f)
            {
                _coinPop += dt;
                pop = 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(_coinPop / 0.3f) * Mathf.PI);
                if (_coinPop > 0.3f) _coinPop = -1f;
            }

            var spot = Slot(coinSlot) + new Vector2(0f, -CupSize * 0.3f);
            _coin.rectTransform.anchoredPosition = spot;
            _coin.rectTransform.localScale = new Vector3(pop, pop * 0.82f, 1f);
            _coinGlow.rectTransform.anchoredPosition = spot;
            Draw.Alpha(_coinGlow, Theme.Gold, 0.22f + 0.1f * pulse);
        }

        /// <summary>The cup that ends the shuffle on <paramref name="slot"/>.</summary>
        private static int CupOn(CupRound round, int slot)
        {
            for (int c = 0; c < Cups; c++)
            {
                if (Mathf.RoundToInt((float)round.CupPlace(c, round.PickOpensAt, out _, out _)) == slot) return c;
            }

            return slot;
        }

        private void StartSwap(CupSwap swap)
        {
            // Cups are named after the slot they start the round on; find the two on this swap's slots.
            var round = _game.Round;
            for (int c = 0; c < Cups; c++)
            {
                int from = Mathf.RoundToInt((float)round.CupPlace(c, swap.StartsAt, out _, out _));
                if (from == swap.SlotA) _cups[c].SetAsLastSibling(); // going right: in front
                else if (from == swap.SlotB) _cups[c].SetAsFirstSibling(); // going left: behind
            }

            S.Feedback.Play(Sfx.Swing, CueLevels.CupSwap, 1.05f + 0.1f * _round + 0.04f * (_swap & 1));
            Pulse();
        }

        private void OpenPick()
        {
            _picking = true;
            SetTitle("WHICH ONE?");
            _time.Show(true);
            _time.Set(1f, Theme.Ivory);
            S.Feedback.Drum(false, 0.45f);
        }

        private void Reveal()
        {
            _revealing = true;
            _picking = true;
            _time.Show(false);
            _coinPop = 0f;
            var round = _game.Round;
            bool found = _game.Found[_game.RoundIndex] == true;
            var coinAt = Slot(round.CoinEndSlot) + new Vector2(0f, -CupSize * 0.3f);
            PaintRounds();
            _rounds.Pop(_game.RoundIndex);
            if (found)
            {
                _bursts.Fire(coinAt, 40f, 190f, Theme.Gold, 0.4f, 12f);
                _bursts.Fire(coinAt, 20f, 110f, Theme.GoldPale, 0.28f, 6f);
                S.Feedback.Play(Sfx.Coin, 0.75f, 1f + 0.08f * _game.RoundIndex);
                S.Feedback.Note(Mathf.Min(7, 2 * _game.FoundCount), 0.55f);
                var room = Room;
                if (room != null) Light(room.Anchor("Table"), Theme.Gold, 1.6f);
            }
            else
            {
                if (_game.PickedSlot.HasValue) _bursts.Fire(Slot(_game.PickedSlot.Value), 40f, 150f, Theme.Danger, 0.35f, 9f);
                _bursts.Fire(coinAt, 30f, 110f, ChallengeTheme.Fade(Theme.Ivory, 0.7f), 0.3f, 5f);
                S.Feedback.Play(Sfx.Whiff, 0.5f, 0.85f);
            }

            if (_game.PickedSlot.HasValue) _rings[_game.PickedSlot.Value].color = found ? Theme.Gold : Theme.Danger;
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_game == null || e.Action.Kind != ActionKind.Press || !_game.IsPicking) return;
            if (SkullCups.SlotAt(e.Action.X, e.Action.Y).HasValue) S.Feedback.Play(Sfx.Click, 0.4f, 1.2f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(new Vector2(0f, _baseY), 140f, 520f, c, 0.45f, 14f);
        }

        protected override void OnUnbind()
        {
            _game = null;
            _bursts.Clear();
        }
    }
}
