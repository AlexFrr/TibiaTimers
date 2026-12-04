// TibiaWiki lookup: clean item/spell pictures (transparent background) and durations / cooldowns.
// Runs on the user's PC, results are cached in the icons folder.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace TibiaTimers
{
    class WikiInfo
    {
        public string Title;      // page title (e.g. "Blood Rage" for "utito tempo")
        public int Seconds;       // 0 = unknown
        public bool IsSpell;
        public string ImageFile;  // cached picture in the icons folder ("" = none)
    }

    static class Wiki
    {
        const string Api = "https://tibia.fandom.com/api.php?action=parse&prop=wikitext&format=json&redirects=1&page=";
        const string FilePath = "https://tibia.fandom.com/wiki/Special:FilePath/";

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            WebClient wc = new WebClient();
            wc.Headers.Add("User-Agent", "TibiaTimers/" + Updater.CurrentText + " (github.com/AlexFrr/TibiaTimers)");
            wc.Encoding = Encoding.UTF8;
            return wc;
        }

        public static string WikiFileFor(string name)
        {
            return "wiki_" + IconStore.Safe(name) + ".png";
        }

        // cached TibiaWiki picture for this name, or null
        public static Bitmap CachedImage(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return IconStore.LoadImage(WikiFileFor(name));
        }

        // network! call from a background thread
        public static WikiInfo Lookup(string name)
        {
            WikiInfo info = new WikiInfo();
            info.ImageFile = "";
            if (string.IsNullOrEmpty(name)) return null;
            string json;
            using (WebClient wc = Client())
                json = wc.DownloadString(Api + Uri.EscapeDataString(name.Trim()));
            if (json.Contains("\"error\"")) return null;

            Match tm = Regex.Match(json, "\"title\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            info.Title = tm.Success ? JsonString(tm.Groups[1].Value) : name;
            int k = json.IndexOf("\"*\":\"");
            string wt = "";
            if (k >= 0)
            {
                Match wm = Regex.Match(json.Substring(k + 4), "^\"((?:\\\\.|[^\"\\\\])*)\"");
                if (wm.Success) wt = JsonString(wm.Groups[1].Value);
            }
            info.IsSpell = wt.Contains("{{Infobox Spell");

            // cooldown field (spells: seconds; items: "10 minutes")
            Match cd = Regex.Match(wt, @"^\|\s*cooldown\s*=\s*([^\n]+)$", RegexOptions.Multiline);
            if (cd.Success) info.Seconds = ParseDuration(cd.Groups[1].Value.Trim(), info.IsSpell);
            // otherwise "... for 10 minutes" in the item notes
            if (info.Seconds <= 0 && !info.IsSpell)
            {
                Match n = Regex.Match(wt, @"for (\d+(?:\.\d+)?)\s*(second|minute|hour)s?", RegexOptions.IgnoreCase);
                if (n.Success) info.Seconds = ParseDuration(n.Groups[1].Value + " " + n.Groups[2].Value, false);
            }

            // picture: <Title>.gif (transparent), saved as png for the user's name
            if (SavePicture(name, info.Title)) info.ImageFile = WikiFileFor(name);
            return info;
        }

        // downloads the TibiaWiki picture of page 'title' and stores it for 'name'
        public static bool SavePicture(string name, string title)
        {
            Bitmap img = Download(title.Replace(' ', '_') + ".gif") ?? Download(title.Replace(' ', '_') + ".png");
            if (img == null) return false;
            try
            {
                Directory.CreateDirectory(IconStore.Folder);
                img.Save(Path.Combine(IconStore.Folder, WikiFileFor(name)), ImageFormat.Png);
                return true;
            }
            catch { return false; }
            finally { img.Dispose(); }
        }

        static Bitmap Download(string file)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                // ask for the original GIF/PNG - by default the wiki may send WebP, which Windows can't read
                string url = FilePath + Uri.EscapeDataString(file);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.AllowAutoRedirect = false;
                req.UserAgent = "TibiaTimers/" + Updater.CurrentText;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    string loc = resp.Headers["Location"];
                    if (!string.IsNullOrEmpty(loc)) url = loc;
                }
                if (!url.Contains("format=original")) url += (url.Contains("?") ? "&" : "?") + "format=original";
                byte[] data;
                using (WebClient wc = Client())
                {
                    wc.Headers.Add("Accept", "image/gif,image/png,image/*;q=0.5");
                    data = wc.DownloadData(url);
                }
                using (MemoryStream ms = new MemoryStream(data))
                using (Image im = Image.FromStream(ms))
                {
                    Bitmap b = new Bitmap(im.Width, im.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(b)) g.DrawImage(im, 0, 0, im.Width, im.Height); // first frame of animated gifs
                    return b;
                }
            }
            catch { return null; }
        }

        static int ParseDuration(string s, bool secondsIfBare)
        {
            Match m = Regex.Match(s, @"(\d+(?:\.\d+)?)\s*(s|sec|second|seconds|m|min|minute|minutes|h|hour|hours)?\b", RegexOptions.IgnoreCase);
            if (!m.Success) return 0;
            double v = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            string u = m.Groups[2].Value.ToLowerInvariant();
            if (u.StartsWith("h")) v *= 3600;
            else if (u.StartsWith("m")) v *= 60;
            else if (u.Length == 0 && !secondsIfBare) v *= 60; // bare number on an item = minutes
            return (int)Math.Round(v);
        }

        static string JsonString(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
                char n = s[++i];
                switch (n)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': break;
                    case 'u':
                        if (i + 4 < s.Length) { sb.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; }
                        break;
                    default: sb.Append(n); break;
                }
            }
            return sb.ToString();
        }
    }
}
