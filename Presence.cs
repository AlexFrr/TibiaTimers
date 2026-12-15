using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

// Who of the booked players is online: the world's online list from TibiaData (one request a minute while it's needed),
// plus when each name was last seen online (kept in online_seen.json). Same idea and colours as Tibia Bestiary.
static class Presence
{
    static readonly object gate = new object();
    static HashSet<string> online = new HashSet<string>();
    static readonly Dictionary<string, long> seen = new Dictionary<string, long>();          // name -> last seen online (unix ms)
    static readonly Dictionary<string, string[]> info = new Dictionary<string, string[]>();  // name -> { level, vocation }
    static readonly Dictionary<string, DateTime> asked = new Dictionary<string, DateTime>();
    static DateTime readAt = DateTime.MinValue, since = DateTime.MinValue;
    public static string World = "";
    public static string SeenFile = "";
    static bool dirty;

    static string Key(string n) { return (n ?? "").Trim().ToLowerInvariant(); }
    static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

    // TibiaData API v5 (v4 is switched off on 31 Dec 2026; v5 has the same answers). v4 only as a fallback until then.
    static string TibiaData(string path)
    {
        try { return TibiaLoot.GetApi("https://api.tibiadata.com/v5/" + path); }
        catch
        {
            if (DateTime.UtcNow >= new DateTime(2027, 1, 1)) throw;
            return TibiaLoot.GetApi("https://api.tibiadata.com/v4/" + path);
        }
    }

    static JavaScriptSerializer Json()
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = int.MaxValue;
        return js;
    }

    static object Get(object o, string k)
    {
        Dictionary<string, object> d = o as Dictionary<string, object>;
        object v;
        return d != null && d.TryGetValue(k, out v) ? v : null;
    }

    // last-seen times: ours, plus Tibia Bestiary's if it has some
    public static void Load(string bestiaryFile)
    {
        foreach (string f in new string[] { SeenFile, bestiaryFile })
        {
            try
            {
                if (string.IsNullOrEmpty(f) || !File.Exists(f)) continue;
                Dictionary<string, object> m = Json().DeserializeObject(File.ReadAllText(f)) as Dictionary<string, object>;
                if (m == null) continue;
                long now = Now();
                lock (gate)
                    foreach (KeyValuePair<string, object> kv in m)
                    {
                        long t;
                        try { t = Convert.ToInt64(kv.Value); } catch { continue; }
                        if (t <= 0 || now - t > 60L * 86400000L) continue;
                        long have;
                        if (!seen.TryGetValue(kv.Key, out have) || have < t) seen[kv.Key] = t;
                    }
            }
            catch { }
        }
    }

    public static void Save()
    {
        if (!dirty || string.IsNullOrEmpty(SeenFile)) return;
        try
        {
            Dictionary<string, long> copy;
            lock (gate) copy = new Dictionary<string, long>(seen);
            Directory.CreateDirectory(Path.GetDirectoryName(SeenFile));
            File.WriteAllText(SeenFile, Json().Serialize(copy));
            dirty = false;
        }
        catch { }
    }

    // the world's online list (call from a background thread)
    public static void Poll(string world)
    {
        string body = TibiaData("world/" + Uri.EscapeDataString(world));
        object players = Get(Get(Json().DeserializeObject(body), "world"), "online_players");
        System.Collections.IEnumerable list = players as System.Collections.IEnumerable;
        HashSet<string> now = new HashSet<string>();
        long t = Now();
        if (list != null)
            lock (gate)
                foreach (object p in list)
                {
                    string n = Key(Convert.ToString(Get(p, "name")));
                    if (n.Length == 0) continue;
                    now.Add(n);
                    seen[n] = t;
                    info[n] = new string[] { Convert.ToString(Get(p, "level")), Convert.ToString(Get(p, "vocation")) };
                }
        if (now.Count == 0) return; // server save / bad answer: keep the last list
        lock (gate)
        {
            if (world != World || (DateTime.UtcNow - readAt).TotalMinutes > 15) since = DateTime.UtcNow;
            online = now;
            World = world;
            readAt = DateTime.UtcNow;
            dirty = true;
        }
    }

    // the names this character had before (Tibia name changes); null if it couldn't be asked. Background thread only.
    public static List<string> FormerNames(string name)
    {
        try
        {
            string body = TibiaData("character/" + Uri.EscapeDataString(name.Trim()));
            object c = Get(Get(Json().DeserializeObject(body), "character"), "character");
            if (c == null) return null;
            List<string> l = new List<string>();
            object f = Get(c, "former_names");
            if (f is System.Collections.IEnumerable && !(f is string))
                foreach (object x in (System.Collections.IEnumerable)f)
                {
                    string n = Convert.ToString(x).Trim();
                    if (n.Length > 0 && !string.Equals(n, name.Trim(), StringComparison.OrdinalIgnoreCase)) l.Add(n);
                }
            return l;
        }
        catch { return null; }
    }

    // a character's vocation, level and world (call from a background thread; cached for 6 hours)
    public static string[] Lookup(string name)
    {
        string k = Key(name);
        lock (gate)
        {
            DateTime a;
            if (asked.TryGetValue(k, out a) && (DateTime.UtcNow - a).TotalHours < 6)
            {
                string[] have;
                return info.TryGetValue(k, out have) ? have : null;
            }
            asked[k] = DateTime.UtcNow;
        }
        try
        {
            string body = TibiaData("character/" + Uri.EscapeDataString(name.Trim()));
            object c = Get(Get(Json().DeserializeObject(body), "character"), "character");
            if (c == null) throw new Exception("no character");
            string[] r = new string[] { Convert.ToString(Get(c, "level")), Convert.ToString(Get(c, "vocation")), Convert.ToString(Get(c, "world")) };
            lock (gate) { string[] old; if (!info.TryGetValue(k, out old) || old.Length < 3) info[k] = r; }
            return r;
        }
        catch
        {
            lock (gate) asked[k] = DateTime.UtcNow.AddHours(-6).AddMinutes(10); // failed: try again in 10 minutes, not 6 hours
            return null;
        }
    }

    public static bool Known(string name) { lock (gate) return info.ContainsKey(Key(name)); }

    // true = online, false = offline, null = not known (no fresh list)
    public static bool? IsOnline(string name)
    {
        lock (gate)
        {
            if ((DateTime.UtcNow - readAt).TotalMinutes > 6 || string.IsNullOrEmpty(name)) return null;
            return online.Contains(Key(name));
        }
    }

    public static string[] Info(string name)
    {
        string[] r;
        lock (gate) return info.TryGetValue(Key(name), out r) ? r : null;
    }

    // "EK", "RP", "MS", "ED", "EM" (or K/P/S/D/M without promotion)
    public static string VocShort(string voc)
    {
        if (string.IsNullOrEmpty(voc)) return "";
        string v = voc.ToLowerInvariant();
        string b = v.Contains("knight") ? "K" : v.Contains("paladin") ? "P" : v.Contains("sorcerer") ? "S" : v.Contains("druid") ? "D" : v.Contains("monk") ? "M" : "";
        if (b.Length == 0) return "";
        bool promoted = v.StartsWith("elite") || v.StartsWith("royal") || v.StartsWith("master") || v.StartsWith("elder") || v.StartsWith("exalted");
        if (!promoted) return b;
        return b == "K" ? "EK" : b == "P" ? "RP" : b == "S" ? "MS" : b == "D" ? "ED" : "EM";
    }

    // Tibia Bestiary's vocation colours
    public static System.Drawing.Color VocColor(string shortVoc)
    {
        string k = string.IsNullOrEmpty(shortVoc) ? "" : shortVoc.Substring(shortVoc.Length - 1);
        switch (k)
        {
            case "K": return System.Drawing.Color.FromArgb(0xc9, 0xa2, 0x7e);
            case "P": return System.Drawing.Color.FromArgb(0xe6, 0xd4, 0x5c);
            case "S": return System.Drawing.Color.FromArgb(0xb4, 0x8e, 0xf5);
            case "D": return System.Drawing.Color.FromArgb(0x5a, 0xaa, 0xf2);
            case "M": return System.Drawing.Color.FromArgb(0xf0, 0x8c, 0xc8);
            default: return System.Drawing.Color.FromArgb(150, 150, 160);
        }
    }

    // green online, red offline, light grey unknown (Tibia Bestiary's colours)
    public static System.Drawing.Color StatusColor(string name)
    {
        bool? on = IsOnline(name);
        return on == null ? System.Drawing.Color.FromArgb(0xe6, 0xe8, 0xeb) : on.Value ? System.Drawing.Color.FromArgb(0x7f, 0xd1, 0x8b) : System.Drawing.Color.FromArgb(0xec, 0x7a, 0x63);
    }

    static string Ago(long ms)
    {
        long m = Math.Max(0, ms / 60000);
        if (m < 1) return "just now";
        if (m < 60) return m + " min ago";
        long h = m / 60;
        if (h < 48) return h + " h " + (m % 60 > 0 && h < 10 ? m % 60 + " min " : "") + "ago";
        return h / 24 + " days ago";
    }

    // short: "online" / "last online 17:20" (another day: "last online 13.12. 17:20") / "" when not known
    public static string ShortNote(string name)
    {
        bool? on = IsOnline(name);
        if (on == null) return "";
        if (on.Value) return "online";
        long s;
        bool has;
        lock (gate) has = seen.TryGetValue(Key(name), out s);
        if (has)
        {
            DateTime t = DateTimeOffset.FromUnixTimeMilliseconds(s).LocalDateTime;
            return "last online " + (t.Date == DateTime.Now.Date ? t.ToString("HH:mm") : t.ToString("dd.MM. HH:mm"));
        }
        DateTime sn;
        lock (gate) sn = since;
        if (sn != DateTime.MinValue) return "not online since " + sn.ToLocalTime().ToString("HH:mm");
        return "";
    }

    // "online" / "last online 17:20 (1 h 28 min ago)" / "" when not known
    public static string Note(string name)
    {
        bool? on = IsOnline(name);
        if (on == null) return "";
        if (on.Value) return "online";
        long now = Now();
        long s;
        bool has;
        lock (gate) has = seen.TryGetValue(Key(name), out s);
        if (has)
            return "last online " + (now - s < 86400000L ? DateTimeOffset.FromUnixTimeMilliseconds(s).LocalDateTime.ToString("HH:mm") + " (" + Ago(now - s) + ")" : Ago(now - s));
        DateTime sn;
        lock (gate) sn = since;
        if (sn != DateTime.MinValue) return "not online since " + sn.ToLocalTime().ToString("HH:mm");
        return "";
    }
}
