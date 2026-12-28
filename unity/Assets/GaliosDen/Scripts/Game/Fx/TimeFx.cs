using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// Owns Time.timeScale. Pause, slow motion and hitstop are separate layers
    /// multiplied together, so a hitstop ending never un-pauses the game.
    /// A lesson card holds the clock through its own layer, so closing one
    /// never un-pauses a fight under the pause sheet, or the other way round.
    /// </summary>
    public sealed class TimeFx : MonoBehaviour
    {
        private float _hitstopUntil;
        private float _slowUntil;
        private float _slowScale = 1f;

        private int _holds;

        /// <summary>The player's pause: the pause sheet or the satchel's list. The flow alone sets it.</summary>
        public bool Paused { get; set; }

        /// <summary>True while the game stands still, for a pause or for a hold.</summary>
        public bool Stopped => Paused || _holds > 0;

        /// <summary>Stops the clock until <see cref="Release"/>, whatever the pause does meanwhile. Every hold is released once.</summary>
        public void Hold()
        {
            _holds++;
            Apply();
        }

        /// <summary>Lets go of one <see cref="Hold"/>; the clock runs again once none is left and nothing is paused.</summary>
        public void Release()
        {
            _holds = Mathf.Max(0, _holds - 1);
            Apply();
        }

        /// <summary>Global speed for automated runs (the ?speed= URL parameter).</summary>
        public float BaseScale { get; set; } = 1f;

        public bool ReducedMotion { get; set; }

        public void Hitstop(float seconds)
        {
            if (ReducedMotion) seconds *= 0.5f;
            _hitstopUntil = Mathf.Max(_hitstopUntil, Time.unscaledTime + seconds);
        }

        public void SlowMotion(float scale, float seconds)
        {
            if (ReducedMotion) return;
            _slowScale = scale;
            _slowUntil = Mathf.Max(_slowUntil, Time.unscaledTime + seconds);
        }

        public void Clear()
        {
            _hitstopUntil = 0;
            _slowUntil = 0;
            _slowScale = 1;
        }

        private void Update() => Apply();

        private void Apply()
        {
            float scale = BaseScale;
            if (Stopped) scale = 0f;
            else if (Time.unscaledTime < _hitstopUntil) scale = 0f;
            else if (Time.unscaledTime < _slowUntil) scale *= _slowScale;
            Time.timeScale = scale;
        }
    }
}
