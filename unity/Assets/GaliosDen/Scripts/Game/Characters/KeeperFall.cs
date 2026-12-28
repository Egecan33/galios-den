using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The First Keeper going still, for the scene of his fall: his lantern
    /// gutters and goes out, the arm that held it sinks, then the whole statue
    /// settles forward with its head bowed. In a fight he shatters; this is
    /// the same end told slowly. Driven from outside with one number each, so
    /// a scene can jump to any moment of it.
    /// </summary>
    public sealed class KeeperFall : RigActions
    {
        private static readonly Color Gone = new Color(0.045f, 0.035f, 0.075f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly CharacterRig _rig;
        private readonly Transform _flame;
        private readonly EnemyLife _life;
        private readonly Renderer[] _lantern;
        private readonly Vector3 _lampArm;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private float _shown = -1f;

        public KeeperFall(CharacterRig rig)
        {
            _rig = rig;
            _flame = rig.castOrigin;
            _life = rig.GetComponent<EnemyLife>();
            var lantern = _flame != null ? _flame.parent : null;
            _lantern = lantern != null ? lantern.GetComponents<Renderer>() : new Renderer[0];
            if (lantern != null && _lantern.Length == 0) _lantern = lantern.GetComponentsInChildren<Renderer>(true);
            _lampArm = rig.offArm != null ? rig.offArm.localEulerAngles : Vector3.zero;
            rig.actions = this;
        }

        /// <summary>The lantern's light, 1 burning to 0 out.</summary>
        public float Lantern { get; set; } = 1f;

        /// <summary>How far he has settled, 0 standing to 1 still for good.</summary>
        public float Fall { get; set; }

        /// <summary>Where the lantern's flame is, in the world.</summary>
        public Vector3 LanternPoint => _flame != null ? _flame.position : _rig.transform.position + Vector3.up;

        public override void Tick(CharacterRig rig, float dt)
        {
            float f = Mathf.Clamp01(Fall);
            float sink = f * f * (3f - 2f * f);
            // He is a robe of stone: he sinks into himself and leans, he does not fold.
            rig.act.Root = new Vector3(0, -0.3f * sink, -0.06f * sink);
            rig.act.BodyEuler = new Vector3(-13f * sink, 0, -3.5f * sink);
            rig.act.HeadEuler = new Vector3(-20f * sink, 0, 6f * sink);
            rig.act.Off = Vector3.Lerp(_lampArm, new Vector3(10f, 0, 4f), sink);
            rig.act.OffWeight = sink > 0f ? 1f : 0f;
            rig.act.Weapon = Vector3.Lerp(rig.weaponRest, new Vector3(4f, 0, -4f), sink);
            rig.act.WeaponWeight = sink;
            if (_life != null)
            {
                _life.Burning = Lantern;
                _life.Pace = 1f - sink;
            }

            // The runes and the eyes go out with him: the whole figure sinks into the dark.
            rig.restFlashColor = Gone;
            rig.restFlash = Mathf.Round(sink * 20f) / 20f * 0.66f;
            Dim();
        }

        /// <summary>The glass goes dark with the flame; written only when it has changed.</summary>
        private void Dim()
        {
            float step = Mathf.Round(Mathf.Clamp01(Lantern) * 32f) / 32f;
            if (step == _shown) return;
            _shown = step;
            float k = Mathf.Lerp(0.16f, 1f, step);
            foreach (var renderer in _lantern)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, new Color(k, k, k, 1f));
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
