using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GaliosDen.Core.Live
{
    /// <summary>The cloud save's calls on the server (backend/cloudflare).</summary>
    public static class CloudCalls
    {
        /// <summary>How each of them begins.</summary>
        public const string Prefix = "rpc/save_";

        public const string Put = Prefix + "put";
        public const string Get = Prefix + "get";
        public const string Drop = Prefix + "drop";
    }

    /// <summary>What a cloud save call came back with.</summary>
    public sealed class CloudAnswer
    {
        public bool Ok;

        /// <summary>Why not: "newer", "none", "key" or "code"; empty when it went well.</summary>
        public string Reason;

        public long Rev;

        /// <summary>The house on the server; empty when it need not travel.</summary>
        public string Code;
    }

    /// <summary>What the cloud save has to say for itself (Save backup shows it).</summary>
    public enum CloudStatus
    {
        /// <summary>Nothing saved online yet: that begins with the first descent.</summary>
        None,

        /// <summary>Online is off in Settings.</summary>
        Off,

        /// <summary>Saved online, at <see cref="CloudSave.SavedAt"/>.</summary>
        Saved,

        /// <summary>The last try got no answer. The save on this device is as it was.</summary>
        Unreached,

        /// <summary>The house was played on another device too; the player has not said which one stays.</summary>
        Waiting,
    }

    /// <summary>A house another device has saved under this key since, waiting for the player's word.</summary>
    public sealed class CloudOffer
    {
        internal CloudOffer(string code, long rev)
        {
            Code = code;
            Rev = rev;
        }

        public string Code { get; }

        internal long Rev { get; }
    }

    /// <summary>What a key opened.</summary>
    public enum CloudFound
    {
        House,

        /// <summary>The house that is here already, under its own key and as last saved.</summary>
        Own,

        /// <summary>No house is saved under this key.</summary>
        Nothing,

        Unreached,

        /// <summary>Online is off in Settings: nothing was asked.</summary>
        Off,
    }

    public sealed class CloudFetch
    {
        internal CloudFetch(CloudFound found, string key = null, string code = null, long rev = 0)
        {
            Found = found;
            Key = key;
            Code = code;
            Rev = rev;
        }

        public CloudFound Found { get; }

        public string Code { get; }

        internal string Key { get; }

        internal long Rev { get; }
    }

    /// <summary>The device's side: the house on it and the small text the cloud save keeps beside the save.</summary>
    public interface ICloudHouse
    {
        /// <summary>Settings, Online.</summary>
        bool On { get; }

        /// <summary>Descents the house has on record.</summary>
        int Descents { get; }

        /// <summary>The whole house as a code (BackupCode).</summary>
        string Write();

        /// <summary>Whether <paramref name="code"/> holds this very house, but for what a new day alone changes.</summary>
        bool Same(string code);

        /// <summary>What <see cref="Store"/> kept last; empty when nothing.</summary>
        string Stored { get; }

        /// <summary>False when there was no room.</summary>
        bool Store(string text);

        /// <summary>This device's clock, in milliseconds since 1970.</summary>
        long Now { get; }
    }

    /// <summary>
    /// What the cloud save remembers between sessions. It is the device's, not
    /// the house's: it lives beside the save under a key of its own and never
    /// travels in a backup code.
    /// </summary>
    internal sealed class CloudState
    {
        /// <summary>The house key; empty before the first upload.</summary>
        public string Key = string.Empty;

        /// <summary>The server's count of saves this device was last in step with.</summary>
        public long Rev;

        /// <summary>The house as it was then (<see cref="CloudSave.HashOf"/>).</summary>
        public string Hash = string.Empty;

        /// <summary>The houses sent since, without an answer: the server may have any one of them.</summary>
        public readonly List<string> Sent = new List<string>();

        /// <summary>When the server last had this house, by this device's clock.</summary>
        public long At;

        /// <summary>The key of the house that was here before one came in by its key: BRING BACK returns to it.</summary>
        public string OldKey = string.Empty;
        public long OldRev;

        /// <summary>The reminder of the key has been given.</summary>
        public bool Told;

        /// <summary>Keys whose copies are still to be deleted on the server.</summary>
        public readonly List<string> Drops = new List<string>();

        public string Write()
        {
            var j = new StringBuilder(256).Append('{');
            OnlineJson.Field(j, "key", Key).Append(',');
            OnlineJson.Field(j, "rev", Rev).Append(',');
            OnlineJson.Field(j, "hash", Hash).Append(',');
            OnlineJson.Field(j, "sent", string.Join(" ", Sent)).Append(',');
            OnlineJson.Field(j, "at", At).Append(',');
            OnlineJson.Field(j, "oldKey", OldKey).Append(',');
            OnlineJson.Field(j, "oldRev", OldRev).Append(',');
            OnlineJson.Field(j, "told", Told ? 1 : 0).Append(',');
            return OnlineJson.Field(j, "drops", string.Join(" ", Drops)).Append('}').ToString();
        }

        /// <summary>Reads what <see cref="Write"/> wrote; anything else is a device that never saved online.</summary>
        public static CloudState Read(string text)
        {
            var state = new CloudState();
            if (!(OnlineJson.Parse(text) is Dictionary<string, object> o)) return state;
            foreach (string key in (OnlineJson.Str(o, "drops") ?? string.Empty).Split(' '))
                if (HouseKey.IsKey(key)) state.Drops.Add(key);
            state.Told = OnlineJson.Num(o, "told") == 1;
            string own = OnlineJson.Str(o, "key");
            if (!HouseKey.IsKey(own)) return state;
            state.Key = own;
            state.Rev = Math.Max(0, OnlineJson.Num(o, "rev"));
            state.Hash = OnlineJson.Str(o, "hash") ?? string.Empty;
            state.Sent.AddRange((OnlineJson.Str(o, "sent") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            state.At = OnlineJson.Num(o, "at");
            string old = OnlineJson.Str(o, "oldKey");
            if (HouseKey.IsKey(old))
            {
                state.OldKey = old;
                state.OldRev = Math.Max(0, OnlineJson.Num(o, "oldRev"));
            }

            return state;
        }
    }

    /// <summary>
    /// The cloud save's rules (unity/DESIGN.md, "The cloud save"). The house
    /// goes up from the Hall when it changed, at most once a minute and never
    /// before its first descent. The server counts the saves under a key: one
    /// that another device has made since is never written over, it waits as
    /// <see cref="Newer"/> until the player has said which house stays. No
    /// failure is reported or reaches the save on the device; the next try
    /// comes later. The game calls <see cref="Tick"/> every frame.
    /// </summary>
    public sealed class CloudSave
    {
        /// <summary>Seconds between two uploads, and until the first try after a failure.</summary>
        public const double Gap = 60;

        /// <summary>Seconds since the last upload after which leaving the page, or switching Online on again, may send another.</summary>
        public const double LeavingGap = 10;

        /// <summary>The longest wait after failures in a row (each doubles the last).</summary>
        public const double LongestWait = 600;

        /// <summary>Seconds after which an answer is no longer expected (the transport gives up long before).</summary>
        public const double AnswerWait = 45;

        /// <summary>Descents after which the player is told of the key, once.</summary>
        public const int RemindAfter = 3;

        private const int MostSent = 32;

        private readonly IBoardTransport _transport;
        private readonly ICloudHouse _house;
        private readonly CloudState _state;

        private double _now;
        private double _nextTry = double.NegativeInfinity;
        private double _nextPut = double.NegativeInfinity;
        private double _lastPut = double.NegativeInfinity;
        private double _nextDrop = double.NegativeInfinity;
        private double _askedAt;
        private int _failures;
        private bool _failed;
        private bool _met;
        private bool _changed = true;
        private bool _force;
        private bool _later;

        // One call at a time. A call belongs to a round; when the key changes hands a new round begins and what still comes back is nobody's.
        private bool _busy;
        private int _call;
        private int _round;

        public CloudSave(IBoardTransport transport, ICloudHouse house)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _state = CloudState.Read(house.Stored);
        }

        /// <summary>The house key, sixteen letters; empty before the first upload.</summary>
        public string Key => _state.Key;

        /// <summary>When the server last had this house, by this device's clock (milliseconds since 1970).</summary>
        public long SavedAt => _state.At;

        /// <summary>The house another device has saved since, or null.</summary>
        public CloudOffer Newer { get; private set; }

        /// <summary>True when the player should now be asked about <see cref="Newer"/>: it is there and was not put off.</summary>
        public bool Asks => Newer != null && !_later;

        public CloudStatus Status =>
            !_house.On ? CloudStatus.Off
            : Newer != null ? CloudStatus.Waiting
            : _failed ? CloudStatus.Unreached
            : _state.Rev > 0 ? CloudStatus.Saved
            : CloudStatus.None;

        /// <summary>The house may have changed: it is compared, and sent if so, at the next chance.</summary>
        public void Changed() => _changed = true;

        /// <summary>One step. <paramref name="now"/> is a clock in seconds; <paramref name="inHall"/> says the player is in the Hall with no descent under way.</summary>
        public void Tick(double now, bool inHall)
        {
            _now = now;
            if (_busy)
            {
                if (now - _askedAt < AnswerWait) return;
                _call++; // given up: an answer that still comes finds nobody
                _busy = false;
                _changed = true;
                Failed();
            }

            if (_state.Drops.Count > 0)
            {
                if (now >= _nextDrop) Drop(_state.Drops[0]);
                return;
            }

            if (!_house.On || !inHall || Newer != null || now < _nextTry) return;
            if (_state.Key.Length > 0 && !_met) Meet();
            else if (_changed && _house.Descents > 0 && now >= _nextPut) Put();
        }

        /// <summary>The page or the app is being left and may not come back: what changed goes up now instead of at the end of the minute.</summary>
        public void Leaving(double now, bool inHall)
        {
            _nextPut = Math.Min(_nextPut, _lastPut + LeavingGap);
            Tick(now, inHall);
        }

        // ---------- The three calls ----------

        private void Post(string path, string json, Action<CloudAnswer> done)
        {
            int call = ++_call, round = _round;
            _busy = true;
            _askedAt = _now;
            _transport.Post(path, json, r =>
            {
                if (call != _call) return;
                _busy = false;
                if (round == _round) done(r.Ok ? OnlineJson.Save(r.Body) : null);
            });
        }

        /// <summary>The first Hall of a session: has another device saved this house since?</summary>
        private void Meet()
        {
            Post(CloudCalls.Get, Body(_state.Key).Append("}").ToString(), answer =>
            {
                if (answer == null || (!answer.Ok && answer.Reason != "none"))
                {
                    Failed();
                    return;
                }

                Reached();
                _met = true;
                _changed = true;
                if (!answer.Ok) InStep(0, string.Empty);
                else if (answer.Rev != _state.Rev) Found(answer);
            });
        }

        private void Put()
        {
            if (_state.Key.Length == 0)
            {
                _state.Key = HouseKey.Make();
                if (!Keep())
                {
                    // A key that cannot be kept would leave a copy nobody can open.
                    _state.Key = string.Empty;
                    _nextTry = _now + LongestWait;
                    return;
                }

                _met = true;
            }

            string code = _house.Write();
            string hash = HashOf(code);
            _changed = false;
            if (hash == _state.Hash && _state.Rev > 0 && !_force) return;
            if (!_state.Sent.Contains(hash)) _state.Sent.Add(hash);
            if (_state.Sent.Count > MostSent) _state.Sent.RemoveAt(0);
            Keep();
            var body = Body(_state.Key).Append(',');
            OnlineJson.Field(body, "code", code);
            if (_force) OnlineJson.Field(body.Append(','), "force", true);
            Post(CloudCalls.Put, body.Append('}').ToString(), answer =>
            {
                if (answer == null || (!answer.Ok && answer.Reason != "newer"))
                {
                    _changed = true;
                    Failed();
                    return;
                }

                Reached();
                if (!answer.Ok)
                {
                    _changed = true;
                    Found(answer);
                    return;
                }

                _force = false;
                _lastPut = _now;
                _nextPut = _now + Gap;
                InStep(answer.Rev, hash);
            });
        }

        /// <summary>The server has another save than the one this device knows of.</summary>
        private void Found(CloudAnswer answer)
        {
            string there = HashOf(answer.Code);
            if (_state.Sent.Contains(there) || there == _state.Hash)
                InStep(answer.Rev, there); // this device's own, whose answer was lost on the way
            else if (_house.Same(answer.Code))
                InStep(answer.Rev, HashOf(_house.Write()));
            else
            {
                Newer = new CloudOffer(answer.Code, answer.Rev);
                _later = false;
            }
        }

        private void Drop(string key)
        {
            Post(CloudCalls.Drop, OnlineJson.Field(new StringBuilder("{"), "key", key).Append('}').ToString(), answer =>
            {
                if (answer == null)
                {
                    _failures++;
                    _nextDrop = _now + Wait;
                    return;
                }

                _failures = 0;
                _state.Drops.Remove(key);
                if (key == _state.Key) InStep(0, string.Empty);
                else Keep();
            });
        }

        private StringBuilder Body(string key)
        {
            var j = new StringBuilder("{");
            OnlineJson.Field(j, "key", key).Append(',');
            return OnlineJson.Field(j, "rev", _state.Rev);
        }

        private void InStep(long rev, string hash)
        {
            _state.Rev = rev;
            _state.Hash = hash;
            _state.Sent.Clear();
            _state.At = rev > 0 ? _house.Now : 0;
            Keep();
        }

        private bool Keep() => _house.Store(_state.Write());

        private double Wait => Math.Min(LongestWait, Gap * Math.Pow(2, Math.Min(10, _failures - 1)));

        private void Failed()
        {
            _failed = true;
            _failures++;
            _nextTry = _now + Wait;
        }

        private void Reached()
        {
            _failed = false;
            _failures = 0;
            _nextTry = double.NegativeInfinity;
        }

        // ---------- The player's word ----------

        /// <summary>This device's house stays: it goes up over the other one at the next chance.</summary>
        public void KeepThis()
        {
            if (Newer == null) return;
            _state.Rev = Newer.Rev;
            Keep();
            Newer = null;
            _force = true;
            _changed = true;
            _nextPut = double.NegativeInfinity;
        }

        /// <summary>Not now: nothing goes up until the player has decided, in the next session or on the backup page.</summary>
        public void Later() => _later = true;

        /// <summary>The other house has taken this one's place on the device.</summary>
        public void Took(CloudOffer offer)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            Newer = null;
            _state.OldKey = string.Empty;
            InStep(offer.Rev, HashOf(_house.Write()));
        }

        /// <summary>The Online switch was flipped (<see cref="ICloudHouse.On"/> already says how). Off, the copies on the server are deleted; the key stays.</summary>
        public void Switched()
        {
            Newer = null;
            _force = false;
            _met = false;
            _changed = true;
            Reached();
            _nextDrop = double.NegativeInfinity;
            _nextPut = Math.Min(_nextPut, _lastPut + LeavingGap); // the copy may be gone: no need to wait out the minute
            if (_house.On) _state.Drops.RemoveAll(key => key == _state.Key || key == _state.OldKey);
            else DropAll();
            Keep();
        }

        /// <summary>The house was erased: its copies go too, and the next house gets a key of its own.</summary>
        public void Erased()
        {
            NewRound();
            DropAll();
            _state.Told = false;
            Rename(string.Empty, 0);
            _state.OldKey = string.Empty;
            Keep();
        }

        private void DropAll()
        {
            foreach (string key in new[] { _state.Key, _state.OldKey })
                if (key.Length > 0 && !_state.Drops.Contains(key)) _state.Drops.Add(key);
        }

        private void NewRound()
        {
            _round++;
            Newer = null;
            _force = false;
            _met = false;
            _changed = true;
            Reached();
            _nextPut = double.NegativeInfinity;
        }

        private void Rename(string key, long rev)
        {
            _state.Key = key;
            _state.Rev = rev;
            _state.Hash = string.Empty;
            _state.Sent.Clear();
            _state.At = 0;
        }

        // ---------- A key from another device ----------

        /// <summary>Asks for the house under <paramref name="key"/>. It answers once and changes nothing.</summary>
        public void Fetch(string key, Action<CloudFetch> done)
        {
            if (done == null) throw new ArgumentNullException(nameof(done));
            if (!_house.On)
            {
                done(new CloudFetch(CloudFound.Off));
                return;
            }

            var body = OnlineJson.Field(new StringBuilder("{"), "key", key).Append(',');
            _transport.Post(CloudCalls.Get, OnlineJson.Field(body, "rev", 0).Append('}').ToString(), r =>
            {
                var answer = r.Ok ? OnlineJson.Save(r.Body) : null;
                if (answer == null) done(new CloudFetch(CloudFound.Unreached));
                else if (!answer.Ok) done(new CloudFetch(CloudFound.Nothing));
                else if (key == _state.Key && answer.Rev == _state.Rev) done(new CloudFetch(CloudFound.Own));
                else done(new CloudFetch(CloudFound.House, key, answer.Code, answer.Rev));
            });
        }

        /// <summary>The house a key brought has taken this one's place: this device goes on under that key and remembers its old one.</summary>
        public void Moved(CloudFetch house)
        {
            if (house == null || house.Found != CloudFound.House) throw new ArgumentException("No house came.", nameof(house));
            NewRound();
            if (house.Key != _state.Key)
            {
                _state.OldKey = _state.Key;
                _state.OldRev = _state.Rev;
            }

            _state.Drops.Remove(house.Key);
            Rename(house.Key, house.Rev);
            _met = true;
            InStep(house.Rev, HashOf(_house.Write()));
        }

        /// <summary>A house came in by a backup code: it goes on under this device's key.</summary>
        public void CameByCode()
        {
            NewRound();
            _state.OldKey = string.Empty;
            Keep();
        }

        /// <summary>The house that was here before is back; if one had come by its key, each returns to its own.</summary>
        public void BroughtBack()
        {
            NewRound();
            if (_state.OldKey.Length > 0)
            {
                string key = _state.Key;
                long rev = _state.Rev;
                Rename(_state.OldKey, _state.OldRev);
                _state.OldKey = key;
                _state.OldRev = rev;
            }

            Keep();
        }

        // ---------- The reminder ----------

        /// <summary>The key is worth a word now, and none was said yet.</summary>
        public bool ReminderDue => !_state.Told && _house.On && _state.Rev > 0 && _house.Descents >= RemindAfter;

        /// <summary>True once in the life of a house on this device: it has a copy online and enough descents behind it to be worth a key written down.</summary>
        public bool Remind()
        {
            if (!ReminderDue) return false;
            _state.Told = true;
            Keep();
            return true;
        }

        /// <summary>A short fingerprint of a code (64-bit FNV-1a): enough to tell whether a house changed.</summary>
        public static string HashOf(string code)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in code ?? string.Empty) hash = unchecked((hash ^ c) * 1099511628211UL);
            return hash.ToString("x16", CultureInfo.InvariantCulture);
        }
    }
}
