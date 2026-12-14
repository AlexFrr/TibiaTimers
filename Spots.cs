using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Which creatures live in a booked spawn - the same hunting place list and matching Tibia Bestiary uses
// (Bestiary's data\huntplaces.json if it's there, else the copy built into TibiaTimers).
static class HuntPlaces
{
    class Place { public string Title = ""; public List<string> Monsters = new List<string>(); }

    static List<Place> all;
    static string loadedFrom = null;
    static Dictionary<string, string> overrides = new Dictionary<string, string>();   // Bestiary's own "this booking is that place" choices
    static DateTime overridesAt = DateTime.MinValue;
    static readonly HashSet<string> Stop = new HashSet<string>(new string[] { "seal", "the", "and", "depot", "north", "south", "east", "west", "room", "cave", "inq", "feru", "spawn", "hunt" });
    static readonly object gate = new object();

    static void Load(string bestiaryData)
    {
        string file = bestiaryData != null ? Path.Combine(bestiaryData, "huntplaces.json") : null;
        string key = file != null && File.Exists(file) ? file : "builtin";
        if (all != null && loadedFrom == key) return;
        string json = null;
        try
        {
            if (key != "builtin") json = File.ReadAllText(file, Encoding.UTF8);
            else
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("huntplaces.json"))
                    if (st != null) using (StreamReader r = new StreamReader(st, Encoding.UTF8)) json = r.ReadToEnd();
        }
        catch { json = null; }
        List<Place> l = new List<Place>();
        if (json != null)
        {
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                foreach (object o in (IEnumerable)js.DeserializeObject(json))
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    if (d == null || !d.ContainsKey("t")) continue;
                    Place p = new Place();
                    p.Title = Convert.ToString(d["t"]);
                    object m;
                    if (d.TryGetValue("m", out m) && m is IEnumerable && !(m is string))
                        foreach (object x in (IEnumerable)m) p.Monsters.Add(Convert.ToString(x));
                    if (p.Monsters.Count > 0) l.Add(p);
                }
            }
            catch { }
        }
        all = l;
        loadedFrom = key;
    }

    // Bestiary's hunts.json: settings > bookingPlaces { "booking name": "Place title" } (read again when it changes)
    static void LoadOverrides(string huntsFile)
    {
        try
        {
            if (huntsFile == null || !File.Exists(huntsFile)) return;
            DateTime t = File.GetLastWriteTimeUtc(huntsFile);
            if (t == overridesAt) return;
            overridesAt = t;
            string txt;
            using (FileStream fs = new FileStream(huntsFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader r = new StreamReader(fs, Encoding.UTF8)) txt = r.ReadToEnd();
            Dictionary<string, string> o = new Dictionary<string, string>();
            int i = txt.IndexOf("\"bookingPlaces\"", StringComparison.Ordinal);
            if (i >= 0)
            {
                int a = txt.IndexOf('{', i), b = a < 0 ? -1 : txt.IndexOf('}', a);
                if (a >= 0 && b > a)
                    foreach (Match m in Regex.Matches(txt.Substring(a, b - a + 1), "\"((?:\\\\.|[^\"\\\\])*)\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\""))
                        o[Regex.Unescape(m.Groups[1].Value).ToLowerInvariant().Trim()] = Regex.Unescape(m.Groups[2].Value);
            }
            overrides = o;
        }
        catch { }
    }

    // creature names for a TibiaLoot spawn name ("Norcferatu Fortress -1" -> Dworc Shadowstalker, Gloom Maw, ...); empty if unknown
    public static List<string> Creatures(string spawn, string bestiaryHuntsFile)
    {
        lock (gate)
        {
            string dir = null;
            try { if (bestiaryHuntsFile != null) dir = Path.GetDirectoryName(bestiaryHuntsFile); } catch { }
            Load(dir);
            LoadOverrides(bestiaryHuntsFile);
            Place p = Find(spawn);
            return p == null ? new List<string>() : new List<string>(p.Monsters);
        }
    }

    static Place Find(string spawn)
    {
        string s = (spawn ?? "").ToLowerInvariant().Trim();
        if (s.Length == 0) return null;
        string ov;
        if (overrides.TryGetValue(s, out ov))
            foreach (Place p in all) if (string.Equals(p.Title, ov, StringComparison.OrdinalIgnoreCase)) return p;
        string o4 = Regex.Replace(Regex.Replace(s, "\\s*-\\d+\\s*$", ""), "\\s*-\\d+\\s*(?=\\()", " ").Trim();
        string s3 = Regex.Replace(Regex.Replace(o4, "\\(.*?\\)", ""), "\\s+", " ").Trim();
        foreach (Place p in all)
            if (string.Equals(p.Title, s3, StringComparison.OrdinalIgnoreCase) || string.Equals(p.Title, o4, StringComparison.OrdinalIgnoreCase)) return p;

        List<string> words = new List<string>();
        foreach (string w in Regex.Split(Regex.Replace(o4, "[()]", " "), "[^a-z']+"))
            if (w.Length >= 3 && !Stop.Contains(w)) words.Add(w);
        if (words.Count == 0) return null;
        Place best = null;
        double bestScore = 0;
        bool tie = false;
        foreach (Place p in all)
        {
            string[] tw = Regex.Split(p.Title.ToLowerInvariant(), "[^a-z']+");
            double sc = 0;
            foreach (string w in words)
                foreach (string t in tw)
                {
                    if (t.Length < 3) continue;
                    if (t == w || (w.Length >= 4 && t.StartsWith(w)) || (t.Length >= 4 && w.StartsWith(t))) { sc += 1; break; }
                }
            if (sc == 0) continue;
            sc -= 0.01 * tw.Length;
            if (sc > bestScore + 0.001) { bestScore = sc; best = p; tie = false; }
            else if (Math.Abs(sc - bestScore) <= 0.001) tie = true;
        }
        return tie || bestScore < 0.9 ? null : best;
    }
}
