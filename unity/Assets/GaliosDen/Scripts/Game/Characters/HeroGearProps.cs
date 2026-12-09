using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What the hero factory does for gear: it measures a finished heir for
    /// the gear it will wear, and builds a loose item for the Armory, the
    /// shrine and the floor.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        /// <summary>The colour of the wooden form a loose sandal or wrap is shown on.</summary>
        private static readonly Color PropForm = Palette.Hex(0xC9A87C);

        /// <summary>The measurements gear is cut to, taken before the build's frame is thrown away.</summary>
        private static HeroFit Fit(Frame f, bool mirrored)
        {
            var heroClass = f.Spec.HeroClass;
            bool hipTaken = false;
            for (int i = 0; i < f.Placed.Count; i++)
            {
                if (f.Placed[i].Slot == Slot.BeltRight) hipTaken = true;
            }

            return new HeroFit
            {
                Class = heroClass,
                Mirrored = mirrored,
                Hip = f.Hip,
                LegX = f.LegX,
                LegT = f.LegT,
                TorsoW = f.TorsoW,
                TorsoD = f.TorsoD,
                ShoulderX = f.ShoulderX,
                ShoulderY = f.ShoulderY,
                ArmT = f.ArmT,
                ArmLen = f.ArmLen,
                // The bard's puffed sleeve is as wide on a thin arm as on a thick one.
                Sleeve = Mathf.Max(f.ArmT * 1.5f, heroClass == HeroClassId.Bard ? 0.3f : 0f),
                NeckY = f.NeckY,
                BeltY = f.BeltY,
                BeltRx = f.BeltRx,
                BeltRz = f.BeltRz,
                Belly = f.Belly,
                Hand = f.HandSize * f.T.Hands,
                FootPitch = f.T.Gait == Gait.Float ? 50f : f.T.Gait == Gait.Tiptoe ? 30f : 0f,
                Reach = f.TipPivot != null ? Mathf.Abs(f.TipPivot.localPosition.z) : 1.1f,
                DownGrip = heroClass == HeroClassId.Brute || heroClass == HeroClassId.Alchemist,
                ClassHelmet = f.Gear == Headgear.Helmet,
                Shaved = f.Style == HairStyle.Shaved,
                HipTaken = hipTaken,
                Skin = f.Skin,
                Hair = f.Hair,
                Root = f.Rig.transform,
                Body = f.Body,
                Head = f.Head,
                WeaponArm = f.WeaponArm,
                OffArm = f.OffArm,
                WeaponHand = f.WeaponHand,
                Weapon = f.SparkPivot != null ? f.SparkPivot.parent : null,
                LeftLeg = f.Rig.leftLeg,
                RightLeg = f.Rig.rightLeg,
            };
        }

        /// <summary>The few sparks a Legendary throws, for an heir with no glowing particles of its own.</summary>
        internal static ParticleSystem GlintSystem(Transform parent, GameArt art)
        {
            var ps = Particles(parent, "GearGlints", art.glowAdditive, 16);
            FadeAndShrink(ps);
            return ps;
        }

        /// <summary>A cyan copy of a weapon's mesh for the Echo Blade's afterimage.</summary>
        internal static Mesh EchoMesh(Mesh source)
        {
            var mesh = Object.Instantiate(source);
            mesh.name = "EchoBlade";
            var colors = mesh.colors;
            var uv = new Vector2[colors.Length];
            var cyan = new Color(0.45f, 0.95f, 1f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                var c = colors[i];
                colors[i] = Color.Lerp(new Color(c.r, c.g, c.b, 1f), cyan, 0.75f) * 0.55f;
                uv[i] = new Vector2(0.5f, 0.5f);
            }

            mesh.colors = colors;
            mesh.uv = uv;
            return mesh;
        }

        /// <summary>
        /// A loose model of one item for a card, the shrine or the floor: the
        /// same shapes, trim, glow and broken look the hero wears, baked to
        /// one renderer, centred on its own origin with its longest side one
        /// unit. It faces +Z as a hero does; a weapon stands on its pommel.
        /// </summary>
        public GameObject BuildGearProp(Transform parent, GearItem item) => BuildGearProp(parent, GearLook.Of(item));

        /// <summary>The same from a look, for an item that is not at hand.</summary>
        public GameObject BuildGearProp(Transform parent, GearLook look)
        {
            var go = new GameObject("GearProp_" + look.Key);
            go.transform.SetParent(parent, false);

            // A bare frame of pivots stands in for the hero while the item is drawn, then goes.
            var stand = PropPivot(go.transform, "Stand", Vector3.zero);
            if (look.Slot == GearSlot.Weapon) stand.localRotation = Quaternion.Euler(0, 0, -24) * Quaternion.Euler(-90, 0, 0);
            else if (look.Slot == GearSlot.Ring) stand.localRotation = Quaternion.Euler(-58, 0, 0) * Quaternion.Euler(0, -90, 0);
            var fit = new HeroFit { Prop = true, Shaved = true, Skin = PropForm, Root = stand };
            fit.Body = PropPivot(stand, "Body", new Vector3(0, fit.Hip, 0));
            fit.Head = PropPivot(fit.Body, "Head", new Vector3(0, fit.NeckY, 0));
            fit.WeaponArm = PropPivot(fit.Body, "WeaponArm", new Vector3(fit.ShoulderX, fit.ShoulderY, 0));
            fit.OffArm = PropPivot(fit.Body, "OffArm", new Vector3(-fit.ShoulderX, fit.ShoulderY, 0));
            fit.WeaponHand = PropPivot(fit.WeaponArm, "Hand", new Vector3(0, -2f * fit.ArmLen - 0.03f, 0));
            fit.Weapon = PropPivot(fit.WeaponHand, "Weapon", Vector3.zero);
            fit.LeftLeg = PropPivot(stand, "LeftLeg", new Vector3(-fit.LegX, fit.Hip, 0));
            fit.RightLeg = PropPivot(stand, "RightLeg", new Vector3(fit.LegX, fit.Hip, 0));

            var build = new GearBuild(fit);
            build.Begin(look);
            HeroGearForge.Build(build);
            var renderers = build.Kit.Bake(go.transform, new HashSet<Transform>(), _kit.Art.toonBaked, false);
            Object.DestroyImmediate(stand.gameObject);

            for (int i = 0; i < renderers.Count; i++)
            {
                var baked = renderers[i].transform;
                var bounds = baked.GetComponent<MeshFilter>().sharedMesh.bounds;
                float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                float scale = longest > 0.0001f ? 1f / longest : 1f;
                baked.localScale = Vector3.one * scale;
                baked.localPosition = -bounds.center * scale;
            }

            return go;
        }

        private static Transform PropPivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }
    }
}
