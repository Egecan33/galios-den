using System;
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
    /// backup key. A corrupt or newer save starts a new family instead of
    /// breaking the Hall (the unreadable JSON is backed up too).
    /// </summary>
    public sealed class SaveService
    {
        public const string Key = "galiosden.save";
        public const string BackupKey = "galiosden.save.backup";

        /// <summary>The descent under way, saved at its safe points beside the family (unity/DESIGN.md, "Continuing a descent").</summary>
        public const string RunKey = "galiosden.run";

        private readonly string _key;
        private readonly string _backupKey;
        private readonly string _runKey;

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
        }

        private readonly ISaveStore _store;

        /// <summary>The save kept in <paramref name="store"/>, under the keys of <paramref name="slot"/>.</summary>
        public SaveService(ISaveStore store, string slot = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            string suffix = string.IsNullOrEmpty(slot) ? string.Empty : "." + slot;
            _key = Key + suffix;
            _backupKey = BackupKey + suffix;
            _runKey = RunKey + suffix;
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

        /// <summary>The saved family, migrated if needed; null when there is none (or it cannot be read).</summary>
        public Progression Load()
        {
            string json = _store.Read(_key);
            if (string.IsNullOrEmpty(json))
            {
                LastLoad = LoadResult.Empty;
                return null;
            }

            try
            {
                var probe = JsonUtility.FromJson<VersionProbe>(json);
                int version = probe != null ? probe.version : 0;
                if (version == SaveData.CurrentVersion)
                {
                    var data = JsonUtility.FromJson<SaveData>(json);
                    var family = new Progression(data);
                    LastLoad = LoadResult.Loaded;
                    return family;
                }

                if (version == 1)
                {
                    var legacy = JsonUtility.FromJson<ProgressionSnapshot>(json);
                    var family = new Progression(legacy);
                    _store.Write(_backupKey, json);
                    Save(family);
                    LastLoad = LoadResult.Migrated;
                    Debug.Log("Galio's Den: the v1 save was migrated to v2.");
                    return family;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Galio's Den: the save could not be read and was set aside. " + exception.Message);
            }

            _store.Write(_backupKey, json);
            LastLoad = LoadResult.Unreadable;
            return null;
        }

        public void Save(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            _store.Write(_key, JsonUtility.ToJson(family.ToSaveData()));
        }

        /// <summary>
        /// Reset all progress: the family's save, its backup and the waiting
        /// descent are deleted (the only keys the game writes). The caller
        /// saves the new family after this.
        /// </summary>
        public void EraseAll()
        {
            _store.Delete(_key);
            _store.Delete(_backupKey);
            _store.Delete(_runKey);
        }

        /// <summary>True when anything is stored under this save's keys (tests).</summary>
        public bool HasBackup => !string.IsNullOrEmpty(_store.Read(_backupKey));

        /// <summary>The raw stored family, as written (tests compare it byte for byte).</summary>
        public string RawSave => _store.Read(_key);

        public void Clear()
        {
            _store.Delete(_key);
            _store.Delete(_runKey);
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
            _store.Write(_runKey, JsonUtility.ToJson(snapshot));
        }

        /// <summary>The descent is over (recorded, abandoned, or unreadable): nothing waits.</summary>
        public void ClearRun()
        {
            _store.Delete(_runKey);
        }

        /// <summary>The raw text kept for the descent (tests and the playtest bridge).</summary>
        public string RunText => _store.Read(_runKey);

        /// <summary>Puts raw text where the descent is kept (tests spoil it on purpose).</summary>
        public void WriteRunText(string text) => _store.Write(_runKey, text);
    }
}
