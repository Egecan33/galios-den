using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Modes;
using NUnit.Framework;

namespace GaliosDen.Tests.Live
{
    public sealed class DescentNoteTests
    {
        [Test]
        public void A_note_holds_the_class_the_floor_the_ending_and_the_mode_and_nothing_else() =>
            Assert.That(DescentNote.Of(GameModeId.Bloodline, HeroClassId.Knight, 3, DescentNote.Fell), Is.EqualTo("{\"c\":\"Knight\",\"f\":3,\"o\":\"fell\",\"m\":\"Bloodline\"}"));

        [Test]
        public void The_training_yard_is_no_descent() =>
            Assert.That(DescentNote.Of(GameModeId.TrainingYard, HeroClassId.Knight, 1, DescentNote.Left), Is.Null);

        [Test]
        public void The_server_knows_every_class_mode_and_ending()
        {
            string worker = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Here()), "../../../../../../backend/players/worker.js"));
            var words = Enum.GetNames(typeof(HeroClassId)).Concat(Enum.GetNames(typeof(GameModeId)).Where(m => m != nameof(GameModeId.TrainingYard)))
                .Concat(new[] { DescentNote.Fell, DescentNote.Escaped, DescentNote.Left });
            foreach (string word in words) Assert.That(worker, Does.Contain("\"" + word + "\""), word);
        }

        private static string Here([CallerFilePath] string path = null) => path;
    }
}
