using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Sunken Chest: a dial around the winch and a chest on a chain under it.
    /// The dial is the tension: ivory while the chain is slack, a gold band
    /// where it bites and the chest climbs fast, red at the limit. The chain
    /// sways while slack and shivers as it strains. A tug is counted in by a
    /// ring closing on the chest and bubbles rising, and the dial shows how
    /// far the needle will jump. Two links by the dial are the two slips.
    /// </summary>
    public sealed class ChainHaulView : MinigameView
    {
        private const float DialRadius = 150f;
        private const float DialStart = -120f;
        private const float DialSweep = 240f;
        private const float RedFrom = 0.85f;
        private const float ZoneOffset = 22f;
        private const float ChestSize = 190f;
        private const int Links = 20;
        private const float LinkGap = 34f;
        private const int Bubbles = 8;

        private static readonly Color Wood = new Color(0.7f, 0.43f, 0.2f);
        private static readonly Color Iron = new Color(0.17f, 0.14f, 0.2f);
        private static readonly Color Steel = new Color(0.66f, 0.68f, 0.75f);
        private static readonly Color Deep = new Color(0.22f, 0.4f, 0.52f);

        private RectTransform _dial;
        private ArcGraphic _track;
        private ArcGraphic _biteBand;
        private ArcGraphic _redBand;
        private ArcGraphic _fill;
        private ArcGraphic _ghost;
        private Image _needle;
        private readonly Image[] _slips = new Image[ChainHaul.MaxSlips];
        private readonly Image[] _links = new Image[Links];
        private RectTransform _chest;
        private Image _glow;
        private Image _body;
        private Image _bands;
        private Image _lock;
        private Image _surface;
        private ArcGraphic _tugRing;
        private readonly Image[] _bubbles = new Image[Bubbles];
        private Image _hand;
        private TimeBar _time;
        private RingBursts _bursts;

        private ChainHaul _haul;
        private Vector2 _top;
        private Vector2 _bottom;
        private Vector2 _dialAt;
        private float _shown;
        private int _slipsSeen;
        private int _tugsSeen;
        private float _jolt = -1f;
        private float _slipPop = -1f;
        private float _ended = -1f;
        private bool _won;
        private bool _everHeld;
        private float _nextClick;

        protected override MinigameId Id => MinigameId.ChainHaul;

        public override bool HoldRing => true;

        /// <summary>The winch's ratchet climbs with the chain's tension.</summary>
        public override bool SoundCues => true;

        public override bool Listening => _haul != null && !_haul.IsDone;

        public override Vector2 JudgeAnchor => new Vector2(0f, _dialAt.y - 330f);

        protected override float RetireSeconds => 0.5f;

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (verdict.Landed) return verdict.Judgement == StrikeJudgement.Perfect ? "CLEAN HAUL" : "ONE SLIP";
            return verdict.Judgement == StrikeJudgement.Whiff ? "THE CHAIN SNAPPED" : _everHeld ? "TOO SLOW" : "HOLD TO HAUL";
        }

        protected override void OnBuild()
        {
            _surface = Draw.Image(Back, "Surface", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(420f, 40f));
            for (int i = 0; i < Links; i++)
            {
                // Every other link is seen edge on, as a chain hangs.
                bool flat = (i & 1) == 0;
                _links[i] = flat
                    ? Draw.Image(Back, "Link" + i, ChallengeSprites.Link, Color.white, Vector2.zero, new Vector2(30f, 46f))
                    : Draw.Sliced(Back, "Link" + i, Color.white, Vector2.zero, new Vector2(10f, 40f));
            }

            _dial = Draw.Group(Back, "Dial");
            _track = Draw.Arc(_dial, "Track", DialRadius, 20f, Color.white);
            // The zones run round the outside of the dial, so the tension inside never hides them.
            _biteBand = Draw.Arc(_dial, "Bite", DialRadius + ZoneOffset, 13f, Color.white);
            _biteBand.Halo = ChallengeTheme.HaloPad;
            _redBand = Draw.Arc(_dial, "Red", DialRadius + ZoneOffset, 13f, Color.white);
            _redBand.Halo = ChallengeTheme.HaloPad;
            _fill = Draw.Arc(_dial, "Fill", DialRadius, 14f, Color.white);
            _ghost = Draw.Arc(_dial, "Ghost", DialRadius, ChallengeTheme.Stroke, Color.white);
            _ghost.Halo = 4f;
            _needle = Draw.Image(_dial, "Needle", ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(50f, 50f));
            Span(_track, 0f, 1f);
            Span(_biteBand, (float)ChainHaul.BiteTension, RedFrom);
            Span(_redBand, RedFrom, 1f);
            for (int i = 0; i < _slips.Length; i++)
            {
                _slips[i] = Draw.Image(_dial, "Slip" + i, ChallengeSprites.Link, Color.white, new Vector2((i - 0.5f) * 44f, 34f), new Vector2(30f, 46f));
                _slips[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
            }

            _tugRing = Draw.Arc(Cues, "Tug", 200f, ChallengeTheme.Stroke, Color.white);
            _tugRing.Halo = ChallengeTheme.HaloPad;
            for (int i = 0; i < Bubbles; i++)
            {
                _bubbles[i] = Draw.Image(Cues, "Bubble" + i, ChallengeSprites.Bubble, Color.white, Vector2.zero, new Vector2(34f, 34f));
            }

            _chest = Draw.Group(Cues, "Chest");
            _glow = Draw.Image(_chest, "Glow", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(ChestSize * 2.2f, ChestSize * 2.2f));
            _body = Draw.Image(_chest, "Body", ChallengeSprites.Chest, Color.white, Vector2.zero, new Vector2(ChestSize, ChestSize));
            _bands = Draw.Image(_chest, "Bands", ChallengeSprites.ChestBands, Iron, Vector2.zero, new Vector2(ChestSize, ChestSize));
            _lock = Draw.Image(_chest, "Lock", ChallengeSprites.Dot, Color.white, new Vector2(0f, -ChestSize * 0.05f), new Vector2(22f, 22f));
            _hand = Draw.Image(Cues, "Hand", ChallengeSprites.Icon(InputKind.Hold), Color.white, new Vector2(330f, -400f), new Vector2(90f, 90f));
            _time = new TimeBar(Cues, "Time", new Vector2(0f, 562f), 620f, 18f);
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        /// <summary>Lays an arc of the dial over a stretch of tension.</summary>
        private static void Span(ArcGraphic arc, float from, float to)
        {
            arc.StartAngle = DialStart + DialSweep * from;
            arc.Sweep = DialSweep * Mathf.Max(0f, to - from);
        }

        /// <summary>Where a tension sits on the dial's ring.</summary>
        private static Vector2 OnDial(float tension)
        {
            float a = (DialStart + DialSweep * Mathf.Clamp01(tension)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * DialRadius;
        }

        protected override void OnBind()
        {
            _haul = (ChainHaul)Challenge;
            var room = Room;
            Place();
            _shown = (float)_haul.Progress;
            _slipsSeen = _haul.Slips;
            _tugsSeen = _haul.TugsPassed;
            _jolt = -1f;
            _slipPop = -1f;
            _ended = -1f;
            _won = false;
            _everHeld = false;
            _nextClick = 0.04f;
            _bursts.Clear();

            _track.color = ChallengeTheme.Obsidian;
            _biteBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 1f : 0.85f);
            _redBand.color = ChallengeTheme.Fade(Theme.Danger, 0.85f);
            _bands.color = Iron;
            _lock.color = Theme.Gold;
            // The room has water of its own; with no room a pale line stands for the surface.
            Draw.Show(_surface, room == null);
            _surface.color = ChallengeTheme.Fade(Deep, 0.55f);
            for (int i = 0; i < _slips.Length; i++) _slips[i].color = Theme.Ivory;
            for (int i = 0; i < Bubbles; i++) Draw.Show(_bubbles[i], false);
            Draw.Show(_tugRing, false);
            Draw.Show(_ghost, false);
            _time.Set(1f, Theme.Ivory);
            Pose(0f);
        }

        /// <summary>Keeps the dial on the room's winch and the chest's start on its water: the camera may still be settling, or shaking, during the haul.</summary>
        private void Place()
        {
            var room = Room;
            _dialAt = RoomPoint(room != null ? room.Anchor("Winch") : null, new Vector2(0f, 330f));
            _bottom = RoomPoint(room != null ? room.Anchor("Water") : null, new Vector2(0f, -430f));
            _top = new Vector2(_dialAt.x, _dialAt.y - DialRadius - ChestSize * 0.5f);
            _dial.anchoredPosition = _dialAt;
            _surface.rectTransform.anchoredPosition = _bottom + new Vector2(0f, ChestSize * 0.2f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_haul == null || Challenge == null) return;
            Place();
            if (_haul.IsHolding) _everHeld = true;
            if (_haul.TugsPassed != _tugsSeen)
            {
                _tugsSeen = _haul.TugsPassed;
                _jolt = 0f;
                _bursts.Fire(ChestAt(), 70f, 190f, Theme.Amber, 0.3f, 8f);
                S.Feedback.Play(Sfx.Slam, 0.4f, 1.3f);
            }

            if (_haul.Slips != _slipsSeen) Slipped();

            // The winch's pawl ratchets over as the chest comes up, higher as the chain tightens
            // (the dial's needle is its twin).
            if (!_haul.IsDone && _haul.Progress >= _nextClick)
            {
                _nextClick = (float)_haul.Progress + 0.04f;
                S.Feedback.Play(Sfx.Ratchet, CueLevels.Ratchet, Mathf.Lerp(CueLevels.RatchetSlackPitch, CueLevels.RatchetTautPitch, (float)_haul.Tension));
                Pulse();
            }

            if (_ended >= 0f) _ended += dt;
            Pose(dt);
            float left = 1f - (float)(_haul.Elapsed / _haul.Duration);
            _time.Set(left, left < 0.25f ? Theme.Amber : Theme.Ivory);
        }

        private void Slipped()
        {
            _slipsSeen = _haul.Slips;
            _slipPop = 0f;
            _nextClick = (float)_haul.Progress + 0.04f;
            int link = Mathf.Clamp(_slipsSeen - 1, 0, _slips.Length - 1);
            _slips[link].color = Theme.Danger;
            _bursts.Fire(_dialAt + OnDial(1f), 24f, 130f, Theme.Danger, 0.35f, 10f);
            S.Feedback.Play(Sfx.Shatter, 0.6f, 1.2f);
            S.Overlay.Flash(Theme.Danger, 0.3f, 0.25f);
            if (!Sense.ReducedMotion && Context.Camera != null) Context.Camera.Shake(0.16f);
        }

        private Vector2 ChestAt() => Vector2.Lerp(_bottom, _top, _shown);

        private void Pose(float dt)
        {
            float tension = (float)_haul.Tension;
            bool holding = _haul.IsHolding && !_haul.IsDone;
            bool biting = holding && tension >= ChainHaul.BiteTension;
            float strain = Mathf.Clamp01((tension - 0.5f) / 0.5f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 14f);
            bool snapped = _ended >= 0f && !_won && _haul.Slips >= ChainHaul.MaxSlips;

            // A slip drops the chest back at once in the rules; on screen it falls there.
            _shown = Mathf.MoveTowards(_shown, (float)_haul.Progress, dt * 0.9f);
            var at = ChestAt();
            if (_jolt >= 0f)
            {
                _jolt += dt;
                float k = Mathf.Clamp01(_jolt / 0.3f);
                at += new Vector2(0f, -26f * (1f - k) * Mathf.Cos(k * 9f));
                if (k >= 1f) _jolt = -1f;
            }

            if (snapped) at = Vector2.Lerp(at, _bottom + new Vector2(0f, -80f), Mathf.Clamp01(_ended * _ended * 9f));
            float rise = Mathf.Clamp01(_shown / 0.12f);
            float scale = _won ? 1f + 0.22f * Mathf.Sin(Mathf.Clamp01(_ended / 0.3f) * Mathf.PI) : 1f;
            _chest.anchoredPosition = at;
            _chest.localScale = new Vector3(scale, scale, 1f);
            _chest.localEulerAngles = new Vector3(0f, 0f, Sense.ReducedMotion ? 0f : Mathf.Sin(Age * 2.3f) * 3f * (1f - strain));
            _body.color = Color.Lerp(Deep, Wood, rise);
            Draw.Alpha(_glow, _won ? Theme.Gold : Theme.GoldPale, _won ? 0.5f : biting ? 0.2f + 0.12f * pulse : 0f);

            // The chain: from the chest up to the winch, swaying while slack, shivering under strain.
            float chainTop = _dialAt.y - 8f;
            var link = snapped ? Theme.Danger : Color.Lerp(Steel, tension >= RedFrom ? Theme.Danger : Theme.GoldPale, strain * (tension >= RedFrom ? 0.5f + 0.5f * pulse : 0.7f));
            float fade = snapped ? 1f - Mathf.Clamp01(_ended / 0.3f) : 1f;
            for (int i = 0; i < Links; i++)
            {
                float y = at.y + ChestSize * 0.36f + i * LinkGap;
                bool on = y < chainTop && fade > 0f;
                Draw.Show(_links[i], on);
                if (!on) continue;
                float sway = Sense.ReducedMotion ? 0f : Mathf.Sin(Age * 2.3f + i * 0.45f) * 5f * (1f - strain) * Mathf.Clamp01(i / 3f);
                float shiver = Sense.ReducedMotion ? 0f : Mathf.Sin(Age * 61f + i * 2.1f) * 3.5f * strain * strain;
                _links[i].rectTransform.anchoredPosition = new Vector2(at.x + sway + shiver, y);
                Draw.Alpha(_links[i], link, fade);
            }

            // The dial.
            Span(_fill, 0f, tension);
            _fill.color = tension >= RedFrom ? Color.Lerp(Theme.Danger, Theme.Ivory, 0.35f * pulse) : tension >= ChainHaul.BiteTension ? Theme.Gold : Theme.Ivory;
            _needle.rectTransform.anchoredPosition = OnDial(tension);
            float needle = 1f + (biting ? 0.15f : 0f);
            if (_slipPop >= 0f)
            {
                _slipPop += dt;
                needle += 0.8f * Mathf.Sin(Mathf.Clamp01(_slipPop / 0.3f) * Mathf.PI);
                if (_slipPop > 0.3f) _slipPop = -1f;
            }

            _needle.rectTransform.localScale = new Vector3(needle, needle, 1f);
            _needle.color = tension >= RedFrom ? Theme.Danger : biting ? Theme.Gold : Theme.Ivory;
            for (int i = 0; i < _slips.Length; i++)
            {
                float s = i == _slipsSeen - 1 && _slipPop >= 0f ? 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(_slipPop / 0.3f) * Mathf.PI) : 1f;
                _slips[i].rectTransform.localScale = new Vector3(s, s, 1f);
            }

            PoseTug(at, tension);

            // The hold icon asks for the finger until it has been down once.
            Draw.Show(_hand, !_everHeld && !_haul.IsDone);
            if (!_everHeld) Draw.Alpha(_hand, Theme.Ivory, 0.45f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Age * 6f)));
        }

        /// <summary>The count-in for a tug: a ring closing on the chest, bubbles, and the jump marked on the dial.</summary>
        private void PoseTug(Vector2 chest, float tension)
        {
            double now = _haul.Elapsed;
            double? tug = null;
            if (!_haul.IsDone) tug = _haul.TugWarnedAt(now);
            Draw.Show(_tugRing, tug.HasValue);
            Draw.Show(_ghost, tug.HasValue);
            if (!tug.HasValue)
            {
                for (int i = 0; i < Bubbles; i++) Draw.Show(_bubbles[i], false);
                return;
            }

            float k = 1f - Mathf.Clamp01((float)((tug.Value - now) / _haul.TugLead));
            // Held as it is, would the tug take the needle past the limit?
            bool slips = tension + ChainHaul.TugJolt >= 1f;
            var c = slips ? Theme.Danger : Theme.Amber;
            _tugRing.rectTransform.anchoredPosition = chest;
            _tugRing.Radius = Mathf.Lerp(250f, ChestSize * 0.56f, k);
            _tugRing.color = ChallengeTheme.Fade(c, 0.35f + 0.65f * k);
            Span(_ghost, tension, Mathf.Min(1f, tension + (float)ChainHaul.TugJolt));
            _ghost.Radius = DialRadius - 18f;
            _ghost.color = ChallengeTheme.Fade(c, 0.6f + 0.4f * Mathf.Sin(Age * 16f));

            for (int i = 0; i < Bubbles; i++)
            {
                // Each bubble loops up from under the chest on its own beat.
                float phase = Mathf.Repeat(Age * 1.7f + i * 0.37f, 1f);
                float x = (i - (Bubbles - 1) * 0.5f) * 34f + Mathf.Sin(Age * 5f + i) * 8f;
                var b = _bubbles[i];
                Draw.Show(b, true);
                b.rectTransform.anchoredPosition = chest + new Vector2(x, -ChestSize * 0.75f + 170f * phase);
                float size = 0.6f + 0.5f * ((i * 7) % 5) / 4f;
                b.rectTransform.localScale = new Vector3(size, size, 1f);
                Draw.Alpha(b, Theme.Ivory, Mathf.Clamp01(k * 3f) * Mathf.Sin(phase * Mathf.PI) * 0.85f);
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_haul == null || _haul.IsDone) return;
            if (e.Action.Kind == ActionKind.Press && !_haul.IsHolding) S.Feedback.Play(Sfx.Click, 0.35f, 0.8f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            _ended = 0f;
            _won = verdict.Landed;
            var at = ChestAt();
            if (verdict.Landed)
            {
                bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
                _bursts.Fire(at, 80f, perfect ? 420f : 320f, perfect ? Theme.Gold : Theme.Ivory, 0.45f, 14f);
                _bursts.Fire(at, 40f, 200f, Theme.GoldPale, 0.3f, 7f);
                S.Feedback.Play(Sfx.Coin, 0.6f);
            }
            else
            {
                _bursts.Fire(at, 60f, 260f, Theme.Danger, 0.4f, 11f);
            }
        }

        protected override void OnUnbind()
        {
            _haul = null;
            _bursts.Clear();
        }
    }
}
