
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>Everything that decides how an heir looks: class, genes, looks, and the parent a ghost would copy.</summary>
    public readonly struct HeroSpec
    {
        private static readonly GeneId[] NoGenes = new GeneId[0];

        public HeroSpec(HeroClassId heroClass, IReadOnlyList<GeneId> genes, Look look, Look? parentLook = null)
        {
            HeroClass = heroClass;
            // A private copy, so a caller reusing its list cannot change a built hero's description.
            var copy = new GeneId[genes != null ? genes.Count : 0];
            for (int i = 0; i < copy.Length; i++) copy[i] = genes[i];
            Genes = copy.Length > 0 ? copy : NoGenes;
            Look = look;
            ParentLook = parentLook;
        }

        public HeroClassId HeroClass { get; }

        public IReadOnlyList<GeneId> Genes { get; }

        public Look Look { get; }

        /// <summary>The parent's look, for the Haunted ghost; null for the founder.</summary>
        public Look? ParentLook { get; }

        /// <summary>The founder the game starts with: a knight, no genes, the default look.</summary>
        public static HeroSpec Default => new HeroSpec(HeroClassId.Knight, null, HeroLooks.Default);

        public bool Has(GeneId gene) => HeroLooks.Has(Genes, gene);
    }

    /// <summary>
    /// A built hero: the rig the views animate, its combat clips, the anchors
    /// effects attach to, and the few extras that live beside it (a parent's
    /// ghost, Hothead's steam, Night-Blind's lantern glow, the Echo Blade's
    /// afterimage, floating stars and clouds). Lives on the rig's object, so
    /// it goes when the rig shatters or is rebuilt. Its per-frame work
    /// allocates nothing.
    /// </summary>
    public sealed class HeroModel : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public CharacterRig Rig { get; private set; }

        public HeroSpec Spec { get; private set; }

        /// <summary>True when Mirror-Handed put the weapon in the left hand.</summary>
        public bool Mirrored { get; private set; }

        /// <summary>Renderers in the finished hero, for keeping an eye on draw calls.</summary>
        public int RendererCount { get; private set; }

        /// <summary>Shapes the hero was built from before baking.</summary>
        public int ShapeCount { get; private set; }

        /// <summary>The camera billboards face; Camera.main when left empty.</summary>
        public Camera Viewer { get; set; }

        /// <summary>The combat clips: parry, dodge, counter, slash, finisher, hit, cast. Each returns its length.</summary>
        public HeroActions Actions { get; private set; }

        /// <summary>Middle of the blade (or the staff's head): where a parry spark goes when there is no shield.</summary>
        public Transform Spark { get; private set; }

        /// <summary>The weapon's tip, for slash trails.</summary>
        public Transform Tip { get; private set; }

        /// <summary>The shield's face (Knight only), where a shield parry sparks.</summary>
        public Transform Shield { get; private set; }

        /// <summary>Where a thrown flask leaves the hand (Alchemist only).</summary>
        public Transform Throw { get; private set; }

        /// <summary>The oud's rose, where the Bard's notes come from (Bard only).</summary>
        public Transform CastPoint { get; private set; }

        /// <summary>Where a parry spark belongs for this class.</summary>
        public Transform ParrySpark => Actions != null && Actions.Moves.ParryWithShield && Shield != null ? Shield : Spark;

        /// <summary>Where the class ability's effect starts: the shield, the blade, the stomping feet, the flask, the oud.</summary>
        public Vector3 CastOrigin
        {
            get
            {
                if (Actions == null) return transform.position;
                switch (Actions.Moves.Cast)
                {
                    case CastStyle.RaiseShield: return Shield != null ? Shield.position : transform.position;
                    case CastStyle.Throw: return Throw != null ? Throw.position : transform.position;
                    case CastStyle.Strum: return CastPoint != null ? CastPoint.position : transform.position;
                    case CastStyle.Stomp: return transform.position;
                    default: return Tip != null ? Tip.position : transform.position;
                }
            }
        }

        private MaterialPropertyBlock _block;
        private float _time;

        private Transform _ghost;
        private Vector3 _ghostBase;
        private Renderer _ghostBody;
        private Transform _ghostHalo;
        private Renderer _ghostHaloRenderer;
        private ParticleSystem _ghostTrail;
        private Color _ghostHaloColor;

        private ParticleSystem _steam;
        private float _nextPuff;

        private Renderer _lantern;
        private Transform _lanternHalo;
        private Renderer _lanternHaloRenderer;
        private Color _lanternHaloColor;
        private float _flicker = 1f;
        private float _flickerTarget = 1f;
        private float _nextFlicker;

        private ParticleSystem _stillPuffs;
        private float _nextStillPuff;

        private Transform[] _floaters;
        private Vector3[] _floatBase;

        private Transform _echo;
        private Transform _echoSource;
        private Transform _aura;
        private Renderer _auraRenderer;
        private Color _auraColor;

        /// <summary>How far behind the weapon the afterimage runs: higher follows tighter.</summary>
        private const float EchoFollow = 10f;
        private const float GhostYaw = 150f;
        private static readonly Vector3 EchoOffset = new Vector3(0.05f, 0.04f, -0.05f);

        internal void Initialise(CharacterRig rig, HeroSpec spec, bool mirrored, int shapeCount)
        {
            Rig = rig;
            Spec = spec;
            Mirrored = mirrored;
            ShapeCount = shapeCount;
            RendererCount = GetComponentsInChildren<Renderer>(true).Length;
            _block = new MaterialPropertyBlock();
            _time = UnityEngine.Random.value * 10f;
            _nextPuff = 0.4f;
            _nextStillPuff = 1.2f;
        }

        internal void SetGhost(Transform ghost, Renderer body, Transform halo, Renderer haloRenderer, Color haloColor, ParticleSystem trail)
        {
            _ghost = ghost;
            _ghostBase = ghost.localPosition;
            _ghostBody = body;
            _ghostHalo = halo;
            _ghostHaloRenderer = haloRenderer;
            _ghostHaloColor = haloColor;
            _ghostTrail = trail;
        }

        internal void SetSteam(ParticleSystem steam) => _steam = steam;

        internal void SetActions(HeroActions actions) => Actions = actions;

        internal void Anchors(Transform spark, Transform tip, Transform shield, Transform throwPoint, Transform castPoint)
        {
            Spark = spark;
            Tip = tip;
            Shield = shield;
            Throw = throwPoint;
            CastPoint = castPoint;
        }

        internal void SetFloaters(Transform[] floaters)
        {
            _floaters = floaters;
            _floatBase = new Vector3[floaters.Length];
            for (int i = 0; i < floaters.Length; i++) _floatBase[i] = floaters[i].localPosition;
        }

        internal void SetEcho(Transform echo, Transform source)
        {
            _echo = echo;
            _echoSource = source;
            SnapEcho();
        }

        internal void SetAura(Transform aura, Renderer renderer, Color color)
        {
            _aura = aura;
            _auraRenderer = renderer;
            _auraColor = color;
        }

        internal void SetStill(ParticleSystem puffs) => _stillPuffs = puffs;

        internal void SetLantern(Renderer lantern, Transform halo, Renderer haloRenderer, Color haloColor)
        {
            _lantern = lantern;
            _lanternHalo = halo;
            _lanternHaloRenderer = haloRenderer;
            _lanternHaloColor = haloColor;
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Advances the extras by <paramref name="dt"/> seconds; the gallery steps it by hand.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f || Rig == null || Rig.IsDead) return;
            _time += dt;
            var viewer = Viewer != null ? Viewer : Camera.main;
            var facingCamera = viewer != null ? viewer.transform.rotation : Quaternion.identity;

            if (_ghost != null) TickGhost(dt, facingCamera);
            if (_steam != null) TickSteam(dt);
            if (_lantern != null) TickLantern(dt, facingCamera);
            if (_stillPuffs != null) TickStill(dt);
            if (_floaters != null) TickFloaters();
            if (_echo != null) TickEcho(dt);
            if (_aura != null) TickAura(facingCamera);
        }

        /// <summary>Stars spin and clouds drift, each bobbing on its own beat.</summary>
        private void TickFloaters()
        {
            for (int i = 0; i < _floaters.Length; i++)
            {
                var t = _floaters[i];
                if (t == null) continue;
                float phase = _time * 1.7f + i * 2.1f;
                t.localPosition = _floatBase[i] + new Vector3(Mathf.Sin(phase * 0.5f) * 0.02f, Mathf.Sin(phase) * 0.035f, 0);
                bool star = t.name == "Star";
                t.localRotation = star ? Quaternion.Euler(0, _time * 120f, Mathf.Sin(phase) * 8f) : Quaternion.Euler(0, Mathf.Sin(phase * 0.4f) * 14f, Mathf.Sin(phase * 0.7f) * 5f);
            }
        }

        /// <summary>The afterimage chases the weapon with a lag, so a swing leaves a ghost blade behind.</summary>
        private void TickEcho(float dt)
        {
            if (_echoSource == null) return;
            var root = Rig.transform;
            var targetPos = root.InverseTransformPoint(_echoSource.TransformPoint(EchoOffset));
            var targetRot = Quaternion.Inverse(root.rotation) * _echoSource.rotation;
            float k = 1f - Mathf.Exp(-dt * EchoFollow);
            _echo.localPosition = Vector3.Lerp(_echo.localPosition, targetPos, k);
            _echo.localRotation = Quaternion.Slerp(_echo.localRotation, targetRot, k);
            var scale = _echoSource.lossyScale;
            var rootScale = root.lossyScale;
            _echo.localScale = new Vector3(scale.x / rootScale.x, scale.y / rootScale.y, scale.z / rootScale.z);
        }

        private void SnapEcho()
        {
            if (_echo == null || _echoSource == null) return;
            var root = _echo.parent;
            _echo.localPosition = root.InverseTransformPoint(_echoSource.TransformPoint(EchoOffset));
            _echo.localRotation = Quaternion.Inverse(root.rotation) * _echoSource.rotation;
        }

        private void TickAura(Quaternion facingCamera)
        {
            _aura.rotation = facingCamera;
            _auraRenderer.GetPropertyBlock(_block);
            _block.SetColor(ColorId, _auraColor * (0.8f + Mathf.Sin(_time * 1.3f) * 0.2f));
            _auraRenderer.SetPropertyBlock(_block);
        }

        /// <summary>The parent's ghost drifts on a slow figure-eight beside the heir and breathes in and out of sight.</summary>
        private void TickGhost(float dt, Quaternion facingCamera)
        {
            float t = _time;
            var drift = new Vector3(Mathf.Sin(t * 0.8f) * 0.07f, Mathf.Sin(t * 1.9f) * 0.09f, Mathf.Sin(t * 1.6f) * 0.05f);
            _ghost.localPosition = _ghostBase + drift;
            // Turned to the fight camera and a little toward the heir it watches over.
            _ghost.localRotation = Quaternion.Euler(Mathf.Cos(t * 1.9f) * 6f, GhostYaw + Mathf.Sin(t * 0.55f) * 14f, Mathf.Sin(t * 0.8f) * -8f);

            float alpha = 0.82f + Mathf.Sin(t * 2.4f) * 0.12f;
            _ghostBody.GetPropertyBlock(_block);
            _block.SetColor(ColorId, new Color(1f, 1f, 1f, alpha));
            _ghostBody.SetPropertyBlock(_block);

            if (_ghostHalo != null)
            {
                _ghostHalo.rotation = facingCamera;
                _ghostHaloRenderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, _ghostHaloColor * (0.75f + Mathf.Sin(t * 2.4f) * 0.25f));
                _ghostHaloRenderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>Little bursts of steam from a hot head, a few every second or so.</summary>
        private void TickSteam(float dt)
        {
            _nextPuff -= dt;
            if (_nextPuff > 0f) return;
            _nextPuff = UnityEngine.Random.Range(0.35f, 1.1f);
            _steam.Emit(UnityEngine.Random.Range(1, 3));
        }

        private void TickStill(float dt)
        {
            _nextStillPuff -= dt;
            if (_nextStillPuff > 0f) return;
            _nextStillPuff = UnityEngine.Random.Range(0.9f, 2.2f);
            _stillPuffs.Emit(1);
        }

        /// <summary>A candle flame: brightness jumps to a new level a few times a second and eases there.</summary>
        private void TickLantern(float dt, Quaternion facingCamera)
        {
            _nextFlicker -= dt;
            if (_nextFlicker <= 0f)
            {
                _nextFlicker = UnityEngine.Random.Range(0.05f, 0.18f);
                _flickerTarget = UnityEngine.Random.Range(0.72f, 1.12f);
            }

            _flicker = Mathf.Lerp(_flicker, _flickerTarget, 1f - Mathf.Exp(-dt * 18f));
            _lantern.GetPropertyBlock(_block);
            _block.SetColor(ColorId, new Color(0.9f + _flicker * 0.1f, 0.9f + _flicker * 0.1f, 0.9f + _flicker * 0.1f, 1f));
            _lantern.SetPropertyBlock(_block);

            if (_lanternHalo != null)
            {
                _lanternHalo.rotation = facingCamera;
                float size = 0.3f + _flicker * 0.08f;
                _lanternHalo.localScale = new Vector3(size, size, size);
                _lanternHaloRenderer.GetPropertyBlock(_block);
                _block.SetColor(ColorId, _lanternHaloColor * _flicker);
                _lanternHaloRenderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>
        /// Lets particle effects show in a still: the gallery renders in edit
        /// mode, where particle systems do not run by themselves.
        /// </summary>
        public void PrewarmEffects(float seconds)
        {
            if (_steam != null)
            {
                _steam.Emit(2);
                _steam.Simulate(seconds * 0.35f, true, false);
                _steam.Emit(1);
                _steam.Simulate(0.15f, true, false);
            }

            if (_stillPuffs != null)
            {
                _stillPuffs.Emit(1);
                _stillPuffs.Simulate(seconds * 0.3f, true, false);
            }

            if (_ghostTrail != null) _ghostTrail.Simulate(seconds, true, true);
        }
    }
}
