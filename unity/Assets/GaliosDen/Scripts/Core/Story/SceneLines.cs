using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Story
{
    /// <summary>Who says a line of a scene. Saved nowhere; a voice is cast by it.</summary>
    public enum SceneSpeaker
    {
        /// <summary>The voice that tells the story.</summary>
        Narrator,
        Gabalio,
        Hexmother,
        Colossus,
        ShadeKnight,
        FirstKeeper,

        /// <summary>Words that are only read: a line with a name or a number in it.</summary>
        Text,
    }

    /// <summary>
    /// One spoken line of a scene: its id (a recording is found by it), who
    /// says it, the words in English and the seconds the reading takes. A
    /// line meant for a voice has no names or numbers in it.
    /// </summary>
    public sealed class SceneWords
    {
        internal SceneWords(string id, SceneSpeaker speaker, double seconds, string text)
        {
            Id = id;
            Speaker = speaker;
            Seconds = seconds;
            Text = text;
        }

        public string Id { get; }

        public SceneSpeaker Speaker { get; }

        /// <summary>How long the line takes to say at the scene's pace. A recording that runs longer is waited for.</summary>
        public double Seconds { get; }

        public string Text { get; }
    }

    /// <summary>
    /// Every spoken line of the scenes, in the order they are met. The order
    /// inside a scene and the shot each belongs to are in
    /// <see cref="Meta.Scenes"/>; what the wardens say in a fight is not here.
    /// <para>
    /// What a player may learn, and when: at the gate only what everyone
    /// says; from each warden one thing about the den or the family; from the
    /// First Keeper what the den was for; at the end, whose place it was.
    /// </para>
    /// </summary>
    public static class SceneLines
    {
        private static readonly SceneWords[] Table =
        {
            // The opening: what everyone says.
            new SceneWords("narrator.open.1", SceneSpeaker.Narrator, 6.0, "The First Keeper dug a den under the mountain and filled it with the valley's gold."),
            new SceneWords("narrator.open.2", SceneSpeaker.Narrator, 5.6, "He left the gate to his own blood. Gabalio has stood at it ever since."),
            new SceneWords("narrator.open.3", SceneSpeaker.Narrator, 4.8, "Many went down for the gold. The den kept most of them."),
            new SceneWords("narrator.open.4", SceneSpeaker.Narrator, 5.8, "Now it is your family's turn. When one of you falls, the next one goes."),

            // Gabalio at the gate: he will be back, and he has noticed something.
            new SceneWords("galio.fall.1", SceneSpeaker.Gabalio, 5.0, "Go on, then. Stone gets up again. You people don't."),
            new SceneWords("galio.fall.2", SceneSpeaker.Gabalio, 4.4, "You stand the way he stood. Has nobody told you?"),

            // The Hexmother: who writes the names, and that there were two sons.
            new SceneWords("hex.fall.1", SceneSpeaker.Hexmother, 6.0, "I write down every name that comes through that gate. Yours is already dry."),
            new SceneWords("hex.fall.2", SceneSpeaker.Hexmother, 4.0, "I had two sons. One was given the gate."),
            new SceneWords("hex.fall.3", SceneSpeaker.Hexmother, 3.4, "Nobody ever asks about the other one."),

            // The Bone Colossus: who it is made of.
            new SceneWords("narrator.colossus.1", SceneSpeaker.Narrator, 5.0, "The forge was as far as they got. Somebody found a use for them."),
            new SceneWords("colossus.fall.1", SceneSpeaker.Colossus, 4.0, "Thank you. It was getting crowded in here."),
            new SceneWords("narrator.colossus.2", SceneSpeaker.Narrator, 2.6, "Some of them were family."),

            // The Shade Knight: the first of the house who ever went down.
            new SceneWords("knight.fall.1", SceneSpeaker.ShadeKnight, 6.4, "You fight the way I did. I taught it at home, before anyone wrote the family down."),
            new SceneWords("knight.fall.2", SceneSpeaker.ShadeKnight, 5.8, "They offered me a place here. I took it, so that somebody would remember me."),
            new SceneWords("knight.fall.3", SceneSpeaker.ShadeKnight, 4.6, "You have never heard of me. No. I can see that."),

            // The First Keeper: what the den was for.
            new SceneWords("keeper.fall.1", SceneSpeaker.FirstKeeper, 5.4, "So it was you. Good. I was beginning to think nobody was left."),
            new SceneWords("keeper.fall.2", SceneSpeaker.FirstKeeper, 5.0, "The gold was bait. I had to get you down here somehow."),
            new SceneWords("keeper.fall.3", SceneSpeaker.FirstKeeper, 4.2, "I had two sons. The younger got the gate."),
            new SceneWords("keeper.fall.4", SceneSpeaker.FirstKeeper, 5.8, "The elder got nothing. I wanted his children hungry enough to come back."),
            new SceneWords("keeper.fall.5", SceneSpeaker.FirstKeeper, 5.6, "And here you are. Take the lantern. This place is yours now."),
            new SceneWords("narrator.keeper.1", SceneSpeaker.Narrator, 4.6, "Far above, the one at the gate heard every word."),
            new SceneWords("narrator.keeper.2", SceneSpeaker.Narrator, 5.4, "For the first time since he was put there, he walks away from it."),

            // Gabalio's end.
            new SceneWords("galio.end.1", SceneSpeaker.Gabalio, 5.4, "I have stood at that gate longer than your family has had a name."),
            new SceneWords("galio.end.2", SceneSpeaker.Gabalio, 4.8, "It was never for me. He could have said so."),
            new SceneWords("galio.end.3", SceneSpeaker.Gabalio, 4.2, "Here, cousin. I am tired of saying no."),
            new SceneWords("narrator.end.1", SceneSpeaker.Narrator, 4.4, "No keeper ever used it to let anybody out."),
            new SceneWords("narrator.end.2", SceneSpeaker.Narrator, 4.8, "The gate stays open. There are still people down there."),
            new SceneWords("narrator.end.3", SceneSpeaker.Narrator, 4.4, "And the den is deeper than anyone ever wrote down."),
        };

        private static readonly Dictionary<string, SceneWords> ById = Index();

        /// <summary>Every line a voice can be recorded for.</summary>
        public static IReadOnlyList<SceneWords> All => Table;

        /// <summary>The line with this id.</summary>
        public static SceneWords Get(string id) =>
            ById.TryGetValue(id ?? string.Empty, out var words) ? words : throw new ArgumentOutOfRangeException(nameof(id), id, "No scene line has this id.");

        private static Dictionary<string, SceneWords> Index()
        {
            var index = new Dictionary<string, SceneWords>(StringComparer.Ordinal);
            foreach (var words in Table) index.Add(words.Id, words);
            return index;
        }
    }
}
