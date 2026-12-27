using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>Where the save's text lives: named slots that are read, written and removed whole.</summary>
    public interface ISaveStore
    {
        /// <summary>The text under <paramref name="key"/>, or an empty string when there is none.</summary>
        string Read(string key);

        /// <summary>Keeps <paramref name="text"/>. Throws an <see cref="IOException"/> when there is no room for it; what was there before stays.</summary>
        void Write(string key, string text);

        void Delete(string key);
    }

    /// <summary>PlayerPrefs: IndexedDB in the web build, a plist or the registry on desktop and in the editor.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        public string Read(string key) => PlayerPrefs.GetString(key, string.Empty);

        public void Write(string key, string text)
        {
            try
            {
                PlayerPrefs.SetString(key, text);
            }
            catch (PlayerPrefsException exception)
            {
                // The web build keeps at most a megabyte for the whole game.
                throw new IOException(exception.Message, exception);
            }

            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// One file per key in a folder (the app's persistent data path on
    /// phones). A write goes to a temporary file, is flushed to the disk, and
    /// then takes the old file's place in one rename, so a crash or a kill
    /// mid-write leaves either the old save or the new one, never half of
    /// each. The save it replaced is kept beside it as <c>.bak</c>.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private const string TempSuffix = ".tmp";
        private const string PreviousSuffix = ".bak";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private readonly string _folder;

        public FileSaveStore(string folder)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("A folder is needed.", nameof(folder));
            _folder = folder;
        }

        public string PathFor(string key) => Path.Combine(_folder, key + ".json");

        public string Read(string key)
        {
            string path = PathFor(key);
            string text = ReadFile(path);
            if (text.Length > 0) return text;

            // The file is gone, empty or locked: where the file system has no atomic replace, a kill between
            // the two renames leaves only the previous save, and a power cut can leave a file without its text.
            return ReadFile(path + PreviousSuffix);
        }

        private static string ReadFile(string path)
        {
            try
            {
                if (File.Exists(path)) return File.ReadAllText(path, Utf8);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("Galio's Den: the save file could not be read. " + exception.Message);
            }

            return string.Empty;
        }

        public void Write(string key, string text)
        {
            string path = PathFor(key);
            string temp = path + TempSuffix;
            try
            {
                Directory.CreateDirectory(_folder);
                byte[] bytes = Utf8.GetBytes(text ?? string.Empty);
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true); // onto the disk, not just into the OS cache, before the rename
                }

                Replace(temp, path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // The old save is still whole. The half-written file goes, and the service hears of it: it makes room and tries again.
                try
                {
                    File.Delete(temp);
                }
                catch (Exception leftover) when (leftover is IOException || leftover is UnauthorizedAccessException)
                {
                    Debug.LogWarning("Galio's Den: a half-written save could not be removed. " + leftover.Message);
                }

                throw new IOException("The save file could not be written. " + exception.Message, exception);
            }
        }

        public void Delete(string key)
        {
            string path = PathFor(key);
            try
            {
                File.Delete(path);
                File.Delete(path + PreviousSuffix);
                File.Delete(path + TempSuffix);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("Galio's Den: the save file could not be removed. " + exception.Message);
            }
        }

        private static void Replace(string temp, string path)
        {
            if (!File.Exists(path))
            {
                File.Move(temp, path);
                return;
            }

            string previous = path + PreviousSuffix;
            try
            {
                File.Replace(temp, path, previous);
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException || exception is NotSupportedException || exception is IOException)
            {
                // No atomic replace here: step the old save aside, then move the new one in. Read falls back to the .bak in between.
                File.Delete(previous);
                File.Move(path, previous);
                File.Move(temp, path);
            }
        }
    }
}
