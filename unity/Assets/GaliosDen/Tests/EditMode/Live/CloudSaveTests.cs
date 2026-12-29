using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Live;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The cloud save's rules against a small server in memory that answers as
    /// backend/cloudflare does: when a house goes up, when two devices meet,
    /// and what the switch and "erase" leave behind.
    /// </summary>
    public sealed class CloudSaveTests
    {
        /// <summary>The server's three save calls, in memory (backend/cloudflare/src/worker.js).</summary>
        private sealed class Server
        {
            public sealed class Row
            {
                public string Code;
                public long Rev;
            }

            public readonly Dictionary<string, Row> Saves = new Dictionary<string, Row>();

            public TransportResult Answer(string path, string json)
            {
                var b = (Dictionary<string, object>)OnlineJson.Parse(json);
                string key = (string)b["key"];
                Assert.That(HouseKey.IsKey(key), Is.True, json);
                Saves.TryGetValue(key, out var row);
                long rev = b.TryGetValue("rev", out var r) ? (long)r : 0;
                switch (path)
                {
                    case "rpc/save_put":
                        string code = (string)b["code"];
                        bool force = b.TryGetValue("force", out var f) && f is bool yes && yes;
                        if (row == null) row = Saves[key] = new Row { Rev = rev };
                        else if (row.Rev != rev && !force)
                            return Ok(row.Code == code ? $"{{\"ok\":true,\"rev\":{row.Rev},\"at\":5}}" : $"{{\"ok\":false,\"reason\":\"newer\",\"rev\":{row.Rev},\"code\":\"{row.Code}\",\"at\":5}}");
                        row.Code = code;
                        row.Rev++;
                        return Ok($"{{\"ok\":true,\"rev\":{row.Rev},\"at\":5}}");
                    case "rpc/save_get":
                        return Ok(row == null ? "{\"ok\":false,\"reason\":\"none\"}" : $"{{\"ok\":true,\"rev\":{row.Rev},\"at\":5,\"code\":\"{(row.Rev == rev ? string.Empty : row.Code)}\"}}");
                    case "rpc/save_drop":
                        Saves.Remove(key);
                        return Ok("{\"ok\":true}");
                    default:
                        return new TransportResult(true, 404, "{}");
                }
            }

            private static TransportResult Ok(string body) => new TransportResult(true, 200, body);
        }

        /// <summary>The line to the server: it can be down, slow, or lose an answer on the way back.</summary>
        private sealed class Line : IBoardTransport
        {
            public Server Server;
            public bool Down, Slow, LoseAnswers, TooMany;
            public readonly List<string> Calls = new List<string>();
            public readonly Queue<Action> Waiting = new Queue<Action>();
            public string LastJson;

            public void Post(string path, string json, Action<TransportResult> done)
            {
                Calls.Add(path.Substring("rpc/save_".Length));
                LastJson = json;
                if (Down)
                {
                    done(TransportResult.Failed());
                    return;
                }

                if (TooMany)
                {
                    done(new TransportResult(true, 429, "{\"reason\":\"rate\"}"));
                    return;
                }

                if (Slow)
                {
                    Waiting.Enqueue(() => done(Server.Answer(path, json)));
                    return;
                }

                var answer = Server.Answer(path, json);
                done(LoseAnswers ? TransportResult.Failed() : answer);
            }

            public int Count(string call) => Calls.Count(c => c == call);
        }

        /// <summary>A device: its house (a word stands for the whole family) and what it has stored.</summary>
        private sealed class Device : ICloudHouse
        {
            public string House = "founding";
            public string Text = string.Empty;
            public bool NoRoom;
            public int Written;

            public bool On { get; set; } = true;

            public int Descents { get; set; }

            public long Now { get; set; } = 1000;

            public string Write()
            {
                Written++;
                return "GABALIO1-" + House;
            }

            public bool Same(string code) => code.Split('~')[0] == ("GABALIO1-" + House).Split('~')[0];

            public string Stored => Text;

            public bool Store(string text)
            {
                if (NoRoom) return false;
                Text = text;
                return true;
            }
        }

        private Server _server;
        private Line _line;
        private Device _phone;
        private CloudSave _cloud;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _server = new Server();
            _line = new Line { Server = _server };
            _phone = new Device();
            _cloud = new CloudSave(_line, _phone);
            _now = 100;
        }

        private void Hall(double seconds = 1) => _cloud.Tick(_now += seconds, true);

        /// <summary>The house changes: a descent, or anything done in the Hall.</summary>
        private void Play(string house, bool descent = true)
        {
            _phone.House = house;
            if (descent) _phone.Descents++;
            _cloud.Changed();
        }

        /// <summary>The game is closed and opened again.</summary>
        private void Reopen()
        {
            _cloud = new CloudSave(_line, _phone);
            _line.Calls.Clear();
        }

        /// <summary>Another device that saves under the same key.</summary>
        private void Elsewhere(string house) => _line.Server.Answer("rpc/save_put", $"{{\"key\":\"{_cloud.Key}\",\"code\":\"GABALIO1-{house}\",\"rev\":{_server.Saves[_cloud.Key].Rev}}}");

        private string InTheCloud => _server.Saves.Count == 1 ? _server.Saves.Values.First().Code : _server.Saves.Count + " houses";

        // Going up

        [Test]
        public void Nothing_leaves_a_house_before_its_first_descent()
        {
            _cloud.Changed();
            for (int i = 0; i < 300; i++) Hall();
            Assert.That(_line.Calls, Is.Empty);
            Assert.That(_cloud.Key, Is.Empty);
            Assert.That(_phone.Text, Is.Empty, "and no key is made");
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.None));
        }

        [Test]
        public void After_the_first_descent_the_house_goes_up_under_a_key_of_its_own()
        {
            Play("one");
            _cloud.Tick(_now += 1, false);
            Assert.That(_line.Calls, Is.Empty, "not before the player is back in the Hall");
            Hall();
            Assert.That(HouseKey.IsKey(_cloud.Key), Is.True);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
            Assert.That(_cloud.SavedAt, Is.EqualTo(1000), "this device's own clock");
            string key = _cloud.Key;
            Reopen();
            Assert.That(_cloud.Key, Is.EqualTo(key), "kept for the next session");
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
        }

        [Test]
        public void It_goes_up_only_when_it_changed_and_at_most_once_a_minute()
        {
            Play("one");
            Hall();
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(1), "nothing changed");
            _cloud.Changed();
            Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(1), "a save of the very same house is not a change");

            Play("two");
            Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(2));
            int written = _phone.Written;
            Play("three", false);
            for (int i = 0; i < 58; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(2), "too soon");
            Assert.That(_phone.Written, Is.EqualTo(written), "and the house is not even written out while it waits");
            Play("four", false);
            for (int i = 0; i < 4; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(3));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-four"));
        }

        [Test]
        public void A_failure_is_silent_tried_again_later_and_less_often_each_time()
        {
            _line.Down = true;
            Play("one");
            Hall();
            Assert.That(_line.Calls.Count, Is.EqualTo(1));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Unreached));
            for (int i = 0; i < 3600; i++) Hall();
            Assert.That(_line.Calls.Count, Is.InRange(5, 14), "an hour without a server");

            _line.Down = false;
            for (int i = 0; i < 601; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
        }

        [Test]
        public void Too_many_calls_is_no_conflict_and_no_loss_only_later()
        {
            Play("one");
            Hall();
            Play("two");
            _line.TooMany = true;
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(2));
            Assert.That(_cloud.Newer, Is.Null);
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Unreached));
            for (int i = 0; i < 55; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(2), "it does not press on");

            Reopen();
            Hall();
            Assert.That(_cloud.Newer, Is.Null, "the first question of a session is refused the same way");
            CloudFetch got = null;
            _cloud.Fetch(HouseKey.Make(), f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.Unreached), "and so is a key");
            _phone.On = false;
            _cloud.Switched();
            Hall();
            Assert.That(_server.Saves.Count, Is.EqualTo(1), "and a deletion waits its turn");
            _phone.On = true;
            _cloud.Switched();

            _line.TooMany = false;
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
        }

        [Test]
        public void Leaving_the_page_does_not_wait_out_the_minute_but_never_hammers_the_server()
        {
            Play("one");
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
            for (int i = 0; i < 12; i++) Hall();
            Play("two");
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"), "the minute is not over");
            _cloud.Leaving(_now, true);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));

            // Away and back, again and again: every ten seconds at most, and only with something new.
            int sent = _line.Count("put");
            for (int i = 0; i < 60; i++)
            {
                _now += 1;
                Play("flicker " + i);
                _cloud.Leaving(_now, true);
            }

            Assert.That(_line.Count("put") - sent, Is.InRange(5, 6));
            sent = _line.Calls.Count;
            _now += 30;
            _cloud.Leaving(_now, true);
            int last = _line.Calls.Count;
            _now += 30;
            _cloud.Leaving(_now, true);
            Assert.That(_line.Calls.Count, Is.EqualTo(last), "nothing new, nothing sent");
            Assert.That(last - sent, Is.LessThanOrEqualTo(1));
            Play("in the den");
            _now += 30;
            _cloud.Leaving(_now, false);
            Assert.That(_line.Calls.Count, Is.EqualTo(last), "a descent is not sent from the middle");
        }

        [Test]
        public void Without_room_for_its_key_a_house_stays_at_home()
        {
            _phone.NoRoom = true;
            Play("one");
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(_line.Calls, Is.Empty, "a key that cannot be kept would lose the copy");
            _phone.NoRoom = false;
            for (int i = 0; i < 700; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
        }

        [Test]
        public void An_answer_that_never_comes_does_not_stop_it_for_good()
        {
            _line.Slow = true;
            Play("one");
            Hall();
            for (int i = 0; i < 30; i++) Hall();
            Assert.That(_line.Calls.Count, Is.EqualTo(1), "one at a time");
            _line.Slow = false;
            _line.Waiting.Clear();
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
        }

        // Two devices

        [Test]
        public void A_session_asks_first_and_goes_on_quietly_when_nothing_happened_elsewhere()
        {
            Play("one");
            Hall();
            Reopen();
            Hall();
            Hall();
            Assert.That(_line.Calls, Is.EqualTo(new[] { "get" }));
            Assert.That(_cloud.Newer, Is.Null);
            Play("two");
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));
        }

        [Test]
        public void A_house_played_elsewhere_waits_for_the_players_word_and_nothing_goes_up_meanwhile()
        {
            Play("one");
            Hall();
            Elsewhere("tablet");
            Reopen();
            Hall();
            Assert.That(_cloud.Newer, Is.Not.Null);
            Assert.That(_cloud.Newer.Code, Is.EqualTo("GABALIO1-tablet"));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Waiting));
            Play("two");
            for (int i = 0; i < 300; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(0));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-tablet"), "untouched");
        }

        [Test]
        public void Keeping_this_house_sends_it_over_the_other()
        {
            Play("one");
            Hall();
            Elsewhere("tablet");
            Reopen();
            Hall();
            _cloud.KeepThis();
            Assert.That(_cloud.Newer, Is.Null);
            Hall();
            Assert.That(_line.LastJson, Does.Contain("\"force\":true"));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
            Play("two");
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_line.LastJson, Does.Not.Contain("force"), "only that once");
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));
        }

        [Test]
        public void Taking_the_other_house_puts_this_device_in_step()
        {
            Play("one");
            Hall();
            Elsewhere("tablet");
            Reopen();
            Hall();
            var newer = _cloud.Newer;
            _phone.House = "tablet";
            _cloud.Changed();
            _cloud.Took(newer);
            Assert.That(_cloud.Newer, Is.Null);
            for (int i = 0; i < 100; i++) Hall();
            Assert.That(_line.Count("put"), Is.EqualTo(0), "the same house need not go up again");
            Play("tablet, played on");
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-tablet, played on"));
            Assert.That(_cloud.Newer, Is.Null);
        }

        [Test]
        public void Put_off_the_question_waits_and_so_does_the_cloud_until_the_next_session()
        {
            Play("one");
            Hall();
            Elsewhere("tablet");
            Reopen();
            Hall();
            Assert.That(_cloud.Asks, Is.True);
            _cloud.Later();
            Assert.That(_cloud.Asks, Is.False, "not asked again by itself");
            Assert.That(_cloud.Newer, Is.Not.Null, "but still there for the backup page");
            Play("two");
            for (int i = 0; i < 300; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-tablet"));
            Reopen();
            Hall();
            Assert.That(_cloud.Asks, Is.True);
        }

        [Test]
        public void Another_device_saving_during_the_session_is_met_at_the_next_upload()
        {
            Play("one");
            Hall();
            Elsewhere("tablet");
            Play("two");
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_cloud.Newer.Code, Is.EqualTo("GABALIO1-tablet"));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-tablet"));
        }

        [Test]
        public void The_same_house_saved_elsewhere_is_no_question()
        {
            // After the "~" stands what a new day alone changes.
            Play("one~monday");
            Hall();
            Elsewhere("one~tuesday");
            Reopen();
            Hall();
            Assert.That(_cloud.Newer, Is.Null);
            Play("two");
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));
        }

        [Test]
        public void An_answer_lost_on_the_way_never_makes_a_house_its_own_rival()
        {
            Play("one");
            _line.LoseAnswers = true;
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"), "it arrived, but the phone does not know");
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Unreached));
            _line.LoseAnswers = false;
            Play("two");
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(_cloud.Newer, Is.Null);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));

            // Two that never arrived, then one that did but was not answered.
            _line.Down = true;
            Play("two and a half");
            for (int i = 0; i < 70; i++) Hall();
            _line.Down = false;
            _line.LoseAnswers = true;
            Play("two and three quarters");
            for (int i = 0; i < 200 && InTheCloud == "GABALIO1-two"; i++) Hall();
            _line.LoseAnswers = false;
            Play("almost three");
            for (int i = 0; i < 700; i++) Hall();
            Assert.That(_cloud.Newer, Is.Null);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-almost three"));

            // The same, with the game closed in between.
            _line.LoseAnswers = true;
            Play("three");
            Hall();
            _line.LoseAnswers = false;
            Reopen();
            Play("four");
            for (int i = 0; i < 200; i++) Hall();
            Assert.That(_cloud.Newer, Is.Null);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-four"));
        }

        [Test]
        public void A_copy_the_server_no_longer_has_goes_up_again()
        {
            Play("one");
            Hall();
            _server.Saves.Clear();
            Reopen();
            Hall();
            Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
        }

        // The switch and "erase"

        [Test]
        public void Switched_off_the_copy_is_dropped_and_nothing_else_is_sent()
        {
            Play("one");
            Hall();
            string key = _cloud.Key;
            _phone.On = false;
            _cloud.Switched();
            _line.Calls.Clear();
            Hall();
            Assert.That(_server.Saves, Is.Empty);
            Play("two");
            for (int i = 0; i < 300; i++) Hall();
            Assert.That(_line.Calls, Is.EqualTo(new[] { "drop" }));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Off));

            _phone.On = true;
            _cloud.Switched();
            for (int i = 0; i < 3; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-two"));
            Assert.That(_cloud.Key, Is.EqualTo(key), "the key the player wrote down is still the one");
        }

        [Test]
        public void A_drop_that_could_not_be_sent_is_sent_later_even_after_a_restart()
        {
            Play("one");
            Hall();
            _line.Down = true;
            _phone.On = false;
            _cloud.Switched();
            Hall();
            Assert.That(_server.Saves.Count, Is.EqualTo(1));
            Reopen();
            _line.Down = false;
            for (int i = 0; i < 3; i++) _cloud.Tick(_now += 1, false);
            Assert.That(_server.Saves, Is.Empty);
            for (int i = 0; i < 900; i++) Hall();
            Assert.That(_line.Calls, Is.EqualTo(new[] { "drop" }));
        }

        [Test]
        public void Off_and_on_again_before_the_drop_went_out_keeps_the_copy()
        {
            Play("one");
            Hall();
            _phone.On = false;
            _cloud.Switched();
            _phone.On = true;
            _cloud.Switched();
            _line.Calls.Clear();
            for (int i = 0; i < 70; i++) Hall();
            Assert.That(_line.Count("drop"), Is.EqualTo(0));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
            Assert.That(_cloud.Newer, Is.Null);
        }

        [Test]
        public void Switched_on_again_the_house_does_not_stay_without_a_copy_for_a_whole_minute()
        {
            Play("one");
            Hall();
            _phone.On = false;
            _cloud.Switched();
            Hall();
            Assert.That(_server.Saves, Is.Empty);
            _phone.On = true;
            _cloud.Switched();
            for (int i = 0; i < 12; i++) Hall();
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));

            // Somebody playing with the switch does not hammer the server either.
            _line.Calls.Clear();
            for (int i = 0; i < 60; i++)
            {
                _phone.On = !_phone.On;
                _cloud.Switched();
                Hall();
            }

            Assert.That(_line.Count("put"), Is.LessThanOrEqualTo(6));
        }

        [Test]
        public void A_house_on_its_way_up_when_it_is_switched_off_is_dropped_after_it_landed()
        {
            _line.Slow = true;
            Play("one");
            Hall();
            _phone.On = false;
            _cloud.Switched();
            Hall();
            Assert.That(_line.Calls, Is.EqualTo(new[] { "put" }), "the drop waits, or the copy could land behind it");
            _line.Slow = false;
            _line.Waiting.Dequeue()();
            Hall();
            Assert.That(_line.Calls, Is.EqualTo(new[] { "put", "drop" }));
            Assert.That(_server.Saves, Is.Empty);
        }

        [Test]
        public void Erased_the_copy_goes_too_and_the_next_house_gets_a_new_key()
        {
            Play("one");
            Hall();
            string key = _cloud.Key;
            _phone.House = "founding";
            _phone.Descents = 0;
            _cloud.Erased();
            Assert.That(_cloud.Key, Is.Empty);
            Hall();
            Assert.That(_server.Saves, Is.Empty);
            Play("another");
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_cloud.Key, Is.Not.EqualTo(key).And.Not.Empty);
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-another"));
        }

        [Test]
        public void Erased_with_its_house_on_the_way_up_the_answer_belongs_to_nobody()
        {
            _line.Slow = true;
            Play("one");
            Hall();
            _phone.Descents = 0;
            _cloud.Erased();
            _line.Slow = false;
            _line.Waiting.Dequeue()();
            Assert.That(_cloud.Key, Is.Empty);
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.None));
            Hall();
            Assert.That(_server.Saves, Is.Empty);
        }

        // The key on another device

        [Test]
        public void A_key_brings_its_house_and_this_device_goes_on_under_it()
        {
            string far = HouseKey.Make();
            _server.Saves[far] = new Server.Row { Code = "GABALIO1-far", Rev = 7 };
            Play("one");
            Hall();
            string mine = _cloud.Key;

            CloudFetch got = null;
            _cloud.Fetch(far, f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.House));
            Assert.That(got.Code, Is.EqualTo("GABALIO1-far"));
            Assert.That(_cloud.Key, Is.EqualTo(mine), "nothing changes before the player's yes");

            _phone.House = "far";
            _cloud.Moved(got);
            Assert.That(_cloud.Key, Is.EqualTo(far));
            Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.Saved));
            Play("far, played on");
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_server.Saves[far].Code, Is.EqualTo("GABALIO1-far, played on"));
            Assert.That(_server.Saves[mine].Code, Is.EqualTo("GABALIO1-one"), "the house that was here keeps its own copy");

            // And back: the kept house returns to its own key.
            _phone.House = "one";
            _cloud.BroughtBack();
            Assert.That(_cloud.Key, Is.EqualTo(mine));
            Play("one, played on");
            for (int i = 0; i < 61; i++) Hall();
            Assert.That(_server.Saves[mine].Code, Is.EqualTo("GABALIO1-one, played on"));
            Assert.That(_server.Saves[far].Code, Is.EqualTo("GABALIO1-far, played on"));
            Assert.That(_cloud.Newer, Is.Null);
        }

        [Test]
        public void A_house_from_a_code_goes_on_under_this_devices_key()
        {
            Play("one");
            Hall();
            string mine = _cloud.Key;
            _phone.House = "from a code";
            _cloud.CameByCode();
            for (int i = 0; i < 62; i++) Hall();
            Assert.That(_cloud.Key, Is.EqualTo(mine));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-from a code"));
            _phone.House = "one";
            _cloud.BroughtBack();
            for (int i = 0; i < 62; i++) Hall();
            Assert.That(_cloud.Key, Is.EqualTo(mine));
            Assert.That(InTheCloud, Is.EqualTo("GABALIO1-one"));
        }

        [Test]
        public void A_key_without_a_house_no_server_and_the_switch_off_are_told_apart()
        {
            CloudFetch got = null;
            _cloud.Fetch(HouseKey.Make(), f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.Nothing));
            _line.Down = true;
            _cloud.Fetch(HouseKey.Make(), f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.Unreached));
            _phone.On = false;
            _line.Calls.Clear();
            _cloud.Fetch(HouseKey.Make(), f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.Off));
            Assert.That(_line.Calls, Is.Empty);
        }

        // The reminder

        [Test]
        public void This_devices_own_key_brings_nothing_new_unless_the_house_was_played_elsewhere()
        {
            Play("one");
            Hall();
            CloudFetch got = null;
            _cloud.Fetch(_cloud.Key, f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.Own));
            var row = _server.Saves[_cloud.Key];
            row.Code = "GABALIO1-elsewhere";
            row.Rev++;
            _cloud.Fetch(_cloud.Key, f => got = f);
            Assert.That(got.Found, Is.EqualTo(CloudFound.House));
            Assert.That(got.Code, Is.EqualTo("GABALIO1-elsewhere"));
            string key = _cloud.Key;
            _phone.House = "elsewhere";
            _cloud.Moved(got);
            Assert.That(_cloud.Key, Is.EqualTo(key));
            _cloud.BroughtBack();
            Assert.That(_cloud.Key, Is.EqualTo(key), "there is no other key to go back to");
        }

        [Test]
        public void After_the_third_descent_it_reminds_once_that_there_is_a_key()
        {
            Play("one");
            Hall();
            Play("two");
            Assert.That(_cloud.Remind(), Is.False);
            Play("three");
            Assert.That(_cloud.Remind(), Is.True);
            Assert.That(_cloud.Remind(), Is.False);
            Reopen();
            Assert.That(_cloud.Remind(), Is.False, "nor in a later session");
        }

        [Test]
        public void There_is_no_reminder_of_a_key_that_opens_nothing()
        {
            _line.Down = true;
            for (int i = 0; i < 4; i++) Play("house " + i);
            Hall();
            Assert.That(_cloud.Remind(), Is.False, "never saved");
            _line.Down = false;
            for (int i = 0; i < 100; i++) Hall();
            _phone.On = false;
            Assert.That(_cloud.Remind(), Is.False, "switched off");
            _phone.On = true;
            Assert.That(_cloud.Remind(), Is.True);
        }

        // What is stored

        [Test]
        public void A_state_that_cannot_be_read_starts_over_and_stops_nothing()
        {
            foreach (string text in new[] { "", "not json", "[]", "{\"key\":\"short\",\"rev\":4}", "{\"key\":7}" })
            {
                _phone.Text = text;
                Reopen();
                Assert.That(_cloud.Key, Is.Empty, text);
                Assert.That(_cloud.Status, Is.EqualTo(CloudStatus.None), text);
            }
        }

        [TestCase(null, true)]
        [TestCase("a \"quoted\" \\ text\n", false)]
        public void The_answers_are_read(string code, bool ok)
        {
            var j = new System.Text.StringBuilder("{\"ok\":" + (ok ? "true" : "false") + ",");
            OnlineJson.Field(j, "code", code).Append(",\"reason\":\"newer\",\"rev\":12,\"at\":1766966400000}");
            var answer = OnlineJson.Save(j.ToString());
            Assert.That(answer.Ok, Is.EqualTo(ok));
            Assert.That(answer.Code, Is.EqualTo(code ?? string.Empty));
            Assert.That(answer.Rev, Is.EqualTo(12));
            Assert.That(answer.Reason, Is.EqualTo("newer"));
            Assert.That(OnlineJson.Save("[]"), Is.Null);
            Assert.That(OnlineJson.Save("{\"reason\":\"busy\"}"), Is.Null, "an error page is no answer");
            Assert.That(OnlineJson.Save("<html>"), Is.Null);
        }
    }
}
