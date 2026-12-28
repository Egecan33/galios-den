using System;
using System.Collections.Generic;
using GaliosDen.Core.Model;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>What a photograph shows (<see cref="CodexPhotos"/>).</summary>
    public enum PhotoKind
    {
        None,

        /// <summary>An enemy, whole.</summary>
        Enemy,

        /// <summary>An heir, whole, from a little to one side.</summary>
        Heir,

        /// <summary>An heir's face in its medallion, bareheaded where a helmet would hide it.</summary>
        Face,

        /// <summary>One item, loose, as the heir wears it.</summary>
        Gear,

        /// <summary>The shrine of the Armory.</summary>
        Shrine,

        /// <summary>A pack of the Armory, closed.</summary>
        Pack,
    }

    /// <summary>
    /// One thing to photograph and the key its picture is kept under. Everything
    /// that changes the picture is in the key, so two heirs who look alike share a
    /// photograph and a changed one asks for a new one. Building a subject
    /// allocates nothing: the tree makes one for every face it pans past.
    /// </summary>
    public readonly struct PhotoSubject
    {
        private PhotoSubject(PhotoKind kind, ulong key, bool large, Color tint, EnemyDefinition enemy = null, Heir heir = null,
            HeroClassId heroClass = HeroClassId.Knight, IReadOnlyList<GeneId> genes = null, GearLook gear = default, PackId pack = default)
        {
            Kind = kind;
            Large = large;
            Tint = tint;
            Enemy = enemy;
            Heir = heir;
            HeroClass = heroClass;
            Genes = genes;
            Gear = gear;
            Pack = pack;
            key = Mix(Mix(key, (ulong)kind), large ? 1ul : 0ul);
            Key = key == 0ul ? 1ul : key;
        }

        public PhotoKind Kind { get; }

        /// <summary>The cache key; 0 for no subject.</summary>
        public ulong Key { get; }

        /// <summary>True for a picture shown big: it takes four cells of the atlas instead of one.</summary>
        public bool Large { get; }

        /// <summary>The class colour behind a face, the rarity colour that lights an item.</summary>
        public Color Tint { get; }

        public EnemyDefinition Enemy { get; }

        public Heir Heir { get; }

        public HeroClassId HeroClass { get; }

        public IReadOnlyList<GeneId> Genes { get; }

        public GearLook Gear { get; }

        public PackId Pack { get; }

        public bool IsNone => Kind == PhotoKind.None;

        /// <summary>The heir to build for a <see cref="PhotoKind.Face"/>.</summary>
        internal HeroSpec Spec => SpecOf(Heir);

        /// <summary>How an heir's model is described, wherever a picture of one is taken.</summary>
        internal static HeroSpec SpecOf(Heir heir) => new HeroSpec(heir.Class, heir.Genes, heir.Look, null, AgeShown(heir));

        /// <summary>The age a picture shows: none before the first grey hair, then in steps of four years, so a family is not photographed anew every winter.</summary>
        internal static int AgeShown(Heir heir)
        {
            int age = HeroLooks.AgeOf(heir);
            return age <= HeroLooks.FirstGreyAge ? 0 : Mathf.Min(age, HeroLooks.GreyAge) / 4 * 4;
        }

        public static PhotoSubject Of(EnemyDefinition enemy, bool large = false) =>
            new PhotoSubject(PhotoKind.Enemy, Hash(Seed, enemy.Id), large, Color.white, enemy);

        /// <summary>The founder's look in <paramref name="heroClass"/>'s clothes with these genes: a Codex page about a gene or a class.</summary>
        public static PhotoSubject Of(HeroClassId heroClass, IReadOnlyList<GeneId> genes, bool large = false) =>
            new PhotoSubject(PhotoKind.Heir, Hash(Cloth(Mix(Seed, (ulong)heroClass)), genes), large, Color.white, heroClass: heroClass, genes: genes);

        public static PhotoSubject Of(CodexPicture picture, bool large = false)
        {
            switch (picture.Kind)
            {
                case CodexPictureKind.Enemy: return Of(picture.Enemy, large);
                case CodexPictureKind.Heir: return Of(picture.HeroClass, picture.Genes, large);
                case CodexPictureKind.Gear: return Of(new GearLook(picture.GearBase.Slot, picture.GearBase.ModelKey, picture.GearRarity, false, GearLook.ToneOf(picture.GearBase.Id)), large);
                default: throw new ArgumentException("Not a photo: " + picture.Kind, nameof(picture));
            }
        }

        public static PhotoSubject Face(Heir heir, bool large = false)
        {
            var look = heir.Look;
            ulong key = Mix(Seed, (ulong)heir.Class);
            key = Mix(key, (ulong)(uint)look.skinTone | (ulong)(uint)look.hairColor << 32);
            key = Mix(key, (ulong)(uint)look.hairStyle | (ulong)(uint)look.beard << 32);
            key = Mix(key, (ulong)(uint)look.eyeColor | (ulong)(uint)look.crestColor << 32);
            key = Mix(key, (ulong)AgeShown(heir));
            return new PhotoSubject(PhotoKind.Face, Hash(Cloth(key), heir.Genes), large, Wall(heir.Class), heir: heir);
        }

        public static PhotoSubject Of(GearItem item, bool large = false) => Of(GearLook.Of(item), large);

        public static PhotoSubject Of(GearLook look, bool large = false)
        {
            ulong key = Hash(Mix(Seed, (ulong)look.Slot), look.Key);
            key = Mix(key, (ulong)look.Rarity | (look.Broken ? 1ul << 8 : 0ul) | (look.Shiny ? 1ul << 9 : 0ul) | (ulong)look.Tone << 10);
            return new PhotoSubject(PhotoKind.Gear, key, large, look.Broken ? BrokenTint : GearLook.ColorOf(look.Rarity), gear: look);
        }

        /// <summary>The Armory's shrine, its fire lit.</summary>
        public static PhotoSubject Shrine(bool large = true) => new PhotoSubject(PhotoKind.Shrine, Seed, large, Palette.Torch);

        /// <summary>A pack, closed, in the light of the rarity it promises.</summary>
        public static PhotoSubject Of(PackInfo pack, bool large = false) =>
            new PhotoSubject(PhotoKind.Pack, Mix(Seed, (ulong)pack.Id), large, GearLook.ColorOf(pack.GuaranteeFloor), pack: pack.Id);

        /// <summary>The same subject in the other size.</summary>
        public PhotoSubject Sized(bool large) => large == Large || IsNone ? this
            : Kind == PhotoKind.Enemy ? Of(Enemy, large)
            : Kind == PhotoKind.Heir ? Of(HeroClass, Genes, large)
            : Kind == PhotoKind.Face ? Face(Heir, large)
            : Kind == PhotoKind.Shrine ? Shrine(large)
            : Kind == PhotoKind.Pack ? Of(PackCatalog.Get(Pack), large)
            : Of(Gear, large);

        /// <summary>The wall behind a face: the class colour, no darker than a lit wall, so a duelist's hat stands off it.</summary>
        private static Color Wall(HeroClassId heroClass)
        {
            var colour = HeroLooks.ClassColor(heroClass);
            float most = Mathf.Max(colour.r, colour.g, colour.b);
            return most >= 0.52f ? colour : new Color(colour.r * 0.52f / most, colour.g * 0.52f / most, colour.b * 0.52f / most);
        }

        /// <summary>A broken item stands in dull light, whatever its rarity.</summary>
        private static readonly Color BrokenTint = new Color(0.42f, 0.38f, 0.46f);

        private const ulong Seed = 14695981039346656037ul;

        /// <summary>The wardrobe's crest and cloak colour every heir of the house alike.</summary>
        private static ulong Cloth(ulong key)
        {
            key = Mix(key, HeroLooks.HouseCrest.HasValue ? Bits(HeroLooks.HouseCrest.Value) : 0ul);
            return Mix(key, HeroLooks.HouseCloth.HasValue ? Bits(HeroLooks.HouseCloth.Value) : 0ul);
        }

        private static ulong Bits(Color c)
        {
            Color32 b = c;
            return 1ul << 32 | (ulong)b.r << 16 | (ulong)b.g << 8 | b.b;
        }

        private static ulong Hash(ulong key, IReadOnlyList<GeneId> genes)
        {
            if (genes == null) return key;
            for (int i = 0; i < genes.Count; i++) key = Mix(key, (ulong)genes[i] + 1ul);
            return key;
        }

        private static ulong Hash(ulong key, string text)
        {
            for (int i = 0; i < text.Length; i++) key = Mix(key, text[i]);
            return key;
        }

        private static ulong Mix(ulong key, ulong value)
        {
            key = (key ^ value) * 0x9E3779B97F4A7C15ul;
            return key ^ key >> 32;
        }
    }
}
