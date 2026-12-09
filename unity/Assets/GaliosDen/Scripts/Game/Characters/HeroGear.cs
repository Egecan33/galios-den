using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// How one piece of gear is drawn: the model its base names, the rarity
    /// that colours its trim, whether it is broken, and which of the model's
    /// materials the base is made of. Made from an item with <see cref="Of"/>,
    /// or directly for a preview or a test.
    /// </summary>
    public readonly struct GearLook
    {
        private static readonly Color[] RarityColors = ParseRarityColors();
        private static readonly float[] RarityGlow = { 0f, 0.16f, 0.26f, 0.36f, 0.48f };

        /// <summary>The trim is painted a little darker than the rarity's colour, so its glow brings it back to that colour instead of washing it out.</summary>
        private const float TrimShade = 0.74f;

        public GearLook(GearSlot slot, string key, GearRarity rarity, bool broken = false, int tone = 0, bool shiny = false)
        {
            Slot = slot;
            Key = key;
            Rarity = rarity;
            Broken = broken;
            Shiny = shiny;
            Tone = ((tone % Tones) + Tones) % Tones;
        }

        /// <summary>How many materials a model comes in (steel, crypt iron, pale brass; three leathers; three cloths).</summary>
        public const int Tones = 3;

        public GearSlot Slot { get; }

        /// <summary>The model key from the catalog: "sword", "plate", "hood"…</summary>
        public string Key { get; }

        public GearRarity Rarity { get; }

        public bool Broken { get; }

        /// <summary>0 to 2: the material of this base. Bases that share a model differ by it.</summary>
        public int Tone { get; }

        /// <summary>A shiny item (unity/DESIGN.md, "Shiny items"): it glints on the heir like a Legendary.</summary>
        public bool Shiny { get; }

        /// <summary>A whole Legendary or a whole shiny glints.</summary>
        public bool Shimmers => (Rarity == GearRarity.Legendary || Shiny) && !Broken;

        /// <summary>The trim colour: the rarity's, a shade darker under its glow.</summary>
        public Color Trim
        {
            get
            {
                var c = ColorOf(Rarity);
                return new Color(c.r * TrimShade, c.g * TrimShade, c.b * TrimShade, 1f);
            }
        }

        /// <summary>How strongly the trim glows: nothing on a Common, most on a Legendary.</summary>
        public float Glow => RarityGlow[Mathf.Clamp((int)Rarity, 0, RarityGlow.Length - 1)];

        public static GearLook Of(GearItem item) =>
            new GearLook(item.Slot, item.Base.ModelKey, item.Rarity, item.IsBroken, ToneOf(item.Base.Id), item.IsShiny);

        /// <summary>The rarity's colour, the same one the item cards use.</summary>
        public static Color ColorOf(GearRarity rarity) => RarityColors[Mathf.Clamp((int)rarity, 0, RarityColors.Length - 1)];

        /// <summary>A base's material, fixed by its id so it is the same on every device.</summary>
        public static int ToneOf(string baseId)
        {
            int hash = 7;
            if (baseId != null)
            {
                for (int i = 0; i < baseId.Length; i++) hash = (hash * 31 + baseId[i]) & 0x7FFFFFFF;
            }

            return hash % Tones;
        }

        private static Color[] ParseRarityColors()
        {
            var colors = new Color[GearRarities.Count];
            for (int i = 0; i < colors.Length; i++)
            {
                string hex = GearRarities.ColorOf((GearRarity)i);
                colors[i] = Palette.Hex(Convert.ToInt32(hex.TrimStart('#'), 16));
            }

            return colors;
        }
    }

    /// <summary>
    /// Marks where a worn item sits on the hero and says what it is. The
    /// item's shapes are merged into the limb's mesh, so this object draws
    /// nothing itself; it is what <see cref="HeroModel.GearPart"/> returns.
    /// </summary>
    public sealed class HeroGearPart : MonoBehaviour
    {
        public GearSlot Slot { get; internal set; }

        public string Key { get; internal set; }

        public GearRarity Rarity { get; internal set; }

        public bool Broken { get; internal set; }

        /// <summary>Shapes the item was built from.</summary>
        public int Shapes { get; internal set; }

        /// <summary>A number that changes whenever the item's shapes or colours do.</summary>
        public int Signature { get; internal set; }
    }

    /// <summary>
    /// The measurements of a built hero that gear is cut to: the class
    /// proportions after the genes bent them, and the pivots gear hangs on.
    /// </summary>
    internal sealed class HeroFit
    {
        public HeroClassId Class;
        public bool Mirrored;

        public float Hip = 0.7f;
        public float LegX = 0.15f;
        public float LegT = 0.2f;
        public float TorsoW = 0.6f;
        public float TorsoD = 0.42f;
        public float ShoulderX = 0.4f;
        public float ShoulderY = 0.56f;
        public float ArmT = 0.17f;
        public float ArmLen = 0.23f;

        /// <summary>How wide a sleeve must be to go over the class's own.</summary>
        public float Sleeve = 0.25f;

        public float NeckY = 0.82f;
        public float BeltY = 0.14f;
        public float BeltRx = 0.31f;
        public float BeltRz = 0.23f;
        public float Belly;
        public float Hand = 0.16f;

        /// <summary>How far the feet point down: 0 flat, 30 on tiptoe, 50 adrift.</summary>
        public float FootPitch;

        /// <summary>How far the class weapon reaches past the hand; worn weapons are sized to it.</summary>
        public float Reach = 1.1f;

        /// <summary>The weapon continues the arm (brute, alchemist) instead of pointing forward from the fist.</summary>
        public bool DownGrip;

        /// <summary>The knight: the hair was drawn for a helmet, so a crown sits on the helmet.</summary>
        public bool ClassHelmet;

        public bool Shaved;

        /// <summary>A gene's prop hangs on the weapon-side hip, so a charm hangs further back.</summary>
        public bool HipTaken;

        /// <summary>A loose item on show instead of a hero: nothing of a wearer is drawn.</summary>
        public bool Prop;
        public Color Skin = Palette.Skin;
        public Color Hair = Palette.Leather;

        public Transform Root;
        public Transform Body;
        public Transform Head;
        public Transform WeaponArm;
        public Transform OffArm;
        public Transform WeaponHand;

        /// <summary>The class weapon's own pivot: the blade runs along its +Z.</summary>
        public Transform Weapon;

        public Transform LeftLeg;
        public Transform RightLeg;
    }

    /// <summary>
    /// The gear a built hero wears. <see cref="Wear"/> hides what the gear
    /// replaces (the class weapon, the class boots, the hat and the hair
    /// under a helm), builds the worn items from shapes and merges them into
    /// the hero's own baked meshes, so a full loadout costs no draw call. It
    /// also moves the weapon anchors to the new weapon, redraws the Echo
    /// Blade's afterimage and lets a Legendary glint now and then.
    /// </summary>
    internal sealed class HeroGear
    {
        private struct GlintPoint
        {
            public Transform Pivot;
            public Vector3 At;
            public float Spread;
        }

        /// <summary>Glints per second for each Legendary worn.</summary>
        private const float GlintRate = 0.9f;

        private static readonly Color GlintColor = new Color(1f, 0.9f, 0.55f, 1f);

        private readonly HeroModel _model;
        private readonly HeroFit _fit;
        private readonly GameArt _art;
        private readonly Transform[] _parts = new Transform[GearSlots.Count];
        private readonly string[] _keys = new string[GearSlots.Count];
        private readonly List<BakedMesh> _dressed = new List<BakedMesh>();

        private BakedMesh[] _layered;
        private HashSet<Transform> _groups;
        private bool _anchorsMoved;
        private Vector3 _tipRest;
        private Vector3 _sparkRest;

        private GlintPoint[] _glints = new GlintPoint[0];
        private int _glintCount;
        private int _legendaries;
        private ParticleSystem _glintFx;
        private bool _ownGlintFx;
        private ParticleSystem.EmitParams _emit;
        private float _glintDue;

        public HeroGear(HeroModel model, HeroFit fit, GameArt art)
        {
            _model = model;
            _fit = fit;
            _art = art;
        }

        public Transform Part(GearSlot slot)
        {
            int i = (int)slot;
            return i >= 0 && i < _parts.Length ? _parts[i] : null;
        }

        public string Key(GearSlot slot)
        {
            int i = (int)slot;
            return i >= 0 && i < _keys.Length ? _keys[i] : null;
        }

        /// <summary>Takes off whatever is worn and puts on <paramref name="looks"/>, the last one named for a slot winning.</summary>
        public void Wear(IReadOnlyList<GearLook> looks)
        {
            var rig = _model != null ? _model.Rig : null;
            if (rig == null || rig.IsDead) return;
            Find(rig);
            bool hadWeapon = _keys[(int)GearSlot.Weapon] != null;
            bool looseBefore = Strip();
            if (looseBefore) _model.CountRenderers();
            bool looseAfter = looks != null && looks.Count > 0 && Dress(rig, looks);
            if (hadWeapon || _keys[(int)GearSlot.Weapon] != null) RedrawEcho();
            if (looseBefore || looseAfter)
            {
                _model.CountRenderers();
                rig.RefreshRenderers();
            }
        }

        /// <summary>The hero's baked groups and the meshes that can hide a layer, looked up once.</summary>
        private void Find(CharacterRig rig)
        {
            if (_groups != null) return;
            _groups = new HashSet<Transform>();
            var layered = new List<BakedMesh>();
            foreach (var baked in rig.GetComponentsInChildren<BakedMesh>(true))
            {
                if (baked.name != "Baked") continue;
                _groups.Add(baked.transform.parent);
                if (baked.Layered) layered.Add(baked);
            }

            _layered = layered.ToArray();
        }

        /// <summary>Returns true when a renderer went with the gear.</summary>
        private bool Strip()
        {
            bool loose = false;
            for (int i = 0; i < _dressed.Count; i++)
            {
                var baked = _dressed[i];
                if (baked == null) continue;
                if (baked.Loose)
                {
                    Object.DestroyImmediate(baked.gameObject);
                    loose = true;
                }
                else
                {
                    baked.Undress();
                }
            }

            _dressed.Clear();
            for (int i = 0; i < _layered.Length; i++)
            {
                if (_layered[i] != null) _layered[i].Hide(0);
            }

            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] != null) Object.DestroyImmediate(_parts[i].gameObject);
                _parts[i] = null;
                _keys[i] = null;
            }

            if (_anchorsMoved)
            {
                if (_model.Tip != null) _model.Tip.localPosition = _tipRest;
                if (_model.Spark != null) _model.Spark.localPosition = _sparkRest;
                _anchorsMoved = false;
            }

            _glintCount = 0;
            _legendaries = 0;
            if (_ownGlintFx && _glintFx != null)
            {
                Object.DestroyImmediate(_glintFx.gameObject);
                loose = true;
            }

            _glintFx = null;
            _ownGlintFx = false;
            return loose;
        }

        /// <summary>Returns true when the gear needed a renderer of its own.</summary>
        private bool Dress(CharacterRig rig, IReadOnlyList<GearLook> looks)
        {
            var worn = new GearLook?[GearSlots.Count];
            for (int i = 0; i < looks.Count; i++)
            {
                int slot = (int)looks[i].Slot;
                if (slot >= 0 && slot < worn.Length && !string.IsNullOrEmpty(looks[i].Key)) worn[slot] = looks[i];
            }

            // What the gear replaces goes first, so the merged meshes leave it out.
            int hide = 0;
            if (worn[(int)GearSlot.Weapon].HasValue && _fit.Weapon != null) hide |= HideLayer.Bit(HideLayer.Weapon);
            if (worn[(int)GearSlot.Boots].HasValue) hide |= HideLayer.Bit(HideLayer.Boots);
            if (worn[(int)GearSlot.Armor].HasValue) hide |= HideLayer.Bit(HideLayer.Shoulders);
            var helm = worn[(int)GearSlot.Helm];
            if (helm.HasValue)
            {
                hide |= HideLayer.Bit(HideLayer.Topper);
                if (HeroGearForge.Covers(helm.Value.Key)) hide |= HideLayer.Bit(HideLayer.HairTop) | HideLayer.Bit(HideLayer.HelmShell);
            }

            for (int i = 0; i < _layered.Length; i++)
            {
                if (_layered[i] != null) _layered[i].Hide(hide);
            }

            var build = new GearBuild(_fit);
            var glints = new List<GlintPoint>();
            bool mirrored = _fit.Mirrored;
            foreach (var slot in GearSlots.All)
            {
                var look = worn[(int)slot];
                if (!look.HasValue) continue;
                build.Begin(look.Value);
                HeroGearForge.Build(build);
                if (build.Shapes == 0 || build.CentrePivot == null) continue;

                var part = new GameObject("Gear_" + slot).transform;
                part.SetParent(build.CentrePivot, false);
                part.localPosition = Side(build.Centre, mirrored);
                var info = part.gameObject.AddComponent<HeroGearPart>();
                info.Slot = slot;
                info.Key = look.Value.Key;
                info.Rarity = look.Value.Rarity;
                info.Broken = look.Value.Broken;
                info.Shapes = build.Shapes;
                info.Signature = build.Signature;
                _parts[(int)slot] = part;
                _keys[(int)slot] = look.Value.Key;

                if (look.Value.Shimmers)
                {
                    _legendaries++;
                    for (int g = 0; g < build.Glints.Count; g++)
                    {
                        var point = build.Glints[g];
                        glints.Add(new GlintPoint { Pivot = point.Pivot, At = Side(point.At, mirrored), Spread = point.Spread });
                    }
                }

                if (slot == GearSlot.Weapon) MoveAnchors(build, mirrored);
            }

            bool loose = false;
            var dressed = build.Kit.BakeOnto(rig.transform, _groups, _art.toonBaked, mirrored);
            for (int i = 0; i < dressed.Count; i++)
            {
                _dressed.Add(dressed[i]);
                if (!dressed[i].Loose) continue;
                loose = true;
                MatchBody(dressed[i]);
            }

            _glints = glints.ToArray();
            _glintCount = _glints.Length;
            if (_glintCount > 0)
            {
                // The sparks ride the heir's own glowing particles; an heir without any gets a small system for them
                // while the renderer budget has room, and goes without when it has none.
                _glintFx = _model.GlowFx;
                if (_glintFx == null && _model.RendererCount < HeroModelFactory.RendererBudget)
                {
                    _glintFx = HeroModelFactory.GlintSystem(rig.transform, _art);
                    _ownGlintFx = true;
                    loose = true;
                }
            }

            return loose;
        }

        /// <summary>A point given for a right-handed hero, where it is on this one.</summary>
        private static Vector3 Side(Vector3 point, bool mirrored) => mirrored ? new Vector3(-point.x, point.y, point.z) : point;

        /// <summary>Slash trails and parry sparks follow the worn weapon's tip and middle.</summary>
        private void MoveAnchors(GearBuild build, bool mirrored)
        {
            if (!build.HasWeapon) return;
            var tip = _model.Tip;
            var spark = _model.Spark;
            if (tip == null || spark == null || tip.parent != _fit.Weapon || spark.parent != _fit.Weapon) return;
            _tipRest = tip.localPosition;
            _sparkRest = spark.localPosition;
            tip.localPosition = Side(build.Tip, mirrored);
            spark.localPosition = Side(build.Spark, mirrored);
            _anchorsMoved = true;
        }

        /// <summary>A mesh made for the gear alone takes the tint and edge light of the hero's own.</summary>
        private void MatchBody(BakedMesh loose)
        {
            var body = _fit.Body != null ? BakedMesh.Of(_fit.Body) : null;
            if (body == null) return;
            var block = new MaterialPropertyBlock();
            body.GetComponent<Renderer>().GetPropertyBlock(block);
            loose.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        /// <summary>The Echo Blade's afterimage copies whatever the weapon hand holds now.</summary>
        private void RedrawEcho()
        {
            var echo = _model.EchoImage;
            if (echo == null || _fit.Weapon == null) return;
            var weapon = BakedMesh.Of(_fit.Weapon);
            var image = echo.GetComponent<BakedMesh>();
            var filter = echo.GetComponent<MeshFilter>();
            if (weapon == null || image == null || filter == null) return;
            var old = image.Mesh;
            var mesh = HeroModelFactory.EchoMesh(weapon.GetComponent<MeshFilter>().sharedMesh);
            image.Mesh = mesh;
            filter.sharedMesh = mesh;
            if (old == null) return;
            if (Application.isPlaying) Object.Destroy(old);
            else Object.DestroyImmediate(old);
        }

        /// <summary>A Legendary glints now and then: one small spark on one of its points. Allocates nothing.</summary>
        public void Tick(float dt)
        {
            if (_glintCount == 0 || _glintFx == null) return;
            _glintDue += dt * GlintRate * _legendaries;
            while (_glintDue >= 1f)
            {
                _glintDue -= 1f;
                ref var g = ref _glints[UnityEngine.Random.Range(0, _glintCount)];
                if (g.Pivot == null) continue;
                float size = g.Pivot.lossyScale.y;
                _emit.position = g.Pivot.TransformPoint(g.At + UnityEngine.Random.insideUnitSphere * g.Spread);
                _emit.velocity = new Vector3(0f, 0.05f * size, 0f);
                _emit.startSize = UnityEngine.Random.Range(0.1f, 0.17f) * size;
                _emit.startLifetime = UnityEngine.Random.Range(0.4f, 0.65f);
                _emit.startColor = GlintColor;
                _glintFx.Emit(_emit, 1);
            }
        }

        /// <summary>Lets the glints show in a still, where particle systems do not run by themselves.</summary>
        public void Prewarm()
        {
            if (_glintCount == 0 || _glintFx == null) return;
            // Two glints for each Legendary, a moment old so they are at their brightest.
            _glintDue = 0f;
            Tick(2f / GlintRate);
            _glintFx.Simulate(0.1f, true, false, false);
        }
    }
}
