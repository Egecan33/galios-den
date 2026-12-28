using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The director's keys, pad buttons and one tap: a touch, a click anywhere
    /// that is not a button, SPACE or J. Potions and pause have keys too (see
    /// <see cref="Controls"/> for the whole list). Read once per frame.
    /// </summary>
    public sealed class PlayerInput
    {
        public bool Strike { get; private set; }

        public bool Health { get; private set; }

        public bool Rage { get; private set; }

        public bool Pause { get; private set; }

        public bool Confirm { get; private set; }

        /// <summary>ESC or the pad's right face button. ESC is what Android's back button (and its back gesture) sends.</summary>
        public bool Back { get; private set; }

        /// <summary>Q: the class ability.</summary>
        public bool Ability { get; private set; }

        /// <summary>G: the Gatekey or the boss's bargain.</summary>
        public bool Trick { get; private set; }

        /// <summary>I, or the pad's View button: the satchel.</summary>
        public bool Satchel { get; private set; }

        /// <summary>T, or a press of the left stick: the list of what the pact asks.</summary>
        public bool Pact { get; private set; }

        public void Poll()
        {
            Controls.Poll();
            Strike = Controls.Down(Act.Strike) || PointerTap();
            Health = Controls.Down(Act.Health);
            Rage = Controls.Down(Act.Rage);
            Ability = Controls.Down(Act.Ability);
            Trick = Controls.Down(Act.Trick);
            Satchel = Controls.Down(Act.Satchel);
            Pact = Controls.Down(Act.Pact);
            Back = Controls.Down(Act.Back);
            Pause = Controls.Down(Act.Pause) || (Back && Controls.Last != ControlDevice.Pad);
            Confirm = Controls.Down(Act.Confirm) && !MenuFocus.TookPress;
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
