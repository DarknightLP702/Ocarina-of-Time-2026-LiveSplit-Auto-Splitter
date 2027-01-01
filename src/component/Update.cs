// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace OoT26
{
    // What GitHub says about one release. The addresses are fixed here: no setting and no file can change them
    public sealed class Release
    {
        public const string Project = "https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter";
        public const string ListAddress = "https://api.github.com/repos/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases?per_page=30";
        public const string DownloadStart = Project + "/releases/download/";
        public const string PageStart = "https://github.com/DarknightLP702/";
        internal static string PageOf(string version) { return Project + "/releases/tag/v" + version; }
        private const int LongestAnswer = 4 * 1024 * 1024;

        public string Version;   // "3.4.0", "3.4.0-rc.1"
        public bool Test;        // a test version: by its number, or marked as prerelease on GitHub
        public string Page = "", Zip = "", Digest = "";   // "" = not given or not allowed
        public long Size;

        public static bool IsNewer(string offered, string running)
        {
            SemVer there = SemVer.Parse(offered), here = SemVer.Parse(running);
            return there != null && here != null && there.CompareTo(here) > 0;
        }

        // Every release of the list that can be offered. A broken entry does not stop the others. Throws if it is no answer
        // of GitHub
        public static List<Release> ParseList(string json)
        {
            var all = new JavaScriptSerializer { MaxJsonLength = LongestAnswer, RecursionLimit = 20 }.DeserializeObject(json) as object[];
            if (all == null) throw new InvalidDataException();
            var list = new List<Release>();
            foreach (object one in all)
                try
                {
                    Release release = Entry(one as Dictionary<string, object>);
                    if (release != null) list.Add(release);
                }
                catch (Exception) { }
            return list;
        }

        // null = nothing to offer: a draft, a tag that is no version, no ZIP
        private static Release Entry(Dictionary<string, object> all)
        {
            if (all == null || Flag(all, "draft")) return null;
            SemVer version = SemVer.Parse(Text(all, "tag_name"));
            if (version == null) return null;
            var release = new Release { Version = version.ToString(), Test = version.Early || Flag(all, "prerelease"), Page = Allowed(Text(all, "html_url"), PageStart) };
            object value;
            var assets = all.TryGetValue("assets", out value) ? value as IEnumerable : null;
            if (assets == null) return null;
            string wanted = "oot26-autosplitter-v" + release.Version + ".zip";
            Dictionary<string, object> zip = null;
            foreach (object one in assets)
            {
                var asset = one as Dictionary<string, object>;
                if (asset == null || !Text(asset, "name").EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (zip == null || Text(asset, "name").Equals(wanted, StringComparison.OrdinalIgnoreCase)) zip = asset;
            }
            if (zip == null) return null;
            release.Zip = Allowed(Text(zip, "browser_download_url"), DownloadStart);
            release.Digest = Text(zip, "digest");
            if (zip.TryGetValue("size", out value) && (value is int || value is long)) release.Size = Convert.ToInt64(value);
            return release;
        }

        // The address as it is really asked for ("..", for example, is resolved), "" if it leads anywhere else
        internal static string Allowed(string address, string start)
        {
            Uri uri;
            if (!Uri.TryCreate(address, UriKind.Absolute, out uri) || !uri.AbsoluteUri.StartsWith(start, StringComparison.Ordinal)
                || uri.AbsoluteUri.IndexOf("%2e", StringComparison.OrdinalIgnoreCase) >= 0) return "";   // a hidden ".."
            return uri.AbsoluteUri;
        }

        private static string Text(Dictionary<string, object> all, string name)
        {
            object value;
            return all.TryGetValue(name, out value) && value is string ? (string)value : "";
        }

        private static bool Flag(Dictionary<string, object> all, string name)
        {
            object value;
            return all.TryGetValue(name, out value) && value is bool && (bool)value;
        }

        // The one question to GitHub. Throws when there is no usable answer
        internal static List<Release> Ask()
        {
            using (WebAnswer answer = Web.Open(new Uri(ListAddress), 8000))
            using (var all = new MemoryStream())
            {
                var part = new byte[8192];
                int read;
                while ((read = answer.Body.Read(part, 0, part.Length)) > 0)
                {
                    all.Write(part, 0, read);
                    if (all.Length > LongestAnswer) throw new InvalidDataException();
                }
                return ParseList(Encoding.UTF8.GetString(all.ToArray()));
            }
        }
    }

    // One answer of a web server
    public sealed class WebAnswer : IDisposable
    {
        public int Status;
        public string Location = "";
        public Stream Body;
        public Action Abort, Close;

        public void Dispose()
        {
            if (Close != null) Close();
            else if (Body != null) Body.Dispose();
        }
    }

    // HTTPS only. Nothing about the user or the PC is sent, only the name of the program
    internal static class Web
    {
        // One request without following redirects. Only the tests put something else here
        internal static Func<Uri, int, WebAnswer> Request = Send;

        public static WebAnswer Open(Uri address, int timeout)
        {
            for (int i = 0; i < 6; i++)
            {
                if (address.Scheme != Uri.UriSchemeHttps) throw new WebException("not https");
                WebAnswer answer = Request(address, timeout);
                if (answer.Status == 200) return answer;
                answer.Dispose();
                if (answer.Status < 300 || answer.Status > 308 || string.IsNullOrEmpty(answer.Location)) throw new WebException("status " + answer.Status);
                address = new Uri(address, answer.Location);
            }
            throw new WebException("too many redirects");
        }

        private static WebAnswer Send(Uri address, int timeout)
        {
            // Added to what LiveSplit uses. 0 = Windows chooses, which includes TLS 1.2; adding a flag would take the others away
            if (ServicePointManager.SecurityProtocol != 0) ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var request = (HttpWebRequest)WebRequest.Create(address);
            request.UserAgent = "OoT26-Autosplitter";
            request.AllowAutoRedirect = false;
            request.Timeout = timeout;
            request.ReadWriteTimeout = timeout;
            var response = (HttpWebResponse)request.GetResponse();   // an error status is a WebException
            return new WebAnswer
            {
                Status = (int)response.StatusCode, Location = response.Headers["Location"], Body = response.GetResponseStream(),
                Abort = request.Abort, Close = response.Close
            };
        }
    }
}
