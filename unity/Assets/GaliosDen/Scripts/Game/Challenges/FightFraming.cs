using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The fight framing nudge. At the follow camera a small enemy stands right
    /// behind the hero's shoulders and disappears; while a fight challenge plays
    /// the hero steps a little to the left and the enemy a little to the right,
    /// so the enemy shows beside the hero. With the raised fight camera
    /// (<c>CameraRig.Fight</c>) the steps keep the enemy's head and body clear
    /// of the hero's whole figure at 1080x1920 (FightFramingTests). The camera follows the hero, so the
    /// hero keeps their place on screen and only the enemy comes out from behind.
    /// Only the movers' x is touched (the walks and <c>Place</c> own z and reset
    /// x to 0); after the last challenge of a beat both ease back to the line.
    /// </summary>
    internal sealed class FightFraming
    {
        /// <summary>How far the hero steps left, in metres.</summary>
        public const float HeroStep = 0.5f;

        /// <summary>How far the enemy steps right, in metres.</summary>
        public const float EnemyStep = 0.7f;

        /// <summary>Seconds to step out or back.</summary>
        public const float EaseSeconds = 0.35f;

        /// <summary>Seconds the framing waits after a challenge before stepping back, so back-to-back challenges do not bob.</summary>
        public const float HoldSeconds = 0.9f;

        private Transform _hero;
        private Transform _enemy;
        private float _heroBase;
        private float _enemyBase;
        private float _amount;
        private float _target;
        private float _hold = -1f;

        /// <summary>0 on the line, 1 fully stepped apart.</summary>
        public float Amount => _amount;

        public void Engage(Transform hero, Transform enemy)
        {
            if (hero != _hero || enemy != _enemy)
            {
                // New actors (the next enemy walked in): put the old ones back first.
                Apply(0f);
                _hero = hero;
                _enemy = enemy;
                _heroBase = hero != null ? hero.position.x : 0f;
                _enemyBase = enemy != null ? enemy.position.x : 0f;
                if (_amount > 0f) Apply(_amount);
            }

            _target = 1f;
            _hold = -1f;
        }

        /// <summary>Steps back to the line after <paramref name="afterSeconds"/>, unless another challenge engages first.</summary>
        public void Release(float afterSeconds)
        {
            if (_target <= 0f) return;
            if (afterSeconds <= 0f)
            {
                _target = 0f;
                _hold = -1f;
                return;
            }

            if (_hold < 0f) _hold = afterSeconds;
        }

        /// <summary>Puts both actors back on the line at once.</summary>
        public void Reset()
        {
            _amount = 0f;
            _target = 0f;
            _hold = -1f;
            Apply(0f);
            _hero = null;
            _enemy = null;
        }

        public void Tick(float dt)
        {
            if (_hold >= 0f)
            {
                _hold -= dt;
                if (_hold < 0f) _target = 0f;
            }

            if (_hero == null && _enemy == null) return;
            if (Mathf.Approximately(_amount, _target) && _amount <= 0f) return;
            _amount = Mathf.MoveTowards(_amount, _target, dt / EaseSeconds);
            Apply(_amount);
            if (_amount <= 0f && _target <= 0f)
            {
                _hero = null;
                _enemy = null;
            }
        }

        private void Apply(float amount)
        {
            float k = amount * amount * (3f - 2f * amount);
            SetX(_hero, _heroBase - HeroStep * k);
            SetX(_enemy, _enemyBase + EnemyStep * k);
        }

        private static void SetX(Transform t, float x)
        {
            if (t == null) return;
            var p = t.position;
            if (Mathf.Approximately(p.x, x)) return;
            p.x = x;
            t.position = p;
        }
    }
}
