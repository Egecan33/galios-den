using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>Which credits are rolling and why.</summary>
    public enum CreditsKind
    {
        /// <summary>The first time the family ends its saga: the whole sequence, and a word that the den goes deeper.</summary>
        Ending,

        /// <summary>Asked for from the Settings sheet: the whole sequence, any time.</summary>
        Replay,

        /// <summary>A later boss falls: a short reprise of the family's own page, with the same last word.</summary>
        Reprise,
    }

    /// <summary>What a block of credits is, so the screen can set it in its own style.</summary>
    public enum CreditsSectionKind
    {
        Opening,
        Roles,
        House,
        Heirs,
        Deeds,
        Epilogue,
        Thanks,
        Notices,
    }

    /// <summary>One credit: a small caption over a name or a line of text. The caption may be empty.</summary>
    public sealed class CreditsLine
    {
        public CreditsLine(string caption, string text)
        {
            Caption = caption ?? string.Empty;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Caption { get; }

        public string Text { get; }
    }

    /// <summary>A titled run of credits.</summary>
    public sealed class CreditsSection
    {
        private readonly List<CreditsLine> _lines = new List<CreditsLine>();

        public CreditsSection(CreditsSectionKind kind, string title)
        {
            Kind = kind;
            Title = title ?? string.Empty;
        }

        public CreditsSectionKind Kind { get; }

        /// <summary>The heading that writes itself in; empty for a section with none.</summary>
        public string Title { get; }

        public IReadOnlyList<CreditsLine> Lines => _lines;

        internal CreditsSection Add(string caption, string text)
        {
            _lines.Add(new CreditsLine(caption, text));
            return this;
        }
    }

    /// <summary>
    /// What the credits say, built from the family's save and nothing else:
    /// every role is the author's, the House page is this family's own, and a
    /// line is left out when the save holds nothing for it. The screen only
    /// sets the sections in type, so the words can be tested without it.
    /// <para>
    /// <see cref="WhenSagaEnds"/> is the one place that decides the credits are
    /// due after a run. A later boss (the secret one) asks it with its own
    /// "first time" and gets the short reprise without any new flow.
    /// </para>
    /// </summary>
    public static class Credits
    {
        /// <summary>Every credit in the game reads this.</summary>
        public const string Author = "Egecan Aktan";

        public const string Title = "Gabalio's Den";

        /// <summary>The most heirs the page names; a family longer than this ends with a count of the rest.</summary>
        public const int MaxHeirsListed = 40;

        /// <summary>The licence line: the typefaces the game ships, under the SIL Open Font License.</summary>
        public const string FontNotice = "Cinzel, IM Fell English and Inter, set under the SIL Open Font License";

        public const string EngineNotice = "Made with Unity";

        /// <summary>Where the spoken lines and the recorded effects come from; the music is the author's own.</summary>
        public const string VoiceNotice = "Voices and recorded effects made with ElevenLabs";

        /// <summary>
        /// The credits a finished run calls for: the full ending the first time
        /// the saga ends, a reprise when <paramref name="firstTimeForBoss"/>
        /// says a later boss fell for the first time, and none otherwise.
        /// </summary>
        public static CreditsKind? WhenSagaEnds(bool sagaEnded, bool creditsSeen, bool firstTimeForBoss = false)
        {
            if (sagaEnded && !creditsSeen) return CreditsKind.Ending;
            if (firstTimeForBoss) return CreditsKind.Reprise;
            return null;
        }

        /// <summary>The sections to roll, in order, for this family.</summary>
        public static IReadOnlyList<CreditsSection> Build(Progression family, CreditsKind kind, string songTitle = null)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var sections = new List<CreditsSection>();
            bool whole = kind != CreditsKind.Reprise;

            var opening = new CreditsSection(CreditsSectionKind.Opening, Title);
            opening.Add("A game by", Author);
            sections.Add(opening);

            if (whole) sections.Add(Roles(songTitle));
            sections.Add(House(family.Bloodline));
            var heirs = Heirs(family.Bloodline);
            if (heirs.Lines.Count > 0) sections.Add(heirs);
            var deeds = Deeds(family);
            if (deeds.Lines.Count > 0) sections.Add(deeds);

            if (kind != CreditsKind.Replay)
            {
                var epilogue = new CreditsSection(CreditsSectionKind.Epilogue, string.Empty);
                epilogue.Add(string.Empty, "The den goes deeper.");
                epilogue.Add(string.Empty, "The descent goes on.");
                sections.Add(epilogue);
            }

            var thanks = new CreditsSection(CreditsSectionKind.Thanks, string.Empty);
            thanks.Add(string.Empty, "Thank you for playing.");
            thanks.Add(string.Empty, Title);
            sections.Add(thanks);

            var notices = new CreditsSection(CreditsSectionKind.Notices, string.Empty);
            notices.Add(string.Empty, FontNotice);
            notices.Add(string.Empty, VoiceNotice);
            notices.Add(string.Empty, EngineNotice);
            sections.Add(notices);
            return sections;
        }

        private static CreditsSection Roles(string songTitle)
        {
            var roles = new CreditsSection(CreditsSectionKind.Roles, string.Empty);
            roles.Add("Game Design", Author);
            roles.Add("Programming", Author);
            roles.Add("Art and Animation", Author);
            roles.Add("Music, composed by", Author);
            if (!string.IsNullOrWhiteSpace(songTitle)) roles.Add("The credits song", songTitle.Trim());
            roles.Add("Sound", Author);
            roles.Add("Writing", Author);
            roles.Add("Balance", Author);
            roles.Add("Testing", Author);
            return roles;
        }

        private static CreditsSection House(Bloodline bloodline)
        {
            var house = new CreditsSection(CreditsSectionKind.House, "The House of " + bloodline.FamilyName);
            house.Add("Founded by", bloodline.Founder.Title);
            return house;
        }

        /// <summary>The heirs who descended, oldest first: the siblings who stayed home did not.</summary>
        private static CreditsSection Heirs(Bloodline bloodline)
        {
            var heirs = new CreditsSection(CreditsSectionKind.Heirs, "The heirs");
            int listed = 0;
            int more = 0;
            foreach (var heir in bloodline.All)
            {
                if (!Descended(heir, bloodline)) continue;
                if (listed >= MaxHeirsListed)
                {
                    more++;
                    continue;
                }

                heirs.Add(Describe(heir, bloodline), heir.Title);
                listed++;
            }

            if (more > 0) heirs.Add(string.Empty, more == 1 ? "and one more heir" : "and " + more + " more heirs");
            return heirs;
        }

        /// <summary>
        /// Listed among the heirs: people of the blood who went down (or are
        /// about to: the current heir). Those who stayed home all their lives
        /// and the people who married in are not.
        /// </summary>
        public static bool Descended(Heir heir, Bloodline bloodline)
        {
            if (heir == null || !heir.IsBlood || heir.Fate == HeirFate.StayedHome) return false;
            return heir.Descents > 0 || heir.Fate == HeirFate.Fell || heir.Fate == HeirFate.Escaped || (bloodline != null && heir == bloodline.Current);
        }

        /// <summary>"Generation 3, Duelist, fell on floor 7 to The Hexmother".</summary>
        public static string Describe(Heir heir, Bloodline bloodline)
        {
            string text = "Generation " + heir.Generation + ", " + heir.ClassInfo.Name + ", " + Ending(heir);
            if (bloodline != null && bloodline.SagaEndedById == heir.Id) text += ", ended the saga";
            return text;
        }

        private static string Ending(Heir heir)
        {
            switch (heir.Fate)
            {
                case HeirFate.Fell:
                    return string.IsNullOrEmpty(heir.Killer)
                        ? "fell on floor " + heir.FateFloor
                        : "fell on floor " + heir.FateFloor + " to " + heir.Killer;
                case HeirFate.Escaped:
                    return "escaped from floor " + heir.FateFloor + " with " + Number(heir.GoldBanked) + " gold";
                case HeirFate.Retired:
                    return "stepped aside";
                default:
                    return "still living";
            }
        }

        private static CreditsSection Deeds(Progression family)
        {
            var deeds = new CreditsSection(CreditsSectionKind.Deeds, "The deeds");
            var stats = family.Stats;
            foreach (var boss in BossCatalog.All)
            {
                if (stats.HasBeaten(boss.Id)) deeds.Add("Felled", boss.Name);
            }

            if (stats.DeepestFloor > 0) deeds.Add("Deepest floor", stats.DeepestFloor.ToString());
            if (stats.GoldBanked > 0) deeds.Add("Gold banked", Number(stats.GoldBanked));
            return deeds;
        }

        /// <summary>1234567 as "1,234,567", the same in any locale.</summary>
        private static string Number(int value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
