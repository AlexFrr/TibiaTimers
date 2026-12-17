using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// "Now playing" card on top of Tibia: cover, song, artist, a thin progress bar and the time left.
// Click-through; hold Ctrl and drag to move, Alt and drag to resize (like the booking cards).
class MusicWindow : Form
{
    public static bool HoldTop;   // one of our own windows is in front: don't push above it

    public NowPlaying.Info Song;   // null = nothing to show
    public bool ShowElapsed = true, ShowLeft = true, ShowLength = false, ShowBar = true;
    public string CoverMode = "cover";   // cover / icon (music note) / none
    public float Scale = 1f;
    public int Version;
    public Action<Point> Dropped;
    public Action<float> Resized;

    bool clickThrough = true, dragging, resizing;
    Point grab;
    float startScale;
    int startY;
    int appliedAlpha = -1;
    string lastSig = "";
    DateTime topAt = DateTime.MinValue;
    Bitmap cover;
    string coverKey = "";

    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

    public MusicWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        Text = "TibiaTimers music";
        Size = new Size(260, 64);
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

    // ---- sizes (from the real text height, so any Windows scaling fits) ----
    float fontScale = -1f;
    Font TitleFont, ArtistFont, TimeFont;
    int titleH, artistH, timeH, pad, coverSize, barH;

    void Fonts()
    {
        if (fontScale == Scale && TitleFont != null) return;
        fontScale = Scale;
        foreach (Font old in new Font[] { TitleFont, ArtistFont, TimeFont }) if (old != null) old.Dispose();
        TitleFont = new Font("Segoe UI", 10.5f * Scale, FontStyle.Bold);
        ArtistFont = new Font("Segoe UI", 9f * Scale);
        TimeFont = new Font("Segoe UI", 8.5f * Scale);
        TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        titleH = TextRenderer.MeasureText("Ag", TitleFont, new Size(999, 999), nf).Height;
        artistH = TextRenderer.MeasureText("Ag", ArtistFont, new Size(999, 999), nf).Height;
        timeH = TextRenderer.MeasureText("0:00", TimeFont, new Size(999, 999), nf).Height;
        pad = Math.Max(4, (int)Math.Round(7 * Scale));
        barH = Math.Max(3, (int)Math.Round(4 * Scale));
        coverSize = 2 * titleH + 2 + artistH + 4 + timeH;   // the card is always this tall: room for a 2-line title
    }

    int TextW { get { return (int)Math.Round(270 * Scale); } }
    int CoverW { get { return CoverMode == "none" ? 0 : coverSize + pad; } }
    bool LastLine(NowPlaying.Info i) { return (ShowBar && i.Duration > TimeSpan.Zero) || TimeText(i).Length > 0; }
    int TextH(NowPlaying.Info i) { int t = TitleHeight(i); return t + 2 + artH + (LastLine(i) ? 4 + timeH : 0); }

    // the card never changes size - the text fills it: a short title gets bigger, a long one smaller (max 2 lines),
    // and the artist uses the room that's left
    string fitKey = "";
    Font fitFont, artFont;
    int fitH, artH;

    static bool WordsFit(string text, Font f, int w)
    {
        foreach (string word in (text ?? "").Split(' '))
            if (word.Length > 0 && TextRenderer.MeasureText(word, f, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width > w) return false;
        return true;
    }

    void FitTitle(NowPlaying.Info i)
    {
        string k = i.Title + "|" + i.Artist + "|" + Scale + "|" + LastLine(i);
        if (k == fitKey && fitFont != null) return;
        fitKey = k;
        if (fitFont != null) fitFont.Dispose();
        if (artFont != null) artFont.Dispose();
        fitFont = null; artFont = null;
        TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
        TextFormatFlags sf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        int bottom = LastLine(i) ? 4 + timeH : 0;
        int room = coverSize - 2 - artistH - bottom;          // what the title may use with the normal artist size
        for (float f = 1.6f; f >= 0.55f; f -= 0.05f)
        {
            Font ft = new Font("Segoe UI", 10.5f * Scale * f, FontStyle.Bold);
            int lineH = TextRenderer.MeasureText("Ag", ft, new Size(999, 999), sf).Height;
            Size sz = TextRenderer.MeasureText(i.Title ?? "", ft, new Size(TextW, 9999), wf);
            bool ok = sz.Height <= Math.Min(room, 2 * lineH + 1) && WordsFit(i.Title, ft, TextW);
            if (ok || f < 0.57f)
            {
                fitFont = ft;
                fitH = Math.Min(room, sz.Height <= lineH + lineH / 2 ? lineH : 2 * lineH);
                break;
            }
            ft.Dispose();
        }
        // artist: as big as the leftover room allows (up to 1.35x), still on one line
        int left = coverSize - fitH - 2 - bottom;
        for (float f = 1.35f; f >= 0.75f; f -= 0.05f)
        {
            Font fa = new Font("Segoe UI", 9f * Scale * f);
            int h = TextRenderer.MeasureText("Ag", fa, new Size(999, 999), sf).Height;
            int w = TextRenderer.MeasureText(i.Artist ?? "", fa, new Size(9999, 99), sf).Width;
            if ((h <= left && w <= TextW) || f < 0.77f || (f <= 1.001f && h <= left)) { artFont = fa; artH = h; break; }
            fa.Dispose();
        }
    }

    int TitleHeight(NowPlaying.Info i) { FitTitle(i); return fitH; }

    public static string Clock(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        int s = (int)t.TotalSeconds;
        return s >= 3600 ? (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00") : (s / 60) + ":" + (s % 60).ToString("00");
    }

    string TimeText(NowPlaying.Info i)
    {
        if (i.Duration <= TimeSpan.Zero) return i.Playing ? "" : "paused";
        // whole seconds once, so played and left change at the same moment (played + left = length)
        int len = (int)Math.Round(i.Duration.TotalSeconds);
        int played = Math.Min(len, (int)Math.Floor(i.Now.TotalSeconds));
        string t = "";
        if (ShowElapsed) t = Clock(TimeSpan.FromSeconds(played));
        if (ShowLength) t += (t.Length > 0 ? " / " : "") + Clock(TimeSpan.FromSeconds(len));
        if (ShowLeft) t += (t.Length > 0 ? "  " : "") + "-" + Clock(TimeSpan.FromSeconds(len - played));
        return i.Playing ? t : ("paused  " + t).Trim();
    }

    public Size Needed()
    {
        Fonts();
        NowPlaying.Info i = Song;
        if (i == null) return Size;
        // always the same width (most titles fit); a long title goes on to a second line
        int w = pad + CoverW + TextW + pad;
        int h = pad + coverSize + pad;   // same height for every song
        return new Size(w, h);
    }

    public void Place(Point p, bool visible) { Place(sz => p, visible); }

    public void Place(Func<Size, Point> at, bool visible)
    {
        if (dragging) return;
        if (!visible || Song == null) { if (Visible) Hide(); return; }
        NowPlaying.Info i = Song;
        string sig = i.Title + "|" + i.Artist + "|" + i.CoverKey + "|" + TimeText(i) + "|" + Bar(i) + "|" + Scale + "|" + ShowElapsed + ShowLeft + ShowLength + ShowBar + CoverMode;
        if (sig != lastSig)
        {
            lastSig = sig;
            Size s = Needed();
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

    // progress in 1/200 steps (so the bar only redraws when it really moves)
    int Bar(NowPlaying.Info i)
    {
        if (i.Duration <= TimeSpan.Zero) return 0;
        return (int)(200 * i.Now.TotalMilliseconds / i.Duration.TotalMilliseconds);
    }

    Bitmap Cover(NowPlaying.Info i)
    {
        if (i.CoverKey == coverKey) return cover;
        coverKey = i.CoverKey;
        if (cover != null) { cover.Dispose(); cover = null; }
        if (i.Cover != null)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(i.Cover))
                using (Image im = Image.FromStream(ms))
                    cover = new Bitmap(im);
            }
            catch { cover = null; }
        }
        return cover;
    }

    public void PaintTo(Graphics g)
    {
        Fonts();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = ClientSize.Width, h = ClientSize.Height;
        g.Clear(Color.FromArgb(30, 30, 35));
        using (Pen p = new Pen(Color.FromArgb(58, 58, 66))) g.DrawRectangle(p, 0, 0, w - 1, h - 1);
        NowPlaying.Info i = Song;
        if (i == null) return;

        Rectangle cr = new Rectangle(pad, (h - coverSize) / 2, coverSize, coverSize);
        Bitmap cv = CoverMode == "cover" ? Cover(i) : null;
        if (CoverMode == "none") { }
        else if (cv != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(cv, cr);
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }
        else
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(45, 45, 52))) g.FillRectangle(b, cr);
            using (Font nf = new Font("Segoe UI Symbol", Math.Max(8f, coverSize * 0.55f), FontStyle.Regular, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "\u266B", nf, cr, Color.FromArgb(30, 215, 96), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        int tx = pad + CoverW, right = w - pad;
        TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        FitTitle(i);
        int y = (h - TextH(i)) / 2;
        TextRenderer.DrawText(g, i.Title, fitFont, new Rectangle(tx, y, Math.Max(10, right - tx), fitH), Color.White,
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        y += fitH + 2;
        TextRenderer.DrawText(g, i.Artist, artFont, new Rectangle(tx, y, Math.Max(10, right - tx), artH), Color.FromArgb(185, 185, 195), f);
        y += artH + 4;

        // progress bar + time on the last line
        string tt = TimeText(i);
        int ttw = tt.Length == 0 ? 0 : TextRenderer.MeasureText(tt, TimeFont, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        int barRight = right - (ttw > 0 ? ttw + pad : 0);
        if (ShowBar && i.Duration > TimeSpan.Zero && barRight > tx + 10)
        {
            int by = y + (timeH - barH) / 2;
            Rectangle track = new Rectangle(tx, by, barRight - tx, barH);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(60, 60, 70))) g.FillRectangle(b, track);
            double frac = Math.Max(0, Math.Min(1, i.Now.TotalMilliseconds / i.Duration.TotalMilliseconds));
            int fw = (int)Math.Round(track.Width * frac);
            if (fw > 0)
                using (SolidBrush b = new SolidBrush(i.Playing ? Color.FromArgb(30, 215, 96) : Color.FromArgb(120, 120, 130)))
                    g.FillRectangle(b, new Rectangle(track.X, track.Y, fw, track.Height));
        }
        if (ttw > 0)
            TextRenderer.DrawText(g, tt, TimeFont, new Rectangle(right - ttw, y, ttw, timeH), Color.FromArgb(170, 170, 180), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    protected override void OnPaint(PaintEventArgs e) { PaintTo(e.Graphics); }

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
            float ns = Math.Max(0.6f, Math.Min(2.5f, startScale * (1f + (c.Y - startY) / 150f)));
            if (Math.Abs(ns - Scale) > 0.01f)
            {
                Scale = ns;
                Size = Needed();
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
        if (disposing && cover != null) cover.Dispose();
        base.Dispose(disposing);
    }
}
