using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using CapsAccents.Localization;

namespace CapsAccents.Setup
{
    /// <summary>Checks GitHub Releases for a newer version and downloads (and verifies) its exe.</summary>
    internal static class Updater
    {
        public const string ExeAsset = "CapsAccents.exe";
        public const string ChecksumAsset = "SHA256SUMS.txt";

        public sealed class ReleaseInfo
        {
            public Version Version;
            public string ExeUrl;
            public string ChecksumUrl;
        }

        public static ReleaseInfo GetLatest()
        {
            string json;
            using (WebClient client = NewClient())
            {
                client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                json = client.DownloadString(AppInfo.LatestReleaseApi);
            }

            var release = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
            var info = new ReleaseInfo { Version = ParseVersion((string)release["tag_name"]) };
            foreach (object item in (IEnumerable)release["assets"])
            {
                var asset = (Dictionary<string, object>)item;
                string name = (string)asset["name"];
                string url = (string)asset["browser_download_url"];
                if (string.Equals(name, ExeAsset, StringComparison.OrdinalIgnoreCase))
                    info.ExeUrl = url;
                else if (string.Equals(name, ChecksumAsset, StringComparison.OrdinalIgnoreCase))
                    info.ChecksumUrl = url;
            }
            return info;
        }

        /// <summary>Downloads the release exe into a fresh temporary folder and returns its path.</summary>
        public static string Download(ReleaseInfo release)
        {
            if (release.ExeUrl == null)
                throw new InvalidOperationException(Strings.NoExeInRelease);

            string folder = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-update-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string exe = Path.Combine(folder, ExeAsset);

            using (WebClient client = NewClient())
            {
                client.DownloadFile(release.ExeUrl, exe);
                if (release.ChecksumUrl != null)
                {
                    string expected = FindChecksum(client.DownloadString(release.ChecksumUrl), ExeAsset);
                    if (expected != null && !string.Equals(expected, Sha256(exe), StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(exe);
                        throw new InvalidDataException(Strings.ChecksumMismatch);
                    }
                }
            }
            return exe;
        }

        public static Version ParseVersion(string tag)
        {
            Version v = Version.Parse(tag.Trim().TrimStart('v', 'V'));
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }

        /// <summary>Reads a "hash  file" line (sha256sum format).</summary>
        public static string FindChecksum(string sums, string fileName)
        {
            foreach (string line in sums.Split('\n'))
            {
                string[] parts = line.Trim().Split(new[] { ' ', '\t', '*' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && string.Equals(parts[1], fileName, StringComparison.OrdinalIgnoreCase))
                    return parts[0];
            }
            return null;
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                var builder = new StringBuilder();
                foreach (byte b in sha.ComputeHash(stream))
                    builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        private static WebClient NewClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new WebClient { Encoding = Encoding.UTF8 };
            client.Headers[HttpRequestHeader.UserAgent] = AppInfo.Name + "/" + AppInfo.VersionText;
            return client;
        }
    }
}
