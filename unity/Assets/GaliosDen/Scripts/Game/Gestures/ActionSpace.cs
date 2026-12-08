using GaliosDen.Core.Combat.Patterns;
using UnityEngine;

namespace GaliosDen.Game.Gestures
{
    /// <summary>
    /// The one mapping between a challenge's action space (x and y from -1 to
    /// 1) and the stage: the 1080 x 1920 portrait rectangle every challenge
    /// view draws in, centred in the canvas. Both axes are stretched to the
    /// stage, as the core's contract says, so a point drawn at an action
    /// position is exactly where a finger has to go to hit it.
    /// </summary>
    public static class ActionSpace
    {
        /// <summary>Half the stage's width in canvas units: action x = 1 is the right edge.</summary>
        public const float HalfWidth = 540f;

        /// <summary>Half the stage's height in canvas units: action y = 1 is the top edge.</summary>
        public const float HalfHeight = 960f;

        /// <summary>Where pilots and the keyboard tap and swipe: the lower middle, where a thumb rests.</summary>
        public static readonly Vector2 Thumb = new Vector2(0f, (float)PatternTuning.ThumbY * HalfHeight);

        public static Vector2 ToStage(double x, double y) => new Vector2((float)x * HalfWidth, (float)y * HalfHeight);

        public static Vector2 ToStage(ActionPoint point) => ToStage(point.X, point.Y);

        /// <summary>A stage position in action space, clamped to the stage.</summary>
        public static Vector2 FromStage(Vector2 stage) =>
            new Vector2(Mathf.Clamp(stage.x / HalfWidth, -1f, 1f), Mathf.Clamp(stage.y / HalfHeight, -1f, 1f));

        /// <summary>
        /// A radius in action units drawn as a circle on the stage. Action space
        /// is stretched taller than wide, so a hit area is really an ellipse; the
        /// views draw the narrower (horizontal) radius, and the extra height is
        /// quiet leniency.
        /// </summary>
        public static float Radius(double actionRadius) => (float)actionRadius * HalfWidth;
    }
}
