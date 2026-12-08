using System.Collections;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// A character on the dungeon floor: a mover transform that walks along the
    /// corridor and the procedural rig that does the acting. Both fighters
    /// stand on the corridor's centre line; the hero looks down +z.
    /// </summary>
    public abstract class Actor
    {
        protected readonly FxFactory Fx;
        private ParticleSystem _aura;

        protected Actor(string name, FxFactory fx)
        {
            Fx = fx;
            Mover = new GameObject(name).transform;
        }

        public Transform Mover { get; }

        public CharacterRig Rig { get; protected set; }

        public bool Alive => Rig != null && !Rig.IsDead;

        public float Z => Mover.position.z;

        /// <summary>World position of the chest, where rings and numbers sit.</summary>
        public Vector3 Focus => Rig != null && Rig.focus != null ? Rig.focus.position : Mover.position + Vector3.up;

        public void Place(float z) => Mover.position = new Vector3(0, 0, z);

        public IEnumerator Walk(float toZ, float seconds)
        {
            float from = Z;
            if (Rig != null) Rig.walk = 1f;
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                k = k * k * (3f - 2f * k);
                Place(Mathf.Lerp(from, toZ, k));
                yield return null;
            }

            Place(toZ);
            if (Rig != null) Rig.walk = 0f;
        }

        public void SetAura(bool on, Color color)
        {
            if (on && _aura == null && Rig != null)
            {
                _aura = Fx.Aura(Rig.transform, color);
            }
            else if (!on && _aura != null)
            {
                _aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Object.Destroy(_aura.gameObject, 1.2f);
                _aura = null;
            }
        }

        /// <summary>Hit by a strike: knocked back, flashed, sparks fly.</summary>
        public void TakeHit(bool heavy, Color flash)
        {
            if (!Alive) return;
            Rig.Recoil(heavy ? 1.4f : 1f);
            Rig.Squash(heavy ? -0.6f : -0.35f);
            Rig.Flash(flash);
            Rig.windup = 0;
        }

        /// <summary>Lands a blow: lunges forward and whips the weapon through.</summary>
        public void Strike(float strength = 1f)
        {
            if (!Alive) return;
            Rig.windup = 0;
            Rig.Swing(strength);
            Rig.Lunge(0.8f * strength);
            Rig.Squash(0.25f);
        }

        public void Shatter(Vector3 push, float force)
        {
            if (!Alive) return;
            SetAura(false, default);
            Rig.Shatter(push, force);
        }

        public void Destroy()
        {
            if (Mover != null) Object.Destroy(Mover.gameObject);
        }
    }

    public sealed class HeroView : Actor
    {
        private readonly CastBuilder _cast;

        public HeroView(CastBuilder cast, FxFactory fx) : base("Hero", fx)
        {
            _cast = cast;
            Rebuild();
        }

        /// <summary>Builds a fresh knight, e.g. after the last one shattered.</summary>
        public void Rebuild()
        {
            if (Rig != null) Object.Destroy(Rig.gameObject);
            Rig = _cast.Knight(Mover, CastBuilder.KnightColors.Hero, 1f);
        }

        /// <summary>Raises the guard a little while the enemy winds up, so the beat reads on both sides.</summary>
        public void Brace(float progress)
        {
            if (!Alive) return;
            Rig.windup = Mathf.Clamp01(progress) * 0.35f;
        }

        public void Drink(Color color)
        {
            if (!Alive) return;
            Rig.Squash(0.5f);
            Rig.Flash(color, 0.7f);
            Fx.Sparkle(Mover.position + Vector3.up * 1.1f, color);
        }

        public void Refuse()
        {
            if (Alive) Rig.Shudder(0.6f);
        }
    }

    public sealed class EnemyView : Actor
    {
        public EnemyView(CastBuilder cast, FxFactory fx, Enemy enemy) : base(enemy.Name, fx)
        {
            Enemy = enemy;
            Rig = cast.Enemy(Mover, enemy.Definition);
            if (enemy.IsBoss) SetAura(true, AuraColor(enemy.Kind));
        }

        /// <summary>Each boss glows in its own colour; the banner and aura share it.</summary>
        public static Color AuraColor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Hexmother: return Palette.MonkOnly;
                case EnemyKind.Colossus: return Palette.Ember;
                case EnemyKind.ShadeKnight: return Palette.Heavy;
                default: return Palette.GalioGlow;
            }
        }

        public Enemy Enemy { get; }

        /// <summary>Distance the enemy keeps from the hero; giants stand further back.</summary>
        public float Gap
        {
            get
            {
                float scale = Rig != null ? Rig.transform.localScale.x : 1f;
                return 2.25f + Mathf.Max(0, scale - 1f) * 1.1f;
            }
        }

        public float RingScale => Rig != null ? Rig.ringScale : 1f;

        /// <summary>
        /// Each character's own voice: small creatures squeak, giants rumble,
        /// and a hash of the id keeps two rats from sounding the same.
        /// </summary>
        public float VoicePitch
        {
            get
            {
                float pitch;
                switch (Enemy.Archetype)
                {
                    case Archetype.Rat: pitch = 1.75f; break;
                    case Archetype.Bird: pitch = 1.45f; break;
                    case Archetype.Spider: pitch = 1.3f; break;
                    case Archetype.Spirit: pitch = 1.25f; break;
                    case Archetype.Caster: pitch = 1.1f; break;
                    case Archetype.Undead: pitch = 0.85f; break;
                    case Archetype.Brute: pitch = 0.7f; break;
                    case Archetype.Gatekeeper: pitch = 0.55f; break;
                    default: pitch = 1f; break;
                }

                float scale = Rig != null ? Rig.transform.localScale.x : 1f;
                int hash = 0;
                foreach (char ch in Enemy.Definition.Id) hash = hash * 31 + ch;
                float jitter = 1f + ((hash & 0xFF) / 255f - 0.5f) * 0.14f;
                return Mathf.Clamp(pitch * jitter / Mathf.Sqrt(scale), 0.4f, 2.2f);
            }
        }

        public void WindUp(float progress)
        {
            if (!Alive) return;
            // Ease in so the last third of the windup reads as the "now".
            Rig.windup = Mathf.Clamp01(progress * progress * (3f - 2f * progress));
        }

        public void Dodge()
        {
            if (!Alive) return;
            Rig.Shudder(1.2f);
            Rig.Flash(Palette.MonkOnly, 0.6f);
        }
    }
}
