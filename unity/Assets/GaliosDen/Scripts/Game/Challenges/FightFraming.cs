using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The fight framing nudge. At the follow camera a small enemy stands right
    /// behind the hero's shoulders and disappears; from the moment the two have
    /// met until the last challenge of the fight the hero steps a little to the left and the enemy a little to the right,
    /// so the enemy shows beside the hero. The steps are taken as the walk-in begins, so the enemy reads from its
    /// first step (WalkInFramingTests). With the raised fight camera
    /// (<c>CameraRig.Fight</c>) the steps keep the enemy's head and body clear
    /// of the hero's whole figure at 1080x1920 (FightFramingTests). The camera follows the hero, so the
    /// hero keeps their place on screen and only the enemy comes out from behind.
    /// Stepped apart, the two also turn toward each other: the hero glances a
    /// little to the right, the enemy turns to face the hero, so neither stares
    /// past the other. Only the movers' x and yaw are touched (the walks and
    /// <c>Place</c> own z and reset x to 0); after the last challenge of a beat
    /// both ease back to the line and to the way they faced.
    /// </summary>
    internal sealed class FightFraming
    {
        /// <summary>How far the hero steps left, in metres.</summary>
        public const float HeroStep = 0.58f;

        /// <summary>How far the enemy steps right, in metres.</summary>
        public const float EnemyStep = 0.76f;

        /// <summary>The least an enemy too wide for a narrow phone steps right.</summary>
        public const float LeastEnemyStep = 0.4f;

        /// <summary>With less room than this the camera stands back a little (<see cref="WideFor"/>).</summary>
        public const float GoodEnemyStep = 0.55f;

        /// <summary>
        /// Metres kept free between a wide enemy and the edge of the screen. A third of it is used up by a big
        /// enemy's breathing and by shoulders fuller than the ovals its width is measured with.
        /// </summary>
        public const float EdgeRoom = 0.16f;

        /// <summary>
        /// The share of the angle between them that the hero's whole figure
        /// turns; the head turns the rest of the way. A glance to the right,
        /// not a full turn, so the hero's weapon arm does not swing across the
        /// enemy. The enemy turns all the way to the hero.
        /// </summary>
        public const float HeroTurn = 0.2f;

        /// <summary>Seconds to step out or back.</summary>
        public const float EaseSeconds = 0.35f;

        /// <summary>Seconds the framing waits after a challenge before stepping back, so back-to-back challenges do not bob.</summary>
        public const float HoldSeconds = 0.9f;

        private Transform _hero;
        private Transform _enemy;
        private float _heroBase;
        private float _enemyBase;
        private float _enemyStep = EnemyStep;
        private Quaternion _heroFacing = Quaternion.identity;
        private Quaternion _enemyFacing = Quaternion.identity;
        private Characters.CharacterRig _heroRig;
        private float _amount;
        private float _target;
        private float _hold = -1f;

        /// <summary>0 on the line, 1 fully stepped apart.</summary>
        public float Amount => _amount;

        /// <summary>It is framing this enemy now.</summary>
        public bool Holds(Transform enemy) => enemy != null && enemy == _enemy;

        /// <summary>On the way out, not there yet.</summary>
        public bool SteppingOut => _target > 0f && _amount < 1f;

        /// <summary>
        /// How far <paramref name="enemy"/> may step right before some of it leaves the screen, with the camera
        /// standing back by <paramref name="wide"/>.
        /// </summary>
        public static float Room(Characters.EnemyView enemy, Fx.CameraRig camera, float wide)
        {
            float reach = Reach(enemy, out float ahead);
            return camera.FightEdge(ahead, wide) - HeroStep - reach - EdgeRoom;
        }

        private static float Reach(Characters.EnemyView enemy, out float ahead)
        {
            // It turns to the hero as it steps, and what was at its side then comes nearer to the camera.
            float turn = Mathf.Atan2(HeroStep + EnemyStep, enemy.Gap) * Mathf.Rad2Deg;
            float reach = enemy.ReachRight(turn, out float behind);
            ahead = enemy.Gap + behind;
            return reach;
        }

        /// <summary>
        /// How far back the camera has to stand for <paramref name="enemy"/> to step out properly, from
        /// <paramref name="wide"/> up: only the widest figures on the narrowest phones ask for more.
        /// </summary>
        public static float WideFor(Characters.EnemyView enemy, Fx.CameraRig camera, float wide)
        {
            float taken = HeroStep + Reach(enemy, out float ahead) + EdgeRoom;
            while (wide < 1f && camera.FightEdge(ahead, wide) - taken < GoodEnemyStep) wide = Mathf.Min(1f, wide + 0.1f);
            return wide;
        }

        public void Engage(Transform hero, Transform enemy, float enemyStep = EnemyStep)
        {
            if (hero != _hero || enemy != _enemy)
            {
                // New actors (the next enemy walked in): put the old ones back first.
                Apply(0f);
                _enemyStep = enemyStep;
                _hero = hero;
                _enemy = enemy;
                _heroBase = hero != null ? hero.position.x : 0f;
                _enemyBase = enemy != null ? enemy.position.x : 0f;
                _heroFacing = hero != null ? hero.rotation : Quaternion.identity;
                _enemyFacing = enemy != null ? enemy.rotation : Quaternion.identity;
                _heroRig = hero != null ? hero.GetComponentInChildren<Characters.CharacterRig>() : null;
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
            SetX(_enemy, _enemyBase + _enemyStep * k);
            Face(k);
        }

        /// <summary>
        /// Turns both about the upright axis toward the angle the step put
        /// between them. Both turn the same way: the line from one to the other
        /// has swung, and they swing with it.
        /// </summary>
        private void Face(float k)
        {
            float turn = 0f;
            if (k > 0f && _hero != null && _enemy != null)
            {
                float apart = Mathf.Max(1f, Mathf.Abs(_enemy.position.z - _hero.position.z));
                turn = Mathf.Atan2((HeroStep + _enemyStep) * k, apart) * Mathf.Rad2Deg;
            }

            if (_hero != null) _hero.rotation = Quaternion.Euler(0f, turn * HeroTurn, 0f) * _heroFacing;
            if (_heroRig != null) _heroRig.gaze = turn * (1f - HeroTurn);
            if (_enemy != null) _enemy.rotation = Quaternion.Euler(0f, turn, 0f) * _enemyFacing;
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
