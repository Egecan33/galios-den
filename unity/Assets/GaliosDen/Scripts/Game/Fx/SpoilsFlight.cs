using System;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// What a felled boss leaves behind goes to the heir: sparks of light rise from the remains, hang for a
    /// moment and fly into the heir one after another. One particle system draws them all; the flight is
    /// worked out here, into arrays made once.
    /// </summary>
    public sealed class SpoilsFlight : MonoBehaviour
    {
        private const int Most = 32;

        /// <summary>Seconds a spark rises, and seconds it then needs to the heir.</summary>
        public const float RiseSeconds = 0.45f;
        public const float FlySeconds = 0.42f;

        /// <summary>Seconds between one spark's leaving and the next one's.</summary>
        private const float Spacing = 0.035f;

        private readonly ParticleSystem.Particle[] _shown = new ParticleSystem.Particle[Most];
        private readonly Vector3[] _from = new Vector3[Most];
        private readonly Vector3[] _top = new Vector3[Most];
        private readonly float[] _clock = new float[Most];
        private ParticleSystem _system;
        private Transform _to;
        private Color _color;
        private int _count;
        private int _arrived;
        private Action<int> _onArrive;

        /// <summary>Sparks still on their way.</summary>
        public int Flying => _count - _arrived;

        /// <summary>How long a flight of <paramref name="count"/> sparks takes, first to last.</summary>
        public static float SecondsFor(int count) => RiseSeconds + FlySeconds + Spacing * Mathf.Clamp(count, 1, Most);

        internal static SpoilsFlight Create(ParticleSystem system)
        {
            var flight = system.gameObject.AddComponent<SpoilsFlight>();
            flight._system = system;
            system.gameObject.SetActive(false);
            return flight;
        }

        /// <summary>
        /// Sends <paramref name="count"/> sparks from round <paramref name="at"/> to a metre above
        /// <paramref name="to"/>. <paramref name="onArrive"/> hears each arrival with its number, from 1.
        /// </summary>
        public void Send(Vector3 at, Transform to, Color color, int count, Action<int> onArrive)
        {
            _to = to;
            _color = color;
            _count = Mathf.Clamp(count, 1, Most);
            _arrived = 0;
            _onArrive = onArrive;
            for (int i = 0; i < _count; i++)
            {
                float a = i * 2.4f;
                float r = 0.25f + 0.65f * ((i * 7) % 10) / 10f;
                _from[i] = new Vector3(at.x + Mathf.Cos(a) * r, 0.15f, at.z + Mathf.Sin(a) * r * 0.6f);
                _top[i] = _from[i] + new Vector3(Mathf.Cos(a) * 0.25f, 1.3f + 0.7f * ((i * 3) % 10) / 10f, 0f);
                _clock[i] = -Spacing * i;
            }

            gameObject.SetActive(true);
            Place(0f);
        }

        private void Update() => Place(Time.deltaTime);

        private void Place(float dt)
        {
            if (_to == null)
            {
                gameObject.SetActive(false);
                return;
            }

            var goal = _to.position + Vector3.up * 1.05f;
            int shown = 0;
            for (int i = 0; i < _count; i++)
            {
                if (float.IsPositiveInfinity(_clock[i])) continue;
                _clock[i] += dt;
                float t = _clock[i];
                if (t < 0f) continue;
                if (t >= RiseSeconds + FlySeconds)
                {
                    _clock[i] = float.PositiveInfinity;
                    _arrived++;
                    _onArrive?.Invoke(_arrived);
                    continue;
                }

                Vector3 at, speed;
                float rise = Mathf.Clamp01(t / RiseSeconds);
                float eased = 1f - (1f - rise) * (1f - rise);
                if (t < RiseSeconds)
                {
                    at = Vector3.Lerp(_from[i], _top[i], eased);
                    speed = (_top[i] - _from[i]) * (2f * (1f - rise) / RiseSeconds);
                }
                else
                {
                    // Slow to leave, fast to arrive.
                    float f = (t - RiseSeconds) / FlySeconds;
                    at = Vector3.Lerp(_top[i], goal, f * f);
                    speed = (goal - _top[i]) * (2f * f / FlySeconds);
                }

                var p = _shown[shown];
                p.position = at;
                p.velocity = speed;
                p.startColor = _color;
                p.startSize = 0.13f * Mathf.Min(1f, 0.3f + eased);
                p.startLifetime = 1f;
                p.remainingLifetime = 1f;
                _shown[shown++] = p;
            }

            _system.SetParticles(_shown, shown);
            if (_arrived >= _count) gameObject.SetActive(false);
        }
    }
}
