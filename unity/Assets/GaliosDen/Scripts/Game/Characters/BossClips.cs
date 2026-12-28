using GaliosDen.Core.Combat.Patterns;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// An enemy's big moments as clips, each returning its length in seconds:
    /// the entrance, the roar, a boss's phase change, its attacks, a flinch,
    /// the stagger and the death. <see cref="EnemyView.Clips"/> picks the
    /// model's own clips when it has them (Gatekeeper Galio's
    /// <see cref="GalioModel"/>) and falls back to the rig's generic reactions
    /// otherwise, so every boss and enemy can be driven the same way.
    /// </summary>
    public interface IBossClips
    {
        float Intro();

        float Roar();

        float PhaseShift(int phase);

        float Strike();

        float Heavy();

        float Charge();

        float Sweep();

        float Hit(bool heavy);

        float Stagger();

        float Death();

        /// <summary>Jumps to a phase's look without a clip (a fight that starts in a later phase).</summary>
        void SetPhase(int phase);

        /// <summary>Seconds after the last clip started at which its blow lands.</summary>
        float Impact { get; }

        /// <summary>True when <see cref="Death"/> brings the model down itself, so it must not shatter.</summary>
        bool OwnsDeath { get; }

        /// <summary>The model has crumbled (only a model that owns its death ever does).</summary>
        bool Crumbled { get; }
    }

    /// <summary>
    /// The clips of a model without its own: today's rig reactions (shudder,
    /// flash, recoil). Attacks are left to the challenge views, which wind the
    /// rig up and swing it in time with the cue.
    /// </summary>
    public sealed class RigClips : IBossClips
    {
        /// <summary>
        /// How long a staggered enemy stays on its heels: about the length of the opening
        /// (unity/DESIGN.md, "Stagger"). A wind-up ends it early.
        /// </summary>
        private const float ReelSeconds = 2.4f;

        private readonly EnemyView _view;

        public RigClips(EnemyView view)
        {
            _view = view;
        }

        private CharacterRig Rig => _view != null && _view.Alive ? _view.Rig : null;

        public float Impact => 0f;

        public bool OwnsDeath => false;

        public bool Crumbled => false;

        public float Intro() => 0f;

        public float Roar()
        {
            var rig = Rig;
            if (rig == null) return 0f;
            rig.Shudder(1.1f);
            rig.Squash(0.3f);
            rig.Rear(1f);
            return 0.6f;
        }

        public float PhaseShift(int phase)
        {
            var rig = Rig;
            if (rig == null) return 0f;
            rig.Shudder(1.4f);
            rig.Flash(EnemyView.AuraColor(_view.Enemy.Kind), 0.9f);
            rig.Squash(0.35f);
            rig.Rear(1.2f);
            return 0.8f;
        }

        public float Strike() => 0f;

        public float Heavy() => 0f;

        public float Charge() => 0f;

        public float Sweep() => 0f;

        public float Hit(bool heavy)
        {
            if (Rig == null) return 0f;
            _view.TakeHit(heavy, Color.white);
            return 0.25f;
        }

        public float Stagger()
        {
            var rig = Rig;
            if (rig == null) return 0f;
            rig.Shudder(1.2f);
            rig.Recoil(1.2f);
            rig.Reel(ReelSeconds);
            return 0.5f;
        }

        public float Death() => 0f;

        public void SetPhase(int phase)
        {
        }
    }

    /// <summary>Gatekeeper Galio's own clips, through the same hook as every other enemy.</summary>
    public sealed class GalioClips : IBossClips
    {
        private readonly GalioModel _model;

        public GalioClips(GalioModel model)
        {
            _model = model;
        }

        public GalioModel Model => _model;

        private bool Ready => _model != null && !_model.Crumbled;

        public float Impact => _model != null ? _model.Impact : 0f;

        public bool OwnsDeath => true;

        public bool Crumbled => _model != null && _model.Crumbled;

        public float Intro() => Ready ? _model.Intro() : 0f;

        public float Roar() => Ready ? _model.Roar() : 0f;

        public float PhaseShift(int phase) => Ready ? _model.PhaseShift(phase) : 0f;

        public float Strike() => Ready ? _model.Strike() : 0f;

        public float Heavy() => Ready ? _model.Heavy() : 0f;

        public float Charge() => Ready ? _model.Charge() : 0f;

        public float Sweep() => Ready ? _model.Sweep() : 0f;

        public float Hit(bool heavy) => Ready ? _model.Hit(heavy) : 0f;

        public float Stagger() => Ready ? _model.Stagger() : 0f;

        public float Death() => Ready ? _model.Death() : 0f;

        public void SetPhase(int phase)
        {
            if (Ready) _model.SetPhase(phase);
        }
    }

    /// <summary>Which clip each enemy move swings with.</summary>
    public static class BossMoves
    {
        /// <summary>Ring strikes swing a Strike, Heavy Slam a Heavy, Charge and Sweep their own; everything else a Strike.</summary>
        public static float Play(IBossClips clips, PatternId pattern)
        {
            if (clips == null) return 0f;
            switch (pattern)
            {
                case PatternId.Heavy: return clips.Heavy();
                case PatternId.Charge: return clips.Charge();
                case PatternId.Sweep: return clips.Sweep();
                default: return clips.Strike();
            }
        }

        /// <summary>
        /// Roughly how long after it starts each clip's blow lands, so the
        /// flow can start it to meet the challenge's impact. Measured on
        /// Galio's clips; a model without clips ignores it.
        /// </summary>
        public static float LeadFor(PatternId pattern)
        {
            switch (pattern)
            {
                case PatternId.Heavy: return 0.84f;
                case PatternId.Charge: return 1.44f;
                case PatternId.Sweep: return 0.63f;
                default: return 0.41f;
            }
        }
    }
}
