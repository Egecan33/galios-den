using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Everything a challenge view may use around the challenge itself. Every
    /// field is optional: with nothing set, the view still draws and judges
    /// (the pill floats over the middle of the screen, no clips play, no
    /// sounds). The integration fills in the fight's actors and services once
    /// and passes the heir's genes and the same <see cref="TimingProfile"/>
    /// the challenge was created with.
    /// </summary>
    public sealed class ChallengeViewContext
    {
        // ---------- Who is on screen ----------

        /// <summary>The attacking enemy: its focus anchors the pill and the rings, and it winds up and strikes in time.</summary>
        public EnemyView Enemy;

        /// <summary>A world point to anchor the cues on when there is no <see cref="Enemy"/> (a training dummy, a boss part).</summary>
        public Transform Focus;

        /// <summary>The heir: parries, dodges, flinches and slashes are played on it, timed with its <c>Impact</c>.</summary>
        public HeroView Hero;

        /// <summary>The event room, for minigames: anchors to place cues on and to light up.</summary>
        public EventRoomView Room;

        // ---------- The heir ----------

        public IReadOnlyList<GeneId> Genes;

        /// <summary>The profile the challenge was built with; it holds the rules the views must agree with (fades, mirroring).</summary>
        public TimingProfile Timing;

        /// <summary>The Bard's passive: beat pips are always shown.</summary>
        public bool BeatPips;

        public bool ReducedMotion;

        /// <summary>The run's Perfects in a row as this challenge starts; null to go on from the last challenge played here.</summary>
        public int? PerfectsInARow;

        /// <summary>Seconds every tell shows before its attack starts: the Paranoid gene's and the worn gear's together.</summary>
        public float TellLead;

        // ---------- Services ----------

        public SoundBank Sound;

        /// <summary>Hit-stop on Perfects.</summary>
        public TimeFx Time;

        /// <summary>The camera nudge on Perfects and the shake on failures.</summary>
        public CameraRig Camera;

        /// <summary>Sparks where blows land.</summary>
        public FxFactory Fx;

        // ---------- Behaviour ----------

        /// <summary>Set to let the autopilot play this challenge through the same gesture path a person uses.</summary>
        public PilotSkill? Autopilot;

        /// <summary>The autopilot's dice; a fresh seeded stream when null.</summary>
        public IRandom AutopilotRandom;

        /// <summary>Hit-stop, camera nudges, edge flashes and verdict sounds. Off when the caller plays its own.</summary>
        public bool Juice = true;

        /// <summary>Play the hero's parry, dodge, hit and slash clips.</summary>
        public bool HeroReactions = true;

        /// <summary>Pose the enemy's windup with the cue and swing it when a blow lands.</summary>
        public bool DriveEnemy = true;

        /// <summary>Show the verb pill (Daydreamer hides it whatever this says).</summary>
        public bool ShowVerb = true;

        /// <summary>A one-line rule under the pill, for event rooms and first meetings; null for none.</summary>
        public string RuleLine;

        /// <summary>The same rule for a keyboard or a controller, shown while one is in use; null for <see cref="RuleLine"/> itself.</summary>
        public string RuleByKeys;

        /// <summary>Step the hero and the enemy a little apart while a fight challenge plays, so a small enemy is not hidden behind the hero.</summary>
        public bool FrameFight = true;

        public static ChallengeViewContext Bare(TimingProfile timing = null) => new ChallengeViewContext { Timing = timing ?? TimingProfile.Default };

        internal Vector3? FocusPoint
        {
            get
            {
                if (Enemy != null && Enemy.Rig != null) return Enemy.Focus;
                if (Focus != null) return Focus.position;
                return null;
            }
        }
    }
}
