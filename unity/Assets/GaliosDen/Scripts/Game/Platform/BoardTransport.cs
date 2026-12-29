using System;
using System.Collections;
using System.Text;
using GaliosDen.Core.Live;
using UnityEngine;
using UnityEngine.Networking;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Where the game's one small server lives (backend/cloudflare: the
    /// online boards and the cloud save). Without one, every board is this
    /// device's own and no house leaves it.
    /// </summary>
    public static class OnlineConfig
    {
        /// <summary>The players' server. Only a released game calls it: see <see cref="Choose"/>.</summary>
        public const string Url = "https://gabalios-den.aktanegecan.workers.dev";

        /// <summary><c>?boards=live</c>: a page served from this machine may use the players' server after all.</summary>
        public const string Live = "live";

        /// <summary>Seconds a request may take before it counts as failed.</summary>
        public const int TimeoutSeconds = 6;

        /// <summary>Seconds for a whole house on its way up or down, on a slow phone line.</summary>
        public const int SaveTimeoutSeconds = 20;

        /// <summary>Test hook: stands in for the server, for the boards and for the cloud save of any saved house.</summary>
        public static IBoardTransport TestLine { get; set; }

        /// <summary>The server to use this session; false for none.</summary>
        public static bool TryGet(LaunchOptions options, out string url)
        {
            url = Choose(options, Application.absoluteURL, Application.isEditor || Application.isBatchMode);
            return url != null;
        }

        /// <summary>
        /// The launch options' local copy (<c>?boards=http://127.0.0.1:8787</c>,
        /// a machine's own address only); else, for a player's own game, the
        /// players' server. Never that one in the editor or a batch run
        /// (<paramref name="workshop"/>), and on a page served from this
        /// machine only when told to (<see cref="Live"/>). Null for none.
        /// </summary>
        public static string Choose(LaunchOptions options, string page, bool workshop)
        {
            if (options == null) return null;
            if (IsLocal(options.BoardsUrl)) return options.BoardsUrl.TrimEnd('/');
            if (workshop || !IsPlayers(options)) return null;
            return IsLocalPage(page) && options.BoardsUrl != Live ? null : Url;
        }

        /// <summary>A page this machine or its home network serves: a build being tried out. The phone and Mac games have no page.</summary>
        private static bool IsLocalPage(string page)
        {
            if (string.IsNullOrEmpty(page) || !Uri.TryCreate(page, UriKind.Absolute, out var at)) return false;
            string host = at.Host;
            return at.IsFile || at.IsLoopback || host.EndsWith(".localhost", StringComparison.Ordinal) || host.EndsWith(".local", StringComparison.Ordinal)
                || host.StartsWith("192.168.", StringComparison.Ordinal) || host.StartsWith("10.", StringComparison.Ordinal);
        }

        /// <summary>A player's own game: not a throwaway house, a developer's, the autopilot's or one in a test's slot. Only this meets the other players.</summary>
        public static bool IsPlayers(LaunchOptions options) =>
            options != null && !options.Fresh && !options.Dev && !options.Lab && options.Autopilot == null && string.IsNullOrEmpty(options.SaveSlot);

        /// <summary>An address on this machine (a test server), never anywhere else.</summary>
        public static bool IsLocal(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.StartsWith("http://127.0.0.1:", StringComparison.Ordinal) || url.StartsWith("http://localhost:", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The transport to the server: one POST with UnityWebRequest, run as a
    /// coroutine (no threads, nothing blocks, so it works in WebGL), with a
    /// timeout. The JSON travels as plain text and without a header of its
    /// own, so a browser sends it at once instead of asking the server for
    /// permission first. It answers once, on a later frame.
    /// </summary>
    public sealed class BoardTransport : MonoBehaviour, IBoardTransport
    {
        private const string PlainText = "text/plain";

        private string _root;

        /// <summary>Requests sent this session (tests and the frame stats).</summary>
        public int Sent { get; private set; }

        public static BoardTransport Create(string url)
        {
            var go = new GameObject("Online boards");
            DontDestroyOnLoad(go);
            var transport = go.AddComponent<BoardTransport>();
            transport._root = url.TrimEnd('/') + "/";
            return transport;
        }

        public void Post(string path, string json, Action<TransportResult> done)
        {
            Sent++;
            StartCoroutine(Send(path, json, done));
        }

        private IEnumerator Send(string path, string json, Action<TransportResult> done)
        {
            using (var request = new UnityWebRequest(_root + path, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)) { contentType = PlainText };
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = path.StartsWith(CloudCalls.Prefix, StringComparison.Ordinal) ? OnlineConfig.SaveTimeoutSeconds : OnlineConfig.TimeoutSeconds;
                yield return request.SendWebRequest();

                bool answered = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
                var result = answered ? new TransportResult(true, (int)request.responseCode, request.downloadHandler?.text) : TransportResult.Failed();
                try
                {
                    done?.Invoke(result);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
