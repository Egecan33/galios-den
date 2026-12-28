using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Story
{
    /// <summary>
    /// Everything the wardens say, in the order they would come to say it: a
    /// pool is read from the top the first time round. Each has a voice of
    /// their own. Gabalio is a tired doorman with old pride. The Hexmother is
    /// exact and tender. The Colossus is many people finishing one sentence.
    /// The Shade Knight corrects your stance. The First Keeper is warm.
    /// <para>
    /// The heirs of this game have no gender, so nobody is a mother, a father,
    /// a son or a daughter here except the people of the old story.
    /// </para>
    /// </summary>
    public static class WardenLines
    {
        private static readonly StoryLine[] Table = Build();

        private static readonly Dictionary<string, StoryLine> ById = Index();

        public static IReadOnlyList<StoryLine> All => Table;

        /// <summary>The line with this id, or null.</summary>
        public static StoryLine Find(string id) => id != null && ById.TryGetValue(id, out var line) ? line : null;

        private static Dictionary<string, StoryLine> Index()
        {
            var index = new Dictionary<string, StoryLine>(StringComparer.Ordinal);
            foreach (var line in Table) index.Add(line.Id, line);
            return index;
        }

        private static StoryLine[] Build()
        {
            var lines = new List<StoryLine>();
            Galio(lines);
            Hexmother(lines);
            Colossus(lines);
            ShadeKnight(lines);
            FirstKeeper(lines);
            UltimateGalio(lines);
            Shade(lines);
            return lines.ToArray();
        }

        /// <summary>Adds lines of one speaker at one moment.</summary>
        private sealed class Part
        {
            private readonly List<StoryLine> _lines;
            private readonly StorySpeaker _who;
            private readonly StoryMoment _moment;

            public Part(List<StoryLine> lines, StorySpeaker who, StoryMoment moment)
            {
                _lines = lines;
                _who = who;
                _moment = moment;
            }

            public void Pool(string id, string text, Func<StoryFacts, bool> when = null) => Add(id, StoryTier.Pool, 0, text, when);

            public void Notice(string id, int rest, string text, Func<StoryFacts, bool> when) => Add(id, StoryTier.Notice, rest, text, when);

            public void Memory(string id, int rest, string text, Func<StoryFacts, bool> when) => Add(id, StoryTier.Memory, rest, text, when);

            public void Once(string id, string text, Func<StoryFacts, bool> when) => Add(id, StoryTier.Once, 0, text, when);

            private void Add(string id, StoryTier tier, int rest, string text, Func<StoryFacts, bool> when) =>
                _lines.Add(new StoryLine(id, _who, _moment, tier, rest, text, when));
        }

        // What more than one of them remembers.
        private static bool First(StoryFacts f) => f.Met == 0;

        private static bool Recent(StoryFacts f) => f.Taken > 0 && f.YearsSince < 10;

        private static bool LongAgo(StoryFacts f) => f.Taken > 0 && f.YearsSince >= 10;

        private static void Galio(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.Galio, StoryMoment.Meet);
            meet.Once("galio.meet.first", "None shall pass. Some shall pay.", First);

            bool Bored(StoryFacts f) => f.Standing == GateStanding.Bored;
            meet.Pool("galio.meet.bored.1", "Another one. Wipe your feet.", Bored);
            meet.Pool("galio.meet.bored.2", "The gate is shut. It says so. On the gate.", Bored);
            meet.Pool("galio.meet.bored.3", "Do you people not have work?", Bored);
            meet.Pool("galio.meet.bored.4", "It is always the gold. Nobody ever comes for the view.", Bored);
            meet.Pool("galio.meet.bored.5", "Be quick. I have been on my feet since the gate was wood.", Bored);

            bool Known(StoryFacts f) => f.Standing == GateStanding.Known;
            meet.Pool("galio.meet.known.1", "That nose again. Whose are you?", Known);
            meet.Pool("galio.meet.known.2", "I know your footsteps now. I did not ask to.", Known);
            meet.Pool("galio.meet.known.3", "Mind the hinges. I oiled them this morning.", Known);
            meet.Pool("galio.meet.known.4", "{house}. I can spell it now.", f => Known(f) && f.HouseName.Length > 0);

            bool Regarded(StoryFacts f) => f.Standing == GateStanding.Regarded || f.Standing == GateStanding.Honoured;
            meet.Pool("galio.meet.regard.1", "I moved the stone your lot always trips on.", Regarded);
            meet.Pool("galio.meet.regard.2", "Nobody else comes back. Only your house.", Regarded);
            meet.Pool("galio.meet.regard.3", "Good evening, {heir}. Yes. I asked.", Regarded);
            meet.Pool("galio.meet.regard.4", "I told them below you were coming. Nobody laughed.", Regarded);

            bool Honoured(StoryFacts f) => f.Standing == GateStanding.Honoured;
            meet.Pool("galio.meet.honour.1", "I hoped it would be one of you.", Honoured);
            meet.Pool("galio.meet.honour.2", "I leave the lamp lit for you. Say nothing of it below.", Honoured);
            meet.Pool("galio.meet.honour.3", "If I let anyone through, it would be you. I do not let anyone through.", Honoured);

            bool Cousin(StoryFacts f) => f.Standing == GateStanding.Cousin;
            meet.Once("galio.meet.cousin.first", "Gate's open. Come on. Somebody still has to check.", Cousin);
            meet.Pool("galio.meet.cousin.1", "Evening, cousin.", Cousin);
            meet.Pool("galio.meet.cousin.2", "I could just let you by. We would both be ashamed.", Cousin);
            meet.Pool("galio.meet.cousin.3", "The key hangs on a nail now. Some days I forget it.", Cousin);
            meet.Pool("galio.meet.cousin.4", "There are still people down there. Go and get them. After me.", Cousin);

            meet.Memory("galio.meet.back.1", 3, "The floor is still wet. You could have waited.", f => f.BackAtOnce);
            meet.Memory("galio.meet.back.2", 3, "So soon? Did nobody at home say no?", f => f.BackAtOnce);
            meet.Memory("galio.meet.kin.parent", 3, "The one who raised you stood right there. Lower guard, though.", f => f.ParentFell);
            meet.Memory("galio.meet.kin.named", 3, "{kin} fell on that step. I swept it myself.", Recent);
            meet.Memory("galio.meet.kin.years", 4, "{years, plural, one {One year} other {# years}} since {kin}. I still walk round the spot.", LongAgo);

            meet.Notice("galio.meet.night", 4, "Yes, me again. Somebody has to do the nights.", f => f.BeatenThisRun);
            meet.Notice("galio.meet.beaten.1", 4, "Your lot again. I had the gate mended after last time.", f => f.Beaten > 0 && !f.TrueEnd);
            meet.Notice("galio.meet.beaten.2", 5, "Do not look so pleased. I was tired that day.", f => f.Beaten > 1 && !f.TrueEnd);
            meet.Notice("galio.meet.key", 6, "That is my spare key. I looked everywhere for that.", f => f.HasTheirHeirloom && !f.TrueEnd);
            meet.Notice("galio.meet.crowd", 6, "Your house has sent me {met}. I count. The nights are long.", f => f.HouseMet >= 5);
            meet.Notice("galio.meet.lantern", 4, "The light went out below for a while. Nobody tells me anything.", f => f.KeeperFell && !f.TrueEnd);
            meet.Notice("galio.meet.bard", 5, "A Bard. Keep it down. People are dead in here.", f => f.Class == HeroClassId.Bard);
            meet.Notice("galio.meet.giant", 5, "Duck. That arch is older than you are.", f => f.Has(GeneId.Giant));
            meet.Notice("galio.meet.tiny", 5, "Where? Oh. Down there.", f => f.Has(GeneId.Tiny));

            var phase = new Part(lines, StorySpeaker.Galio, StoryMoment.Phase);
            phase.Pool("galio.phase.1", "Right. Sleeves up.");
            phase.Pool("galio.phase.2", "That one I felt.");
            phase.Pool("galio.phase.3", "Stop. You are good. Stop anyway.");
            phase.Pool("galio.phase.known", "There it is. Your house always finds that gap.", f => f.Standing >= GateStanding.Known);
            phase.Pool("galio.phase.cousin", "Harder. The hinges can take it.", Cousin);

            var victory = new Part(lines, StorySpeaker.Galio, StoryMoment.Victory);
            bool Strict(StoryFacts f) => f.Standing < GateStanding.Regarded;
            victory.Pool("galio.victory.1", "The gate stays shut.", f => !f.TrueEnd);
            victory.Pool("galio.victory.2", "I will get the broom.");
            victory.Pool("galio.victory.3", "They will send another. They always do.", Strict);
            victory.Pool("galio.victory.regard", "I am sorry. This is the job.", Regarded);
            victory.Pool("galio.victory.honour", "Get up. No? No.", Honoured);
            victory.Pool("galio.victory.cousin", "Rest a while. I will hold the door.", Cousin);
            victory.Notice("galio.victory.close", 2, "That was close. I will not tell anyone.", f => f.HealthLeft <= 0.15);
            victory.Memory("galio.victory.kin", 2, "The same step. I am having that step taken out.", f => f.ParentFell);

            var defeat = new Part(lines, StorySpeaker.Galio, StoryMoment.Defeat);
            defeat.Once("galio.defeat.first", "Mind the step.", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("galio.defeat.1", "Go on, then. Before I change my mind.");
            defeat.Pool("galio.defeat.2", "Nobody saw that.");
            defeat.Pool("galio.defeat.3", "Take the torch by the stairs. It is dark below.");
            defeat.Pool("galio.defeat.regard", "Well fought. Do not repeat that below.", Regarded);
            defeat.Pool("galio.defeat.cousin", "Still got it. Go on, cousin.", Cousin);
        }

        private static void Hexmother(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.Hexmother, StoryMoment.Meet);
            meet.Once("hexmother.meet.first", "Hee hee. Was that a swing? Was THIS?", First);
            bool Before(StoryFacts f) => !f.TrueEnd;
            meet.Pool("hexmother.meet.1", "Turn around, little one. The stairs work both ways.", Before);
            meet.Pool("hexmother.meet.2", "You are trembling. Good. Trembling people go home.", Before);
            meet.Pool("hexmother.meet.3", "Say your name slowly. I want to spell it right.", Before);
            meet.Pool("hexmother.meet.4", "Have you eaten? No. They never feed you first.");
            meet.Pool("hexmother.meet.5", "I have one clean line left. Please do not need it.", Before);
            meet.Pool("hexmother.meet.son", "I had a son who stood like that.", f => f.Met >= 4);
            meet.Pool("hexmother.meet.after.1", "Come here, let me look at you. Then we will fight.", f => f.TrueEnd);
            meet.Pool("hexmother.meet.after.2", "I am rubbing them out. One by one. It takes longer than writing.", f => f.TrueEnd);

            meet.Memory("hexmother.meet.back", 3, "You did not even wait for the ink to dry.", f => f.BackAtOnce);
            meet.Memory("hexmother.meet.kin.parent", 3, "I have a page for the one who raised you. Would you like to see it?", f => f.ParentFell);
            meet.Memory("hexmother.meet.kin.named", 4, "{kin}. Third line, blue ink. I took care over it.", f => f.Taken > 0);

            meet.Notice("hexmother.meet.beaten", 5, "One of you got past me. I was glad. Do not tell him.", f => f.Beaten > 0 && !f.KeeperFell);
            meet.Notice("hexmother.meet.thread", 6, "That is my thread you are wearing. Hold still, it is coming loose.", f => f.HasTheirHeirloom);
            meet.Notice("hexmother.meet.widow", 4, "I no longer lay a place for him at table.", f => f.KeeperFell);
            meet.Notice("hexmother.meet.sleepy", 5, "You are half asleep. Lie down. No. Not here.", f => f.Has(GeneId.Sleepy) || f.Has(GeneId.Sleepwalker));

            var phase = new Part(lines, StorySpeaker.Hexmother, StoryMoment.Phase);
            phase.Pool("hexmother.phase.1", "Still here? Then I must be worse.");
            phase.Pool("hexmother.phase.2", "Go home. Go home. Go home.");
            phase.Pool("hexmother.phase.3", "I could do this gently. It would not help you.");

            var victory = new Part(lines, StorySpeaker.Hexmother, StoryMoment.Victory);
            victory.Pool("hexmother.victory.1", "Hush. I have your name.");
            victory.Pool("hexmother.victory.2", "There. One more line. I did ask you.");
            victory.Pool("hexmother.victory.named", "{heir}. There. A good name to write.", f => f.HeirName.Length > 0);
            victory.Memory("hexmother.victory.kin", 2, "I have put you next to the one who raised you.", f => f.ParentFell);

            var defeat = new Part(lines, StorySpeaker.Hexmother, StoryMoment.Defeat);
            defeat.Once("hexmother.defeat.first", "Good. Good. Leave the page empty.", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("hexmother.defeat.1", "The next one is heavy. Do not stand still.");
            defeat.Pool("hexmother.defeat.2", "You hit like my eldest.");
            defeat.Pool("hexmother.defeat.3", "Up the stairs is home. Down is only down.");
        }

        private static void Colossus(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.Colossus, StoryMoment.Meet);
            meet.Once("colossus.meet.first", "I am made of everyone who tried.", First);
            meet.Pool("colossus.meet.1", "All I wanted was the gold. A drink of water. To go home.");
            meet.Pool("colossus.meet.2", "That arm was mine. Mine. It was a good arm.");
            meet.Pool("colossus.meet.3", "There is room. There is not. There is always room.");
            meet.Pool("colossus.meet.4", "Come closer. No, run. No. Who said run?");

            meet.Memory("colossus.meet.back", 3, "Already? We have not finished putting the last one in.", f => f.BackAtOnce);
            meet.Memory("colossus.meet.kin.parent", 3, "Look how you have grown. Who said that? I did. I did.", f => f.ParentFell);
            meet.Memory("colossus.meet.kin.named", 4, "{kin} is here. Third rib. Says hello. Says run.", f => f.Taken > 0);
            meet.Memory("colossus.meet.kin.any", 4, "One of us knows you. Let me through. Let me see.", f => f.Taken > 0);

            meet.Notice("colossus.meet.beaten", 4, "You broke us once. We are better. Worse. We are more.", f => f.Beaten > 0 && !f.TrueEnd);
            meet.Notice("colossus.meet.marrow", 5, "That is ours you carry. Keep it. Give it back. Keep it.", f => f.HasTheirHeirloom);
            meet.Notice("colossus.meet.haunted", 4, "You can hear us. One at a time, everyone. One at a time.", f => f.Has(GeneId.Haunted) || f.Has(GeneId.GhostTouched));
            meet.Notice("colossus.meet.after", 3, "Some of us got out. It is so quiet on the left.", f => f.TrueEnd);

            var phase = new Part(lines, StorySpeaker.Colossus, StoryMoment.Phase);
            phase.Pool("colossus.phase.1", "Careful. There are people in here.");
            phase.Pool("colossus.phase.2", "All together. Now. Now. I said now.");
            phase.Pool("colossus.phase.3", "Do not stop. Please. Some of us are nearly out.");

            var victory = new Part(lines, StorySpeaker.Colossus, StoryMoment.Victory);
            victory.Pool("colossus.victory.1", "Move over. Move over. Make room.");
            victory.Pool("colossus.victory.2", "Did it hurt? Mine hurt. It stops. It does not.");
            victory.Memory("colossus.victory.kin", 2, "Look who it is. Come here. Come here, my love.", f => f.ParentFell);

            var defeat = new Part(lines, StorySpeaker.Colossus, StoryMoment.Defeat);
            defeat.Once("colossus.defeat.first", "Go. Go on. Tell them where we are.", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("colossus.defeat.1", "Is it over? Is it? Who has the legs?");
            defeat.Pool("colossus.defeat.2", "Put me down. Gently. There. I can see the stairs.");
        }

        private static void ShadeKnight(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.ShadeKnight, StoryMoment.Meet);
            meet.Once("knight.meet.first", "I am the knight you left behind.", First);
            meet.Pool("knight.meet.1", "Elbow in. We have been over this.");
            meet.Pool("knight.meet.2", "Who taught you that guard? I did. Badly, it seems.");
            meet.Pool("knight.meet.3", "You hold that like a ladle.");
            meet.Pool("knight.meet.4", "I drew that stance on a kitchen table. In flour.");
            meet.Pool("knight.meet.5", "{heir}. So they kept the old names.", f => f.HeirName.Length > 0);
            meet.Once("knight.meet.name", "Does anyone at home still say my name? No. Guard up.", f => f.Met >= 3);

            meet.Memory("knight.meet.back", 3, "Back already? Did you practise at all?", f => f.BackAtOnce);
            meet.Memory("knight.meet.kin.parent", 3, "The one who raised you dropped that shoulder too. I did mention it.", f => f.ParentFell);
            meet.Memory("knight.meet.kin.named", 4, "{kin} got the feint right in the end. Late, but clean.", f => f.Taken > 0);

            meet.Notice("knight.meet.beaten", 5, "Your house beat me once. Show me it was not luck.", f => f.Beaten > 0 && !f.TrueEnd);
            meet.Notice("knight.meet.cloak", 6, "My cloak. It hangs crooked. Stand still. No, do not stand still.", f => f.HasTheirHeirloom);
            meet.Notice("knight.meet.knight", 5, "A Knight. At last. Stand up straight.", f => f.Class == HeroClassId.Knight);
            meet.Notice("knight.meet.mirror", 4, "Left foot. Your other left. Never mind.", f => f.Has(GeneId.MirrorHanded));
            meet.Notice("knight.meet.after", 3, "I could go now. I want to see you do it right first.", f => f.TrueEnd);

            var phase = new Part(lines, StorySpeaker.ShadeKnight, StoryMoment.Phase);
            phase.Pool("knight.phase.1", "Better. Again.");
            phase.Pool("knight.phase.2", "Now you are fighting. Before, you were waving.");
            phase.Pool("knight.phase.3", "Do not watch the blade. Watch my hip.");

            var victory = new Part(lines, StorySpeaker.ShadeKnight, StoryMoment.Victory);
            victory.Pool("knight.victory.1", "You will get it right next time. Somebody will.");
            victory.Pool("knight.victory.2", "Up. Up. No? Then lie there and think about it.");
            victory.Memory("knight.victory.kin", 2, "The two of you made the same mistake.", f => f.ParentFell);

            var defeat = new Part(lines, StorySpeaker.ShadeKnight, StoryMoment.Defeat);
            defeat.Once("knight.defeat.first", "Go on. And write me down, would you?", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("knight.defeat.1", "Elbow was in. I saw.");
            defeat.Pool("knight.defeat.2", "There. That is how it is done.");
        }

        private static void FirstKeeper(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.FirstKeeper, StoryMoment.Meet);
            meet.Once("keeper.meet.first", "I built this den. Then I built your family.", First);
            meet.Pool("keeper.meet.1", "There you are. Come in, come in. You must be cold.");
            meet.Pool("keeper.meet.2", "Take your time. I have your whole family.");
            meet.Pool("keeper.meet.3", "Did the stairs tire you? I made them to.");
            meet.Pool("keeper.meet.4", "Let me look at you. Yes. Oh, yes. That will fit.");

            meet.Memory("keeper.meet.back", 3, "So soon? I knew you would like it here.", f => f.BackAtOnce);
            meet.Memory("keeper.meet.kin.parent", 3, "I was so proud of the one who raised you. Nearly, nearly.", f => f.ParentFell);
            meet.Memory("keeper.meet.kin.named", 4, "{kin} asked for you at the end. I said you would come.", f => f.Taken > 0 && f.KnewKin);

            meet.Once("keeper.meet.elder", "I sent your side away hungry. It worked, did it not?", f => f.KeeperFell);
            meet.Notice("keeper.meet.beaten", 4, "You have put me down before. I kept the chair warm.", f => f.Beaten > 0);
            meet.Notice("keeper.meet.lantern", 5, "You kept my lantern. Good. You will want it when you stay.", f => f.HasTheirHeirloom);
            meet.Notice("keeper.meet.crowd", 5, "{down} came down before you. I only ever needed one.", f => f.HouseDown >= 5);
            meet.Notice("keeper.meet.glutton", 4, "You are hungry. Good. The hungry come back.", f => f.Has(GeneId.Glutton));
            meet.Notice("keeper.meet.after", 3, "The boy at the gate will not speak to me. Tell him supper is on.", f => f.TrueEnd);

            // He fights with the moves of the others, one of them a phase, and says whose they are.
            var phase = new Part(lines, StorySpeaker.FirstKeeper, StoryMoment.Phase);
            phase.Pool("keeper.phase.2", "Lovely. My wife used to hit like that.", f => f.Phase == 2);
            phase.Pool("keeper.phase.3", "You know these arms. Some of them are yours.", f => f.Phase == 3);
            phase.Pool("keeper.phase.4", "And this one your own family taught me.", f => f.Phase >= 4);

            var victory = new Part(lines, StorySpeaker.FirstKeeper, StoryMoment.Victory);
            victory.Pool("keeper.victory.1", "There, there. You are home.");
            victory.Pool("keeper.victory.2", "So close. The next one will be just right.");
            victory.Memory("keeper.victory.kin", 2, "Both of you under my roof. At last.", f => f.ParentFell);

            var defeat = new Part(lines, StorySpeaker.FirstKeeper, StoryMoment.Defeat);
            defeat.Once("keeper.defeat.first", "Well done. The chair is yours. It always was.", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("keeper.defeat.1", "Sit down. You will be warm here. You will see.");
            defeat.Pool("keeper.defeat.2", "Oh, that was good. Do it again some time.");
        }

        private static void UltimateGalio(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.UltimateGalio, StoryMoment.Meet);
            meet.Once("ultimate.meet.first", "None shall pass. None shall leave.", First);
            meet.Pool("ultimate.meet.1", "All that time. It was your name on the gate.", f => !f.TrueEnd);
            meet.Pool("ultimate.meet.2", "I swept up your dead. I thought they were guests.", f => !f.TrueEnd);
            meet.Pool("ultimate.meet.after.1", "It comes back when he falls. The red. Be quick, cousin.", f => f.TrueEnd);
            meet.Pool("ultimate.meet.after.2", "I know how this one ends. I still have to stand here.", f => f.TrueEnd);

            var phase = new Part(lines, StorySpeaker.UltimateGalio, StoryMoment.Phase);
            phase.Pool("ultimate.phase.2", "I never took a day off. Not one.", f => f.Phase == 2);
            phase.Pool("ultimate.phase.3", "My grandfather's grandfather had a brother. Nobody told me.", f => f.Phase == 3);
            phase.Pool("ultimate.phase.4", "Why you? Look at me. Why you?", f => f.Phase >= 4);

            var victory = new Part(lines, StorySpeaker.UltimateGalio, StoryMoment.Victory);
            victory.Pool("ultimate.victory.1", "Now nobody leaves. Not you. Not me.");
            victory.Pool("ultimate.victory.2", "Who do I give the key to now?");

            var defeat = new Part(lines, StorySpeaker.UltimateGalio, StoryMoment.Defeat);
            defeat.Once("ultimate.defeat.first", "Take it. It was never heavy until today.", f => f.Beaten == 0 && !f.BeatenThisRun);
            defeat.Pool("ultimate.defeat.1", "All right. All right. I am back.");
            defeat.Pool("ultimate.defeat.2", "Thank you, cousin. Go on down. I will lock nothing.");
        }

        private static void Shade(List<StoryLine> lines)
        {
            var meet = new Part(lines, StorySpeaker.Shade, StoryMoment.Meet);
            meet.Pool("shade.meet.1", "You came back for me.");
            meet.Pool("shade.meet.recent", "Is my chair still empty?", f => f.YearsSince <= 8);
            meet.Pool("shade.meet.old", "I do not know you. The nose, though. I know the nose.", f => f.YearsSince >= 45);
            meet.Memory("shade.meet.parent.1", 1, "You were so small when I left.", f => f.ParentFell && f.AgeThen >= 0 && f.AgeThen <= 12);
            meet.Memory("shade.meet.parent.2", 1, "Do not stop because it is me.", f => f.ParentFell || f.IsTheirChild);
            meet.Memory("shade.meet.child", 1, "I told you I could do it.", f => f.IsTheirChild);
            meet.Memory("shade.meet.teacher", 1, "I taught you better than this. I hope.", f => f.WasTheirTeacher);

            var defeat = new Part(lines, StorySpeaker.Shade, StoryMoment.Defeat);
            defeat.Pool("shade.defeat.1", "Thank you. It was so loud in here.");
            defeat.Pool("shade.defeat.2", "Tell them I was brave.");
        }
    }
}
