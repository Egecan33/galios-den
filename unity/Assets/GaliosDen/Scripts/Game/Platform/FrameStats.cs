using System;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>Rolling frame-time window: average FPS and 95th percentile frame time.</summary>
    public sealed class FrameStats : MonoBehaviour
    {
        private const int Window = 300;
        private readonly float[] _samples = new float[Window];
        private readonly float[] _sorted = new float[Window];
        private int _count;
        private int _next;
        private float _recompute;

        public float P95Milliseconds { get; private set; }

        public float AverageFps { get; private set; }

        private void Update()
        {
            _samples[_next] = Time.unscaledDeltaTime;
            _next = (_next + 1) % Window;
            _count = Mathf.Min(_count + 1, Window);

            _recompute -= Time.unscaledDeltaTime;
            if (_recompute > 0 || _count < 30) return;
            _recompute = 1f;

            Array.Copy(_samples, _sorted, _count);
            Array.Sort(_sorted, 0, _count);
            P95Milliseconds = _sorted[Mathf.Min(_count - 1, (int)(_count * 0.95f))] * 1000f;
            float sum = 0;
            for (int i = 0; i < _count; i++) sum += _sorted[i];
            AverageFps = sum > 0 ? _count / sum : 0;
        }
    }
}
