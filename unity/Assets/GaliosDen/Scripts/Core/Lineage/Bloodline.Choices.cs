using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Minigames;

namespace GaliosDen.Core.Lineage
{
    /// <summary>Why a teacher cannot take a pupil.</summary>
    public enum TeachCheck
    {
        Ok,

        /// <summary>Not of this family, or the same person twice.</summary>
        Unknown,

        /// <summary>The teacher must be alive, of the blood, of age, and have been down at least once.</summary>
        TeacherNotReady,

        /// <summary>The teacher already has a pupil in training.</summary>
        TeacherBusy,

        /// <summary>The pupil must be alive, of the blood, at least <see cref="FamilyTuning.PupilAge"/>, younger than the teacher and never down.</summary>
        PupilNotReady,

        /// <summary>The pupil has had a teacher already.</summary>
        AlreadyTaught,

        /// <summary>Every place the Training Yard gives is taken.</summary>
        NoRoom,
    }

    /// <summary>
    /// The family's choices (unity/DESIGN.md, "Family choices"): matches within
    /// the house, who trains whom, and the marks deaths leave on those left
    /// behind. Every mark is read from the death records, never stored.
    /// </summary>
    public sealed partial class Bloodline
    {
        // Matches

        /// <summary>
        /// The house's genes a cousin of a cadet branch may carry: those of
        /// <paramref name="person"/>'s parent and grandparents (the blood line), in tree order.
        /// </summary>
        public IReadOnlyList<GeneId> HouseGenes(Heir person)
        {
            var pool = new List<GeneId>();
            int depth = 0;
            for (var at = ParentOf(person); at != null && depth < 2; at = ParentOf(at), depth++)
            {
                foreach (var gene in at.Genes)
                {
                    if (!pool.Contains(gene)) pool.Add(gene);
                }
            }

            return pool;
        }

        /// <summary>Unwed adults of the blood a match could be arranged for now: the Hall nudges the player about them.</summary>
        public IReadOnlyList<Heir> Unwed()
        {
            var unwed = new List<Heir>();
            foreach (var heir in _heirs)
            {
                if (CheckMatch(heir) == MatchCheck.Ok && AgeOf(heir) <= FamilyTuning.LastMarriageAge) unwed.Add(heir);
            }

            return unwed;
        }

        // Training

        /// <summary>The pupil <paramref name="teacher"/> is training now, or null.</summary>
        public Heir PupilOf(Heir teacher)
        {
            if (teacher == null) return null;
            foreach (var heir in _heirs)
            {
                if (heir.TeacherId == teacher.Id && heir.Training == TrainingState.Training) return heir;
            }

            return null;
        }

        /// <summary>Every pupil <paramref name="teacher"/> ever took, oldest lessons first.</summary>
        public IReadOnlyList<Heir> PupilsOf(Heir teacher)
        {
            var pupils = new List<Heir>();
            if (teacher == null) return pupils;
            foreach (var heir in _heirs)
            {
                if (heir.TeacherId == teacher.Id) pupils.Add(heir);
            }

            return pupils;
        }

        /// <summary>The teacher of <paramref name="pupil"/>, alive or dead; null without one.</summary>
        public Heir TeacherOf(Heir pupil)
        {
            if (pupil == null || pupil.TeacherId == Heir.NoParent) return null;
            return _byId.TryGetValue(pupil.TeacherId, out var teacher) ? teacher : null;
        }

        /// <summary>Pupils in training now.</summary>
        public IReadOnlyList<Heir> InTraining()
        {
            var pupils = new List<Heir>();
            foreach (var heir in _heirs)
            {
                if (heir.Training == TrainingState.Training) pupils.Add(heir);
            }

            return pupils;
        }

        private Heir FinishedPupilOf(Heir teacher)
        {
            foreach (var heir in _heirs)
            {
                if (heir.TeacherId == teacher.Id && heir.Training == TrainingState.Finished) return heir;
            }

            return null;
        }

        /// <summary>Whether <paramref name="teacher"/> can take <paramref name="pupil"/> with <paramref name="room"/> places in all.</summary>
        public TeachCheck CheckTeach(Heir teacher, Heir pupil, int room)
        {
            if (teacher == null || pupil == null || teacher == pupil) return TeachCheck.Unknown;
            if (!_byId.TryGetValue(teacher.Id, out var t) || t != teacher || !_byId.TryGetValue(pupil.Id, out var p) || p != pupil) return TeachCheck.Unknown;
            if (!CanTeach(teacher)) return TeachCheck.TeacherNotReady;
            if (PupilOf(teacher) != null) return TeachCheck.TeacherBusy;
            if (pupil.Training != TrainingState.None) return TeachCheck.AlreadyTaught;
            if (!CanLearn(pupil) || pupil.BirthYear <= teacher.BirthYear) return TeachCheck.PupilNotReady;
            if (InTraining().Count >= Math.Max(0, room)) return TeachCheck.NoRoom;
            return TeachCheck.Ok;
        }

        /// <summary>Alive, of the blood, of age and down at least once: may teach.</summary>
        public bool CanTeach(Heir person) =>
            person != null && person.IsAlive && person.IsBlood && person.Descents > 0 && AgeOf(person) >= FamilyTuning.ComingOfAge;

        /// <summary>Alive, of the blood, old enough, never down (nor chosen to go next) and never taught: may learn.</summary>
        public bool CanLearn(Heir person) =>
            person != null && person.IsAlive && person.IsBlood && person.Descents == 0 && person.Training == TrainingState.None
            && (person != Current || AwaitingChoice)
            && AgeOf(person) >= FamilyTuning.PupilAge;

        /// <summary>Starts the lessons. Throws unless <see cref="CheckTeach"/> says yes.</summary>
        public void Teach(Heir teacher, Heir pupil, int room)
        {
            var check = CheckTeach(teacher, pupil, room);
            if (check != TeachCheck.Ok) throw new InvalidOperationException($"{teacher?.Name ?? "Nobody"} cannot teach {pupil?.Name ?? "nobody"}: {check}.");
            pupil.TeacherId = teacher.Id;
            pupil.Training = TrainingState.Training;
            pupil.TrainingDone = 0;
            pupil.TaughtClass = teacher.Class;
            Keep(new[]
            {
                new ChronicleEvent(ChronicleKind.LessonsBegun, Year, pupil.Id, teacher.Id,
                    Loc.Format("{teacher} took {pupil} as a pupil.", ("teacher", teacher.Name), ("pupil", pupil.Name))),
            });
        }

        /// <summary>The head start a finished lesson with <paramref name="teacher"/> gives: half their seasons, rounded up, at most <see cref="FamilyTuning.TaughtMightCap"/>.</summary>
        public static int HeadStartFrom(Heir teacher) =>
            teacher == null ? 0 : Math.Min(FamilyTuning.TaughtMightCap, Math.Max(1, (teacher.Seasons + 1) / 2));

        /// <summary>One step of lessons for every pupil, after the years passed: a dead teacher cuts them short.</summary>
        private void AdvanceLessons()
        {
            foreach (var pupil in InTraining())
            {
                var teacher = TeacherOf(pupil);
                if (!pupil.IsAlive)
                {
                    // The pupil died at home: the teacher and the place are free again, and the death's own line tells it.
                    EndLessons(pupil, false);
                    continue;
                }

                if (teacher == null || !teacher.IsAlive)
                {
                    _chronicle.Add(EndLessons(pupil, false));
                    continue;
                }

                pupil.TrainingDone++;
                if (pupil.TrainingDone >= FamilyTuning.TrainingSteps) _chronicle.Add(EndLessons(pupil, true));
            }
        }

        /// <summary>Ends a pupil's lessons: whole when <paramref name="finished"/>, else the part done so far.</summary>
        private ChronicleEvent EndLessons(Heir pupil, bool finished)
        {
            var teacher = TeacherOf(pupil);
            int done = Math.Min(FamilyTuning.TrainingSteps, pupil.TrainingDone);
            int full = HeadStartFrom(teacher);
            pupil.Training = finished ? TrainingState.Finished : TrainingState.CutShort;
            pupil.LessonsEnded = Year;
            pupil.TechniquePercent = finished ? 100 : done * 100 / FamilyTuning.TrainingSteps;
            pupil.TaughtMight = finished ? full : full * done / FamilyTuning.TrainingSteps;
            var names = new[] { ("pupil", (object)pupil.Name), ("teacher", teacher?.Name ?? "?"), ("technique", FamilyChoices.TechniqueName(pupil.TaughtClass)) };
            if (finished)
            {
                return new ChronicleEvent(ChronicleKind.LessonsFinished, Year, pupil.Id, teacher?.Id ?? -1,
                    Loc.Format("{pupil} finished the lessons with {teacher} and learned {technique}.", names));
            }

            if (teacher != null && !teacher.IsAlive)
            {
                return new ChronicleEvent(ChronicleKind.LessonsCutShort, Year, pupil.Id, teacher.Id,
                    Loc.Format("The lessons of {pupil} stayed unfinished: {teacher} died.", names));
            }

            return new ChronicleEvent(ChronicleKind.LessonsCutShort, Year, pupil.Id, teacher?.Id ?? -1,
                Loc.Format("{pupil} went down before the lessons with {teacher} were done.", names));
        }

        // Marks

        /// <summary>
        /// What deaths and lessons left on <paramref name="person"/>, at most
        /// one of each kind: a score to settle with the foe who took a parent
        /// (while they were a child) or a teacher (during the lessons); raised
        /// by the house when both parents died before they came of age;
        /// unfinished lessons.
        /// </summary>
        public IReadOnlyList<FamilyMark> MarksOf(Heir person)
        {
            var marks = new List<FamilyMark>();
            if (person == null || !person.IsBlood) return marks;
            var parent = ParentOf(person);
            var other = OtherParentOf(person);

            Heir took = null;
            foreach (var candidate in new[] { parent, other })
            {
                if (FellWhileChild(candidate, person) && (took == null || candidate.DeathYear > took.DeathYear)) took = candidate;
            }

            var teacher = TeacherOf(person);
            if (FellDuringLessons(teacher, person) && (took == null || teacher.DeathYear > took.DeathYear))
            {
                took = teacher;
            }

            if (took != null) marks.Add(new FamilyMark(FamilyMarkKind.ScoreToSettle, took, took.Killer));
            if (parent != null && other != null && DiedBeforeOfAge(parent, person) && DiedBeforeOfAge(other, person))
            {
                marks.Add(new FamilyMark(FamilyMarkKind.RaisedByTheHouse, null));
            }

            if (person.Training == TrainingState.CutShort) marks.Add(new FamilyMark(FamilyMarkKind.UnfinishedLessons, teacher));
            return marks;
        }

        /// <summary>The foe <paramref name="person"/> has a score to settle with, or null.</summary>
        public string ScoreOf(Heir person)
        {
            foreach (var mark in MarksOf(person))
            {
                if (mark.Kind == FamilyMarkKind.ScoreToSettle) return mark.Foe;
            }

            return null;
        }

        /// <summary>Might the family's choices add: the teacher's head start, and one for someone raised by the house.</summary>
        public int ChoiceMightOf(Heir person)
        {
            if (person == null || !person.IsBlood) return 0;
            int might = Math.Max(0, person.TaughtMight);
            var parent = ParentOf(person);
            var other = OtherParentOf(person);
            if (parent != null && other != null && DiedBeforeOfAge(parent, person) && DiedBeforeOfAge(other, person)) might += FamilyTuning.RaisedMight;
            return might;
        }

        /// <summary>
        /// The teacher fell while the lessons still ran. A pupil who left them
        /// early owes nothing when the teacher falls years later. A save from
        /// before the year was kept counts every fall it already holds.
        /// </summary>
        private static bool FellDuringLessons(Heir teacher, Heir pupil) =>
            TakenByAFoe(teacher) && pupil.Training == TrainingState.CutShort
            && (!pupil.LessonsEnded.HasValue || !teacher.DeathYear.HasValue || teacher.DeathYear.Value <= pupil.LessonsEnded.Value);

        /// <summary>Fell to something an heir can meet in a duel. A trap corridor or a chest that bit is no one to settle with.</summary>
        private static bool TakenByAFoe(Heir fallen)
        {
            if (fallen == null || fallen.Fate != HeirFate.Fell || string.IsNullOrEmpty(fallen.Killer)) return false;
            foreach (var room in MinigameCatalog.All)
            {
                if (room.RoomName == fallen.Killer) return false;
            }

            return true;
        }

        /// <summary>
        /// In a save from before the lessons' end was kept: lessons already over
        /// when <paramref name="teacher"/> falls ended before this step of years.
        /// </summary>
        private void DateOldLessons(Heir teacher, int before)
        {
            foreach (var pupil in _heirs)
            {
                if (pupil.TeacherId == teacher.Id && pupil.Training == TrainingState.CutShort && !pupil.LessonsEnded.HasValue) pupil.LessonsEnded = before;
            }
        }

        private static bool FellWhileChild(Heir parent, Heir child) =>
            TakenByAFoe(parent) && parent.DeathYear.HasValue
            && parent.DeathYear.Value >= child.BirthYear && parent.DeathYear.Value - child.BirthYear < FamilyTuning.ComingOfAge;

        private static bool DiedBeforeOfAge(Heir parent, Heir child) =>
            parent.DeathYear.HasValue && parent.DeathYear.Value - child.BirthYear < FamilyTuning.ComingOfAge;
    }
}
