using GaliosDen.Game.Challenges;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The pointer as the interface gets it. A Topsy-Turvy heir's picture is
    /// shown upside down, so while it is, every mouse and touch position is
    /// turned back before the event system sees it: buttons, scroll views and
    /// drags answer the finger where the player sees them. With the picture
    /// the right way up it passes everything through. The keyboard is not
    /// touched.
    /// </summary>
    public sealed class SenseInput : BaseInput
    {
        public override Vector2 mousePosition => ScreenTurn.Point(base.mousePosition);

        /// <summary>A list that is shown upside down runs the other way under the wheel.</summary>
        public override Vector2 mouseScrollDelta => ScreenTurn.On ? -base.mouseScrollDelta : base.mouseScrollDelta;

        public override Touch GetTouch(int index)
        {
            var touch = base.GetTouch(index);
            if (!ScreenTurn.On) return touch;
            touch.position = ScreenTurn.Point(touch.position);
            touch.rawPosition = ScreenTurn.Point(touch.rawPosition);
            touch.deltaPosition = -touch.deltaPosition;
            return touch;
        }

        /// <summary>
        /// Puts this between the devices and the scene's event system, once. It
        /// leaves another override alone. Returns the input in use, or null
        /// when the scene has no event system yet.
        /// </summary>
        public static SenseInput Install()
        {
            var events = EventSystem.current;
            if (events == null) return null;
            var module = events.GetComponent<BaseInputModule>();
            if (module == null) return null;
            var input = events.GetComponent<SenseInput>();
            if (input == null) input = events.gameObject.AddComponent<SenseInput>();
            if (module.inputOverride == null) module.inputOverride = input;
            return input;
        }
    }
}
