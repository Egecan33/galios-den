using System;
using System.Collections.Generic;
using GaliosDen.Core.Live;
using GaliosDen.Game.Platform;
using NUnit.Framework;

namespace GaliosDen.Platform.Tests
{
    /// <summary>
    /// A tab closed while the house goes up: the server has it, the answer
    /// never came and the browser's own store had no time to write. The next
    /// visit must know the house as its own and not speak of another device.
    /// </summary>
    public sealed class PageNotesTests
    {
        /// <summary>A browser's IndexedDB: what is written while the page closes is lost.</summary>
        private sealed class LateStore : ISaveStore
        {
            private readonly Dictionary<string, string> _kept = new Dictionary<string, string>();

            public bool Closing;

            public string Read(string key) => _kept.TryGetValue(key, out var text) ? text : string.Empty;

            public void Write(string key, string text)
            {
                if (!Closing) _kept[key] = text;
            }

            public void Delete(string key) => _kept.Remove(key);
        }

        /// <summary>One house on the server; with <see cref="Gone"/> nobody is left to hear the answer.</summary>
        private sealed class Server : IBoardTransport
        {
            public string Code;
            public long Rev;
            public bool Gone;

            public void Post(string path, string json, Action<TransportResult> done)
            {
                var b = (Dictionary<string, object>)OnlineJson.Parse(json);
                string answer;
                if (path == CloudCalls.Put && (long)b["rev"] == Rev)
                {
                    Code = (string)b["code"];
                    Rev++;
                    answer = $"{{\"ok\":true,\"rev\":{Rev}}}";
                }
                else if (path == CloudCalls.Put) answer = $"{{\"ok\":false,\"reason\":\"newer\",\"rev\":{Rev},\"code\":\"{Code}\"}}";
                else answer = $"{{\"ok\":true,\"rev\":{Rev},\"code\":\"{((long)b["rev"] == Rev ? string.Empty : Code)}\"}}";
                if (!Gone) done(new TransportResult(true, 200, answer));
            }
        }

        private sealed class House : ICloudHouse
        {
            private readonly SaveService _saves;

            public House(SaveService saves, string text)
            {
                _saves = saves;
                Text = text;
            }

            public string Text { get; set; }
            public bool On => true;
            public int Descents => 1;
            public string Write() => Text;
            public bool Same(string code) => code == Text;
            public string Stored => _saves.CloudText;
            public bool Store(string text) => _saves.KeepCloud(text);
            public long Now => 1;
        }

        [TearDown]
        public void TearDown() => PageNotes.PageOverride = null;

        [TestCase(true, false)]
        [TestCase(false, true, Description = "without the page's notes the false question comes: this is what they are for")]
        public void A_house_sent_as_the_tab_closed_is_known_again(bool notes, bool asked)
        {
            PageNotes.PageOverride = notes ? new Dictionary<string, string>() : null;
            var store = new LateStore();
            var server = new Server();

            var house = new House(new SaveService(store), "first");
            var cloud = new CloudSave(server, house);
            cloud.Tick(0, true);
            Assert.That(server.Rev, Is.EqualTo(1));

            store.Closing = server.Gone = true;
            house.Text = "second";
            cloud.Changed();
            cloud.Leaving(30, true);
            Assert.That(server.Code, Is.EqualTo("second"), "it went up as the tab closed");

            store.Closing = server.Gone = false;
            var later = new House(new SaveService(store), "played on since");
            var next = new CloudSave(server, later);
            next.Tick(0, true);
            Assert.That(next.Asks, Is.EqualTo(asked));
            if (asked) return;
            next.Tick(1, true);
            Assert.That(server.Code, Is.EqualTo("played on since"));
        }

        [Test]
        public void Reset_all_progress_takes_the_note_away_too()
        {
            PageNotes.PageOverride = new Dictionary<string, string>();
            var saves = new SaveService(new LateStore());
            Assert.That(saves.KeepCloud("a note"), Is.True);
            Assert.That(PageNotes.PageOverride[SaveService.CloudKey], Is.EqualTo("a note"));
            saves.EraseAll();
            Assert.That(saves.CloudText, Is.Empty);
            Assert.That(PageNotes.PageOverride, Is.Empty);
        }
    }
}
