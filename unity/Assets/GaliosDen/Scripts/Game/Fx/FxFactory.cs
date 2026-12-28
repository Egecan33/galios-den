using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Fx
{
    /// <summary>
    /// Every particle effect, configured in code. One-shot effects are pooled
    /// per kind; looping ones (torches, rage aura, dust) are handed out once.
    /// Each thing that can happen in a fight has its own shape: a crescent for a
    /// blow, a glint for a Perfect, a crossed flash for a parry, falling red
    /// shards for a wound, solid puffs of smoke for a kill. A blow that lands is
    /// built in layers, each on its own clock: a white core (0.07 s), the shape
    /// (0.18 s), the light it throws (0.28 s), sparks (up to 0.46 s) and embers
    /// that drift on after it (up to 0.95 s).
    /// </summary>
    public sealed class FxFactory
    {
        private enum Kind { Sparks, FloorRing, AirRing, Slash, Coins, Poof, Sparkle, Glint, Flash, Count }

        /// <summary>Below this height a shockwave belongs to the floor and lies on it.</summary>
        private const float FloorBand = 0.35f;

        /// <summary>How far in front of a body a flat effect hangs, so the body does not swallow half of it.</summary>
        private const float InFront = 0.55f;

        private readonly GameArt _art;
        private readonly Transform _root;
        private readonly Queue<ParticleSystem>[] _pools = new Queue<ParticleSystem>[(int)Kind.Count];
        private readonly List<ParticleSystem> _busy = new List<ParticleSystem>();
        private readonly List<Kind> _busyKinds = new List<Kind>();
        private int _cut;

        public FxFactory(GameArt art, Transform root)
        {
            _art = art;
            _root = root;
            for (int i = 0; i < _pools.Length; i++) _pools[i] = new Queue<ParticleSystem>();
            Remains = new GameObject("Remains").AddComponent<Remains>();
            Remains.transform.SetParent(root, false);
        }

        public bool ReducedMotion { get; set; }

        /// <summary>The pieces of felled figures.</summary>
        public Remains Remains { get; }

        // ---------- The heaviest blows, for whoever answers one ----------

        /// <summary>A heavy blow landed: where, and how hard (0 to 1; a finisher and a boss's fall are 1). The High picture's smear listens here.</summary>
        public event System.Action<Vector3, float> HeavyBlow;

        /// <summary>When the last heavy blow landed, in <see cref="Time.unscaledTime"/>; far in the past before the first.</summary>
        public float HeavyBlowAt { get; private set; } = -100f;

        /// <summary>How hard the last heavy blow was, 0 to 1.</summary>
        public float HeavyBlowPower { get; private set; }

        /// <summary>Says that a heavy blow landed just now.</summary>
        public void Heavy(Vector3 at, float power)
        {
            HeavyBlowAt = Time.unscaledTime;
            HeavyBlowPower = Mathf.Clamp01(power);
            HeavyBlow?.Invoke(at, HeavyBlowPower);
        }

        // ---------- What happened ----------

        /// <summary>
        /// The hero's blade lands: a crescent in the blow's colour and sparks off the body. Heavy blows add a glint.
        /// Each <paramref name="step"/> of a run of Perfects (0 to 3) makes all of it larger, with nothing new to draw.
        /// </summary>
        public void Blow(Vector3 at, Color color, bool heavy, int step = 0)
        {
            float grown = 1f + 0.12f * step;
            // Cuts come from alternating sides, so a chain reads as a chain.
            _cut++;
            float roll = (_cut % 3) switch { 0 => -24f, 1 => 28f, _ => 4f };
            Slash(at, color, (heavy ? 2.5f : 1.8f) * grown, roll, _cut % 2 == 0);
            Sparks(at, color, (heavy ? 24 : 12) + 5 * step, (heavy ? 8.5f : 5.5f) * grown);
            Flash(at, color, (heavy ? 1.15f : 0.7f) * grown, heavy ? 7 : 3);
            if (!heavy) return;
            Glint(at, color, 1.9f * grown);
            Heavy(at, 0.6f + 0.1f * step);
        }

        /// <summary>A guard that holds: a crossed flash at the blade and sparks. A Perfect one is larger and rings.</summary>
        public void Parry(Vector3 at, Color color, bool perfect, int step = 0)
        {
            float grown = 1f + 0.12f * step;
            Glint(at, color, (perfect ? 1.7f : 1.0f) * grown);
            Sparks(at, color, (perfect ? 20 : 10) + 5 * step, (perfect ? 7.5f : 5f) * grown);
            if (perfect) Flash(at, color, 0.75f * grown, 4);
            if (perfect) Ring(at + Vector3.back * 0.1f, color, 1.7f * grown, Kind.AirRing);
        }

        /// <summary>The hero is hurt: heavy shards that drop, no glint and no ring, so it never looks like a success.</summary>
        public void Wound(Vector3 at, Color color, bool heavy) => Sparks(at, color, heavy ? 18 : 10, heavy ? 5f : 3.6f);

        /// <summary>Light breaks out of something that is about to fall.</summary>
        public void Leak(Vector3 at, Color color)
        {
            Flash(at, color, 0.55f, 4);
            Sparks(at, color, 8, 4.5f);
        }

        /// <summary>A boss bursts: all the layers of a blow at their largest, a ring on the floor and smoke.</summary>
        public void Burst(Vector3 at, Color color)
        {
            Flash(at, color, 2.4f, 16);
            Glint(at, Color.Lerp(color, Color.white, 0.5f), 3.2f);
            Sparks(at, color, 40, 10f);
            Shockwave(new Vector3(at.x, 0.06f, at.z), color, 5f);
            Poof(at, Palette.InkSoft, 1.3f);
            Heavy(at, 1f);
        }

        // ---------- One-shots ----------

        /// <summary>
        /// The layers of a blow that are only light: the white core, the glow it throws on what stands round it and
        /// the embers it leaves. One system, so all three are one draw.
        /// </summary>
        private void Flash(Vector3 at, Color color, float size, int embers)
        {
            var ps = Take(Kind.Flash);
            float bright = ReducedMotion ? 0.4f : 1f;
            var p = new ParticleSystem.EmitParams { position = at + Vector3.back * InFront, velocity = Vector3.zero };
            p.startColor = color.WithAlpha(0.32f * bright);
            p.startSize = size * 2.9f;
            p.startLifetime = 0.28f;
            ps.Emit(p, 1);
            p.startColor = Color.white.WithAlpha(0.9f * bright);
            p.startSize = size * 0.8f;
            p.startLifetime = 0.07f;
            ps.Emit(p, 1);
            if (ReducedMotion) embers /= 2;
            for (int i = 0; i < embers; i++)
            {
                p.position = at + Random.insideUnitSphere * (0.3f * size);
                p.velocity = Random.insideUnitSphere * 1.1f + Vector3.up * 0.5f;
                p.startColor = color;
                p.startSize = Random.Range(0.05f, 0.1f);
                p.startLifetime = Random.Range(0.5f, 0.95f);
                ps.Emit(p, 1);
            }

            _busy.Add(ps);
            _busyKinds.Add(Kind.Flash);
        }

        /// <summary>Thin streaks that fly out along their path, slow in the air and fall.</summary>
        public void Sparks(Vector3 at, Color color, int count = 16, float speed = 6f)
        {
            var ps = Take(Kind.Sparks);
            var main = ps.main;
            // From the colour itself to a deeper one: they add up where they start, so the heart is white by itself.
            var deep = new Color(color.r * color.r, color.g * color.g, color.b * color.b, color.a * 0.85f);
            main.startColor = new ParticleSystem.MinMaxGradient(deep, color);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed * 1.25f);
            Fire(ps, Kind.Sparks, at, ReducedMotion ? count / 2 : count);
        }

        public void Shockwave(Vector3 at, Color color, float size = 3f)
        {
            if (ReducedMotion) return;
            Ring(at, color, size, at.y < FloorBand ? Kind.FloorRing : Kind.AirRing);
        }

        private void Ring(Vector3 at, Color color, float size, Kind kind)
        {
            if (ReducedMotion) return;
            if (kind == Kind.AirRing) OffTheFloor(ref at, ref size);
            var ps = Take(kind);
            var main = ps.main;
            main.startColor = color.WithAlpha(0.8f);
            main.startSize = size;
            Fire(ps, kind, at, 1);
        }

        /// <summary>
        /// A ring round something low would dip into the floor and lose its lower edge along a straight line.
        /// It comes towards the camera along the line of sight, and shrinks as it does, until it clears the
        /// floor: on the screen it stays where it was and as large as it was.
        /// </summary>
        private static void OffTheFloor(ref Vector3 at, ref float size)
        {
            var camera = Camera.main;
            if (camera == null) return;
            var way = camera.transform.position - at;
            float missing = size * 0.5f + 0.03f - at.y;
            if (missing <= 0f || way.y <= 0f) return;
            float nearer = Mathf.Min(missing / (way.y + size * 0.5f), 0.7f);
            at += way * nearer;
            size *= 1f - nearer;
        }

        /// <summary>One cut in front of <paramref name="at"/>, seen flat on. <paramref name="mirrored"/> sweeps the other way.</summary>
        public void Slash(Vector3 at, Color color, float size, float roll, bool mirrored)
        {
            var ps = Take(Kind.Slash);
            var main = ps.main;
            main.startColor = color.WithAlpha(1f);
            main.startSize = ReducedMotion ? size * 0.7f : size;
            float tilt = roll * Mathf.Deg2Rad;
            main.startRotationX = 0f;
            main.startRotationY = mirrored ? Mathf.PI : 0f;
            main.startRotationZ = tilt - 0.9f;
            // The middle of the stroke crosses the body: the circle it runs on is centred well to the side.
            var way = new Vector3(mirrored ? -Mathf.Cos(tilt) : Mathf.Cos(tilt), Mathf.Sin(tilt), 0f);
            Fire(ps, Kind.Slash, at + Vector3.back * (InFront * 2.2f) - way * (size * 0.34f), 1);
        }

        /// <summary>A four-pointed flash that is there and gone.</summary>
        public void Glint(Vector3 at, Color color, float size)
        {
            var ps = Take(Kind.Glint);
            var main = ps.main;
            main.startColor = color.WithAlpha(ReducedMotion ? 0.5f : 1f);
            main.startSize = ReducedMotion ? size * 0.6f : size;
            Fire(ps, Kind.Glint, at + Vector3.back * InFront, 1);
        }

        public void Coins(Vector3 at, int count)
        {
            var ps = Take(Kind.Coins);
            // Keep the bounce plane on the floor wherever the burst happens. It hangs from the emitter, so that moves first.
            ps.transform.position = at;
            var floor = ps.transform.GetChild(0);
            floor.position = new Vector3(at.x, 0.05f, at.z);
            Fire(ps, Kind.Coins, at, Mathf.Clamp(count, 4, 30));
        }

        /// <summary>Solid puffs of smoke that swell, slow and shrink to nothing.</summary>
        public void Poof(Vector3 at, Color color, float size = 1f)
        {
            var ps = Take(Kind.Poof);
            var main = ps.main;
            // These are lit solids: the alpha is their own light, not how clear they are.
            main.startColor = new ParticleSystem.MinMaxGradient(color.WithAlpha(0.05f), Color.Lerp(color, Palette.GalioShadow, 0.45f).WithAlpha(0.02f));
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * size, 0.72f * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f * size, 3.6f * size);
            var shape = ps.shape;
            shape.radius = 0.35f * size;
            Fire(ps, Kind.Poof, at, ReducedMotion ? 8 : 14);
        }

        public void Sparkle(Vector3 at, Color color, float radius = 0.8f, int count = 18)
        {
            var ps = Take(Kind.Sparkle);
            var main = ps.main;
            main.startColor = color;
            var shape = ps.shape;
            shape.radius = radius;
            Fire(ps, Kind.Sparkle, at, count);
        }

        /// <summary>Builds a new system of a kind; only when none is free.</summary>
        private ParticleSystem Create(Kind kind)
        {
            ParticleSystem s;
            switch (kind)
            {
                case Kind.Sparks:
                {
                    s = New("Sparks", _art.glowAdditive, true);
                    var main = s.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.46f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.1f);
                    main.gravityModifier = 1.7f;
                    var shape = s.shape;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.12f;
                    Drag(s, 2.2f);
                    SizeOverLife(s, 1f, 0f);
                    var renderer = s.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale = 0.085f;
                    renderer.lengthScale = 1.6f;
                    return s;
                }

                case Kind.FloorRing:
                case Kind.AirRing:
                {
                    s = New(kind == Kind.FloorRing ? "FloorRing" : "AirRing", _art.glowAdditive, true);
                    var main = s.main;
                    main.startLifetime = kind == Kind.FloorRing ? 0.42f : 0.28f;
                    main.startSpeed = 0f;
                    NoShape(s);
                    // Out fast, then it coasts.
                    Curve(s, new Keyframe(0f, 0.15f, 0f, 3.6f), new Keyframe(0.45f, 0.86f, 0.7f, 0.7f), new Keyframe(1f, 1f, 0.1f, 0f));
                    Fade(s, 0.2f);
                    Shape(s, FxMeshes.Ring, kind == Kind.FloorRing ? ParticleSystemRenderSpace.World : ParticleSystemRenderSpace.View);
                    if (kind == Kind.FloorRing) Turned(s, Mathf.PI * 0.5f);
                    return s;
                }

                case Kind.Slash:
                {
                    s = New("Slash", _art.glowAdditive, true);
                    var main = s.main;
                    main.startLifetime = 0.18f;
                    main.startSpeed = 0f;
                    NoShape(s);
                    Shape(s, FxMeshes.Crescent, ParticleSystemRenderSpace.View);
                    Turned(s, 0f);
                    // The head runs through the body in the first half; the tail burns out after it.
                    var spin = s.rotationOverLifetime;
                    spin.enabled = true;
                    spin.separateAxes = true;
                    spin.x = 0f;
                    spin.y = 0f;
                    spin.z = new ParticleSystem.MinMaxCurve(18f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.55f), new Keyframe(1f, 0.08f)));
                    Curve(s, new Keyframe(0f, 0.86f), new Keyframe(1f, 1.08f));
                    Fade(s, 0.4f);
                    return s;
                }

                case Kind.Glint:
                {
                    s = New("Glint", _art.glowAdditive, true);
                    var main = s.main;
                    main.startLifetime = 0.16f;
                    main.startSpeed = 0f;
                    NoShape(s);
                    Shape(s, FxMeshes.Star, ParticleSystemRenderSpace.View);
                    Turned(s, 0f);
                    main.startRotationZ = 0.5f;
                    Curve(s, new Keyframe(0f, 0.45f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.25f));
                    Fade(s, 0.45f);
                    return s;
                }

                case Kind.Flash:
                {
                    s = New("Flash", _art.glowAdditive, true);
                    NoShape(s);
                    Drag(s, 1.6f);
                    Curve(s, new Keyframe(0f, 0.7f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0f));
                    return s;
                }

                case Kind.Coins:
                {
                    // Lit, solid coins: they flash when a face turns through the light.
                    s = New("Coins", _art.toonBaked, false);
                    var main = s.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.05f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.17f, 0.25f);
                    main.startColor = new ParticleSystem.MinMaxGradient(Palette.Gold.WithAlpha(0.12f), Color.Lerp(Palette.Gold, Color.white, 0.3f).WithAlpha(0.18f));
                    main.gravityModifier = 2.2f;
                    var shape = s.shape;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 35f;
                    shape.radius = 0.2f;
                    shape.rotation = new Vector3(-90, 0, 0);
                    var collision = s.collision;
                    collision.enabled = true;
                    collision.type = ParticleSystemCollisionType.Planes;
                    collision.dampen = 0.35f;
                    collision.bounce = 0.5f;
                    collision.radiusScale = 0.5f;
                    var plane = new GameObject("CoinFloor").transform;
                    plane.SetParent(s.transform, false);
                    collision.SetPlane(0, plane);
                    Shape(s, FxMeshes.Coin, ParticleSystemRenderSpace.World);
                    Tumble(s, 9f, 15f);
                    Curve(s, new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.75f, 1f, 0f, 0f), new Keyframe(1f, 0f));
                    return s;
                }

                case Kind.Poof:
                {
                    s = New("Poof", _art.toonBaked, false);
                    var main = s.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
                    main.gravityModifier = -0.12f;
                    var shape = s.shape;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    Drag(s, 4.5f);
                    Shape(s, FxMeshes.Puff, ParticleSystemRenderSpace.World);
                    Tumble(s, 0.5f, 2f);
                    Curve(s, new Keyframe(0f, 0.35f, 0f, 5f), new Keyframe(0.22f, 1f, 0f, 0f), new Keyframe(1f, 0f, -1.4f, 0f));
                    return s;
                }

                default:
                {
                    s = New("Sparkle", _art.glowAdditive, true);
                    var main = s.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.6f);
                    main.gravityModifier = -0.6f;
                    var shape = s.shape;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.rotation = new Vector3(90, 0, 0);
                    Shape(s, FxMeshes.Star, ParticleSystemRenderSpace.View);
                    Turned(s, 0f);
                    // Each one twinkles once on its way up.
                    Curve(s, new Keyframe(0f, 0.1f), new Keyframe(0.3f, 1f), new Keyframe(0.55f, 0.55f), new Keyframe(0.75f, 0.85f), new Keyframe(1f, 0f));
                    return s;
                }
            }
        }

        private SpoilsFlight _flight;

        /// <summary>The sparks that carry a boss's spoils to the heir; made for the first boss.</summary>
        public SpoilsFlight Spoils
        {
            get
            {
                if (_flight != null) return _flight;
                var system = New("Spoils", _art.glowAdditive, true);
                NoShape(system);
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.035f;
                renderer.lengthScale = 1.3f;
                return _flight = SpoilsFlight.Create(system);
            }
        }

        // ---------- Loops ----------

        public ParticleSystem TorchFlame(Transform parent, Color color)
        {
            var ps = Build("TorchFlame", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                main.startColor = new ParticleSystem.MinMaxGradient(color, Palette.Ember);
                main.gravityModifier = -0.4f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 18f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.06f;
                SizeOverLife(s, 1f, 0.1f);
            });
            ps.transform.SetParent(parent, false);
            ps.Play();
            return ps;
        }

        public ParticleSystem Aura(Transform parent, Color color)
        {
            var ps = Build("Aura", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
                main.startColor = color;
                main.gravityModifier = -0.5f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 26f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.55f;
                shape.rotation = new Vector3(90, 0, 0);
                SizeOverLife(s, 1f, 0f);
            });
            ps.transform.SetParent(parent, false);
            ps.transform.localPosition = new Vector3(0, 0.2f, 0);
            return ps;
        }

        public ParticleSystem Dust(Transform parent)
        {
            var ps = Build("Dust", additive: true, s =>
            {
                var main = s.main;
                main.loop = true;
                main.startLifetime = 6f;
                main.startSpeed = 0.08f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = Palette.Ember.WithAlpha(0.35f);
                main.maxParticles = 120;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = s.emission;
                emission.rateOverTime = 14f;
                var shape = s.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(6f, 4f, 14f);
                var noise = s.noise;
                noise.enabled = true;
                noise.strength = 0.15f;
                noise.frequency = 0.3f;
                FadeInOut(s);
            });
            ps.transform.SetParent(parent, false);
            ps.transform.localPosition = new Vector3(0, 2f, 6f);
            ps.Play();
            return ps;
        }

        /// <summary>Returns finished one-shots to their pools. Call once a frame.</summary>
        public void Tick()
        {
            for (int i = _busy.Count - 1; i >= 0; i--)
            {
                var ps = _busy[i];
                if (ps != null && ps.IsAlive(true)) continue;
                var kind = _busyKinds[i];
                _busy.RemoveAt(i);
                _busyKinds.RemoveAt(i);
                if (ps == null) continue;
                ps.gameObject.SetActive(false);
                _pools[(int)kind].Enqueue(ps);
            }
        }

        // ---------- Plumbing ----------

        private ParticleSystem Take(Kind kind)
        {
            var pool = _pools[(int)kind];
            ParticleSystem ps = null;
            while (ps == null && pool.Count > 0) ps = pool.Dequeue();
            if (ps == null) ps = Create(kind);
            ps.gameObject.SetActive(true);
            return ps;
        }

        private void Fire(ParticleSystem ps, Kind kind, Vector3 at, int count)
        {
            ps.transform.position = at;
            ps.Emit(count);
            _busy.Add(ps);
            _busyKinds.Add(kind);
        }

        private ParticleSystem New(string name, Material material, bool additive)
        {
            var ps = Build(name, additive, null);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        /// <summary>Every particle starts at the emitter itself.</summary>
        private static void NoShape(ParticleSystem ps)
        {
            var shape = ps.shape;
            shape.enabled = false;
        }

        private static void Shape(ParticleSystem ps, Mesh mesh, ParticleSystemRenderSpace facing)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.alignment = facing;
            renderer.enableGPUInstancing = false;
        }

        private static void Turned(ParticleSystem ps, float x)
        {
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationX = x;
            main.startRotationY = 0f;
            main.startRotationZ = 0f;
        }

        /// <summary>Any way up, turning about two axes at <paramref name="slow"/> to <paramref name="fast"/> radians a second.</summary>
        private static void Tumble(ParticleSystem ps, float slow, float fast)
        {
            var main = ps.main;
            main.startRotation3D = true;
            var any = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationX = any;
            main.startRotationY = any;
            main.startRotationZ = any;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(slow, fast);
            spin.y = new ParticleSystem.MinMaxCurve(slow * 0.3f, fast * 0.3f);
            spin.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void Drag(ParticleSystem ps, float drag)
        {
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.dampen = 0f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        private static void Curve(ParticleSystem ps, params Keyframe[] keys)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }

        /// <summary>Full until <paramref name="hold"/> of its life, then gone by the end.</summary>
        private static void Fade(ParticleSystem ps, float hold)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        private ParticleSystem Build(string name, bool additive, System.Action<ParticleSystem> configure)
        {
            var go = new GameObject("FX_" + name);
            go.transform.SetParent(_root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = additive ? _art.glowAdditive : _art.glowAlpha;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = additive ? -10 : 0;

            configure?.Invoke(ps);
            return ps;
        }

        private static void SizeOverLife(ParticleSystem ps, float start, float end)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, start, 1, end));
        }

        private static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }
    }
}
