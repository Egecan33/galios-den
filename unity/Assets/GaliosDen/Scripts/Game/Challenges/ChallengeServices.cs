using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>The parts every challenge view shares, owned by the presenter.</summary>
    public sealed class ChallengeServices
    {
        /// <summary>Where the cues float when there is no enemy to anchor them: over the middle of the den.</summary>
        public static readonly Vector2 DefaultEnemyStage = new Vector2(0f, 260f);

        public ChallengeStage Stage;
        public UiKit Ui;
        public JudgementPopups Popups;
        public TouchFeedback Touch;
        public ScreenOverlay Overlay;
        public VerbPill Pill;
        public ChallengeFeedback Feedback;

        /// <summary>"Sound is off" when a game that speaks by sound starts muted.</summary>
        public SoundNotice SoundNotice;

        /// <summary>The enemy's focus on the stage this frame (or <see cref="DefaultEnemyStage"/>).</summary>
        public Vector2 EnemyStage = DefaultEnemyStage;

        /// <summary>True when <see cref="EnemyStage"/> comes from a real anchor.</summary>
        public bool EnemyAnchored;

        /// <summary>The hero's chest on the stage this frame, or a point low in the middle.</summary>
        public Vector2 HeroStage = new Vector2(0f, -420f);
    }
}
