using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Enemies built from heirs: the Fallen Kin (a dead ancestor's shade) and
    /// the Mirror Shade (the current heir, reflected in glass). Both come from
    /// the hero factory's public <c>BuildShade</c>, so they keep the class
    /// silhouette, the genes and the looks and every combat clip, and are then
    /// washed and dressed here.
    /// </summary>
    public sealed partial class EnemyModels
    {
        /// <summary>The Fallen Kin's wash: cold and pale, the class colours still showing through.</summary>
        public static readonly Color KinTint = new Color(0.66f, 0.68f, 1f, 1f);

        /// <summary>The Mirror Shade's glass: silvered and cool, lit from within.</summary>
        public static readonly Color GlassTint = new Color(0.82f, 0.88f, 1.08f, 1f);

        // A resting flash washes both toward a pale colour: it lifts the darks
        // and greys the hues, which a multiplying tint alone cannot do. The
        // glass veil is heavier, so the echo reads see-through pale next to the
        // hero it copies.
        private const float KinVeil = 0.3f;
        private static readonly Color KinVeilColor = new Color(0.62f, 0.72f, 1f, 1f);
        private const float GlassVeil = 0.36f;
        private static readonly Color GlassVeilColor = new Color(0.84f, 0.88f, 1f, 1f);

        /// <summary>
        /// A fallen heir as an enemy: same class model and genes, ghost-tinted,
        /// with a cold glow behind and wisps rising off it. Recognisable first,
        /// ghostly second: the tint keeps hue and the class outline is untouched.
        /// </summary>
        public CharacterRig FallenKin(Transform parent, HeroSpec spec)
        {
            var model = _cast.Heroes.BuildShade(parent, spec);
            var rig = model.Rig;
            Wash(rig.transform, KinTint, 0.32f, 0.95f);
            rig.restFlash = KinVeil;
            rig.restFlashColor = KinVeilColor;

            var life = rig.gameObject.AddComponent<EnemyLife>();
            float hip = rig.focus != null ? rig.focus.localPosition.y : 1.1f;
            var aura = Glow(rig.transform, new Vector3(0, hip + 0.05f, -0.3f), 2.4f, new Color(0.55f, 0.6f, 1f, 0.3f), "Halo", false);
            life.Halo(aura.transform, aura, new Color(0.55f, 0.6f, 1f, 0.3f), 0.25f, 0.4f);
            var mist = Glow(rig.transform, new Vector3(0, 0.05f, 0), 1.6f, new Color(0.6f, 0.65f, 1f, 0.35f), "Halo");
            mist.transform.localEulerAngles = new Vector3(90, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                var wisp = Glow(rig.transform, new Vector3(-0.25f + i * 0.25f, 0.15f + i * 0.1f, 0.05f * i), 0.22f, new Color(0.7f, 0.75f, 1f, 0.65f), "Halo");
                life.Rise(wisp.transform, 1.3f, 0.45f, i * 0.33f);
                life.Halo(wisp.transform, wisp, new Color(0.7f, 0.75f, 1f, 0.65f), 0f, 0f);
            }

            life.Seal();
            rig.RefreshRenderers();
            return rig;
        }

        /// <summary>
        /// The current heir, reflected: the same class, looks and genes with the
        /// hands swapped (a mirror image holds the weapon in the other hand),
        /// silvered glass with a bright rim, mirror shards turning round it.
        /// </summary>
        private CharacterRig MirrorShade(Transform parent, HeroSpec subject)
        {
            var genes = new List<GeneId>();
            if (subject.Genes != null) genes.AddRange(subject.Genes);
            if (!genes.Remove(GeneId.MirrorHanded)) genes.Add(GeneId.MirrorHanded);
            var reflected = new HeroSpec(subject.HeroClass, genes, subject.Look, subject.ParentLook);

            var model = _cast.Heroes.BuildShade(parent, reflected);
            var rig = model.Rig;
            rig.name = "MirrorShade";
            Wash(rig.transform, GlassTint, 0.5f, 1f);
            rig.restFlash = GlassVeil;
            rig.restFlashColor = GlassVeilColor;

            // Shards of the mirror it stepped out of, turning slowly round it.
            var f = new Frame { Rig = rig, Kit = new EnemyKit(), Life = rig.gameObject.AddComponent<EnemyLife>() };
            var orbit = Part(f, rig.transform, "Shards", new Vector3(0, 1.05f, 0));
            var glass = Hex(0xCFE0FF);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var at = new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(i * 2.1f) * 0.35f, Mathf.Sin(a) * 0.5f);
                f.Kit.Custom(orbit, ShapeMeshes.Shard, at, new Vector3(0.12f, 0.26f, 0.03f), i % 2 == 0 ? glass : Hex(0x9FB4FF),
                    new Vector3(i * 37f, i * 71f, i * 23f), 0.9f);
            }

            f.Kit.Bake(rig.transform, f.Groups, _kit.Art.toonBaked);
            f.Life.Spin(orbit, new Vector3(0, 24f, 0));
            var halo = Glow(rig.transform, new Vector3(0, 1.1f, -0.3f), 2.3f, new Color(0.65f, 0.78f, 1f, 0.32f), "Halo");
            f.Life.Halo(halo.transform, halo, new Color(0.65f, 0.78f, 1f, 0.32f), 0.2f, 0.6f);
            // A pale glass sheen over the front of the body, breathing: the echo looks lit through.
            var sheen = Glow(rig.transform, new Vector3(0, 1.0f, -0.42f), 1.5f, new Color(0.75f, 0.82f, 1f, 0.22f), "Halo");
            f.Life.Halo(sheen.transform, sheen, new Color(0.75f, 0.82f, 1f, 0.22f), 0.3f, 0.9f);
            f.Life.Seal();
            rig.RefreshRenderers();
            return rig;
        }
    }
}
