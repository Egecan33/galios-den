using System;
using GaliosDen.Core.Meta;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Persists <see cref="ProgressionSnapshot"/> as JSON in PlayerPrefs, which
    /// is IndexedDB on WebGL. A corrupt or newer save falls back to a fresh one
    /// instead of breaking the title screen.
    /// </summary>
    public sealed class SaveService
    {
        private const string Key = "galiosden.save";

        public ProgressionSnapshot Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var snapshot = JsonUtility.FromJson<ProgressionSnapshot>(json);
                return snapshot != null && snapshot.version == 1 ? snapshot : null;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Galio's Den: the save could not be read and was reset.");
                return null;
            }
        }

        public void Save(ProgressionSnapshot snapshot)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
