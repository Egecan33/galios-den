
using System.Collections.Generic;
using GaliosDen.Core.Gear;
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
    /// One stream of gene particles (embers, wisps, steam, petals…) riding on
    /// a pivot of the hero. All of a hero's streams share two particle
    /// systems, one soft and one glowing, so a gene effect costs no draw call
    /// of its own.
    /// </summary>
    internal struct FxEmitter
    {
        public Transform Anchor;

        /// <summary>Start point in the anchor's space.</summary>
        public Vector3 Offset;

        /// <summary>Half-size of the box particles start in, anchor space.</summary>
        public Vector3 Spread;

        /// <summary>When set, each particle starts on a random side (±X): two ears, two feet.</summary>
        public bool Sides;

        /// <summary>World-space velocity in metres per second for a person-sized hero.</summary>
        public Vector3 Velocity;

        public Vector3 Jitter;
        public Color Color;
        public float Size;
        public float Life;

        /// <summary>Particles per second.</summary>
        public float Rate;

        public bool Glow;
        public float Due;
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

        private FxEmitter[] _fx;
        private ParticleSystem _fxSoft;
        private ParticleSystem _fxGlow;
        private ParticleSystem.EmitParams _emit;
        private byte[] _floatKind;

        /// <summary>The genes the hero wears, for tests and the gallery: particle streams, see-through parts.</summary>
        public int FxStreams => _fx != null ? _fx.Length : 0;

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
            _floatKind = new byte[floaters.Length];
            for (int i = 0; i < floaters.Length; i++)
            {
                _floatBase[i] = floaters[i].localPosition;
                var name = floaters[i].name;
                _floatKind[i] = (byte)(name == "Star" ? 1 : name == "Orbit" ? 2 : name == "Flutter" ? 3 : 0);
            }
        }

        internal void SetFx(FxEmitter[] emitters, ParticleSystem soft, ParticleSystem glow)
        {
            _fx = emitters;
            _fxSoft = soft;
            _fxGlow = glow;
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

        // ---------- Gear ----------

        private HeroGear _gear;

        internal void SetGear(HeroGear gear) => _gear = gear;

        /// <summary>The Echo Blade's afterimage, or null: worn weapons redraw it.</summary>
        internal Transform EchoImage => _echo;

        /// <summary>The glowing particle system the gene streams share, or null.</summary>
        internal ParticleSystem GlowFx => _fxGlow;

        internal void CountRenderers() => RendererCount = GetComponentsInChildren<Renderer>(true).Length;

        /// <summary>
        /// Dresses the hero in <paramref name="loadout"/>, one item per slot,
        /// in place of whatever gear it wore. Null or empty takes all gear off
        /// and brings the class look back. Safe to call whenever the loadout
        /// changes. Worn gear is merged into the hero's own meshes, so it adds
        /// no renderers (a Legendary's glints may add one particle system).
        /// </summary>
        public void Wear(IReadOnlyList<GearItem> loadout)
        {
            if (_gear == null) return;
            if (loadout == null || loadout.Count == 0)
            {
                _gear.Wear(null);
                return;
            }

            var looks = new List<GearLook>(loadout.Count);
            for (int i = 0; i < loadout.Count; i++)
            {
                if (loadout[i] != null) looks.Add(GearLook.Of(loadout[i]));
            }

            _gear.Wear(looks);
        }

        /// <summary>
        /// The same as <see cref="Wear"/> from looks instead of items: for
        /// previews and tests that have no item at hand (a broken one, say).
        /// </summary>
        public void WearLooks(IReadOnlyList<GearLook> looks)
        {
            if (_gear != null) _gear.Wear(looks);
        }

        /// <summary>
        /// A transform at the middle of what the hero shows in
        /// <paramref name="slot"/> (it carries a <see cref="HeroGearPart"/>),
        /// or null when nothing is worn there. The shapes themselves are
        /// merged into the limb's mesh; this marks where they are.
        /// </summary>
        public Transform GearPart(GearSlot slot) => _gear != null ? _gear.Part(slot) : null;

        /// <summary>The model key shown in <paramref name="slot"/>, or null.</summary>
        public string GearKey(GearSlot slot) => _gear != null ? _gear.Key(slot) : null;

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
            if (_fx != null) TickFx(dt);
            if (_gear != null) _gear.Tick(dt);
        }

        /// <summary>Stars spin, rings of candles orbit, wings flutter, clouds drift; each bobs on its own beat.</summary>
        private void TickFloaters()
        {
            for (int i = 0; i < _floaters.Length; i++)
            {
                var t = _floaters[i];
                if (t == null) continue;
                float phase = _time * 1.7f + i * 2.1f;
                switch (_floatKind[i])
                {
                    case 1:
                        t.localPosition = _floatBase[i] + new Vector3(Mathf.Sin(phase * 0.5f) * 0.02f, Mathf.Sin(phase) * 0.035f, 0);
                        t.localRotation = Quaternion.Euler(0, _time * 120f, Mathf.Sin(phase) * 8f);
                        break;
                    case 2:
                        t.localPosition = _floatBase[i] + new Vector3(0, Mathf.Sin(phase) * 0.02f, 0);
                        t.localRotation = Quaternion.Euler(0, _time * 70f, 0);
                        break;
                    case 3:
                        t.localPosition = _floatBase[i] + new Vector3(Mathf.Sin(_time * 1.3f + i) * 0.08f, Mathf.Abs(Mathf.Sin(_time * 7f)) * 0.04f + Mathf.Sin(phase * 0.6f) * 0.05f, Mathf.Cos(_time * 1.1f + i) * 0.05f);
                        t.localRotation = Quaternion.Euler(0, Mathf.Sin(_time * 1.3f + i) * 40f, 0);
                        break;
                    default:
                        t.localPosition = _floatBase[i] + new Vector3(Mathf.Sin(phase * 0.5f) * 0.02f, Mathf.Sin(phase) * 0.035f, 0);
                        t.localRotation = Quaternion.Euler(0, Mathf.Sin(phase * 0.4f) * 14f, Mathf.Sin(phase * 0.7f) * 5f);
                        break;
                }
            }
        }

        /// <summary>Emits each gene stream at its rate into the shared systems. Allocates nothing.</summary>
        private void TickFx(float dt)
        {
            float size = Rig.transform.lossyScale.y;
            for (int i = 0; i < _fx.Length; i++)
            {
                ref var e = ref _fx[i];
                if (e.Anchor == null) continue;
                e.Due += dt * e.Rate;
                while (e.Due >= 1f)
                {
                    e.Due -= 1f;
                    EmitOne(ref e, size);
                }
            }
        }

        private void EmitOne(ref FxEmitter e, float size)
        {
            var system = e.Glow ? _fxGlow : _fxSoft;
            if (system == null) return;
            var local = e.Offset + new Vector3(
                UnityEngine.Random.Range(-1f, 1f) * e.Spread.x,
                UnityEngine.Random.Range(-1f, 1f) * e.Spread.y,
                UnityEngine.Random.Range(-1f, 1f) * e.Spread.z);
            if (e.Sides && UnityEngine.Random.value < 0.5f) local.x = -local.x;
            _emit.position = e.Anchor.TransformPoint(local);
            _emit.velocity = (e.Velocity + new Vector3(
                UnityEngine.Random.Range(-1f, 1f) * e.Jitter.x,
                UnityEngine.Random.Range(-1f, 1f) * e.Jitter.y,
                UnityEngine.Random.Range(-1f, 1f) * e.Jitter.z)) * size;
            _emit.startSize = e.Size * size * UnityEngine.Random.Range(0.8f, 1.2f);
            _emit.startLifetime = e.Life * UnityEngine.Random.Range(0.85f, 1.15f);
            _emit.startColor = e.Color;
            system.Emit(_emit, 1);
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

            if (_fx != null)
            {
                // Run the gene streams forward in small steps, so every stream shows a full trail.
                if (_fxSoft != null) _fxSoft.Clear(true);
                if (_fxGlow != null) _fxGlow.Clear(true);
                const float step = 1f / 30f;
                float size = Rig.transform.lossyScale.y;
                for (float t = 0f; t < seconds; t += step)
                {
                    for (int i = 0; i < _fx.Length; i++)
                    {
                        ref var e = ref _fx[i];
                        if (e.Anchor == null) continue;
                        e.Due += step * e.Rate;
                        while (e.Due >= 1f)
                        {
                            e.Due -= 1f;
                            EmitOne(ref e, size);
                        }
                    }

                    if (_fxSoft != null) _fxSoft.Simulate(step, true, false, false);
                    if (_fxGlow != null) _fxGlow.Simulate(step, true, false, false);
                }
            }

            if (_gear != null) _gear.Prewarm();
        }
    }
}
