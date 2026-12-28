using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What a scene asks of the heir, laid over the heir's own idle (breath,
    /// weight, blink) and taken off again with <see cref="Release"/>: a look,
    /// a bowed head, a hand held out, a turn of the shoulders. Everything
    /// eases, so a change made on a cut is there and one made inside a shot
    /// has weight.
    /// </summary>
    public sealed class HeirActing : RigActions
    {
        /// <summary>Per second: how fast the body follows what is asked of it.</summary>
        private const float Rate = 5f;

        private readonly CharacterRig _rig;
        private readonly RigActions _own;
        private readonly HeroActions _hero;
        private readonly GameObject _asleep;
        private readonly float _lookAround;
        private Vector2 _look;
        private float _bow;
        private float _reach;
        private float _turn;

        public HeirActing(CharacterRig rig)
        {
            _rig = rig;
            _own = rig.actions;
            _lookAround = rig.lookAround;
            rig.actions = this;
            // In a scene the heir looks at somebody, not about.
            rig.lookAround = _lookAround * 0.15f;
            _hero = _own as HeroActions;
            if (_hero != null) _hero.Calm = true;
            // The drowsy one is awake for this.
            var asleep = Find(rig.transform, "Zzz");
            if (asleep == null || !asleep.gameObject.activeSelf) return;
            _asleep = asleep.gameObject;
            _asleep.SetActive(false);
        }

        /// <summary>Where the heir looks, in degrees: x up, y to the right.</summary>
        public Vector2 Look { get; set; }

        /// <summary>0 upright, 1 the head bowed low.</summary>
        public float Bow { get; set; }

        /// <summary>The free hand held out, 0 to 1.</summary>
        public float Reach { get; set; }

        /// <summary>The shoulders turned, in degrees to the right.</summary>
        public float Turn { get; set; }

        /// <summary>The eyes lowered, 0 open to 1 closed.</summary>
        public float Lids
        {
            get => _rig.eyelids;
            set => _rig.eyelids = value;
        }

        /// <summary>Everything asked is there at once: the picture opens on it.</summary>
        public void Settle()
        {
            _look = Look;
            _bow = Bow;
            _reach = Reach;
            _turn = Turn;
        }

        /// <summary>At ease: nothing asked.</summary>
        public void Rest()
        {
            Look = default;
            Bow = Reach = Turn = Lids = 0f;
            Settle();
        }

        public void Release()
        {
            if (_hero != null) _hero.Calm = false;
            if (_asleep != null) _asleep.SetActive(true);
            if (_rig == null) return;
            _rig.lookAround = _lookAround;
            _rig.eyelids = 0f;
            _rig.walk = 0f;
            if (_rig.actions == this) _rig.actions = _own;
        }

        private static Transform Find(Transform from, string name)
        {
            for (int i = 0; i < from.childCount; i++)
            {
                var child = from.GetChild(i);
                if (child.name == name) return child;
                var deeper = Find(child, name);
                if (deeper != null) return deeper;
            }

            return null;
        }

        public override void Tick(CharacterRig rig, float dt)
        {
            if (_own != null) _own.Tick(rig, dt);
            else rig.act = default;
            float k = 1f - Mathf.Exp(-dt * Rate);
            _look = Vector2.Lerp(_look, Look, k);
            _bow = Mathf.Lerp(_bow, Bow, k);
            _reach = Mathf.Lerp(_reach, Reach, k);
            _turn = Mathf.Lerp(_turn, Turn, k);
            rig.act.HeadEuler += new Vector3(-_look.x + 26f * _bow, _look.y, 0f);
            rig.act.BodyEuler += new Vector3(9f * _bow, 0f, 0f);
            rig.act.RootYaw += _turn;
            if (_reach <= 0.001f) return;
            rig.act.Off = Vector3.Lerp(rig.act.Off, new Vector3(-58f, 0f, -16f), _reach);
            rig.act.OffWeight = Mathf.Max(rig.act.OffWeight, _reach);
        }
    }
}
