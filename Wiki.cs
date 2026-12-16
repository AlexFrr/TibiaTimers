// TibiaWiki lookup: clean item/spell pictures (transparent background) and durations / cooldowns.
// Runs on the user's PC, results are cached in the icons folder.
using System;
using System.Collections.Generic;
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

        // last way, if switched on (Pictures page): the free picture service wsrv.nl fetches it from the wiki and passes it on
        public static bool UseProxy = true;
        public static byte[] ViaProxy(string url)
        {
            if (!UseProxy) return null;
            try
            {
                string bare = url.StartsWith("https://") ? url.Substring(8) : url.StartsWith("http://") ? url.Substring(7) : url;
                string path = bare.Split('?')[0].ToLowerInvariant();
                string fmt = path.Contains(".png") ? "png" : path.Contains(".jpg") || path.Contains(".jpeg") ? "jpg" : "gif";
                string u = "https://wsrv.nl/?url=" + Uri.EscapeDataString(bare) + "&output=" + fmt + (fmt == "gif" ? "&n=-1" : "");
                using (WebClient wc = Client())
                {
                    byte[] b = wc.DownloadData(u);
                    if (b != null && b.Length > 8) { Log("got it through wsrv.nl: " + url); return b; }
                }
            }
            catch (Exception ex) { Log("wsrv.nl failed too: " + ex.Message + " (" + url + ")"); }
            return null;
        }

        // Windows' own curl.exe (it gets through where .NET is refused with 403)
        public static byte[] CurlBytes(string url)
        {
            string tmp = null;
            try
            {
                string curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
                if (!File.Exists(curl)) return null;
                tmp = Path.GetTempFileName();
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(curl,
                    "-sSL --max-time 25 --fail -A \"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36\" " +
                    "-H \"Accept: image/gif,image/png,image/*;q=0.8,*/*;q=0.5\" -o \"" + tmp + "\" \"" + url.Replace("\"", "%22") + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                {
                    if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } Log("curl timed out: " + url); return null; }
                    if (p.ExitCode != 0) { Log("curl refused too (exit " + p.ExitCode + (p.ExitCode == 22 ? ", e.g. 403" : "") + "): " + url); return null; }
                }
                byte[] b = File.ReadAllBytes(tmp);
                return b.Length > 0 ? b : null;
            }
            catch { return null; }
            finally { try { if (tmp != null) File.Delete(tmp); } catch { } }
        }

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
            Bitmap b = BuiltIn(name);
            if (b == null)
            {
                DbEntry e = GameDb.Find(name); // spell words like "exori gran" -> its picture
                if (e != null) b = BuiltIn(e.Name);
            }
            return b ?? IconStore.LoadImage(WikiFileFor(name));
        }

        // TibiaWiki pictures that are built into TibiaTimers.exe (downloaded when the exe is built)
        // an animated GIF's fullest frame (effects often start with an empty frame); other pictures as they are
        public static Bitmap Fullest(Image im)
        {
            int frames = 1;
            try { frames = im.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time); } catch { }
            Bitmap best = null; int bestCount = -1;
            for (int f = 0; f < Math.Max(1, Math.Min(frames, 60)); f++)
            {
                if (frames > 1) try { im.SelectActiveFrame(System.Drawing.Imaging.FrameDimension.Time, f); } catch { break; }
                Bitmap b = new Bitmap(im.Width, im.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(b)) g.DrawImage(im, 0, 0, im.Width, im.Height);
                if (frames <= 1) return b;
                int n = 0;
                BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int[] px = new int[b.Width * b.Height];
                    System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
                    foreach (int v in px) if (((v >> 24) & 0xff) > 40) n++;
                }
                finally { b.UnlockBits(d); }
                if (n > bestCount) { if (best != null) best.Dispose(); best = b; bestCount = n; }
                else b.Dispose();
            }
            if (frames > 1) try { im.SelectActiveFrame(System.Drawing.Imaging.FrameDimension.Time, 0); } catch { }
            return best;
        }

        // the original file (animated GIF) for a name: built in, or downloaded earlier; null = none
        public static byte[] RawFor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (string n in new string[] { name, GameDbName(name) })
            {
                if (n == null) continue;
                try
                {
                    string res = "pic_" + IconStore.Safe(n.Trim()).ToLowerInvariant();
                    using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                        if (st != null) { using (MemoryStream ms = new MemoryStream()) { st.CopyTo(ms); return ms.ToArray(); } }
                }
                catch { }
            }
            try
            {
                string f = Path.Combine(IconStore.Folder, Path.ChangeExtension(WikiFileFor(name), ".gif"));
                if (File.Exists(f)) return File.ReadAllBytes(f);
            }
            catch { }
            return null;
        }

        static string GameDbName(string name)
        {
            try { DbEntry e = GameDb.Find(name); return e != null ? e.Name : null; } catch { return null; }
        }

        public static Bitmap BuiltIn(string name)
        {
            try
            {
                string res = "pic_" + IconStore.Safe(name.Trim()).ToLowerInvariant();
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                {
                    if (st == null) return null;
                    using (Image im = Image.FromStream(st))
                    {
                        return Fullest(im);
                    }
                }
            }
            catch { return null; }
        }

        // names TibiaWiki has no picture for (icons\\wiki_missing.txt) - not asked again on every start
        static HashSet<string> missing;
        static string MissingFile { get { return Path.Combine(IconStore.Folder, "wiki_missing3.txt"); } }   // new list: the old one had pictures refused with 403, not missing

        public static bool KnownMissing(string name)
        {
            lock (typeof(Wiki))
            {
                if (missing == null)
                {
                    missing = new HashSet<string>();
                    try { if (File.Exists(MissingFile)) foreach (string l in File.ReadAllLines(MissingFile)) if (l.Trim().Length > 0) missing.Add(l.Trim()); }
                    catch { }
                }
                return missing.Contains((name ?? "").Trim().ToLowerInvariant());
            }
        }

        public static void MarkMissing(string name)
        {
            if (refused) return;   // refused, not missing: try again next time
            string n = (name ?? "").Trim().ToLowerInvariant();
            if (n.Length == 0 || KnownMissing(n)) return;
            lock (typeof(Wiki))
            {
                missing.Add(n);
                try { Directory.CreateDirectory(IconStore.Folder); File.AppendAllText(MissingFile, n + Environment.NewLine); } catch { }
            }
        }

        // a short log of failed downloads, so problems can be found (icons\wiki.log)
        public static void Log(string what)
        {
            try
            {
                Directory.CreateDirectory(IconStore.Folder);
                File.AppendAllText(Path.Combine(IconStore.Folder, "wiki.log"), DateTime.Now.ToString("s") + "  " + what + Environment.NewLine);
            }
            catch { }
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
            if (json.Contains("\"error\""))
            {
                // wrong upper/lower case or a slightly different name: try Title Case, then the wiki search
                string alt = TitleCase(name);
                using (WebClient wc = Client())
                    json = wc.DownloadString(Api + Uri.EscapeDataString(alt));
                if (json.Contains("\"error\""))
                {
                    alt = ResolveTitle(name);
                    if (string.IsNullOrEmpty(alt)) return null;
                    using (WebClient wc = Client())
                        json = wc.DownloadString(Api + Uri.EscapeDataString(alt));
                    if (json.Contains("\"error\"")) return null;
                }
            }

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
        [ThreadStatic] static byte[] lastData;
        [ThreadStatic] static bool refused;      // the last download was refused (403) - that's not "TibiaWiki has no picture"   // the file as downloaded (animated GIFs are kept as they are, for animation)

        public static bool SavePicture(string name, string title)
        {
            lastData = null;
            refused = false;
            string t = title.Trim().Replace(' ', '_');
            Bitmap img = Download(t + ".gif") ?? Download(t + ".png");
            if (img == null)
            {
                string tc = TitleCase(title).Replace(' ', '_');
                if (tc != t) img = Download(tc + ".gif") ?? Download(tc + ".png");
            }
            if (img == null)
            {
                string found = ResolveTitle(title);
                if (!string.IsNullOrEmpty(found) && found.Replace(' ', '_') != t)
                    img = Download(found.Replace(' ', '_') + ".gif") ?? Download(found.Replace(' ', '_') + ".png");
            }
            if (img == null) return false;
            try
            {
                Directory.CreateDirectory(IconStore.Folder);
                img.Save(Path.Combine(IconStore.Folder, WikiFileFor(name)), ImageFormat.Png);
                byte[] raw = lastData;
                if (raw != null && raw.Length > 6 && raw[0] == 'G' && raw[1] == 'I' && raw[2] == 'F')
                    File.WriteAllBytes(Path.Combine(IconStore.Folder, Path.ChangeExtension(WikiFileFor(name), ".gif")), raw);
                return true;
            }
            catch { return false; }
            finally { img.Dispose(); }
        }

        const string Query = "https://tibia.fandom.com/api.php?format=json&action=query";

        // direct file URL from the wiki API (no redirects to guess), "" if the file doesn't exist
        static string FileUrl(string file)
        {
            try
            {
                string json;
                using (WebClient wc = Client())
                    json = wc.DownloadString(Query + "&prop=imageinfo&iiprop=url&titles=" + Uri.EscapeDataString("File:" + file));
                Match m = Regex.Match(json, "\"url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                return m.Success ? JsonString(m.Groups[1].Value) : "";
            }
            catch (Exception ex) { Log("imageinfo " + file + " : " + ex.Message); return ""; }
        }

        // best matching page title for whatever the user typed ("great mana potion" -> "Great Mana Potion")
        public static string ResolveTitle(string name)
        {
            try
            {
                string json;
                using (WebClient wc = Client())
                    json = wc.DownloadString(Query + "&list=search&srlimit=1&srsearch=" + Uri.EscapeDataString(name.Trim()));
                Match m = Regex.Match(json, "\"title\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                return m.Success ? JsonString(m.Groups[1].Value) : null;
            }
            catch { return null; }
        }

        static string TitleCase(string s)
        {
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase((s ?? "").Trim().ToLowerInvariant());
        }

        static Bitmap Download(string file)
        {
            string url = FileUrl(file);
            if (url.Length == 0) url = FileUrl(char.ToUpperInvariant(file[0]) + file.Substring(1));
            if (url.Length == 0)
            {
                // old way: follow Special:FilePath redirects by hand
                try
                {
                    url = FilePath + Uri.EscapeDataString(file);
                    for (int hop = 0; hop < 5; hop++)
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                        req.AllowAutoRedirect = false;
                        req.UserAgent = "TibiaTimers/" + Updater.CurrentText;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        {
                            string loc = resp.Headers["Location"];
                            if (string.IsNullOrEmpty(loc)) break;
                            url = new Uri(new Uri(url), loc).ToString();
                        }
                    }
                }
                catch { return null; }
            }
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                // the wiki CDN sends WebP by default, which Windows can't read - ask for the original GIF/PNG
                if (url.Contains("nocookie.net") && !url.Contains("format=original"))
                    url += (url.Contains("?") ? "&" : "?") + "format=original";
                byte[] data = null;
                try
                {
                    using (WebClient wc = Client())
                    {
                        wc.Headers.Add("Accept", "image/gif,image/png;q=0.9,*/*;q=0.1");
                        data = wc.DownloadData(url);
                    }
                }
                catch (Exception ex)
                {
                    // the picture server refuses .NET on some PCs (403) - Windows' own curl gets through, but not always
                    // at once: a few tries with pauses
                    for (int tr = 0; tr < 4 && data == null; tr++)
                    {
                        if (tr > 0) System.Threading.Thread.Sleep(1500 * tr);
                        data = CurlBytes(url);
                    }
                    if (data == null) data = ViaProxy(url);
                    if (data == null) { refused = true; throw; }
                    Log(file + " <- " + url + " : " + ex.Message + " -> got it with curl");
                }
                lastData = data;
                using (MemoryStream ms = new MemoryStream(data))
                using (Image im = Image.FromStream(ms))
                {
                    return Fullest(im);
                }
            }
            catch (Exception ex) { Log(file + " <- " + url + " : " + ex.Message); return null; }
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
