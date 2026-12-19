using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace TibiaTimers
{
    // ======================================================================
    // Raids (messages + timings from TibiaWiki, built in as raids.json)
    // ======================================================================
    class Raid
    {
        public string Name = "", City = "", Area = "";
        public List<string> Mobs = new List<string>();
        public List<KeyValuePair<int, string>> Events = new List<KeyValuePair<int, string>>();   // seconds after the first message, message ("" = wave without message)
        public int LastSecond { get { int m = 0; foreach (var e in Events) if (e.Key > m) m = e.Key; return m; } }
    }

    class RaidHit
    {
        public Raid Raid;
        public int Index;          // which message was pasted
        public DateTime At;        // when that message came (local time)
        public DateTime Start { get { return At.AddSeconds(-Raid.Events[Index].Key); } }
    }

    static class Raids
    {
        static List<Raid> all;

        public static List<Raid> All
        {
            get
            {
                if (all != null) return all;
                List<Raid> l = new List<Raid>();
                try
                {
                    string json;
                    using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("raids.json"))
                    using (StreamReader r = new StreamReader(st, Encoding.UTF8)) json = r.ReadToEnd();
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    js.MaxJsonLength = int.MaxValue;
                    foreach (object o in (IEnumerable)js.DeserializeObject(json))
                    {
                        Dictionary<string, object> d = o as Dictionary<string, object>;
                        if (d == null) continue;
                        Raid rd = new Raid();
                        rd.Name = Convert.ToString(d["n"]); rd.City = Convert.ToString(d["c"]); rd.Area = Convert.ToString(d["a"]);
                        foreach (object m in (IEnumerable)d["m"]) rd.Mobs.Add(Convert.ToString(m));
                        foreach (object e in (IEnumerable)d["e"])
                        {
                            object[] p = e as object[];
                            if (p == null || p.Length < 2) continue;
                            int t = Convert.ToInt32(p[0]);
                            if (t < 0) continue;
                            rd.Events.Add(new KeyValuePair<int, string>(t, Convert.ToString(p[1])));
                        }
                        if (rd.Events.Count > 0) l.Add(rd);
                    }
                }
                catch { }
                // messages that aren't on TibiaWiki's raid pages (world tasks etc.)
                Raid sc = new Raid();
                sc.Name = "Spectral Scum (world task)"; sc.City = "Thais, Carlin, Ab'Dendriel, Liberty Bay"; sc.Area = "around the towns";
                sc.Mobs.Add("Spectral Scum");
                sc.Events.Add(new KeyValuePair<int, string>(0, "Spectral scum is invading the towns! Ask a fortune teller for help!"));
                if (!l.Exists(r => r.Events.Exists(e => e.Value.StartsWith("Spectral scum")))) l.Add(sc);
                all = l;
                return all;
            }
        }

        static string Norm(string s)
        {
            return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]+", " ").Trim();
        }

        // how well a pasted line fits a raid message (1 = same text)
        static double Score(string pasted, string msg)
        {
            string a = Norm(pasted), b = Norm(msg);
            if (a.Length == 0 || b.Length == 0) return 0;
            if (a.Contains(b) || b.Contains(a) && a.Length >= 15) return 1;
            HashSet<string> wa = new HashSet<string>(a.Split(' ')), wb = new HashSet<string>(b.Split(' '));
            int same = 0;
            foreach (string w in wb) if (wa.Contains(w)) same++;
            return (double)same / Math.Max(wa.Count, wb.Count);
        }

        static readonly Regex Stamp = new Regex("^\\W*(\\d{1,2}):(\\d{2})(?::(\\d{2}))?\\W*\\s*(.*)$");

        // the newest raid message in what was pasted (with its time; no time = now)
        public static RaidHit Find(string pasted, DateTime now)
        {
            RaidHit best = null;
            foreach (string line0 in (pasted ?? "").Replace("\r", "").Split('\n'))
            {
                string line = line0.Trim();
                if (line.Length < 8) continue;
                DateTime at = now;
                Match m = Stamp.Match(line);
                if (m.Success)
                {
                    int h = int.Parse(m.Groups[1].Value), mi = int.Parse(m.Groups[2].Value), s = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
                    if (h < 24 && mi < 60 && s < 60)
                    {
                        at = now.Date.AddHours(h).AddMinutes(mi).AddSeconds(s);
                        if (at > now.AddMinutes(5)) at = at.AddDays(-1);   // from before midnight
                        line = m.Groups[4].Value.Trim();
                    }
                }
                double bs = 0; Raid br = null; int bi = -1;
                foreach (Raid r in All)
                    for (int i = 0; i < r.Events.Count; i++)
                    {
                        if (r.Events[i].Value.Length == 0) continue;
                        double sc = Score(line, r.Events[i].Value);
                        if (sc > bs + 0.0001) { bs = sc; br = r; bi = i; }
                    }
                if (br == null || bs < 0.6) continue;
                if (best == null || at >= best.At) { best = new RaidHit(); best.Raid = br; best.Index = bi; best.At = at; }
            }
            return best;
        }
    }

    // ======================================================================
    // "15m", "1 h 30 min", "90s", "1:30" (h:mm), "1:30:00", "20" (minutes)
    // ======================================================================
    static class Durations
    {
        public static TimeSpan? Parse(string s)
        {
            s = (s ?? "").Trim().ToLowerInvariant().Replace(",", ".");
            if (s.Length == 0) return null;
            Match c = Regex.Match(s, "^(\\d{1,3}):(\\d{1,2})(?::(\\d{1,2}))?$");
            if (c.Success)
            {
                int a = int.Parse(c.Groups[1].Value), b = int.Parse(c.Groups[2].Value);
                return c.Groups[3].Success ? new TimeSpan(a, b, int.Parse(c.Groups[3].Value)) : new TimeSpan(a, b, 0);
            }
            double n;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) return n > 0 ? TimeSpan.FromMinutes(n) : (TimeSpan?)null;
            TimeSpan sum = TimeSpan.Zero;
            bool any = false;
            string rest = s;
            foreach (Match m in Regex.Matches(s, "(\\d+(?:\\.\\d+)?)\\s*(hours|hour|hrs|hr|h|stunden|stunde|std|minutes|minute|mins|min|m|seconds|second|secs|sec|s|sekunden|sek)\\b"))
            {
                double v = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                string u = m.Groups[2].Value;
                if (u.StartsWith("h") || u.StartsWith("st")) sum += TimeSpan.FromHours(v);
                else if (u.StartsWith("m")) sum += TimeSpan.FromMinutes(v);
                else sum += TimeSpan.FromSeconds(v);
                any = true;
                rest = rest.Replace(m.Value, "");
            }
            if (!any || Regex.IsMatch(rest, "[a-z0-9]")) return null;   // something we didn't understand
            return sum > TimeSpan.Zero ? sum : (TimeSpan?)null;
        }

        public static string Text(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            int s = (int)Math.Round(t.TotalSeconds);
            if (s >= 3600) return (s / 3600) + " h" + (s / 60 % 60 > 0 ? " " + (s / 60 % 60) + " min" : "");
            if (s >= 60) return (s / 60) + " min" + (s % 60 > 0 ? " " + (s % 60) + " s" : "");
            return s + " s";
        }

        public static string Clock(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            int s = (int)Math.Floor(t.TotalSeconds);
            return s >= 3600 ? (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00") : (s / 60) + ":" + (s % 60).ToString("00");
        }
    }

}
