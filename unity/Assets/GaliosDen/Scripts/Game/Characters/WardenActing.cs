using GaliosDen.Core.World;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// How the Hexmother, the Bone Colossus, the Shade Knight and the First
    /// Keeper go down and speak in the scenes of their fall. In a fight they
    /// shatter; this is the same end told slowly: each sinks in its own way
    /// (she into her robe, it into a heap, he onto one knee, the statue into
    /// itself), can lift and turn its head to the heir, hold something out,
    /// and lose its light. Everything is one number set from outside, so a
    /// scene can open at any moment of it. Allocates nothing per frame.
    /// </summary>
    public sealed class WardenActing : RigActions
    {
        private static readonly Color Gone = new Color(0.045f, 0.035f, 0.075f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Per second: how fast a head follows where it is told to look. Heads turn, they do not snap.</summary>
        private const float LookRate = 4.5f;

        private readonly CharacterRig _rig;
        private readonly BossId _who;
        private readonly EnemyLife _life;
        private readonly Transform _light;
        private readonly Renderer[] _glass;
        private readonly Vector3 _offRest;
        private readonly Vector3 _soulScale;
        private readonly Transform _shadow;
        private readonly Vector3 _shadowRest;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Vector2 _look;
        private float _shown = -1f;

        public WardenActing(CharacterRig rig, BossId who)
        {
            _rig = rig;
            _who = who;
            _life = rig.GetComponent<EnemyLife>();
            _light = who == BossId.Colossus ? rig.weakSpot : rig.castOrigin;
            _soulScale = rig.weakSpot != null ? rig.weakSpot.localScale : Vector3.one;
            _offRest = rig.offArm != null ? rig.offArm.localEulerAngles : Vector3.zero;
            _glass = new Renderer[0];
            if (who == BossId.FirstKeeper && _light != null && _light.parent != null)
            {
                var lantern = _light.parent;
                _glass = lantern.GetComponents<Renderer>();
                // The haze round the flame is no glass: its own colour is written by the flicker.
                if (_glass.Length == 0) _glass = System.Array.FindAll(lantern.GetComponentsInChildren<Renderer>(true), r => r.name != "Halo");
            }

            // Its shadow lies under the figure and sinks with it: it has to be lifted back onto the floor.
            _shadow = rig.transform.Find("BlobShadow");
            _shadowRest = _shadow != null ? _shadow.localPosition : Vector3.zero;
            rig.actions = this;
        }

        /// <summary>How far it has gone down, 0 standing to 1.</summary>
        public float Fall { get; set; }

        /// <summary>Where it looks, in degrees over its bowed head: x lifts, y turns.</summary>
        public Vector2 Look { get; set; }

        /// <summary>The First Keeper's lantern held out to the heir, 0 to 1; anyone else's free arm raised a little.</summary>
        public float Offer { get; set; }

        /// <summary>Leaning toward the one it speaks to, in degrees.</summary>
        public float Lean { get; set; }

        /// <summary>Its light, 1 burning to 0 out: the Keeper's lantern, the soul in the Colossus's ribs, every small flame it carries.</summary>
        public float Light { get; set; } = 1f;

        /// <summary>The haze round its flame, 1 as built, less in a close-up.</summary>
        public float Haze { get; set; } = 1f;

        /// <summary>The whole figure sinking into the dark, 0 to 1.</summary>
        public float Dim { get; set; }

        /// <summary>The light behind its eyes: false when nobody is in there any more.</summary>
        public bool Sees
        {
            get => _sees;
            set
            {
                if (_sees == value) return;
                _sees = value;
                foreach (var eye in _rig.eyes)
                {
                    if (eye != null) eye.gameObject.SetActive(value);
                }
            }
        }

        private bool _sees = true;

        /// <summary>Where its light is, in the world.</summary>
        public Vector3 LightPoint => _light != null ? _light.position : _rig.transform.position + Vector3.up;

        /// <summary>The head's own point, in the world: what a close shot looks at.</summary>
        public Vector3 HeadPoint => _rig.head != null ? _rig.head.position : _rig.transform.position + Vector3.up * 1.5f;

        /// <summary>Puts the head where it was told to look at once (behind a cut).</summary>
        public void Settle() => _look = Look;

        public override void Tick(CharacterRig rig, float dt)
        {
            float f = Mathf.Clamp01(Fall);
            float k = f * f * (3f - 2f * f);
            _look = Vector2.Lerp(_look, Look, 1f - Mathf.Exp(-dt * LookRate));
            var pose = default(RigPose);
            switch (_who)
            {
                case BossId.FirstKeeper:
                    // He is a robe of stone: he sinks into himself and leans, he does not fold.
                    pose.Root = new Vector3(0, -0.3f * k, -0.06f * k);
                    pose.BodyEuler = new Vector3(-13f * k, 0, -3.5f * k);
                    pose.HeadEuler = new Vector3(-20f * k, 0, 6f * k);
                    pose.Off = Vector3.Lerp(Vector3.Lerp(_offRest, new Vector3(10f, 0, 4f), k * (1f - Offer)), new Vector3(74f, 0, -4f), Offer);
                    pose.OffWeight = Mathf.Max(k > 0f ? 1f : 0f, Offer > 0f ? 1f : 0f);
                    pose.Weapon = Vector3.Lerp(rig.weaponRest, new Vector3(4f, 0, -4f), k);
                    pose.WeaponWeight = k;
                    break;
                case BossId.Colossus:
                    // Nothing holds it up any more: the legs go, the arms hang to the floor, the ribs come down over them.
                    pose.Crouch = k;
                    pose.Root = new Vector3(0, -0.34f * k, 0);
                    pose.BodyEuler = new Vector3(-15f * k, 0, -5f * k);
                    pose.HeadEuler = new Vector3(-16f * k, 0, 8f * k);
                    pose.Weapon = new Vector3(16f, 0, -16f);
                    pose.WeaponWeight = k;
                    pose.Off = new Vector3(12f + 24f * Offer, 0, 18f);
                    pose.OffWeight = k;
                    break;
                case BossId.ShadeKnight:
                    // One knee, the blade's point on the floor: the way the family kneels.
                    pose.Crouch = 1.3f * k;
                    pose.Root = new Vector3(0, -0.08f * k, 0);
                    pose.RightLeg = new Vector3(-64f * k, 0, 0);
                    pose.LeftLeg = new Vector3(40f * k, 0, 0);
                    pose.BodyEuler = new Vector3(-10f * k, 0, 2f * k);
                    pose.HeadEuler = new Vector3(-18f * k, 0, 0);
                    // The arm out before him and the sword straight down from the hand, its point in the floor.
                    pose.Weapon = new Vector3(0, 112f, 98f);
                    pose.WeaponWeight = k;
                    pose.Off = new Vector3(38f, 0, 8f);
                    pose.OffWeight = k;
                    break;
                default:
                    // Her robe folds under her; she holds on to the staff.
                    pose.Root = new Vector3(0, -0.52f * k, 0);
                    pose.BodyEuler = new Vector3(-7f * k, 0, 5f * k);
                    pose.HeadEuler = new Vector3(-14f * k, 0, -7f * k);
                    pose.Weapon = new Vector3(4f, 0, -17f);
                    pose.WeaponWeight = k;
                    pose.Off = new Vector3(18f + 34f * Offer, 0, 10f);
                    pose.OffWeight = k;
                    break;
            }

            pose.BodyEuler.x -= Lean;
            pose.HeadEuler += new Vector3(_look.x, _look.y, 0f);
            rig.act = pose;
            if (_shadow != null)
            {
                float scale = Mathf.Max(0.01f, rig.transform.lossyScale.y);
                _shadow.localPosition = new Vector3(_shadowRest.x, _shadowRest.y - pose.Root.y / scale, _shadowRest.z);
            }

            if (_life != null)
            {
                _life.Burning = Light;
                _life.Haze = Haze;
                _life.Pace = _who == BossId.FirstKeeper ? 1f - 0.7f * k : 1f - 0.4f * k;
            }

            float dark = Mathf.Round(Mathf.Clamp01(Dim) * 24f) / 24f;
            rig.restFlashColor = Gone;
            rig.restFlash = dark * 0.9f;
            if (_who == BossId.Colossus && rig.weakSpot != null) rig.weakSpot.localScale = _soulScale * Mathf.Max(0.05f, Light);
            DimGlass();
        }

        /// <summary>The lantern's glass goes dark with the flame; written only when it has changed.</summary>
        private void DimGlass()
        {
            if (_glass.Length == 0) return;
            float step = Mathf.Round(Mathf.Clamp01(Light) * 32f) / 32f;
            if (step == _shown) return;
            _shown = step;
            float k = Mathf.Lerp(0.16f, 1f, step);
            foreach (var renderer in _glass)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, new Color(k, k, k, 1f));
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
