using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace FunniModInstaller
{
    /// <summary>A file on GitHub, plus the fingerprint GitHub says it should have.</summary>
    public sealed class RemoteFile
    {
        public string Version;
        public string Url;
        public string Sha256;
        /// <summary>Files stored in a repo have a git fingerprint instead of a SHA-256.</summary>
        public string GitSha;

        public bool Matches(byte[] data)
        {
            if (Sha256 != null)
                using (var sha = SHA256.Create())
                    return Same(sha.ComputeHash(data), Sha256);
            if (GitSha != null)
                using (var sha = SHA1.Create())
                    return Same(sha.ComputeHash(Encoding.ASCII.GetBytes("blob " + data.Length + "\0").Concat(data).ToArray()), GitSha);
            return false;
        }

        private static bool Same(byte[] hash, string expected) =>
            string.Equals(string.Concat(hash.Select(b => b.ToString("x2"))), expected, StringComparison.OrdinalIgnoreCase);
    }

    public static class GitHub
    {
        private const string Api = "https://api.github.com/repos/";
        private const string ModRepo = "officialmacaque-create/Monke231";
        private const string UtillaRepo = "sirkingbinx/Utilla";
        private const string LoaderRepo = "BepInEx/BepInEx";

        private static readonly HttpClient Web = MakeClient();

        private static HttpClient MakeClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("FunniModInstaller/1.0");
            return client;
        }

        public static async Task<RemoteFile> Monke231()
        {
            var file = (Dictionary<string, object>)await Json(ModRepo + "/contents/Download/Monke231.dll");
            string sha = (string)file["sha"];
            return new RemoteFile { Version = "build " + sha.Substring(0, 7), Url = (string)file["download_url"], GitSha = sha };
        }

        public static async Task<RemoteFile> Utilla() =>
            Asset((Dictionary<string, object>)await Json(UtillaRepo + "/releases/latest"), "^Utilla\\.dll$");

        /// <summary>Newest BepInEx 5. Version 6 is a different loader that these mods don't support.</summary>
        public static async Task<RemoteFile> BepInEx()
        {
            var releases = ((object[])await Json(LoaderRepo + "/releases?per_page=50")).Cast<Dictionary<string, object>>();
            var newest = releases.FirstOrDefault(r => ((string)r["tag_name"]).StartsWith("v5.") && !(bool)r["prerelease"]);
            if (newest == null) throw new InstallException("Couldn't find BepInEx 5 on GitHub.");
            return Asset(newest, "^BepInEx_win_x64_5.*\\.zip$");
        }

        public static async Task<byte[]> Download(RemoteFile file)
        {
            var url = new Uri(file.Url);
            if (url.Scheme != "https" || (url.Host != "github.com" && url.Host != "raw.githubusercontent.com"))
                throw new InstallException("GitHub gave a strange download link, so nothing was downloaded.");

            byte[] data;
            try { data = await Web.GetByteArrayAsync(url); }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException)
            {
                throw new InstallException("The download failed. Check your internet and try again.");
            }
            if (!file.Matches(data))
                throw new InstallException("The download didn't match its fingerprint on GitHub, so it was thrown away. Try again.");
            return data;
        }

        private static RemoteFile Asset(Dictionary<string, object> release, string pattern)
        {
            var asset = ((object[])release["assets"]).Cast<Dictionary<string, object>>()
                .FirstOrDefault(a => Regex.IsMatch((string)a["name"], pattern));
            string digest = asset != null && asset.TryGetValue("digest", out var d) ? d as string : null;
            if (digest == null || !digest.StartsWith("sha256:"))
                throw new InstallException("The newest release on GitHub doesn't have the file this app expected.");
            return new RemoteFile
            {
                Version = ((string)release["tag_name"]).TrimStart('v'),
                Url = (string)asset["browser_download_url"],
                Sha256 = digest.Substring("sha256:".Length)
            };
        }

        private static async Task<object> Json(string path)
        {
            try
            {
                using (var reply = await Web.GetAsync(Api + path))
                {
                    if (reply.StatusCode == HttpStatusCode.NotFound)
                        throw new InstallException("GitHub can't find " + path.Substring(0, path.IndexOf('/', path.IndexOf('/') + 1)) + ". It may be private or deleted.");
                    if ((int)reply.StatusCode == 403 || (int)reply.StatusCode == 429)
                        throw new InstallException("GitHub says you've checked too many times. Wait an hour and try again.");
                    reply.EnsureSuccessStatusCode();
                    string text = await reply.Content.ReadAsStringAsync();
                    return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(text);
                }
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException)
            {
                throw new InstallException("Can't reach GitHub. Check your internet and try again.");
            }
        }
    }

    /// <summary>A problem with a message that's ready to show to the person using the app.</summary>
    public sealed class InstallException : Exception
    {
        public InstallException(string message) : base(message) { }
    }
}
