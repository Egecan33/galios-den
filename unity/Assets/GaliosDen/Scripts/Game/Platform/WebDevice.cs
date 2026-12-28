#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// The browser's clipboard, files and share sheet (GaliosDenKeep.jslib).
    /// A browser gives some of them only to a tap on the page itself, and the
    /// game's buttons are drawn in a canvas: where one is refused, the page
    /// shows a small card with a real button and the same words.
    /// </summary>
    internal sealed class WebDevice : IDevice
    {
        [DllImport("__Internal")] private static extern int GaliosDen_DeviceStart(Action<int, int, IntPtr> answer);
        [DllImport("__Internal")] private static extern void GaliosDen_DeviceCopy(int call, string text, string title, string body, string yes, string no);
        [DllImport("__Internal")] private static extern void GaliosDen_DevicePaste(int call, string title, string body, string yes, string no);
        [DllImport("__Internal")] private static extern void GaliosDen_DeviceSaveText(int call, string name, string text);
        [DllImport("__Internal")] private static extern void GaliosDen_DeviceOpenText(int call, string title, string body, string yes, string no);
        [DllImport("__Internal")] private static extern void GaliosDen_DeviceSendPicture(int call, string name, byte[] data, int length, string title, string body, string yes, string no);
        [DllImport("__Internal")] private static extern void GaliosDen_DeviceKeep();

        private static readonly Dictionary<int, Action<DeviceAnswer>> Calls = new Dictionary<int, Action<DeviceAnswer>>();
        private static int _last;
        private readonly int _facts;

        public WebDevice() => _facts = GaliosDen_DeviceStart(OnAnswer);

        public bool HasFiles => true;

        public bool TakesPictures => true;

        public bool SharesPictures => (_facts & 1) != 0;

        public bool Forgets => (_facts & 2) != 0;

        public void Copy(string text, PageWords words, Action<DeviceAnswer> done) => GaliosDen_DeviceCopy(Call(done), text, words.Title, words.Body, words.Yes, words.No);

        public void Paste(PageWords words, Action<DeviceAnswer> done) => GaliosDen_DevicePaste(Call(done), words.Title, words.Body, words.Yes, words.No);

        public void SaveText(string fileName, string text, PageWords words, Action<DeviceAnswer> done) => GaliosDen_DeviceSaveText(Call(done), fileName, text);

        public void OpenText(PageWords words, Action<DeviceAnswer> done) => GaliosDen_DeviceOpenText(Call(done), words.Title, words.Body, words.Yes, words.No);

        public void SendPicture(string fileName, byte[] jpg, PageWords words, Action<DeviceAnswer> done) =>
            GaliosDen_DeviceSendPicture(Call(done), fileName, jpg, jpg.Length, words.Title, words.Body, words.Yes, words.No);

        public void AskToKeep() => GaliosDen_DeviceKeep();

        /// <summary>While a card of the page may be typed into, its keys are its own; the first answer gives them back to the game.</summary>
        private static int Call(Action<DeviceAnswer> done)
        {
            WebGLInput.captureAllKeyboardInput = false;
            Calls[++_last] = done;
            return _last;
        }

        [AOT.MonoPInvokeCallback(typeof(Action<int, int, IntPtr>))]
        private static void OnAnswer(int call, int result, IntPtr text)
        {
            WebGLInput.captureAllKeyboardInput = true;
            if (!Calls.TryGetValue(call, out var done)) return;
            Calls.Remove(call);
            done(new DeviceAnswer((DeviceResult)result, text == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(text)));
        }
    }
}
#endif
