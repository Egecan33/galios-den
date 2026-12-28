using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>How a request to the device ended.</summary>
    public enum DeviceResult
    {
        /// <summary>Nothing came of it: the device refused or has no way to do it.</summary>
        Failed = 0,

        /// <summary>The player closed the dialog.</summary>
        Cancelled = 1,

        /// <summary>Copied, read, or saved (<see cref="DeviceAnswer.Text"/> may say where).</summary>
        Done = 2,

        /// <summary>Handed to the system's share sheet.</summary>
        Shared = 3,
    }

    /// <summary>What came back: the text that was read, or the place something was saved to.</summary>
    public readonly struct DeviceAnswer
    {
        public DeviceAnswer(DeviceResult result, string text = null)
        {
            Result = result;
            Text = text ?? string.Empty;
        }

        public DeviceResult Result { get; }

        public string Text { get; }
    }

    /// <summary>The words of a small card the web page draws itself, already in the player's language.</summary>
    public readonly struct PageWords
    {
        public PageWords(string title, string body, string yes, string no)
        {
            Title = title;
            Body = body;
            Yes = yes;
            No = no;
        }

        public string Title { get; }

        public string Body { get; }

        public string Yes { get; }

        public string No { get; }
    }

    /// <summary>
    /// What the device can do with a text or a picture that leaves the game:
    /// clipboard, files, the share sheet. Every request is a player's tap;
    /// nothing here runs by itself, and nothing is sent anywhere by the game.
    /// </summary>
    public interface IDevice
    {
        /// <summary>False where a text cannot be saved to or opened from a file; the clipboard is always there.</summary>
        bool HasFiles { get; }

        /// <summary>False where a picture can neither be shared nor saved.</summary>
        bool TakesPictures { get; }

        /// <summary>True when a picture goes to the system's share sheet; false when it is saved instead.</summary>
        bool SharesPictures { get; }

        /// <summary>True in a browser that clears a site's data after a week without a visit (Safari, and every browser on an iPhone).</summary>
        bool Forgets { get; }

        void Copy(string text, PageWords words, Action<DeviceAnswer> done);

        void Paste(PageWords words, Action<DeviceAnswer> done);

        void SaveText(string fileName, string text, PageWords words, Action<DeviceAnswer> done);

        void OpenText(PageWords words, Action<DeviceAnswer> done);

        void SendPicture(string fileName, byte[] jpg, PageWords words, Action<DeviceAnswer> done);

        /// <summary>Asks the browser to keep the game's data when it clears others' for room. Answers nothing.</summary>
        void AskToKeep();
    }

    /// <summary>The device this build runs on.</summary>
    public static class DeviceFiles
    {
        private static IDevice _device;

        /// <summary>Test hook: stands in for the device, so no test touches a clipboard or opens a dialog.</summary>
        public static IDevice Override { get; set; }

        public static IDevice Current => Override ?? (_device ?? (_device = Make()));

        private static IDevice Make()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebDevice();
#elif UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidDevice();
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return Application.isBatchMode ? new PlainDevice() : (IDevice)new MacDevice();
#else
            return new PlainDevice();
#endif
        }

        /// <summary>A name every system takes: small ASCII letters, digits and hyphens.</summary>
        public static string FileName(string text, string ending)
        {
            var name = new System.Text.StringBuilder();
            foreach (char c in (text ?? string.Empty).Normalize(System.Text.NormalizationForm.FormD))
            {
                char low = c == '\u0131' ? 'i' : char.ToLowerInvariant(c); // the dotless i has no plain form of its own
                if ((low >= 'a' && low <= 'z') || (low >= '0' && low <= '9')) name.Append(low);
                else if (name.Length > 0 && name[name.Length - 1] != '-' && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark && c != '\'' && c != '\u2019') name.Append('-');
            }

            return name.ToString().Trim('-') + ending;
        }
    }

    /// <summary>Answers from another thread (a system dialog), given to the game in its own next frame.</summary>
    internal sealed class AnswerPump : MonoBehaviour
    {
        private static readonly ConcurrentQueue<Action> Waiting = new ConcurrentQueue<Action>();
        private static AnswerPump _pump;

        /// <summary>Called from the game's own thread before a request goes out.</summary>
        public static void Start()
        {
            if (_pump != null) return;
            var go = new GameObject("DeviceAnswers");
            DontDestroyOnLoad(go);
            _pump = go.AddComponent<AnswerPump>();
        }

        public static void Post(Action answer) => Waiting.Enqueue(answer);

        private void Update()
        {
            while (Waiting.TryDequeue(out var answer)) answer();
        }
    }

    /// <summary>Only the clipboard: the editor, an iPhone app, anything unknown.</summary>
    internal class PlainDevice : IDevice
    {
        public virtual bool HasFiles => false;

        public virtual bool TakesPictures => false;

        public virtual bool SharesPictures => false;

        public virtual bool Forgets => false;

        public virtual void Copy(string text, PageWords words, Action<DeviceAnswer> done)
        {
            GUIUtility.systemCopyBuffer = text;
            done(new DeviceAnswer(DeviceResult.Done));
        }

        public virtual void Paste(PageWords words, Action<DeviceAnswer> done) => done(new DeviceAnswer(DeviceResult.Done, GUIUtility.systemCopyBuffer));

        public virtual void SaveText(string fileName, string text, PageWords words, Action<DeviceAnswer> done) => done(new DeviceAnswer(DeviceResult.Failed));

        public virtual void OpenText(PageWords words, Action<DeviceAnswer> done) => done(new DeviceAnswer(DeviceResult.Failed));

        public virtual void SendPicture(string fileName, byte[] jpg, PageWords words, Action<DeviceAnswer> done) => done(new DeviceAnswer(DeviceResult.Failed));

        public virtual void AskToKeep()
        {
        }
    }
}
