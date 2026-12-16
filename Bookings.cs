using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// One of your booked spawns, read from Tibia Bestiary's data (data\hunts.json, settings > bookings, "mine": true)
class BookingInfo
{
    public string Spawn = "", Who = "", ImageFile = "";
    public DateTime Start, End;   // local time
    public Neighbor Prev, Next;   // who has the spawn right before / after you (optional)
    public string Slug = "";      // TibiaLoot's page name of the spawn
    public string Owner = "";     // set when it's another character's booking (one you always want to see)
    public List<string> Creatures = new List<string>();   // who lives there (for the pictures)
    public long Exp = -1, ExpH = -1;   // your experience there from TibiaLoot (-1 = not known)
    public string ExpDays = "";        // "30 days"
    public string Key { get { return Spawn + "|" + Start.Ticks; } }
}

class Neighbor
{
    public string Who = "";
    public DateTime Start, End;
}

static class BestiaryBookings
{
    // Tibia Bestiary keeps its data next to the program: ...\Tibia Bestiary\data\hunts.json
    public static string FindFile()
    {
        List<string> tries = new List<string>();
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        tries.Add(Path.Combine(local, "Programs", "Tibia Bestiary", "data", "hunts.json"));
        tries.Add(Path.Combine(local, "Programs", "TibiaBestiary", "data", "hunts.json"));
        tries.Add(Path.Combine(desk, "TibiaBestiary", "data", "hunts.json"));
        tries.Add(Path.Combine(desk, "Tibia Bestiary", "data", "hunts.json"));
        try
        {
            string progs = Path.Combine(local, "Programs");
            if (Directory.Exists(progs))
                foreach (string d in Directory.GetDirectories(progs))
                    tries.Add(Path.Combine(d, "data", "hunts.json"));
        }
        catch { }
        string best = null;
        DateTime bestTime = DateTime.MinValue;
        foreach (string f in tries)
        {
            try
            {
                if (!File.Exists(f)) continue;
                DateTime t = File.GetLastWriteTimeUtc(f);
                if (t > bestTime) { best = f; bestTime = t; }
            }
            catch { }
        }
        return best;
    }

    static long Num(object o)
    {
        try { return o == null ? 0 : Convert.ToInt64(o); } catch { return 0; }
    }

    // every booking Tibia Bestiary keeps (anyone's, last 2 days + upcoming) - used to know who had a spawn before you
    public static List<BookingInfo> ReadAll(string file) { return Read(file, true); }

    // your bookings that haven't ended yet, soonest first
    public static List<BookingInfo> Read(string file) { return Read(file, false); }

    static List<BookingInfo> Read(string file, bool everyone)
    {
        List<BookingInfo> list = new List<BookingInfo>();
        string json;
        using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (StreamReader sr = new StreamReader(fs, System.Text.Encoding.UTF8))
            json = sr.ReadToEnd();
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = int.MaxValue;
        js.RecursionLimit = 512;
        Dictionary<string, object> root = js.DeserializeObject(json) as Dictionary<string, object>;
        if (root == null) return list;
        object so;
        if (!root.TryGetValue("settings", out so)) return list;
        Dictionary<string, object> settings = so as Dictionary<string, object>;
        object bo;
        if (settings == null || !settings.TryGetValue("bookings", out bo)) return list;
        System.Collections.IEnumerable arr = bo as System.Collections.IEnumerable;
        if (arr == null) return list;
        string spots = Path.Combine(Path.GetDirectoryName(file), "cache", "spots");
        DateTime now = DateTime.Now;
        foreach (object item in arr)
        {
            Dictionary<string, object> m = item as Dictionary<string, object>;
            if (m == null) continue;
            object v;
            bool mine = m.TryGetValue("mine", out v) && v is bool && (bool)v;
            if (!mine && !everyone) continue;
            BookingInfo b = new BookingInfo();
            b.Spawn = m.TryGetValue("spawn", out v) && v != null ? v.ToString() : "?";
            b.Who = m.TryGetValue("who", out v) && v != null ? v.ToString() : "";
            long s = m.TryGetValue("start", out v) ? Num(v) : 0, e = m.TryGetValue("end", out v) ? Num(v) : 0;
            if (s <= 0 || e <= s) continue;
            b.Start = DateTimeOffset.FromUnixTimeMilliseconds(s).LocalDateTime;
            b.End = DateTimeOffset.FromUnixTimeMilliseconds(e).LocalDateTime;
            if (b.End <= now && !everyone) continue;
            string img = m.TryGetValue("img", out v) && v != null ? v.ToString() : "";
            Match id = Regex.Match(img, "/spot-images/(\\d+)");
            if (id.Success) b.ImageFile = Path.Combine(spots, id.Groups[1].Value + ".png");
            list.Add(b);
        }
        list.Sort((a, c) => a.Start.CompareTo(c.Start));
        return list;
    }
}

// The cards on top of Tibia - like the Bestiary's pinned spawn when it's closed: picture, name, your time
class BookingsWindow : Form
{
    public static bool HoldTop;   // one of our own windows is in front: don't push above it

    public List<BookingInfo> Items = new List<BookingInfo>();
    public Action<Point> Dropped;
    readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>();
    bool clickThrough = true, dragging;
    Point grab;
    int appliedAlpha = -1;
    public int Version;   // changes whenever the cards look different
    public bool ShowPrev, ShowNext, Countdown, ShowPic, ShowExp;
    public Func<string, Bitmap> CreaturePic;   // creature name -> its picture (or null)
    public readonly Dictionary<string, DateTime> FlashUntil = new Dictionary<string, DateTime>(); // booking key -> blink until

    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

    // size: Alt + drag makes everything bigger / smaller; all heights come from the real text height (any Windows scaling)
    public float Scale = 1f;
    float fontScale = -1f;
    Font TitleFont, LineFont, SmallFont, SmallBold;
    int titleH, lineH, smallH, pad, picSize, textX;
    int CardH { get { Fonts(); return pad + titleH + 2 + lineH + pad; } }      // name + time
    int PicCol { get { return 0; } }
    int PicGap { get { return Math.Max(3, (int)Math.Round(4 * Scale)); } }
    int TextX { get { Fonts(); return textX + (ShowPic ? picSize + PicGap + 2 : 0); } }   // pictures (optional) in a column on the left
    int LineH { get { Fonts(); return smallH + 2; } }
    int Gap { get { return Math.Max(3, (int)Math.Round(6 * Scale)); } }

    void Fonts()
    {
        if (fontScale == Scale && TitleFont != null) return;
        fontScale = Scale;
        foreach (Font old in new Font[] { TitleFont, LineFont, SmallFont, SmallBold }) if (old != null) old.Dispose();
        TitleFont = new Font("Segoe UI", 11f * Scale, FontStyle.Bold);
        LineFont = new Font("Segoe UI", 9f * Scale);
        SmallFont = new Font("Segoe UI", 8.5f * Scale);
        SmallBold = new Font("Segoe UI", 8.5f * Scale, FontStyle.Bold);
        TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        titleH = TextRenderer.MeasureText("Ag", TitleFont, new Size(999, 999), nf).Height;
        lineH = TextRenderer.MeasureText("Ag", LineFont, new Size(999, 999), nf).Height;
        smallH = TextRenderer.MeasureText("Ag", SmallFont, new Size(999, 999), nf).Height;
        pad = Math.Max(4, (int)Math.Round(7 * Scale));
        picSize = Math.Max(20, (int)Math.Round((titleH + 2 + lineH) * 0.62));   // creature pictures, as many under each other as the card is tall
        textX = pad + 3;
    }

    public Action<float> Resized;  // new size when you let go
    bool resizing;
    float startScale;
    int startY;

    int Lines(BookingInfo b, Neighbor n) { return n == null ? 0 : 1 + (Info(b, n).Count > 0 ? 1 : 0); }
    List<Seg> Info(BookingInfo b, Neighbor n) { return InfoLine(n, LastOnlineDue(b, n)); }
    int Extra(BookingInfo b) { return Lines(b, PrevOf(b)) + Lines(b, NextOf(b)) + (ExpLine(b).Length > 0 ? 1 : 0) + (FreeLine(b).Length > 0 ? 1 : 0); }

    // nobody right after you: "Free after you until 08:15" (or "until Tue 08:15")
    string FreeLine(BookingInfo b)
    {
        if (!ShowFreeAfter || !ShowNext || b.Next == null || NextGapMin <= 0) return "";
        if ((b.Next.Start - b.End).TotalMinutes <= NextGapMin) return "";
        if (NextMin > 0 && (b.End - DateTime.Now).TotalMinutes > NextMin) return "";
        string when = b.Next.Start.ToString("HH:mm");
        if (b.Next.Start.Date != b.End.Date) when = b.Next.Start.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture) + " " + when;
        return "Free after you until " + when;
    }

    // when "before" / "after" are shown (0 minutes = any time)
    public bool PrevOfflineOnly = true, NextOnlineOnly = false;
    public int PrevMin = 60, NextMin = 30, PrevLastMin = 30, NextLastMin = 30;
    public int PrevGapMin = 60, NextGapMin = 60;   // only count them as before / after you when this close (0 = any gap)
    public bool ShowFreeAfter = true;              // "Free after you until 08:15" when nobody comes right after you

    Neighbor PrevOf(BookingInfo b)
    {
        Neighbor n = ShowPrev ? b.Prev : null;
        if (n == null) return null;
        if (PrevMin > 0 && (b.Start - DateTime.Now).TotalMinutes > PrevMin) return null;   // your hunt is still far away
        if (PrevGapMin > 0 && (b.Start - n.End).TotalMinutes > PrevGapMin) return null;     // nobody right before you
        if (PrevOfflineOnly && Presence.IsOnline(MainName(n)) == true) return null;
        return n;
    }

    Neighbor NextOf(BookingInfo b)
    {
        Neighbor n = ShowNext ? b.Next : null;
        if (n == null) return null;
        if (NextMin > 0 && (b.End - DateTime.Now).TotalMinutes > NextMin) return null;     // your hunt isn't about to finish yet
        if (NextGapMin > 0 && (n.Start - b.End).TotalMinutes > NextGapMin) return null;     // the spawn is free after you for a while
        if (NextOnlineOnly && Presence.IsOnline(MainName(n)) != true) return null;
        return n;
    }

    static string MainName(Neighbor n) { return n.Who.Split('/')[0].Trim(); }

    // "last online ..." only shortly before it matters (before: your start, after: your end)
    bool LastOnlineDue(BookingInfo b, Neighbor n)
    {
        bool prev = n == b.Prev;
        int min = prev ? PrevLastMin : NextLastMin;
        if (min <= 0) return true;
        DateTime at = prev ? b.Start : b.End;
        return (at - DateTime.Now).TotalMinutes <= min;
    }

    // "Exp here: 14.0kk  3.1kk/h  (30 days)"
    string ExpLine(BookingInfo b)
    {
        if (!ShowExp || b.Exp < 0) return "";
        if (b.Exp == 0) return "Exp here: none yet (" + b.ExpDays + ")";
        return "Exp here: " + Kk(b.Exp) + "  (" + b.ExpDays + ")";
    }

    public static string Kk(long n)
    {
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        if (n >= 1000000) return (n / 1000000.0).ToString(n >= 100000000 ? "0" : "0.0", ci) + "kk";
        if (n >= 1000) return (n / 1000.0).ToString("0", ci) + "k";
        return n.ToString(ci);
    }
    static string NoteOf(Neighbor n) { return Presence.ShortNote(n.Who.Split('/')[0].Trim()); }
    int Height(BookingInfo b)
    {
        int ex = Extra(b);
        return CardH + ex * LineH + (ex > 0 ? 4 : 0);
    }

    // "Before  Name (712 EK)  16:00 - 18:25  last online ..." pieces: text + colour
    class Seg { public string T; public Color C; public bool Bold; public string Copy; public Seg(string t, Color c, bool bold, string copy) { T = t; C = c; Bold = bold; Copy = copy; } }
    static readonly Color Grey = Color.FromArgb(120, 120, 130);

    // first line: "After: Superego Thora" (name green online / red offline)
    // "After 20:00:" / "Before until 18:25:" - when they start after you / stop before you (day added if it isn't the same day)
    static string Label(BookingInfo b, Neighbor n)
    {
        bool prev = n == b.Prev;
        DateTime t = prev ? n.End : n.Start;
        if (t == DateTime.MinValue) return prev ? "Before" : "After";
        DateTime mine = prev ? b.Start : b.End;
        string when = t.ToString("HH:mm");
        if (t.Date != mine.Date) when = t.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture) + " " + when;
        return prev ? "Before until " + when : "After " + when;
    }

    List<Seg> NeighborLine(string label, Neighbor n)
    {
        List<Seg> l = new List<Seg>();
        l.Add(new Seg(label + ": ", Grey, false, null));
        bool first = true;
        foreach (string raw in n.Who.Split('/'))
        {
            string nm = raw.Trim();
            if (nm.Length == 0) continue;
            if (!first) l.Add(new Seg(" / ", Grey, false, null));
            l.Add(new Seg(nm, Presence.StatusColor(nm), true, nm));
            first = false;
        }
        return l;
    }

    // second line: online -> "650 Elite Knight"; offline -> "650 EK  last online 16:57"
    List<Seg> InfoLine(Neighbor n, bool withLastOnline)
    {
        List<Seg> l = new List<Seg>();
        string[] names = n.Who.Split('/');
        bool solo = names.Length == 1;
        bool first = true;
        foreach (string raw in names)
        {
            string nm = raw.Trim();
            if (nm.Length == 0) continue;
            string[] inf = Presence.Info(nm);
            if (inf == null) continue;
            string lv = inf[0] == "0" ? "" : inf[0];
            string vs = Presence.VocShort(inf[1]);
            bool? on = Presence.IsOnline(nm);
            string voc = solo && on == true && !string.IsNullOrEmpty(inf[1]) ? inf[1] : vs;
            string tag = (lv + (voc.Length > 0 ? " " + voc : "")).Trim();
            if (tag.Length == 0) continue;
            if (!first) l.Add(new Seg(" / ", Grey, false, null));
            l.Add(new Seg(tag, Presence.VocColor(vs), false, null));
            first = false;
        }
        string main = names[0].Trim();
        if (withLastOnline && Presence.IsOnline(main) != true)
        {
            string note = Presence.ShortNote(main);
            if (note.Length > 0) l.Add(new Seg((l.Count > 0 ? "  " : "") + note, Grey, false, null));
        }
        return l;
    }

    Font SegFont(Seg sg) { return sg.Bold ? SmallBold : SmallFont; }

    int SegWidth(Graphics g, List<Seg> l)
    {
        int w = 0;
        foreach (Seg sg in l) w += TextRenderer.MeasureText(g, sg.T, SegFont(sg), new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        return w;
    }

    // draws the pieces from x, cut with "..." at 'right'; names are remembered for Ctrl + right click
    void DrawSegs(Graphics g, List<Seg> l, int x, int y, int h, int right)
    {
        TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        foreach (Seg sg in l)
        {
            Font f = SegFont(sg);
            Size sz = TextRenderer.MeasureText(g, sg.T, f, new Size(9999, 99), nf);
            int ww = Math.Min(sz.Width, Math.Max(0, right - x));
            if (sg.Copy != null) hits.Add(new KeyValuePair<Rectangle, string>(new Rectangle(x, y, ww, h), sg.Copy));
            if (x + sz.Width > right) { TextRenderer.DrawText(g, sg.T, f, new Rectangle(x, y, Math.Max(0, right - x), h), sg.C, nf | TextFormatFlags.EndEllipsis); break; }
            TextRenderer.DrawText(g, sg.T, f, new Point(x, y), sg.C, nf);
            x += sz.Width;
        }
    }

    readonly List<KeyValuePair<Rectangle, string>> hits = new List<KeyValuePair<Rectangle, string>>();   // what Ctrl + right click copies

    public BookingsWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        Text = "TibiaTimers bookings";
        Size = new Size(280, 58);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_LAYERED;
            if (clickThrough) cp.ExStyle |= WS_EX_TRANSPARENT;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        appliedAlpha = -1;
        ApplyOpacity(100);
    }

    public void ApplyOpacity(int pct)
    {
        if (!IsHandleCreated) return;
        byte a = (byte)Math.Round(Math.Max(10, Math.Min(100, pct)) * 2.55);
        if (a == appliedAlpha) return;
        int ex = GetWindowLong(Handle, GWL_EXSTYLE);
        if ((ex & WS_EX_LAYERED) == 0) SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED);
        SetLayeredWindowAttributes(Handle, 0, a, 0x2);
        appliedAlpha = a;
    }

    public bool Busy { get { return dragging; } }

    public void SetClickThrough(bool on)
    {
        if (on == clickThrough) return;
        clickThrough = on;
        Cursor = on ? Cursors.Default : Cursors.SizeAll;
        if (!IsHandleCreated) return;
        int ex = GetWindowLong(Handle, GWL_EXSTYLE);
        SetWindowLong(Handle, GWL_EXSTYLE, (on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT)) | WS_EX_LAYERED);
    }

    Bitmap Pic(string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        Bitmap b;
        if (pics.TryGetValue(file, out b)) return b;
        b = null;
        try
        {
            if (File.Exists(file))
                using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image im = Image.FromStream(fs))
                    b = new Bitmap(im);
        }
        catch { b = null; }
        pics[file] = b;
        return b;
    }

    static string Hm(DateTime t) { return t.ToString("HH:mm"); }

    static string Left(TimeSpan s)
    {
        if (s.TotalMinutes < 1) return "<1 min";
        if (s.TotalHours < 1) return (int)s.TotalMinutes + " min";
        return (int)s.TotalHours + ":" + s.Minutes.ToString("00") + " h";
    }

    // "17:25 - 18:59" (+ day if not today) and a short status
    public static bool CountdownOn;

    public static void Lines(BookingInfo b, DateTime now, out string when, out string status, out bool active)
    {
        string day = "";
        if (b.Start.Date == now.Date.AddDays(1)) day = "Tomorrow ";
        else if (b.Start.Date != now.Date) day = b.Start.ToString("ddd dd.MM. ", System.Globalization.CultureInfo.InvariantCulture);
        when = day + Hm(b.Start) + " \u2013 " + Hm(b.End);
        if (!string.IsNullOrEmpty(b.Owner)) when = b.Owner + "  \u00B7  " + when;
        active = now >= b.Start && now < b.End;
        if (CountdownOn)
        {
            TimeSpan d = active ? b.End - now : b.Start - now;
            if (d < TimeSpan.Zero) d = TimeSpan.Zero;
            string c = (int)d.TotalHours + ":" + d.Minutes.ToString("00") + ":" + d.Seconds.ToString("00");
            status = active ? c + " left" : (now >= b.End ? "over" : "starts in " + c);
        }
        else if (now >= b.End) status = "over";
        else if (active) status = Left(b.End - now) + " left";
        else status = "in " + Left(b.Start - now);
    }

    public string Signature(DateTime now)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (BookingInfo b in Items)
        {
            string w, s; bool a;
            Lines(b, now, out w, out s, out a);
            sb.Append(b.Spawn).Append('|').Append(w).Append('|').Append(s).Append('|').Append(ExpLine(b)).Append('|').Append(FreeLine(b)).Append(ShowPic ? "P" + PicCount(b) : "");
            foreach (Neighbor nb in new Neighbor[] { PrevOf(b), NextOf(b) })
            {
                if (nb == null) continue;
                foreach (Seg sg in NeighborLine(Label(b, nb), nb)) sb.Append(sg.T).Append(sg.C.ToArgb());
                sb.Append('/');
                foreach (Seg sg in Info(b, nb)) sb.Append(sg.T).Append(sg.C.ToArgb());
            }
            sb.Append(FlashOn(b, now) ? "F" : "").Append('\n');
        }
        return sb.ToString();
    }

    public Size Needed(DateTime now)
    {
        Fonts();
        int tx = TextX;
        TextFormatFlags mf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int w = (int)(160 * Scale);
        using (Bitmap tmp = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(tmp))
            foreach (BookingInfo b in Items)
            {
                string when, status; bool active;
                Lines(b, now, out when, out status, out active);
                int t = TextRenderer.MeasureText(g, b.Spawn, TitleFont, new Size(9999, 99), mf).Width;
                int l = TextRenderer.MeasureText(g, when + "  " + status, LineFont, new Size(9999, 99), mf).Width + 3;
                w = Math.Max(w, tx + Math.Max(t, l) + pad);
                string xl = ExpLine(b);
                if (xl.Length > 0) w = Math.Max(w, tx + TextRenderer.MeasureText(g, xl, SmallFont, new Size(9999, 99), mf).Width + pad);
                string fl = FreeLine(b);
                if (fl.Length > 0) w = Math.Max(w, tx + TextRenderer.MeasureText(g, fl, SmallFont, new Size(9999, 99), mf).Width + pad);
                foreach (Neighbor nb in new Neighbor[] { PrevOf(b), NextOf(b) })
                {
                    if (nb == null) continue;
                    w = Math.Max(w, tx + SegWidth(g, NeighborLine(Label(b, nb), nb)) + pad + 2);
                    w = Math.Max(w, tx + SegWidth(g, Info(b, nb)) + pad + 2);
                }
            }
        int h = 0;
        foreach (BookingInfo b in Items) h += Height(b) + Gap;
        h = Math.Max(CardH, h - Gap);
        return new Size(Math.Min(w, (int)(900 * Scale)), h);
    }

    string lastSig = "";
    DateTime topAt = DateTime.MinValue;

    bool FlashOn(BookingInfo b, DateTime now)
    {
        DateTime until;
        if (!FlashUntil.TryGetValue(b.Key, out until) || now >= until) return false;
        return ((int)((until - now).TotalMilliseconds / 350)) % 2 == 0;
    }

    public void Place(Point p, bool visible) { Place(sz => p, visible); }

    // at(size): where the top-left goes for the card's current size (so it can grow up / left from a bottom / right corner)
    public void Place(Func<Size, Point> at, bool visible)
    {
        if (dragging) return;
        if (!visible || Items.Count == 0) { if (Visible) Hide(); return; }
        DateTime now = DateTime.Now;
        string sig = Signature(now) + Scale;
        if (sig != lastSig)
        {
            // only when something changed: measure + redraw
            lastSig = sig;
            Size s = Needed(now);
            if (Size != s) Size = s;
            Version++;
            Invalidate();
        }
        bool fresh = !Visible;
        if (fresh) Show();
        Point p = at(Size);
        if (Location != p) Location = p;
        if (fresh || ((DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !HoldTop))
        {
            topAt = DateTime.UtcNow;
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }
    }

    public void PaintTo(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(18, 18, 21));
        DateTime now = DateTime.Now;
        int y = 0, w = ClientSize.Width;
        int tx = TextX;
        hits.Clear();
        foreach (BookingInfo b in Items)
        {
            int ch = Height(b);
            Rectangle card = new Rectangle(0, y, w - 1, ch - 1);
            bool flash = FlashOn(b, now);
            using (SolidBrush bg = new SolidBrush(flash ? Color.FromArgb(120, 30, 25) : Color.FromArgb(30, 30, 35))) g.FillRectangle(bg, card);
            string when, status; bool active;
            Lines(b, now, out when, out status, out active);
            using (Pen p = new Pen(flash ? Color.FromArgb(235, 80, 60) : active ? Color.FromArgb(242, 140, 40) : Color.FromArgb(58, 58, 66), flash ? 2f : 1f)) g.DrawRectangle(p, card);

            // pictures on the left: the spawn's creatures under each other, as many as fit (else the spawn's own picture)
            if (ShowPic) PaintPics(g, b, y, ch);
            hits.Add(new KeyValuePair<Rectangle, string>(new Rectangle(0, y, Math.Max(1, tx), ch), b.Spawn));                  // the pictures
            hits.Add(new KeyValuePair<Rectangle, string>(new Rectangle(tx, y + pad, Math.Max(1, w - tx), titleH), b.Spawn));     // the spawn name

            int cardH = CardH;
            int full = w - pad;
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            int ty = y + pad;
            TextFormatFlags tf = f | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, b.Spawn, TitleFont, new Rectangle(tx, ty, Math.Max(10, full - tx), titleH), Color.White, tf);
            int ww = TextRenderer.MeasureText(g, when, LineFont, new Size(9999, 99), tf).Width;
            int sp = TextRenderer.MeasureText(g, "  ", LineFont, new Size(9999, 99), tf).Width;
            TextRenderer.DrawText(g, when, LineFont, new Rectangle(tx, ty + titleH + 2, Math.Max(10, full - tx), lineH), Color.FromArgb(170, 170, 180), tf);
            TextRenderer.DrawText(g, status, LineFont, new Rectangle(tx + ww + sp, ty + titleH + 2, Math.Max(10, full - tx - ww - sp), lineH),
                active ? Color.FromArgb(242, 160, 70) : Color.FromArgb(120, 190, 140), tf);

            int ly = y + cardH - 2;
            int lh = LineH;
            TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

            // your exp in this spawn (TibiaLoot)
            string xl = ExpLine(b);
            if (xl.Length > 0)
            {
                TextRenderer.DrawText(g, xl, SmallFont, new Rectangle(tx, ly, Math.Max(0, full - tx), lh), Color.FromArgb(150, 175, 215), nf | TextFormatFlags.EndEllipsis);
                ly += lh;
            }

            string free = FreeLine(b);
            if (free.Length > 0)
            {
                TextRenderer.DrawText(g, free, SmallFont, new Rectangle(tx, ly, Math.Max(0, full - tx), lh), Color.FromArgb(127, 209, 139), nf | TextFormatFlags.EndEllipsis);
                ly += lh;
            }

            // before / after you
            foreach (Neighbor nb in new Neighbor[] { PrevOf(b), NextOf(b) })
            {
                if (nb == null) continue;
                DrawSegs(g, NeighborLine(Label(b, nb), nb), tx, ly, lh, full);
                ly += lh;
                List<Seg> info = Info(b, nb);
                if (info.Count > 0) { DrawSegs(g, info, tx, ly, lh, full); ly += lh; }
            }
            y += ch + Gap;
        }
    }

    int PicCount(BookingInfo b)
    {
        int n = 0;
        if (CreaturePic != null) foreach (string c in b.Creatures) if (CreaturePic(c) != null) n++;
        return n * 2 + (Pic(b.ImageFile) != null ? 1 : 0);
    }

    void PaintPics(Graphics g, BookingInfo b, int y, int ch)
    {
        int x = pad + 1;
        int top = y + pad, avail = ch - 2 * pad;
        List<Bitmap> pics = new List<Bitmap>();
        if (CreaturePic != null)
            foreach (string c in b.Creatures)
            {
                Bitmap cp = CreaturePic(c);
                if (cp != null) pics.Add(cp);
            }
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        if (pics.Count == 0)
        {
            Bitmap sp = Pic(b.ImageFile);
            if (sp != null)
            {
                int sz = Math.Min(picSize, avail);
                g.DrawImage(sp, new Rectangle(x, top + (avail - sz) / 2, sz, sz));
            }
        }
        else
        {
            int fit = Math.Max(1, (avail + PicGap) / (picSize + PicGap));
            int n = Math.Min(fit, pics.Count);
            int used = n * picSize + (n - 1) * PicGap;
            int py = top + Math.Max(0, (avail - used) / 2);
            for (int i = 0; i < n; i++)
            {
                Bitmap cp = pics[i];
                // keep the creature's shape, bottom-aligned like in Tibia
                float k = Math.Min((float)picSize / cp.Width, (float)picSize / cp.Height);
                int dw = Math.Max(1, (int)(cp.Width * k)), dh = Math.Max(1, (int)(cp.Height * k));
                g.InterpolationMode = k >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.DrawImage(cp, new Rectangle(x + (picSize - dw) / 2, py + (picSize - dh), dw, dh));
                py += picSize + PicGap;
            }
        }
        g.PixelOffsetMode = PixelOffsetMode.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // the gaps between cards stay see-through-dark; cards drawn on top
        PaintTo(e.Graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!clickThrough && e.Button == MouseButtons.Right && (Control.ModifierKeys & Keys.Control) != 0)
        {
            for (int i = hits.Count - 1; i >= 0; i--)
                if (hits[i].Key.Contains(e.Location))
                {
                    try { Clipboard.SetText(hits[i].Value); } catch { }
                    break;
                }
            return;
        }
        if (clickThrough || e.Button != MouseButtons.Left) return;
        dragging = true;
        resizing = (Control.ModifierKeys & Keys.Alt) != 0;
        grab = e.Location;
        startScale = Scale;
        startY = Cursor.Position.Y;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        Point c = Cursor.Position;
        if (resizing)
        {
            // drag down = bigger, up = smaller
            float ns = Math.Max(0.6f, Math.Min(2.5f, startScale * (1f + (c.Y - startY) / 150f)));
            if (Math.Abs(ns - Scale) > 0.01f)
            {
                Scale = ns;
                Size = Needed(DateTime.Now);
                Version++;
                Invalidate();
            }
            return;
        }
        Location = new Point(c.X - grab.X, c.Y - grab.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging) return;
        dragging = false;
        Capture = false;
        if (resizing) { resizing = false; if (Resized != null) Resized(Scale); return; }
        if (Dropped != null) Dropped(Location);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (Bitmap b in pics.Values) if (b != null) b.Dispose();
        base.Dispose(disposing);
    }
}
