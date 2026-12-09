using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What the four later elite traits look like on the enemy itself, so the
    /// trait can be read without the HUD: a Warded elite is circled by
    /// turning runes, a Frenzied one carries horns of flame that flare when
    /// the frenzy starts, a Thieving one has a coin spinning over its head
    /// and a Deathless one a small skull that crumbles once it has got up.
    /// The mark rides the actor, not the rig, so it neither flashes with a
    /// hit nor flies off with the pieces.
    /// </summary>
    public sealed class EliteMark : MonoBehaviour
    {
        private const string PartName = "Halo";

        private CharacterRig _rig;
        private Transform _spin;
        private Transform[] _parts;
        private Vector3[] _rest;
        private float _height;
        private float _reach;
        private float _pulse;
        private float _flare;
        private bool _spent;
        private float _fade = 1f;

        public EliteTrait Trait { get; private set; }

        /// <summary>True once the mark has been used up (a Deathless elite that has risen).</summary>
        public bool Spent => _spent;

        /// <summary>The traits that wear a mark; the first five are told by the outline and the HUD alone.</summary>
        public static bool Has(EliteTrait trait) =>
            trait == EliteTrait.Warded || trait == EliteTrait.Frenzied || trait == EliteTrait.Thieving || trait == EliteTrait.Deathless;

        /// <summary>The colour of the trait's mark and aura.</summary>
        public static Color ColorOf(EliteTrait trait)
        {
            switch (trait)
            {
                case EliteTrait.Warded: return Palette.Hex(0x3CCFC4);
                case EliteTrait.Frenzied: return Palette.Heavy;
                case EliteTrait.Thieving: return Palette.Gold;
                case EliteTrait.Deathless: return Palette.Hex(0xB9F2C4);
                default: return Palette.Gold;
            }
        }

        /// <summary>Builds the trait's mark on <paramref name="enemy"/>; null for a trait without one or an enemy already gone.</summary>
        public static EliteMark Attach(EnemyView enemy, EliteTrait trait, GameArt art)
        {
            if (enemy == null || art == null || !Has(trait) || !enemy.Alive) return null;
            var holder = new GameObject("EliteMark").transform;
            holder.SetParent(enemy.Mover, false);
            var mark = holder.gameObject.AddComponent<EliteMark>();
            mark.Trait = trait;
            mark._rig = enemy.Rig;
            mark.Measure(enemy);
            mark.Build(new ModelKit(art));
            return mark;
        }

        /// <summary>The trait just did its thing (the ward ate a slash, gold was stolen): the mark jumps.</summary>
        public void Pulse() => _pulse = 1f;

        /// <summary>Frenzied: from now on the horns burn at full size.</summary>
        public void Flare()
        {
            _flare = 1f;
            _pulse = 1f;
        }

        /// <summary>Deathless: the second life is gone, and the skull with it.</summary>
        public void Spend()
        {
            _spent = true;
            _pulse = 1f;
        }

        /// <summary>How tall and how wide the enemy stands, from its meshes.</summary>
        private void Measure(EnemyView enemy)
        {
            var origin = enemy.Mover.position;
            float top = 1.6f;
            float reach = 0.6f;
            bool any = false;
            foreach (var r in _rig.GetComponentsInChildren<MeshRenderer>())
            {
                string part = r.name;
                if (part == "BlobShadow" || part == PartName || part == EliteOutline.HullName || part == EliteOutline.AuraName) continue;
                var b = r.bounds;
                if (!any)
                {
                    top = b.max.y - origin.y;
                    reach = Mathf.Max(Mathf.Abs(b.min.x - origin.x), Mathf.Abs(b.max.x - origin.x));
                    any = true;
                    continue;
                }

                top = Mathf.Max(top, b.max.y - origin.y);
                reach = Mathf.Max(reach, Mathf.Abs(b.min.x - origin.x), Mathf.Abs(b.max.x - origin.x));
            }

            _height = Mathf.Clamp(top, 0.8f, 5f);
            _reach = Mathf.Clamp(reach, 0.45f, 2.2f);
        }

        private void Build(ModelKit kit)
        {
            var color = ColorOf(Trait);
            _spin = kit.Pivot(transform, "Spin", Vector3.zero);
            switch (Trait)
            {
                case EliteTrait.Warded:
                {
                    // Six runes on a ring at chest height.
                    const int count = 6;
                    float radius = _reach + 0.28f;
                    _spin.localPosition = new Vector3(0, _height * 0.55f, 0);
                    _parts = new Transform[count + 1];
                    for (int i = 0; i < count; i++)
                    {
                        float a = i * Mathf.PI * 2f / count;
                        _parts[i] = kit.Glow(_spin, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius), new Vector3(0.1f, 0.2f, 0.1f), color, PrimitiveType.Cube);
                        _parts[i].localEulerAngles = new Vector3(0, -a * Mathf.Rad2Deg, 45f);
                    }

                    _parts[count] = kit.Ring(_spin, Vector3.zero, new Vector3(radius * 2f, 0.2f, radius * 2f), color, default, 1.4f);
                    break;
                }

                case EliteTrait.Frenzied:
                {
                    // Two horns of flame over the head and an ember between them.
                    _spin.localPosition = new Vector3(0, _height + 0.12f, 0);
                    _parts = new[]
                    {
                        kit.Cone(_spin, new Vector3(-0.2f, 0.1f, 0), new Vector3(0.16f, 0.36f, 0.16f), color, new Vector3(0, 0, 24f), 2.2f),
                        kit.Cone(_spin, new Vector3(0.2f, 0.1f, 0), new Vector3(0.16f, 0.36f, 0.16f), color, new Vector3(0, 0, -24f), 2.2f),
                        kit.Glow(_spin, new Vector3(0, 0.02f, 0), Vector3.one * 0.13f, Palette.Ember),
                    };
                    break;
                }

                case EliteTrait.Thieving:
                {
                    // A coin on edge, turning, with a darker stamp on each face.
                    _spin.localPosition = new Vector3(0, _height + 0.34f, 0);
                    _parts = new[]
                    {
                        kit.Can(_spin, Vector3.zero, new Vector3(0.34f, 0.025f, 0.34f), color, new Vector3(90f, 0, 0), 1.1f),
                        kit.Can(_spin, Vector3.zero, new Vector3(0.2f, 0.032f, 0.2f), Palette.GoldDark, new Vector3(90f, 0, 0), 0.6f),
                    };
                    break;
                }

                default:
                {
                    // A small skull that looks where the elite looks.
                    _spin.localPosition = new Vector3(0, _height + 0.32f, 0);
                    var bone = Palette.Hex(0xF1ECD9);
                    var dark = new Color(0.07f, 0.09f, 0.08f);
                    _parts = new[]
                    {
                        kit.Ball(_spin, Vector3.zero, new Vector3(0.3f, 0.28f, 0.28f), bone, default, 0.5f),
                        kit.Box(_spin, new Vector3(0, -0.15f, -0.02f), new Vector3(0.17f, 0.1f, 0.16f), bone, default, 0.5f),
                        kit.Glow(_spin, new Vector3(-0.07f, 0f, -0.12f), Vector3.one * 0.085f, dark),
                        kit.Glow(_spin, new Vector3(0.07f, 0f, -0.12f), Vector3.one * 0.085f, dark),
                        kit.Glow(_spin, new Vector3(0, 0.02f, 0.16f), new Vector3(0.44f, 0.44f, 0.06f), Color.Lerp(color, Color.black, 0.3f)),
                    };
                    break;
                }
            }

            _rest = new Vector3[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
            {
                _rest[i] = _parts[i].localScale;
                // Named like the rig's own glow pieces, so nothing that sorts a character's meshes mistakes these for body parts.
                _parts[i].name = PartName;
            }
        }

        private void Update()
        {
            // The rig is destroyed when the enemy shatters; the mark goes with it.
            if (_rig == null || _rig.IsDead)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;
            float t = Time.time;
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * 2.6f);
            if (_spent) _fade = Mathf.MoveTowards(_fade, 0f, dt * 1.8f);
            float size = (1f + _pulse * 0.6f) * _fade;

            switch (Trait)
            {
                case EliteTrait.Warded:
                    _spin.localEulerAngles = new Vector3(0, t * 48f, 0);
                    break;
                case EliteTrait.Frenzied:
                    // Small and slow until the frenzy; tall and flickering after.
                    size *= Mathf.Lerp(0.62f, 1.25f + Mathf.Sin(t * 22f) * 0.12f, _flare);
                    break;
                case EliteTrait.Thieving:
                    _spin.localEulerAngles = new Vector3(0, t * 190f, 0);
                    break;
                default:
                    _spin.localEulerAngles = new Vector3(0, Mathf.Sin(t * 1.1f) * 22f, Mathf.Sin(t * 1.7f) * 6f);
                    break;
            }

            float bob = Trait == EliteTrait.Warded ? 0f : Mathf.Sin(t * 2.4f) * 0.04f;
            var at = _spin.localPosition;
            float baseY = Trait == EliteTrait.Warded ? _height * 0.55f : _height + (Trait == EliteTrait.Frenzied ? 0.12f : 0.33f);
            _spin.localPosition = new Vector3(at.x, baseY + bob, at.z);
            for (int i = 0; i < _parts.Length; i++)
                if (_parts[i] != null) _parts[i].localScale = _rest[i] * size;
        }
    }
}
