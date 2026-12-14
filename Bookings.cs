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
    public List<BookingInfo> Items = new List<BookingInfo>();
    public Action<Point> Dropped;
    readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>();
    bool clickThrough = true, dragging;
    Point grab;
    int appliedAlpha = -1;
    public int Version;   // changes whenever the cards look different
    public bool ShowPrev, ShowNext, Countdown;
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
    int CardH { get { Fonts(); return pad + titleH + 2 + lineH + pad; } }      // name + time; the picture sits bottom right
    int PicCol { get { Fonts(); return picSize + Math.Max(4, (int)Math.Round(6 * Scale)); } }  // space kept free for it on the right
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
        picSize = Math.Max(16, titleH + 2);   // small, right after the spawn name
        textX = pad + 3;
    }

    public Action<float> Resized;  // new size when you let go
    bool resizing;
    float startScale;
    int startY;

    int Lines(Neighbor n) { return n == null ? 0 : 1 + (NoteOf(n).Length > 0 ? 1 : 0); }
    int Extra(BookingInfo b) { return (ShowPrev ? Lines(b.Prev) : 0) + (ShowNext ? Lines(b.Next) : 0); }
    static string NoteOf(Neighbor n) { return Presence.ShortNote(n.Who.Split('/')[0].Trim()); }
    int Height(BookingInfo b)
    {
        int ex = Extra(b);
        return CardH + ex * LineH + (ex > 0 ? 4 : 0);
    }

    // "Before  Name (712 EK)  16:00 - 18:25  last online ..." pieces: text + colour
    List<KeyValuePair<string, Color>> NeighborLine(string label, Neighbor n)
    {
        List<KeyValuePair<string, Color>> l = new List<KeyValuePair<string, Color>>();
        l.Add(new KeyValuePair<string, Color>(label + ": ", Color.FromArgb(120, 120, 130)));
        string[] names = n.Who.Split('/');
        for (int i = 0; i < names.Length; i++)
        {
            string nm = names[i].Trim();
            if (nm.Length == 0) continue;
            if (i > 0) l.Add(new KeyValuePair<string, Color>(" / ", Color.FromArgb(120, 120, 130)));
            l.Add(new KeyValuePair<string, Color>(nm, Presence.StatusColor(nm)));
            string[] inf = Presence.Info(nm);
            if (inf != null)
            {
                string vs = Presence.VocShort(inf[1]);
                string lv = inf[0] == "0" ? "" : inf[0];
                string tag = (lv + (vs.Length > 0 ? " " + vs : "")).Trim();
                if (tag.Length > 0) l.Add(new KeyValuePair<string, Color>(" (" + tag + ")", Presence.VocColor(vs)));
            }
        }
        return l;
    }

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
        active = now >= b.Start && now < b.End;
        if (CountdownOn)
        {
            TimeSpan d = active ? b.End - now : b.Start - now;
            if (d < TimeSpan.Zero) d = TimeSpan.Zero;
            string c = (int)d.TotalHours + ":" + d.Minutes.ToString("00") + ":" + d.Seconds.ToString("00");
            status = active ? "now \u00B7 " + c + " left" : (now >= b.End ? "over" : "starts in " + c);
        }
        else if (now >= b.End) status = "over";
        else if (active) status = "now \u00B7 " + Left(b.End - now) + " left";
        else status = "in " + Left(b.Start - now);
    }

    public string Signature(DateTime now)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (BookingInfo b in Items)
        {
            string w, s; bool a;
            Lines(b, now, out w, out s, out a);
            sb.Append(b.Spawn).Append('|').Append(w).Append('|').Append(s);
            if (ShowPrev && b.Prev != null) { foreach (var piece in NeighborLine("Before", b.Prev)) sb.Append(piece.Key).Append(piece.Value.ToArgb()); sb.Append(NoteOf(b.Prev)); }
            if (ShowNext && b.Next != null) { foreach (var piece in NeighborLine("After", b.Next)) sb.Append(piece.Key).Append(piece.Value.ToArgb()); sb.Append(NoteOf(b.Next)); }
            sb.Append(FlashOn(b, now) ? "F" : "").Append('\n');
        }
        return sb.ToString();
    }

    public Size Needed(DateTime now)
    {
        Fonts();
        int w = (int)(160 * Scale);
        using (Bitmap tmp = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(tmp))
            foreach (BookingInfo b in Items)
            {
                string when, status; bool active;
                Lines(b, now, out when, out status, out active);
                int picTop = int.MaxValue;   // picture now sits next to the name
                int t = TextRenderer.MeasureText(g, b.Spawn, TitleFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                int l = TextRenderer.MeasureText(g, when + "  " + status, LineFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + 3;
                int ty0 = pad;
                w = Math.Max(w, textX + t + PicCol + pad);
                w = Math.Max(w, textX + l + pad + (ty0 + titleH + 2 + lineH > picTop ? PicCol : 0));
                int ly0 = CardH - 2;
                foreach (Neighbor nb in new Neighbor[] { ShowPrev ? b.Prev : null, ShowNext ? b.Next : null })
                {
                    if (nb == null) continue;
                    int lw = 0;
                    foreach (var piece in NeighborLine(nb == b.Prev ? "Before" : "After", nb))
                        lw += TextRenderer.MeasureText(g, piece.Key, SmallFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                    w = Math.Max(w, textX + lw + pad + (ly0 + LineH > picTop ? PicCol : 0));
                    ly0 += LineH;
                    string nt = NoteOf(nb);
                    if (nt.Length > 0)
                    {
                        w = Math.Max(w, textX + TextRenderer.MeasureText(g, nt, SmallFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + pad + (ly0 + LineH > picTop ? PicCol : 0));
                        ly0 += LineH;
                    }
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

    public void Place(Point p, bool visible)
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
        if (Location != p) Location = p;
        if (fresh || (DateTime.UtcNow - topAt).TotalMilliseconds > 1000)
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
        foreach (BookingInfo b in Items)
        {
            int ch = Height(b);
            Rectangle card = new Rectangle(0, y, w - 1, ch - 1);
            bool flash = FlashOn(b, now);
            using (SolidBrush bg = new SolidBrush(flash ? Color.FromArgb(120, 30, 25) : Color.FromArgb(30, 30, 35))) g.FillRectangle(bg, card);
            string when, status; bool active;
            Lines(b, now, out when, out status, out active);
            using (Pen p = new Pen(flash ? Color.FromArgb(235, 80, 60) : active ? Color.FromArgb(242, 140, 40) : Color.FromArgb(58, 58, 66), flash ? 2f : 1f)) g.DrawRectangle(p, card);

            // picture
            int cardH = CardH;
            int picTop = int.MaxValue;
            int full = w - pad, beside = full;
            int tyTop = y + pad;
            int nameW = TextRenderer.MeasureText(g, b.Spawn, TitleFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            nameW = Math.Min(nameW, Math.Max(10, full - PicCol - textX));
            Rectangle pr = new Rectangle(textX + nameW + (PicCol - picSize), tyTop + (titleH - picSize) / 2, picSize, picSize);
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
            int ty = y + pad;
            TextFormatFlags tf = f | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, b.Spawn, TitleFont, new Rectangle(textX, ty, Math.Max(10, full - PicCol - textX), titleH), Color.White, tf);
            int ww = TextRenderer.MeasureText(g, when, LineFont, new Size(9999, 99), tf).Width;
            int sp = TextRenderer.MeasureText(g, "  ", LineFont, new Size(9999, 99), tf).Width;
            int right = ty + titleH + 2 + lineH > picTop ? beside : full;
            TextRenderer.DrawText(g, when, LineFont, new Rectangle(textX, ty + titleH + 2, Math.Max(10, right - textX), lineH), Color.FromArgb(170, 170, 180), tf);
            TextRenderer.DrawText(g, status, LineFont, new Rectangle(textX + ww + sp, ty + titleH + 2, Math.Max(10, right - textX - ww - sp), lineH),
                active ? Color.FromArgb(242, 160, 70) : Color.FromArgb(120, 190, 140), tf);

            // before / after you
            int ly = y + cardH - 2;
            foreach (Neighbor nb in new Neighbor[] { ShowPrev ? b.Prev : null, ShowNext ? b.Next : null })
            {
                if (nb == null) continue;
                int lx = textX;
                int lh = LineH;
                right = ly + lh > picTop ? beside : full;
                bool firstName = true;
                foreach (var piece in NeighborLine(nb == b.Prev ? "Before" : "After", nb))
                {
                    bool isName = piece.Value != Color.FromArgb(120, 120, 130) && piece.Value != Color.FromArgb(150, 150, 160) && firstName && !piece.Key.StartsWith(" (");
                    Font pf = isName ? SmallBold : SmallFont;
                    TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                    Size sz = TextRenderer.MeasureText(g, piece.Key, pf, new Size(9999, 99), nf);
                    if (lx + sz.Width > right) { TextRenderer.DrawText(g, piece.Key, pf, new Rectangle(lx, ly, Math.Max(0, right - lx), lh), piece.Value, nf | TextFormatFlags.EndEllipsis); break; }
                    TextRenderer.DrawText(g, piece.Key, pf, new Point(lx, ly), piece.Value, nf);
                    lx += sz.Width;
                }
                ly += lh;
                string note = NoteOf(nb);
                if (note.Length > 0)
                {
                    // "last online 18:20" on its own line, under "After:"
                    int indent = 0;
                    right = ly + lh > picTop ? beside : full;
                    TextRenderer.DrawText(g, note, SmallFont, new Rectangle(textX + indent, ly, Math.Max(0, right - textX - indent), lh), Color.FromArgb(120, 120, 130),
                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                    ly += lh;
                }
            }
            y += ch + Gap;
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
