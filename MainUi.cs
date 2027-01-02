// The TibiaTimers main window: sidebar + pages with every option. The tray only keeps a few shortcuts.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TibiaTimers
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(18, 18, 21);
        public static readonly Color Side = Color.FromArgb(24, 24, 28);
        public static readonly Color Card = Color.FromArgb(32, 32, 38);
        public static readonly Color CardHover = Color.FromArgb(42, 42, 50);
        public static readonly Color Border = Color.FromArgb(56, 56, 66);
        public static readonly Color Text = Color.FromArgb(238, 238, 242);
        public static readonly Color Muted = Color.FromArgb(150, 150, 162);
        public static readonly Color Accent = Color.FromArgb(242, 140, 40);
        public static readonly Color AccentHover = Color.FromArgb(255, 165, 75);
        public static readonly Color Green = Color.FromArgb(80, 200, 120);
        public static readonly Color Red = Color.FromArgb(230, 85, 75);

        static string iconFont;
        public static string IconFont
        {
            get
            {
                if (iconFont != null) return iconFont;
                foreach (string n in new string[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                {
                    try { using (FontFamily f = new FontFamily(n)) { iconFont = n; return n; } } catch { }
                }
                iconFont = "";
                return iconFont;
            }
        }

        public static Font F(float size) { return new Font("Segoe UI", size); }
        public static Font F(float size, FontStyle s) { return new Font("Segoe UI", size, s); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ---------------- small custom controls ----------------

    // a scrolling panel that doesn't jump to a box when it gets the focus (WinForms does that by default)
    class StillPanel : Panel
    {
        protected override Point ScrollToControl(Control activeControl) { return DisplayRectangle.Location; }
    }

    class FlatBtn : Button
    {
        public FlatBtn(string text, bool primary)
        {
            Text = text;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = primary ? 0 : 1;
            FlatAppearance.BorderColor = Theme.Border;
            BackColor = primary ? Theme.Accent : Theme.Card;
            ForeColor = primary ? Color.FromArgb(20, 20, 20) : Theme.Text;
            FlatAppearance.MouseOverBackColor = primary ? Theme.AccentHover : Theme.CardHover;
            FlatAppearance.MouseDownBackColor = primary ? Theme.Accent : Theme.Border;
            Font = Theme.F(9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            MinimumSize = new Size(0, 34);
            Padding = new Padding(12, 2, 12, 2);
            Margin = new Padding(0, 0, 8, 8);
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
        }
    }

    // on/off switch
    class Toggle : CheckBox
    {
        public string Hint;

        public Toggle(string text, bool on, string hint)
        {
            Text = text;
            Hint = hint;
            Checked = on;
            AutoSize = false;
            Size = new Size(620, 34);
            Margin = new Padding(0, 0, 0, 6);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Fit();
        }

        const TextFormatFlags TF = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
        int titleH, hintH;
        bool fitting;

        // height follows the real text size (fonts / scaling differ per PC), the hint wraps instead of overlapping or getting cut
        void Fit()
        {
            if (fitting) return;
            fitting = true;
            try
            {
                int tw = Math.Max(100, Width - 58);
                titleH = TextRenderer.MeasureText(Text ?? "", Theme.F(10f), new Size(tw, 0), TF).Height;
                hintH = string.IsNullOrEmpty(Hint) ? 0 : TextRenderer.MeasureText(Hint, Theme.F(8.5f), new Size(tw, 0), TF).Height;
                int h = Math.Max(36, 7 + titleH + (hintH > 0 ? 3 + hintH : 0) + 7);
                if (Height != h) Height = h;
            }
            finally { fitting = false; }
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Fit(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Fit(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Fit(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int ty = 7;
            float cy = ty + Math.Min(titleH, TextRenderer.MeasureText("Ag", Theme.F(10f)).Height) / 2f;
            RectangleF track = new RectangleF(2, cy - 10, 40, 20);
            using (GraphicsPath p = Theme.Round(track, 10))
            using (SolidBrush b = new SolidBrush(Checked ? Theme.Accent : Theme.Border))
                g.FillPath(b, p);
            float kx = Checked ? track.Right - 18 : track.X + 2;
            using (SolidBrush k = new SolidBrush(Color.White)) g.FillEllipse(k, kx, track.Y + 2, 16, 16);
            int tw = Math.Max(100, Width - 58);
            TextRenderer.DrawText(g, Text, Theme.F(10f), new Rectangle(54, ty, tw, titleH), Enabled ? Theme.Text : Theme.Muted, TF);
            if (hintH > 0)
                TextRenderer.DrawText(g, Hint, Theme.F(8.5f), new Rectangle(54, ty + titleH + 3, tw, hintH), Theme.Muted, TF);
        }
    }

    // one row on the Timers page: picture, name, little tags, icon buttons, on/off switch - all drawn by hand
    class TimerCard : Control
    {
        public class Chip { public string Text; public Color Fore; public Bitmap Icon; }
        public class Btn
        {
            public string Glyph, Fallback, Tip;
            public Action Click;
            public bool Active = true;   // e.g. sound on
            public bool Danger;
            public Rectangle Box;
        }

        public Bitmap Picture;
        public string Title = "", Tag = "";
        public readonly List<Chip> Chips = new List<Chip>();
        public readonly List<Btn> Buttons = new List<Btn>();
        public bool HasSwitch, SwitchOn = true;
        public string SwitchTip = "On / off";
        public Action<bool> Switched;
        public bool Dim;

        readonly ToolTip tip = new ToolTip();
        Btn hot;
        bool hotSwitch, hover;
        Rectangle switchBox;

        public TimerCard()
        {
            Size = new Size(690, 66);
            Margin = new Padding(0, 0, 0, 8);
            Cursor = Cursors.Default;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            tip.InitialDelay = 300;
        }

        public Btn AddButton(string glyph, string fallback, string tipText, Action click)
        {
            Btn b = new Btn(); b.Glyph = glyph; b.Fallback = fallback; b.Tip = tipText; b.Click = click;
            Buttons.Add(b);
            return b;
        }

        public void AddChip(string text, Color fore, Bitmap icon)
        {
            Chip c = new Chip(); c.Text = text; c.Fore = fore; c.Icon = icon;
            Chips.Add(c);
        }

        void Layout2()
        {
            int x = Width - 14;
            if (HasSwitch) { switchBox = new Rectangle(x - 44, (Height - 22) / 2, 44, 22); x -= 44 + 14; }
            else switchBox = Rectangle.Empty;
            for (int i = Buttons.Count - 1; i >= 0; i--)
            {
                Buttons[i].Box = new Rectangle(x - 34, (Height - 34) / 2, 34, 34);
                x -= 34 + 4;
            }
        }

        int TextRight()
        {
            Layout2();
            int r = Width - 14;
            if (Buttons.Count > 0) r = Buttons[0].Box.X;
            else if (HasSwitch) r = switchBox.X;
            return r - 12;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Layout2();

            // card
            using (GraphicsPath p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 10))
            {
                using (SolidBrush b = new SolidBrush(hover ? Theme.CardHover : Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }

            // picture on a dark tile
            Rectangle tile = new Rectangle(12, (Height - 44) / 2, 44, 44);
            using (GraphicsPath tp = Theme.Round(tile, 8))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(22, 22, 26))) g.FillPath(tb, tp);
            if (Picture != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int sz = Picture.Width <= 40 && Picture.Height <= 40 ? 32 : 40;
                g.DrawImage(Picture, new Rectangle(tile.X + (44 - sz) / 2, tile.Y + (44 - sz) / 2, sz, sz));
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }
            else if (Theme.IconFont.Length > 0)
                using (Font f = new Font(Theme.IconFont, 14f))
                    TextRenderer.DrawText(g, "\uE916", f, tile, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int tx = 70, right = TextRight();
            TextFormatFlags one = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;

            // title + small tag (e.g. "OFF")
            using (Font tf = Theme.F(10.5f, FontStyle.Bold))
            {
                int tagW = 0;
                if (Tag.Length > 0) tagW = TextRenderer.MeasureText(Tag, Theme.F(7.5f, FontStyle.Bold)).Width + 14;
                int maxTitle = Math.Max(40, right - tx - tagW);
                Size ts = TextRenderer.MeasureText(g, Title, tf, new Size(maxTitle, 24), one);
                int tw = Math.Min(maxTitle, ts.Width);
                TextRenderer.DrawText(g, Title, tf, new Rectangle(tx, 8, tw, 24), Dim ? Theme.Muted : Theme.Text, one);
                if (Tag.Length > 0)
                {
                    Rectangle tr = new Rectangle(tx + tw + 6, 12, tagW - 6, 17);
                    using (GraphicsPath tp = Theme.Round(tr, 8))
                    using (SolidBrush tb = new SolidBrush(Theme.Border)) g.FillPath(tb, tp);
                    TextRenderer.DrawText(g, Tag, Theme.F(7.5f, FontStyle.Bold), tr, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            // chips
            int cx = tx, cy = 36;
            using (Font cf = Theme.F(8.5f))
            {
                for (int i = 0; i < Chips.Count; i++)
                {
                    Chip c = Chips[i];
                    int iw = c.Icon != null ? 18 : 0;
                    int w = TextRenderer.MeasureText(c.Text, cf).Width + 12 + iw;
                    int left = Chips.Count - i - 1;
                    int reserve = left > 0 ? 34 : 0;
                    if (cx + w > right - reserve)
                    {
                        int room = right - cx;
                        if (room > 60 && left == 0) w = room; // last one: cut with ...
                        else
                        {
                            string more = "+" + (Chips.Count - i);
                            Rectangle mr = new Rectangle(cx, cy, TextRenderer.MeasureText(more, cf).Width + 10, 20);
                            TextRenderer.DrawText(g, more, cf, mr, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                            break;
                        }
                    }
                    Rectangle r = new Rectangle(cx, cy, w, 20);
                    using (GraphicsPath cp = Theme.Round(r, 10))
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(Dim ? 30 : 44, 44, 52))) g.FillPath(cb, cp);
                    if (c.Icon != null)
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(c.Icon, new Rectangle(r.X + 4, r.Y + 2, 16, 16));
                    }
                    TextRenderer.DrawText(g, c.Text, cf, new Rectangle(r.X + 6 + iw, r.Y, r.Width - 10 - iw, r.Height), Dim ? Theme.Muted : c.Fore, one);
                    cx += w + 6;
                }
            }

            // icon buttons
            foreach (Btn b in Buttons)
            {
                bool h = b == hot;
                if (h)
                    using (GraphicsPath bp = Theme.Round(b.Box, 8))
                    using (SolidBrush bb = new SolidBrush(b.Danger ? Color.FromArgb(70, 230, 85, 75) : Theme.Border)) g.FillPath(bb, bp);
                Color fc = !b.Active ? Color.FromArgb(110, 110, 120) : h && b.Danger ? Theme.Red : Theme.Text;
                if (Theme.IconFont.Length > 0)
                    using (Font f = new Font(Theme.IconFont, 11f))
                        TextRenderer.DrawText(g, b.Glyph, f, b.Box, fc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                else
                    TextRenderer.DrawText(g, b.Fallback, Theme.F(9f, FontStyle.Bold), b.Box, fc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            // on/off switch
            if (HasSwitch)
            {
                using (GraphicsPath sp = Theme.Round(switchBox, 11))
                using (SolidBrush sb = new SolidBrush(SwitchOn ? Theme.Accent : Theme.Border)) g.FillPath(sb, sp);
                int kx = SwitchOn ? switchBox.Right - 19 : switchBox.X + 3;
                using (SolidBrush kb = new SolidBrush(Color.White)) g.FillEllipse(kb, kx, switchBox.Y + 3, 16, 16);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Btn now = null;
            foreach (Btn b in Buttons) if (b.Box.Contains(e.Location)) now = b;
            bool sw = HasSwitch && switchBox.Contains(e.Location);
            if (now != hot || sw != hotSwitch)
            {
                hot = now; hotSwitch = sw;
                Cursor = hot != null || sw ? Cursors.Hand : Cursors.Default;
                tip.SetToolTip(this, hot != null ? hot.Tip : sw ? SwitchTip : null);
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; hot = null; hotSwitch = false; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (HasSwitch && switchBox.Contains(e.Location))
            {
                SwitchOn = !SwitchOn;
                Invalidate();
                if (Switched != null) Switched(SwitchOn);
                return;
            }
            foreach (Btn b in Buttons)
                if (b.Box.Contains(e.Location) && b.Click != null) { b.Click(); return; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }

    // dark slider
    class Slider : Control
    {
        public int Min = 0, Max = 100;
        int val;
        bool drag;
        public event EventHandler ValueChanged;

        public Slider(int min, int max, int value)
        {
            Min = min; Max = max; val = value;
            Size = new Size(360, 30);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(Min, Math.Min(Max, value));
                if (v == val) return;
                val = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x0 = 9, x1 = Width - 9, y = Height / 2f;
            float f = Max > Min ? (float)(val - Min) / (Max - Min) : 0;
            float kx = x0 + (x1 - x0) * f;
            using (Pen bg = new Pen(Theme.Border, 4)) g.DrawLine(bg, x0, y, x1, y);
            using (Pen fg = new Pen(Theme.Accent, 4)) g.DrawLine(fg, x0, y, kx, y);
            using (SolidBrush k = new SolidBrush(Color.White)) g.FillEllipse(k, kx - 8, y - 8, 16, 16);
        }

        void SetFromMouse(int mx)
        {
            float f = (mx - 9f) / Math.Max(1, Width - 18f);
            Value = Min + (int)Math.Round(f * (Max - Min));
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); drag = true; SetFromMouse(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (drag) SetFromMouse(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; }
    }

    // sidebar entry
    // a section title you can click to open / close what's below it
    class FoldHeader : Control
    {
        public bool Open;
        bool hover;
        public FoldHeader(string text, bool open)
        {
            Text = text; Open = open;
            Size = new Size(660, 38);
            Margin = new Padding(0, 6, 0, 0);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 2, Width - 1, Height - 5), 8))
            using (SolidBrush b = new SolidBrush(hover ? Theme.CardHover : Theme.Card))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, Open ? "\u25BE" : "\u25B8", Theme.F(11f), new Point(12, 9), Theme.Accent);
            TextRenderer.DrawText(g, Text, Theme.F(11f, FontStyle.Bold), new Point(32, 9), Theme.Text, TextFormatFlags.NoPrefix);
        }
    }

    // a big button on the Home page: title and one line about it
    class HomeTile : Control
    {
        readonly string line;
        bool hover;
        public HomeTile(string title, string line)
        {
            Text = title; this.line = line;
            Size = new Size(214, 76);
            Margin = new Padding(0, 0, 10, 10);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), 10))
            {
                using (SolidBrush b = new SolidBrush(hover ? Theme.CardHover : Theme.Card)) g.FillPath(b, p);
                using (Pen pn = new Pen(hover ? Theme.Accent : Theme.Border)) g.DrawPath(pn, p);
            }
            TextRenderer.DrawText(g, Text, Theme.F(10.5f, FontStyle.Bold), new Point(14, 12), Theme.Text, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, line, Theme.F(8.5f), new Rectangle(14, 36, Width - 24, Height - 40), Theme.Muted, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }

    class NavItem : Control
    {
        public readonly string Glyph, Key;
        public bool Selected;
        bool hover;

        public NavItem(string glyph, string text, string key)
        {
            Glyph = glyph; Text = text; Key = key;
            Size = new Size(200, 44);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Side);
            if (Selected || hover)
                using (GraphicsPath p = Theme.Round(new RectangleF(8, 4, Width - 16, Height - 8), 8))
                using (SolidBrush b = new SolidBrush(Selected ? Color.FromArgb(48, 242, 140, 40) : Theme.Card))
                    g.FillPath(b, p);
            if (Selected)
                using (SolidBrush a = new SolidBrush(Theme.Accent)) g.FillRectangle(a, 8, 12, 3, Height - 24);
            Color c = Selected ? Theme.Accent : Theme.Text;
            if (Theme.IconFont.Length > 0)
                using (Font icf = new Font(Theme.IconFont, 12f))
                    TextRenderer.DrawText(g, Glyph, icf, new Rectangle(20, 0, 24, Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Text, Theme.F(10f, Selected ? FontStyle.Bold : FontStyle.Regular), new Rectangle(52, 0, Width - 56, Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    partial class App
    {
        MainForm mainForm;
        string lastInput = "nothing yet";

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);

        void OpenMain(string page)
        {
            if (mainForm == null || mainForm.IsDisposed)
            {
                // the settings window is laid out in plain pixels: Windows scales it as a whole for your display scaling,
                // with sharp text (GDI scaling) - so nothing overlaps or gets cut off at 125 / 150 / 200 %
                IntPtr old = IntPtr.Zero;
                try { old = SetThreadDpiAwarenessContext(new IntPtr(-5)); } catch { }
                try
                {
                    mainForm = new MainForm(this);
                    Remember(mainForm, "main2", true);
                    IntPtr h = mainForm.Handle;
                }
                finally { if (old != IntPtr.Zero) try { SetThreadDpiAwarenessContext(old); } catch { } }
            }
            mainForm.ShowPage(page ?? "home");
            if (!mainForm.Visible) mainForm.Show();
            if (mainForm.WindowState == FormWindowState.Minimized) mainForm.WindowState = FormWindowState.Normal;
            mainForm.Activate();
        }

        public IntPtr TibiaHandle { get { return tibiaHwnd; } }

        void RefreshMain()
        {
            if (mainForm != null && !mainForm.IsDisposed) mainForm.RefreshPage();
        }

        // key-only timer: no slot, started by its key; box shows near the top of Tibia
        void AddKeyOnly(IWin32Window owner)
        {
            Zone z = new Zone();
            z.KeyOnly = true;
            z.OnClick = false;
            z.Name = "";
            z.W = 32; z.H = 32;
            Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
            Size cs = c.IsEmpty ? new Size(1280, 720) : c.Size;
            z.RefW = cs.Width; z.RefH = cs.Height;
            int n = 0;
            foreach (Zone o in settings.Zones) if (o.KeyOnly) n++;
            z.X = cs.Width / 2 - 60; z.Y = 60 + n * 40;
            z.CustomPos = true;
            using (ZoneDialog d = new ZoneDialog(z, null, true, null))
            {
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                if (z.Key == Keys.None)
                {
                    MessageBox.Show(owner, "A key-only timer needs a key - use 'Set key...'.", "TibiaTimers");
                    return;
                }
                LearnedIcon li = IconStore.Find(z.Name);
                if (li != null) z.Icon = li.File;
                settings.Zones.Add(z);
                settings.Save();
            }
            FetchWikiPictures(false);
        }

        void EditZone(Zone z, IWin32Window owner)
        {
            Bitmap icon = IconStore.LoadImage(z.Icon);
            try
            {
                Zone copy = z.Clone();
                using (ZoneDialog d = new ZoneDialog(copy, icon, false, null))
                {
                    if (d.ShowDialog(owner) != DialogResult.OK) return;
                    int i = settings.Zones.IndexOf(z);
                    if (i < 0) return;
                    if (d.DeleteRequested) settings.Zones.RemoveAt(i);
                    else settings.Zones[i] = copy;
                    settings.Save();
                    RefreshBoxes();
                }
            }
            finally { if (icon != null) icon.Dispose(); }
        }

        // ======================================================================
        class MainForm : Form
        {
            readonly App app;
            readonly Panel content;
            readonly Label pageTitle, tibiaStatus, inputStatus;
            readonly List<NavItem> nav = new List<NavItem>();
            readonly System.Windows.Forms.Timer statusTimer;
            string page = "home";
            bool keepScroll = true;

            public MainForm(App app)
            {
                this.app = app;
                Text = "TibiaTimers";
                Icon = App.MakeIcon();
                StartPosition = FormStartPosition.CenterScreen;
                BackColor = Theme.Bg;
                ForeColor = Theme.Text;
                Font = Theme.F(9.5f);
                AutoScaleMode = AutoScaleMode.Dpi;
                Size = new Size(1000, 720);
                MinimumSize = new Size(860, 560);

                // ---- sidebar ----
                Panel side = new Panel();
                side.Dock = DockStyle.Left;
                side.Width = 210;
                side.BackColor = Theme.Side;
                Panel logo = new Panel();
                logo.Dock = DockStyle.Top;
                logo.Height = 70;
                logo.BackColor = Theme.Side;
                logo.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Icon ic = App.MakeIcon()) e.Graphics.DrawIcon(ic, new Rectangle(18, 19, 32, 32));
                    int th = TextRenderer.MeasureText("TibiaTimers", Theme.F(13f, FontStyle.Bold)).Height;
                    int vh = TextRenderer.MeasureText("v1", Theme.F(8.5f)).Height;
                    int top = Math.Max(2, (logo.Height - th - vh) / 2);
                    TextRenderer.DrawText(e.Graphics, "TibiaTimers", Theme.F(13f, FontStyle.Bold), new Point(58, top), Theme.Text);
                    TextRenderer.DrawText(e.Graphics, "v" + Updater.CurrentText, Theme.F(8.5f), new Point(60, top + th), Theme.Muted);
                };
                FlowLayoutPanel navPanel = new FlowLayoutPanel();
                navPanel.Dock = DockStyle.Fill;
                navPanel.FlowDirection = FlowDirection.TopDown;
                navPanel.WrapContents = false;
                navPanel.AutoScroll = true;   // small window: the lower pages stay reachable
                navPanel.BackColor = Theme.Side;
                navPanel.Padding = new Padding(0, 6, 0, 0);
                // few places, grouped by what you want to do
                AddNav(navPanel, "\uE80F", "Home", "home");
                AddNavHeader(navPanel, "ON TIBIA");
                AddNav(navPanel, "\uE916", "Timers", "timers");
                AddNav(navPanel, "\uE823", "Quick timers", "quick");
                AddNav(navPanel, "\uE787", "Bookings", "bookings");
                AddNav(navPanel, "\uE91B", "Pictures & areas", "pictures");
                AddNav(navPanel, "\uE8D6", "Music", "music");
                AddNavHeader(navPanel, "SETTINGS");
                AddNav(navPanel, "\uE790", "Look & sound", "look");
                AddNav(navPanel, "\uE765", "Hotkeys", "hotkeys");
                AddNav(navPanel, "\uE714", "Streaming (OBS)", "obs");
                AddNav(navPanel, "\uE713", "App & help", "app");
                side.Controls.Add(navPanel);
                side.Controls.Add(logo);

                // ---- header ----
                Panel header = new Panel();
                header.Dock = DockStyle.Top;
                header.Height = 74;
                header.BackColor = Theme.Bg;
                header.Padding = new Padding(28, 18, 20, 0);
                pageTitle = new Label();
                pageTitle.AutoSize = true;
                pageTitle.Font = Theme.F(17f, FontStyle.Bold);
                pageTitle.UseMnemonic = false;
                pageTitle.ForeColor = Theme.Text;
                pageTitle.Location = new Point(28, 18);
                tibiaStatus = new Label();
                tibiaStatus.AutoSize = true;
                tibiaStatus.Font = Theme.F(9f);
                tibiaStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                inputStatus = new Label();
                inputStatus.AutoSize = true;
                inputStatus.Font = Theme.F(9f);
                inputStatus.ForeColor = Theme.Muted;
                inputStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                header.Controls.Add(pageTitle);
                header.Controls.Add(tibiaStatus);
                header.Controls.Add(inputStatus);
                header.Resize += (s, e) => PlaceStatus(header);

                content = new StillPanel();
                content.Dock = DockStyle.Fill;
                content.AutoScroll = true;
                content.BackColor = Theme.Bg;
                content.Padding = new Padding(28, 4, 28, 20);

                Controls.Add(content);
                Controls.Add(header);
                Controls.Add(side);

                statusTimer = new System.Windows.Forms.Timer();
                statusTimer.Interval = 400;
                statusTimer.Tick += (s, e) => { UpdateStatus(); PlaceStatus(header); };
                statusTimer.Start();
                UpdateStatus();
                FormClosed += (s, e) => statusTimer.Stop();
            }

            void PlaceStatus(Panel header)
            {
                tibiaStatus.Location = new Point(header.Width - tibiaStatus.Width - 24, 16);
                inputStatus.Location = new Point(header.Width - inputStatus.Width - 24, 38);
            }

            void UpdateStatus()
            {
                Rectangle c = TibiaWindow.ClientArea(app.tibiaHwnd);
                if (!c.IsEmpty)
                {
                    tibiaStatus.Text = "\u25CF  Tibia found" + (app.lastCharacter != null ? " - " + app.lastCharacter : "");
                    tibiaStatus.ForeColor = Theme.Green;
                }
                else
                {
                    tibiaStatus.Text = "\u25CF  Waiting for Tibia (click into it once)";
                    tibiaStatus.ForeColor = Theme.Muted;
                }
                inputStatus.Text = "Last noticed: " + app.lastInput + "   \u00B7   running: " + app.running.Count;
            }

            void AddNavHeader(FlowLayoutPanel p, string text)
            {
                Label l = new Label();
                l.Text = text; l.AutoSize = false; l.Size = new Size(200, 28);
                l.ForeColor = Theme.Muted; l.Font = Theme.F(8f, FontStyle.Bold);
                l.Padding = new Padding(20, 10, 0, 0); l.Margin = new Padding(0);
                p.Controls.Add(l);
            }

            void AddNav(FlowLayoutPanel p, string glyph, string text, string key)
            {
                NavItem n = new NavItem(glyph, text, key);
                n.Margin = new Padding(0);
                n.Click += (s, e) => ShowPage(key);
                nav.Add(n);
                p.Controls.Add(n);
            }

            public void ShowPage(string key)
            {
                if (key == "behaviour" || key == "profiles") key = "timers";
                else if (key == "sounds") key = "look";
                else if (key == "help") key = "app";
                if (key != page) keepScroll = false;   // another page: start at its top
                page = key;
                foreach (NavItem n in nav) { n.Selected = n.Key == key; n.Invalidate(); }
                RefreshPage();
            }

            public void RefreshPage()
            {
                int scroll = keepScroll ? -content.AutoScrollPosition.Y : 0;
                keepScroll = true;
                content.AutoScrollPosition = new Point(0, 0);   // (otherwise the new page lands shifted down by the old scroll)
                content.SuspendLayout();
                foreach (Control c in content.Controls) c.Dispose();
                content.Controls.Clear();
                FlowLayoutPanel f = new FlowLayoutPanel();
                f.FlowDirection = FlowDirection.TopDown;
                f.WrapContents = false;
                f.AutoSize = true;
                f.BackColor = Theme.Bg;
                f.Location = new Point(28, 4);
                switch (page)
                {
                    case "home": pageTitle.Text = "Home"; BuildHome(f); break;
                    case "look": pageTitle.Text = "Look & sound"; BuildLook(f); f.Controls.Add(Section("Sounds")); BuildSounds(f); break;
                    case "obs": pageTitle.Text = "Streaming (OBS)"; BuildObs(f); break;
                    case "bookings": pageTitle.Text = "Booked spawns"; BuildBookings(f); break;
                    case "music": pageTitle.Text = "Music"; BuildMusic(f); break;
                    case "quick": pageTitle.Text = "Quick timers"; BuildQuick(f); break;
                    case "hotkeys": pageTitle.Text = "Hotkeys"; BuildHotkeys(f); break;
                    case "pictures": pageTitle.Text = "Pictures & areas"; BuildPictures(f); break;
                    case "app": pageTitle.Text = "App & help"; BuildApp(f); f.Controls.Add(Section("How to use")); BuildHelp(f); break;
                    default:
                        pageTitle.Text = "Timers";
                        BuildTimers(f);
                        f.Controls.Add(Section("Behaviour")); BuildBehaviour(f);
                        f.Controls.Add(Section("Profiles")); BuildProfiles(f);
                        break;
                }
                Fold(f, page);
                NoMnemonics(f);
                content.Controls.Add(f);
                content.ResumeLayout();
                content.PerformLayout();
                // back to where you were (also once more after Windows is done laying it out)
                content.AutoScrollPosition = new Point(0, scroll);
                if (IsHandleCreated)   // (not while the window is still being made - that crashed v1.25.6 on start)
                    BeginInvoke((Action)(() => { try { content.AutoScrollPosition = new Point(0, scroll); } catch { } }));
            }

            static void NoMnemonics(Control c)
            {
                Label l = c as Label;
                if (l != null) l.UseMnemonic = false;
                ButtonBase b = c as ButtonBase;
                if (b != null) b.UseMnemonic = false;
                foreach (Control k in c.Controls) NoMnemonics(k);
            }

            // ---------- folding: every section is a header you can open / close (remembered) ----------
            // the page starts with what you need most; the rest is one click away instead of one long list
            void Fold(FlowLayoutPanel f, string pg)
            {
                List<Control> all = new List<Control>();
                foreach (Control c in f.Controls) all.Add(c);
                int sections = 0;
                foreach (Control c in all) if ("section".Equals(c.Tag)) sections++;
                if (sections < 2) return;   // short page: nothing to fold
                f.Controls.Clear();
                FlowLayoutPanel body = null;
                int index = 0;
                foreach (Control c in all)
                {
                    if ("section".Equals(c.Tag))
                    {
                        string title = c.Text;
                        int dot = title.IndexOf(" \u00B7");
                        string key = pg + "/" + (dot > 0 ? title.Substring(0, dot) : title).Trim();
                        bool open;
                        if (!app.settings.Folds.TryGetValue(key, out open)) open = index < 2;   // the first two open
                        index++;
                        FlowLayoutPanel b = new FlowLayoutPanel();
                        b.FlowDirection = FlowDirection.TopDown; b.WrapContents = false; b.AutoSize = true;
                        b.BackColor = Theme.Bg; b.Margin = new Padding(14, 0, 0, 4);
                        b.Visible = open;
                        FoldHeader h = new FoldHeader(title, open);
                        h.Click += (s, e) =>
                        {
                            h.Open = !h.Open; h.Invalidate();
                            b.Visible = h.Open;
                            app.settings.Folds[key] = h.Open; app.settings.Save();
                        };
                        f.Controls.Add(h);
                        f.Controls.Add(b);
                        body = b;
                        continue;
                    }
                    if (body != null) body.Controls.Add(c); else f.Controls.Add(c);
                }
                // a title with nothing under it (the part below starts with its own titles) isn't shown
                for (int i = f.Controls.Count - 2; i >= 0; i--)
                    if (f.Controls[i] is FoldHeader && f.Controls[i + 1] is FlowLayoutPanel && f.Controls[i + 1].Controls.Count == 0)
                    {
                        Control h = f.Controls[i], b = f.Controls[i + 1];
                        f.Controls.Remove(b); f.Controls.Remove(h); b.Dispose(); h.Dispose();
                    }
            }

            // ---------- Home: the important switches and a door to everything ----------
            void BuildHome(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                string ch = TibiaWindow.Character(app.TibiaHandle);
                Label who = new Label();
                who.AutoSize = true; who.Font = Theme.F(13f, FontStyle.Bold); who.ForeColor = Theme.Text; who.Margin = new Padding(0, 4, 0, 2);
                who.Text = ch != null ? "Playing " + ch : TibiaWindow.IsTibia(app.TibiaHandle) ? "Tibia is open - not logged in" : "Tibia isn't open";
                f.Controls.Add(who);
                f.Controls.Add(Note("Profile: " + st.Active + "  \u00B7  " + st.Zones.Count + " slot" + (st.Zones.Count == 1 ? "" : "s") + " set up"));

                f.Controls.Add(Section("Quick switches"));
                AddToggle(f, "Timers on", st.Enabled, null, v => st.Enabled = v);
                AddToggle(f, "Show while Tibia isn't the active window", st.AlwaysShow, "e.g. Tibia on one screen, something else on the other.", v => st.AlwaysShow = v);
                AddToggle(f, "Slot frames", st.ShowOutlines, null, v => st.ShowOutlines = v);
                AddToggle(f, "Booked spawns", st.BookingsOn, null, v => { st.BookingsOn = v; app.RefreshBookings(true); });
                AddToggle(f, "Music card", st.MusicOn, null, v => st.MusicOn = v);
                AddToggle(f, "Pictures on text buttons", app.Pictures.LabelsOn, null, v => { app.Pictures.LabelsOn = v; app.Pictures.Save(); });
                AddToggle(f, "Hide everything for now", st.HideAll, "Timers keep running.", v => app.SetHideAll(v));

                f.Controls.Add(Section("Do something"));
                FlowLayoutPanel acts = Row();
                FlatBtn a1 = new FlatBtn("\u2795  Set up slots", true); a1.Click += (s, e) => app.OpenSetup();
                FlatBtn a2 = new FlatBtn("Quick timer / raid", false); a2.Click += (s, e) => app.OpenQuick();
                FlatBtn a3 = new FlatBtn("Who booked a spawn?", false); a3.Click += (s, e) => app.OpenSpawnSearch();
                FlatBtn a4 = new FlatBtn("Mark an area", false); a4.Click += (s, e) => app.DrawMark();
                acts.Controls.AddRange(new Control[] { a1, a2, a3, a4 });
                f.Controls.Add(acts);

                f.Controls.Add(Section("Everything else"));
                FlowLayoutPanel tiles = Row();
                tiles.MaximumSize = new Size(700, 0);
                Action<string, string, string> tile = (title, line, key) =>
                {
                    HomeTile t = new HomeTile(title, line);
                    t.Click += (s, e) => ShowPage(key);
                    tiles.Controls.Add(t);
                };
                tile("Timers", "Your slots, trackers, when timers show, profiles", "timers");
                tile("Quick timers", "Raid messages, countdowns, stopwatch", "quick");
                tile("Bookings", "Your booked spawns and who's next", "bookings");
                tile("Pictures & areas", "Pictures on Tibia, text buttons, area markers", "pictures");
                tile("Music", "What's playing, on top of Tibia", "music");
                tile("Look & sound", "How timers look and sound", "look");
                tile("Hotkeys", "All key combinations in one place", "hotkeys");
                tile("Streaming (OBS)", "Everything in your stream, LIVE / REC badge", "obs");
                tile("App & help", "Start with Windows, updates, how it works", "app");
                f.Controls.Add(tiles);
            }

            // ---------- helpers ----------
            static Label Section(string text)
            {
                Label l = new Label();
                l.Text = text;
                l.AutoSize = true;
                l.Font = Theme.F(11.5f, FontStyle.Bold);
                l.ForeColor = Theme.Text;
                l.Margin = new Padding(0, 16, 0, 6);
                l.Tag = "section";
                return l;
            }

            static Label Note(string text)
            {
                Label l = new Label();
                l.Text = text;
                l.AutoSize = true;
                l.MaximumSize = new Size(640, 0);
                l.ForeColor = Theme.Muted;
                l.Margin = new Padding(0, 0, 0, 10);
                return l;
            }

            static FlowLayoutPanel Row()
            {
                FlowLayoutPanel r = new FlowLayoutPanel();
                r.AutoSize = true;
                r.WrapContents = true;
                r.MaximumSize = new Size(680, 0);
                r.BackColor = Theme.Bg;
                r.Margin = new Padding(0, 2, 0, 4);
                return r;
            }

            Toggle AddToggle(FlowLayoutPanel f, string text, bool on, string hint, Action<bool> set)
            {
                Toggle t = new Toggle(text, on, hint);
                t.CheckedChanged += (s, e) => { set(t.Checked); app.settings.Save(); };
                f.Controls.Add(t);
                return t;
            }

            // ---------- Timers ----------
            void BuildTimers(FlowLayoutPanel f)
            {
                f.Controls.Add(Note("Take a screenshot in Tibia (End), then set up your slots on it. Clicking a slot or pressing its hotkey in Tibia starts its timer."));
                FlowLayoutPanel r = Row();
                FlatBtn setup = new FlatBtn("\u2795  Set up slots", true);
                setup.Click += (s, e) => app.OpenSetup();
                FlatBtn pick = new FlatBtn("Pick a screenshot...", false);
                pick.Click += (s, e) => app.OpenSetupPick();
                FlatBtn keyOnly = new FlatBtn("Key-only timer", false);
                keyOnly.Click += (s, e) => { app.AddKeyOnly(this); RefreshPage(); };
                FlatBtn track = new FlatBtn("Track a spell / item", false);
                track.Click += (s, e) =>
                {
                    string n = InputForm.Ask("Track a spell / item",
                        "Name or spell words, e.g. \"exori gran ico\" or \"Bullseye Potion\".\n\n" +
                        "A box stays on screen and shows the cooldown whenever you use it through a slot, hotkey or multi action set up here. 0:00 = ready.",
                        "", app.TrackSuggestions());
                    if (n.Trim().Length == 0) return;
                    app.AddTracker(n);
                    RefreshPage();
                };
                r.Controls.Add(setup); r.Controls.Add(pick); r.Controls.Add(keyOnly); r.Controls.Add(track);
                f.Controls.Add(r);

                List<Extra> trackers = app.settings.Extras.FindAll(x => x.Track);
                if (trackers.Count > 0)
                {
                    f.Controls.Add(Section("Tracked spells / items  \u00B7  " + trackers.Count));
                    foreach (Extra tx in trackers) f.Controls.Add(TrackerRow(tx));
                }

                List<Zone> zones = app.settings.Zones;
                f.Controls.Add(Section("Your slots  \u00B7  " + zones.Count + "   (profile: " + app.settings.Active + ")"));
                if (zones.Count == 0)
                {
                    f.Controls.Add(Note("No timers yet. Press 'Set up slots' above."));
                    return;
                }
                foreach (Zone z in zones) f.Controls.Add(TimerRow(z));
            }

            static string TimeShort(int sec)
            {
                if (sec <= 0) return "?";
                return Zone.TimeText(sec);
            }

            // the hotkey as Tibia shows it: F7, SF7 (Shift), CF7 (Ctrl), AF7 (Alt)
            static string KeyShort(Zone z)
            {
                if (z.Key == Keys.None) return "";
                string k = z.Key.ToString();
                if (k.StartsWith("D") && k.Length == 2) k = k.Substring(1);
                if (k == "Next") k = "PgDn"; else if (k == "Prior") k = "PgUp";
                string m = "";
                if ((z.Mods & Keys.Control) != 0) m += "C";
                if ((z.Mods & Keys.Shift) != 0) m += "S";
                if ((z.Mods & Keys.Alt) != 0) m += "A";
                return m + k;
            }

            TimerCard.Btn SoundButton(TimerCard c, List<string> keys)
            {
                bool muted = keys.Count > 0 && keys.TrueForAll(k => app.IsMuted(k));
                TimerCard.Btn b = c.AddButton(muted ? "\uE74F" : "\uE767", muted ? "x" : "\u266A", muted ? "Sound off - click to turn on" : "Sound on - click to turn off", null);
                b.Active = !muted;
                b.Click = () =>
                {
                    bool now = !keys.TrueForAll(k => app.IsMuted(k));
                    foreach (string k in keys) app.SetMuted(k, now);
                    b.Active = !now;
                    b.Glyph = now ? "\uE74F" : "\uE767";
                    b.Fallback = now ? "x" : "\u266A";
                    b.Tip = now ? "Sound off - click to turn on" : "Sound on - click to turn off";
                    c.Invalidate();
                };
                return b;
            }

            // time chip: your own time marked "yours"
            void TimeChip(TimerCard c, string name, int normal)
            {
                bool own = app.HasOwnTime(name);
                c.AddChip(TimeShort(app.Secs(name, normal)) + (own ? "  \u2022 yours" : ""), own ? Theme.AccentHover : Theme.Accent, null);
            }

            Control TrackerRow(Extra ex)
            {
                TimerCard c = new TimerCard();
                DbEntry de = GameDb.Find(ex.Name);
                int normal = app.KnownTime(ex.Name);
                c.Picture = Wiki.CachedImage(ex.Name);
                if (c.Picture == null)
                {
                    Zone kz = app.KnownZone(ex.Name); // e.g. Rotworm Stew: the picture from your slot
                    if (kz != null) c.Picture = IconStore.DisplayImage(kz);
                }
                c.Title = ex.Name;
                c.Dim = ex.Off;
                if (ex.Off) c.Tag = "OFF";
                bool covered = false; // used by any slot / hotkey / multi action?
                string k = Extra.Canon(ex.Name);
                foreach (Zone z in app.settings.Zones)
                {
                    if (!z.Multi && Extra.Canon(z.Name) == k) covered = true;
                    if (z.Multi) foreach (Zone.MultiAction a in z.ActionList) if (Extra.Canon(a.Name) == k) covered = true;
                }
                if (normal > 0 || app.HasOwnTime(ex.Name)) TimeChip(c, ex.Name, normal);
                else c.AddChip("set a time (clock button)", Theme.Red, null);
                if (de != null && de.Words.Length > 0) c.AddChip(de.Words, Theme.Text, null);
                c.AddChip(ex.Always ? "always on screen" : "only on cooldown", Theme.Muted, null);
                if (!covered) c.AddChip("not on any slot / hotkey - can't start", Theme.Red, null);

                c.AddButton("\uE823", "T", "Change cooldown time (e.g. with an upgrade)", () => { app.AskOwnTime(ex.Name, normal, this); RefreshPage(); });
                TimerCard.Btn pin = c.AddButton(ex.Always ? "\uE718" : "\uE77A", "P",
                    ex.Always ? "Always on screen (0:00 when ready) - click: only while on cooldown" : "Only while on cooldown - click: always on screen", null);
                pin.Active = ex.Always;
                pin.Click = () => { ex.Always = !ex.Always; app.settings.Save(); RefreshPage(); };
                SoundButton(c, new List<string> { k });
                TimerCard.Btn del = c.AddButton("\uE74D", "X", "Remove this tracker", () =>
                {
                    app.settings.Extras.Remove(ex); app.settings.Save(); RefreshPage();
                });
                del.Danger = true;
                c.HasSwitch = true;
                c.SwitchOn = !ex.Off;
                c.SwitchTip = "On / off. Off: no box at all until you switch it on again.";
                c.Switched = v =>
                {
                    ex.Off = !v; app.settings.Save();
                    c.Dim = ex.Off; c.Tag = ex.Off ? "OFF" : ""; c.Invalidate();
                };
                c.Disposed += (s, e) => { if (c.Picture != null) c.Picture.Dispose(); };
                return c;
            }

            Control TimerRow(Zone z)
            {
                TimerCard c = new TimerCard();
                c.Picture = z.Multi ? null : IconStore.DisplayImage(z);
                c.Title = z.Name.Length > 0 ? z.Name : (z.Multi ? "Multi action" : "(no name)");
                c.Dim = z.Disabled;
                if (z.Disabled) c.Tag = "OFF";

                string key = KeyShort(z);
                List<string> keys = new List<string>();
                List<Bitmap> pics = new List<Bitmap>();
                if (z.Multi)
                {
                    List<Zone.MultiAction> acts = z.ActionList;
                    if (acts.Count > 0)
                    {
                        Bitmap first = Wiki.CachedImage(acts[0].Name);
                        c.Picture = first;
                        if (z.Name.Length == 0) c.Title = "Multi action";
                    }
                    if (key.Length > 0) c.AddChip(key, Theme.Text, null);
                    else if (z.OnClick) c.AddChip("click", Theme.Text, null);
                    for (int i = 0; i < acts.Count; i++)
                    {
                        Bitmap ic = Wiki.CachedImage(acts[i].Name);
                        if (ic != null) pics.Add(ic);
                        bool own = app.HasOwnTime(acts[i].Name);
                        c.AddChip((i + 1) + ". " + acts[i].Name + "  " + TimeShort(app.Secs(acts[i].Name, acts[i].Seconds)) + (own ? " \u2022" : ""), own ? Theme.AccentHover : Theme.Text, ic);
                        keys.Add(Extra.Canon(acts[i].Name));
                    }
                    if (acts.Count == 0) c.AddChip("no actions yet - press Edit", Theme.Red, null);
                }
                else
                {
                    TimeChip(c, z.ItemKey, z.Seconds);
                    if (key.Length > 0) c.AddChip(key, Theme.Text, null);
                    if (!z.KeyOnly && z.OnClick) c.AddChip("click", Theme.Text, null);
                    if (key.Length == 0 && !z.OnClick) c.AddChip("no trigger", Theme.Red, null);
                    c.AddChip(z.IsSpell ? "Spell" : "Item", Theme.Muted, null);
                    if (z.KeyOnly) c.AddChip("key only", Theme.Muted, null);
                    if (z.WarnSec > 0) c.AddChip("warns " + z.WarnSec + "s before", Theme.Muted, null);
                    keys.Add(Extra.Canon(z.ItemKey));
                }

                c.AddButton("\uE823", "T", "Change cooldown time (e.g. with an upgrade)", () =>
                {
                    if (!z.Multi) { app.AskOwnTime(z.ItemKey, z.Seconds, this); RefreshPage(); return; }
                    ContextMenuStrip cm = new ContextMenuStrip();
                    foreach (Zone.MultiAction ma in z.ActionList)
                    {
                        Zone.MultiAction a = ma;
                        cm.Items.Add(a.Name + "  (" + TimeShort(app.Secs(a.Name, a.Seconds)) + ")", null, (s, e) => { app.AskOwnTime(a.Name, a.Seconds, this); RefreshPage(); });
                    }
                    if (cm.Items.Count > 0) cm.Show(Cursor.Position);
                });
                SoundButton(c, keys);
                c.AddButton("\uE768", ">", "Test: start this timer now", () => { app.Trigger(z); app.lastInput = "Test: " + c.Title; });
                c.AddButton("\uE70F", "E", "Edit", () => { app.EditZone(z, this); RefreshPage(); });
                TimerCard.Btn del = c.AddButton("\uE74D", "X", "Delete", () =>
                {
                    if (MessageBox.Show(this, "Delete \"" + c.Title + "\"?", "TibiaTimers", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    app.settings.Zones.Remove(z);
                    app.settings.Save();
                    app.RefreshBoxes();
                    RefreshPage();
                });
                del.Danger = true;
                c.HasSwitch = true;
                c.SwitchOn = !z.Disabled;
                c.SwitchTip = "On / off. Off: no box of its own, but it still counts for your tracked spells.";
                c.Switched = v =>
                {
                    z.Disabled = !v;
                    app.settings.Save();
                    if (z.Disabled) app.StopGroup(z.ItemKey);
                    c.Dim = z.Disabled;
                    c.Tag = z.Disabled ? "OFF" : "";
                    c.Invalidate();
                };
                c.Disposed += (s, e) =>
                {
                    if (c.Picture != null && !pics.Contains(c.Picture)) c.Picture.Dispose();
                    foreach (Bitmap b in pics) b.Dispose();
                };
                return c;
            }

            // ---------- Appearance ----------
            void BuildLook(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("How the timers look in game. Changes apply right away."));

                f.Controls.Add(Section("Style"));
                FlowLayoutPanel r = Row();
                r.Controls.Add(StyleCard("box", "Compact box", "Icon + time, thin bar"));
                r.Controls.Add(StyleCard("boxbar", "Box + draining bar", "Colour drains to black"));
                r.Controls.Add(StyleCard("bar", "Countdown bar", "Icon + name + time"));
                f.Controls.Add(r);

                f.Controls.Add(Section("Preview"));
                Panel prev = new Panel();
                prev.Size = new Size(660, 70);
                prev.BackColor = Color.FromArgb(46, 60, 40); // grass-ish, like the game behind it
                Zone sz0 = app.settings.Zones.Count > 0 ? app.settings.Zones[0] : null;
                Bitmap sample = sz0 != null ? IconStore.DisplayImage(sz0) : null;
                prev.Paint += (s, e) =>
                {
                    Zone dz = new Zone();
                    dz.Name = sz0 != null ? sz0.Name : "Berserk Potion";
                    dz.Seconds = 600;
                    int h = 34;
                    Size sz = TimerWindow.Measure(h, dz);
                    using (Bitmap bmp = new Bitmap(sz.Width, sz.Height))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                            TimerWindow.Draw(g, sz.Width, sz.Height, sample, dz.Name, "7:42", 0.62, Look.BarColor, Color.White, true, false, TimerWindow.FontFor(h));
                        using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                        {
                            System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                            cm.Matrix33 = Look.Opacity / 100f;
                            ia.SetColorMatrix(cm);
                            e.Graphics.DrawImage(bmp, new Rectangle(20, (prev.Height - sz.Height) / 2, sz.Width, sz.Height), 0, 0, sz.Width, sz.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                };
                prev.Disposed += (s, e) => { if (sample != null) sample.Dispose(); };
                f.Controls.Add(prev);

                f.Controls.Add(Section("Picture shape"));
                FlowLayoutPanel shp = Row();
                foreach (string[] o in new string[][] { new[] { "square", "Square" }, new[] { "round", "Round" }, new[] { "small", "Small" } })
                {
                    string val = o[0];
                    FlatBtn sb = new FlatBtn(o[1], st.IconShape == val);
                    sb.Click += (s, e) => { st.IconShape = val; LookChanged(prev); RefreshPage(); };
                    shp.Controls.Add(sb);
                }
                f.Controls.Add(shp);

                f.Controls.Add(Section("Bar runs out towards"));
                FlowLayoutPanel dr = Row();
                FlatBtn toLeft = new FlatBtn("\u25C0\u25C0  the left", !st.DrainRight);
                toLeft.Click += (s, e) => { st.DrainRight = false; LookChanged(prev); RefreshPage(); };
                FlatBtn toRight = new FlatBtn("the right  \u25B6\u25B6", st.DrainRight);
                toRight.Click += (s, e) => { st.DrainRight = true; LookChanged(prev); RefreshPage(); };
                dr.Controls.Add(toLeft); dr.Controls.Add(toRight);
                f.Controls.Add(dr);

                f.Controls.Add(Section("Bar colour"));
                FlowLayoutPanel cr = Row();
                Color[] swatches = { Color.FromArgb(232, 178, 54), Color.FromArgb(242, 140, 40), Color.FromArgb(230, 70, 60), Color.FromArgb(80, 200, 120),
                                     Color.FromArgb(70, 160, 255), Color.FromArgb(170, 110, 240), Color.FromArgb(240, 240, 240), Color.FromArgb(60, 200, 200) };
                foreach (Color c0 in swatches)
                {
                    Color c = c0;
                    Panel sw = new Panel();
                    sw.Size = new Size(36, 36);
                    sw.Margin = new Padding(0, 0, 8, 8);
                    sw.Cursor = Cursors.Hand;
                    sw.BackColor = c;
                    bool sel = st.BarColor == c.ToArgb();
                    sw.Paint += (s, e) => { if (sel) using (Pen pn = new Pen(Color.White, 3)) e.Graphics.DrawRectangle(pn, 1, 1, sw.Width - 3, sw.Height - 3); };
                    sw.Click += (s, e) => { st.BarColor = c.ToArgb(); LookChanged(prev); RefreshPage(); };
                    cr.Controls.Add(sw);
                }
                FlatBtn custom = new FlatBtn("Custom...", false);
                custom.Click += (s, e) =>
                {
                    using (ColorDialog cd = new ColorDialog())
                    {
                        cd.Color = Color.FromArgb(st.BarColor);
                        cd.FullOpen = true;
                        if (cd.ShowDialog(this) == DialogResult.OK) { st.BarColor = cd.Color.ToArgb(); LookChanged(prev); RefreshPage(); }
                    }
                };
                cr.Controls.Add(custom);
                f.Controls.Add(cr);

                f.Controls.Add(Section("Pictures"));
                AddToggle(f, "Use TibiaWiki pictures", st.WikiImages, "Clean item / spell pictures without the grey slot background. Downloaded once, then kept on your PC.",
                    v => { st.WikiImages = v; LookChanged(prev); if (v) app.FetchWikiPictures(false); });
                FlatBtn dl = new FlatBtn("Download pictures for all timers now", false);
                dl.Click += (s, e) => app.FetchWikiPictures(true);
                f.Controls.Add(dl);

                f.Controls.Add(Section("Show"));
                AddToggle(f, "Item icon", st.ShowIcon, null, v => { st.ShowIcon = v; LookChanged(prev); });
                AddToggle(f, "Name (compact box)", st.ShowName, "The countdown bar always shows the name.", v => { st.ShowName = v; LookChanged(prev); });

                f.Controls.Add(Section("Visibility"));
                Label vl = Note("Timers are " + st.BoxOpacity + "% visible");
                Slider sl = new Slider(10, 100, st.BoxOpacity);
                sl.ValueChanged += (s, e) => { st.BoxOpacity = sl.Value; vl.Text = "Timers are " + sl.Value + "% visible"; app.settings.Save(); app.ApplyLookSettings(); prev.Invalidate(); };
                sl.MouseUp += (s, e) => app.RefreshBoxes();
                f.Controls.Add(sl);
                f.Controls.Add(vl);

                f.Controls.Add(Section("Size & position"));
                f.Controls.Add(Note("In Tibia: hold Ctrl and drag a timer to move it, hold Alt and drag to resize it. Ctrl + right-click a timer for Duplicate / Remove / Keep showing / Pause / Stop."));
            }

            Control StyleCard(string style, string title, string sub)
            {
                Panel c = new Panel();
                c.Size = new Size(212, 70);
                c.Margin = new Padding(0, 0, 12, 0);
                c.Cursor = Cursors.Hand;
                c.BackColor = Theme.Card;
                bool sel = app.settings.Style == style;
                c.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Pen p = new Pen(sel ? Theme.Accent : Theme.Border, sel ? 2.5f : 1f)) g.DrawRectangle(p, 1, 1, c.Width - 3, c.Height - 3);
                    TextRenderer.DrawText(g, title, Theme.F(10.5f, FontStyle.Bold), new Point(16, 14), sel ? Theme.Accent : Theme.Text);
                    TextRenderer.DrawText(g, sub, Theme.F(9f), new Point(16, 40), Theme.Muted);
                };
                c.Click += (s, e) => { app.settings.Style = style; app.settings.Save(); app.ApplyLookSettings(); app.RefreshBoxes(); RefreshPage(); };
                return c;
            }

            void LookChanged(Panel prev)
            {
                app.settings.Save();
                app.ApplyLookSettings();
                app.RefreshBoxes();
                prev.Invalidate();
            }

            // ---------- Behaviour ----------
            void BuildBehaviour(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Section("Timers"));
                AddToggle(f, "Timers on", st.Enabled, "Turn off to ignore all clicks and keys.", v => st.Enabled = v);
                AddToggle(f, "Show item timers", st.ShowItems, null, v => st.ShowItems = v);
                AddToggle(f, "Show spell timers", st.ShowSpells, null, v => st.ShowSpells = v);
                AddToggle(f, "Show timers when Tibia isn't the active window", st.AlwaysShow, null, v => st.AlwaysShow = v);
                AddToggle(f, "Keep every timer at 0:00 until used again", st.KeepAll,
                    "Off: a timer disappears a few seconds after 0:00 (unless you set it per timer with Ctrl + right-click).", v => st.KeepAll = v);

                f.Controls.Add(Section("Only show timers of at least"));
                FlowLayoutPanel mr = Row();
                foreach (int sec0 in new int[] { 0, 5, 10, 30, 60, 120, 300 })
                {
                    int sec = sec0;
                    FlatBtn b = new FlatBtn(sec == 0 ? "Show all" : sec < 60 ? sec + " sec" : (sec / 60) + " min", st.MinSeconds == sec);
                    b.Click += (s, e) => { st.MinSeconds = sec; st.Save(); RefreshPage(); };
                    mr.Controls.Add(b);
                }
                f.Controls.Add(mr);

                f.Controls.Add(Section("Hide all timers"));
                AddToggle(f, "Hide all timers (they keep running)", st.HideAll, null, v => app.SetHideAll(v));
                FlowLayoutPanel hr = Row();
                FlatBtn hk = new FlatBtn("Hotkey: " + (st.HideKey == Keys.None ? "none - click to set" : new KeysConverter().ConvertToString(st.HideKey | st.HideMods)), false);
                hk.Click += (s, e) => { app.PickHideKey(); RefreshPage(); };
                hr.Controls.Add(hk);
                if (st.HideKey != Keys.None)
                {
                    FlatBtn clr = new FlatBtn("Remove hotkey", false);
                    clr.Click += (s, e) => { st.HideKey = Keys.None; st.HideMods = Keys.None; st.Save(); RefreshPage(); };
                    hr.Controls.Add(clr);
                }
                f.Controls.Add(hr);

                f.Controls.Add(Section("Slots & positions"));
                AddToggle(f, "Show slot outlines", st.ShowOutlines, "Shows where TibiaTimers thinks your slots are. They flash green when a click or key is noticed.", v => st.ShowOutlines = v);
                AddToggle(f, "    ... with the slot names under them", st.OutlineNames, "Off: just the frames.", v => { st.OutlineNames = v; st.Save(); });
                AddToggle(f, "Red frame on a slot while its timer waits at 0:00", st.OutlineKept, "For timers you let stay at 0:00 - so you see on the action bar what to use again.", v => { st.OutlineKept = v; st.Save(); });
                AddToggle(f, "    ... and let it blink", st.OutlineBlink, null, v => { st.OutlineBlink = v; st.Save(); });
                AddToggle(f, "    ... flash it big when the timer runs out", st.OutlineBurst, "A thick yellow / red frame flashes fast for 3 seconds - hard to miss from the corner of your eye.", v => { st.OutlineBurst = v; st.Save(); RefreshPage(); });
                if (st.OutlineBurst)
                {
                    FlowLayoutPanel br = Row();
                    br.Margin = new Padding(54, 0, 0, 8);
                    Label bl = new Label(); bl.Text = "Again every"; bl.ForeColor = Theme.Muted; bl.Font = Theme.F(9.5f); bl.AutoSize = true; bl.Margin = new Padding(0, 8, 6, 0);
                    NumericUpDown be = new NumericUpDown(); be.Minimum = 0; be.Maximum = 600; be.Increment = 5; be.Value = Math.Max(0, Math.Min(600, st.OutlineBurstEvery)); be.Width = 64; be.Margin = new Padding(0, 5, 6, 0);
                    be.ValueChanged += (s2, e2) => { st.OutlineBurstEvery = (int)be.Value; st.Save(); };
                    Label bm = new Label(); bm.Text = "seconds while it waits  (0 = only once)"; bm.ForeColor = Theme.Muted; bm.Font = Theme.F(9.5f); bm.AutoSize = true; bm.Margin = new Padding(0, 8, 6, 0);
                    br.Controls.Add(bl); br.Controls.Add(be); br.Controls.Add(bm);
                    f.Controls.Add(br);
                }
                AddToggle(f, "Frames in the OBS overlay too", st.OutlinesInObs, null, v => { st.OutlinesInObs = v; st.Save(); });
                FlowLayoutPanel pr = Row();
                FlatBtn move = new FlatBtn(app.moveMode ? "Done moving" : "Move timers (also ones not running)", app.moveMode);
                move.Click += (s, e) => { app.ToggleMove(); RefreshPage(); };
                FlatBtn reset = new FlatBtn("Reset positions", false);
                reset.Click += (s, e) => app.ResetPositions();
                FlatBtn stop = new FlatBtn("Stop all running timers", false);
                stop.Click += (s, e) => app.StopAll();
                pr.Controls.Add(move); pr.Controls.Add(reset); pr.Controls.Add(stop);
                f.Controls.Add(pr);
            }

            // ---------- Sounds ----------
            void BuildSounds(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                AddToggle(f, "Play sounds", st.Sound, "When a timer reaches 0:00, and for warnings.", v => st.Sound = v);
                f.Controls.Add(Section("Volume"));
                Label vl = Note(st.Volume + "%  (for your own sound files - Windows sounds use the Windows volume)");
                Slider sl = new Slider(0, 100, st.Volume);
                sl.ValueChanged += (s, e) => { st.Volume = sl.Value; CurrentVolume = sl.Value; vl.Text = sl.Value + "%  (for your own sound files - Windows sounds use the Windows volume)"; };
                sl.MouseUp += (s, e) => st.Save();
                f.Controls.Add(sl);
                f.Controls.Add(vl);
                f.Controls.Add(Section("Per timer"));
                f.Controls.Add(Note("Each timer can have its own sound (a Windows sound or your own .wav / .mp3) and a warning sound a few seconds before it ends. Go to Timers > Edit."));
                FlatBtn go = new FlatBtn("Go to Timers", true);
                go.Click += (s, e) => ShowPage("timers");
                f.Controls.Add(go);
            }

            // ---------- Profiles ----------
            void BuildProfiles(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("Each profile has its own slots, timers and positions. Every character gets its own empty profile the first time you play it; press 'Use' on another profile while playing a character and that character keeps using it."));
                AddToggle(f, "Switch automatically by character", st.AutoProfile,
                    "Off: the profile only changes when you pick one here.", v => st.AutoProfile = v);
                f.Controls.Add(Section("Profiles"));
                foreach (string pn0 in st.ProfileNames)
                {
                    string pn = pn0;
                    Panel p = new Panel();
                    p.Size = new Size(660, 52);
                    p.BackColor = Theme.Card;
                    p.Margin = new Padding(0, 0, 0, 6);
                    bool active = pn == st.Active;
                    int count = st.ProfileZones(pn).Count;
                    List<string> chars = st.CharsOf(pn);
                    string who = chars.Count == 0 ? "" : "   \u00B7   used by " + string.Join(", ", chars.ConvertAll(c => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(c)).ToArray());
                    p.Paint += (s, e) =>
                    {
                        if (active) using (SolidBrush a = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(a, 0, 0, 4, p.Height);
                        TextRenderer.DrawText(e.Graphics, pn, Theme.F(10.5f, FontStyle.Bold), new Point(18, 8), active ? Theme.Accent : Theme.Text);
                        TextRenderer.DrawText(e.Graphics, count + " timers" + (active ? "   \u00B7   active" : "") + who, Theme.F(9f),
                            new Rectangle(18, 28, p.Width - 130, 18), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    };
                    if (!active)
                    {
                        FlatBtn use = new FlatBtn("Use", false);
                        use.MinimumSize = new Size(0, 30);
                        use.Location = new Point(p.Width - 90, 10);
                        use.Click += (s, e) => { app.SwitchProfile(pn); RefreshPage(); };
                        p.Controls.Add(use);
                    }
                    f.Controls.Add(p);
                }
                FlowLayoutPanel r = Row();
                FlatBtn nw = new FlatBtn("New profile", true);
                nw.Click += (s, e) => { app.NewProfile(false); RefreshPage(); };
                FlatBtn cp = new FlatBtn("Copy current", false);
                cp.Click += (s, e) => { app.NewProfile(true); RefreshPage(); };
                FlatBtn rn = new FlatBtn("Rename current", false);
                rn.Click += (s, e) => { app.RenameProfile(); RefreshPage(); };
                FlatBtn dl = new FlatBtn("Delete current", false);
                dl.Click += (s, e) => { app.DeleteProfile(); RefreshPage(); };
                FlatBtn em = new FlatBtn("Empty current", false);
                em.Click += (s, e) =>
                {
                    if (MessageBox.Show(this, "Remove all timers, trackers and docks from \"" + st.Active + "\"?", "TibiaTimers", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    app.StopAll();
                    st.Zones.Clear(); st.Extras.Clear(); st.Docks.Clear();
                    st.Save();
                    RefreshPage();
                };
                r.Controls.Add(nw); r.Controls.Add(cp); r.Controls.Add(rn); r.Controls.Add(em); r.Controls.Add(dl);
                f.Controls.Add(r);
            }

            // ---------- Bookings ----------
            void BuildHotkeys(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("Click a box and press the keys you want (Backspace = no hotkey). TibiaTimers only listens - the keys still reach Tibia too, so pick ones you don't use in Tibia."));
                Action<string, string, Keys, Action<Keys>> row = (label, hint, val, set) =>
                {
                    FlowLayoutPanel r = Row();
                    Label l = new Label(); l.Text = label; l.AutoSize = false; l.Size = new Size(300, 28); l.ForeColor = Theme.Text; l.Font = Theme.F(10f); l.TextAlign = ContentAlignment.MiddleLeft;
                    HotkeyBox hb = new HotkeyBox(val);
                    hb.Changed += (s, e) => { set(hb.Value); app.settings.Save(); };
                    r.Controls.Add(l); r.Controls.Add(hb);
                    f.Controls.Add(r);
                    if (hint != null) { Label h = new Label(); h.Text = hint; h.AutoSize = true; h.ForeColor = Theme.Muted; h.Font = Theme.F(9f); h.Margin = new Padding(0, 0, 0, 10); f.Controls.Add(h); }
                };
                row("Quick timers (raid message / timer / stopwatch)", "Works anywhere - e.g. right after copying a raid message in Discord.", st.QuickKeys, k => st.QuickKeys = k);
                row("Find the bookings of a spawn", "Works anywhere.", st.SpawnKeys, k => st.SpawnKeys = k);
                row("Hide / show your own pictures", "Only while Tibia is in front (Alt + V unless you change it) - the pictures you added or pasted.", st.PicsToggleKeys, k => st.PicsToggleKeys = k);
                row("Paste a picture onto Tibia", "Only while Tibia is in front (Ctrl + Alt + V unless you change it). Copy a picture first - it appears where your mouse is.", st.PasteKeys, k => st.PasteKeys = k);
                row("Draw an area marker", "Only while Tibia is in front (Alt + \"+\" unless you change it). Drag a rectangle, give it a name.", st.MarkKeys, k => st.MarkKeys = k);
                row("Hide / show your own booking cards", "Only while Tibia is in front (Alt + O unless you change it).", st.OwnToggleKeys, k => st.OwnToggleKeys = k);
                row("Hide / show the spawn cards", "Only while Tibia is in front (Alt + B unless you change it).", st.SpawnToggleKeys, k => st.SpawnToggleKeys = k);
            }

            void BuildQuick(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("Press " + Hotkey.Text(st.QuickKeys) + " (or tray menu > Quick timer) and pick: paste a raid message, an own timer (\"15m\", \"1 hour\", \"1:30\") or a stopwatch. " +
                                    "If a raid message is on the clipboard, it opens with that right away. Ctrl + drag moves a box (new ones then appear there), Alt + drag resizes, Ctrl + right click closes it."));
                AddToggle(f, Hotkey.Text(st.QuickKeys) + " opens quick timers", st.QuickOn, "Change the keys on the Hotkeys page.", v => { st.QuickOn = v; app.settings.Save(); });
                FlatBtn open = new FlatBtn("Open quick timers now", true);
                open.Click += (s, e) => app.OpenQuick();
                f.Controls.Add(open);

                f.Controls.Add(Section("On the boxes"));
                AddToggle(f, "Pictures (creatures of the raid / your picture)", st.QuickPics, null, v => { st.QuickPics = v; app.settings.Save(); });
                FlowLayoutPanel mp = Row();
                Label mpl = new Label(); mpl.Text = "At most this many pictures per box:"; mpl.AutoSize = true; mpl.ForeColor = Theme.Text; mpl.Font = Theme.F(10f); mpl.Margin = new Padding(0, 6, 8, 0);
                NumericUpDown mpn = new NumericUpDown(); mpn.Minimum = 1; mpn.Maximum = 10; mpn.Width = 56; mpn.Value = Math.Max(1, Math.Min(10, st.QuickMaxPics));
                mpn.ValueChanged += (s, e) => { st.QuickMaxPics = (int)mpn.Value; app.settings.Save(); };
                mp.Controls.Add(mpl); mp.Controls.Add(mpn);
                f.Controls.Add(mp);
                AddToggle(f, "Raid: where it is (area and city)", st.QuickCity, null, v => { st.QuickCity = v; app.settings.Save(); });
                AddToggle(f, "Raid: time until the next message", st.QuickNext, null, v => { st.QuickNext = v; app.settings.Save(); });
                AddToggle(f, "Raid: time until the last wave / boss", st.QuickEnd, null, v => { st.QuickEnd = v; app.settings.Save(); });
                AddToggle(f, "Raid: the next message's text", st.QuickMsg, null, v => { st.QuickMsg = v; app.settings.Save(); });
                AddToggle(f, "Clock times too (\"until 19:45\")", st.QuickClock, null, v => { st.QuickClock = v; app.settings.Save(); });
                AddToggle(f, "Keep downloaded pictures for next time", st.QuickSavePics, "Off: pictures downloaded for a box are deleted again when it closes.", v => { st.QuickSavePics = v; app.settings.Save(); });

                f.Controls.Add(Section("When a timer ends"));
                FlowLayoutPanel sr = Row();
                Label sl = new Label(); sl.Text = "Sound"; sl.AutoSize = false; sl.Size = new Size(190, 26); sl.ForeColor = Theme.Text; sl.Font = Theme.F(10f); sl.TextAlign = ContentAlignment.MiddleLeft;
                SoundPicker sp = new SoundPicker(st.QuickSound, false);
                sp.Volume = () => App.CurrentVolume;
                sp.Changed += (s, e) => { st.QuickSound = sp.Value; app.settings.Save(); };
                sr.Controls.Add(sl); sr.Controls.Add(sp);
                f.Controls.Add(sr);
                FlowLayoutPanel kr = Row();
                Label kl = new Label(); kl.Text = "Stays at 0:00 for"; kl.AutoSize = true; kl.ForeColor = Theme.Text; kl.Font = Theme.F(10f); kl.Margin = new Padding(0, 6, 8, 0);
                NumericUpDown kn = new NumericUpDown(); kn.Minimum = 0; kn.Maximum = 3600; kn.Increment = 10; kn.Width = 70; kn.Value = Math.Max(0, Math.Min(3600, st.QuickKeep));
                kn.ValueChanged += (s, e) => { st.QuickKeep = (int)kn.Value; app.settings.Save(); };
                Label kl2 = new Label(); kl2.Text = "seconds"; kl2.AutoSize = true; kl2.ForeColor = Theme.Muted; kl2.Font = Theme.F(9.5f); kl2.Margin = new Padding(6, 6, 0, 0);
                kr.Controls.Add(kl); kr.Controls.Add(kn); kr.Controls.Add(kl2);
                f.Controls.Add(kr);

                f.Controls.Add(Section("Look"));
                int cur = st.QuickOpacity > 0 ? st.QuickOpacity : st.BoxOpacity;
                Label ol = new Label(); ol.AutoSize = true; ol.ForeColor = Theme.Text; ol.Font = Theme.F(10f); ol.Margin = new Padding(0, 0, 0, 2);
                ol.Text = "Boxes are " + cur + "% visible" + (st.QuickOpacity > 0 ? "" : "  (same as the timers)");
                f.Controls.Add(ol);
                Slider osl = new Slider(10, 100, cur);
                osl.ValueChanged += (s, e) => { st.QuickOpacity = osl.Value; ol.Text = "Boxes are " + osl.Value + "% visible"; app.settings.Save(); };
                f.Controls.Add(osl);
                FlatBtn rs = new FlatBtn("Reset size", false);
                rs.Click += (s, e) => { st.QuickScale = 1f; app.settings.Save(); };
                FlatBtn stop = new FlatBtn("Close all quick timers", false);
                stop.Click += (s, e) => app.StopAllQuick();
                FlowLayoutPanel br = Row(); br.Controls.Add(rs); br.Controls.Add(stop);
                f.Controls.Add(br);
            }

            // ---------- Pictures ----------
            static PictureBox Thumb(Bitmap b, int size)
            {
                PictureBox pb = new PictureBox();
                pb.Size = new Size(size, size);
                pb.SizeMode = PictureBoxSizeMode.Normal;
                pb.BackColor = Color.FromArgb(40, 40, 44);
                pb.Margin = new Padding(0, 0, 8, 0);
                if (b != null)
                {
                    // scaled once here, not on every repaint (scrolling)
                    Bitmap t = new Bitmap(size, size);
                    using (Graphics g = Graphics.FromImage(t))
                    {
                        g.Clear(Color.FromArgb(40, 40, 44));
                        float k = Math.Min((float)size / b.Width, (float)size / b.Height);
                        int w = Math.Max(1, (int)(b.Width * k)), h = Math.Max(1, (int)(b.Height * k));
                        g.InterpolationMode = k >= 1.5f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(b, new Rectangle((size - w) / 2, (size - h) / 2, w, h));
                    }
                    pb.Image = t;
                    pb.Disposed += (s, e) => t.Dispose();
                }
                return pb;
            }

            static Label Text2(string t, Color c, int w)
            {
                Label l = new Label();
                l.Text = t; l.ForeColor = c; l.Font = Theme.F(9.5f);
                if (w > 0) { l.AutoSize = false; l.Size = new Size(w, 26); l.TextAlign = ContentAlignment.MiddleLeft; }
                else { l.AutoSize = true; l.Margin = new Padding(0, 6, 6, 0); }
                return l;
            }

            bool finding, showUnnamed;
            int labelSortCol = -1; bool labelSortDown;
            void FindInBackground(string path)
            {
                if (finding) return;
                finding = true;
                Cursor = Cursors.WaitCursor;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    string m;
                    try { m = app.FindLabels(path); } catch (Exception ex) { m = "Something went wrong: " + ex.Message; }
                    try { BeginInvoke((Action)(() => { finding = false; Cursor = Cursors.Default; MessageBox.Show(this, m, "TibiaTimers"); RefreshPage(); })); } catch { }
                });
            }

            // a picture from a file (copied to TibiaTimers' folder), a link or a TibiaWiki name
            string AskPicture(string title, string current)
            {
                string cur = current ?? "";
                if (cur.Length > 3 && System.IO.Path.IsPathRooted(cur)) cur = "";   // don't show our own file path
                return PictureAsk.Ask(this, title, cur, app.KeepFile);
            }

            void BuildPictures(FlowLayoutPanel f)
            {
                System.Diagnostics.Stopwatch bw = System.Diagnostics.Stopwatch.StartNew();
                try { BuildPictures2(f); }
                finally { if (bw.ElapsedMilliseconds > 300) Perf.Note("Pictures page built in " + bw.ElapsedMilliseconds + " ms"); }
            }

            void BuildPictures2(FlowLayoutPanel f)
            {
                PictureData d = app.Pictures;
                f.Controls.Add(Note("Pictures on top of Tibia. Like the timers, they only show while you're logged in and Tibia is in front, and clicks go through them."));
                FlowLayoutPanel top = Row();
                FlatBtn findTop = new FlatBtn("Find text buttons (newest screenshot)", true);
                findTop.Click += (s, e) => FindInBackground(null);
                FlatBtn addTop = new FlatBtn("\u2795  Add a picture...", false);
                top.Controls.Add(findTop); top.Controls.Add(addTop);
                f.Controls.Add(top);
                AddToggle(f, "Update by itself with every new Tibia screenshot", app.settings.AutoLabels, "Moved or changed buttons on your action bar: just take a screenshot in Tibia - the pictures follow.", v => app.settings.AutoLabels = v);
                AddToggle(f, "Right click on a button picture in Tibia: menu", app.settings.LabelRightClick, "Update now, switch the update by itself on / off, hide that picture.", v => app.settings.LabelRightClick = v);

                // ---- own pictures ----
                f.Controls.Add(Section("Your pictures"));
                f.Controls.Add(Note("In Tibia: hold Ctrl and drag a picture to move it, Alt + drag to resize it, Ctrl + Shift + drag moves its whole group, Ctrl + right click for a menu. Position and size are remembered."));
                FlowLayoutPanel ar = Row();
                FlatBtn add = new FlatBtn("\u2795  Add a picture...", true);
                add.Click += (s, e) =>
                {
                    string src = AskPicture("Add a picture", "");
                    if (string.IsNullOrEmpty(src)) return;
                    if (src.StartsWith("http://") || src.StartsWith("https://"))
                        app.FetchPicture(src, file => { if (file == null) { MessageBox.Show(this, "Couldn't download that picture - the website refused it.\n\nWorks every time: right-click the picture in your browser, \"Copy image\", then \"Change...\" / \"Add a picture\" here and press \"Paste picture\".", "TibiaTimers"); return; } app.AddPicture(file); RefreshPage(); });
                    else { app.AddPicture(src); RefreshPage(); }
                };
                ar.Controls.Add(add);
                addTop.Click += (s, e) => add.PerformClick();
                f.Controls.Add(ar);
                List<string> groups = new List<string>();
                foreach (OverlayPic o in d.Pics) if (o.Group.Length > 0 && !groups.Contains(o.Group)) groups.Add(o.Group);
                if (groups.Count > 0)
                {
                    FlowLayoutPanel gr = Row();
                    gr.Controls.Add(Text2("Groups:", Theme.Muted, 0));
                    foreach (string g0 in groups)
                    {
                        string g = g0;
                        bool hidden = d.HiddenGroups.Contains(g);
                        FlatBtn gb = new FlatBtn((hidden ? "Show " : "Hide ") + g, !hidden);
                        gb.Click += (s, e) => { if (hidden) d.HiddenGroups.Remove(g); else d.HiddenGroups.Add(g); d.Save(); RefreshPage(); };
                        gr.Controls.Add(gb);
                    }
                    f.Controls.Add(gr);
                }
                foreach (OverlayPic o0 in d.Pics)
                {
                    OverlayPic o = o0;
                    FlowLayoutPanel r = Row();
                    r.WrapContents = false;
                    r.Controls.Add(Thumb(app.PictureBitmap(o.Source), 40));
                    CheckBox sh = new CheckBox(); sh.Text = "Show"; sh.Checked = o.Shown; sh.ForeColor = Theme.Text; sh.AutoSize = true; sh.Margin = new Padding(0, 10, 8, 0);
                    sh.CheckedChanged += (s, e) => { o.Shown = sh.Checked; d.Save(); };
                    r.Controls.Add(sh);
                    if (app.AnimFor(o.Source) != null)
                    {
                        CheckBox mv = new CheckBox(); mv.Text = "Moving"; mv.Checked = !o.Still; mv.ForeColor = Theme.Text; mv.AutoSize = true; mv.Margin = new Padding(0, 10, 8, 0);
                        mv.CheckedChanged += (s, e) => { o.Still = !mv.Checked; d.Save(); };
                        r.Controls.Add(mv);
                    }
                    r.Controls.Add(Text2("Group", Theme.Muted, 0));
                    ComboBox gcb = new ComboBox(); gcb.Width = 110; gcb.Text = o.Group; gcb.Margin = new Padding(0, 8, 8, 0);
                    foreach (string g in groups) gcb.Items.Add(g);
                    gcb.TextChanged += (s, e) => { o.Group = gcb.Text.Trim(); d.Save(); };
                    gcb.Leave += (s, e) => RefreshPage();
                    r.Controls.Add(gcb);
                    r.Controls.Add(Text2("Visible %", Theme.Muted, 0));
                    NumericUpDown op = new NumericUpDown(); op.Minimum = 5; op.Maximum = 100; op.Increment = 5; op.Width = 56; op.Value = Math.Max(5, Math.Min(100, o.Opacity)); op.Margin = new Padding(0, 8, 8, 0);
                    op.ValueChanged += (s, e) => { o.Opacity = (int)op.Value; d.Save(); };
                    r.Controls.Add(op);
                    FlatBtn ch = new FlatBtn("Change", false);
                    ch.Click += (s, e) =>
                    {
                        string src = AskPicture("Change picture", o.Source);
                        if (string.IsNullOrEmpty(src)) return;
                        app.FetchPicture(src, file => { if (file != null) { o.Source = file; d.Save(); RefreshPage(); } });
                        if (!src.StartsWith("http")) { o.Source = src; d.Save(); app.RefreshPictures(); RefreshPage(); }
                    };
                    FlatBtn del = new FlatBtn("Delete", false);
                    del.Click += (s, e) => { app.RemovePicture(o); RefreshPage(); };
                    r.Controls.Add(ch); r.Controls.Add(del);
                    f.Controls.Add(r);
                }

                // ---- area markers ----
                f.Controls.Add(Section("Area markers"));
                f.Controls.Add(Note("Named frames on Tibia - press " + Hotkey.Text(app.settings.MarkKeys) + " in Tibia (or the button) and drag a rectangle. Hold Ctrl on a frame: drag = move, Alt + drag = size, right click = menu."));
                FlowLayoutPanel mr = Row();
                FlatBtn drawBtn = new FlatBtn("Draw an area on Tibia", true);
                drawBtn.Click += (s, e) => app.DrawMark();
                mr.Controls.Add(drawBtn);
                f.Controls.Add(mr);
                foreach (AreaMark m0 in d.Marks)
                {
                    AreaMark m = m0;
                    FlowLayoutPanel r = Row();
                    r.WrapContents = false;
                    Panel sw = new Panel(); sw.Size = new Size(18, 18); sw.BackColor = Color.FromArgb(255, Color.FromArgb(m.Argb)); sw.Margin = new Padding(0, 10, 8, 0);
                    r.Controls.Add(sw);
                    CheckBox sh = new CheckBox(); sh.Text = "Show"; sh.Checked = m.Shown; sh.ForeColor = Theme.Text; sh.AutoSize = true; sh.Margin = new Padding(0, 10, 8, 0);
                    sh.CheckedChanged += (s, e) => { m.Shown = sh.Checked; d.Save(); };
                    r.Controls.Add(sh);
                    TextBox nb = new TextBox(); nb.Width = 220; nb.Text = m.Name; nb.Margin = new Padding(0, 8, 8, 0);
                    nb.TextChanged += (s, e) => { m.Name = nb.Text.Trim(); d.Save(); };
                    r.Controls.Add(nb);
                    CheckBox sn = new CheckBox(); sn.Text = "Name on Tibia"; sn.Checked = m.ShowName; sn.ForeColor = Theme.Text; sn.AutoSize = true; sn.Margin = new Padding(0, 10, 8, 0);
                    sn.CheckedChanged += (s, e) => { m.ShowName = sn.Checked; d.Save(); };
                    r.Controls.Add(sn);
                    FlatBtn col = new FlatBtn("Colour", false);
                    col.Click += (s, e) =>
                    {
                        using (ColorDialog cd = new ColorDialog())
                        {
                            cd.Color = Color.FromArgb(m.Argb); cd.FullOpen = true;
                            if (cd.ShowDialog(this) == DialogResult.OK) { m.Argb = cd.Color.ToArgb(); d.Save(); sw.BackColor = Color.FromArgb(255, cd.Color); }
                        }
                    };
                    FlatBtn del = new FlatBtn("Delete", false);
                    del.Click += (s, e) => { d.Marks.Remove(m); d.Save(); r.Visible = false; };
                    r.Controls.Add(col); r.Controls.Add(del);
                    f.Controls.Add(r);
                }

                // ---- text buttons ----
                f.Controls.Add(Section("Pictures on text buttons (cities, elements, bosses ...)"));
                f.Controls.Add(Note("Action bar buttons that only show text (\"VENO\", \"FIRE\" ...) get a picture on top. TibiaTimers finds them on your newest Tibia screenshot and recognizes " +
                                    "the ones it knows; name the others once and they're recognized from then on. Changing the picture of a name changes it on every button with that name. " +
                                    "Moved your bars? Take a new screenshot and find them again."));
                AddToggle(f, "Show pictures on text buttons", d.LabelsOn, null, v => { d.LabelsOn = v; d.Save(); });
                AddToggle(f, "Refused TibiaWiki pictures: try through wsrv.nl", app.settings.WikiProxy,
                    "If the wiki refuses a picture download, the free picture service wsrv.nl fetches it and passes it on (it sees which pictures you get).",
                    v => { app.settings.WikiProxy = v; Wiki.UseProxy = v; });
                AddToggle(f, "Animated pictures (moving fire, ice, energy ...)", d.Animated, "Pictures that move on TibiaWiki move here too - on the buttons and your own pictures.", v => { d.Animated = v; d.Save(); });
                AddToggle(f, "Text on the pictures (VENORE, FIRE ...)", d.Captions, "Switch it off for single names below (\"Text\"), or type your own text there.", v => { d.Captions = v; d.Save(); });
                Label ol = new Label(); ol.AutoSize = true; ol.ForeColor = Theme.Text; ol.Font = Theme.F(10f); ol.Margin = new Padding(0, 4, 0, 2);
                ol.Text = "Pictures are " + d.LabelOpacity + "% visible";
                f.Controls.Add(ol);
                Slider osl = new Slider(10, 100, d.LabelOpacity);
                osl.ValueChanged += (s, e) => { d.LabelOpacity = osl.Value; ol.Text = "Pictures are " + osl.Value + "% visible"; d.Save(); };
                f.Controls.Add(osl);
                Label zl = new Label(); zl.AutoSize = true; zl.ForeColor = Theme.Text; zl.Font = Theme.F(10f); zl.Margin = new Padding(0, 4, 0, 2);
                zl.Text = "Size: " + d.LabelSize + "% of the button";
                f.Controls.Add(zl);
                Slider zsl = new Slider(50, 130, d.LabelSize);
                zsl.ValueChanged += (s, e) => { d.LabelSize = zsl.Value; zl.Text = "Size: " + zsl.Value + "% of the button"; d.Save(); };
                f.Controls.Add(zsl);

                FlowLayoutPanel fr = Row();
                FlatBtn find = new FlatBtn("Find text buttons (newest screenshot)", true);
                find.Click += (s, e) => FindInBackground(null);
                FlatBtn pick = new FlatBtn("Pick a screenshot...", false);
                pick.Click += (s, e) =>
                {
                    using (OpenFileDialog dlg = new OpenFileDialog())
                    {
                        dlg.Title = "Pick a Tibia screenshot that shows your action bars";
                        dlg.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";
                        if (System.IO.Directory.Exists(app.settings.Folder)) dlg.InitialDirectory = app.settings.Folder;
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        FindInBackground(dlg.FileName);
                    }
                };
                fr.Controls.Add(find); fr.Controls.Add(pick);
                f.Controls.Add(fr);

                List<string> names = new List<string>();
                foreach (LabelNames.Known k in LabelNames.All) names.Add(k.Name);
                foreach (LabelSlot ls in d.Slots) if (ls.Name.Length > 0 && !names.Contains(ls.Name)) names.Add(ls.Name);
                names.Sort(StringComparer.OrdinalIgnoreCase);
                AutoCompleteStringCollection nameSource = new AutoCompleteStringCollection();
                nameSource.AddRange(names.ToArray());

                // one table for all text buttons (one row per name; unnamed ones at the end) - a table instead of
                // hundreds of little boxes, which made the page slow to open and to scroll
                // grouped: cities, elements, bosses, your own names - each its own table (folds open / closed like the rest)
                string[] kinds = { "City", "Element", "Boss", "" };
                string[] titles = { "Cities", "Elements", "Bosses", "Your own names" };
                for (int gi = 0; gi < kinds.Length; gi++)
                {
                    string kind = kinds[gi];
                    Func<LabelSlot, bool> take = ls =>
                    {
                        if (ls.Name.Length == 0) return false;
                        LabelNames.Known kn = LabelNames.Find(ls.Name);
                        return kind.Length == 0 ? kn == null : kn != null && kn.Kind == kind;
                    };
                    int count = 0;
                    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (LabelSlot ls in d.Slots) if (ls.RefW > 0 && take(ls) && seen.Add(ls.Name)) count++;
                    if (count == 0) continue;
                    f.Controls.Add(Section(titles[gi] + " \u00B7 " + count));
                    f.Controls.Add(LabelGrid(d, names, nameSource, take));
                }
                if (showUnnamed)
                {
                    f.Controls.Add(Section("Not recognized"));
                    f.Controls.Add(Note("Type what each one is (a city, element, creature ...) - or leave it empty, then nothing is shown on it."));
                    f.Controls.Add(LabelGrid(d, names, nameSource, ls => ls.Name.Length == 0));
                }
                CheckBox su = new CheckBox();
                su.Text = "Also list the buttons that weren't recognized (to name them)";
                su.ForeColor = Theme.Text; su.AutoSize = true; su.Margin = new Padding(0, 8, 0, 0);
                su.Checked = showUnnamed;
                su.CheckedChanged += (s, e) => { showUnnamed = su.Checked; RefreshPage(); };
                f.Controls.Add(su);
            }

            static Bitmap Shrunk(Bitmap b, int size)
            {
                Bitmap t = new Bitmap(size, size);
                using (Graphics g = Graphics.FromImage(t))
                {
                    g.Clear(Color.FromArgb(40, 40, 44));
                    if (b != null)
                    {
                        float k = Math.Min((float)size / b.Width, (float)size / b.Height);
                        int w = Math.Max(1, (int)(b.Width * k)), h = Math.Max(1, (int)(b.Height * k));
                        g.InterpolationMode = k >= 1.5f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(b, new Rectangle((size - w) / 2, (size - h) / 2, w, h));
                    }
                }
                return t;
            }

            DataGridView LabelGrid(PictureData d, List<string> names, AutoCompleteStringCollection nameSource, Func<LabelSlot, bool> take)
            {
                float k;
                using (Graphics gg = CreateGraphics()) k = gg.DpiX / 96f;
                int thumb = (int)(36 * k);

                // rows: one per name, then (if wanted) one per different unnamed text
                List<List<LabelSlot>> rows = new List<List<LabelSlot>>();
                foreach (LabelSlot ls in d.Slots)
                {
                    if (ls.RefW <= 0 || !take(ls)) continue;
                    List<LabelSlot> hit = null;
                    // one row per button text (the same text on several bars = one row); different texts with the
                    // same name stay separate rows, so each can be renamed on its own
                    foreach (List<LabelSlot> r in rows)
                        if (string.Equals(r[0].Name, ls.Name, StringComparison.OrdinalIgnoreCase) && LabelFinder.Diff(r[0].Ink, ls.Ink) < 0.05) { hit = r; break; }
                    if (hit != null) hit.Add(ls);
                    else rows.Add(new List<LabelSlot> { ls });
                }
                rows.Sort((x, y) => (x[0].Name.Length == 0).CompareTo(y[0].Name.Length == 0));

                DataGridView g = new DataGridView();
                g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false; g.AllowUserToResizeRows = false;
                g.RowHeadersVisible = false;
                g.SelectionMode = DataGridViewSelectionMode.CellSelect;
                g.EditMode = DataGridViewEditMode.EditOnEnter;
                g.BorderStyle = BorderStyle.None;
                g.BackgroundColor = Theme.Bg;
                g.GridColor = Theme.Border;
                g.EnableHeadersVisualStyles = false;
                g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Side;
                g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
                g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Side;
                g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
                g.DefaultCellStyle.BackColor = Theme.Card;
                g.DefaultCellStyle.ForeColor = Theme.Text;
                g.DefaultCellStyle.SelectionBackColor = Theme.CardHover;
                g.DefaultCellStyle.SelectionForeColor = Theme.Text;
                g.DefaultCellStyle.Font = Theme.F(9.5f);
                g.RowTemplate.Height = thumb + (int)(8 * k);
                g.Margin = new Padding(0, 6, 0, 0);

                DataGridViewImageColumn cBtn = new DataGridViewImageColumn(); cBtn.HeaderText = "Button"; cBtn.Width = thumb + (int)(14 * k); cBtn.ImageLayout = DataGridViewImageCellLayout.Normal;
                DataGridViewCheckBoxColumn cOn = new DataGridViewCheckBoxColumn(); cOn.HeaderText = "Show"; cOn.Width = (int)(48 * k);
                DataGridViewTextBoxColumn cName = new DataGridViewTextBoxColumn(); cName.HeaderText = "What it is (type to change)"; cName.Width = (int)(200 * k);
                DataGridViewImageColumn cPic = new DataGridViewImageColumn(); cPic.HeaderText = "Picture"; cPic.Width = thumb + (int)(14 * k); cPic.ImageLayout = DataGridViewImageCellLayout.Normal;
                DataGridViewButtonColumn cChange = new DataGridViewButtonColumn(); cChange.HeaderText = ""; cChange.Width = (int)(84 * k); cChange.FlatStyle = FlatStyle.Flat;
                DataGridViewButtonColumn cDef = new DataGridViewButtonColumn(); cDef.HeaderText = ""; cDef.Width = (int)(70 * k); cDef.FlatStyle = FlatStyle.Flat;
                DataGridViewCheckBoxColumn cCapOn = new DataGridViewCheckBoxColumn(); cCapOn.HeaderText = "Text"; cCapOn.Width = (int)(44 * k);
                DataGridViewTextBoxColumn cCap = new DataGridViewTextBoxColumn(); cCap.HeaderText = "Text on it"; cCap.Width = (int)(150 * k);
                DataGridViewTextBoxColumn cCount = new DataGridViewTextBoxColumn(); cCount.HeaderText = "Buttons"; cCount.Width = (int)(60 * k); cCount.ReadOnly = true;
                DataGridViewCheckBoxColumn cAnim = new DataGridViewCheckBoxColumn(); cAnim.HeaderText = "Moving"; cAnim.Width = (int)(58 * k);
                g.Columns.AddRange(new DataGridViewColumn[] { cBtn, cOn, cName, cPic, cChange, cDef, cCapOn, cCap, cCount, cAnim });
                // click a column title to sort (pictures and buttons can't be sorted); the order stays when the page is redrawn
                foreach (DataGridViewColumn c in g.Columns)
                    c.SortMode = c is DataGridViewImageColumn || c is DataGridViewButtonColumn ? DataGridViewColumnSortMode.NotSortable : DataGridViewColumnSortMode.Automatic;
                cCount.ValueType = typeof(int);
                g.Sorted += (s, e) => { if (g.SortedColumn != null) { labelSortCol = g.SortedColumn.Index; labelSortDown = g.SortOrder == SortOrder.Descending; } };
                cBtn.ReadOnly = true; cPic.ReadOnly = true;

                // fills / updates one row in place (changes never redraw the whole page - it would jump)
                bool filling = false;
                Action<DataGridViewRow> fill = row =>
                {
                    List<LabelSlot> same = (List<LabelSlot>)row.Tag;
                    LabelSlot ls = same[0];
                    bool named = ls.Name.Length > 0;
                    filling = true;
                    try
                    {
                        Image old = row.Cells[3].Value as Image;
                        row.Cells[1].Value = named && ls.On;
                        row.Cells[2].Value = ls.Name;
                        row.Cells[3].Value = named ? Shrunk(app.PictureBitmap(app.PictureFor(ls.Name)), thumb) : Shrunk(null, thumb);
                        if (old != null) old.Dispose();
                        row.Cells[4].Value = named ? "Change..." : "";
                        row.Cells[5].Value = named && d.Chosen.ContainsKey(ls.Name) ? "Default" : "";
                        row.Cells[6].Value = named && !d.NoCaption.Contains(ls.Name);
                        row.Cells[7].Value = named ? app.CaptionFor(ls.Name) : "";
                        row.Cells[8].Value = same.Count;
                        bool moves = named && app.AnimFor(app.PictureFor(ls.Name)) != null;
                        row.Cells[9].Value = moves && !d.NoAnim.Contains(ls.Name);
                        row.Cells[9].ReadOnly = !moves;
                        row.Cells[1].ReadOnly = !named; row.Cells[6].ReadOnly = !named; row.Cells[7].ReadOnly = !named;
                        row.DefaultCellStyle.ForeColor = named ? Theme.Text : Theme.Muted;
                    }
                    finally { filling = false; }
                };
                Action<string> refill = name =>
                {
                    if (g.IsDisposed) return;
                    foreach (DataGridViewRow r in g.Rows)
                    {
                        List<LabelSlot> same = r.Tag as List<LabelSlot>;
                        if (same != null && (name == null || string.Equals(same[0].Name, name, StringComparison.OrdinalIgnoreCase))) fill(r);
                    }
                };
                foreach (List<LabelSlot> same in rows)
                {
                    Bitmap prev = same[0].Preview();
                    int i = g.Rows.Add(Shrunk(prev, thumb), false, "", null, "", "", false, "", same.Count, false);
                    if (prev != null) prev.Dispose();
                    g.Rows[i].Tag = same;
                    fill(g.Rows[i]);
                }
                g.Width = 0;
                foreach (DataGridViewColumn c in g.Columns) g.Width += c.Width;
                g.Width += SystemInformation.VerticalScrollBarWidth + 4;
                int hh = g.ColumnHeadersHeight > 0 ? g.ColumnHeadersHeight : (int)(28 * k);
                // as tall as all its rows: no second scroll bar, the page scrolls (also with the wheel over the table)
                g.ScrollBars = ScrollBars.None;
                g.Width -= SystemInformation.VerticalScrollBarWidth;
                g.Height = hh + Math.Max(1, rows.Count) * g.RowTemplate.Height + 4;
                g.MouseWheel += (s, e) =>
                {
                    HandledMouseEventArgs he = e as HandledMouseEventArgs;
                    if (he != null) he.Handled = true;
                    int v = Math.Max(content.VerticalScroll.Minimum, Math.Min(content.VerticalScroll.Maximum, content.VerticalScroll.Value - e.Delta));
                    content.AutoScrollPosition = new Point(0, v);
                };
                if (labelSortCol >= 0 && labelSortCol < g.Columns.Count && g.Columns[labelSortCol].SortMode == DataGridViewColumnSortMode.Automatic)
                    g.Sort(g.Columns[labelSortCol], labelSortDown ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);

                // autocomplete for names
                g.EditingControlShowing += (s, e) =>
                {
                    TextBox tb = e.Control as TextBox;
                    if (tb == null) return;
                    if (g.CurrentCell != null && g.CurrentCell.ColumnIndex == 2)
                    {
                        tb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                        tb.AutoCompleteSource = AutoCompleteSource.CustomSource;
                        tb.AutoCompleteCustomSource = nameSource;
                    }
                    else tb.AutoCompleteMode = AutoCompleteMode.None;
                };
                g.CurrentCellDirtyStateChanged += (s, e) => { if (g.IsCurrentCellDirty && g.CurrentCell is DataGridViewCheckBoxCell) g.CommitEdit(DataGridViewDataErrorContexts.Commit); };
                g.CellValueChanged += (s, e) =>
                {
                    if (e.RowIndex < 0 || filling) return;
                    List<LabelSlot> same = g.Rows[e.RowIndex].Tag as List<LabelSlot>;
                    if (same == null) return;
                    object v = g.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
                    string name = same[0].Name;
                    if (e.ColumnIndex == 1) { bool on = v is bool && (bool)v; foreach (LabelSlot o in same) o.On = on && o.Name.Length > 0; d.Save(); }
                    else if (e.ColumnIndex == 9 && name.Length > 0) { if (v is bool && (bool)v) d.NoAnim.Remove(name); else d.NoAnim.Add(name); d.Save(); }
                    else if (e.ColumnIndex == 6 && name.Length > 0) { if (v is bool && (bool)v) d.NoCaption.Remove(name); else d.NoCaption.Add(name); d.Save(); }
                    else if (e.ColumnIndex == 7 && name.Length > 0)
                    {
                        string t = (v as string ?? "").Trim();
                        LabelNames.Known kn = LabelNames.Find(name);
                        if (t.Length == 0 || (kn != null && t == kn.Caption)) d.CaptionText.Remove(name); else d.CaptionText[name] = t;
                        d.Save();
                    }
                    else if (e.ColumnIndex == 2)
                    {
                        string n = (v as string ?? "").Trim();
                        LabelNames.Known kn = LabelNames.Find(n);
                        if (kn != null) n = kn.Name;
                        if (n == name) return;
                        foreach (LabelSlot o in same) { o.Name = n; o.On = n.Length > 0; }
                        d.Save();
                        DataGridViewRow row = g.Rows[e.RowIndex];
                        BeginInvoke((Action)(() => { if (!g.IsDisposed) fill(row); }));   // after the edit is finished
                        if (n.Length > 0) { string src = app.PictureFor(n); if (app.PictureBitmap(src) == null) app.FetchPicture(src, x => refill(n)); }
                    }
                };
                g.CellContentClick += (s, e) =>
                {
                    if (e.RowIndex < 0) return;
                    List<LabelSlot> same = g.Rows[e.RowIndex].Tag as List<LabelSlot>;
                    if (same == null || same[0].Name.Length == 0) return;
                    string nme = same[0].Name;
                    if (e.ColumnIndex == 4)
                    {
                        string src = AskPicture("Picture for " + nme, app.PictureFor(nme));
                        if (string.IsNullOrEmpty(src)) return;
                        if (src.StartsWith("http://") || src.StartsWith("https://"))
                            app.FetchPicture(src, file => { if (file != null) { d.Chosen[nme] = file; d.Save(); refill(nme); } else MessageBox.Show(this, "Couldn't download that picture - the website refused it.\n\nWorks every time: right-click the picture in your browser, \"Copy image\", then \"Change...\" / \"Add a picture\" here and press \"Paste picture\".", "TibiaTimers"); });
                        else { d.Chosen[nme] = src; d.Save(); if (app.PictureBitmap(src) == null) app.FetchPicture(src, x => refill(nme)); app.RefreshPictures(); refill(nme); }
                    }
                    else if (e.ColumnIndex == 5 && d.Chosen.ContainsKey(nme)) { d.Chosen.Remove(nme); d.Save(); app.RefreshPictures(); refill(nme); }
                };
                g.DataError += (s, e) => { e.ThrowException = false; };
                g.Disposed += (s, e) =>
                {
                    foreach (DataGridViewRow r in g.Rows)
                        foreach (int c in new int[] { 0, 3 }) { Image im = r.Cells[c].Value as Image; if (im != null) im.Dispose(); }
                };
                return g;
            }

            void BuildMusic(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("Shows what Spotify is playing on top of Tibia: cover, song, artist, a progress bar and the time left. " +
                                    "It's read from Windows' own media controls (the same ones that show the song next to the volume pop-up) - no Spotify login, nothing is sent anywhere."));
                AddToggle(f, "Show what's playing", st.MusicOn, "Hold Ctrl and drag the card to move it, Alt and drag to resize it.", v =>
                {
                    st.MusicOn = v; app.settings.Save();
                    RefreshPage();
                });
                if (!st.MusicOn) return;

                Label now = new Label();
                now.AutoSize = true; now.ForeColor = Theme.Muted; now.Font = Theme.F(9.5f); now.Margin = new Padding(0, 0, 0, 8);
                now.Text = app.MusicStatus.Length > 0 ? app.MusicStatus : "Looking...";
                f.Controls.Add(now);
                System.Windows.Forms.Timer nt = new System.Windows.Forms.Timer();
                nt.Interval = 1000;
                nt.Tick += (s, e) => { if (now.IsDisposed) { nt.Stop(); nt.Dispose(); return; } now.Text = app.MusicStatus.Length > 0 ? app.MusicStatus : "Looking..."; };
                nt.Start();

                AddToggle(f, "Only Spotify", st.MusicOnlySpotify, "Off: also other players Windows knows about (browser, YouTube, ...) when Spotify isn't playing.",
                    v => { st.MusicOnlySpotify = v; app.settings.Save(); });
                AddToggle(f, "Hide the card while paused", st.MusicHidePaused, null, v => { st.MusicHidePaused = v; app.settings.Save(); });
                f.Controls.Add(Section("On the card"));
                AddToggle(f, "Time played (1:23)", st.MusicElapsed, null, v => { st.MusicElapsed = v; app.settings.Save(); });
                AddToggle(f, "Song length (/ 3:20)", st.MusicLength, null, v => { st.MusicLength = v; app.settings.Save(); });
                AddToggle(f, "Time left (-1:57)", st.MusicLeft, null, v => { st.MusicLeft = v; app.settings.Save(); });
                AddToggle(f, "Progress bar", st.MusicBar, null, v => { st.MusicBar = v; app.settings.Save(); });
                f.Controls.Add(Note("Picture on the left:"));
                FlowLayoutPanel cvr = Row();
                foreach (string[] o in new string[][] { new string[] { "cover", "Cover" }, new string[] { "icon", "Music note" }, new string[] { "none", "None" } })
                {
                    string code = o[0];
                    FlatBtn cb = new FlatBtn(o[1], st.MusicCover == code);
                    cb.Click += (s, e) => { st.MusicCover = code; app.settings.Save(); RefreshPage(); };
                    cvr.Controls.Add(cb);
                }
                f.Controls.Add(cvr);

                f.Controls.Add(Section("Look"));
                int mcur = st.MusicOpacity > 0 ? st.MusicOpacity : st.BoxOpacity;
                Label mol = new Label();
                mol.AutoSize = true; mol.ForeColor = Theme.Text; mol.Font = Theme.F(10f); mol.Margin = new Padding(0, 0, 0, 2);
                mol.Text = "Card is " + mcur + "% visible" + (st.MusicOpacity > 0 ? "" : "  (same as the timers)");
                f.Controls.Add(mol);
                Slider msl = new Slider(10, 100, mcur);
                msl.ValueChanged += (s, e) => { st.MusicOpacity = msl.Value; mol.Text = "Card is " + msl.Value + "% visible"; app.settings.Save(); };
                f.Controls.Add(msl);
                FlatBtn msize = new FlatBtn("Reset size", false);
                msize.Click += (s, e) => { st.MusicScale = 1f; app.settings.Save(); app.ResetMusicSize(); };
                f.Controls.Add(msize);

                f.Controls.Add(Section("In OBS"));
                f.Controls.Add(Note("With the OBS overlay switched on (OBS page), the card shows up there too, in the same place."));
                int ocur = st.MusicObsOpacity > 0 ? st.MusicObsOpacity : (st.MusicOpacity > 0 ? st.MusicOpacity : st.BoxOpacity);
                Label ool = new Label();
                ool.AutoSize = true; ool.ForeColor = Theme.Text; ool.Font = Theme.F(10f); ool.Margin = new Padding(0, 0, 0, 2);
                ool.Text = "In OBS it's " + ocur + "% visible" + (st.MusicObsOpacity > 0 ? "" : "  (same as on your screen)");
                f.Controls.Add(ool);
                Slider osl = new Slider(10, 100, ocur);
                osl.ValueChanged += (s, e) => { st.MusicObsOpacity = osl.Value; ool.Text = "In OBS it's " + osl.Value + "% visible"; app.settings.Save(); };
                f.Controls.Add(osl);
            }

            void BuildBookings(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Note("Shows the spawns booked for the character you're playing (on TibiaLoot.com's reservation board) on top of Tibia: the spawn's picture, its name and the booking time - and whether it's on now or how long until it starts. " +
                                    "Checked every minute and right when you switch character."));
                AddToggle(f, "Show my booked spawns", st.BookingsOn, "Hold Ctrl and drag the cards to move them.", v =>
                {
                    st.BookingsOn = v; app.settings.Save();
                    app.RefreshBookings(true);
                    RefreshPage();
                });
                if (!st.BookingsOn) return;

                f.Controls.Add(Section("Look"));
                int bcur = st.BookOpacity > 0 ? st.BookOpacity : st.BoxOpacity;
                Label bol = new Label();
                bol.AutoSize = true; bol.ForeColor = Theme.Text; bol.Font = Theme.F(10f); bol.Margin = new Padding(0, 0, 0, 2);
                bol.Text = "Cards are " + bcur + "% visible" + (st.BookOpacity > 0 ? "" : "  (same as the timers)");
                f.Controls.Add(bol);
                Slider bsl = new Slider(10, 100, bcur);
                bsl.ValueChanged += (s, e) => { st.BookOpacity = bsl.Value; bol.Text = "Cards are " + bsl.Value + "% visible"; app.settings.Save(); };
                f.Controls.Add(bsl);
                FlatBtn bsize = new FlatBtn("Reset size", false);
                bsize.Click += (s, e) => { st.BookScale = 1f; app.settings.Save(); app.ResetBookSize(); };
                f.Controls.Add(bsize);
                f.Controls.Add(Note("Size: hold Alt and drag the cards (down = bigger, up = smaller). Move: hold Ctrl and drag."));

                f.Controls.Add(Section("Spawn cards (" + Hotkey.Text(st.SpawnKeys) + ")"));
                f.Controls.Add(Note("Find any spawn's bookings with " + Hotkey.Text(st.SpawnKeys) + " and put them on screen; " + Hotkey.Text(st.SpawnToggleKeys) + " hides / shows those cards (keys: Hotkeys page)."));
                FlatBtn findSp = new FlatBtn("Find a spawn's bookings", false);
                findSp.Click += (s, e) => app.OpenSpawnSearch();
                f.Controls.Add(findSp);
                int scur = st.SpawnOpacity > 0 ? st.SpawnOpacity : (st.QuickOpacity > 0 ? st.QuickOpacity : st.BoxOpacity);
                Label sol = new Label(); sol.AutoSize = true; sol.ForeColor = Theme.Text; sol.Font = Theme.F(10f); sol.Margin = new Padding(0, 0, 0, 2);
                sol.Text = "Spawn cards are " + scur + "% visible" + (st.SpawnOpacity > 0 ? "" : "  (same as the quick timers)");
                f.Controls.Add(sol);
                Slider ssl = new Slider(10, 100, scur);
                ssl.ValueChanged += (s, e) => { st.SpawnOpacity = ssl.Value; sol.Text = "Spawn cards are " + ssl.Value + "% visible"; app.settings.Save(); };
                f.Controls.Add(ssl);

                f.Controls.Add(Section("Always show the bookings of"));
                f.Controls.Add(Note("These characters' bookings show up whoever you're logged in with - e.g. Toza's while you play Dezinon. Separate names with commas."));
                FlowLayoutPanel ar = Row();
                TextBox also = new TextBox();
                also.Width = 320; also.Font = Theme.F(10f);
                also.Text = string.Join(", ", st.BookAlso.ToArray());
                FlatBtn alsoSave = new FlatBtn("Save", true);
                alsoSave.Click += (s, e) =>
                {
                    st.BookAlso = new List<string>();
                    foreach (string a in also.Text.Split(',')) if (a.Trim().Length > 0 && !st.BookAlso.Exists(x => string.Equals(x, a.Trim(), StringComparison.OrdinalIgnoreCase))) st.BookAlso.Add(a.Trim());
                    app.settings.Save();
                    app.RefreshBookings(true);
                };
                ar.Controls.Add(also); ar.Controls.Add(alsoSave);
                f.Controls.Add(ar);

                f.Controls.Add(Section("Also show"));
                // a switch indented under its main option, optionally with "[ 30 ] min" right after it
                Action<string, bool, Action<bool>, int, Action<int>> subOption = (label, on, setOn, minutes, setMin) =>
                {
                    FlowLayoutPanel sr = Row();
                    sr.Margin = new Padding(28, 0, 0, 2);
                    Toggle tg = new Toggle(label, on, null);
                    tg.Width = 54 + TextRenderer.MeasureText(label, Theme.F(10f)).Width + 12;
                    tg.Margin = new Padding(0);
                    sr.Controls.Add(tg);
                    NumericUpDown mn = null;
                    if (setMin != null)
                    {
                        mn = new NumericUpDown(); mn.Minimum = 1; mn.Maximum = 1440; mn.Increment = 5; mn.Width = 64;
                        mn.Value = Math.Max(1, Math.Min(1440, minutes)); mn.Enabled = on; mn.Margin = new Padding(0, 6, 0, 0);
                        mn.ValueChanged += (s, e) => { setMin((int)mn.Value); app.settings.Save(); };
                        Label ml = new Label(); ml.Text = "min"; ml.AutoSize = true; ml.ForeColor = Theme.Muted; ml.Font = Theme.F(9.5f); ml.Margin = new Padding(6, 9, 0, 0);
                        sr.Controls.Add(mn); sr.Controls.Add(ml);
                    }
                    tg.CheckedChanged += (s, e) => { setOn(tg.Checked); if (mn != null) mn.Enabled = tg.Checked; app.settings.Save(); };
                    f.Controls.Add(sr);
                };
                AddToggle(f, "Who has the spawn right before you", st.BookPrev, null, v => { st.BookPrev = v; app.settings.Save(); app.RefreshBookings(true); RefreshPage(); });
                if (st.BookPrev)
                {
                    subOption("Only while they're offline", st.BookPrevOffline, v => st.BookPrevOffline = v, 0, null);
                    subOption("Only if they stop right before you, within:", st.BookPrevGapOn, v => st.BookPrevGapOn = v, st.BookPrevGapMin, v => st.BookPrevGapMin = v);
                    subOption("Only shortly before your hunt starts:", st.BookPrevTimed, v => st.BookPrevTimed = v, st.BookPrevMin, v => st.BookPrevMin = v);
                    subOption("\"Last online\" only shortly before your hunt starts:", st.BookPrevLastTimed, v => st.BookPrevLastTimed = v, st.BookPrevLastMin, v => st.BookPrevLastMin = v);
                }
                AddToggle(f, "Who has the spawn right after you", st.BookNext, "With online (green) / offline (red), level and vocation in its colour, and when they were last online.",
                    v => { st.BookNext = v; app.settings.Save(); app.RefreshBookings(true); RefreshPage(); });
                if (st.BookNext)
                {
                    subOption("Only while they're online", st.BookNextOnline, v => st.BookNextOnline = v, 0, null);
                    subOption("Only if they start right after you, within:", st.BookNextGapOn, v => st.BookNextGapOn = v, st.BookNextGapMin, v => st.BookNextGapMin = v);
                    subOption("Otherwise show \"Free after you until ...\"", st.BookFreeAfter, v => st.BookFreeAfter = v, 0, null);
                    subOption("Only shortly before your hunt ends:", st.BookNextTimed, v => st.BookNextTimed = v, st.BookNextMin, v => st.BookNextMin = v);
                    subOption("\"Last online\" only shortly before your hunt ends:", st.BookNextLastTimed, v => st.BookNextLastTimed = v, st.BookNextLastMin, v => st.BookNextLastMin = v);
                }
                AddToggle(f, "Countdown with seconds (1:34:12 left)", st.BookCountdown, null, v => { st.BookCountdown = v; app.settings.Save(); });
                AddToggle(f, "Creature pictures on the left", st.BookPic, "The spawn's creatures under each other, as many as fit next to the text (pictures come from TibiaWiki).",
                    v => { st.BookPic = v; app.settings.Save(); app.RefreshBookings(true); });
                AddToggle(f, "Your exp in that spawn", st.BookExp, "Adds up the exp TibiaLoot counted for your reservations of that spawn. TibiaLoot adds a hunt's exp after the reservation is over.",
                    v => { st.BookExp = v; app.settings.Save(); app.RefreshBookings(true); RefreshPage(); });
                if (st.BookExp)
                {
                    FlowLayoutPanel er = Row();
                    foreach (string[] o in new string[][] { new string[] { "7d", "7 days" }, new string[] { "30d", "30 days" }, new string[] { "90d", "3 months" }, new string[] { "365d", "1 year" }, new string[] { "all", "All time" } })
                    {
                        string code = o[0];
                        FlatBtn eb = new FlatBtn(o[1], st.BookExpDays == code);
                        eb.Click += (s, e) => { st.BookExpDays = code; app.settings.Save(); app.RefreshBookings(true); RefreshPage(); };
                        er.Controls.Add(eb);
                    }
                    f.Controls.Add(er);
                }

                f.Controls.Add(Section("Alerts"));
                AddToggle(f, "Blink the card when an alert goes off", st.BookFlash, null, v => { st.BookFlash = v; app.settings.Save(); });
                Action<string, string, Action<string>> soundRow = (label, val, setSound) =>
                {
                    FlowLayoutPanel sr = Row();
                    Label sl = new Label(); sl.Text = label; sl.AutoSize = false; sl.Size = new Size(190, 26); sl.ForeColor = Theme.Text; sl.Font = Theme.F(10f); sl.TextAlign = ContentAlignment.MiddleLeft;
                    SoundPicker sp = new SoundPicker(val, false);
                    sp.Volume = () => App.CurrentVolume;
                    sp.Changed += (s, e) => { setSound(sp.Value); app.settings.Save(); };
                    sr.Controls.Add(sl); sr.Controls.Add(sp);
                    f.Controls.Add(sr);
                };
                soundRow("Sound when it starts", st.BookStartSound, v => st.BookStartSound = v);
                FlowLayoutPanel wr = Row();
                Label wl = new Label(); wl.Text = "Warning before the end"; wl.AutoSize = false; wl.Size = new Size(190, 26); wl.ForeColor = Theme.Text; wl.Font = Theme.F(10f); wl.TextAlign = ContentAlignment.MiddleLeft;
                NumericUpDown wm = new NumericUpDown(); wm.Minimum = 0; wm.Maximum = 120; wm.Width = 60; wm.Value = st.BookWarnMin;
                wm.ValueChanged += (s, e) => { st.BookWarnMin = (int)wm.Value; app.settings.Save(); };
                Label wl2 = new Label(); wl2.Text = "min (0 = off)"; wl2.AutoSize = true; wl2.ForeColor = Theme.Muted; wl2.Font = Theme.F(9.5f); wl2.Margin = new Padding(6, 6, 10, 0);
                SoundPicker wsp = new SoundPicker(st.BookWarnSound, false);
                wsp.Volume = () => App.CurrentVolume;
                wsp.Changed += (s, e) => { st.BookWarnSound = wsp.Value; app.settings.Save(); };
                wr.Controls.Add(wl); wr.Controls.Add(wm); wr.Controls.Add(wl2); wr.Controls.Add(wsp);
                f.Controls.Add(wr);
                soundRow("Sound when it ends", st.BookEndSound, v => st.BookEndSound = v);
                AddToggle(f, "Blink when the person before / after you logs in or out", st.BookPeerFlash, "Needs 'Who has the spawn before / after you' switched on.",
                    v => { st.BookPeerFlash = v; app.settings.Save(); });
                soundRow("Sound when they log in / out", st.BookPeerSound, v => st.BookPeerSound = v);
                f.Controls.Add(Note("Sounds use TibiaTimers' volume (Sounds page) and are off while sounds are switched off there."));

                f.Controls.Add(Section("Reservation board"));
                string server = app.LootServer();
                f.Controls.Add(Note(string.IsNullOrEmpty(server) ? "Not set yet - paste your Discord server's TibiaLoot board link." :
                    (app.bookingsBoardName.Length > 0 ? app.bookingsBoardName + "   \u00B7   " : "") + "tibialoot.com/servers/" + server +
                    (st.LootServer.Length == 0 ? "   (taken from Tibia Bestiary)" : "")));
                FlowLayoutPanel r = Row();
                FlatBtn set = new FlatBtn("Change board...", string.IsNullOrEmpty(server));
                set.Click += (s, e) =>
                {
                    string ans = InputForm.Ask("TibiaLoot board", "The address of your Discord server's reservation board on TibiaLoot.com\n(or just the number after /servers/ in it):",
                        "https://tibialoot.com/servers/" + (server ?? "") + "/reservations");
                    System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(ans ?? "", "(\\d{5,})");
                    if (!m.Success) return;
                    st.LootServer = m.Groups[1].Value;
                    app.settings.Save();
                    app.RefreshBookings(true);
                    RefreshPage();
                };
                FlatBtn now = new FlatBtn("Check now", false);
                now.Click += (s, e) => app.RefreshBookings(true);
                r.Controls.Add(set); r.Controls.Add(now);
                f.Controls.Add(r);

                f.Controls.Add(Section("Coming up"));
                Label status = new Label();
                status.AutoSize = false;
                status.Size = new Size(640, 22);
                status.Font = Theme.F(10f, FontStyle.Bold);
                status.ForeColor = Theme.Text;
                status.UseMnemonic = false;
                f.Controls.Add(status);
                Label list = new Label();
                list.AutoSize = false;
                list.Size = new Size(640, 130);
                list.Font = Theme.F(10f);
                list.ForeColor = Theme.Muted;
                list.UseMnemonic = false; // "&" in spawn names
                f.Controls.Add(list);
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = 1000;
                EventHandler upd = (s, e) =>
                {
                    if (status.Text != app.bookingsStatus) status.Text = app.bookingsStatus;
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    DateTime nw = DateTime.Now;
                    foreach (BookingInfo b in app.bookings)
                    {
                        if (b.End <= nw) continue;
                        string w, stt; bool a;
                        BookingsWindow.Lines(b, nw, out w, out stt, out a);
                        sb.Append(b.Spawn).Append("    ").Append(w).Append("    (").Append(stt).Append(")\n");
                    }
                    string txt = sb.ToString();
                    if (list.Text != txt) list.Text = txt;
                };
                t.Tick += upd;
                upd(null, EventArgs.Empty);
                t.Start();
                status.Disposed += (s, e) => { t.Stop(); t.Dispose(); };
                f.Controls.Add(Note("Shows up to 5 bookings, soonest first. A booking disappears when its time is over."));
            }

            // ---------- OBS ----------
            static TextBox Field(string text, int width, bool secret)
            {
                TextBox t = new TextBox();
                t.Text = text;
                t.Width = width;
                t.BackColor = Theme.Card;
                t.ForeColor = Theme.Text;
                t.BorderStyle = BorderStyle.FixedSingle;
                t.Font = Theme.F(10f);
                t.UseSystemPasswordChar = secret;
                t.Margin = new Padding(0, 4, 10, 4);
                return t;
            }

            void BuildObs(FlowLayoutPanel f)
            {
                Settings st = app.settings;

                // --- overlay in OBS ---
                f.Controls.Add(Section("Show your timers in OBS"));
                f.Controls.Add(Note("Adds your timer boxes (and the LIVE / REC badge) to your recordings and streams, with a see-through background - no green screen needed."));
                AddToggle(f, "OBS overlay link", st.OverlayOn, null, v => { st.OverlayOn = v; app.settings.Save(); app.ApplyObsSettings(); RefreshPage(); });
                if (st.OverlayOn)
                {
                    f.Controls.Add(Note("How is Tibia captured in your OBS?"));
                    FlowLayoutPanel mr = Row();
                    bool screenMode = st.OverlayAreaPicked && st.OverlayArea == "screen";
                    FlatBtn mTibia = new FlatBtn("Game / Window Capture (only the game, no title bar)", !screenMode);
                    mTibia.Click += (s, e) => { st.OverlayArea = "tibia"; st.OverlayAreaPicked = true; app.settings.Save(); RefreshPage(); };
                    FlatBtn mScreen = new FlatBtn("Display Capture (whole screen)", screenMode);
                    mScreen.Click += (s, e) => { st.OverlayArea = "screen"; st.OverlayAreaPicked = true; app.settings.Save(); RefreshPage(); };
                    mr.Controls.Add(mTibia); mr.Controls.Add(mScreen);
                    f.Controls.Add(mr);

                    Rectangle area = app.OverlayRect();
                    string w = area.IsEmpty ? "?" : area.Width.ToString(), h = area.IsEmpty ? "?" : area.Height.ToString();

                    FlowLayoutPanel ur = Row();
                    TextBox url = Field(app.overlay.Url, 220, false);
                    url.ReadOnly = true;
                    FlatBtn copy = new FlatBtn("Copy link", true);
                    copy.Click += (s, e) => { try { Clipboard.SetText(app.overlay.Url); copy.Text = "Copied!"; } catch { } };
                    ur.Controls.Add(url); ur.Controls.Add(copy);
                    f.Controls.Add(ur);

                    Label size = new Label();
                    size.AutoSize = true;
                    size.Font = Theme.F(13f, FontStyle.Bold);
                    size.ForeColor = Theme.Accent;
                    size.Margin = new Padding(0, 2, 0, 8);
                    size.Text = area.IsEmpty ? "Open Tibia once to see the size" : "Width  " + w + "     Height  " + h;
                    f.Controls.Add(size);

                    f.Controls.Add(Note("In OBS:\n" +
                        "1.   Sources  >  +  >  Browser.   URL: paste the link.   Width / Height: exactly the numbers above.\n" +
                        "2.   Right-click your Tibia " + (!screenMode ? "Game / Window Capture" : "Display Capture") + "  >  Transform  >  Copy Transform.\n" +
                        "3.   Right-click the new Browser source  >  Transform  >  Paste Transform.\n" +
                        "4.   Keep the Browser source above the Tibia capture in the Sources list.\n\n" +
                        "Now it sits exactly on top of the game. To check it, press the button below: all your timers show as blue preview boxes - in OBS too." +
                        (!screenMode ? "" : "\nIf you resize the Tibia window later, nothing to do - the overlay covers your whole screen.")));
                    f.Controls.Add(Section("See-through in OBS"));
                    int curOp = st.ObsOpacity > 0 ? st.ObsOpacity : st.BoxOpacity;
                    Label opl = new Label();
                    opl.AutoSize = true; opl.ForeColor = Theme.Text; opl.Font = Theme.F(10f); opl.Margin = new Padding(0, 0, 0, 2);
                    opl.Text = "Timers in OBS are " + curOp + "% visible" + (st.ObsOpacity > 0 ? "" : "  (same as on your screen)");
                    f.Controls.Add(opl);
                    Slider osl = new Slider(10, 100, curOp);
                    osl.ValueChanged += (s, e) => { st.ObsOpacity = osl.Value; opl.Text = "Timers in OBS are " + osl.Value + "% visible"; app.settings.Save(); };
                    f.Controls.Add(osl);
                    f.Controls.Add(Note("OBS mixes see-through boxes a bit lighter than your screen - turn this up until it looks the same."));

                    int bcur2 = st.BookObsOpacity > 0 ? st.BookObsOpacity : (st.BookOpacity > 0 ? st.BookOpacity : st.BoxOpacity);
                    Label bopl = new Label();
                    bopl.AutoSize = true; bopl.ForeColor = Theme.Text; bopl.Font = Theme.F(10f); bopl.Margin = new Padding(0, 6, 0, 2);
                    bopl.Text = "Booked spawns in OBS are " + bcur2 + "% visible" + (st.BookObsOpacity > 0 ? "" : "  (same as on your screen)");
                    f.Controls.Add(bopl);
                    Slider bosl = new Slider(10, 100, bcur2);
                    bosl.ValueChanged += (s, e) => { st.BookObsOpacity = bosl.Value; bopl.Text = "Booked spawns in OBS are " + bosl.Value + "% visible"; app.settings.Save(); };
                    f.Controls.Add(bosl);

                    f.Controls.Add(Note("Off by a few pixels? Nudge it (in pixels of your screen). About 30 px too low/high usually means you picked the wrong capture type above."));
                    FlowLayoutPanel nr = Row();
                    Label off = new Label();
                    off.AutoSize = true; off.ForeColor = Theme.Text; off.Font = Theme.F(10f, FontStyle.Bold); off.Margin = new Padding(10, 8, 0, 0);
                    Action showOff = () => off.Text = "x " + (st.OverlayDX >= 0 ? "+" : "") + st.OverlayDX + "   y " + (st.OverlayDY >= 0 ? "+" : "") + st.OverlayDY;
                    foreach (string[] d in new string[][] { new[] { "\u2190", "-1", "0" }, new[] { "\u2192", "1", "0" }, new[] { "\u2191", "0", "-1" }, new[] { "\u2193", "0", "1" } })
                    {
                        int ddx = int.Parse(d[1]), ddy = int.Parse(d[2]);
                        FlatBtn nb = new FlatBtn(d[0], false);
                        nb.Click += (s, e) =>
                        {
                            int step = (Control.ModifierKeys & Keys.Shift) != 0 ? 10 : 2;
                            st.OverlayDX += ddx * step; st.OverlayDY += ddy * step;
                            app.settings.Save(); showOff();
                        };
                        nr.Controls.Add(nb);
                    }
                    FlatBtn zero = new FlatBtn("Reset", false);
                    zero.Click += (s, e) => { st.OverlayDX = 0; st.OverlayDY = 0; app.settings.Save(); showOff(); };
                    nr.Controls.Add(zero);
                    showOff();
                    nr.Controls.Add(off);
                    f.Controls.Add(nr);
                    f.Controls.Add(Note("Each click moves 2 px, with Shift 10 px. OBS scaling it down (e.g. to 1920x1080) is fine."));

                    FlatBtn test = new FlatBtn(app.moveMode ? "Done - hide the preview boxes" : "Show preview boxes to line it up", app.moveMode);
                    test.Click += (s, e) => { app.ToggleMove(); RefreshPage(); };
                    f.Controls.Add(test);
                    if (!app.overlay.Running) f.Controls.Add(Note(app.overlay.Status));
                }

                // --- LIVE / REC badge ---
                f.Controls.Add(Section("LIVE / REC badge"));
                f.Controls.Add(Note("Shows a small \"LIVE\" / \"REC\" badge with the running time on top of Tibia while OBS is streaming or recording. " +
                                    "TibiaTimers only reads that status from OBS - it never starts, stops or changes anything there."));
                AddToggle(f, "Show LIVE / REC badge", st.ObsBadge, "Hold Ctrl and drag the badge to move it, Alt and drag to resize it.", v => { st.ObsBadge = v; app.settings.Save(); app.ApplyObsSettings(); RefreshPage(); });
                if (st.ObsBadge)
                {
                    f.Controls.Add(Note("In OBS:  Tools  >  WebSocket Server Settings  >  tick 'Enable WebSocket server'.\n" +
                                        "Click 'Show Connect Info' and copy the Server Port and Server Password here."));
                    FlowLayoutPanel cr = Row();
                    Label pl = new Label(); pl.Text = "Port"; pl.ForeColor = Theme.Muted; pl.Font = Theme.F(9.5f); pl.AutoSize = true; pl.Margin = new Padding(0, 8, 6, 0);
                    TextBox port = Field(st.ObsPort.ToString(), 70, false);
                    Label wl = new Label(); wl.Text = "Password"; wl.ForeColor = Theme.Muted; wl.Font = Theme.F(9.5f); wl.AutoSize = true; wl.Margin = new Padding(6, 8, 6, 0);
                    TextBox pw = Field(st.ObsPassword, 200, true);
                    FlatBtn con = new FlatBtn("Connect", true);
                    con.Click += (s, e) =>
                    {
                        int n;
                        if (int.TryParse(port.Text.Trim(), out n) && n > 0 && n < 65536) st.ObsPort = n;
                        st.ObsPassword = pw.Text;
                        app.settings.Save();
                        app.RestartObs();
                    };
                    cr.Controls.Add(pl); cr.Controls.Add(port); cr.Controls.Add(wl); cr.Controls.Add(pw); cr.Controls.Add(con);
                    f.Controls.Add(cr);
                    AddToggle(f, "Show while streaming (LIVE)", st.BadgeLive, null, v => { st.BadgeLive = v; app.settings.Save(); });
                    AddToggle(f, "Show while recording (REC)", st.BadgeRec, null, v => { st.BadgeRec = v; app.settings.Save(); });
                    AddToggle(f, "Show the time (REC  4:19)", st.BadgeTime, "Off: just \"REC\" / \"LIVE\".", v => { st.BadgeTime = v; app.settings.Save(); });
                    AddToggle(f, "Warn when the recording drive gets full", st.BadgeDisk, "Shows \"DISK  42 GB  ~3 h\". While recording: under ~4 h left (red, flashes). Otherwise: under ~24 h of recording left (or 100 GB).", v => { st.BadgeDisk = v; app.settings.Save(); });
                    AddToggle(f, "Show \"NOT REC\" while not recording", st.BadgeNotRec, "A reminder that OBS isn't recording right now.", v => { st.BadgeNotRec = v; app.settings.Save(); RefreshPage(); });
                    if (st.BadgeNotRec)
                    {
                        AddToggle(f, "Flash it every few minutes", st.BadgeNotRecFlash, "Turns red and flashes for 10 seconds, like a timer running out.", v => { st.BadgeNotRecFlash = v; app.settings.Save(); });
                        FlowLayoutPanel fr2 = Row();
                        Label fl = new Label(); fl.Text = "Every"; fl.ForeColor = Theme.Muted; fl.Font = Theme.F(9.5f); fl.AutoSize = true; fl.Margin = new Padding(0, 8, 6, 0);
                        NumericUpDown ev = new NumericUpDown(); ev.Minimum = 1; ev.Maximum = 120; ev.Value = Math.Max(1, Math.Min(120, st.BadgeFlashEvery)); ev.Width = 60; ev.Margin = new Padding(0, 5, 6, 0);
                        ev.ValueChanged += (s, e) => { st.BadgeFlashEvery = (int)ev.Value; app.settings.Save(); };
                        Label fm = new Label(); fm.Text = "minutes"; fm.ForeColor = Theme.Muted; fm.Font = Theme.F(9.5f); fm.AutoSize = true; fm.Margin = new Padding(0, 8, 6, 0);
                        fr2.Controls.Add(fl); fr2.Controls.Add(ev); fr2.Controls.Add(fm);
                        f.Controls.Add(fr2);
                    }
                    FlatBtn bsz = new FlatBtn("Reset badge size", false);
                    bsz.Click += (s, e) => { st.BadgeScale = 1f; app.settings.Save(); };
                    f.Controls.Add(bsz);

                    Label status = new Label();
                    status.AutoSize = false;
                    status.Size = new Size(640, 40);  // fixed: the page doesn't jump when the text changes
                    status.Font = Theme.F(10f, FontStyle.Bold);
                    status.Margin = new Padding(0, 6, 0, 0);
                    f.Controls.Add(status);
                    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                    t.Interval = 500;
                    EventHandler upd = (s, e) =>
                    {
                        ObsLink o = app.obs;
                        string what = !o.Connected ? o.Status :
                            "Connected to OBS   \u00B7   " +
                            (o.Streaming ? "LIVE " + ObsLink.Clock(o.StreamNow) + "   " : "") +
                            (o.Recording ? "REC " + ObsLink.Clock(o.RecordNow) + (o.RecordPaused ? " (paused)" : "") : "") +
                            (!o.Streaming && !o.Recording ? "not recording or streaming" : "");
                        string txt = "\u25CF  " + what;
                        if (status.Text != txt) status.Text = txt;
                        status.ForeColor = o.Connected ? (o.Streaming || o.Recording ? Theme.Red : Theme.Green) : Theme.Muted;
                    };
                    t.Tick += upd;
                    upd(null, EventArgs.Empty);
                    t.Start();
                    status.Disposed += (s, e) => { t.Stop(); t.Dispose(); };

                    FlowLayoutPanel tr = Row();
                    FlatBtn testB = new FlatBtn("Show the badge for 8 seconds", false);
                    testB.Click += (s, e) => { app.badgeTestUntil = DateTime.UtcNow.AddSeconds(8); };
                    FlatBtn logB = new FlatBtn("Open log", false);
                    logB.Click += (s, e) =>
                    {
                        string lf = System.IO.Path.Combine(Settings.Dir, "obs.log");
                        if (System.IO.File.Exists(lf)) System.Diagnostics.Process.Start("notepad.exe", "\"" + lf + "\"");
                        else MessageBox.Show(this, "Nothing logged yet.", "TibiaTimers");
                    };
                    tr.Controls.Add(testB); tr.Controls.Add(logB);
                    f.Controls.Add(tr);
                    f.Controls.Add(Note("The badge shows while you're in Tibia (like the timers). If it says 'Can't reach OBS': check the port in OBS > Tools > WebSocket Server Settings and that 'Enable WebSocket server' is ticked, then press Connect."));
                }
            }

            // ---------- App ----------
            void BuildApp(FlowLayoutPanel f)
            {
                Settings st = app.settings;
                f.Controls.Add(Section("Start"));
                AddToggle(f, "Start with Windows", IsAutostartOn(), null, v => app.SetAutostart(v));

                f.Controls.Add(Section("Tibia screenshot folder"));
                f.Controls.Add(Note(st.Folder));
                FlatBtn folder = new FlatBtn("Change folder...", false);
                folder.Click += (s, e) => { app.ChooseFolder(); RefreshPage(); };
                f.Controls.Add(folder);

                f.Controls.Add(Section("Updates"));
                f.Controls.Add(Note("You have v" + Updater.CurrentText + ". TibiaTimers checks for updates by itself and installs them."));
                FlowLayoutPanel r = Row();
                FlatBtn chk = new FlatBtn("Check for updates", true);
                chk.Click += (s, e) => app.CheckForUpdates(true);
                FlatBtn wn = new FlatBtn("What's new", false);
                wn.Click += (s, e) => new WhatsNewForm("TibiaTimers - What's new", ChangeLog.All()).Show();
                r.Controls.Add(chk); r.Controls.Add(wn);
                f.Controls.Add(r);
            }

            // ---------- Help ----------
            void BuildHelp(FlowLayoutPanel f)
            {
                Label l = new Label();
                l.AutoSize = true;
                l.MaximumSize = new Size(660, 0);
                l.Font = Theme.F(10f);
                l.ForeColor = Theme.Text;
                l.Text = Help.Text;
                f.Controls.Add(l);
            }
        }
    }

}
