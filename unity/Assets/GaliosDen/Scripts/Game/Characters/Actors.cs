using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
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

        /// <summary>A step of a walk: along the corridor only, so whoever framed the two apart keeps them apart.</summary>
        private void Advance(float z) => Mover.position = new Vector3(Mover.position.x, 0, z);

        /// <summary>True while <see cref="SetHidden"/> keeps the actor off screen.</summary>
        public bool Hidden { get; private set; }

        /// <summary>
        /// Stops (or starts again) drawing everything the actor is made of, its effects included, without
        /// touching which of its parts are switched on: for a camera that stands where the actor stands.
        /// The actor keeps its place, so numbers and coins still rise from it.
        /// </summary>
        public void SetHidden(bool hidden)
        {
            Hidden = hidden;
            foreach (var renderer in Mover.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = hidden;
        }

        /// <summary>A walk stopped on the way: the legs stop too.</summary>
        public void StopWalking()
        {
            if (Rig != null) Rig.walk = 0f;
        }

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
                Advance(Mathf.Lerp(from, toZ, k));
                yield return null;
            }

            Advance(toZ);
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
            // The blow presses the figure together and its arm flies back; stretched thin it read as a paper cut-out.
            Rig.Squash(heavy ? 0.26f : 0.15f);
            Rig.Swing(heavy ? -0.35f : -0.2f);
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

        /// <summary>Comes apart in its own pieces, which lie about for <paramref name="life"/> seconds.</summary>
        public void Shatter(Vector3 push, float force, float life = 1.5f)
        {
            if (!Alive) return;
            SetAura(false, default);
            Rig.Shatter(push, force, Fx.ReducedMotion ? null : Fx.Remains, life);
        }

        public void Destroy()
        {
            if (Mover != null) Object.Destroy(Mover.gameObject);
        }
    }

    /// <summary>
    /// The heir on the floor. Rebuild it with the heir's class, genes and
    /// looks; the combat clips (parry, dodge, counter, slash, finisher, hit,
    /// cast) each return their length in seconds so the flow can wait on
    /// them, and <see cref="Impact"/> says when the last one's blow lands.
    /// </summary>
    public sealed class HeroView : Actor
    {
        private readonly CastBuilder _cast;
        private HeroSpec _spec = HeroSpec.Default;
        private GearItem[] _loadout;

        public HeroView(CastBuilder cast, FxFactory fx) : base("Hero", fx)
        {
            _cast = cast;
            Rebuild();
        }

        /// <summary>The built hero: its clips, anchors and extras. Null only between a shatter and a rebuild.</summary>
        public HeroModel Model { get; private set; }

        /// <summary>Who is standing there now.</summary>
        public HeroSpec Spec => _spec;

        /// <summary>Builds the current heir afresh, e.g. after the last one shattered. The founder knight by default.</summary>
        public void Rebuild()
        {
            if (Rig != null) Object.Destroy(Rig.gameObject);
            Model = _cast.Heroes.Build(Mover, _spec);
            Rig = Model.Rig;
            if (_loadout != null) Model.Wear(_loadout);
            Model.TrailHeat = _heat;
            // A Mirror Shade met from now on reflects this heir.
            _cast.MirrorSubject = _spec;
        }

        /// <summary>
        /// Builds a new heir in place of the current one. <paramref name="parentLook"/>
        /// is the parent's look, which a Haunted heir's ghost wears; pass null
        /// for the founder.
        /// </summary>
        public void Rebuild(HeroClassId heroClass, IReadOnlyList<GeneId> genes, Look look, Look? parentLook = null, int age = 0)
        {
            _spec = new HeroSpec(heroClass, genes, look, parentLook, age);
            Rebuild();
        }

        /// <summary>What the heir wears now; null for nothing.</summary>
        public IReadOnlyList<GearItem> Loadout => _loadout;

        /// <summary>
        /// Dresses the heir in <paramref name="loadout"/> (null or empty for
        /// none) and remembers it, so the heir still wears it after every
        /// <see cref="Rebuild()"/>.
        /// </summary>
        public void Wear(IReadOnlyList<GearItem> loadout)
        {
            if (loadout == null || loadout.Count == 0)
            {
                _loadout = null;
            }
            else
            {
                _loadout = new GearItem[loadout.Count];
                for (int i = 0; i < _loadout.Length; i++) _loadout[i] = loadout[i];
            }

            if (Model != null) Model.Wear(_loadout);
        }

        private int _heat;

        /// <summary>0 to 3: how far a run of Perfects has warmed the blade's arc (<see cref="Core.Combat.PerfectRow"/>).</summary>
        public int Heat
        {
            get => _heat;
            set
            {
                _heat = value;
                if (Model != null) Model.TrailHeat = value;
            }
        }

        private HeroActions Clips => Alive && Model != null ? Model.Actions : null;

        /// <summary>Weapon (or the Knight's shield) meets the blow; a perfect parry is crisper and flashes. Spark at <see cref="ParrySpark"/>.</summary>
        public float Parry(bool perfect) => Clips != null ? Clips.Parry(perfect) : 0f;

        /// <summary>Left/Right sidestep, Down ducks, Up jumps. Screen directions, whatever the hand.</summary>
        public float Dodge(SwipeDirection direction) => Clips != null ? Clips.Dodge(direction) : 0f;

        /// <summary>A big lunging strike after a parry.</summary>
        public float Counter() => Clips != null ? Clips.Counter() : 0f;

        /// <summary>One cut: Left/Right horizontal, Up rising, Down overhead. Chains at five a second; the Brute always chops.</summary>
        public float Slash(SwipeDirection direction, bool heavy) => Clips != null ? Clips.Slash(direction, heavy) : 0f;

        /// <summary>The leaping spin that ends a fight.</summary>
        public float Finisher() => Clips != null ? Clips.Finisher() : 0f;

        /// <summary>A flinch, bigger when heavy.</summary>
        public float Hit(bool heavy) => Clips != null ? Clips.Hit(heavy) : 0f;

        /// <summary>The class ability's flourish: shield raised, salute, stomp, flask thrown, oud strummed. Effect at <see cref="CastOrigin"/>.</summary>
        public float Cast() => Clips != null ? Clips.Cast() : 0f;

        /// <summary>Seconds after the last clip started at which its blow lands (or the flask leaves the hand, or the foot hits the floor).</summary>
        public float Impact => Model != null && Model.Actions != null ? Model.Actions.Impact : 0f;

        public Vector3 ParrySpark => Model != null && Model.ParrySpark != null ? Model.ParrySpark.position : Focus;

        public Vector3 WeaponTip => Model != null && Model.Tip != null ? Model.Tip.position : Focus;

        public Vector3 CastOrigin => Model != null ? Model.CastOrigin : Focus;

        /// <summary>Raises the guard a little while the enemy winds up, so the beat reads on both sides.</summary>
        public void Brace(float progress)
        {
            if (!Alive) return;
            Rig.windup = Mathf.Clamp01(progress) * 0.35f;
        }

        /// <summary>Shows how much life is left: under two fifths the heir begins to sag, near the end it stands worn out.</summary>
        public void Tire(double hpShare)
        {
            if (Clips != null) Clips.Fatigue = Mathf.InverseLerp(0.4f, 0.15f, (float)hpShare);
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
        private readonly CastBuilder _cast;

        public EnemyView(CastBuilder cast, FxFactory fx, Enemy enemy) : base(enemy.Name, fx)
        {
            _cast = cast;
            Enemy = enemy;
            Rig = cast.Enemy(Mover, enemy.Definition);
            if (enemy.IsBoss) SetAura(true, AuraColor(enemy.Kind));
            Clips = ClipsFor(this);
        }

        /// <summary>
        /// The Fallen Kin: <paramref name="enemy"/> fights with the fallen heir's
        /// moves, and the model is that heir's shade (class, genes, looks).
        /// </summary>
        public EnemyView(CastBuilder cast, FxFactory fx, Enemy enemy, HeroSpec fallenHeir) : base(enemy.Name, fx)
        {
            _cast = cast;
            Enemy = enemy;
            Rig = cast.FallenKin(Mover, fallenHeir);
            Clips = ClipsFor(this);
        }

        /// <summary>
        /// The enemy's clips (entrance, roar, phase shift, attacks, flinch,
        /// stagger, death): the model's own when it has them, Gatekeeper
        /// Galio's for him, the rig's generic reactions otherwise.
        /// </summary>
        public IBossClips Clips { get; }

        private static IBossClips ClipsFor(EnemyView view)
        {
            var galio = GalioModel.Of(view.Rig);
            if (galio != null) return new GalioClips(galio);
            var own = view.Rig != null ? view.Rig.GetComponent<IBossClips>() : null;
            return own ?? new RigClips(view);
        }

        /// <summary>The elite's gold outline and glow, once <see cref="MakeElite"/> has run.</summary>
        public EliteOutline Elite { get; private set; }

        /// <summary>Gives this enemy the elite look: a gold outline and a soft gold glow. Safe to call twice.</summary>
        public void MakeElite()
        {
            if (Alive && Elite == null) Elite = _cast.Elite(Rig);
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

        /// <summary>
        /// How far the figure reaches to the right of the line it stands on once it has turned
        /// <paramref name="turn"/> degrees towards the hero on its left, in metres: a skeleton's comrades, a spider's
        /// legs. <paramref name="behind"/> is how far behind its own middle that widest point lies, negative when it
        /// comes towards the hero. Measured on the figure as it stands, so ask when it walks in; what it waves counts
        /// at both ends of the wave (<see cref="EnemyLife.Reach"/>).
        /// </summary>
        public float ReachRight(float turn, out float behind)
        {
            float reach = 0f;
            behind = 0f;
            if (Rig == null) return reach;
            var parts = Rig.GetComponentsInChildren<Renderer>();
            var life = Rig.GetComponent<EnemyLife>();
            if (life == null)
            {
                Widest(parts, turn, ref reach, ref behind);
                return reach;
            }

            life.Reach(-1f);
            Widest(parts, turn, ref reach, ref behind);
            life.Reach(1f);
            Widest(parts, turn, ref reach, ref behind);
            life.Reach(null);
            return reach;
        }

        private void Widest(Renderer[] parts, float turn, ref float reach, ref float behind)
        {
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad);
            float sin = Mathf.Sin(turn * Mathf.Deg2Rad);
            foreach (var r in parts)
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r.bounds.size.y < 0.03f) continue;
                var middle = r.bounds.center - Mover.position;
                var half = r.bounds.extents;
                // The part taken as an oval of its box's size: the corners of a box are empty in every figure we have.
                float wide = Mathf.Max(0.001f, Mathf.Sqrt(half.x * cos * (half.x * cos) + half.z * sin * (half.z * sin)));
                float right = middle.x * cos + middle.z * sin + wide;
                if (right <= reach) continue;
                reach = right;
                behind = middle.z * cos - middle.x * sin + (half.z * half.z - half.x * half.x) * sin * cos / wide;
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
