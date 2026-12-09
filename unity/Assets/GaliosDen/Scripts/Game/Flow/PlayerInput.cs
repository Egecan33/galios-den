using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// One-tap input: a touch, a click anywhere that is not a button, SPACE or J.
    /// Potions and pause have keys too. Read once per frame by the director.
    /// </summary>
    public sealed class PlayerInput
    {
        public bool Strike { get; private set; }

        public bool Health { get; private set; }

        public bool Rage { get; private set; }

        public bool Pause { get; private set; }

        public bool Confirm { get; private set; }

        /// <summary>ESC alone, which is what Android's back button (and its back gesture) sends.</summary>
        public bool Back { get; private set; }

        /// <summary>Q: the class ability.</summary>
        public bool Ability { get; private set; }

        /// <summary>G: the Gatekey or the boss's bargain.</summary>
        public bool Trick { get; private set; }

        public void Poll()
        {
            Strike = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J) || PointerTap();
            Health = Input.GetKeyDown(KeyCode.H);
            Rage = Input.GetKeyDown(KeyCode.R);
            Ability = Input.GetKeyDown(KeyCode.Q);
            Trick = Input.GetKeyDown(KeyCode.G);
            Back = Input.GetKeyDown(KeyCode.Escape);
            Pause = Back || Input.GetKeyDown(KeyCode.P);
            Confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        }

        private static bool PointerTap()
        {
            var events = EventSystem.current;
            if (Input.touchCount > 0)
            {
                // Touches also raise simulated mouse events; count each finger once.
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Began) continue;
                    if (events != null && events.IsPointerOverGameObject(touch.fingerId)) continue;
                    return true;
                }

                return false;
            }

            if (!Input.GetMouseButtonDown(0)) return false;
            return events == null || !events.IsPointerOverGameObject();
        }
    }
}
