using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// Owns Time.timeScale. Pause, slow motion and hitstop are separate layers
    /// multiplied together, so a hitstop ending never un-pauses the game.
    /// </summary>
    public sealed class TimeFx : MonoBehaviour
    {
        private float _hitstopUntil;
        private float _slowUntil;
        private float _slowScale = 1f;

        public bool Paused { get; set; }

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

        private void Update()
        {
            float scale = BaseScale;
            if (Paused) scale = 0f;
            else if (Time.unscaledTime < _hitstopUntil) scale = 0f;
            else if (Time.unscaledTime < _slowUntil) scale *= _slowScale;
            Time.timeScale = scale;
        }
    }
}
