using System;
using System.IO;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Persists the family as <see cref="SaveData"/> (v2) JSON in an
    /// <see cref="ISaveStore"/>: PlayerPrefs (IndexedDB on WebGL), or a file
    /// in the app's own folder on iOS and Android, replaced whole on every
    /// write. A v1 save (<see cref="ProgressionSnapshot"/>)
    /// is migrated on load: its upgrades become the manor, its records stay,
    /// a family is founded around them, and the old JSON is kept under a
    /// backup key. The family each session opened with is kept beside the
    /// save: when the save cannot be read, that one stands in and the
    /// unreadable JSON is backed up. Only without it does a new family start.
    /// A save written by a newer version of the game waits under a key of its
    /// own and comes back when the game can read it. No write throws: without
    /// room the spare copies go first, and the last whole save stays.
    /// </summary>
    public sealed class SaveService
    {
        public const string Key = "galiosden.save";
        public const string BackupKey = "galiosden.save.backup";

        /// <summary>The last save that was read whole: the family as the session before this one left it.</summary>
        public const string GoodKey = "galiosden.save.good";

        /// <summary>A save from a newer version of the game (an old page kept by the browser met it), kept until that version is back.</summary>
        public const string NewerKey = "galiosden.save.newer";

        /// <summary>The descent under way, saved at its safe points beside the family (unity/DESIGN.md, "Continuing a descent").</summary>
        public const string RunKey = "galiosden.run";

        /// <summary>What this device remembers of the cloud save: the house key and how far it is in step (Core.Live.CloudSave). Not part of the house, so not of its save or its codes.</summary>
        public const string CloudKey = "galiosden.cloud";

        private readonly string _key;
        private readonly string _backupKey;
        private readonly string _goodKey;
        private readonly string _newerKey;
        private readonly string _runKey;
        private readonly string _cloudKey;
        private readonly string _slot;

        /// <summary>
        /// The family's save. A <paramref name="slot"/> names a second,
        /// separate save under its own keys: tests that must see a save
        /// written use one, so they never touch the player's.
        /// </summary>
        public SaveService(string slot = null)
            : this(DefaultStore(), slot)
        {
        }

        [Serializable]
        private sealed class VersionProbe
        {
            public int version;
        }

        /// <summary>What the last <see cref="Load"/> found.</summary>
        public enum LoadResult
        {
            Empty,
            Loaded,
            Migrated,
            Unreadable,

            /// <summary>The save could not be read and the last good one stands in.</summary>
            Recovered,
        }

        private readonly ISaveStore _store;

        /// <summary>The save kept in <paramref name="store"/>, under the keys of <paramref name="slot"/>.</summary>
        public SaveService(ISaveStore store, string slot = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            string suffix = string.IsNullOrEmpty(slot) ? string.Empty : "." + slot;
            _key = Key + suffix;
            _backupKey = BackupKey + suffix;
            _goodKey = GoodKey + suffix;
            _newerKey = NewerKey + suffix;
            _runKey = RunKey + suffix;
            _cloudKey = CloudKey + suffix;
            _slot = slot;
        }

        /// <summary>Test hook: the store every save made without one uses instead of the device's (tests watch which keys are touched).</summary>
        public static ISaveStore StoreOverride { get; set; }

        /// <summary>Files on phones; PlayerPrefs everywhere else, so the web build keeps the save it has.</summary>
        public static ISaveStore DefaultStore()
        {
            if (StoreOverride != null) return StoreOverride;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            return new FileSaveStore(Application.persistentDataPath);
#else
            return new PlayerPrefsSaveStore();
#endif
        }

        public LoadResult LastLoad { get; private set; }

        /// <summary>
        /// The saved family, migrated if needed. One that cannot be read is set
        /// aside and the last good one stands in; null when there is neither.
        /// </summary>
        public Progression Load()
        {
            SaveTabs.Watch(_key);
            TakeBackNewer();
            string json = _store.Read(_key);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    int version = VersionOf(json);
                    if (version == SaveData.CurrentVersion)
                    {
                        var family = new Progression(JsonUtility.FromJson<SaveData>(json));
                        LastLoad = LoadResult.Loaded;
                        if (_store.Read(_goodKey) != json) Keep(_goodKey, json);
                        return family;
                    }

                    if (version == 1)
                    {
                        var family = new Progression(JsonUtility.FromJson<ProgressionSnapshot>(json));
                        Keep(_backupKey, json);
                        Save(family);
                        LastLoad = LoadResult.Migrated;
                        Debug.Log("Galio's Den: the v1 save was migrated to v2.");
                        return family;
                    }

                    Keep(version > SaveData.CurrentVersion ? _newerKey : _backupKey, json);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Galio's Den: the save could not be read and was set aside. " + exception.Message);
                    Keep(_backupKey, json);
                }
            }

            var spare = LoadGood();
            if (spare != null)
            {
                LastLoad = LoadResult.Recovered;
                Save(spare);
                Debug.LogWarning("Galio's Den: the last good save stands in.");
                return spare;
            }

            // A descent of the family that was lost is nobody's now.
            if (!string.IsNullOrEmpty(json)) ClearRun();
            LastLoad = string.IsNullOrEmpty(json) ? LoadResult.Empty : LoadResult.Unreadable;
            return null;
        }

        private Progression LoadGood()
        {
            string json = _store.Read(_goodKey);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return VersionOf(json) == SaveData.CurrentVersion ? new Progression(JsonUtility.FromJson<SaveData>(json)) : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Galio's Den: the last good save could not be read either. " + exception.Message);
                return null;
            }
        }

        /// <summary>A family set aside for being newer than the game comes back once the game can read it; the one played meanwhile becomes the backup.</summary>
        private void TakeBackNewer()
        {
            string newer = _store.Read(_newerKey);
            if (string.IsNullOrEmpty(newer)) return;
            try
            {
                if (VersionOf(newer) != SaveData.CurrentVersion) return;
            }
            catch (ArgumentException)
            {
                return;
            }

            string meanwhile = _store.Read(_key);
            if (!string.IsNullOrEmpty(meanwhile)) Keep(_backupKey, meanwhile);
            if (!Keep(_key, newer)) return;
            _store.Delete(_newerKey);
            // The descent under way was the other family's.
            ClearRun();
        }

        private static int VersionOf(string json)
        {
            var probe = JsonUtility.FromJson<VersionProbe>(json);
            return probe != null ? probe.version : 0;
        }

        /// <summary>Writes the family. A save that already stands as it is is left alone, so a second tab gone quiet never writes over the one in play.</summary>
        public void Save(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            string json = JsonUtility.ToJson(family.ToSaveData());
            if (_store.Read(_key) != json) Keep(_key, json);
        }

        /// <summary>
        /// Writes one key. Without room the spare copies make way, and when even
        /// that is not enough the text that was there stays: a full or forbidden
        /// store must not stop the game. Nothing is written once another tab
        /// has saved the same family since: this one's is out of date.
        /// </summary>
        private bool Keep(string key, string text)
        {
            if (SaveTabs.IsOutdated(_key)) return false;
            try
            {
                try
                {
                    _store.Write(key, text);
                }
                catch (IOException) when (key == _key || key == _runKey)
                {
                    _store.Delete(_goodKey);
                    _store.Delete(_backupKey);
                    _store.Write(key, text);
                }
            }
            catch (IOException exception)
            {
                Debug.LogWarning("Galio's Den: there was no room to save. " + exception.Message);
                return false;
            }

            SaveTabs.Claim(_key);
            return true;
        }

        private void Remove(string key)
        {
            if (string.IsNullOrEmpty(_store.Read(key)) || SaveTabs.IsOutdated(_key)) return;
            _store.Delete(key);
            SaveTabs.Claim(_key);
        }

        /// <summary>
        /// Reset all progress: the family's save, its backups, the waiting
        /// descent and the cloud save's notes are deleted (the only keys the
        /// game writes). The caller saves the new family after this, and the
        /// cloud save notes down which copy is still to be deleted.
        /// </summary>
        public void EraseAll()
        {
            Clear();
            _store.Delete(_backupKey);
            _store.Delete(_cloudKey);
            PageNotes.Write(_cloudKey, string.Empty);
        }

        /// <summary>The cloud save's notes, as it wrote them; empty when there are none. The page's own copy is never the older one (<see cref="PageNotes"/>).</summary>
        public string CloudText
        {
            get
            {
                string page = PageNotes.Read(_cloudKey);
                return page.Length > 0 ? page : _store.Read(_cloudKey);
            }
        }

        /// <summary>Keeps the cloud save's notes. False without room, or when another tab has saved this family since: that one speaks for the house now.</summary>
        public bool KeepCloud(string text)
        {
            if (Outdated) return false;
            try
            {
                if (_store.Read(_cloudKey) != text) _store.Write(_cloudKey, text);
                PageNotes.Write(_cloudKey, text);
                return true;
            }
            catch (IOException exception)
            {
                Debug.LogWarning("Galio's Den: there was no room for the cloud save's notes. " + exception.Message);
                return false;
            }
        }

        /// <summary>Another tab has saved the same family since: what this one holds is out of date.</summary>
        public bool Outdated => SaveTabs.IsOutdated(_key);

        /// <summary>True when anything is stored under this save's keys (tests).</summary>
        public bool HasBackup => !string.IsNullOrEmpty(_store.Read(_backupKey));

        /// <summary>The raw stored family, as written (tests compare it byte for byte).</summary>
        public string RawSave => _store.Read(_key);

        public void Clear()
        {
            _store.Delete(_key);
            _store.Delete(_goodKey);
            _store.Delete(_newerKey);
            _store.Delete(_runKey);
        }

        // ---------- A house that travels (unity/DESIGN.md, "Moving a house") ----------

        /// <summary>A house read from a backup code: what it is called, and the save to take on, or what is wrong with the code.</summary>
        public sealed class BackupHouse
        {
            internal BackupHouse(BackupProblem problem)
            {
                Problem = problem;
            }

            internal BackupHouse(SaveData save, HouseCard card)
            {
                Save = save;
                Card = card;
            }

            public BackupProblem Problem { get; }

            public SaveData Save { get; }

            public HouseCard Card { get; }
        }

        /// <summary>The whole house as a code: the same save this service writes, compressed and checksummed.</summary>
        public string WriteCode(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            return BackupCode.Write(JsonUtility.ToJson(family.ToSaveData()), _slot);
        }

        /// <summary>Reads a code, to the last heir, and changes nothing. A developer slot's code opens only in that slot, a player's only in a player's game.</summary>
        public BackupHouse ReadCode(string text)
        {
            var read = BackupCode.Read(text);
            if (read.Problem != BackupProblem.None) return new BackupHouse(read.Problem);
            if (read.Slot != BackupCode.SlotName(_slot)) return new BackupHouse(BackupProblem.OtherSlot);
            return ReadHouse(read.Text);
        }

        private static BackupHouse ReadHouse(string json)
        {
            try
            {
                int version = VersionOf(json);
                if (version > SaveData.CurrentVersion) return new BackupHouse(BackupProblem.Newer);
                if (version != SaveData.CurrentVersion) return new BackupHouse(BackupProblem.Unreadable);
                var save = JsonUtility.FromJson<SaveData>(json);
                return new BackupHouse(save, HouseCard.Of(new Progression(save)));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Galio's Den: the house in a backup could not be read. " + exception.Message);
                return new BackupHouse(BackupProblem.Unreadable);
            }
        }

        /// <summary>
        /// Another house takes the place of <paramref name="family"/>, here and
        /// on disk. The old one is written as the backup copy first (as a code,
        /// which takes a fifth of the room), then the new one; without room for
        /// both nothing changes and the answer is false. The waiting descent was
        /// the old house's and goes with it.
        /// </summary>
        public bool Replace(Progression family, SaveData save)
        {
            // What will stand on disk: the other house with this device's own preferences.
            var next = new Progression(family.ToSaveData());
            next.Restore(save);
            string json = JsonUtility.ToJson(next.ToSaveData());
            string before = _store.Read(_backupKey);
            if (!KeepBeside(_backupKey, WriteCode(family))) return false;
            if (!KeepBeside(_key, json))
            {
                if (string.IsNullOrEmpty(before)) Remove(_backupKey);
                else KeepBeside(_backupKey, before);
                return false;
            }

            ClearRun();
            if (!Keep(_goodKey, json)) _store.Delete(_goodKey);
            family.Restore(save);
            Save(family);
            return true;
        }

        /// <summary>Writes a key without giving up the backup copy; only the good copy, which every launch writes again, makes way.</summary>
        private bool KeepBeside(string key, string text)
        {
            if (SaveTabs.IsOutdated(_key)) return false;
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    _store.Write(key, text);
                    SaveTabs.Claim(_key);
                    return true;
                }
                catch (IOException exception)
                {
                    if (attempt > 0)
                    {
                        Debug.LogWarning("Galio's Den: there was no room to keep both houses. " + exception.Message);
                        return false;
                    }

                    _store.Delete(_goodKey);
                }
            }
        }

        /// <summary>The house in the backup copy (the one a code replaced last), or null when there is none that can be read.</summary>
        public BackupHouse KeptHouse()
        {
            string text = _store.Read(_backupKey);
            if (string.IsNullOrEmpty(text) || !text.StartsWith(BackupCode.Mark, StringComparison.Ordinal)) return null;
            var house = ReadCode(text);
            return house.Problem == BackupProblem.None ? house : null;
        }

        // ---------- The descent under way ----------

        /// <summary>
        /// The saved descent, or null when there is none. One that cannot be
        /// read, or was written by another version of the snapshot, is dropped
        /// from the store: a run is never half-continued.
        /// </summary>
        public RunSnapshot LoadRun()
        {
            string json = _store.Read(_runKey);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var probe = JsonUtility.FromJson<VersionProbe>(json);
                if (probe != null && probe.version == RunSnapshot.CurrentVersion)
                {
                    var snapshot = JsonUtility.FromJson<RunSnapshot>(json);
                    if (snapshot != null) return snapshot;
                }

                Debug.Log("Galio's Den: a saved descent from another version was dropped.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Galio's Den: a saved descent could not be read and was dropped. " + exception.Message);
            }

            ClearRun();
            return null;
        }

        /// <summary>Writes the descent at a safe point (a few kilobytes, replaced whole).</summary>
        public void SaveRun(RunSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            Keep(_runKey, JsonUtility.ToJson(snapshot));
        }

        /// <summary>The descent is over (recorded, abandoned, or unreadable): nothing waits.</summary>
        public void ClearRun() => Remove(_runKey);

        /// <summary>The raw text kept for the descent (tests and the playtest bridge).</summary>
        public string RunText => _store.Read(_runKey);

        /// <summary>Puts raw text where the descent is kept (tests spoil it on purpose).</summary>
        public void WriteRunText(string text) => _store.Write(_runKey, text);
    }
}
