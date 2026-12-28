using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Tells a finished web build's service worker (<c>sw.js</c>, from the
    /// page's template) which build it belongs to and which files that is,
    /// each with its hash, and the page which build it is. The music stays out: it plays from the network.
    /// The folder has to be published as it is; a file changed afterwards no
    /// longer fits its hash, and the offline copy is then not taken.
    /// </summary>
    public static class OfflineCopy
    {
        public const string Worker = "sw.js";
        private const string Empty = "{ stamp: \"\", files: [] }";
        private const string Page = "index.html";
        private const string PageBuild = "<meta name=\"den-build\" content=\"";

        public static void Write(string folder, string stamp)
        {
            string worker = Path.Combine(folder, Worker);
            string code = File.ReadAllText(worker);
            if (!code.Contains(Empty)) throw new InvalidOperationException("sw.js has no empty build line to write into.");

            // First the page's own stamp, for the list holds the page's hash.
            string page = Path.Combine(folder, Page);
            string html = File.ReadAllText(page);
            if (!html.Contains(PageBuild + "\"")) throw new InvalidOperationException("index.html has no empty den-build line to write into.");
            File.WriteAllText(page, html.Replace(PageBuild + "\"", PageBuild + stamp + "\""));

            var list = new StringBuilder("{ stamp: \"" + stamp + "\", files: [");
            foreach (string path in Files(folder))
            {
                byte[] body = File.ReadAllBytes(Path.Combine(folder, path));
                list.Append("\n  { path: \"" + path + "\", sha256: \"" + Hash(body) + "\" },");
            }

            File.WriteAllText(worker, code.Replace(Empty, list.Append("\n] }").ToString()));
        }

        /// <summary>Everything the game needs to start, in a fixed order, with forward slashes.</summary>
        private static List<string> Files(string folder)
        {
            var files = new List<string>();
            foreach (string full in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                string path = full.Substring(folder.TrimEnd('/', '\\').Length + 1).Replace('\\', '/');
                bool left = path == Worker || path.EndsWith(".mp3") || path.EndsWith("README.txt") || path.EndsWith(".DS_Store");
                if (!left) files.Add(path);
            }

            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static string Hash(byte[] body)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(body)).Replace("-", "").ToLowerInvariant();
        }
    }
}
