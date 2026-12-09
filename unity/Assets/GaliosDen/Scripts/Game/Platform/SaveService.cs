using System;
using GaliosDen.Core.Meta;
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

        public SaveService()
            : this(DefaultStore())
        {
        }

        public SaveService(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>Files on phones; PlayerPrefs everywhere else, so the web build keeps the save it has.</summary>
        public static ISaveStore DefaultStore()
        {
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
            string json = _store.Read(Key);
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
                    _store.Write(BackupKey, json);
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

            _store.Write(BackupKey, json);
            LastLoad = LoadResult.Unreadable;
            return null;
        }

        public void Save(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            _store.Write(Key, JsonUtility.ToJson(family.ToSaveData()));
        }

        public void Clear()
        {
            _store.Delete(Key);
        }
    }
}
