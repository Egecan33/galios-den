using GaliosDen.Core.Combat.Patterns;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// The fallback for a challenge with no view of its own: the time it has
    /// left as a closing arc around a tap icon. Enough to play and test it.
    /// </summary>
    public sealed class GenericChallengeView : ChallengeView
    {
        private ArcGraphic _track;
        private ArcGraphic _timer;
        private Image _icon;

        public override ChallengeTurn Turn => ChallengeTurn.Defense;

        protected override void OnBuild()
        {
            _track = Draw.Arc(Back, "Track", 110f, 10f, ChallengeTheme.ObsidianSoft);
            _timer = Draw.Arc(Cues, "Timer", 110f, 8f, Color.white);
            _icon = Draw.Image(Cues, "Icon", ChallengeSprites.Icon(InputKind.Tap), Color.white, Vector2.zero, new Vector2(96f, 96f));
        }

        protected override void OnBind()
        {
            _timer.color = Theme.Ivory;
            _icon.color = Theme.Ivory;
        }

        protected override void OnTick(float dt)
        {
            if (Challenge == null) return;
            var at = S.EnemyStage;
            _track.rectTransform.anchoredPosition = at;
            _timer.rectTransform.anchoredPosition = at;
            _icon.rectTransform.anchoredPosition = at;
            double duration = Challenge.Duration;
            float left = duration > 0 ? Mathf.Clamp01(1f - (float)(Challenge.Elapsed / duration)) : 0f;
            _timer.Sweep = 360f * left;
        }
    }
}
