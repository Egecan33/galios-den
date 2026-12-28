#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>Android's file dialogs and share sheet (Plugins/Android/HouseFiles.java); no permission is asked for.</summary>
    internal sealed class AndroidDevice : PlainDevice
    {
        private const string Java = "com.gabaliosden.files.HouseFiles";

        /// <summary>The Java side's answer, on the app's main thread; the game hears it in its own next frame.</summary>
        private sealed class Answer : AndroidJavaProxy
        {
            private static readonly Dictionary<int, Action<DeviceAnswer>> Calls = new Dictionary<int, Action<DeviceAnswer>>();
            private static int _last;

            public Answer()
                : base(Java + "$Answer")
            {
            }

            public static int Call(Action<DeviceAnswer> done)
            {
                AnswerPump.Start();
                Calls[++_last] = done;
                return _last;
            }

            [UnityEngine.Scripting.Preserve]
            public void onAnswer(int call, int result, string text) => AnswerPump.Post(() =>
            {
                if (!Calls.TryGetValue(call, out var done)) return;
                Calls.Remove(call);
                done(new DeviceAnswer((DeviceResult)result, text));
            });
        }

        private readonly Answer _answer = new Answer();

        public override bool HasFiles => true;

        public override bool TakesPictures => true;

        /// <summary>Android 10 brought the shared Pictures folder an app may add to; before it the picture is saved.</summary>
        public override bool SharesPictures { get; } = Sdk() >= 29;

        public override void SaveText(string fileName, string text, PageWords words, Action<DeviceAnswer> done) =>
            Run(done, (java, activity, call) => java.CallStatic("saveText", activity, call, fileName, text, _answer));

        public override void OpenText(PageWords words, Action<DeviceAnswer> done) =>
            Run(done, (java, activity, call) => java.CallStatic("openText", activity, call, _answer));

        public override void SendPicture(string fileName, byte[] jpg, PageWords words, Action<DeviceAnswer> done) =>
            Run(done, (java, activity, call) => java.CallStatic("sendPicture", activity, call, fileName, Array.ConvertAll(jpg, b => (sbyte)b), words.Title, _answer));

        private static void Run(Action<DeviceAnswer> done, Action<AndroidJavaClass, AndroidJavaObject, int> request)
        {
            try
            {
                int call = Answer.Call(done);
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(Java))
                {
                    request(java, activity, call);
                }
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning("Galio's Den: the phone refused. " + exception.Message);
                done(new DeviceAnswer(DeviceResult.Failed));
            }
        }

        private static int Sdk()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) return version.GetStatic<int>("SDK_INT");
        }
    }
}
#endif
