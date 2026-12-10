using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.Combat
{
    /// <summary>Whose move it is in the current exchange.</summary>
    public enum DuelTurn
    {
        /// <summary>No fight: between encounters, in a room, at a gate, after the run.</summary>
        None,

        /// <summary>The enemy throws its combo; each attack is answered with a parry or a dodge.</summary>
        Enemy,

        /// <summary>The whole combo was parried: the enemy reels and the hero slashes freely.</summary>
        Stagger,

        /// <summary>The hero's slash chain, the enemy's weak spot, or the class ability.</summary>
        Hero,
    }

    /// <summary>What a step of the duel asks of the player.</summary>
    public enum DuelStepKind
    {
        /// <summary>One attack of the enemy's combo.</summary>
        Attack,

        Stagger,

        /// <summary>The hero's slash chain.</summary>
        Chain,

        /// <summary>The weak spot the hero's turn shows instead of the chain.</summary>
        WeakSpot,
    }

    /// <summary>
    /// One challenge of a fight and where it sits: whose turn, which attack
    /// of the combo, which move. The game plays <see cref="Challenge"/> (its
    /// view drives Advance and Handle), passes each verdict to
    /// <see cref="Duel.Resolve(ChallengeVerdict)"/>, then calls
    /// <see cref="Duel.Complete"/> once the challenge is done.
    /// </summary>
    public sealed class DuelStep
    {
        internal DuelStep(DuelStepKind kind, DuelTurn turn, Challenge challenge, PatternId? pattern, int attackIndex, int comboLength, int exchange, double leadIn, Enemy enemy)
        {
            Kind = kind;
            Turn = turn;
            Challenge = challenge;
            Pattern = pattern;
            AttackIndex = attackIndex;
            ComboLength = comboLength;
            Exchange = exchange;
            LeadIn = leadIn;
            Enemy = enemy;
        }

        public DuelStepKind Kind { get; }

        public DuelTurn Turn { get; }

        public Challenge Challenge { get; }

        /// <summary>The enemy's move for an attack, <see cref="PatternId.WeakSpot"/> for a weak-spot turn; null for the chain and the stagger.</summary>
        public PatternId? Pattern { get; }

        /// <summary>How the pattern is drawn and taught (verb, icon, one-line how-to); null without a pattern.</summary>
        public PatternInfo Info => Pattern.HasValue ? PatternCatalog.Info(Pattern.Value) : null;

        /// <summary>0-based position of this attack in the combo; 0 for other steps.</summary>
        public int AttackIndex { get; }

        /// <summary>Attacks in the enemy's current combo.</summary>
        public int ComboLength { get; }

        /// <summary>1-based exchange of the fight this step belongs to.</summary>
        public int Exchange { get; }

        /// <summary>Seconds the view waits before starting the challenge: the 0.35 s between combo attacks, the turn change.</summary>
        public double LeadIn { get; }

        public Enemy Enemy { get; }

        public bool IsHeroTurn => Turn == DuelTurn.Hero;

        /// <summary>Rage doubled this step's blows (one charge per hero turn).</summary>
        public bool Raged { get; internal set; }

        /// <summary>Events that happened as the step opened: regeneration, the combo announced.</summary>
        public IReadOnlyList<DuelEvent> Opening => OpeningEvents;

        /// <summary>Verdicts of <see cref="Challenge"/> already applied.</summary>
        public int Resolved { get; internal set; }

        /// <summary><see cref="Duel.Complete"/> has closed the step.</summary>
        public bool IsComplete { get; internal set; }

        internal List<DuelEvent> OpeningEvents { get; } = new List<DuelEvent>();

        internal bool Untouched => Resolved == 0 && Challenge.Elapsed <= 0 && Challenge.Verdicts.Count == 0;

        public override string ToString() => $"{Kind} {Pattern} #{AttackIndex + 1}/{ComboLength} ex{Exchange}";
    }

    /// <summary>What happened, for the view: numbers, banners, sounds.</summary>
    public enum DuelEventKind
    {
        /// <summary>The enemy announces its combo. Amount: attacks in it.</summary>
        ComboStarted,

        /// <summary>The enemy mended as its combo started. Amount: HP healed.</summary>
        EnemyRegenerated,

        /// <summary>An attack was parried. Judgement: Perfect or Good.</summary>
        Parried,

        /// <summary>An attack was dodged; chip damage, if any, follows as HeroHit.</summary>
        Dodged,

        /// <summary>The hero took damage. Amount: HP lost. Source: what hit (attack, chip, thorns).</summary>
        HeroHit,

        /// <summary>Tiny or Sparrow: a failed answer whiffed past the hero.</summary>
        WhiffedPast,

        /// <summary>Bulwark took a failed answer: its damage is halved.</summary>
        Blocked,

        /// <summary>Shade Cloak: a lethal hit left the hero at 1 HP.</summary>
        ShadeCloak,

        /// <summary>Focus pips filled. Amount: pips added; Total: pips now.</summary>
        FocusGained,

        /// <summary>The class ability's button lights up.</summary>
        AbilityReady,

        /// <summary>The class ability was used. Ability: which one.</summary>
        AbilityUsed,

        /// <summary>The enemy took damage. Amount: HP lost; Critical: a Perfect blow; Source: which blow.</summary>
        EnemyHit,

        /// <summary>An evasive enemy dodged a Good blow.</summary>
        Evaded,

        /// <summary>A life-draining enemy healed by the damage it dealt. Amount: HP healed.</summary>
        Drained,

        /// <summary>The whole combo was parried: the Stagger begins. Critical: every parry was Perfect.</summary>
        StaggerStarted,

        /// <summary>The Stagger's finisher landed.</summary>
        FinisherLanded,

        /// <summary>A boss entered a new phase. Amount: the phase, from 2.</summary>
        PhaseChanged,

        EnemyDefeated,

        HeroDefeated,

        /// <summary>A health potion was drunk by itself (Hypochondriac). Amount: HP healed.</summary>
        PotionDrunk,

        /// <summary>The turn moved on. Turn: whose turn it is now.</summary>
        TurnChanged,

        /// <summary>Blood Fury (the pact): the foe fell under half health and rages.</summary>
        Enraged,
        /// <summary>A gene, an elite trait or a den event did something worth a word. Note: what; Amount: its number, if it has one.</summary>
        Noted,

        /// <summary>Second Wind (the family's legacy) turned a killing blow aside. Amount: HP the heir was left with.</summary>
        SecondWind,
    }

    /// <summary>What a <see cref="DuelEventKind.Noted"/> event is about. New notes go at the end.</summary>
    public enum DuelNote
    {
        None,

        /// <summary>Sleepwalker: an attack was parried for the hero.</summary>
        Sleepwalk,

        /// <summary>Sleepwalker: a slash was lost.</summary>
        SleepMiss,

        /// <summary>Hiccups: a slash was hiccuped away.</summary>
        Hiccup,

        /// <summary>Thick Skull: the first blow of the fight was halved.</summary>
        ThickSkull,

        /// <summary>Grudge: the next slash is the grudge slash.</summary>
        Grudge,

        /// <summary>Pacifist: a slash did nothing on the quiet turn.</summary>
        Quiet,

        /// <summary>Fanged: a kill healed the hero. Amount: HP healed.</summary>
        Fed,

        /// <summary>A Warded elite's ward ate a slash.</summary>
        Warded,

        /// <summary>A Frenzied elite fell under half HP.</summary>
        Frenzy,

        /// <summary>A Thieving elite took gold. Amount: the gold.</summary>
        Stolen,

        /// <summary>A Deathless elite got up. Amount: its HP now.</summary>
        Risen,
    }

    /// <summary>Which blow an <see cref="DuelEventKind.EnemyHit"/> or <see cref="DuelEventKind.HeroHit"/> came from.</summary>
    public enum BlowSource
    {
        None,

        /// <summary>An enemy attack that got through.</summary>
        Attack,

        /// <summary>Damage that grazed a dodge (Volley).</summary>
        Chip,

        /// <summary>A thorny enemy pricked a Good blow.</summary>
        Thorns,

        Chain,

        /// <summary>Echo Blade's afterimage of a Perfect slash.</summary>
        Echo,

        WeakSpot,

        /// <summary>A free slash of the Stagger.</summary>
        Slash,

        Finisher,

        /// <summary>A bomb flicked back.</summary>
        Return,

        /// <summary>A Sigil traced Perfect is reflected.</summary>
        Reflect,

        /// <summary>Ember Blood scorched the attacker on a Perfect parry.</summary>
        Ember,

        /// <summary>Haunted: the parent's ghost as the encounter starts.</summary>
        Haunt,

        /// <summary>The Brute's Quake.</summary>
        Quake,

        /// <summary>Sands of the Floor (the pact): the floor's sand ran out and an exchange cost health.</summary>
        Sand,
        /// <summary>A shade bound at a den event, as the encounter starts.</summary>
        Shade,
    }

    public readonly struct DuelEvent
    {
        internal DuelEvent(DuelEventKind kind, int amount = 0, BlowSource source = BlowSource.None, bool critical = false,
            StrikeJudgement judgement = StrikeJudgement.Late, PatternId? pattern = null, DuelTurn turn = DuelTurn.None,
            AbilityId ability = AbilityId.None, int total = 0, DuelNote note = DuelNote.None)
        {
            Kind = kind;
            Amount = amount;
            Source = source;
            Critical = critical;
            Judgement = judgement;
            Pattern = pattern;
            Turn = turn;
            Ability = ability;
            Total = total;
            Note = note;
        }

        public DuelEventKind Kind { get; }

        /// <summary>Set for <see cref="DuelEventKind.Noted"/> only.</summary>
        public DuelNote Note { get; }

        public int Amount { get; }

        public BlowSource Source { get; }

        public bool Critical { get; }

        public StrikeJudgement Judgement { get; }

        public PatternId? Pattern { get; }

        public DuelTurn Turn { get; }

        public AbilityId Ability { get; }

        /// <summary>A running total where one helps the view: Focus pips after a gain.</summary>
        public int Total { get; }

        public override string ToString() => Amount != 0 ? $"{Kind} {Amount} {Source}" : $"{Kind}";
    }

    /// <summary>The events one call of the duel produced, with the sums the view and tests read most.</summary>
    public sealed class DuelOutcome
    {
        private readonly List<DuelEvent> _events = new List<DuelEvent>();

        public static DuelOutcome Empty => new DuelOutcome();

        public IReadOnlyList<DuelEvent> Events => _events;

        public int DamageDealt { get; private set; }

        public int DamageTaken { get; private set; }

        public bool EnemyDefeated { get; private set; }

        public bool HeroDefeated { get; private set; }

        public bool StaggerStarted { get; private set; }

        /// <summary>The boss's new phase, or 0 when no phase changed.</summary>
        public int NewPhase { get; private set; }

        internal void Add(DuelEvent e)
        {
            _events.Add(e);
            switch (e.Kind)
            {
                case DuelEventKind.EnemyHit: DamageDealt += e.Amount; break;
                case DuelEventKind.HeroHit: DamageTaken += e.Amount; break;
                case DuelEventKind.EnemyDefeated: EnemyDefeated = true; break;
                case DuelEventKind.HeroDefeated: HeroDefeated = true; break;
                case DuelEventKind.StaggerStarted: StaggerStarted = true; break;
                case DuelEventKind.PhaseChanged: NewPhase = e.Amount; break;
            }
        }
    }
}
