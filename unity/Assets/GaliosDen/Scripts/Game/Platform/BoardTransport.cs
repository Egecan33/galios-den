using System;
using System.Collections;
using System.Text;
using GaliosDen.Core.Live;
using UnityEngine;
using UnityEngine.Networking;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Where the online boards live: the Supabase project's URL and its
    /// publishable key. Both are public by design (the key only lets a
    /// caller run the two board functions). Empty means no online boards:
    /// every board is this device's own.
    /// </summary>
    public static class OnlineConfig
    {
        /// <summary>The project URL ("https://&lt;ref&gt;.supabase.co"); empty until the project exists.</summary>
        public const string Url = "";

        /// <summary>The project's publishable (anon) key; empty until the project exists.</summary>
        public const string PublishableKey = "";

        /// <summary>Seconds a request may take before it counts as failed.</summary>
        public const int TimeoutSeconds = 6;

        /// <summary>
        /// The service to use this session: the launch options' local test
        /// service (<c>?boards=http://127.0.0.1:54371&amp;boardsKey=...</c>, a
        /// machine's own address only), else the built-in one, else none.
        /// </summary>
        public static bool TryGet(LaunchOptions options, out string url, out string key)
        {
            if (options != null && IsLocal(options.BoardsUrl))
            {
                url = options.BoardsUrl.TrimEnd('/');
                key = string.IsNullOrEmpty(options.BoardsKey) ? "local" : options.BoardsKey;
                return true;
            }

            url = Url;
            key = PublishableKey;
            return !string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(key);
        }

        /// <summary>An address on this machine (a test service), never anywhere else.</summary>
        public static bool IsLocal(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.StartsWith("http://127.0.0.1:", StringComparison.Ordinal) || url.StartsWith("http://localhost:", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The online boards' transport: one JSON POST with UnityWebRequest, run
    /// as a coroutine (no threads, nothing blocks, so it works in WebGL),
    /// with a timeout. It answers once, on a later frame.
    /// </summary>
    public sealed class BoardTransport : MonoBehaviour, IBoardTransport
    {
        private string _root;
        private string _key;
        private int _timeout;

        /// <summary>Requests sent this session (tests and the frame stats).</summary>
        public int Sent { get; private set; }

        public static BoardTransport Create(string url, string key, int timeoutSeconds = OnlineConfig.TimeoutSeconds)
        {
            var go = new GameObject("Online boards");
            DontDestroyOnLoad(go);
            var transport = go.AddComponent<BoardTransport>();
            transport._root = url.TrimEnd('/') + "/rest/v1/";
            transport._key = key;
            transport._timeout = Mathf.Max(1, timeoutSeconds);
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
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = _timeout;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("apikey", _key);
                // A legacy anon key is a JWT and also goes as the bearer; a publishable key goes as apikey only.
                if (_key.StartsWith("eyJ", StringComparison.Ordinal)) request.SetRequestHeader("Authorization", "Bearer " + _key);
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
