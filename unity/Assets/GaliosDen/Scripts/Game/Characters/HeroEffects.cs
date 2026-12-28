using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The parts of a hero that are not baked into the toon meshes because
    /// they fade, glow, billboard or float: the Haunted parent's ghost, the
    /// gene particle streams (embers, steam, wisps, petals… all sharing two
    /// particle systems), the lantern's halo, the Echo Blade's afterimage, an
    /// aura for the ghostly and for combos, the alchemist's still puffs, and
    /// the material tint and rim light some genes put on the whole body.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static readonly Color GhostTint = Palette.Hex(0xBFE6FF);

        /// <summary>The Haunted companion's pale violet.</summary>
        private static readonly Color GhostPale = Palette.Hex(0xC3AFDC);

        /// <summary>Every heir's edge light: warm, whatever colour the biome lights the rest of the world's rims with.</summary>
        internal static readonly Color HeroRim = Palette.Hex(0xFFAE68);

        private const float HeroRimStrength = 0.55f;
        private static readonly Vector3 GhostLight = new Vector3(-0.4f, 0.8f, -0.45f);

        /// <summary>Where the ghost floats, beside the off shoulder in rig space (the other shoulder when mirrored).</summary>
        private static readonly Vector3 GhostPlace = new Vector3(-0.84f, 1.25f, -0.05f);
        private const float GhostScale = 0.66f;

        /// <summary>Renderers a crowded heir may use (three genes and a combo); optional glows give way first.</summary>
        internal const int RendererBudget = 16;

        /// <summary>At most this many particle streams per hero; builders' own streams come first.</summary>
        private const int MaxStreams = 6;

        private static readonly int ColorId2 = Shader.PropertyToID("_Color");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");
        private static readonly int RimColorId = Shader.PropertyToID("_GD_RimColor");

        private void Extras(Frame f, HeroModel model, bool mirrored)
        {
            var art = _kit.Art;
            model.Anchors(f.SparkPivot, f.TipPivot, f.ShieldPivot, f.ThrowPivot, f.CastPivot);
            if (f.Floaters.Count > 0) model.SetFloaters(f.Floaters.ToArray());

            // The renderer budget: what is baked, the blob shadow still to come, then the extras a gene cannot do
            // without (the ghost, the echo, the particle systems, the still); the glows only where there is room.
            bool haunted = f.Has(GeneId.Haunted);
            bool echo = f.Has(GeneId.EchoBlade);
            bool still = f.Spec.HeroClass == HeroClassId.Alchemist;
            bool soft = haunted;
            bool glow = false;
            for (int i = 0; i < f.Emitters.Count; i++)
            {
                if (f.Emitters[i].Glow) glow = true;
                else soft = true;
            }

            int used = f.Rig.GetComponentsInChildren<Renderer>(true).Length + 1;
            int room = RendererBudget - used - (haunted ? 1 : 0) - (echo ? 1 : 0) - (still ? 1 : 0) - (soft ? 1 : 0) - (glow ? 1 : 0);
            if (room < 0 && soft && glow)
            {
                // Crowded: every stream shares the soft system.
                for (int i = 0; i < f.Emitters.Count; i++)
                {
                    var e = f.Emitters[i];
                    e.Glow = false;
                    f.Emitters[i] = e;
                }

                room++;
            }

            // The blade's arc comes before the glows: every stroke needs it, and it is drawn only while one runs through.
            bool arc = room-- > 0;
            bool lanternHalo = f.Lantern != null && room-- > 0;
            bool aura = (f.T.AuraColor.HasValue || f.Has(GeneId.GhostTouched)) && room-- > 0;
            bool ghostHalo = haunted && room-- > 0;

            if (arc) model.SetTrail(art.glowAdditive, ArcColor(f.Spec.HeroClass));
            if (haunted) Ghost(f, model, art, mirrored, ghostHalo);
            if (f.Lantern != null) LanternGlow(f, model, art, lanternHalo);
            if (echo) Echo(f, model, art);
            if (aura) Aura(f, model, art, f.T.AuraColor ?? Palette.Hex(0xBFE0FF), f.T.AuraColor.HasValue ? 0.34f : 0.3f);
            if (still) model.SetStill(StillPuffs(f, art));
            Streams(f, model, art);
            Material(f, model);
        }

        /// <summary>The arc of a plain blade: thin light in the weapon's own colour. The wardrobe's trails are brighter.</summary>
        private static Color ArcColor(HeroClassId heroClass)
        {
            switch (heroClass)
            {
                case HeroClassId.Duelist: return Palette.Hex(0xD6E4FF).WithAlpha(0.85f);
                case HeroClassId.Brute: return Palette.Hex(0xFFC890).WithAlpha(0.85f);
                case HeroClassId.Alchemist: return Palette.Hex(0x8FF0E2).WithAlpha(0.8f);
                default: return Palette.Hex(0xFFE2B8).WithAlpha(0.85f);
            }
        }

        // ---------- Particle streams ----------

        /// <summary>Adds a builder's own stream (a candle flame, pipe smoke, drips), capped per hero.</summary>
        private static void AddFx(Frame f, FxEmitter e)
        {
            if (f.Emitters.Count >= MaxStreams) return;
            f.Emitters.Add(e);
        }

        /// <summary>The default stream of every flag the composed genes carry, from the place that flag belongs.</summary>
        private static void DefaultStreams(Frame f, Fx fx)
        {
            if (fx == Fx.None) return;
            var root = f.Rig.transform;
            var body = f.Body;
            var head = f.Head;
            float w = f.TorsoW;
            float d = f.TorsoD;
            bool lucky = f.Has(GeneId.Lucky) && !f.Has(GeneId.Showboat) && !f.Has(GeneId.Prodigy);
            bool goldGlint = f.Has(GeneId.Magpie) || f.T.Dye == Dye.Gilded || f.T.Dye == Dye.Treasure;

            if ((fx & Fx.Flames) != 0)
                AddFx(f, Stream(head, new Vector3(0, f.HeadTop, -0.03f), new Vector3(0.2f, 0.03f, 0.2f), new Vector3(0, 0.8f, 0), new Vector3(0.1f, 0.2f, 0.1f), new Color(1f, 0.6f, 0.2f, 1f), 0.13f, 0.5f, 10f, true));
            if ((fx & Fx.Embers) != 0)
                AddFx(f, Stream(body, new Vector3(0, f.ShoulderY, 0), new Vector3(w * 0.5f, 0.25f, d * 0.4f), new Vector3(0, 0.5f, 0), new Vector3(0.15f, 0.2f, 0.15f), new Color(1f, 0.55f, 0.15f, 1f), 0.05f, 1f, 7f, true));
            if ((fx & Fx.Steam) != 0)
            {
                // Three puffs at a time rising off a hot head, above the plume and toward the shield side.
                float top = f.HeadTop + (f.Gear == Headgear.Helmet && !f.PlumeOff ? 0.3f : 0.1f);
                AddFx(f, Stream(head, new Vector3(-0.08f, top, -0.06f), new Vector3(0.08f, 0.03f, 0.04f), new Vector3(0, 0.42f, 0), new Vector3(0.08f, 0.06f, 0.05f),
                    new Color(0.93f, 0.9f, 0.96f, 0.85f), 0.22f, 1f, 3f, false));
            }

            if ((fx & Fx.Wisps) != 0)
                AddFx(f, Stream(root, new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.12f, 0.32f), new Vector3(0, 0.28f, 0), new Vector3(0.1f, 0.05f, 0.1f), new Color(0.75f, 0.9f, 1f, 0.5f), 0.22f, 1.6f, 4f, false));
            if ((fx & Fx.Mist) != 0)
                AddFx(f, Stream(root, new Vector3(0, 0.25f, 0), new Vector3(0.36f, 0.2f, 0.3f), new Vector3(0, 0.2f, 0), new Vector3(0.1f, 0.05f, 0.1f), new Color(0.62f, 0.35f, 0.92f, 0.5f), 0.26f, 1.6f, 4f, false));
            if ((fx & Fx.Fog) != 0)
                AddFx(f, Stream(root, new Vector3(0, 0.12f, 0), new Vector3(0.55f, 0.05f, 0.45f), new Vector3(0, 0.05f, 0), new Vector3(0.15f, 0.03f, 0.15f), new Color(0.84f, 0.87f, 0.92f, 0.5f), 0.42f, 2.4f, 5f, false));
            if ((fx & Fx.Sparkle) != 0)
                AddFx(f, Stream(body, new Vector3(0, 0.45f, 0), new Vector3(w * 0.75f, 0.6f, d * 0.7f), new Vector3(0, 0.1f, 0), new Vector3(0.1f, 0.1f, 0.1f), lucky ? new Color(0.55f, 1f, 0.5f, 1f) : new Color(1f, 0.9f, 0.5f, 1f), 0.06f, 0.6f, 5f, true));
            if ((fx & Fx.Glint) != 0)
                AddFx(f, Stream(body, new Vector3(0, 0.45f, 0), new Vector3(w * 0.6f, 0.5f, d * 0.6f), Vector3.zero, new Vector3(0.02f, 0.02f, 0.02f), goldGlint ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(0.8f, 0.95f, 1f, 1f), 0.08f, 0.35f, 3f, true));
            if ((fx & Fx.Notes) != 0)
                AddFx(f, Stream(head, new Vector3(0, 0.3f, -0.1f), new Vector3(0.3f, 0.1f, 0.2f), new Vector3(0, 0.35f, -0.05f), new Vector3(0.15f, 0.05f, 0.1f), new Color(1f, 0.85f, 0.4f, 1f), 0.08f, 1.6f, 2.5f, true));
            if ((fx & Fx.Hearts) != 0)
                AddFx(f, Stream(head, new Vector3(0, 0.35f, 0), new Vector3(0.3f, 0.1f, 0.2f), new Vector3(0, 0.35f, 0), new Vector3(0.1f, 0.05f, 0.1f), new Color(1f, 0.45f, 0.65f, 1f), 0.08f, 1.4f, 2.2f, true));
            if ((fx & Fx.Coins) != 0)
                AddFx(f, Stream(body, new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.2f, 0.2f), new Vector3(0, 0.5f, 0), new Vector3(0.2f, 0.1f, 0.2f), new Color(1f, 0.82f, 0.25f, 1f), 0.06f, 0.8f, 3f, true));
            if ((fx & Fx.Sweat) != 0)
            {
                var sweat = Stream(head, new Vector3(0.2f, 0.28f, 0.1f), new Vector3(0.02f, 0.02f, 0.02f), new Vector3(0, -0.4f, 0), new Vector3(0.05f, 0.05f, 0.05f), new Color(0.75f, 0.93f, 1f, 0.9f), 0.045f, 0.6f, 2f, true);
                sweat.Sides = true;
                AddFx(f, sweat);
            }

            if ((fx & Fx.Bubbles) != 0)
                AddFx(f, Stream(head, new Vector3(0, 0.0f, 0.25f), new Vector3(0.06f, 0.03f, 0.02f), new Vector3(0, 0.4f, 0.1f), new Vector3(0.1f, 0.1f, 0.05f), new Color(0.6f, 0.9f, 0.5f, 0.7f), 0.07f, 1.2f, 2.5f, false));
            if ((fx & Fx.Petals) != 0)
                AddFx(f, Stream(body, new Vector3(0, 0.6f, 0), new Vector3(0.4f, 0.3f, 0.3f), new Vector3(0, -0.15f, -0.05f), new Vector3(0.15f, 0.05f, 0.15f), new Color(1f, 0.55f, 0.75f, 0.9f), 0.07f, 2f, 2.5f, false));
            if ((fx & Fx.Leaves) != 0)
                AddFx(f, Stream(head, new Vector3(0, f.HeadTop + 0.2f, 0), new Vector3(0.2f, 0.05f, 0.2f), new Vector3(0, -0.2f, -0.05f), new Vector3(0.15f, 0.05f, 0.15f), new Color(0.45f, 0.85f, 0.35f, 0.9f), 0.07f, 1.8f, 2f, false));
            if ((fx & Fx.Feathers) != 0)
                AddFx(f, Stream(root, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.1f, 0.25f), new Vector3(0, -0.1f, -0.1f), new Vector3(0.15f, 0.05f, 0.15f), new Color(0.92f, 0.96f, 1f, 0.9f), 0.08f, 1.6f, 1.5f, false));
            if ((fx & Fx.Pebbles) != 0)
            {
                var pebbles = Stream(body, new Vector3(f.ShoulderX, f.ShoulderY + 0.1f, 0), new Vector3(0.08f, 0.04f, 0.12f), new Vector3(0, -0.6f, 0), new Vector3(0.1f, 0.1f, 0.1f), new Color(0.6f, 0.58f, 0.65f, 1f), 0.06f, 0.7f, 1.5f, false);
                pebbles.Sides = true;
                AddFx(f, pebbles);
            }

            if ((fx & Fx.Dust) != 0)
            {
                var dust = Stream(root, new Vector3(f.LegX, 0.04f, 0.05f), new Vector3(0.06f, 0.02f, 0.12f), new Vector3(0, 0.15f, 0), new Vector3(0.25f, 0.05f, 0.2f), new Color(0.75f, 0.68f, 0.58f, 0.5f), 0.17f, 0.9f, 3f, false);
                dust.Sides = true;
                AddFx(f, dust);
            }
        }

        private static FxEmitter Stream(Transform anchor, Vector3 offset, Vector3 spread, Vector3 velocity, Vector3 jitter, Color color, float size, float life, float rate, bool glow) =>
            new FxEmitter
            {
                Anchor = anchor, Offset = offset, Spread = spread, Velocity = velocity, Jitter = jitter, Color = color, Size = size, Life = life, Rate = rate, Glow = glow,
            };

        /// <summary>Tone-Deaf: sour notes, dull green and wobbling, from the mouth.</summary>
        private static void SourNotes(Frame f)
        {
            AddFx(f, Stream(f.Head, new Vector3(0.05f, 0.0f, 0.28f), new Vector3(0.04f, 0.02f, 0.02f), new Vector3(0.1f, 0.3f, 0.15f), new Vector3(0.2f, 0.1f, 0.1f),
                new Color(0.62f, 0.7f, 0.35f, 1f), 0.08f, 1.3f, 2f, false));
        }

        /// <summary>One soft and one glowing particle system shared by every stream of the hero; each exists only when used.</summary>
        private static void Streams(Frame f, HeroModel model, GameArt art)
        {
            if (f.Emitters.Count == 0) return;
            bool soft = false;
            bool glow = false;
            for (int i = 0; i < f.Emitters.Count; i++)
            {
                if (f.Emitters[i].Glow) glow = true;
                else soft = true;
            }

            ParticleSystem softSystem = null;
            ParticleSystem glowSystem = null;
            if (soft)
            {
                softSystem = Particles(f.Rig.transform, "FxSoft", art.glowAlpha, 90);
                var size = softSystem.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
                FadeOnly(softSystem);
                softSystem.Play();
            }

            if (glow)
            {
                glowSystem = Particles(f.Rig.transform, "FxGlow", art.glowAdditive, 70);
                FadeAndShrink(glowSystem);
                glowSystem.Play();
            }

            model.SetFx(f.Emitters.ToArray(), softSystem, glowSystem);
        }

        /// <summary>
        /// The shared warm edge light on every baked part, stronger where a
        /// gene asks (glass); and the genes that change what the body is made
        /// of: a glassy or ghostly tint.
        /// </summary>
        private static void Material(Frame f, HeroModel model)
        {
            var tint = f.T.Tint;
            float rim = Mathf.Max(HeroRimStrength, f.T.Rim);
            bool tinted = tint.r < 0.999f || tint.g < 0.999f || tint.b < 0.999f;
            var block = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<BakedMesh>() == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(RimId)) continue;
                r.GetPropertyBlock(block);
                if (tinted) block.SetColor(ColorId2, tint);
                block.SetFloat(RimId, rim);
                block.SetColor(RimColorId, HeroRim);
                r.SetPropertyBlock(block);
            }
        }

        // ---------- Ghost ----------

        /// <summary>
        /// The parent watches over the heir: a small companion built from pale
        /// translucent spheres (a round head with the parent's hair and beard
        /// in ghost colours, a body, two small hands, a tail of shrinking
        /// spheres), floating beside the off shoulder, clear of the weapon.
        /// Without a parent look the ghost is an older take on the heir.
        /// </summary>
        private static void Ghost(Frame f, HeroModel model, GameArt art, bool mirrored, bool withHalo)
        {
            var look = f.Spec.ParentLook ?? f.Spec.Look;
            bool elder = !f.Spec.ParentLook.HasValue;
            var root = new GameObject("Ghost").transform;
            root.SetParent(f.Rig.transform, false);
            var place = GhostPlace;
            if (mirrored) place.x = -place.x;
            root.localPosition = place;
            root.localScale = Vector3.one * GhostScale;

            var k = new HeroKit();
            const float a = 0.58f;
            var pale = new Color(GhostPale.r, GhostPale.g, GhostPale.b, a);
            var light = Ghostly(GhostPale, 0f, a);
            light = Color.Lerp(light, new Color(1f, 1f, 1f, a), 0.3f);
            var hair = Ghostly(elder ? Color.Lerp(HeroLooks.Hair(look), HeroLooks.GreyHair, 0.6f) : HeroLooks.Hair(look), 0.72f, a);
            var eye = new Color(0.32f, 0.26f, 0.48f, 0.9f);

            // Body and a tail of shrinking spheres.
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0, -0.1f, 0), new Vector3(0.46f, 0.52f, 0.42f), pale);
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0.03f, -0.42f, -0.03f), new Vector3(0.3f, 0.3f, 0.28f), new Color(pale.r, pale.g, pale.b, a * 0.8f));
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0.07f, -0.62f, -0.06f), Vector3.one * 0.19f, new Color(pale.r, pale.g, pale.b, a * 0.6f));
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0.1f, -0.76f, -0.08f), Vector3.one * 0.11f, new Color(pale.r, pale.g, pale.b, a * 0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0.27f * s, -0.02f, 0.05f), Vector3.one * 0.16f, light);
            }

            // Head: a round pale face, two soft eyes, the parent's hair over it.
            k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.36f, 0), Vector3.one * 0.5f, light);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0.1f * s, 0.36f, 0.215f), new Vector3(0.08f, 0.1f, 0.05f), eye);
            }

            var style = HeroLooks.Style(look);
            if (style != HairStyle.Shaved)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.47f, -0.05f), new Vector3(0.53f, 0.4f, 0.5f), hair);
                if (style == HairStyle.Long || style == HairStyle.Braids)
                    k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.24f, -0.2f), new Vector3(0.44f, 0.36f, 0.18f), hair);
                if (style == HairStyle.Ponytail)
                    k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.36f, -0.3f), new Vector3(0.15f, 0.22f, 0.15f), hair);
                if (style == HairStyle.Curly)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i / 6f * Mathf.PI * 2f;
                        k.Shape(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(ang) * 0.24f, 0.5f, -0.06f + Mathf.Sin(ang) * 0.2f), Vector3.one * 0.18f, hair);
                    }
                }
            }

            var beard = elder ? BeardStyle.Full : HeroLooks.Beard(look);
            if (beard == BeardStyle.Full || beard == BeardStyle.Long)
            {
                k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.22f, 0.1f), new Vector3(0.38f, 0.28f, 0.34f), hair);
                if (beard == BeardStyle.Long) k.Shape(root, PrimitiveType.Sphere, new Vector3(0, 0.07f, 0.15f), new Vector3(0.22f, 0.26f, 0.18f), hair);
            }

            var body = k.BakeTranslucent(root, art.glowAlpha, GhostLight);

            // A soft halo behind it; the wisps falling off the tail share the hero's soft stream.
            var halo = withHalo ? Billboard(root, "GhostHalo", new Vector3(0, 0.0f, -0.1f), 1.9f, art.glowAlpha) : null;
            var haloColor = new Color(GhostPale.r, GhostPale.g, GhostPale.b, 0.28f);
            var trail = Stream(root, new Vector3(0.1f, -0.82f, -0.08f), new Vector3(0.06f, 0.06f, 0.06f), new Vector3(0, 0.1f, 0), new Vector3(0.1f, 0.05f, 0.1f),
                new Color(GhostPale.r, GhostPale.g, GhostPale.b, 0.45f), 0.14f, 1.1f, 6f, false);
            f.Emitters.Insert(0, trail);

            model.SetGhost(root, body, halo, halo != null ? halo.GetComponent<Renderer>() : null, haloColor, null);
        }

        private static Color Ghostly(Color c, float pull, float alpha)
        {
            var g = Color.Lerp(c, GhostTint, pull);
            g.a = alpha;
            return g;
        }

        // ---------- Still, lantern, echo, aura ----------

        private static ParticleSystem StillPuffs(Frame f, GameArt art)
        {
            var ps = Particles(f.Body, "StillPuffs", art.glowAlpha, 12);
            ps.transform.localPosition = f.StillTop;
            var main = ps.main;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.35f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.85f, 1f, 0.9f, 0.6f);
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            FadeOnly(ps);
            return ps;
        }

        private static void LanternGlow(Frame f, HeroModel model, GameArt art, bool withHalo)
        {
            var baked = f.Lantern.Find("Baked");
            if (baked == null) return;
            var halo = withHalo ? Billboard(f.Lantern, "LanternHalo", new Vector3(0, -0.22f, 0), 0.34f, art.glowAdditive) : null;
            var c = f.LampColor;
            model.SetLantern(baked.GetComponent<Renderer>(), halo, halo != null ? halo.GetComponent<Renderer>() : null, new Color(c.r, c.g * 0.9f, c.b * 0.6f, 0.7f));
        }

        /// <summary>Echo Blade: a cyan copy of the weapon that trails it a moment behind.</summary>
        private static void Echo(Frame f, HeroModel model, GameArt art)
        {
            var weapon = f.SparkPivot != null ? f.SparkPivot.parent : null;
            var baked = weapon != null ? weapon.Find("Baked") : null;
            if (baked == null) return;
            var mesh = EchoMesh(baked.GetComponent<MeshFilter>().sharedMesh);
            var go = new GameObject("Echo");
            go.transform.SetParent(f.Rig.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = art.glowAdditive;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            go.AddComponent<BakedMesh>().Mesh = mesh;
            model.SetEcho(go.transform, weapon);
        }

        /// <summary>A glow behind the body that breathes slowly: Ghost-Touched's pale one, or a combo's own colour.</summary>
        private static void Aura(Frame f, HeroModel model, GameArt art, Color color, float alpha)
        {
            // Centred in the body, so the body hides its middle from either side and only a rim shows; small and faint enough to see the enemy through.
            var halo = Billboard(f.Rig.transform, "Aura", new Vector3(0, f.Hip + f.T.Hover + 0.5f, 0f), 2.0f, art.glowAlpha);
            model.SetAura(halo, halo.GetComponent<Renderer>(), new Color(color.r, color.g, color.b, alpha));
        }

        // ---------- Helpers ----------

        private static Transform Billboard(Transform parent, string name, Vector3 position, float size, Material material)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            return t;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void FadeOnly(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        private static void FadeAndShrink(ParticleSystem ps)
        {
            FadeOnly(ps);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.2f));
        }
    }
}
