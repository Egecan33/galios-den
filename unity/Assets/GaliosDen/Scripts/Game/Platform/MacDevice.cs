#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// A Mac's file dialogs, asked for through the system's own osascript (the
    /// app is not signed and carries no native code), and its Pictures folder:
    /// the share sheet would need a plugin, so a picture is saved and the
    /// player is told where.
    /// </summary>
    internal sealed class MacDevice : PlainDevice
    {
        /// <summary>The dialogs, as AppleScript; the words and the name come in as arguments, never as script.</summary>
        internal static readonly string[] SaveDialog =
        {
            "on run argv", "activate", "POSIX path of (choose file name with prompt (item 1 of argv) default name (item 2 of argv))", "end run",
        };

        internal static readonly string[] OpenDialog =
        {
            "on run argv", "activate", "POSIX path of (choose file with prompt (item 1 of argv))", "end run",
        };

        /// <summary>No house comes near this size: a film chosen by mistake is not read into memory.</summary>
        private const long Largest = 32 * 1024 * 1024;

        private readonly string _pictures;
        private readonly Func<string[], string[], (int Code, string Output, string Error)> _script;

        public MacDevice()
            : this(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Osascript)
        {
        }

        /// <summary>A Mac with another Pictures folder and dialogs that answer by themselves (tests).</summary>
        internal MacDevice(string pictures, Func<string[], string[], (int, string, string)> script)
        {
            _pictures = pictures;
            _script = script;
        }

        public override bool HasFiles => true;

        public override bool TakesPictures => true;

        public override void SaveText(string fileName, string text, PageWords words, Action<DeviceAnswer> done) => Ask(SaveDialog, new[] { words.Title, fileName }, done, path =>
        {
            if (!Path.HasExtension(path)) path += Path.GetExtension(fileName);
            File.WriteAllText(path, text);
            return path;
        });

        public override void OpenText(PageWords words, Action<DeviceAnswer> done) => Ask(OpenDialog, new[] { words.Title }, done, path =>
            new FileInfo(path).Length > Largest ? string.Empty : File.ReadAllText(path));

        public override void SendPicture(string fileName, byte[] jpg, PageWords words, Action<DeviceAnswer> done)
        {
            try
            {
                Directory.CreateDirectory(_pictures);
                string path = Path.Combine(_pictures, fileName);
                File.WriteAllBytes(path, jpg);
                done(new DeviceAnswer(DeviceResult.Done, path));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                done(new DeviceAnswer(DeviceResult.Failed));
            }
        }

        /// <summary>Asks on a thread of its own, so the game goes on behind the dialog.</summary>
        private void Ask(string[] script, string[] arguments, Action<DeviceAnswer> done, Func<string, string> use)
        {
            AnswerPump.Start();
            var thread = new Thread(() =>
            {
                DeviceAnswer answer;
                try
                {
                    var (code, output, error) = _script(script, arguments);
                    string path = (output ?? string.Empty).TrimEnd('\n', '\r');
                    if (code == 0 && path.Length > 0) answer = new DeviceAnswer(DeviceResult.Done, use(path));
                    else answer = new DeviceAnswer((error ?? string.Empty).Contains("-128") ? DeviceResult.Cancelled : DeviceResult.Failed); // -128: "User canceled."
                }
                catch (Exception)
                {
                    answer = new DeviceAnswer(DeviceResult.Failed);
                }

                AnswerPump.Post(() => done(answer));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        private static (int, string, string) Osascript(string[] script, string[] arguments)
        {
            var start = new ProcessStartInfo("/usr/bin/osascript") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (string line in script)
            {
                start.ArgumentList.Add("-e");
                start.ArgumentList.Add(line);
            }

            foreach (string argument in arguments) start.ArgumentList.Add(argument);
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                return (process.ExitCode, output, error);
            }
        }
    }
}
#endif
