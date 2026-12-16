using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

// Reads a character's spawn reservations from TibiaLoot.com's reservation board, the same way Tibia Bestiary does.
// Board: https://tibialoot.com/servers/<discord server id>/reservations?q=<character>
static class TibiaLoot
{
    static readonly Regex LiSpot = new Regex("<li id=\"spot-\\d+\"");
    static readonly Regex SpotName = new Regex("data-board-spot-link[^>]*>([^<]+)</a>");
    static readonly Regex Day = new Regex(">\\s*(Mon|Tue|Wed|Thu|Fri|Sat|Sun)\\s+(\\d{1,2})\\s+(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\\s*<");
    static readonly Regex Res = new Regex("<li id=\"reservation-\\d+\"");
    static readonly Regex Time = new Regex("(\\d{1,2}):(\\d{2})\\s*[\\u2013-]\\s*(\\d{1,2}):(\\d{2})");
    static readonly Regex Author = new Regex("data-author-link[^>]*>([^<]+)</a>");
    static readonly Regex Img = new Regex("src=\"(/spot-images/\\d+\\?[^\"]*)\"");
    static readonly Regex SlugRx = new Regex("href=\"/servers/[^/\"]+/spots/([^\"/?#]+)\"");
    static readonly Regex Title = new Regex("<title>\\s*Reservations\\s*-\\s*([^<]+?)\\s*</title>");
    const string Months = "JanFebMarAprMayJunJulAugSepOctNovDec";
    public const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36 TibiaTimers";

    // the board's times are German time
    static TimeZoneInfo berlin;
    static TimeZoneInfo Berlin
    {
        get
        {
            if (berlin == null)
            {
                try { berlin = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time"); }
                catch { berlin = TimeZoneInfo.Local; }
            }
            return berlin;
        }
    }

    public static string Unesc(string s)
    {
        return s.Replace("&amp;", "&").Replace("&#39;", "'").Replace("&#039;", "'").Replace("&quot;", "\"").Replace("&lt;", "<").Replace("&gt;", ">").Replace("&#x2060;", "");
    }

    public static string BoardUrl(string server, string character)
    {
        return "https://tibialoot.com/servers/" + server + "/reservations?q=" + Uri.EscapeDataString(character);
    }

    public static string Get(string url)
    {
        try { return Get0(url); }
        catch (WebException)
        {
            string viaCurl = Curl(url);
            if (viaCurl != null) return viaCurl;
            throw;
        }
    }

    // Windows' own curl (like Tibia Bestiary does when the normal way is refused)
    static string Curl(string url)
    {
        try
        {
            string curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
            if (!File.Exists(curl)) return null;
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(curl,
                "-sSL --max-time 20 --fail --compressed -A \"" + UA + "\" \"" + url + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
            {
                string outp = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(25000)) { try { p.Kill(); } catch { } return null; }
                return p.ExitCode == 0 && outp.Length > 0 ? outp : null;
            }
        }
        catch { return null; }
    }

    static string Get0(string url)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = UA;
        req.Accept = "text/html,*/*";
        req.Timeout = 15000;
        req.ReadWriteTimeout = 15000;
        req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    // JSON APIs (TibiaData)
    public static string GetApi(string url)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = UA;
        req.Accept = "application/json";
        req.Timeout = 15000;
        req.ReadWriteTimeout = 15000;
        req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    public static byte[] GetBytes(string url)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        using (WebClient wc = new WebClient())
        {
            wc.Headers.Add("User-Agent", UA);
            return wc.DownloadData(url);
        }
    }

    public static string ServerName(string html)
    {
        Match m = Title.Match(html);
        return m.Success ? Unesc(m.Groups[1].Value) : null;
    }

    // midnight (German time) of the given day/month nearest to now
    static DateTime DayOf(int day, int month0, DateTime nowBerlin)
    {
        DateTime best = DateTime.MinValue;
        for (int y = nowBerlin.Year - 1; y <= nowBerlin.Year + 1; y++)
        {
            DateTime d;
            try { d = new DateTime(y, month0 + 1, day); } catch { continue; }
            if (best == DateTime.MinValue || Math.Abs((d - nowBerlin).TotalDays) < Math.Abs((best - nowBerlin).TotalDays)) best = d;
        }
        return best;
    }

    // German day + minutes -> your local time
    static DateTime At(DateTime dayBerlin, int minutes)
    {
        DateTime t = dayBerlin.Date.AddDays(minutes / 1440).AddHours(minutes % 1440 / 60).AddMinutes(minutes % 60);
        DateTime utc;
        try { utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), Berlin); }
        catch { utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(t.AddHours(1), DateTimeKind.Unspecified), Berlin); } // a time skipped by the clock change
        return utc.ToLocalTime();
    }

    static int Dist(string a, string b)
    {
        int[] prev = new int[b.Length + 1], cur = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (int j = 1; j <= b.Length; j++)
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            int[] t = prev; prev = cur; cur = t;
        }
        return prev[b.Length];
    }

    // same rule as Tibia Bestiary: one of the names in "A/B/C" is the character (small typos allowed for long names)
    // any of your names (after a name change TibiaLoot still has bookings under the old one)
    public static bool IsMine(string who, IEnumerable<string> names)
    {
        foreach (string n in names) if (IsMine(who, n)) return true;
        return false;
    }

    public static bool IsMine(string who, string character)
    {
        string c = (character ?? "").Trim().ToLowerInvariant();
        if (c.Length == 0) return false;
        foreach (string part in who.Split('/'))
        {
            string p = part.Trim().ToLowerInvariant();
            if (p.Length == 0) continue;
            if (p == c) return true;
            if (c.Length >= 6 && Math.Abs(c.Length - p.Length) <= 2 && Dist(p, c) <= 2) return true;
        }
        return false;
    }

    // every spawn on the board (also the free ones)
    public static List<string> SpotNames(string html)
    {
        List<string> l = new List<string>();
        foreach (Match m in SpotName.Matches(html ?? ""))
        {
            string n = Unesc(m.Groups[1].Value).Trim();
            if (n.Length > 0 && !l.Contains(n)) l.Add(n);
        }
        return l;
    }

    public class Reservation
    {
        public string Spawn = "", Who = "", Img = "", Slug = "";   // Slug: the spawn's page name ("norcferatu-fortress")
        public DateTime Start, End;   // local time
    }

    // every reservation on the (filtered) board page
    // ---- your own past reservations with the exp TibiaLoot worked out for each (character page, any date range) ----
    public class Hunt
    {
        public string Spawn = "", Slug = "";
        public DateTime Start;   // local time
        public long Exp = -1;    // -1 = not known yet ("Pending" / "No data")
        public string Key { get { return (Slug.Length > 0 ? Slug : Spawn.ToLowerInvariant()) + "|" + Start.Ticks; } }
    }

    static readonly Regex HuntWhen = new Regex(">\\s*(Mon|Tue|Wed|Thu|Fri|Sat|Sun)\\s+(\\d{1,2})\\s+(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)(?:\\s+(\\d{4}))?\\s+(\\d{1,2}):(\\d{2})");
    static readonly Regex HuntSpot = new Regex("/stats/spots/([^\"/?#]*)\"[^>]*>([^<]+)</a>");
    static readonly Regex HuntExp = new Regex(">Experience</span>\\s*<span[^>]*>([^<]*)</span>");

    // the page lists at most 20, so a range with 20 is split in halves until every reservation is seen
    public static List<Hunt> Hunts(string character, DateTime fromDay, DateTime toDay)
    {
        Dictionary<string, Hunt> all = new Dictionary<string, Hunt>();
        Collect(character, fromDay.Date, toDay.Date, all, 0);
        List<Hunt> l = new List<Hunt>(all.Values);
        l.Sort((a, b) => a.Start.CompareTo(b.Start));
        return l;
    }

    static void Collect(string character, DateTime from, DateTime to, Dictionary<string, Hunt> into, int depth)
    {
        string url = "https://tibialoot.com/characters/" + Uri.EscapeDataString(character) + "/reservations?from=" + from.ToString("yyyy-MM-dd") + "&to=" + to.ToString("yyyy-MM-dd");
        List<Hunt> rows = ParseHunts(Get(url), to);
        if (rows.Count >= 20 && to > from && depth < 12)
        {
            DateTime mid = from.AddDays(Math.Floor((to - from).TotalDays / 2));
            Collect(character, from, mid, into, depth + 1);
            Collect(character, mid.AddDays(1), to, into, depth + 1);
            return;
        }
        foreach (Hunt h in rows) into[h.Key] = h;
    }

    public static List<Hunt> ParseHunts(string html, DateTime toDay)
    {
        List<Hunt> l = new List<Hunt>();
        int at = html.IndexOf("Latest reservations", StringComparison.Ordinal);
        if (at < 0) return l;
        string[] rows = html.Substring(at).Split(new string[] { "<tr class=\"grid" }, StringSplitOptions.None);
        for (int i = 1; i < rows.Length; i++)
        {
            string r = rows[i];
            Match w = HuntWhen.Match(r), sp = HuntSpot.Match(r), ex = HuntExp.Match(r);
            if (!w.Success || !sp.Success) continue;
            int day = int.Parse(w.Groups[2].Value), mon = Months.IndexOf(w.Groups[3].Value) / 3 + 1;
            int year = w.Groups[4].Success ? int.Parse(w.Groups[4].Value) : toDay.Year;
            DateTime d;
            try { d = new DateTime(year, mon, day); } catch { continue; }
            if (!w.Groups[4].Success && d > toDay.AddDays(1)) { try { d = new DateTime(year - 1, mon, day); } catch { continue; } }
            Hunt h = new Hunt();
            h.Slug = sp.Groups[1].Value;
            h.Spawn = Unesc(sp.Groups[2].Value).Trim();
            h.Start = At(d, int.Parse(w.Groups[5].Value) * 60 + int.Parse(w.Groups[6].Value));
            long v;
            string e = ex.Success ? ex.Groups[1].Value.Replace(",", "").Replace(".", "").Trim() : "";
            h.Exp = long.TryParse(e, out v) ? v : -1;
            l.Add(h);
        }
        return l;
    }

    public static DateTime BerlinToday { get { return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Berlin).Date; } }

    // your experience in one spawn on the board's stats page (TibiaLoot reads it after each reservation):
    // { experience, experience per hour, reservations }; all 0 if you didn't hunt there in that time; null if the page couldn't be read
    public static long[] SpotExp(string server, string slug, string character, string days)
    {
        string html = Get("https://tibialoot.com/servers/" + server + "/stats/spots/" + slug + "?days=" + days);
        return ParseSpotExp(html, character);
    }

    public static long[] ParseSpotExp(string html, string character)
    {
        if (html == null || html.IndexOf("Experience", StringComparison.Ordinal) < 0) return null;
        foreach (Match m in Regex.Matches(html, "href=\"/characters/[^\"]*\"[^>]*>([^<]+)</a>"))
        {
            if (!string.Equals(Unesc(m.Groups[1].Value).Trim(), character.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            int end = html.IndexOf("</tr>", m.Index, StringComparison.Ordinal);
            if (end < 0) end = html.Length;
            string row = html.Substring(m.Index, end - m.Index);
            if (row.IndexOf(">Exp/h<", StringComparison.Ordinal) < 0) continue;   // the stats table row, not another link
            return new long[] { Cell(row, "Experience"), Cell(row, "Exp/h"), Cell(row, "Reservations") };
        }
        return new long[] { 0, 0, 0 };
    }

    static long Cell(string row, string label)
    {
        Match c = Regex.Match(row, ">" + Regex.Escape(label) + "</span>\\s*<span[^>]*>([\\d,.]+)</span>");
        long v;
        return c.Success && long.TryParse(c.Groups[1].Value.Replace(",", "").Replace(".", ""), out v) ? v : 0;
    }

    public static List<Reservation> Parse(string html)
    {
        List<Reservation> list = new List<Reservation>();
        DateTime nowBerlin = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Berlin);
        List<int> starts = new List<int>();
        foreach (Match m in LiSpot.Matches(html)) starts.Add(m.Index);
        for (int i = 0; i < starts.Count; i++)
        {
            string spot = html.Substring(starts[i], (i + 1 < starts.Count ? starts[i + 1] : html.Length) - starts[i]);
            Match nm = SpotName.Match(spot);
            if (!nm.Success) continue;
            string name = Unesc(nm.Groups[1].Value).Trim();
            Match im = Img.Match(spot);
            string img = im.Success ? Unesc(im.Groups[1].Value) : "";
            Match sm = SlugRx.Match(spot);
            string slug = sm.Success ? sm.Groups[1].Value : "";
            int sched = spot.IndexOf("data-schedule");
            if (sched < 0) continue;
            string s = spot.Substring(sched);

            List<int[]> marks = new List<int[]>();
            foreach (Match m in Day.Matches(s)) marks.Add(new int[] { m.Index, 0 });
            foreach (Match m in Res.Matches(s)) marks.Add(new int[] { m.Index, 1 });
            marks.Sort((a, b) => a[0].CompareTo(b[0]));
            DateTime day = DateTime.MinValue;
            for (int j = 0; j < marks.Count; j++)
            {
                int end = j + 1 < marks.Count ? marks[j + 1][0] : s.Length;
                string part = s.Substring(marks[j][0], end - marks[j][0]);
                if (marks[j][1] == 0)
                {
                    Match dm = Day.Match(part);
                    if (dm.Success) day = DayOf(int.Parse(dm.Groups[2].Value), Months.IndexOf(dm.Groups[3].Value) / 3, nowBerlin);
                    continue;
                }
                if (day == DateTime.MinValue) continue;
                Match tm = Time.Match(part);
                if (!tm.Success) continue;
                int a1 = int.Parse(tm.Groups[1].Value) * 60 + int.Parse(tm.Groups[2].Value);
                int a2 = int.Parse(tm.Groups[3].Value) * 60 + int.Parse(tm.Groups[4].Value);
                if (a2 <= a1) a2 += 1440;
                List<string> who = new List<string>();
                foreach (Match am in Author.Matches(part)) who.Add(Unesc(am.Groups[1].Value).Trim());
                Reservation r = new Reservation();
                r.Spawn = name;
                r.Img = img;
                r.Slug = slug;
                r.Start = At(day, a1);
                r.End = At(day, a2);
                r.Who = string.Join("/", who.ToArray());
                list.Add(r);
            }
        }
        return list;
    }
}
