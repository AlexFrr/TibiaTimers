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

    // your bookings that haven't ended yet, soonest first
    public static List<BookingInfo> Read(string file)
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
            if (!mine) continue;
            BookingInfo b = new BookingInfo();
            b.Spawn = m.TryGetValue("spawn", out v) && v != null ? v.ToString() : "?";
            b.Who = m.TryGetValue("who", out v) && v != null ? v.ToString() : "";
            long s = m.TryGetValue("start", out v) ? Num(v) : 0, e = m.TryGetValue("end", out v) ? Num(v) : 0;
            if (s <= 0 || e <= s) continue;
            b.Start = DateTimeOffset.FromUnixTimeMilliseconds(s).LocalDateTime;
            b.End = DateTimeOffset.FromUnixTimeMilliseconds(e).LocalDateTime;
            if (b.End <= now) continue;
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
    public List<BookingInfo> Items = new List<BookingInfo>();
    public Action<Point> Dropped;
    readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>();
    bool clickThrough = true, dragging;
    Point grab;
    int appliedAlpha = -1;
    public int Version;   // changes whenever the cards look different

    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

    public const int CardH = 58, Gap = 6;
    static readonly Font TitleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
    static readonly Font LineFont = new Font("Segoe UI", 9f);

    public BookingsWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        Text = "TibiaTimers bookings";
        Size = new Size(280, CardH);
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
    public static void Lines(BookingInfo b, DateTime now, out string when, out string status, out bool active)
    {
        string day = "";
        if (b.Start.Date == now.Date.AddDays(1)) day = "Tomorrow ";
        else if (b.Start.Date != now.Date) day = b.Start.ToString("ddd dd.MM. ", System.Globalization.CultureInfo.InvariantCulture);
        when = day + Hm(b.Start) + " \u2013 " + Hm(b.End);
        active = now >= b.Start && now < b.End;
        if (active) status = "now \u00B7 " + Left(b.End - now) + " left";
        else status = "in " + Left(b.Start - now);
    }

    public string Signature(DateTime now)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (BookingInfo b in Items)
        {
            string w, s; bool a;
            Lines(b, now, out w, out s, out a);
            sb.Append(b.Spawn).Append('|').Append(w).Append('|').Append(s).Append('\n');
        }
        return sb.ToString();
    }

    public Size Needed(DateTime now)
    {
        int w = 240;
        using (Bitmap tmp = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(tmp))
            foreach (BookingInfo b in Items)
            {
                string when, status; bool active;
                Lines(b, now, out when, out status, out active);
                int t = TextRenderer.MeasureText(g, b.Spawn, TitleFont).Width;
                int l = TextRenderer.MeasureText(g, when + "   " + status, LineFont).Width;
                w = Math.Max(w, 62 + Math.Max(t, l) + 14);
            }
        int n = Math.Max(1, Items.Count);
        return new Size(Math.Min(w, 520), n * CardH + (n - 1) * Gap);
    }

    string lastSig = "";

    public void Place(Point p, bool visible)
    {
        if (dragging) return;
        if (!visible || Items.Count == 0) { if (Visible) Hide(); return; }
        DateTime now = DateTime.Now;
        string sig = Signature(now);
        Size s = Needed(now);
        if (Size != s) Size = s;
        if (sig != lastSig) { lastSig = sig; Version++; Invalidate(); }
        if (!Visible) Show();
        if (Location != p) Location = p;
        SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
    }

    public void PaintTo(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(18, 18, 21));
        DateTime now = DateTime.Now;
        int y = 0, w = ClientSize.Width;
        foreach (BookingInfo b in Items)
        {
            Rectangle card = new Rectangle(0, y, w - 1, CardH - 1);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 30, 35))) g.FillRectangle(bg, card);
            string when, status; bool active;
            Lines(b, now, out when, out status, out active);
            using (Pen p = new Pen(active ? Color.FromArgb(242, 140, 40) : Color.FromArgb(58, 58, 66))) g.DrawRectangle(p, card);

            // picture
            Rectangle pr = new Rectangle(8, y + (CardH - 44) / 2, 44, 44);
            Bitmap pic = Pic(b.ImageFile);
            if (pic != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(pic, pr);
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }

            // name, then your time (and how long until / left)
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, b.Spawn, TitleFont, new Rectangle(60, y + 7, w - 68, 22), Color.White, f);
            int ww = TextRenderer.MeasureText(g, when, LineFont).Width;
            TextRenderer.DrawText(g, when, LineFont, new Rectangle(61, y + 31, w - 68, 18), Color.FromArgb(170, 170, 180), f);
            TextRenderer.DrawText(g, status, LineFont, new Rectangle(61 + ww + 4, y + 31, Math.Max(10, w - 72 - ww), 18),
                active ? Color.FromArgb(242, 160, 70) : Color.FromArgb(120, 190, 140), f);
            y += CardH + Gap;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // the gaps between cards stay see-through-dark; cards drawn on top
        PaintTo(e.Graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (clickThrough || e.Button != MouseButtons.Left) return;
        dragging = true;
        grab = e.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        Point c = Cursor.Position;
        Location = new Point(c.X - grab.X, c.Y - grab.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging) return;
        dragging = false;
        Capture = false;
        if (Dropped != null) Dropped(Location);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (Bitmap b in pics.Values) if (b != null) b.Dispose();
        base.Dispose(disposing);
    }
}
