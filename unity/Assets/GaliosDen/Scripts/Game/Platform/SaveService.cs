using System;
using GaliosDen.Core.Meta;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Persists the family as <see cref="SaveData"/> (v2) JSON in PlayerPrefs,
    /// which is IndexedDB on WebGL. A v1 save (<see cref="ProgressionSnapshot"/>)
    /// is migrated on load: its upgrades become the manor, its records stay,
    /// a family is founded around them, and the old JSON is kept under a
    /// backup key. A corrupt or newer save starts a new family instead of
    /// breaking the Hall (the unreadable JSON is backed up too).
    /// </summary>
    public sealed class SaveService
    {
        public const string Key = "galiosden.save";
        public const string BackupKey = "galiosden.save.backup";

        private readonly string _key;
        private readonly string _backupKey;

        /// <summary>
        /// The family's save. A <paramref name="slot"/> names a second,
        /// separate save under its own keys: tests that must see a save
        /// written use one, so they never touch the player's.
        /// </summary>
        public SaveService(string slot = null)
        {
            string suffix = string.IsNullOrEmpty(slot) ? string.Empty : "." + slot;
            _key = Key + suffix;
            _backupKey = BackupKey + suffix;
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

        public LoadResult LastLoad { get; private set; }

        /// <summary>The saved family, migrated if needed; null when there is none (or it cannot be read).</summary>
        public Progression Load()
        {
            string json = PlayerPrefs.GetString(_key, string.Empty);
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
                    PlayerPrefs.SetString(_backupKey, json);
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

            PlayerPrefs.SetString(_backupKey, json);
            PlayerPrefs.Save();
            LastLoad = LoadResult.Unreadable;
            return null;
        }

        public void Save(Progression family)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            PlayerPrefs.SetString(_key, JsonUtility.ToJson(family.ToSaveData()));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }
    }
}
