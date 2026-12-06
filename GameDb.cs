// Spell / item database (from TibiaWiki), automatic slot finding, icon recognition,
// multi-action marker detection and the cooldown tracker used for multi actions.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace TibiaTimers
{
    class DbEntry
    {
        public string Name, Words, Group, Type;
        public int Cooldown;   // own cooldown (s)
        public int GroupCd;    // group cooldown (s)
        public int Shown;      // what the timer shows (spell: cooldown, item: effect time / cooldown)
        public bool IsSpell;

        public override string ToString() { return Name; }
    }

    static partial class GameDb
    {
        static List<DbEntry> all;

        public static List<DbEntry> All
        {
            get
            {
                if (all != null) return all;
                all = new List<DbEntry>();
                foreach (string row in SpellData)
                {
                    string[] f = row.Split('|');
                    DbEntry e = new DbEntry();
                    e.Name = f[0]; e.Words = f[1];
                    e.Cooldown = int.Parse(f[2]); e.GroupCd = int.Parse(f[3]);
                    e.Group = f[4]; e.Type = f[5];
                    e.IsSpell = true;
                    e.Shown = Math.Max(1, e.Cooldown);
                    all.Add(e);
                    if (e.Type == "Rune")
                    {
                        // the rune item on the action bar
                        DbEntry r = new DbEntry();
                        r.Name = e.Name.EndsWith("Rune") ? e.Name : e.Name + " Rune";
                        r.Words = ""; r.Cooldown = e.Cooldown; r.GroupCd = e.GroupCd; r.Group = e.Group; r.Type = "RuneItem";
                        r.IsSpell = false; r.Shown = Math.Max(1, e.Cooldown);
                        if (r.Name != e.Name) all.Add(r);
                    }
                }
                foreach (string row in ItemData)
                {
                    string[] f = row.Split('|');
                    DbEntry e = new DbEntry();
                    e.Name = f[0]; e.Words = ""; e.Shown = int.Parse(f[1]); e.Cooldown = int.Parse(f[2]);
                    e.Group = ""; e.Type = "Item"; e.IsSpell = false;
                    if (Find(e.Name) == null) all.Add(e);
                    else { DbEntry ex = Find(e.Name); ex.Shown = e.Shown; }
                }
                return all;
            }
        }

        // by name or spell words ("exori gran" -> Fierce Berserk)
        public static DbEntry Find(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            string k = s.Trim();
            List<DbEntry> list = all ?? All;
            foreach (DbEntry e in list) if (string.Equals(e.Name, k, StringComparison.OrdinalIgnoreCase)) return e;
            foreach (DbEntry e in list) if (e.Words.Length > 0 && string.Equals(e.Words, k, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        // names + spell words for the name box
        public static string[] Suggestions()
        {
            List<string> l = new List<string>();
            foreach (DbEntry e in All)
            {
                l.Add(e.Name);
                if (e.Words.Length > 0 && !e.Words.Contains("\"")) l.Add(e.Words);
            }
            return l.ToArray();
        }

        public static bool HasImage(DbEntry e)
        {
            if (File.Exists(Path.Combine(IconStore.Folder, Wiki.WikiFileFor(e.Name)))) return true;
            using (Bitmap b = Wiki.BuiltIn(e.Name)) if (b != null) return true; // built into the exe
            return Wiki.KnownMissing(e.Name);                                  // the wiki has none - don't ask again
        }

        // downloads all missing pictures (background thread). progress(done, total)
        public static int DownloadImages(Action<int, int> progress)
        {
            List<DbEntry> todo = new List<DbEntry>();
            foreach (DbEntry e in All) if (!HasImage(e)) todo.Add(e);
            int ok = 0;
            for (int i = 0; i < todo.Count; i++)
            {
                if (Wiki.SavePicture(todo[i].Name, todo[i].Name)) ok++;
                else Wiki.MarkMissing(todo[i].Name);
                if (progress != null) progress(i + 1, todo.Count);
            }
            templates = null;
            return ok;
        }

        // ---------------- recognition ----------------

        class Template { public string Name; public DbEntry Entry; public Pix Pix; public int[] Px; }
        static List<Template> templates;
        static int templateSize;

        // in-game icons are the TibiaWiki picture without its 3px frame (38x38 -> 32x32)
        static List<Template> Templates(int size)
        {
            if (templates != null && templateSize == size) return templates;
            List<Template> l = new List<Template>();
            foreach (DbEntry e in All)
            {
                Bitmap b = Wiki.CachedImage(e.Name); // built-in picture, or a downloaded one
                if (b == null) continue;
                try
                {
                    Rectangle src = b.Width >= 36 && b.Height >= 36 ? new Rectangle((b.Width - 32) / 2, (b.Height - 32) / 2, 32, 32) : new Rectangle(0, 0, b.Width, b.Height);
                    using (Bitmap t = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(t))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                            g.DrawImage(b, new Rectangle(0, 0, size, size), src, GraphicsUnit.Pixel);
                        }
                        Template tp = new Template();
                        tp.Name = e.Name; tp.Entry = e; tp.Pix = Pix.From(t);
                        // pixels to compare: solid ones that Tibia doesn't draw over
                        List<int> px = new List<int>();
                        for (int y = 0; y < size; y++)
                            for (int x = 0; x < size; x++)
                                if (!Overlay(x, y, size) && tp.Pix.A[y * size + x] > 200) px.Add(y * size + x);
                        if (px.Count < 60) continue;
                        tp.Px = px.ToArray();
                        l.Add(tp);
                    }
                }
                finally { b.Dispose(); }
            }
            templates = l;
            templateSize = size;
            return l;
        }

        // overlays Tibia draws on top of the icon: multi-action marker, hotkey label, item count
        static bool Overlay(int x, int y, int s)
        {
            return (x < s * 7 / 32 && y < s * 13 / 32) || (x >= s * 12 / 32 && y < s * 9 / 32) || (x >= s * 12 / 32 && y >= s * 22 / 32);
        }

        static float Score(Pix img, int ox, int oy, Template t, float limit)
        {
            int s = t.Pix.W;
            int[] px = t.Px;
            double maxSum = (double)limit * 3 * px.Length;
            double sum = 0;
            for (int k = 0; k < px.Length; k++)
            {
                int j = px[k];
                int i = (oy + j / s) * img.W + ox + j % s;
                sum += Math.Abs(img.R[i] - t.Pix.R[j]) + Math.Abs(img.G[i] - t.Pix.G[j]) + Math.Abs(img.B[i] - t.Pix.B[j]);
                if ((k & 31) == 31 && sum > maxSum) return float.MaxValue;
            }
            return (float)(sum / (3.0 * px.Length));
        }

        // what's in this slot? slot = the 34x34 box incl. its 1px border
        public static DbEntry Identify(Pix shot, Rectangle slot)
        {
            int size = Math.Min(slot.Width, slot.Height) - 2;
            if (size < 16) return null;
            DbEntry best = null;
            float bestScore = 14f; // average colour difference; right icon ~2-6, wrong ones 30+
            foreach (Template t in Templates(size))
                for (int dy = 0; dy <= 2; dy++)
                    for (int dx = 0; dx <= 2; dx++)
                    {
                        int ox = slot.X + dx, oy = slot.Y + dy;
                        if (ox < 0 || oy < 0 || ox + size > shot.W || oy + size > shot.H) continue;
                        float sc = Score(shot, ox, oy, t, bestScore);
                        if (sc < bestScore) { bestScore = sc; best = t.Entry; }
                    }
            return best;
        }

        // the orange 3-cell symbol in the top-left corner = multi action
        public static bool IsMultiAction(Pix shot, Rectangle slot)
        {
            int hits = 0;
            for (int y = slot.Y + 1; y < slot.Y + 14 && y < shot.H; y++)
                for (int x = slot.X + 1; x < slot.X + 8 && x < shot.W; x++)
                {
                    int i = y * shot.W + x;
                    if (Math.Abs(shot.R[i] - 233) < 14 && Math.Abs(shot.G[i] - 163) < 14 && Math.Abs(shot.B[i] - 59) < 14) hits++;
                }
            return hits >= 18;
        }

        // every action-bar / container slot: a square with a dark top + left edge
        public static List<Rectangle> FindSlots(Pix shot)
        {
            int W = shot.W, H = shot.H;
            bool[] dark = new bool[W * H];
            for (int i = 0; i < dark.Length; i++) dark[i] = (shot.R[i] + shot.G[i] + shot.B[i]) / 3f <= 22f;
            int[] runH = new int[W * H];
            for (int y = 0; y < H; y++)
                for (int x = W - 1; x >= 0; x--)
                {
                    int i = y * W + x;
                    runH[i] = dark[i] ? (x + 1 < W ? runH[i + 1] : 0) + 1 : 0;
                }
            int[] runV = new int[W * H];
            for (int x = 0; x < W; x++)
                for (int y = H - 1; y >= 0; y--)
                {
                    int i = y * W + x;
                    runV[i] = dark[i] ? (y + 1 < H ? runV[i + W] : 0) + 1 : 0;
                }
            // most common square size
            Dictionary<int, int> sizes = new Dictionary<int, int>();
            for (int y = 1; y < H; y++)
                for (int x = 1; x < W; x++)
                {
                    int i = y * W + x;
                    if (runH[i] < 28 || runV[i] < 28 || dark[i - 1] || dark[i - W]) continue;
                    int s = Math.Min(runH[i], runV[i]);
                    if (s > 90) continue;
                    int c; sizes.TryGetValue(s, out c); sizes[s] = c + 1;
                }
            int size = 0, best = 0;
            foreach (KeyValuePair<int, int> kv in sizes) if (kv.Value > best) { best = kv.Value; size = kv.Key; }
            List<Rectangle> slots = new List<Rectangle>();
            if (size == 0) return slots;
            for (int y = 1; y + size <= H; y++)
                for (int x = 1; x + size <= W; x++)
                {
                    int i = y * W + x;
                    if (dark[i - 1] || dark[i - W]) continue;
                    if (runH[i] >= size && runV[i] >= size && runH[i] <= size + 1 && runV[i] <= size + 1)
                        slots.Add(new Rectangle(x, y, size, size));
                }
            return slots;
        }
    }

    // ---------------- cooldowns for multi actions ----------------
    // A multi action uses the first of its (up to 3) actions that isn't on cooldown.
    // A spell is on cooldown while its own cooldown OR its group cooldown runs.
    class CooldownTracker
    {
        readonly Dictionary<string, DateTime> own = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, DateTime> group = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public static Func<string, int> OwnTime; // your own cooldown time (0 = none)

        public static void Info(string name, int shownSeconds, bool isSpell, out int cd, out string grp, out int grpCd)
        {
            DbEntry e = GameDb.Find(name);
            int own = OwnTime != null ? OwnTime(name) : 0;
            if (e != null)
            {
                cd = Math.Max(1, e.IsSpell && own > 0 ? own : e.Cooldown);
                grp = e.Group; grpCd = e.GroupCd;
                return;
            }
            if (own > 0 && isSpell) { cd = own; grp = ""; grpCd = 0; return; }
            cd = isSpell ? Math.Max(1, shownSeconds) : 1; // unknown item: just the use delay
            grp = ""; grpCd = 0;
        }

        public bool Ready(string name, int shownSeconds, bool isSpell)
        {
            int cd, gcd; string g;
            Info(name, shownSeconds, isSpell, out cd, out g, out gcd);
            DateTime now = DateTime.UtcNow, t;
            if (own.TryGetValue(name, out t) && now < t) return false;
            if (g.Length > 0 && group.TryGetValue(g, out t) && now < t) return false;
            return true;
        }

        public void Use(string name, int shownSeconds, bool isSpell)
        {
            int cd, gcd; string g;
            Info(name, shownSeconds, isSpell, out cd, out g, out gcd);
            DateTime now = DateTime.UtcNow;
            own[name] = now.AddSeconds(cd).AddMilliseconds(-150); // small tolerance for key timing
            if (g.Length > 0 && gcd > 0) group[g] = now.AddSeconds(gcd).AddMilliseconds(-150);
        }

        public void Clear() { own.Clear(); group.Clear(); }
    }
}
