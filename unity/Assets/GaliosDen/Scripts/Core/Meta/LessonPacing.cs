using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Meta
{
    /// <summary>How urgently a lesson must be read (unity/DESIGN.md, "Pacing the lessons").</summary>
    public enum LessonNeed
    {
        /// <summary>The player cannot get through the moment without it: the card interrupts, as before.</summary>
        Now,

        /// <summary>Everything else: a small tip at the edge of the screen, never a card on its own.</summary>
        GoodToKnow,
    }

    /// <summary>Where the player is when a lesson's moment comes.</summary>
    public enum LessonMoment
    {
        /// <summary>A fight is on screen: its timing may start any moment.</summary>
        Fight,

        /// <summary>Between rooms, at a gate, on the result screens, in the picker.</summary>
        Calm,

        /// <summary>The Hall.</summary>
        Hall,
    }

    /// <summary>What the pacer lets a lesson do at its moment.</summary>
    public enum PaceVerdict
    {
        /// <summary>The card shows and pauses the game.</summary>
        Card,

        /// <summary>A small tip shows at the edge of the screen; tapping it opens the card.</summary>
        Tip,

        /// <summary>Not now: the lesson stays unread and asks again at its next moment (a tip may be queued).</summary>
        Later,

        /// <summary>The lesson has had its tips: it stays unread, marked new in the Codex, and never interrupts again.</summary>
        Quiet,
    }

    /// <summary>The kind of every lesson: needed now or good to know.</summary>
    public static class LessonNeeds
    {
        private static readonly HashSet<string> NowIds = new HashSet<string>
        {
            // Parry and dodge: the first blow of the first fight, and the first one too heavy to block.
            LessonCatalog.AttackId(Combat.Patterns.PatternId.Strike),
            LessonCatalog.AttackId(Combat.Patterns.PatternId.Heavy),
            LessonCatalog.BasicId(BasicLesson.YourTurn),
            LessonCatalog.BasicId(BasicLesson.Stagger),
            LessonCatalog.BasicId(BasicLesson.FloorGate),
            LessonCatalog.FamilyId(FamilyLesson.WhoGoesDown),
        };

        /// <summary>
        /// Needed now: parry and dodge (Strike and Heavy Slam, the first time each is thrown), every mini-game room the
        /// first time it is played (its rule), your turn's slash chain, the stagger's finisher, the gate's choice to go
        /// down or escape, and "who goes down?" after the first fall. Everything else is good to know, the later attacks
        /// included: each already shows its verb and a line of how to answer it over the enemy.
        /// </summary>
        public static LessonNeed Of(Lesson lesson)
        {
            if (lesson == null) throw new ArgumentNullException(nameof(lesson));
            if (lesson.Kind == LessonKind.Room) return LessonNeed.Now;
            return NowIds.Contains(lesson.Id) ? LessonNeed.Now : LessonNeed.GoodToKnow;
        }

        /// <summary>Queued tips go out most useful first: the rules of play, then the family and gear, then the rest.</summary>
        public static int Usefulness(Lesson lesson)
        {
            switch (lesson.Kind)
            {
                case LessonKind.Basics: return 0;
                case LessonKind.Attack: return 1;
                case LessonKind.Room: return 2;
                case LessonKind.Family: return 3;
                case LessonKind.Gear: return 4;
                case LessonKind.Event: return 5;
                case LessonKind.Gene: return 6;
                case LessonKind.Trait: return 7;
                case LessonKind.Boss: return 8;
                case LessonKind.Discovery: return 9;
                case LessonKind.Pact: return 10;
                case LessonKind.Live: return 11;
                default: return 12;
            }
        }
    }

    /// <summary>
    /// The budget on interruptions, kept at the one gate every lesson passes (LessonCard.Show). Times are seconds of
    /// play (paused time does not count). Only a needed-now card interrupts by itself, and never within
    /// <see cref="BackToBack"/> of another; the Hall shows <see cref="HallCards"/> card a visit; a good-to-know lesson never
    /// shows a card by itself but a tip, never while a fight is on screen, at most <see cref="TipShows"/> times.
    /// </summary>
    public sealed class LessonPacer
    {
        /// <summary>Even a needed-now card never follows another this closely: it asks again at its next moment.</summary>
        public const double BackToBack = 8.0;

        /// <summary>Cards the Hall shows in one visit; the rest wait for later visits.</summary>
        public const int HallCards = 1;

        /// <summary>A tip shows at its moment and may come back once at the next; after that the lesson lives in the Codex.</summary>
        public const int TipShows = 2;

        /// <summary>Seconds between two tips.</summary>
        public const double TipGap = 6.0;

        /// <summary>
        /// Seconds of play before a lesson's tip may come back: its "next moment" is a later stretch of play, not the
        /// same low-health spell nine seconds on (the potions tip came back that fast).
        /// </summary>
        public const double TipReturn = 120.0;

        /// <summary>Seconds a tip stays on screen.</summary>
        public const double TipSeconds = 5.0;

        private readonly List<Lesson> _queue = new List<Lesson>();
        private double _lastCard = double.NegativeInfinity;
        private double _lastTip = double.NegativeInfinity;
        private int _hallCards;
        private readonly Dictionary<string, double> _tippedAt = new Dictionary<string, double>();

        /// <summary>Cards shown so far (this session).</summary>
        public int Cards { get; private set; }

        /// <summary>Tips shown so far (this session).</summary>
        public int Tips { get; private set; }

        /// <summary>Good-to-know lessons waiting for a calm moment, most useful first.</summary>
        public IReadOnlyList<Lesson> Queued => _queue;

        /// <summary>
        /// The verdict for <paramref name="lesson"/> at <paramref name="now"/> (seconds of play) in <paramref name="moment"/>;
        /// <paramref name="tipsSoFar"/> is how many tips the lesson has already had (saved with the family).
        /// A good-to-know lesson asked during a fight is queued for the next calm moment.
        /// </summary>
        public PaceVerdict Ask(Lesson lesson, LessonMoment moment, double now, int tipsSoFar)
        {
            if (lesson == null) throw new ArgumentNullException(nameof(lesson));
            if (LessonNeeds.Of(lesson) == LessonNeed.Now)
            {
                if (moment == LessonMoment.Hall && _hallCards >= HallCards) return PaceVerdict.Later;
                return now - _lastCard < BackToBack ? PaceVerdict.Later : PaceVerdict.Card;
            }

            if (tipsSoFar >= TipShows) return PaceVerdict.Quiet;
            if (_tippedAt.TryGetValue(lesson.Id, out double tipped) && now - tipped < TipReturn) return PaceVerdict.Quiet;
            if (moment == LessonMoment.Fight || now - _lastTip < TipGap)
            {
                Queue(lesson);
                return PaceVerdict.Later;
            }

            return PaceVerdict.Tip;
        }

        /// <summary>The card the verdict allowed has opened.</summary>
        public void CardShown(LessonMoment moment, double now)
        {
            _lastCard = now;
            Cards++;
            if (moment == LessonMoment.Hall) _hallCards++;
        }

        /// <summary>A tip has shown.</summary>
        public void TipShown(Lesson lesson, double now)
        {
            _lastTip = now;
            _tippedAt[lesson.Id] = now;
            Tips++;
            _queue.Remove(lesson);
        }

        /// <summary>The player came back to the Hall: a new visit, with its own card.</summary>
        public void EnterHall() => _hallCards = 0;

        /// <summary>The next queued tip that may show now, or null (never during a fight, never sooner than <see cref="TipGap"/>).</summary>
        public Lesson NextTip(LessonMoment moment, double now)
        {
            if (moment == LessonMoment.Fight || _queue.Count == 0 || now - _lastTip < TipGap) return null;
            return _queue[0];
        }

        /// <summary>Puts a lesson whose tip could not show (another was up) back in the queue.</summary>
        public void Requeue(Lesson lesson) => Queue(lesson);

        /// <summary>Drops a queued lesson (it was read another way, or has had its tips).</summary>
        public void Drop(Lesson lesson) => _queue.Remove(lesson);

        private void Queue(Lesson lesson)
        {
            if (_queue.Contains(lesson)) return;
            int at = 0;
            int rank = LessonNeeds.Usefulness(lesson);
            while (at < _queue.Count && LessonNeeds.Usefulness(_queue[at]) <= rank) at++;
            _queue.Insert(at, lesson);
        }
    }
}
