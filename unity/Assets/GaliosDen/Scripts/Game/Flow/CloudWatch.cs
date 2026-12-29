using System;
using GaliosDen.Core.Live;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The cloud save in the game (unity/DESIGN.md, "The cloud save"): it lets
    /// the rules take their steps while the player is in the Hall, and brings
    /// what they have to say to the player, a house played on another device
    /// or the reminder of the key, only when the Hall is quiet: no descent,
    /// scene, lesson or sheet, for a moment.
    /// </summary>
    public sealed class CloudWatch
    {
        /// <summary>Seconds the Hall must have been quiet before a word.</summary>
        public const float SettleSeconds = 1.2f;

        /// <summary>Seconds between two looks: nothing here is in a hurry.</summary>
        private const double Step = 0.25;

        private readonly GameContext _c;
        private readonly Func<bool> _inHall;
        private readonly Func<bool> _quiet;
        private readonly Func<SaveService.BackupHouse, bool> _replace;
        private readonly Action<Lesson> _tip;
        private double _last = double.NaN;
        private double _quietFor;

        public CloudWatch(GameContext context, IBoardTransport line, Func<bool> inHall, Func<bool> quiet, Func<SaveService.BackupHouse, bool> replace, Action<Lesson> tip)
        {
            _c = context;
            _inHall = inHall;
            _quiet = quiet;
            _replace = replace;
            _tip = tip;
            Save = new CloudSave(line, new CloudHouse(context.Progression, context.Saves));
            Question = HouseQuestion.Create(context.Ui, context.Ui.Overlay, "cloud-house", replaces: false);
            BackStack.Register(Question.transform, () => Question.Asking, Question.Away);
        }

        /// <summary>The rules, and what they know.</summary>
        public CloudSave Save { get; }

        /// <summary>"Which house stays?"</summary>
        public HouseQuestion Question { get; }

        /// <summary>Every frame.</summary>
        public void Tick(double now)
        {
            double passed = double.IsNaN(_last) ? Step : now - _last;
            if (passed < Step) return;
            _last = now;
            if (_c.Saves.Outdated) return; // another tab speaks for this house now
            Save.Tick(now, _inHall());

            if ((!Save.Asks && !Save.ReminderDue) || !_quiet())
            {
                _quietFor = 0;
                return;
            }

            _quietFor += Math.Min(passed, 2 * Step); // a frozen frame (the first one of the Hall) is not a quiet moment
            if (_quietFor < SettleSeconds) return;
            if (Save.Asks) Ask();
            else if (Save.Remind()) _tip(LessonCatalog.For(LiveLesson.HouseKey));
        }

        /// <summary>The page or the app goes to the background, perhaps for good.</summary>
        public void Leave(double now)
        {
            if (!_c.Saves.Outdated) Save.Leaving(now, _inHall());
        }

        /// <summary>Asks which house stays, when another device has saved one since; the backup page asks again after a "not now".</summary>
        public void Ask()
        {
            var offer = Save.Newer;
            if (offer == null || Question.Asking) return;
            var house = _c.Saves.ReadCode(offer.Code);
            if (house.Problem != BackupProblem.None)
            {
                // Saved by a newer game, most likely: it waits there untouched until this one is updated.
                Save.Later();
                return;
            }

            var words = new HouseQuestion.Words
            {
                Title = "WHICH HOUSE STAYS?",
                Comes = "PLAYED ON ANOTHER DEVICE",
                Here = "ON THIS DEVICE",
                Body = GameDirector.Current != null && GameDirector.Current.WaitingRun != null
                    ? "Your house was played on another device too. If you take that one, this one is kept as a backup copy. Its waiting descent ends here."
                    : "Your house was played on another device too. If you take that one, this one is kept as a backup copy.",
                Take = "TAKE THE OTHER",
                Keep = "KEEP THIS ONE",
            };
            SheetOrder.Front(Question.transform, SheetOrder.Layer.Sheet);
            Question.Ask(words, house.Card, HouseCard.Of(_c.Progression), house.Save.stats.runs >= _c.Progression.Runs, () => Take(offer, house), Save.KeepThis, Save.Later);
        }

        private void Take(CloudOffer offer, SaveService.BackupHouse house)
        {
            if (_replace(house))
            {
                Save.Took(offer);
                return;
            }

            Save.Later();
            _c.Ui.Play(UiCue.Deny);
            _c.Ui.Toast("There is no room here to keep both houses. Nothing was changed.", UiColors.Danger);
        }

        /// <summary>The line under the key on the backup page: how the house stands with the server.</summary>
        public string Line()
        {
            switch (Save.Status)
            {
                case CloudStatus.Off: return Loc.T("Switch Online on in Settings to keep a copy of the house online.");
                case CloudStatus.Unreached: return Loc.T("The server could not be reached. Your save is safe on this device.");
                case CloudStatus.Waiting: return Loc.T("This house was played on another device too.");
                case CloudStatus.Saved: return Loc.T(SavedAgo()) + "\n" + Loc.T("On another device, PASTE CODE takes this key.");
                default: return Loc.T("The house is saved online after its first descent, under a key of its own.");
            }
        }

        private string SavedAgo()
        {
            long minutes = (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - Save.SavedAt) / 60000;
            if (minutes < 1) return "Saved online just now.";
            if (minutes < 60) return Loc.Format("Saved online {n, plural, one {# minute} other {# minutes}} ago.", ("n", minutes));
            if (minutes < 60 * 24) return Loc.Format("Saved online {n, plural, one {# hour} other {# hours}} ago.", ("n", minutes / 60));
            return Loc.Format("Saved online {n, plural, one {# day} other {# days}} ago.", ("n", minutes / (60 * 24)));
        }
    }
}
