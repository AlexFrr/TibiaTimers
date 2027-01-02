// Pictures on top of Tibia: your own pictures (moved / sized / grouped by you) and pictures on
// action-bar buttons that only show text (cities, elements, bosses ...), found on a Tibia screenshot.
// Nothing is read from the Tibia client - only Tibia's own screenshots, like the timer setup.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace TibiaTimers
{
    // one of TibiaTimers' own windows is in front: the cards / boxes / pictures don't push themselves above it
    static class OwnFront { public static bool On; }

    // TibiaWiki's NPC pictures carry the green name (and health bar) above the figure - take it off
    static class Nameplate
    {
        // the wiki's name colour (bright green) and the black outline around the letters
        static bool Green(int c) { int a = (c >> 24) & 255, r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255; return a >= 40 && g > 150 && r < 70 && b < 70; }
        static bool Dark(int c) { int a = (c >> 24) & 255, r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255; return a >= 40 && r < 50 && g < 50 && b < 50; }

        // takes the green name off (also when it lies across the figure, like Yalahari's); icons (small pictures) are left alone
        public static void Strip(Bitmap bmp)
        {
            if (bmp == null || bmp.Width < 48 || bmp.Height < 48) return;
            int w = bmp.Width, h = bmp.Height;
            System.Drawing.Imaging.BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadWrite, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                int[] px = new int[w * h];
                Marshal.Copy(d.Scan0, px, 0, px.Length);
                int total = 0, y0 = -1, y1 = -1, x0 = w, x1 = -1;
                for (int y = 0; y < h; y++)
                {
                    int n = 0;
                    for (int x = 0; x < w; x++) if (Green(px[y * w + x])) { n++; if (x < x0) x0 = x; if (x > x1) x1 = x; }
                    total += n;
                    if (n >= 2) { if (y0 < 0) y0 = y; y1 = y; }
                }
                // a name: enough green, in one low band (one line of text), fairly wide
                if (total < 25 || y0 < 0 || y1 - y0 + 1 > 12 || x1 - x0 < 18) return;
                List<int> kill = new List<int>();
                for (int y = Math.Max(0, y0 - 1); y <= Math.Min(h - 1, y1 + 1); y++)
                    for (int x = 0; x < w; x++)
                    {
                        int c = px[y * w + x];
                        if (Green(c)) { kill.Add(y * w + x); continue; }
                        if (!Dark(c)) continue;
                        bool near = false;
                        for (int dy = -1; dy <= 1 && !near; dy++)
                            for (int dx = -1; dx <= 1 && !near; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx >= 0 && yy >= 0 && xx < w && yy < h && Green(px[yy * w + xx])) near = true;
                            }
                        if (near) kill.Add(y * w + x);
                    }
                foreach (int i in kill) px[i] = 0;
                Marshal.Copy(px, 0, d.Scan0, px.Length);
            }
            finally { bmp.UnlockBits(d); }
        }
    }

    // ---------------- an animated picture (GIF) ----------------
    class Anim
    {
        public Bitmap[] Frames;
        public int[] Ends;      // when each frame ends (ms from the start)
        public int Total;

        // every animation runs on the same beat: stretched to one cycle, all starting and ending together
        public const int Cycle = 800;

        public Bitmap At(long ms)
        {
            if (Total <= 0) return Frames[0];
            // close to its own speed, but always a whole number of beats long - so everything still starts together
            long period = Math.Max(1, (long)Math.Round(Total / (double)Cycle)) * Cycle;
            long t = (ms % period) * Total / period;
            for (int i = 0; i < Ends.Length; i++) if (t < Ends[i]) return Frames[i];
            return Frames[Frames.Length - 1];
        }

        // null = not animated (or not readable)
        public static Anim Load(byte[] data, bool trim)
        {
            if (data == null || data.Length < 6 || data[0] != 'G' || data[1] != 'I' || data[2] != 'F') return null;
            try
            {
                using (MemoryStream ms = new MemoryStream(data))
                using (Image im = Image.FromStream(ms))
                {
                    System.Drawing.Imaging.FrameDimension fd = System.Drawing.Imaging.FrameDimension.Time;
                    int n = im.GetFrameCount(fd);
                    if (n < 2) return null;
                    n = Math.Min(n, 120);
                    int[] delays = new int[n];
                    try
                    {
                        byte[] v = im.GetPropertyItem(0x5100).Value;
                        for (int i = 0; i < n && i * 4 + 3 < v.Length; i++) delays[i] = BitConverter.ToInt32(v, i * 4) * 10;
                    }
                    catch { }
                    List<Bitmap> frames = new List<Bitmap>();
                    for (int i = 0; i < n; i++)
                    {
                        im.SelectActiveFrame(fd, i);
                        Bitmap b = new Bitmap(im.Width, im.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                        using (Graphics g = Graphics.FromImage(b)) g.DrawImage(im, 0, 0, im.Width, im.Height);
                        frames.Add(b);
                    }
                    foreach (Bitmap b in frames) Nameplate.Strip(b);
                    if (trim)
                    {
                        // the same cut as the still picture: around what's visible in any frame
                        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                        foreach (Bitmap b in frames)
                        {
                            System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                            int[] px = new int[b.Width * b.Height];
                            Marshal.Copy(d.Scan0, px, 0, px.Length);
                            b.UnlockBits(d);
                            for (int y = 0; y < b.Height; y++)
                                for (int x = 0; x < b.Width; x++)
                                    if (((px[y * b.Width + x] >> 24) & 0xff) > 20) { if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; }
                        }
                        if (x1 >= 0)
                        {
                            Rectangle r = new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
                            for (int i = 0; i < frames.Count; i++) { Bitmap c = frames[i].Clone(r, frames[i].PixelFormat); frames[i].Dispose(); frames[i] = c; }
                        }
                    }
                    // drop the (nearly) empty frames - effects fade in / out, the picture should never vanish
                    int[] fill = new int[frames.Count];
                    int most = 0;
                    for (int i = 0; i < frames.Count; i++)
                    {
                        Bitmap b = frames[i];
                        System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                        int[] px = new int[b.Width * b.Height];
                        Marshal.Copy(d.Scan0, px, 0, px.Length);
                        b.UnlockBits(d);
                        foreach (int v in px) if (((v >> 24) & 0xff) > 40) fill[i]++;
                        most = Math.Max(most, fill[i]);
                    }
                    List<Bitmap> keep = new List<Bitmap>(); List<int> keepDelay = new List<int>();
                    for (int i = 0; i < frames.Count; i++)
                        if (fill[i] >= most * 0.4) { keep.Add(frames[i]); keepDelay.Add(delays[i]); }
                        else frames[i].Dispose();
                    if (keep.Count < 2) { foreach (Bitmap b in keep) b.Dispose(); return null; }
                    frames = keep; delays = keepDelay.ToArray(); n = keep.Count;
                    Anim a = new Anim();
                    a.Frames = frames.ToArray();
                    a.Ends = new int[n];
                    int t = 0;
                    for (int i = 0; i < n; i++) { t += delays[i] >= 20 ? delays[i] : 100; a.Ends[i] = t; }
                    a.Total = t;
                    return a;
                }
            }
            catch { return null; }
        }
    }

    // ---------------- a text button on an action bar ----------------
    class LabelSlot
    {
        public string Name = "";          // what it is ("Venore", "Fire", "Drume" ...); "" = not recognized
        public bool On = true;
        public int X, Y, W, H, RefW, RefH;
        public bool AnchorRight, AnchorBottom;
        public string Ink = "";           // the text's pixels (0-f per pixel), to recognize it again

        public Rectangle RectIn(Size client)
        {
            Zone z = new Zone();
            z.X = X; z.Y = Y; z.W = W; z.H = H; z.RefW = RefW; z.RefH = RefH; z.AnchorRight = AnchorRight; z.AnchorBottom = AnchorBottom;
            return z.RectIn(client);
        }

        public string Save()
        {
            return string.Join("\t", new string[] { "slot", Name.Replace("\t", " "), On ? "1" : "0", X.ToString(), Y.ToString(), W.ToString(), H.ToString(),
                RefW.ToString(), RefH.ToString(), AnchorRight ? "1" : "0", AnchorBottom ? "1" : "0", Ink });
        }

        public static LabelSlot Load(string[] p)
        {
            if (p.Length < 12) return null;
            LabelSlot s = new LabelSlot();
            s.Name = p[1]; s.On = p[2] == "1";
            int.TryParse(p[3], out s.X); int.TryParse(p[4], out s.Y); int.TryParse(p[5], out s.W); int.TryParse(p[6], out s.H);
            int.TryParse(p[7], out s.RefW); int.TryParse(p[8], out s.RefH);
            s.AnchorRight = p[9] == "1"; s.AnchorBottom = p[10] == "1"; s.Ink = p[11];
            return s;
        }

        // the text as a small picture (white on dark) for the list
        public Bitmap Preview()
        {
            if (W <= 0 || Ink.Length != W * H) return null;
            int[] px = new int[W * H];
            for (int i = 0; i < px.Length; i++)
            {
                char ch = Ink[i];
                int v = ch <= '9' ? ch - '0' : ch - 'a' + 10;
                int c = Math.Min(255, 60 + v * 13);
                px[i] = v == 0 ? Color.FromArgb(48, 48, 52).ToArgb() : Color.FromArgb(c, c, c).ToArgb();
            }
            Bitmap b = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try { for (int y = 0; y < H; y++) Marshal.Copy(px, y * W, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), W); }
            finally { b.UnlockBits(d); }
            return b;
        }
    }

    // ---------------- an area you marked on Tibia (a named frame) ----------------
    class AreaMark
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public int X, Y, W, H, RefW, RefH;
        public bool AnchorRight, AnchorBottom;
        public int Argb = Color.FromArgb(80, 200, 255).ToArgb();
        public bool Shown = true, ShowName = true;

        public Rectangle RectIn(Size client)
        {
            Zone z = new Zone();
            z.X = X; z.Y = Y; z.W = W; z.H = H; z.RefW = RefW; z.RefH = RefH; z.AnchorRight = AnchorRight; z.AnchorBottom = AnchorBottom;
            return z.RectIn(client);
        }

        // r = where it is now, inside a Tibia window of this size
        public void SetRect(Rectangle r, Size client)
        {
            X = r.X; Y = r.Y; W = Math.Max(6, r.Width); H = Math.Max(6, r.Height); RefW = client.Width; RefH = client.Height;
            AnchorRight = r.X + r.Width / 2 > client.Width / 2;
            AnchorBottom = r.Y + r.Height / 2 > client.Height / 2;
        }

        public string Save()
        {
            return string.Join("\t", new string[] { "mark", Id, Name.Replace("\t", " "), X.ToString(), Y.ToString(), W.ToString(), H.ToString(), RefW.ToString(), RefH.ToString(),
                AnchorRight ? "1" : "0", AnchorBottom ? "1" : "0", Argb.ToString(), Shown ? "1" : "0", ShowName ? "1" : "0" });
        }

        public static AreaMark Load(string[] p)
        {
            if (p.Length < 14) return null;
            AreaMark m = new AreaMark();
            m.Id = p[1]; m.Name = p[2];
            int.TryParse(p[3], out m.X); int.TryParse(p[4], out m.Y); int.TryParse(p[5], out m.W); int.TryParse(p[6], out m.H);
            int.TryParse(p[7], out m.RefW); int.TryParse(p[8], out m.RefH);
            m.AnchorRight = p[9] == "1"; m.AnchorBottom = p[10] == "1";
            int.TryParse(p[11], out m.Argb);
            m.Shown = p[12] == "1"; m.ShowName = p[13] == "1";
            return m;
        }
    }

    // drag a rectangle over Tibia (Esc = cancel)
    class MarkDrawForm : Form
    {
        Point start; Rectangle cur; bool down;
        public Action<Rectangle> Done;   // in Tibia's window coordinates

        public MarkDrawForm(Rectangle client)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = client;
            TopMost = true;
            BackColor = Color.Black;
            Opacity = 0.35;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;
            KeyPreview = true;
            Text = "TibiaTimers - draw an area";
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (Font f = new Font("Segoe UI", 14f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.White))
                e.Graphics.DrawString("Drag a rectangle around the area  (Esc = cancel)", f, b, 20, 20);
            if (down && cur.Width > 0 && cur.Height > 0)
                using (Pen p = new Pen(Color.FromArgb(80, 200, 255), 3)) e.Graphics.DrawRectangle(p, cur);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Close(); return; }
            down = true; start = e.Location; cur = new Rectangle(e.Location, Size.Empty); Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            cur = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return;
            down = false; Capture = false;
            Rectangle r = cur;
            Close();
            if (r.Width >= 6 && r.Height >= 6 && Done != null) Done(r);
        }
    }

    // all area marks in one click-through window; hold Ctrl over a frame: drag = move, Alt + drag = size, right click = menu
    class MarkLayer : Form
    {
        List<AreaMark> marks = new List<AreaMark>();
        Dictionary<string, Rectangle> rects = new Dictionary<string, Rectangle>();   // id -> where it is now (window coordinates)
        string sig = "";
        Rectangle lastBounds = Rectangle.Empty;
        DateTime topAt = DateTime.MinValue;
        bool clickThrough = true;
        AreaMark dragMark; bool dragResize; Point dragFrom; Rectangle dragStart;
        public Action<AreaMark, Rectangle> Moved;     // new rectangle in Tibia's window coordinates
        public Action<AreaMark> Menu;
        const int Band = 7;   // how far from the line it can be grabbed

        const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

        public MarkLayer()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(255, 0, 255);
            DoubleBuffered = true;
            Text = "TibiaTimers area marks";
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

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SetLayeredWindowAttributes(Handle, 0x00FF00FF, 255, 0x1); }

        void SetClickThrough(bool on)
        {
            if (on == clickThrough) return;
            clickThrough = on;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            SetWindowLong(Handle, GWL_EXSTYLE, (on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT)) | WS_EX_LAYERED);
        }

        public IEnumerable<KeyValuePair<AreaMark, Rectangle>> Current()
        {
            foreach (AreaMark m in marks) { Rectangle r; if (rects.TryGetValue(m.Id, out r)) yield return new KeyValuePair<AreaMark, Rectangle>(m, r); }
        }

        // one frame with its name (also for the OBS overlay)
        public static void DrawOne(Graphics g, AreaMark m, Rectangle r)
        {
            Color c = Color.FromArgb(255, Color.FromArgb(m.Argb));
            using (Pen dark = new Pen(Color.FromArgb(20, 20, 20), 5)) g.DrawRectangle(dark, r);
            using (Pen p = new Pen(c, 3)) g.DrawRectangle(p, r);
            Rectangle lr = LabelRect(m, r, g);
            if (!lr.IsEmpty)
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(28, 28, 32))) g.FillRectangle(bg, lr);
                using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(c))
                    g.DrawString(m.Name, f, tb, lr.X + 3, lr.Y);
            }
        }

        public static Rectangle LabelRect(AreaMark m, Rectangle r, Graphics g)
        {
            if (!m.ShowName || m.Name.Length == 0) return Rectangle.Empty;
            using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Size sz = Size.Ceiling(g.MeasureString(m.Name, f));
                int y = r.Y - sz.Height - 2 < 0 ? r.Y + 3 : r.Y - sz.Height - 2;
                return new Rectangle(r.X, y, sz.Width + 6, sz.Height + 1);
            }
        }

        public void Show(Rectangle client, List<AreaMark> l, bool visible, bool grab)
        {
            if (dragMark != null) return;
            List<AreaMark> on = l.FindAll(m => m.Shown);
            if (!visible || client.IsEmpty || on.Count == 0) { if (Visible) Hide(); return; }
            StringBuilder sb = new StringBuilder();
            sb.Append(client.Size);
            foreach (AreaMark m in on) sb.Append(m.Save()).Append('|');
            string ns = sb.ToString();
            bool fresh = !Visible;
            if (fresh) { Bounds = client; Show(); }
            if (ns != sig || fresh)
            {
                sig = ns; marks = on;
                rects.Clear();
                foreach (AreaMark m in on) rects[m.Id] = m.RectIn(client.Size);
                UpdateRegion();
                Invalidate();
            }
            SetClickThrough(!grab);
            if (fresh || client != lastBounds)
            {
                lastBounds = client;
                SetWindowPos(Handle, new IntPtr(-1), client.X, client.Y, client.Width, client.Height, 0x0010u | 0x0040u | (OwnFront.On ? 0x0004u : 0u));
                topAt = DateTime.UtcNow;
            }
            else if ((DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !OwnFront.On)
            {
                topAt = DateTime.UtcNow;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
        }

        // only the frames and names are part of the window: clicks anywhere else always reach Tibia
        void UpdateRegion()
        {
            Region rg = new Region(Rectangle.Empty);
            using (Graphics g = CreateGraphics())
                foreach (AreaMark m in marks)
                {
                    Rectangle r = rects[m.Id];
                    Rectangle o = Rectangle.Inflate(r, Band, Band), i = Rectangle.Inflate(r, -Band, -Band);
                    rg.Union(o);
                    if (i.Width > 0 && i.Height > 0) rg.Exclude(i);
                    Rectangle lr = LabelRect(m, r, g);
                    if (!lr.IsEmpty) rg.Union(lr);
                }
            Region old = Region;
            Region = rg;
            if (old != null) old.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(255, 0, 255));
            foreach (AreaMark m in marks)
            {
                Rectangle r;
                if (rects.TryGetValue(m.Id, out r)) DrawOne(g, m, r);
            }
        }

        AreaMark HitTest(Point p)
        {
            using (Graphics g = CreateGraphics())
                for (int k = marks.Count - 1; k >= 0; k--)
                {
                    AreaMark m = marks[k];
                    Rectangle r = rects[m.Id];
                    Rectangle o = Rectangle.Inflate(r, Band, Band), i = Rectangle.Inflate(r, -Band, -Band);
                    if ((o.Contains(p) && !i.Contains(p)) || LabelRect(m, r, g).Contains(p)) return m;
                }
            return null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough) return;
            AreaMark m = HitTest(e.Location);
            if (m == null) return;
            if (e.Button == MouseButtons.Right) { if (Menu != null) Menu(m); return; }
            if (e.Button != MouseButtons.Left) return;
            dragMark = m; dragResize = (Control.ModifierKeys & Keys.Alt) != 0;
            dragFrom = e.Location; dragStart = rects[m.Id];
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragMark == null) return;
            int dx = e.X - dragFrom.X, dy = e.Y - dragFrom.Y;
            Rectangle r = dragResize ? new Rectangle(dragStart.X, dragStart.Y, Math.Max(8, dragStart.Width + dx), Math.Max(8, dragStart.Height + dy))
                                     : new Rectangle(dragStart.X + dx, dragStart.Y + dy, dragStart.Width, dragStart.Height);
            rects[dragMark.Id] = r;
            UpdateRegion();
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragMark == null) return;
            AreaMark m = dragMark;
            dragMark = null; Capture = false;
            sig = "";
            if (Moved != null) Moved(m, rects[m.Id]);
        }
    }

    // ---------------- your own picture ----------------
    class OverlayPic
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Source = "";        // file, or a TibiaWiki name
        public string Group = "";
        public int X, Y;                  // corner relative to Tibia's window (see Anchor)
        public string Anchor = "tl";
        public int W = 64, H = 64;
        public int Opacity = 100;
        public bool Shown = true;
        public bool Still;                // doesn't move even if it's animated
        public RectangleF Crop = new RectangleF(0, 0, 1, 1);   // the part of the picture shown (the full picture is always kept)

        public string Save()
        {
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            return string.Join("\t", new string[] { "pic", Id, Source.Replace("\t", " "), Group.Replace("\t", " "), X.ToString(), Y.ToString(), Anchor,
                W.ToString(), H.ToString(), Opacity.ToString(), Shown ? "1" : "0", Still ? "1" : "0",
                Crop.X.ToString("0.#####", ci), Crop.Y.ToString("0.#####", ci), Crop.Width.ToString("0.#####", ci), Crop.Height.ToString("0.#####", ci) });
        }

        public static OverlayPic Load(string[] p)
        {
            if (p.Length < 11) return null;
            OverlayPic o = new OverlayPic();
            o.Id = p[1]; o.Source = p[2]; o.Group = p[3];
            int.TryParse(p[4], out o.X); int.TryParse(p[5], out o.Y); o.Anchor = p[6];
            int.TryParse(p[7], out o.W); int.TryParse(p[8], out o.H); int.TryParse(p[9], out o.Opacity);
            o.Shown = p[10] == "1";
            if (p.Length >= 16)
            {
                System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
                float cx, cy, cw, ch;
                if (float.TryParse(p[12], System.Globalization.NumberStyles.Float, ci, out cx) && float.TryParse(p[13], System.Globalization.NumberStyles.Float, ci, out cy) &&
                    float.TryParse(p[14], System.Globalization.NumberStyles.Float, ci, out cw) && float.TryParse(p[15], System.Globalization.NumberStyles.Float, ci, out ch) &&
                    cw > 0.01f && ch > 0.01f && cx >= 0 && cy >= 0 && cx + cw <= 1.0001f && cy + ch <= 1.0001f)
                    o.Crop = new RectangleF(cx, cy, cw, ch);
            }
            o.Still = p.Length > 11 && p[11] == "1";
            if (o.W < 8) o.W = 8; if (o.H < 8) o.H = 8;
            return o;
        }
    }

    // ---------------- what's saved (pictures.txt in the settings folder) ----------------
    class PictureData
    {
        public List<LabelSlot> Slots = new List<LabelSlot>();
        public List<OverlayPic> Pics = new List<OverlayPic>();
        public List<AreaMark> Marks = new List<AreaMark>();
        public Dictionary<string, string> Chosen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // name -> your picture for it
        public Dictionary<string, string> CaptionText = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // name -> your own text under the picture
        public HashSet<string> NoCaption = new HashSet<string>(StringComparer.OrdinalIgnoreCase);                          // names without text
        public HashSet<string> NoAnim = new HashSet<string>(StringComparer.OrdinalIgnoreCase);                             // names that don't move
        public HashSet<string> HiddenGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool LabelsOn = true, Captions = true, Animated = true;
        public int LabelOpacity = 100, LabelSize = 100;

        // every profile has its own pictures (pictures_<profile>.txt)
        public string Profile = "";
        public static string FileFor(string profile) { return Path.Combine(Settings.Dir, "pictures_" + IconStore.Safe(profile ?? "") + ".txt"); }
        string FilePath { get { return FileFor(Profile); } }
        string saved;

        // before 1.25.9 all profiles shared pictures.txt: it goes to one profile (target), the others start empty
        public static void MoveOldFile(string target)
        {
            try
            {
                string old = Path.Combine(Settings.Dir, "pictures.txt");
                if (!File.Exists(old)) return;
                string to = FileFor(target);
                if (!File.Exists(to)) File.Copy(old, to);
                File.Copy(old, Path.Combine(Settings.Dir, "pictures_before_profiles.txt"), true);
                File.Delete(old);
                Perf.Note("pictures.txt now belongs to the profile \"" + target + "\"");
            }
            catch { }
        }

        public static PictureData Load(string profile)
        {
            PictureData d = new PictureData();
            d.Profile = profile ?? "";
            try
            {
                if (!File.Exists(d.FilePath)) { d.saved = d.Text(); return d; }
                foreach (string line in File.ReadAllLines(d.FilePath))
                {
                    string[] p = line.Split('\t');
                    if (p.Length == 0) continue;
                    if (p[0] == "slot") { LabelSlot s = LabelSlot.Load(p); if (s != null) d.Slots.Add(s); }
                    else if (p[0] == "pic") { OverlayPic o = OverlayPic.Load(p); if (o != null) d.Pics.Add(o); }
                    else if (p[0] == "mark") { AreaMark m = AreaMark.Load(p); if (m != null) d.Marks.Add(m); }
                    else if (p[0] == "chosen" && p.Length >= 3) d.Chosen[p[1]] = p[2];
                    else if (p[0] == "hidden" && p.Length >= 2) d.HiddenGroups.Add(p[1]);
                    else if (p[0] == "captext" && p.Length >= 3) d.CaptionText[p[1]] = p[2];
                    else if (p[0] == "nocap" && p.Length >= 2) d.NoCaption.Add(p[1]);
                    else if (p[0] == "noanim" && p.Length >= 2) d.NoAnim.Add(p[1]);
                    else if (p[0] == "opt" && p.Length >= 5)
                    {
                        d.LabelsOn = p[1] == "1"; d.Captions = p[2] == "1";
                        int.TryParse(p[3], out d.LabelOpacity); int.TryParse(p[4], out d.LabelSize);
                        if (p.Length >= 6) d.Animated = p[5] == "1";
                    }
                }
            }
            catch { }
            d.saved = d.Text();
            return d;
        }

        string Text()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("opt\t").Append(LabelsOn ? "1" : "0").Append('\t').Append(Captions ? "1" : "0").Append('\t').Append(LabelOpacity).Append('\t').Append(LabelSize).Append('\t').Append(Animated ? "1" : "0").Append('\n');
            foreach (KeyValuePair<string, string> kv in Chosen) sb.Append("chosen\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
            foreach (string g in HiddenGroups) sb.Append("hidden\t").Append(g).Append('\n');
            foreach (KeyValuePair<string, string> kv in CaptionText) sb.Append("captext\t").Append(kv.Key).Append('\t').Append(kv.Value.Replace("\t", " ")).Append('\n');
            foreach (string n in NoCaption) sb.Append("nocap\t").Append(n).Append('\n');
            foreach (string n in NoAnim) sb.Append("noanim\t").Append(n).Append('\n');
            foreach (LabelSlot s in Slots) sb.Append(s.Save()).Append('\n');
            foreach (OverlayPic o in Pics) sb.Append(o.Save()).Append('\n');
            foreach (AreaMark m in Marks) sb.Append(m.Save()).Append('\n');
            return sb.ToString();
        }

        public int Version;   // goes up with every change (the screen only redraws when it changed)

        public void Save()
        {
            string t = Text();
            if (t == saved) return;
            Version++;
            try { Directory.CreateDirectory(Settings.Dir); File.WriteAllText(FilePath, t); saved = t; } catch { }
        }
    }

    // ---------------- names TibiaTimers knows (with a default picture) ----------------
    static class LabelNames
    {
        public class Known { public string Name, Kind, Picture, Caption; public Color Color; }

        public static readonly List<Known> All = new List<Known>();

        static void Add(string kind, string name, string picture, string caption, Color c)
        {
            All.Add(new Known { Kind = kind, Name = name, Picture = picture, Caption = caption, Color = c });
        }

        static LabelNames()
        {
            Color w = Color.White;
            // cities: a creature you meet there (change it on the Pictures page)
            Add("City", "Ab'Dendriel", "Elf", "AB'DENDRIEL", w);
            Add("City", "Ankrahmun", "Mummy", "ANKRAHMUN", w);
            Add("City", "Carlin", "Amazon", "CARLIN", w);
            Add("City", "Cormaya", "Bandit", "CORMAYA", w);
            Add("City", "Darashia", "Ancient Scarab", "DARASHIA", w);
            Add("City", "Edron", "Hero", "EDRON", w);
            Add("City", "Farmine", "Dwarf Miner", "FARMINE", w);
            Add("City", "Feyrist", "Faun", "FEYRIST", w);
            Add("City", "Gray Beach", "Lost Basher", "GRAY BEACH", w);
            Add("City", "Issavi", "Feral Sphinx", "ISSAVI", w);
            Add("City", "Kazordoon", "Dwarf Guard", "KAZORDOON", w);
            Add("City", "Krailos", "Ogre Brute", "KRAILOS", w);
            Add("City", "Liberty Bay", "Pirate Cutthroat", "LIBERTY BAY", w);
            Add("City", "Marapur", "The Moonsnow Magnolia", "MARAPUR", w);
            Add("City", "Port Hope", "Kongra", "PORT HOPE", w);
            Add("City", "Rathleton", "Glooth Golem", "RATHLETON", w);
            Add("City", "Roshamuul", "Guzzlemaw", "ROSHAMUUL", w);
            Add("City", "Svargrond", "Barbarian Brutetamer", "SVARGROND", w);
            Add("City", "Thais", "Minotaur", "THAIS", w);
            Add("City", "Venore", "Swamp Troll", "VENORE", w);
            Add("City", "Yalahar", "Yalahari (NPC)", "YALAHAR", w);
            Add("City", "Zao", "Draken Elite", "ZAO", w);
            // elements: TibiaWiki's pictures of that element
            Add("Element", "Fire", "Fire", "FIRE", Color.FromArgb(255, 120, 40));
            Add("Element", "Ice", "Ice Explosion Effect", "ICE", Color.FromArgb(120, 200, 255));
            Add("Element", "Earth", "Poison Effect 3", "EARTH", Color.FromArgb(110, 210, 90));
            Add("Element", "Energy", "Energy Effect", "ENERGY", Color.FromArgb(200, 120, 255));
            Add("Element", "Holy", "Holy Effect", "HOLY", Color.FromArgb(255, 230, 110));
            Add("Element", "Death", "Death Effect", "DEATH", Color.FromArgb(200, 200, 200));
            Add("Element", "Physical", "Blood Effect", "PHYSICAL", Color.FromArgb(220, 220, 220));
            Add("Element", "Life Drain", "Life Drain Icon", "LIFE DRAIN", Color.FromArgb(255, 90, 90));
            Add("Element", "Mana Drain", "Mana Drain Icon", "MANA DRAIN", Color.FromArgb(90, 140, 255));
            // bosses you had on your bars
            Add("Boss", "Grand Master Oberon", "Grand Master Oberon", "OBERON", w);
            Add("Boss", "Timira the Many-Headed", "Timira the Many-Headed", "TIMIRA", w);
            Add("Boss", "Drume", "Drume", "DRUME", w);
            Add("Boss", "Lion Commander", "Lion Commander", "LION CMD", w);
            Add("Boss", "Magnolia", "The Moonsnow Magnolia", "MAGNOLIA", w);
            Add("Boss", "Mitmah Vanguard", "Mitmah Vanguard", "MITMAH", w);
        }

        public static Known Find(string name)
        {
            foreach (Known k in All) if (string.Equals(k.Name, name, StringComparison.OrdinalIgnoreCase)) return k;
            return null;
        }

        // the buttons on your bars when this was built (from your screenshot) - recognized without asking
        public static readonly string[] Seeds =
        {
            "Ankrahmun|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb00000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001000000006800084008008006300000000100000000cb000cc00c00c06900000000020000000384800c5a0c00c6b000000000020000000b41c00c0aac00cac000000000020000000c88b30c00cc00c07a000000000200000067003a0c006c00c00a7000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000102bb02bb02bb002bb02bb0000000000002000000000000000000000002000000000200000000000000000000000c0190550001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",   // ANK
            "Mitmah Vanguard|121222222122222222221122122211212020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200008200850088658888082008500000010000cb01c9005b000c400cb01c900000020000c82a89003b000c100c82a8900000010000c0c659003b000c100c0c65900000010000c02059003b000c100c0205900000010000c0005901cca00c100c0005900000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000006800080007000000000000100000000000cb000c002b00000000000020000000000384800c759b00000000000020000000000b41c00c306b00000000000020000000000c88b30c002b000000000000100000000067003a0c002b000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Mitmah Vanguard|12122222212222222222112212221121202000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020082008500c0040000000000000000000100cb01c900001c1000000000000100000200c82a8900c03c4000c69a5a6031a3000100c0c65900c00c0000c00b039038b6000100c0205900c00c0000c00b03939056000100c0005900c00ab000c00b0390c896000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000c000000000000000000010000000000000c000000000000000000020000000000000c69b000000000000000020000000000000c00c000000000000000020000000000000c00c000000000000000010000000000000c00c0000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Magnolia|12122222212222222222112212221121202000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000108200850000000000000000000000000010cb01c90001000000000000000010000020c82a890031a30c47b00c69b00c28700020c0c6590038b63900b00c00c03900c00020c020590390561b03b00c00c02a00c00020c0005900c8960798a00c00c008ab000010000000000000010850000000000000002000000000000003410000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Venore|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb00000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001000450026088870840080007a6000000010000c00b20c1000cc00c00c306a00000020000c00c00c7510c5a0c01c000c00000020000585800c3000c0aac02c000c000000200000cb000c0000c00cc00c004b000000200000bc000cccb0c006c001bca0000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000012bb02bb02bb02bb02bb0000000000000020000000000000000000000002000000002000000000000000000000000c019055001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Yalahar|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb00000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001000000360072000000c0000000000000010000000c01b0001000c00010000000000200000003bb00031a30c0031a300000000200000000a900038b60c0038b6000000002000000007600390560c0390560000000020000000076000c8960c00c8960000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Thais|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010588880800070006800008860299600001000c400c002b000cb00005b00c00200002000c100c759b0038480003b00c82000002000c100c306b00b41c0003b0006bc00002000c100c002b00c88b3003b00000c00002000c100c002b067003a01cca0bcc4000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Darashia|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb0000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000100008862000068000887300068000000010000c00b7000cb000c00c100cb000000020000c000c00384800c00c00384800000020000c000c00b41c00cac500b41c00000020000c008800c88b30c03b00c88b30000020000ccb60067003a0c008967003a000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000102bb02bb02bb002bb02bb0000000000002000000000000000000000002000000000200000000000000000000000c0190550001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Edron|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb0000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000100088870000b0000000000000000000001000c1000004b0000000100000000000002000c7510c47b00ca70c28700c69b000002000c3003900b00c003900c00c00c000002000c0002a01b00c002a00c00c00c000002000cccb0ab9b00c0008ab000c00c0000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Cormaya|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb0000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000100007a70007a6000887300820085000001000c50000c306a00c00c10cb01c9000002001c00001c000c00c00c00c82a89000002002c00002c000c00cac500c0c659000002000c10000c004b00c03b00c020590000020001bcb001bca000c00890c000590000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Marapur|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010008200850006800008873000680000001000cb01c9000cb0000c00c100cb0000002000c82a89003848000c00c003848000002000c0c65900b41c000cac500b41c000002000c0205900c88b300c03b00c88b300002000c00059067003a00c008967003a000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Zao|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb00000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001000000088880006800007a600000000001000000000b9000cb000c306a0000000002000000005b000384801c000c000000000200000001c0000b41c02c000c00000000020000000c30000c88b30c004b00000000020000004cccc067003a01bca000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Kazordoon|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb0000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000100000008006300680000888800000000010000000c069000cb000000b900000000020000000c6b000384800005b000000000020000000cac000b41c0001c0000000000020000000c07a00c88b300c30000000000020000000c00a767003a04cccc00000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Port Hope|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000002bb02bb002bb02bb0000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000100000000008872008000700000000000010000000000c00c00c002b00000000000020000000000c00c00c759b00000000000020000000000ccc600c306b00000000000020000000000c00000c002b00000000000020000000000c00000c002b00000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001002bb02bb02bb02bb0000000000000000200000000000000000000002000000000020000000000000000000000c01905500001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Holy|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010000800070007a600080003600710000010000c002b00c306a00c0000c01b00000020000c759b01c000c00c00003bb000000020000c306b02c000c00c00000a9000000020000c002b00c004b00c0000076000000020000c002b001bca000cccb0076000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Life Drain|121222222122222222221122122211212020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000008000088608886088870000000010000000c00005b00c1000c1000000000020000000c00003b00c6300c7510000000010000000c00003b00c4100c3000000000010000000c00003b00c0000c0000000000010000000cccb1cca0c0000cccb000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000208862000887300068000088608400800010c00b700c00c100cb00005b00cc00c00020c000c00c00c0038480003b00c5a0c00020c000c00cac500b41c0003b00c0aac00020c008800c03b00c88b3003b00c00cc00010ccb6000c008967003a01cca0c006c000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Mana Drain|12122222212222222222112212221121202000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020008200850006800084008000680000001000cb01c9000cb000cc00c000cb0000002000c82a8900384800c5a0c003848000001000c0c65900b41c00c0aac00b41c000001000c0205900c88b30c00cc00c88b300001000c00059067003a0c006c067003a00001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000208862000887300068000088608400800010c00b700c00c100cb00005b00cc00c00020c000c00c00c0038480003b00c5a0c00020c000c00cac500b41c0003b00c0aac00020c008800c03b00c88b3003b00c00cc00010ccb6000c008967003a01cca0c006c000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Earth|121222222122222222221122122211212020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001008887006800088730588880800070000100c10000cb000c00c100c400c002b0000200c7510384800c00c000c100c759b0000200c3000b41c00cac5000c100c306b0000200c0000c88b30c03b000c100c002b0000200cccb67003a0c008900c100c002b000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Energy|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010888708400800887300006a813600710010c1000cc00c00c00c100b50040c01b00020c7510c5a0c00c00c001c000003bb000020c3000c0aac00cac5002c06ba00a9000020c0000c00cc00c03b000c204a0076000020cccb0c006c00c0089000bcb60076000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Ice|121222222122222222221122122211212020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000010000000000000000000000000000000001000000000886007a7008887000000000010000000005b00c50000c100000000000020000000003b01c00000c751000000000020000000003b02c00000c300000000000020000000003b00c10000c00000000000002000000001cca01bcb00cccb000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Death|12122222212222222222112212221121202000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000108862000888700680005888808000700010c00b700c10000cb00000c400c002b00020c000c00c751038480000c100c759b00020c000c00c3000b41c0000c100c306b00020c008800c0000c88b3000c100c002b00020ccb6000cccb67003a000c100c002b00010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Fire|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010000008886088600887300888700000001000000c10005b000c00c10c10000000002000000c63003b000c00c00c75100000002000000c41003b000cac500c30000000002000000c00003b000c03b00c00000000002000000c0001cca00c00890cccb000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Grand Master Oberon|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002007a60008883008887088730007a6000010c306a00c01c00c1000c00c10c306a00021c000c00c46800c7510c00c01c000c00012c000c00c32b00c3000cac502c000c00010c004b00c00a40c0000c03b00c004b000101bca000ccb700cccb0c008901bca00001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000200000000000008400800000000000000010000000000000cc00c00000000000000020000000000000c5a0c00000000000000020000000000000c0aac00000000000000020000000000000c00cc00000000000000010000000000000c006c000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Timira the Many-Headed|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010588881c00000000000c00000000000001000c400000000000000000000001000002000c100c00c69a5a600c00ca7031a30002000c100c00c00b03900c00c00038b60002000c100c00c00b03900c00c00390560002000c100c00c00b03900c00c000c89600010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Drume|12122222212222222222112212221121202000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000002000000000000000000000000000000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000001000000000000000000000000000000000108862000000000000000000000000000010c00b700000000000000000000001000020c000c00ca70c00c000c69a5a60b0760020c000c00c000c00c000c00b0393b79b0020c008800c000c00c000c00b0392a0000020ccb6000c000ac8c000c00b03907ba80010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
            "Lion Commander|1212222221222222222211221222112120200000000000000000000000000000000010000000000000000000000000000000002000000000000000000000000000000000200000080000c0000000000000000000001000000c000000000100000000000000002000000c0000c000c28700c69b000000002000000c0000c003900c00c00c000000001000000c0000c002a00c00c00c000000002000000cccb0c0008ab000c00c00000000100000000000000000000000000000000020000000000000000000000000000000001000000000000000000000000000000000100000000000000000000000000000000010007a70007a6000820085008200850000100c50000c306a00cb01c900cb01c90000201c00001c000c00c82a8900c82a890000202c00002c000c00c0c65900c0c6590000200c10000c004b00c0205900c0205900002001bcb001bca000c0005900c00059000010000000000000000000000000000000002000000000000000000000000000000000200000000000000000000000000000000020000000000000000000000000000000001000006800084008008862000888700000200000cb000cc00c00c00b700c1000000020000384800c5a0c00c000c00c7510000010000b41c00c0aac00c000c00c3000000020000c88b30c00cc00c008800c00000000200067003a0c006c00ccb6000cccb000001000000000000000000000000000000000200000000000000000000000000000000010000000000000000000000000000000000000000000000000000000000000000000",
        };
    }

    // ---------------- finding text buttons on a screenshot ----------------
    static class LabelFinder
    {
        static bool Frame(Pix p, int i)
        {
            float r = p.R[i], g = p.G[i], b = p.B[i];
            float l = (r + g + b) / 3f, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            return l >= 105f && l <= 130f && mx - mn < 20f;
        }

        static bool Bottom(Pix p, int i)
        {
            float l = (p.R[i] + p.G[i] + p.B[i]) / 3f;
            return l >= 30f && l <= 55f;
        }

        public static int InkAt(Pix p, int i)
        {
            float r = p.R[i], g = p.G[i], b = p.B[i];
            float l = (r + g + b) / 3f, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            if (mx - mn >= 45f) return 0;
            float v = Math.Max(0f, Math.Min(155f, l - 100f));
            return (int)Math.Round(v / 155f * 15f);
        }

        // every button that shows text (light frame, no icon)
        public static List<Rectangle> Find(Pix p)
        {
            List<Rectangle> l = new List<Rectangle>();
            int W = p.W, H = p.H;
            bool[] fr = new bool[W * H];
            for (int i = 0; i < fr.Length; i++) fr[i] = Frame(p, i);
            for (int y = 1; y < H - 30; y++)
                for (int x = 1; x < W - 30; x++)
                {
                    int i = y * W + x;
                    if (!fr[i] || fr[i - 1] || fr[i - W]) continue;
                    int rh = 0; while (x + rh < W && rh < 70 && fr[i + rh]) rh++;
                    if (rh < 26 || rh > 64) continue;
                    int rv = 0; while (y + rv < H && rv < 70 && fr[i + rv * W]) rv++;
                    if (Math.Abs(rv - rh) > 1) continue;
                    int s = rh + 1;
                    if (y + rh >= H || x + s > W) continue;
                    int bt = 0; int bi = (y + rh) * W + x + 1;
                    while (bt < s && x + 1 + bt < W && Bottom(p, bi + bt)) bt++;
                    if (bt < rh - 4) continue;
                    // text inside, no coloured icon
                    int ink = 0, col = 0, area = 0;
                    for (int yy = y + 3; yy < y + s - 3; yy++)
                        for (int xx = x + 3; xx < x + s - 3; xx++)
                        {
                            int j = yy * W + xx;
                            area++;
                            if (InkAt(p, j) >= 4) ink++;
                            float mx = Math.Max(p.R[j], Math.Max(p.G[j], p.B[j])), mn = Math.Min(p.R[j], Math.Min(p.G[j], p.B[j]));
                            if (mx - mn > 60f && (p.R[j] + p.G[j] + p.B[j]) / 3f > 50f) col++;
                        }
                    if (ink < 20 || col > area / 50) continue;
                    l.Add(new Rectangle(x, y, s, s));
                }
            return l;
        }

        public static string InkOf(Pix p, Rectangle r)
        {
            StringBuilder sb = new StringBuilder(r.Width * r.Height);
            for (int y = r.Y; y < r.Bottom; y++)
                for (int x = r.X; x < r.Right; x++)
                    sb.Append("0123456789abcdef"[InkAt(p, y * p.W + x)]);
            return sb.ToString();
        }

        // 0 = same text, 1 = nothing alike
        public static double Diff(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length || a.Length == 0) return 1;
            double d = 0, s = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int x = Hex(a[i]), y = Hex(b[i]);
                d += Math.Abs(x - y); s += x + y;
            }
            return s <= 0 ? 1 : d / s;
        }

        static int Hex(char c) { return c <= '9' ? c - '0' : c - 'a' + 10; }

        // the name for this text: what you named it before, else what TibiaTimers knows
        public static string Recognize(string ink, IEnumerable<LabelSlot> learned)
        {
            string best = ""; double bd = 0.10;
            foreach (LabelSlot s in learned)
            {
                if (s.Name.Length == 0) continue;
                double d = Diff(ink, s.Ink);
                if (d < bd) { bd = d; best = s.Name; }
            }
            if (best.Length > 0) return best;
            foreach (string seed in LabelNames.Seeds)
            {
                int k = seed.IndexOf('|');
                double d = Diff(ink, seed.Substring(k + 1));
                if (d < bd) { bd = d; best = seed.Substring(0, k); }
            }
            return best;
        }
    }

    // ---------------- a picture window on top of Tibia ----------------
    class PicWindow : Form
    {
        public Bitmap Picture;
        public string Caption = "";
        public Color CaptionColor = Color.White;
        public bool Backdrop;                 // dark square behind (covers the button's text)
        public bool Movable;
        public Action<PicWindow> Moved, Resized, Menu, Cropped;
        public Action<PicWindow, Point> Dragging;   // live: how far it moved (group drag)
        public RectangleF Crop = new RectangleF(0, 0, 1, 1);   // part of Picture shown (0..1)
        public bool CanCrop;

        bool clickThrough = true, dragging, resizing, group, cropping;
        RectangleF startCrop; Rectangle startBounds; int cropEdgeX, cropEdgeY;   // -1 left / top, 1 right / bottom

        // the picture as drawn: only the cropped part (cached per frame and crop)
        [ThreadStatic] static Dictionary<string, Bitmap> cropCache;
        public Bitmap Drawn
        {
            get
            {
                Bitmap p = Picture;
                if (p == null || (Crop.X <= 0 && Crop.Y <= 0 && Crop.Width >= 1 && Crop.Height >= 1)) return p;
                if (cropCache == null) cropCache = new Dictionary<string, Bitmap>();
                Rectangle r = Rectangle.Intersect(new Rectangle((int)Math.Round(Crop.X * p.Width), (int)Math.Round(Crop.Y * p.Height),
                    Math.Max(1, (int)Math.Round(Crop.Width * p.Width)), Math.Max(1, (int)Math.Round(Crop.Height * p.Height))), new Rectangle(0, 0, p.Width, p.Height));
                if (r.Width < 1 || r.Height < 1) return p;
                string key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p) + ":" + r;
                Bitmap b;
                if (cropCache.TryGetValue(key, out b)) return b;
                if (cropCache.Count > 200) { foreach (Bitmap x in cropCache.Values) x.Dispose(); cropCache.Clear(); }
                b = new Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(b)) g.DrawImage(p, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
                cropCache[key] = b;
                return b;
            }
        }
        Point grab, startCursor;
        Size startSize;
        int appliedAlpha = -1;

        const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

        public PicWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(40, 40, 44);
            DoubleBuffered = true;
            Text = "TibiaTimers picture";
            MinimumSize = new Size(8, 8);
            Size = new Size(34, 34);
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

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); appliedAlpha = -1; ApplyOpacity(100); }

        public void ApplyOpacity(int pct)
        {
            if (!IsHandleCreated) return;
            byte a = (byte)Math.Round(Math.Max(5, Math.Min(100, pct)) * 2.55);
            if (a == appliedAlpha) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            if ((ex & WS_EX_LAYERED) == 0) SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED);
            // magenta = see-through (pictures with transparent parts), the rest at this opacity
            SetLayeredWindowAttributes(Handle, 0x00FF00FF, a, a >= 255 ? 0x1u : 0x3u);
            appliedAlpha = a;
        }

        public bool Busy { get { return dragging; } }

        public void SetClickThrough(bool on)
        {
            if (!Movable) on = true;
            if (on == clickThrough) return;
            clickThrough = on;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            SetWindowLong(Handle, GWL_EXSTYLE, (on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT)) | WS_EX_LAYERED);
        }

        string sig = "";
        DateTime topAt = DateTime.MinValue;

        public void Place(Rectangle r, bool visible)
        {
            if (dragging) return;
            if (!visible || r.Width < 4 || r.Height < 4) { if (Visible) Hide(); return; }
            string s = (Picture != null ? Picture.GetHashCode() : 0) + Caption + CaptionColor.ToArgb() + Backdrop + Crop;
            if (s != sig) { sig = s; Invalidate(); }
            bool fresh = !Visible;
            if (fresh) { Bounds = r; Show(); }
            if (Bounds != r) { Bounds = r; Invalidate(); }
            if (fresh || ((DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !OwnFront.On))
            {
                topAt = DateTime.UtcNow;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
        }

        public void Refresh2() { sig = ""; }

        public void RaiseTop()
        {
            if (!IsHandleCreated) return;
            topAt = DateTime.UtcNow;
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Backdrop ? Color.FromArgb(40, 40, 44) : Color.FromArgb(255, 0, 255));
            DrawTile(e.Graphics, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), Drawn, Caption, CaptionColor, Backdrop);
        }

        // a picture (+ its text) in r; backdrop = on a dark square
        // pictures prepared for the see-through colour, per frame and size (an animation would redo it all the time)
        [ThreadStatic] static Dictionary<string, Bitmap> keyed;

        static Bitmap Keyed(Bitmap src, int dw, int dh, InterpolationMode mode)
        {
            if (keyed == null) keyed = new Dictionary<string, Bitmap>();
            string key = src.GetHashCode() + ":" + dw + "x" + dh;
            Bitmap tmp;
            if (keyed.TryGetValue(key, out tmp)) return tmp;
            if (keyed.Count > 400) { foreach (Bitmap b in keyed.Values) b.Dispose(); keyed.Clear(); }
            tmp = new Bitmap(dw, dh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics tg = Graphics.FromImage(tmp))
            {
                tg.InterpolationMode = mode; tg.PixelOffsetMode = PixelOffsetMode.Half;
                tg.DrawImage(src, new Rectangle(0, 0, dw, dh));
            }
            System.Drawing.Imaging.BitmapData d = tmp.LockBits(new Rectangle(0, 0, dw, dh), System.Drawing.Imaging.ImageLockMode.ReadWrite, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            int[] px = new int[dw * dh];
            Marshal.Copy(d.Scan0, px, 0, px.Length);
            for (int i = 0; i < px.Length; i++)
            {
                int a = (px[i] >> 24) & 0xff;
                if (a < 110) px[i] = 0;
                else { px[i] |= unchecked((int)0xff000000); if ((px[i] & 0xffffff) == 0xff00ff) px[i] = unchecked((int)0xfffe00fe); }
            }
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            tmp.UnlockBits(d);
            keyed[key] = tmp;
            return tmp;
        }

        public static void DrawTile(Graphics g, Rectangle r, Bitmap Picture, string Caption, Color CaptionColor, bool Backdrop)
        {
            int w = r.Width, h = r.Height;
            GraphicsState gs = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.SetClip(new Rectangle(0, 0, w, h));
            if (Backdrop) using (SolidBrush bb = new SolidBrush(Color.FromArgb(40, 40, 44))) g.FillRectangle(bb, 0, 0, w, h);
            int capH = 0;
            Font cf = null;
            if (Caption.Length > 0)
            {
                float px = Math.Max(6f, Math.Min(14f, h / 5.2f));
                cf = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
                // long names (KAZORDOON) get smaller so they fit the width
                float tw = g.MeasureString(Caption, cf).Width;
                if (tw > w + 2 && px > 6f)
                {
                    px = Math.Max(5f, px * (w + 2) / tw);
                    cf.Dispose();
                    cf = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
                }
                capH = (int)Math.Ceiling(px * 1.25f);
            }
            if (Picture != null)
            {
                int ah = Math.Max(4, h - (Backdrop ? capH : 0));
                float k = Math.Min((float)w / Picture.Width, (float)ah / Picture.Height);
                int dw = Math.Max(1, (int)(Picture.Width * k)), dh = Math.Max(1, (int)(Picture.Height * k));
                g.InterpolationMode = k >= 1.5f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (Backdrop) g.DrawImage(Picture, new Rectangle((w - dw) / 2, (ah - dh) / 2, dw, dh));
                else
                {
                    // keep magenta clean: no soft edges blended with it
                    g.DrawImageUnscaled(Keyed(Picture, dw, dh, g.InterpolationMode), (w - dw) / 2, (ah - dh) / 2);

                }
            }
            if (cf != null)
            {
                using (cf)
                {
                    StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far, Trimming = StringTrimming.None, FormatFlags = StringFormatFlags.NoWrap };
                    RectangleF rr = new RectangleF(-20, 0, w + 40, h - 1);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    using (SolidBrush black = new SolidBrush(Color.Black))
                        foreach (Point o in new Point[] { new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1), new Point(1, 1) })
                        {
                            RectangleF r2 = rr; r2.Offset(o.X, o.Y);
                            g.DrawString(Caption, cf, black, r2, sf);
                        }
                    using (SolidBrush b = new SolidBrush(CaptionColor)) g.DrawString(Caption, cf, b, rr, sf);
                }
            }
            g.Restore(gs);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough || !Movable) return;
            if (e.Button == MouseButtons.Right) { if (Menu != null) Menu(this); return; }
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            Keys mk = Control.ModifierKeys;
            // Ctrl + Alt: crop from the side you grabbed (the full picture stays, so you can crop bigger again)
            cropping = CanCrop && Picture != null && (mk & Keys.Alt) != 0 && (mk & Keys.Control) != 0;
            resizing = !cropping && (mk & Keys.Alt) != 0;
            group = !cropping && (mk & Keys.Shift) != 0;
            grab = e.Location;
            startCursor = Cursor.Position;
            startSize = Size;
            startCrop = Crop; startBounds = Bounds;
            cropEdgeX = e.X < Width / 3 ? -1 : e.X > Width * 2 / 3 ? 1 : 0;
            cropEdgeY = e.Y < Height / 3 ? -1 : e.Y > Height * 2 / 3 ? 1 : 0;
            if (cropping && cropEdgeX == 0 && cropEdgeY == 0) { cropEdgeX = 1; cropEdgeY = 1; }
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            Point c = Cursor.Position;
            if (cropping)
            {
                // screen pixels per picture pixel stay the same - only the shown part changes
                float sx = startBounds.Width / Math.Max(1f, startCrop.Width * Picture.Width), sy = startBounds.Height / Math.Max(1f, startCrop.Height * Picture.Height);
                float fx = (c.X - startCursor.X) / Math.Max(0.01f, sx * Picture.Width), fy = (c.Y - startCursor.Y) / Math.Max(0.01f, sy * Picture.Height);
                float minW = Math.Min(startCrop.Width, 12f / Math.Max(1f, sx * Picture.Width)), minH = Math.Min(startCrop.Height, 12f / Math.Max(1f, sy * Picture.Height));
                float x0 = startCrop.Left, y0 = startCrop.Top, x1 = startCrop.Right, y1 = startCrop.Bottom;
                if (cropEdgeX < 0) x0 = Math.Max(0f, Math.Min(x1 - minW, x0 + fx));
                if (cropEdgeX > 0) x1 = Math.Min(1f, Math.Max(x0 + minW, x1 + fx));
                if (cropEdgeY < 0) y0 = Math.Max(0f, Math.Min(y1 - minH, y0 + fy));
                if (cropEdgeY > 0) y1 = Math.Min(1f, Math.Max(y0 + minH, y1 + fy));
                Crop = new RectangleF(x0, y0, x1 - x0, y1 - y0);
                int nx = startBounds.X + (int)Math.Round((x0 - startCrop.Left) * Picture.Width * sx);
                int ny = startBounds.Y + (int)Math.Round((y0 - startCrop.Top) * Picture.Height * sy);
                int nw = Math.Max(8, (int)Math.Round(Crop.Width * Picture.Width * sx)), nh = Math.Max(8, (int)Math.Round(Crop.Height * Picture.Height * sy));
                Bounds = new Rectangle(nx, ny, nw, nh);
                Invalidate();
                return;
            }
            if (resizing)
            {
                // keeps its shape; drag right / down = bigger
                int d = Math.Abs(c.X - startCursor.X) > Math.Abs(c.Y - startCursor.Y) ? c.X - startCursor.X : c.Y - startCursor.Y;
                float k = Math.Max(0.1f, (startSize.Width + d) / (float)Math.Max(1, startSize.Width));
                Size = new Size(Math.Max(12, (int)(startSize.Width * k)), Math.Max(12, (int)(startSize.Height * k)));
                Invalidate();
                return;
            }
            Point old = Location;
            Location = new Point(c.X - grab.X, c.Y - grab.Y);
            if (group && Dragging != null) Dragging(this, new Point(Location.X - old.X, Location.Y - old.Y));
        }

        public bool GroupDrag { get { return group; } }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            dragging = false;
            Capture = false;
            if (cropping) { cropping = false; if (Cropped != null) Cropped(this); return; }
            if (resizing) { resizing = false; if (Resized != null) Resized(this); return; }
            if (Moved != null) Moved(this);
            group = false;
        }
    }

    // ---------------- where a picture comes from: link, TibiaWiki name, file or the clipboard ----------------
    class PictureAsk : Form
    {
        readonly TextBox box = new TextBox();
        public string Result;

        public static string Ask(IWin32Window owner, string title, string current, Func<string, string> keepFile)
        {
            using (PictureAsk f = new PictureAsk(title, current, keepFile))
                return f.ShowDialog(owner) == DialogResult.OK ? f.Result : null;
        }

        PictureAsk(string title, string current, Func<string, string> keepFile)
        {
            Text = "TibiaTimers - " + title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(620, 170);
            AllowDrop = true;
            Label l = new Label();
            l.Text = "Paste a link to a picture (GIF, PNG, JPG - TibiaWiki, imgur, ...), type a TibiaWiki name (e.g. \"Draken Warmaster\"), or drop a file.\nOr in your browser: right-click the picture, \"Copy image\", then \"Paste picture\". Everything is kept in TibiaTimers' folder.";
            l.SetBounds(12, 10, 600, 40);
            box.SetBounds(12, 56, 596, 26);
            box.Text = current ?? "";
            try
            {
                string clip = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "";
                if (clip.StartsWith("http://") || clip.StartsWith("https://")) box.Text = clip;   // just copied a link
            }
            catch { }
            Button browse = new Button(); browse.Text = "File..."; browse.SetBounds(12, 96, 90, 30);
            browse.Click += (s, e) =>
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Pictures|*.png;*.gif;*.jpg;*.jpeg;*.bmp";
                    if (dlg.ShowDialog(this) == DialogResult.OK) { Result = keepFile(dlg.FileName); DialogResult = DialogResult.OK; }
                }
            };
            Button paste = new Button(); paste.Text = "Paste picture"; paste.SetBounds(108, 96, 120, 30);
            paste.Click += (s, e) =>
            {
                try
                {
                    if (Clipboard.ContainsImage())
                    {
                        using (Image im = Clipboard.GetImage())
                        {
                            string dir = Path.Combine(IconStore.Folder, "pictures");
                            Directory.CreateDirectory(dir);
                            string file = Path.Combine(dir, "pasted_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                            im.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                            Result = file; DialogResult = DialogResult.OK; return;
                        }
                    }
                    if (Clipboard.ContainsText()) { box.Text = Clipboard.GetText().Trim(); return; }
                }
                catch { }
                MessageBox.Show(this, "There's no picture or link on the clipboard.", "TibiaTimers");
            };
            Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(432, 132, 85, 30);
            ok.Click += (s, e) => { Result = box.Text.Trim(); DialogResult = Result.Length > 0 ? DialogResult.OK : DialogResult.Cancel; };
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.SetBounds(523, 132, 85, 30); cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = ok; CancelButton = cancel;
            DragEnter += (s, e) => { e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Text) ? DragDropEffects.Copy : DragDropEffects.None; };
            DragDrop += (s, e) =>
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) { Result = keepFile(files[0]); DialogResult = DialogResult.OK; return; }
                string t = e.Data.GetData(DataFormats.Text) as string;
                if (t != null) box.Text = t.Trim();
            };
            Controls.AddRange(new Control[] { l, box, browse, paste, ok, cancel });
        }
    }

    // ---------------- pictures on text buttons: one click-through window per group of buttons close together ----------------
    // (one window per button made Windows slow; one window over all of Tibia made it compose a huge surface -
    //  so: a few small windows, each just around its buttons)
    class LabelLayer : Form
    {
        public class Tile { public Rectangle R; public Bitmap Pic; public string Caption; public Color Color; public LabelSlot Slot; }
        public Action<LabelSlot> Menu;   // hold Ctrl + right click on a button picture
        bool clickThrough = true;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);

        public void SetClickThrough(bool on)
        {
            if (on == clickThrough) return;
            clickThrough = on;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, -20);
            SetWindowLong(Handle, -20, (on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT)) | WS_EX_LAYERED);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (clickThrough || e.Button != MouseButtons.Right || Menu == null) return;
            foreach (Tile t in Tiles) if (t.R.Contains(e.Location) && t.Slot != null) { Menu(t.Slot); return; }
        }
        public List<Tile> Tiles = new List<Tile>();   // rectangles relative to this window
        int appliedAlpha = -1;
        DateTime topAt = DateTime.MinValue;
        Rectangle lastBounds = Rectangle.Empty;

        const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

        public LabelLayer()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(255, 0, 255);
            DoubleBuffered = true;
            Text = "TibiaTimers button pictures";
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

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); appliedAlpha = -1; ApplyOpacity(100); }

        public void ApplyOpacity(int pct)
        {
            if (!IsHandleCreated) return;
            int a = (int)Math.Round(Math.Max(5, Math.Min(100, pct)) * 2.55);
            if (a == appliedAlpha) return;
            // fully visible: colour key only (cheapest for Windows to draw); else colour key + see-through
            SetLayeredWindowAttributes(Handle, 0x00FF00FF, (byte)a, a >= 255 ? 0x1u : 0x3u);
            appliedAlpha = a;
        }

        // bounds on screen; the tiles inside are relative to it
        public void Layout(Rectangle bounds, List<Tile> tiles, bool visible, bool raise)
        {
            if (!visible || tiles.Count == 0) { if (Visible) Hide(); return; }
            bool same = tiles.Count == Tiles.Count;
            for (int i = 0; same && i < tiles.Count; i++)
                same = tiles[i].R == Tiles[i].R && tiles[i].Pic == Tiles[i].Pic && tiles[i].Caption == Tiles[i].Caption && tiles[i].Color == Tiles[i].Color;
            Tiles = tiles;
            bool fresh = !Visible;
            if (fresh) { Bounds = bounds; Show(); }
            if (fresh || bounds != lastBounds)
            {
                lastBounds = bounds;
                SetWindowPos(Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0010u | 0x0040u | (OwnFront.On ? 0x0004u : 0u));
                topAt = DateTime.UtcNow;
            }
            else if (raise && (DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !OwnFront.On)
            {
                topAt = DateTime.UtcNow;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
            if (!same || fresh) Invalidate();   // nothing changed: nothing redrawn
        }

        // only the picture of one tile changed (animation): redraw just that square
        public void SetPic(int i, Bitmap pic)
        {
            if (i < 0 || i >= Tiles.Count || Tiles[i].Pic == pic) return;
            Tiles[i].Pic = pic;
            if (Visible) Invalidate(Tiles[i].R);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush key = new SolidBrush(Color.FromArgb(255, 0, 255))) g.FillRectangle(key, e.ClipRectangle);
            foreach (Tile t in Tiles)
                if (e.ClipRectangle.IntersectsWith(t.R))
                    PicWindow.DrawTile(g, t.R, t.Pic, t.Caption, t.Color, true);
        }
    }

    // ======================================================================
    partial class App
    {
        public PictureData pictures;
        readonly Dictionary<string, PicWindow> picWins = new Dictionary<string, PicWindow>();     // own pictures by Id

        public PictureData Pictures
        {
            get
            {
                string prof = settings.Active;
                if (pictures == null || pictures.Profile != prof)
                {
                    if (pictures == null)
                    {
                        // the shared file from before: to the profile it was made on (Toza's), else the one in use
                        string target = settings.ProfileForChar("Toza") ?? prof;
                        PictureData.MoveOldFile(target);
                    }
                    pictures = PictureData.Load(prof);
                    picsDirty = true;
                    FixMara(pictures);
                }
                return pictures;
            }
        }

        // your MARA button had been named "Magnolia" - it's Marapur (TibiaTimers knows that text): once
        void FixMara(PictureData d)
        {
            if (settings.MaraFixed) return;
            string mara = null;
            foreach (string seed in LabelNames.Seeds) if (seed.StartsWith("Marapur|")) { mara = seed.Substring(8); break; }
            bool changed = false;
            if (mara != null)
                foreach (LabelSlot ls in d.Slots)
                    if (ls.Name == "Magnolia" && LabelFinder.Diff(ls.Ink, mara) < 0.05) { ls.Name = "Marapur"; ls.On = true; changed = true; }
            if (changed) { d.Save(); Perf.Note("MARA button renamed back to Marapur"); }
            settings.MaraFixed = true;
            settings.Save();
        }

        // the picture for a name (your choice > TibiaTimers' default > the name itself on TibiaWiki)
        public string PictureFor(string name)
        {
            string c;
            if (Pictures.Chosen.TryGetValue(name, out c) && c.Length > 0) return c;
            LabelNames.Known k = LabelNames.Find(name);
            return k != null ? k.Picture : name;
        }

        public string CaptionFor(string name)
        {
            string t;
            if (Pictures.CaptionText.TryGetValue(name, out t) && t.Length > 0) return t;
            LabelNames.Known k = LabelNames.Find(name);
            return k != null ? k.Caption : name.ToUpperInvariant();
        }

        readonly Dictionary<string, Anim> anims = new Dictionary<string, Anim>(StringComparer.OrdinalIgnoreCase);
        static readonly System.Diagnostics.Stopwatch animClock = System.Diagnostics.Stopwatch.StartNew();

        // the animation for a picture, null = still picture
        public Anim AnimFor(string source)
        {
            if (string.IsNullOrEmpty(source) || source.StartsWith("http")) return null;
            Anim a;
            lock (anims)
                if (anims.TryGetValue(source, out a)) return a;
            byte[] raw = null;
            bool file = IsPictureFile(source);
            try { raw = file ? (source.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ? File.ReadAllBytes(source) : null) : Wiki.RawFor(source); } catch { }
            a = Anim.Load(raw, true);
            lock (anims)
            {
                Anim had;
                if (anims.TryGetValue(source, out had)) return had;
                anims[source] = a;
            }
            return a;
        }

        // the picture to show right now (moving, if it's animated and that's switched on)
        public Bitmap PictureNow(string source)
        {
            if (Pictures.Animated)
            {
                Anim a = AnimFor(source);
                if (a != null) return a.At(animClock.ElapsedMilliseconds);
            }
            return PictureBitmap(source);
        }

        public Bitmap PictureBitmap(string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            return CreaturePic(source);
        }

        // get a picture onto the disk (TibiaWiki name or link); calls back with the source to use
        public void FetchPicture(string source, Action<string> done)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                string result = source;
                try
                {
                    if (source.StartsWith("http://") || source.StartsWith("https://"))
                    {
                        System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;   // TLS 1.2
                        string file = DownloadPicture(source);
                        result = file;
                        if (file != null)
                        {
                            // keep it with the pictures (not the quick timer folder that gets cleaned)
                            string dir = Path.Combine(IconStore.Folder, "pictures");
                            Directory.CreateDirectory(dir);
                            string f2 = Path.Combine(dir, Path.GetFileName(file));
                            try { File.Copy(file, f2, true); result = f2; } catch { }
                        }
                    }
                    else if (!IsPictureFile(source) && !Wiki.KnownMissing(source) && !File.Exists(Path.Combine(IconStore.Folder, Wiki.WikiFileFor(source))))
                    {
                        bool built;
                        using (Bitmap bi = Wiki.BuiltIn(source)) built = bi != null;
                        if (!built)
                        {
                            if (!Wiki.SavePicture(source, source)) Wiki.MarkMissing(source);
                            else lock (creaturePics) creaturePics.Remove(source);
                        }
                    }
                }
                catch { result = null; }
                try { invoker.BeginInvoke((Action)(() => { if (done != null) done(result); RefreshPictures(); })); } catch { }
            });
        }

        // a file of yours: copied into TibiaTimers' folder so it stays even if you move the original
        public string KeepFile(string path)
        {
            try
            {
                string dir = Path.Combine(IconStore.Folder, "pictures");
                Directory.CreateDirectory(dir);
                string f = Path.Combine(dir, ((uint)path.ToLowerInvariant().GetHashCode()).ToString("x8") + "_" + Path.GetFileName(path));
                File.Copy(path, f, true);
                return f;
            }
            catch { return path; }
        }

        public void RefreshPictures()
        {
            foreach (PicWindow w in picWins.Values) w.Refresh2();
            lock (anims) { List<string> gone = new List<string>(); foreach (KeyValuePair<string, Anim> kv in anims) if (kv.Value == null) gone.Add(kv.Key); foreach (string g in gone) anims.Remove(g); }
            picsDirty = true;
        }

        bool picsDirty = true;

        public void AddPicture(string source) { AddPicture(source, Point.Empty); }

        // at: screen point for the middle of the picture (Point.Empty = middle of Tibia)
        public void AddPicture(string source, Point at)
        {
            OverlayPic o = new OverlayPic();
            o.Source = source;
            Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
            Bitmap b = PictureBitmap(source);
            if (b != null)
            {
                float k = Math.Min(1f, 160f / Math.Max(b.Width, b.Height));
                if (Math.Max(b.Width, b.Height) < 48) k = 64f / Math.Max(b.Width, b.Height);
                o.W = Math.Max(12, (int)(b.Width * k)); o.H = Math.Max(12, (int)(b.Height * k));
            }
            o.X = c.IsEmpty ? 200 : c.Width / 2 - o.W / 2; o.Y = c.IsEmpty ? 200 : c.Height / 2 - o.H / 2;
            if (at != Point.Empty && !c.IsEmpty && c.Contains(at))
            {
                o.X = Math.Max(0, Math.Min(c.Width - o.W, at.X - c.X - o.W / 2));
                o.Y = Math.Max(0, Math.Min(c.Height - o.H, at.Y - c.Y - o.H / 2));
            }
            Pictures.Pics.Add(o);
            Pictures.Save();
            if (b == null) FetchPicture(source, s => { if (s != null) o.Source = s; Pictures.Save(); });
            Toast.Popup((at != Point.Empty ? "Picture added where your mouse is." : "Picture added in the middle of Tibia.") + "\nHold Ctrl and drag it where you want it (Alt + drag: size, Ctrl + Alt + drag: crop,\nCtrl + Shift + drag: its whole group, Ctrl + right click: menu). Alt + V hides / shows your pictures.", false);
        }

        // Ctrl + Alt + V in Tibia: whatever picture is on the clipboard becomes a picture on Tibia, where the mouse is
        public void PasteOnTibia()
        {
            string src = null;
            try
            {
                if (Clipboard.ContainsImage())
                {
                    using (Image im = Clipboard.GetImage())
                    {
                        if (im != null)
                        {
                            string dir = Path.Combine(IconStore.Folder, "pictures");
                            Directory.CreateDirectory(dir);
                            src = Path.Combine(dir, "pasted_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
                            im.Save(src, System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                }
                else if (Clipboard.ContainsFileDropList())
                {
                    foreach (string f in Clipboard.GetFileDropList())
                        if (Array.IndexOf(new string[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" }, Path.GetExtension(f).ToLowerInvariant()) >= 0) { src = f; break; }
                }
                else if (Clipboard.ContainsText())
                {
                    string t = Clipboard.GetText().Trim();
                    if (t.Length > 0 && t.Length < 400 && t.IndexOf('\n') < 0) src = t;   // a link or a TibiaWiki name
                }
            }
            catch (Exception ex) { Perf.Note("paste picture: " + ex.Message); }
            if (src == null) { Toast.Popup("No picture on the clipboard.\nCopy one first (browser: right click > \"Copy image\", Snipping Tool, a file or a link).", false); return; }
            AddPicture(src, Cursor.Position);
            Perf.Note("pasted a picture onto Tibia: " + Path.GetFileName(src));
        }

        public void RemovePicture(OverlayPic o)
        {
            Pictures.Pics.Remove(o);
            PicWindow w;
            if (picWins.TryGetValue(o.Id, out w)) { picWins.Remove(o.Id); if (!w.IsDisposed) w.Close(); }
            Pictures.Save();
        }

        OverlayPic PicOf(PicWindow w)
        {
            foreach (KeyValuePair<string, PicWindow> kv in picWins) if (kv.Value == w) return Pictures.Pics.Find(p => p.Id == kv.Key);
            return null;
        }

        void SavePicPlace(PicWindow w, OverlayPic o)
        {
            Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
            if (c.IsEmpty) return;
            Rectangle card = w.Bounds;
            o.Anchor = AnchorFor(c, card);
            Point k = CornerOf(c, card, o.Anchor);
            o.X = k.X; o.Y = k.Y; o.W = card.Width; o.H = card.Height;
        }

        // what's on screen is only worked out again when something changed; between that, only animation frames move
        int picVer = -1; Rectangle picClient; bool picShow, picGrab, picAnimOn, anyAnimated;
        long picBucket = -1;
        DateTime picFullAt = DateTime.MinValue;
        readonly List<LabelLayer> labelLayers = new List<LabelLayer>();
        class TileRef { public LabelSlot Slot; public string Source; public bool Moves; public int Layer, Index; }
        readonly List<TileRef> tileRefs = new List<TileRef>();
        const int FrameMs = 80;   // animations: about 12 pictures a second - smooth enough, cheap

        // a picture without ever waiting: if it isn't loaded yet it's loaded in the background (and shows a moment later)
        readonly HashSet<string> picLoading = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Bitmap PictureFast(string source, bool animate)
        {
            if (string.IsNullOrEmpty(source)) return null;
            bool loaded;
            Bitmap b;
            lock (creaturePics) loaded = creaturePics.TryGetValue(source, out b);
            Anim a = null; bool animKnown = true;
            if (animate) lock (anims) animKnown = anims.TryGetValue(source, out a);
            if (!loaded || !animKnown)
            {
                if (picLoading.Add(source) && !source.StartsWith("http"))
                    System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try { CreaturePic(source); AnimFor(source); } catch { }
                        try { invoker.BeginInvoke((Action)(() => { picLoading.Remove(source); picsDirty = true; })); } catch { }
                    });
            }
            if (a != null) return a.At(animClock.ElapsedMilliseconds);
            return b;
        }

        bool Moves(string source)
        {
            Anim a;
            lock (anims) return anims.TryGetValue(source, out a) && a != null;
        }

        void UpdatePictures(Rectangle client, bool show, bool grab)
        {
            EnsureShotWatcher();
            PictureData d = Pictures;
            bool animOn = d.Animated;
            long bucket = animOn && anyAnimated ? animClock.ElapsedMilliseconds / FrameMs : -1;
            bool heartbeat = (DateTime.UtcNow - picFullAt).TotalMilliseconds > 1000;
            bool layout = picsDirty || heartbeat || d.Version != picVer || client != picClient || show != picShow || grab != picGrab || animOn != picAnimOn;
            if (!layout && bucket == picBucket) return;   // nothing changed: no work at all
            picBucket = bucket;

            if (!layout)
            {
                // animation step only: new frames, redraw just those squares
                foreach (OverlayPic o in d.Pics)
                {
                    PicWindow w;
                    if (o.Still || !picWins.TryGetValue(o.Id, out w) || !w.Visible) continue;
                    Bitmap f = PictureFast(o.Source, true);
                    if (f != null && f != w.Picture) { w.Picture = f; w.Invalidate(); }
                }
                foreach (TileRef t in tileRefs)
                    if (t.Moves && t.Layer < labelLayers.Count) labelLayers[t.Layer].SetPic(t.Index, PictureFast(t.Source, true));
                return;
            }

            picVer = d.Version; picClient = client; picShow = show; picGrab = grab; picAnimOn = animOn;
            picFullAt = DateTime.UtcNow;
            picsDirty = false;
            bool anyMoves = false;

            // ---- your pictures ----
            foreach (OverlayPic o in d.Pics)
            {
                PicWindow w;
                if (!picWins.TryGetValue(o.Id, out w) || w.IsDisposed)
                {
                    w = new PicWindow();
                    w.Movable = true;
                    w.Moved = pw =>
                    {
                        OverlayPic op = PicOf(pw); if (op == null) return;
                        SavePicPlace(pw, op);
                        if (pw.GroupDrag && op.Group.Length > 0)
                            foreach (OverlayPic other in Pictures.Pics)
                            {
                                PicWindow ow;
                                if (other != op && other.Group == op.Group && picWins.TryGetValue(other.Id, out ow)) SavePicPlace(ow, other);
                            }
                        Pictures.Save();
                    };
                    w.Resized = pw => { OverlayPic op = PicOf(pw); if (op == null) return; SavePicPlace(pw, op); Pictures.Save(); };
                    w.Cropped = pw => { OverlayPic op = PicOf(pw); if (op == null) return; op.Crop = pw.Crop; SavePicPlace(pw, op); Pictures.Save(); };
                    w.CanCrop = true;
                    w.Dragging = (pw, delta) =>
                    {
                        OverlayPic op = PicOf(pw); if (op == null || op.Group.Length == 0) return;
                        foreach (OverlayPic other in Pictures.Pics)
                        {
                            PicWindow ow;
                            if (other != op && other.Group == op.Group && picWins.TryGetValue(other.Id, out ow) && ow.Visible)
                                ow.Location = new Point(ow.Location.X + delta.X, ow.Location.Y + delta.Y);
                        }
                    };
                    w.Menu = pw => PicMenu(pw);
                    picWins[o.Id] = w;
                }
                bool animate = animOn && !o.Still;
                w.Picture = PictureFast(o.Source, animate);
                if (animate && Moves(o.Source)) anyMoves = true;
                w.Caption = "";
                w.Backdrop = false;
                if (!w.Busy) { w.SetClickThrough(!grab); w.Crop = o.Crop; }
                w.ApplyOpacity(o.Opacity);
                bool vis = show && o.Shown && !settings.OwnPicsHidden && !d.HiddenGroups.Contains(o.Group) && w.Picture != null && !client.IsEmpty;
                w.Place(new Rectangle(TopLeft(client, new Point(o.X, o.Y), o.Anchor, new Size(o.W, o.H)), new Size(o.W, o.H)), vis);
            }
            foreach (string id in new List<string>(picWins.Keys))
                if (!d.Pics.Exists(p => p.Id == id)) { PicWindow w = picWins[id]; picWins.Remove(id); if (!w.IsDisposed) w.Close(); }

            // ---- pictures on the text buttons: grouped into a few small windows ----
            tileRefs.Clear();
            List<Rectangle> rects = new List<Rectangle>();
            List<LabelLayer.Tile> tiles = new List<LabelLayer.Tile>();
            if (d.LabelsOn && show && !client.IsEmpty)
                foreach (LabelSlot s in d.Slots)
                {
                    if (!s.On || s.Name.Length == 0 || s.RefW <= 0) continue;
                    LabelNames.Known k = LabelNames.Find(s.Name);
                    Rectangle r = s.RectIn(client.Size);
                    int nw = Math.Max(8, r.Width * d.LabelSize / 100), nh = Math.Max(8, r.Height * d.LabelSize / 100);
                    string src = PictureFor(s.Name);
                    bool animate = animOn && !d.NoAnim.Contains(s.Name);
                    LabelLayer.Tile t = new LabelLayer.Tile();
                    t.R = new Rectangle(client.X + r.X + (r.Width - nw) / 2, client.Y + r.Y + (r.Height - nh) / 2, nw, nh);   // on screen for now
                    t.Pic = PictureFast(src, animate);
                    t.Caption = d.Captions && !d.NoCaption.Contains(s.Name) ? CaptionFor(s.Name) : "";
                    t.Color = k != null ? k.Color : Color.White;
                    t.Slot = s;
                    tiles.Add(t);
                    TileRef tr = new TileRef();
                    tr.Slot = s; tr.Source = src; tr.Moves = animate && Moves(src);
                    if (tr.Moves) anyMoves = true;
                    tileRefs.Add(tr);
                }
            // groups: buttons closer than a button apart share a window
            int[] grp = new int[tiles.Count];
            for (int i = 0; i < grp.Length; i++) grp[i] = i;
            Func<int, int> root = null;
            root = i => grp[i] == i ? i : (grp[i] = root(grp[i]));
            for (int i = 0; i < tiles.Count; i++)
                for (int j = i + 1; j < tiles.Count; j++)
                {
                    Rectangle a1 = Rectangle.Inflate(tiles[i].R, tiles[i].R.Width / 2 + 2, tiles[i].R.Height / 2 + 2);
                    if (a1.IntersectsWith(tiles[j].R)) grp[root(i)] = root(j);
                }
            Dictionary<int, List<int>> groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < tiles.Count; i++) { int g = root(i); if (!groups.ContainsKey(g)) groups[g] = new List<int>(); groups[g].Add(i); }
            int li = 0;
            foreach (List<int> members in groups.Values)
            {
                Rectangle bb = tiles[members[0]].R;
                foreach (int m in members) bb = Rectangle.Union(bb, tiles[m].R);
                List<LabelLayer.Tile> lt = new List<LabelLayer.Tile>();
                foreach (int m in members)
                {
                    LabelLayer.Tile t = tiles[m];
                    t.R = new Rectangle(t.R.X - bb.X, t.R.Y - bb.Y, t.R.Width, t.R.Height);
                    tileRefs[m].Layer = li; tileRefs[m].Index = lt.Count;
                    lt.Add(t);
                }
                while (labelLayers.Count <= li) labelLayers.Add(new LabelLayer());
                if (labelLayers[li].IsDisposed) labelLayers[li] = new LabelLayer();
                labelLayers[li].ApplyOpacity(d.LabelOpacity);
                labelLayers[li].Menu = ButtonMenu;
                labelLayers[li].SetClickThrough(!grab);
                labelLayers[li].Layout(bb, lt, true, true);
                li++;
            }
            for (int i = li; i < labelLayers.Count; i++) if (!labelLayers[i].IsDisposed && labelLayers[i].Visible) labelLayers[i].Hide();
            // your own pictures always above the button pictures (Ice, Poison, Marapur ...)
            if (!OwnFront.On)
                foreach (PicWindow pw in picWins.Values)
                    if (!pw.IsDisposed && pw.Visible && !pw.Busy) pw.RaiseTop();
            anyAnimated = anyMoves;
            picBucket = animOn && anyAnimated ? animClock.ElapsedMilliseconds / FrameMs : -1;
        }

        MarkLayer markLayer;

        void UpdateMarks(Rectangle client, bool show, bool grab)
        {
            PictureData d = Pictures;
            if (markLayer == null || markLayer.IsDisposed)
            {
                markLayer = new MarkLayer();
                markLayer.Moved = (m, r) =>
                {
                    Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
                    if (c.IsEmpty) return;
                    m.SetRect(r, c.Size);
                    Pictures.Save();
                };
                markLayer.Menu = m => MarkMenu(m);
            }
            // only when something changed (or once a second, to stay on top)
            bool beat = (DateTime.UtcNow - markAt).TotalMilliseconds > 1000;
            if (!beat && d.Version == markVer && client == markClient && show == markShow && grab == markGrab) return;
            markVer = d.Version; markClient = client; markShow = show; markGrab = grab; markAt = DateTime.UtcNow;
            markLayer.Show(client, d.Marks, show, grab);
        }
        int markVer = -1; Rectangle markClient; bool markShow, markGrab; DateTime markAt = DateTime.MinValue;

        // draw a new area over Tibia, then name it
        public void DrawMark()
        {
            Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
            if (c.IsEmpty) { Toast.Popup("Tibia isn't open - can't draw an area on it.", true); return; }
            MarkDrawForm f = new MarkDrawForm(c);
            f.Done = r =>
            {
                string name = InputForm.Ask("Area marker", "Name for this area (shown above the frame - leave empty for no name):", "");
                if (name == null) return;
                AreaMark m = new AreaMark();
                m.Name = name.Trim();
                m.SetRect(r, c.Size);
                Pictures.Marks.Add(m);
                Pictures.Save();
                Toast.Popup("Area \"" + (m.Name.Length > 0 ? m.Name : "(no name)") + "\" added.\nHold Ctrl on its frame: drag = move, Alt + drag = size, right click = menu.", false);
                if (mainForm != null && !mainForm.IsDisposed && mainForm.Visible) RefreshMain();
            };
            f.Show();
            Front.Take(f, f);
        }

        // Ctrl + right click on a button picture (city, element ...) on the action bar
        public void ButtonMenu(LabelSlot sl)
        {
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Items.Add("Update now (read the newest Tibia screenshot)", null, (s, e) => ReadNewestNow());
            ToolStripMenuItem auto = new ToolStripMenuItem("Update by itself with every new screenshot", null, (s, e) => { settings.AutoLabels = !settings.AutoLabels; settings.Save(); RefreshMain(); });
            auto.Checked = settings.AutoLabels;
            cm.Items.Add(auto);
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add("Hide the picture on \"" + (sl.Name.Length > 0 ? sl.Name : "this button") + "\"", null, (s, e) => { sl.On = false; Pictures.Save(); picsDirty = true; RefreshMain(); });
            ToolStripMenuItem rc = new ToolStripMenuItem("Open this menu with a right click", null, (s, e) => { settings.LabelRightClick = !settings.LabelRightClick; settings.Save(); RefreshMain(); });
            rc.Checked = settings.LabelRightClick;
            cm.Items.Add(rc);
            cm.Items.Add("Settings...", null, (s, e) => OpenMain("pictures"));
            cm.Closed += (s, e) => { System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 100; t.Tick += (s2, e2) => { t.Stop(); t.Dispose(); cm.Dispose(); }; t.Start(); };
            cm.Show(Cursor.Position);
        }

        // one time: a screenshot of another character had switched your button pictures off - read yours again, switch them back on
        void RepairPics(string path)
        {
            string err;
            ShotScan sc = ScanShot(path, out err);
            invoker.BeginInvoke((Action)(() =>
            {
                try
                {
                    if (sc != null && sc.Rects.Count > 0)
                    {
                        ApplyScan(sc);
                        settings.LastLabelShot = sc.Name;
                    }
                    int n = 0;
                    foreach (LabelSlot x in Pictures.Slots) if (x.Name.Length > 0 && !x.On) { x.On = true; n++; }
                    Pictures.Save(); picsDirty = true;
                    settings.PicRepair1 = true; settings.Save();
                    Perf.Note("button pictures repaired from " + (sc != null ? sc.Name : "-") + ": " + n + " switched back on");
                    RefreshMain();
                }
                catch (Exception ex) { Perf.Note("repair failed: " + ex.Message); }
            }));
        }

        void ReadNewestNow()
        {
            string dir = settings.Folder ?? "";
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                string newest = NewestFitting(dir);
                if (newest == null) { invoker.BeginInvoke((Action)(() => Toast.Popup("No Tibia screenshot of a character on profile \"" + settings.Active + "\" found in " + dir + ".", false))); return; }
                NewShot(newest, 0, true);
            });
        }

        public void MarkMenu(AreaMark m)
        {
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Items.Add("Hide (show again on the Pictures page)", null, (s, e) => { m.Shown = false; Pictures.Save(); });
            ToolStripMenuItem sn = new ToolStripMenuItem("Show the name", null, (s, e) => { m.ShowName = !m.ShowName; Pictures.Save(); });
            sn.Checked = m.ShowName;
            cm.Items.Add(sn);
            cm.Items.Add("Rename...", null, (s, e) =>
            {
                string n = InputForm.Ask("Area marker", "Name for this area:", m.Name);
                if (n != null) { m.Name = n.Trim(); Pictures.Save(); }
            });
            cm.Items.Add("Colour...", null, (s, e) =>
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = Color.FromArgb(m.Argb); cd.FullOpen = true;
                    if (cd.ShowDialog() == DialogResult.OK) { m.Argb = cd.Color.ToArgb(); Pictures.Save(); }
                }
            });
            cm.Items.Add("Settings...", null, (s, e) => OpenMain("pictures"));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add("Delete", null, (s, e) => { Pictures.Marks.Remove(m); Pictures.Save(); });
            cm.Closed += (s, e) => { System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 100; t.Tick += (s2, e2) => { t.Stop(); t.Dispose(); cm.Dispose(); }; t.Start(); };
            cm.Show(Cursor.Position);
        }

        // the pictures, button pictures and area markers for the OBS overlay
        void AddPictureBoxes(StringBuilder sb, ref bool first, HashSet<string> alive, Rectangle c, int dx, int dy)
        {
            foreach (KeyValuePair<string, PicWindow> kv in picWins)
            {
                PicWindow w = kv.Value;
                if (w.IsDisposed || !w.Visible || w.Picture == null) continue;
                OverlayPic o = Pictures.Pics.Find(p => p.Id == kv.Key);
                int op = o != null ? Math.Max(5, Math.Min(100, o.Opacity)) : 100;
                Bitmap pic = w.Drawn; int ww = w.Width, hh = w.Height;
                AddBox(sb, ref first, alive, "pic" + kv.Key, "PIC:" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(pic) + "_" + ww + "x" + hh + "_" + op,
                       w.Left - c.X + dx, w.Top - c.Y + dy, ww, hh, g => PicWindow.DrawTile(g, new Rectangle(0, 0, ww, hh), pic, "", Color.White, false), op);
            }
            int lop = Math.Max(5, Math.Min(100, Pictures.LabelOpacity));
            for (int li = 0; li < labelLayers.Count; li++)
            {
                LabelLayer l = labelLayers[li];
                if (l.IsDisposed || !l.Visible) continue;
                for (int i = 0; i < l.Tiles.Count; i++)
                {
                    LabelLayer.Tile t = l.Tiles[i];
                    Bitmap pic = t.Pic; string cap = t.Caption; Color col = t.Color; int tw = t.R.Width, th = t.R.Height;
                    AddBox(sb, ref first, alive, "lbl" + li + "_" + i,
                           "LBL:" + (pic != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(pic) : 0) + "_" + cap + "_" + col.ToArgb() + "_" + tw + "x" + th + "_" + lop,
                           l.Left + t.R.X - c.X + dx, l.Top + t.R.Y - c.Y + dy, tw, th, g => PicWindow.DrawTile(g, new Rectangle(0, 0, tw, th), pic, cap, col, true), lop);
                }
            }
            if (markLayer != null && !markLayer.IsDisposed && markLayer.Visible)
                foreach (KeyValuePair<AreaMark, Rectangle> kv in markLayer.Current())
                {
                    AreaMark m = kv.Key; Rectangle r = kv.Value;
                    Rectangle lr;
                    using (Bitmap tmp = new Bitmap(1, 1)) using (Graphics tg = Graphics.FromImage(tmp)) lr = MarkLayer.LabelRect(m, r, tg);
                    Rectangle area = Rectangle.Inflate(r, 4, 4);
                    if (!lr.IsEmpty) area = Rectangle.Union(area, lr);
                    AddBox(sb, ref first, alive, "mk" + m.Id, "m" + m.Name + "_" + m.Argb + "_" + m.ShowName + "_" + r,
                           markLayer.Left + area.X - c.X + dx, markLayer.Top + area.Y - c.Y + dy, area.Width, area.Height,
                           g => { g.TranslateTransform(-area.X, -area.Y); MarkLayer.DrawOne(g, m, r); }, 100);
                }
        }

        IEnumerable<Form> PictureWindows()
        {
            if (markLayer != null) yield return markLayer;
            foreach (PicWindow w in picWins.Values) yield return w;
            foreach (LabelLayer l in labelLayers) yield return l;
        }

        void PicMenu(PicWindow pw)
        {
            OverlayPic o = PicOf(pw);
            if (o == null) return;
            ContextMenuStrip m = new ContextMenuStrip();
            m.Items.Add("Hide (show again on the Pictures page)", null, (s, e) => { o.Shown = false; Pictures.Save(); });
            if (o.Group.Length > 0) m.Items.Add("Hide group \"" + o.Group + "\"", null, (s, e) => { Pictures.HiddenGroups.Add(o.Group); Pictures.Save(); });
            ToolStripMenuItem op = new ToolStripMenuItem("Visible");
            foreach (int v in new int[] { 100, 85, 70, 50, 30 })
            {
                int vv = v;
                ToolStripMenuItem it = new ToolStripMenuItem(v + "%", null, (s, e) => { o.Opacity = vv; Pictures.Save(); });
                it.Checked = o.Opacity == v;
                op.DropDownItems.Add(it);
            }
            m.Items.Add(op);
            m.Items.Add("Settings...", null, (s, e) => OpenMain("pictures"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Delete", null, (s, e) => RemovePicture(o));
            m.Closed += (s, e) => { System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 100; t.Tick += (s2, e2) => { t.Stop(); t.Dispose(); m.Dispose(); }; t.Start(); };
            m.Show(Cursor.Position);
        }

        // Tibia names its screenshots "2026-12-19_005044430_Lord Socher_Hotkey.png": which character took it
        static string ShotChar(string path)
        {
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(Path.GetFileNameWithoutExtension(path ?? ""), "^\\d{4}-\\d{2}-\\d{2}_\\d+_(.+)_[^_]+$");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        // only screenshots of a character that uses the profile you're on (another char's action bar is different)
        bool ShotFits(string path)
        {
            string ch = ShotChar(path);
            if (ch == null) return true;   // not named by Tibia - your own pick
            string pf = settings.ProfileForChar(ch);
            return pf != null && pf == settings.Active;
        }

        // the newest screenshot of a character of the profile you're on
        string NewestFitting(string folder)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(folder);
                if (!dir.Exists) return null;
                string newest = null; DateTime best = DateTime.MinValue;
                foreach (FileInfo fi in dir.EnumerateFiles("*.png", SearchOption.AllDirectories))
                {
                    if (fi.LastWriteTimeUtc < best || ShotChar(fi.Name) == null || !ShotFits(fi.Name)) continue;
                    best = fi.LastWriteTimeUtc; newest = fi.FullName;
                }
                return newest;
            }
            catch { return null; }
        }

        // what one screenshot shows: the text buttons, found off the UI thread
        class ShotScan { public string Name; public int W, H; public List<Rectangle> Rects = new List<Rectangle>(); public List<string> Inks = new List<string>(); public long Ms; }

        static ShotScan ScanShot(string path, out string error)
        {
            error = null;
            Bitmap shot = null;
            // Tibia may still be writing the file: try a few times
            for (int tries = 0; tries < 6 && shot == null; tries++)
            {
                try
                {
                    using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (Image tmp = Image.FromStream(fs))
                        shot = new Bitmap(tmp);
                }
                catch (Exception ex) { error = "Couldn't open " + Path.GetFileName(path) + ": " + ex.Message; System.Threading.Thread.Sleep(500); }
            }
            if (shot == null) return null;
            error = null;
            ShotScan sc = new ShotScan();
            sc.Name = Path.GetFileName(path);
            System.Diagnostics.Stopwatch fw = System.Diagnostics.Stopwatch.StartNew();
            using (shot)
            {
                sc.W = shot.Width; sc.H = shot.Height;
                Pix p = Pix.From(shot);
                foreach (Rectangle r in LabelFinder.Find(p)) { sc.Rects.Add(r); sc.Inks.Add(LabelFinder.InkOf(p, r)); }
            }
            sc.Ms = fw.ElapsedMilliseconds;
            return sc;
        }

        // read the newest (or a chosen) Tibia screenshot and find the text buttons on it
        public string FindLabels(string path)
        {
            if (path == null) path = NewestImage(settings.Folder);
            if (path == null) return "No Tibia screenshot found in " + settings.Folder + ".\nTake one in Tibia first (Tibia's own screenshot hotkey).";
            string err;
            ShotScan sc = ScanShot(path, out err);
            if (sc == null) return err;
            settings.LastLabelShot = sc.Name;
            return ApplyScan(sc);
        }

        string ApplyScan(ShotScan sc)
        {
            List<LabelSlot> found = new List<LabelSlot>();
            List<LabelSlot> old = Pictures.Slots;
            for (int i = 0; i < sc.Rects.Count; i++)
            {
                Rectangle r = sc.Rects[i];
                LabelSlot s = new LabelSlot();
                s.X = r.X; s.Y = r.Y; s.W = r.Width; s.H = r.Height; s.RefW = sc.W; s.RefH = sc.H;
                s.AnchorRight = r.X + r.Width / 2 > sc.W / 2;
                s.AnchorBottom = r.Y + r.Height / 2 > sc.H / 2;
                s.Ink = sc.Inks[i];
                s.Name = LabelFinder.Recognize(s.Ink, old);
                // switched off before -> stays off
                LabelSlot same = old.Find(o => o.Name == s.Name && s.Name.Length > 0 && LabelFinder.Diff(o.Ink, s.Ink) < 0.10);
                s.On = s.Name.Length > 0 && (same == null || same.On);
                found.Add(s);
            }
            // what you named before but isn't on this screenshot is kept (switched off), so it's still recognized next time
            foreach (LabelSlot o in old)
                if (o.Name.Length > 0 && !found.Exists(f => LabelFinder.Diff(f.Ink, o.Ink) < 0.10)) { o.RefW = -1; found.Add(o); }
            Perf.Note("finding text buttons on " + sc.Name + " took " + sc.Ms + " ms: " + sc.Rects.Count + " found");
            found.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            Pictures.Slots = found.FindAll(s => s.RefW > 0);
            Pictures.Slots.AddRange(found.FindAll(s => s.RefW <= 0));
            Pictures.Save();
            picsDirty = true;
            foreach (LabelSlot s in Pictures.Slots) if (s.Name.Length > 0) { string src = PictureFor(s.Name); if (PictureBitmap(src) == null) FetchPicture(src, null); }
            int named = Pictures.Slots.FindAll(s => s.RefW > 0 && s.Name.Length > 0).Count, all = Pictures.Slots.FindAll(s => s.RefW > 0).Count;
            return all == 0 ? "No text buttons found on " + sc.Name + "." :
                all + " text buttons found on " + sc.Name + ", " + named + " recognized." + (all > named ? "\nName the others below (or leave them empty - then nothing is shown on them)." : "");
        }

        // ---- a new Tibia screenshot -> the text buttons are read again by themselves (you moved things around) ----
        FileSystemWatcher shotWatch;
        string shotWatchDir = "";
        int shotBusy;

        void EnsureShotWatcher()
        {
            string dir = settings.AutoLabels && Pictures.Slots.Count > 0 ? (settings.Folder ?? "") : "";
            if (dir == shotWatchDir) return;
            shotWatchDir = dir;
            if (shotWatch != null) { try { shotWatch.EnableRaisingEvents = false; shotWatch.Dispose(); } catch { } shotWatch = null; }
            if (dir.Length == 0 || !Directory.Exists(dir)) return;
            try
            {
                shotWatch = new FileSystemWatcher(dir, "*.png");
                shotWatch.NotifyFilter = NotifyFilters.FileName;
                shotWatch.Created += (s, e) => NewShot(e.FullPath, 1500);
                shotWatch.Renamed += (s, e) => NewShot(e.FullPath, 1500);
                shotWatch.IncludeSubdirectories = true;
                shotWatch.EnableRaisingEvents = true;
                Perf.Note("watching " + dir + " for new screenshots (text buttons)");
                // a screenshot taken while TibiaTimers wasn't watching (closed, older version): read the newest one now
                string d2 = dir;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    string newest = NewestFitting(d2);
                    if (!settings.PicRepair1 && newest != null) { RepairPics(newest); return; }
                    if (!settings.SeedsRead2 && newest != null) { settings.SeedsRead2 = true; settings.Save(); NewShot(newest, 0); return; }   // new built-in names (ANK): read once more
                    if (newest != null && Path.GetFileName(newest) != settings.LastLabelShot) NewShot(newest, 0);
                    else Perf.Note("newest screenshot already read: " + (newest == null ? "-" : Path.GetFileName(newest)));
                });
            }
            catch (Exception ex) { Perf.Note("can't watch the screenshot folder: " + ex.Message); }
        }

        // runs on the watcher's thread: wait until Tibia finished writing, scan off the UI thread, then apply on it
        void NewShot(string path, int wait) { NewShot(path, wait, false); }

        void NewShot(string path, int wait, bool tell)
        {
            if (!tell && !ShotFits(path)) { Perf.Note("new screenshot " + Path.GetFileName(path) + ": another profile's character - text buttons left alone"); return; }
            if (System.Threading.Interlocked.Exchange(ref shotBusy, 1) == 1) return;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (wait > 0) System.Threading.Thread.Sleep(wait);
                    Perf.Note("reading new screenshot " + Path.GetFileName(path));
                    string err;
                    ShotScan sc = ScanShot(path, out err);
                    if (sc == null) { Perf.Note("new screenshot " + Path.GetFileName(path) + ": " + err); if (tell) invoker.BeginInvoke((Action)(() => Toast.Popup(err, false))); return; }
                    // far fewer buttons than you have now (a menu over the bar, another layout): don't throw yours away
                    int shown = Pictures.Slots.FindAll(x => x.On && x.RefW > 0 && x.Name.Length > 0).Count;
                    if (!tell && shown >= 4 && sc.Rects.Count < shown / 2)
                    {
                        Perf.Note("new screenshot " + sc.Name + ": only " + sc.Rects.Count + " text buttons (you have " + shown + ") - kept yours");
                        return;
                    }
                    if (sc.Rects.Count == 0)
                    {
                        Perf.Note("new screenshot " + sc.Name + ": no text buttons on it - kept the old ones");
                        if (tell) invoker.BeginInvoke((Action)(() => Toast.Popup("No text buttons on " + sc.Name + " - kept the old ones.", false)));
                        return;
                    }
                    invoker.BeginInvoke((Action)(() =>
                    {
                        try
                        {
                            string res = ApplyScan(sc);
                            Perf.Note(res.Replace("\n", " "));
                            if (tell) Toast.Popup(res, false);
                            settings.LastLabelShot = sc.Name; settings.Save();
                            if (mainForm != null && !mainForm.IsDisposed && mainForm.Visible) RefreshMain();
                        }
                        catch (Exception ex) { Perf.Note("applying text buttons failed: " + ex.Message); }
                    }));
                }
                catch (Exception ex) { Perf.Note("new screenshot failed: " + ex.Message); }
                finally { shotBusy = 0; }
            });
        }
    }
}
