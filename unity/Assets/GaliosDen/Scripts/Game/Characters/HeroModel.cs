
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

        public HeroSpec(HeroClassId heroClass, IReadOnlyList<GeneId> genes, Look look, Look? parentLook = null, int age = 0)
        {
            Age = age;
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

        /// <summary>The heir's years, which grey the hair and line the face; 0 when it does not matter.</summary>
        public int Age { get; }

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

        // ---------- The blade's arc ----------

        /// <summary>The name of the object that draws the blade's arc.</summary>
        public const string TrailName = "BladeArc";

        /// <summary>Points kept along the arc, and how many are filled in between two frames.</summary>
        private const int TrailPoints = 28;
        private const int TrailFill = 6;

        /// <summary>Seconds a point of the arc lives; the tail goes first.</summary>
        private const float TrailLife = 0.2f;

        /// <summary>What a long run of Perfects turns the arc towards.</summary>
        private static readonly Color TrailWarm = new Color(1f, 0.6f, 0.18f, 1f);

        /// <summary>0 to 3: each step of a run of Perfects makes the arc wider, clearer and warmer.</summary>
        internal int TrailHeat { get; set; }

        private GameObject _trail;
        private Mesh _trailMesh;
        private Color _trailColor;
        private Color _trailTint;
        private bool _trailOn;
        private bool _trailFresh;
        private int _trailCount;
        private Vector3 _trailGrip;
        private Vector3 _trailTip;
        private Vector3 _trailPivot;
        private readonly Vector3[] _trailIn = new Vector3[TrailPoints];
        private readonly Vector3[] _trailOut = new Vector3[TrailPoints];
        private readonly float[] _trailAge = new float[TrailPoints];
        private readonly float[] _trailStrength = new float[TrailPoints];
        private readonly Vector3[] _trailVertices = new Vector3[TrailPoints * 3];
        private readonly Color[] _trailColors = new Color[TrailPoints * 3];

        /// <summary>
        /// Gives the blade its arc: a thin crescent along the path of the
        /// weapon's tip, drawn only while a stroke runs through.
        /// </summary>
        internal void SetTrail(Material material, Color color)
        {
            _trailColor = color;
            _trailMesh = new Mesh { name = TrailName };
            _trailMesh.MarkDynamic();
            var uvs = new Vector2[TrailPoints * 3];
            var triangles = new int[(TrailPoints - 1) * 12];
            for (int i = 0; i < TrailPoints; i++)
            {
                // The glow shader draws a disc in UV space; a line across it is solid at the tip's path and fades to both sides.
                uvs[i * 3] = new Vector2(0.5f, 1f);
                uvs[i * 3 + 1] = new Vector2(0.5f, 0.5f);
                uvs[i * 3 + 2] = new Vector2(0.5f, 0f);
                if (i == TrailPoints - 1) break;
                for (int lane = 0; lane < 2; lane++)
                {
                    int t = i * 12 + lane * 6;
                    int v = i * 3 + lane;
                    triangles[t] = v;
                    triangles[t + 1] = v + 1;
                    triangles[t + 2] = v + 3;
                    triangles[t + 3] = v + 1;
                    triangles[t + 4] = v + 4;
                    triangles[t + 5] = v + 3;
                }
            }

            _trailMesh.vertices = _trailVertices;
            _trailMesh.uv = uvs;
            _trailMesh.colors = _trailColors;
            _trailMesh.triangles = triangles;
            _trailMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12f);

            _trail = new GameObject(TrailName);
            _trail.transform.SetParent(transform, false);
            _trail.AddComponent<MeshFilter>().sharedMesh = _trailMesh;
            var renderer = _trail.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _trail.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_trailMesh == null) return;
            if (Application.isPlaying) Destroy(_trailMesh);
            else DestroyImmediate(_trailMesh);
        }

        // After the rig has posed the arm, so the arc never runs a frame behind the blade.
        private void LateUpdate() => TickTrail(Time.deltaTime);

        /// <summary>Lays the arc behind the blade. A frozen moment (a hit-stop) leaves it hanging in the air.</summary>
        private void TickTrail(float dt)
        {
            if (_trail == null || dt <= 0f || Rig == null || Rig.IsDead || Actions == null || Tip == null || Spark == null) return;
            float strength = Actions.Trail;
            bool drawing = strength > 0f;
            if (!drawing && !_trailOn) return;

            for (int i = 0; i < _trailCount; i++) _trailAge[i] += dt;
            while (_trailCount > 0 && _trailAge[_trailCount - 1] >= TrailLife) _trailCount--;

            var pivot = Rig.weaponArm != null ? Rig.weaponArm.position : transform.position;
            var tip = Tip.position;
            var grip = Spark.position;
            if (drawing)
            {
                if (!_trailOn)
                {
                    _trailOn = true;
                    _trailCount = 0;
                    _trailFresh = true;
                    // The wardrobe's trails are brighter than plain steel's.
                    var worn = HouseStyle.TrailColor;
                    _trailTint = worn.HasValue ? worn.Value.WithAlpha(0.8f) : _trailColor;
                    _trail.SetActive(true);
                }

                if (_trailFresh || Vector3.Distance(_trailTip, tip) < 0.02f)
                {
                    if (_trailFresh) Lay(grip, tip, 0f, strength);
                    _trailFresh = false;
                }
                else
                {
                    // Turned about the shoulder between two frames, so a fast stroke is a curve and not a corner.
                    for (int i = 1; i <= TrailFill; i++)
                    {
                        float k = i / (float)TrailFill;
                        var centre = Vector3.Lerp(_trailPivot, pivot, k);
                        Lay(centre + Vector3.Slerp(_trailGrip - _trailPivot, grip - pivot, k),
                            centre + Vector3.Slerp(_trailTip - _trailPivot, tip - pivot, k), dt * (1f - k), strength);
                    }
                }
            }
            else
            {
                _trailFresh = true;
            }

            _trailPivot = pivot;
            _trailGrip = grip;
            _trailTip = tip;
            if (_trailCount < 2 && !drawing)
            {
                _trailOn = false;
                _trailCount = 0;
                _trail.SetActive(false);
                return;
            }

            DrawTrail();
        }

        /// <summary>Puts a new point at the head of the arc; the oldest falls off the end.</summary>
        private void Lay(Vector3 grip, Vector3 tip, float age, float strength)
        {
            int last = Mathf.Min(_trailCount, TrailPoints - 1);
            for (int i = last; i > 0; i--)
            {
                _trailIn[i] = _trailIn[i - 1];
                _trailOut[i] = _trailOut[i - 1];
                _trailAge[i] = _trailAge[i - 1];
                _trailStrength[i] = _trailStrength[i - 1];
            }

            _trailIn[0] = grip;
            _trailOut[0] = tip;
            _trailAge[0] = age;
            _trailStrength[0] = strength;
            _trailCount = last + 1;
        }

        private void DrawTrail()
        {
            var home = _trail.transform;
            var viewer = Viewer != null ? Viewer : Camera.main;
            var eye = viewer != null ? viewer.transform.position : home.position + new Vector3(0f, 2f, -5f);
            float grown = 1f + 0.2f * TrailHeat;
            var tint = Color.Lerp(_trailTint, TrailWarm, 0.22f * TrailHeat);
            tint.a = Mathf.Min(1f, _trailTint.a * (1f + 0.18f * TrailHeat));
            for (int i = 0; i < TrailPoints; i++)
            {
                int at = Mathf.Min(i, Mathf.Max(0, _trailCount - 1));
                float along = _trailCount > 1 ? at / (float)(_trailCount - 1) : 1f;
                float young = Mathf.Clamp01(1f - _trailAge[at] / TrailLife);
                // A crescent: a point at the blade, full just behind it, a long thin tail.
                float belly = Mathf.Sin(Mathf.Pow(1f - along, 1.7f) * Mathf.PI * 0.5f) * Mathf.Clamp01(along * 7f + 0.35f);
                var edge = _trailOut[at];
                var inward = _trailIn[at] - edge;
                // A level cut is seen almost edge-on from behind; part of the width turns to the viewer, so the arc never thins to a line.
                int before = Mathf.Max(0, at - 1);
                int after = Mathf.Min(_trailCount - 1, at + 1);
                var across = after > before ? Vector3.Cross(_trailOut[after] - _trailOut[before], eye - edge).normalized : Vector3.zero;
                if (Vector3.Dot(across, inward) + across.y * -0.35f < 0f) across = -across;
                var width = inward * (0.8f * belly * Mathf.Min(1.2f, grown)) + across * (0.2f * belly * grown);
                int v = i * 3;
                _trailVertices[v] = home.InverseTransformPoint(edge + width);
                _trailVertices[v + 1] = home.InverseTransformPoint(edge + width * 0.12f);
                // The arc grows outwards past the tip: that is the part that shows from behind the hero.
                _trailVertices[v + 2] = home.InverseTransformPoint(edge - width * (0.05f + 0.07f * TrailHeat) - across * 0.012f);
                var color = tint;
                color.a *= young * (0.35f + 0.65f * young) * _trailStrength[at] * (i < _trailCount ? 1f : 0f);
                _trailColors[v] = color;
                _trailColors[v + 1] = color;
                _trailColors[v + 2] = color;
            }

            _trailMesh.vertices = _trailVertices;
            _trailMesh.colors = _trailColors;
        }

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

        private void Update() => TickExtras(Time.deltaTime);

        /// <summary>Advances the extras by <paramref name="dt"/> seconds; the gallery steps it by hand.</summary>
        public void Tick(float dt)
        {
            TickExtras(dt);
            TickTrail(dt);
        }

        private void TickExtras(float dt)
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
