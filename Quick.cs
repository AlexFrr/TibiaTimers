using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace TibiaTimers
{
    // ======================================================================
    // One quick timer / stopwatch / raid on top of Tibia
    // ======================================================================
    class QuickItem
    {
        public string Kind = "timer";      // timer / stopwatch / raid
        public string Title = "";
        public List<string> Pictures = new List<string>();   // item / creature names (TibiaWiki pictures)
        public DateTime Start, End;        // local time; End for timers
        public RaidHit Raid;
        public bool Alerted;
        public string Spawn = "";                                                   // kind "spawn": a spawn's bookings
        public List<TibiaLoot.Reservation> Bookings = new List<TibiaLoot.Reservation>();
        public DateTime CheckedAt = DateTime.MinValue;
    }

    class QuickBox : Form
    {
        public QuickItem Item;
        public float Scale = 1f;
        public int Version;
        public Func<string, Bitmap> Picture;
        public Action<QuickBox, Point> Dropped;
        public Action<QuickBox, float> Resized;
        public Action<QuickBox> Closing;
        // what to show (QuickTimers page)
        public bool ShowPics = true, ShowCity = true, ShowNext = true, ShowEnd = true, ShowMsg = false, ShowClock = false;
        public int MaxPics = 3;
        public DateTime FlashUntil = DateTime.MinValue;

        bool clickThrough = true, dragging, resizing;
        Point grab;
        float startScale;
        int startY;
        int appliedAlpha = -1;
        string lastSig = "";
        DateTime topAt = DateTime.MinValue;

        const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

        public QuickBox()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Black;
            DoubleBuffered = true;
            Text = "TibiaTimers quick timer";
            Size = new Size(220, 60);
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
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            SetWindowLong(Handle, GWL_EXSTYLE, (on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT)) | WS_EX_LAYERED);
        }

        // ---- the text lines ----
        public struct Line { public string Text; public Color Color; public bool Big; public List<KeyValuePair<string, Color>> Parts; }   // Parts: several colours in one line

        public List<Line> Lines(DateTime now)
        {
            List<Line> l = new List<Line>();
            QuickItem it = Item;
            Color grey = Color.FromArgb(170, 170, 180), gold = Color.FromArgb(242, 160, 70);
            if (it.Kind == "timer")
            {
                TimeSpan left = it.End - now;
                l.Add(new Line { Text = left > TimeSpan.Zero ? Durations.Clock(left + TimeSpan.FromSeconds(0.999)) : "0:00", Color = left > TimeSpan.Zero ? Color.White : Color.FromArgb(235, 80, 60), Big = true });
                if (ShowClock) l.Add(new Line { Text = "until " + it.End.ToString("HH:mm"), Color = grey });
            }
            else if (it.Kind == "stopwatch")
            {
                l.Add(new Line { Text = Durations.Clock(now - it.Start), Color = Color.White, Big = true });
                if (ShowClock) l.Add(new Line { Text = "since " + it.Start.ToString("HH:mm"), Color = grey });
            }
            else if (it.Kind == "spawn")
            {
                // like the Bestiary: free times between the bookings, a line per day
                List<SpawnTime.Row> rows = SpawnTime.Rows(it.Bookings, now);
                if (it.CheckedAt == DateTime.MinValue && rows.Count <= 1) l.Add(new Line { Text = "looking...", Color = grey });
                else
                {
                    // the whole list (it used to stop after 8 lines with "...")
                    foreach (SpawnTime.Row row in rows)
                    {
                        if (row.Day != null) { l.Add(new Line { Text = row.Day, Color = Color.FromArgb(128, 134, 142) }); continue; }
                        l.Add(new Line { Text = SpawnTime.Plain(row.Parts), Color = Color.White, Parts = row.Parts });
                    }
                }
            }
            else if (it.Raid != null)
            {
                RaidHit h = it.Raid;
                DateTime start = h.Start;
                // next message / last wave (or boss) after now
                DateTime? nextMsg = null, end = null;
                string nextText = "";
                foreach (var e in h.Raid.Events)
                {
                    DateTime t = start.AddSeconds(e.Key);
                    if (e.Value.Length > 0 && t > now && nextMsg == null) { nextMsg = t; nextText = e.Value; }
                }
                end = start.AddSeconds(h.Raid.LastSecond);
                if (ShowCity && (h.Raid.City.Length > 0 || h.Raid.Area.Length > 0))
                    l.Add(new Line { Text = h.Raid.Area.Length > 0 ? h.Raid.Area + (h.Raid.City.Length > 0 && !h.Raid.Area.Contains(h.Raid.City) ? " (" + h.Raid.City + ")" : "") : h.Raid.City, Color = grey });
                if (ShowNext && nextMsg != null && nextMsg != end)
                    l.Add(new Line { Text = "Next message " + When(nextMsg.Value, now), Color = Color.White });
                if (ShowEnd)
                {
                    if (end.Value > now) l.Add(new Line { Text = (h.Raid.Events.Count > 1 ? "Last wave " : "Spawn ") + When(end.Value, now), Color = gold });
                    else l.Add(new Line { Text = "Running since " + Durations.Clock(now - end.Value), Color = gold });
                }
                if (ShowMsg && nextText.Length > 0) l.Add(new Line { Text = "\u201C" + nextText + "\u201D", Color = grey });
            }
            return l;
        }

        string When(DateTime t, DateTime now)
        {
            string c = "in " + Durations.Clock(t - now + TimeSpan.FromSeconds(0.999));
            return ShowClock ? c + "  (" + t.ToString("HH:mm") + ")" : c;
        }

        // ---- sizes from the real text height ----
        float fontScale = -1f;
        Font TitleFont, BigFont, LineFont;
        int titleH, bigH, lineH, pad, pic;

        void Fonts()
        {
            if (fontScale == Scale && TitleFont != null) return;
            fontScale = Scale;
            foreach (Font f in new Font[] { TitleFont, BigFont, LineFont }) if (f != null) f.Dispose();
            TitleFont = new Font("Segoe UI", 10f * Scale, FontStyle.Bold);
            BigFont = new Font("Segoe UI", 15f * Scale, FontStyle.Bold);
            LineFont = new Font("Segoe UI", 9f * Scale);
            TextFormatFlags nf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            titleH = TextRenderer.MeasureText("Ag", TitleFont, new Size(999, 99), nf).Height;
            bigH = TextRenderer.MeasureText("0:00", BigFont, new Size(999, 99), nf).Height;
            lineH = TextRenderer.MeasureText("Ag", LineFont, new Size(999, 99), nf).Height;
            pad = Math.Max(4, (int)Math.Round(7 * Scale));
            pic = Math.Max(18, (int)Math.Round((titleH + bigH) * 0.62));
        }

        List<Bitmap> Pics()
        {
            List<Bitmap> l = new List<Bitmap>();
            if (!ShowPics || Picture == null) return l;
            foreach (string n in Item.Pictures)
            {
                if (l.Count >= Math.Max(1, MaxPics)) break;
                Bitmap b = Picture(n);
                if (b != null) l.Add(b);
            }
            return l;
        }

        int TextH(List<Line> lines)
        {
            int h = Item.Title.Length > 0 ? titleH + 2 : 0;
            foreach (Line ln in lines) h += (ln.Big ? bigH : lineH) + 2;
            return Math.Max(titleH, h - 2);
        }

        public Size Needed(DateTime now)
        {
            Fonts();
            List<Line> lines = Lines(now);
            List<Bitmap> pics = Pics();
            TextFormatFlags mf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int w = 0;
            using (Bitmap tmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(tmp))
            {
                if (Item.Title.Length > 0) w = TextRenderer.MeasureText(g, Item.Title, TitleFont, new Size(9999, 99), mf).Width;
                foreach (Line ln in lines)
                {
                    if (ln.Parts != null)
                    {
                        int pw2 = 0;
                        foreach (var pt in ln.Parts) pw2 += TextRenderer.MeasureText(g, pt.Key, LineFont, new Size(9999, 99), mf).Width;
                        w = Math.Max(w, pw2);
                        continue;
                    }
                    string t = ln.Big ? Regex.Replace(ln.Text, "\\d", "8") : ln.Text;   // the time doesn't make the box twitch
                    w = Math.Max(w, TextRenderer.MeasureText(g, t, ln.Big ? BigFont : LineFont, new Size(9999, 99), mf).Width);
                }
            }
            w = Math.Min(w, (int)(640 * Scale));   // wide enough for a full booking line (name, level, vocation, length)
            int th = TextH(lines);
            int ph = pics.Count > 0 ? pics.Count * pic + (pics.Count - 1) * 3 : 0;
            int pw = pics.Count > 0 ? pic + pad : 0;
            return new Size(pad + pw + Math.Max(w, (int)(90 * Scale)) + pad, pad + Math.Max(th, ph) + pad);
        }

        public void Place(Point p, bool visible, DateTime now) { Place(sz => p, visible, now); }

        public void Place(Func<Size, Point> at, bool visible, DateTime now)
        {
            if (dragging) return;
            if (!visible) { if (Visible) Hide(); return; }
            StringBuilder sb = new StringBuilder();
            foreach (Line ln in Lines(now))
            {
                sb.Append(ln.Text).Append('|');
                if (ln.Parts != null) foreach (var pt in ln.Parts) sb.Append(pt.Value.ToArgb()).Append(',');
            }
            bool flash = now < FlashUntil && (now.Millisecond / 400) % 2 == 0;
            string sig = sb.ToString() + Item.Title + Scale + Pics().Count + flash + ShowPics + MaxPics;
            if (sig != lastSig)
            {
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
            if (fresh || ((DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !OwnFront.On))
            {
                topAt = DateTime.UtcNow;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
        }

        public void PaintTo(Graphics g)
        {
            Fonts();
            DateTime now = DateTime.Now;
            int w = ClientSize.Width, h = ClientSize.Height;
            bool flash = now < FlashUntil && (now.Millisecond / 400) % 2 == 0;
            g.Clear(flash ? Color.FromArgb(120, 30, 25) : Color.FromArgb(30, 30, 35));
            using (Pen p = new Pen(flash ? Color.FromArgb(235, 80, 60) : Color.FromArgb(58, 58, 66))) g.DrawRectangle(p, 0, 0, w - 1, h - 1);
            List<Line> lines = Lines(now);
            List<Bitmap> pics = Pics();
            int x = pad;
            if (pics.Count > 0)
            {
                int ph = pics.Count * pic + (pics.Count - 1) * 3;
                int py = (h - ph) / 2;
                foreach (Bitmap b in pics)
                {
                    float k = Math.Min((float)pic / b.Width, (float)pic / b.Height);
                    int dw = Math.Max(1, (int)(b.Width * k)), dh = Math.Max(1, (int)(b.Height * k));
                    g.InterpolationMode = k >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(b, new Rectangle(x + (pic - dw) / 2, py + (pic - dh), dw, dh));
                    py += pic + 3;
                }
                g.PixelOffsetMode = PixelOffsetMode.Default;
                x += pic + pad;
            }
            int y = (h - TextH(lines)) / 2;
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int tw = Math.Max(10, w - pad - x);
            if (Item.Title.Length > 0)
            {
                TextRenderer.DrawText(g, Item.Title, TitleFont, new Rectangle(x, y, tw, titleH), Color.White, f);
                y += titleH + 2;
            }
            foreach (Line ln in lines)
            {
                int lh = ln.Big ? bigH : lineH;
                if (ln.Parts != null)
                {
                    int px = x;
                    TextFormatFlags pf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                    foreach (var pt in ln.Parts)
                    {
                        int pw2 = TextRenderer.MeasureText(g, pt.Key, LineFont, new Size(9999, 99), pf).Width;
                        if (px + pw2 > x + tw) { TextRenderer.DrawText(g, pt.Key, LineFont, new Rectangle(px, y, Math.Max(0, x + tw - px), lh), pt.Value, pf | TextFormatFlags.EndEllipsis); break; }
                        TextRenderer.DrawText(g, pt.Key, LineFont, new Point(px, y), pt.Value, pf);
                        px += pw2;
                    }
                    y += lh + 2;
                    continue;
                }
                TextRenderer.DrawText(g, ln.Text, ln.Big ? BigFont : LineFont, new Rectangle(x, y, tw, lh), ln.Color, f);
                y += lh + 2;
            }
        }

        protected override void OnPaint(PaintEventArgs e) { PaintTo(e.Graphics); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough) return;
            if (e.Button == MouseButtons.Right) { if (Closing != null) Closing(this); return; }   // Ctrl + right click: away with it
            if (e.Button != MouseButtons.Left) return;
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
                if (Math.Abs(ns - Scale) > 0.01f) { Scale = ns; Size = Needed(DateTime.Now); lastSig = ""; Invalidate(); }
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
            if (resizing) { resizing = false; if (Resized != null) Resized(this, Scale); return; }
            if (Dropped != null) Dropped(this, Location);
        }
    }

    // ======================================================================
    // A spawn's day: free times between the bookings (as in the Bestiary)
    // ======================================================================
    static class SpawnTime
    {
        public class Row { public string Day; public List<KeyValuePair<string, Color>> Parts; }

        static readonly Color Green = Color.FromArgb(127, 209, 139), Grey = Color.FromArgb(150, 150, 160), Gold = Color.FromArgb(242, 160, 70);

        public static string DayName(DateTime d, DateTime now)
        {
            if (d.Date == now.Date) return "TODAY";
            if (d.Date == now.Date.AddDays(1)) return "TOMORROW";
            return d.ToString("dddd dd.MM.", CultureInfo.InvariantCulture).ToUpperInvariant();
        }

        public static string Span(TimeSpan t)
        {
            int m = (int)Math.Round(t.TotalMinutes);
            if (m >= 60) return (m / 60) + " h" + (m % 60 > 0 ? " " + (m % 60) + " min" : "");
            return m + " min";
        }

        public static string Plain(List<KeyValuePair<string, Color>> parts)
        {
            StringBuilder sb = new StringBuilder();
            foreach (var p in parts) sb.Append(p.Key);
            return sb.ToString();
        }

        public static List<Row> Rows(List<TibiaLoot.Reservation> bookings, DateTime now)
        {
            List<TibiaLoot.Reservation> l = bookings.FindAll(r => r.End > now);
            l.Sort((a, b) => a.Start.CompareTo(b.Start));
            List<Row> rows = new List<Row>();
            DateTime cursor = now, lastDay = DateTime.MinValue;
            Action<DateTime> day = d => { if (d.Date != lastDay) { rows.Add(new Row { Day = DayName(d, now) }); lastDay = d.Date; } };
            for (int i = 0; i <= l.Count; i++)
            {
                TibiaLoot.Reservation r = i < l.Count ? l[i] : null;
                DateTime nextStart = r == null ? DateTime.MaxValue : r.Start;
                if (nextStart > cursor && (r == null || (nextStart - cursor).TotalMinutes >= 15))
                {
                    day(cursor);
                    List<KeyValuePair<string, Color>> p = new List<KeyValuePair<string, Color>>();
                    if (r == null) { p.Add(new KeyValuePair<string, Color>("from " + cursor.ToString("HH:mm") + "   free", Green)); }
                    else
                    {
                        p.Add(new KeyValuePair<string, Color>(cursor.ToString("HH:mm") + "\u2013" + nextStart.AddMinutes(-1).ToString("HH:mm") + "   free" +
                            (nextStart.Date != cursor.Date ? " until " + DayName(nextStart, now).ToLowerInvariant() : ""), Green));
                        p.Add(new KeyValuePair<string, Color>("   " + Span(nextStart - cursor), Green));
                    }
                    rows.Add(new Row { Parts = p });
                }
                if (r == null) break;
                day(r.Start < now ? now : r.Start);
                bool on = now >= r.Start;
                List<KeyValuePair<string, Color>> b = new List<KeyValuePair<string, Color>>();
                b.Add(new KeyValuePair<string, Color>(r.Start.ToString("HH:mm") + "\u2013" + r.End.ToString("HH:mm") + "   ", on ? Gold : Grey));
                bool first = true;
                foreach (string raw in r.Who.Split('/'))
                {
                    string nm = raw.Trim();
                    if (nm.Length == 0) continue;
                    if (!first) b.Add(new KeyValuePair<string, Color>(" / ", Grey));
                    first = false;
                    b.Add(new KeyValuePair<string, Color>(nm, Presence.StatusColor(nm)));
                    string[] inf = Presence.Info(nm);
                    if (inf != null)
                    {
                        string vs = Presence.VocShort(inf[1]);
                        string tag = ((inf[0] == "0" ? "" : inf[0]) + " " + vs).Trim();
                        if (tag.Length > 0) b.Add(new KeyValuePair<string, Color>(" " + tag, Presence.VocColor(vs)));
                    }
                }
                b.Add(new KeyValuePair<string, Color>("   " + (on ? Span(r.End - now) + " left" : Span(r.End - r.Start)), on ? Gold : Grey));
                rows.Add(new Row { Parts = b });
                if (r.End > cursor) cursor = r.End;
            }
            return rows;
        }
    }

    // ======================================================================
    // Hotkeys (key + Ctrl / Alt / Shift), changeable on the Hotkeys page
    // ======================================================================
    // Windows only lets the window in front hand over the keyboard - borrow its input so ours can take it
    static class Front
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);

        public static void Take(Form f, Control focus)
        {
            try
            {
                if (f.WindowState == FormWindowState.Minimized) ShowWindow(f.Handle, 9);
                IntPtr fg = GetForegroundWindow();
                uint other = GetWindowThreadProcessId(fg, IntPtr.Zero), me = GetCurrentThreadId();
                bool attached = other != 0 && other != me && AttachThreadInput(me, other, true);
                BringWindowToTop(f.Handle);
                SetForegroundWindow(f.Handle);
                if (attached) AttachThreadInput(me, other, false);
                f.Activate();
                if (focus != null) { focus.Focus(); TextBox tb = focus as TextBox; if (tb != null) tb.SelectAll(); }
            }
            catch { }
        }
    }

    static class Hotkey
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        public static bool Pressed(Keys k)
        {
            Keys key = k & Keys.KeyCode;
            if (key == Keys.None) return false;
            if (!Down((int)key)) return false;
            return Down(0x11) == ((k & Keys.Control) != 0) && Down(0x12) == ((k & Keys.Alt) != 0) && Down(0x10) == ((k & Keys.Shift) != 0);
        }

        public static string Text(Keys k)
        {
            Keys key = k & Keys.KeyCode;
            if (key == Keys.None) return "(none)";
            string t = "";
            if ((k & Keys.Control) != 0) t += "Ctrl + ";
            if ((k & Keys.Alt) != 0) t += "Alt + ";
            if ((k & Keys.Shift) != 0) t += "Shift + ";
            string n = key.ToString();
            if (n.Length == 2 && n[0] == 'D' && char.IsDigit(n[1])) n = n.Substring(1);
            return t + n;
        }
    }

    // click it, press the keys you want
    class HotkeyBox : TextBox
    {
        public Keys Value;
        public event EventHandler Changed;

        public HotkeyBox(Keys v)
        {
            Value = v; ReadOnly = true; Width = 200; Font = Theme.F(10.5f); Cursor = Cursors.Hand;
            BackColor = Theme.Card; ForeColor = Theme.Text;
            Text = Hotkey.Text(v);
            ShortcutsEnabled = false;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Text = "press the keys..."; }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Text = Hotkey.Text(Value); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey) return true;   // wait for the real key
            if (key == Keys.Escape) { Parent.Focus(); return true; }
            Value = key == Keys.Back || key == Keys.Delete ? Keys.None : keyData;   // Backspace: no hotkey
            Text = Hotkey.Text(Value);
            if (Changed != null) Changed(this, EventArgs.Empty);
            if (Parent != null) Parent.Focus();
            return true;
        }
    }

    // ======================================================================
    // Find the bookings of a spawn (TibiaLoot board) and pin them on screen
    // ======================================================================
    class SpawnSearch : Form
    {
        public Func<string> Server;                                // board id
        public Action<string, List<TibiaLoot.Reservation>> Pin;    // put a spawn's bookings on screen
        public static Point? LastPos;
        public static Size? LastSize;   // the size you gave it last time
        static readonly HashSet<string> lookedUp = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // asked TibiaData once already
        public static Func<string, string> SlugOf;   // spawn name -> its page name on TibiaLoot
        static List<string> cachedNames;
        static List<TibiaLoot.Reservation> cachedRes;
        static DateTime cachedAt = DateTime.MinValue;

        readonly TextBox q;
        readonly ListBox list;
        readonly FlowLayoutPanel detail;
        readonly Label status;
        List<string> names = new List<string>();
        List<TibiaLoot.Reservation> res = new List<TibiaLoot.Reservation>();
        readonly Font nameFont = Theme.F(10.5f, FontStyle.Bold), subFont = Theme.F(9f);

        public SpawnSearch()
        {
            Text = "TibiaTimers - bookings of a spawn";
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            if (LastPos != null)
                foreach (Screen sc in Screen.AllScreens)
                    if (sc.WorkingArea.IntersectsWith(new Rectangle(LastPos.Value, new Size(760, 560)))) { StartPosition = FormStartPosition.Manual; Location = LastPos.Value; break; }
            TopMost = true;
            BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F(10f);
            // big enough from the start: scaled to the text size and the screen
            Rectangle wa = Screen.FromPoint(LastPos ?? Cursor.Position).WorkingArea;
            int line = TextRenderer.MeasureText("Ag", Theme.F(10.5f)).Height;
            int want = Math.Max(1000, line * 52), wantH = Math.Max(720, line * 34);
            Size sz = LastSize ?? new Size(Math.Min(want, wa.Width - 80), Math.Min(wantH, wa.Height - 80));
            ClientSize = new Size(Math.Min(sz.Width, wa.Width - 40), Math.Min(sz.Height, wa.Height - 40));
            MinimumSize = new Size(560, 380);
            ResizeEnd += (s, e) => { LastSize = ClientSize; };
            KeyPreview = true;

            // search line
            Panel top = new Panel(); top.Dock = DockStyle.Top; top.Padding = new Padding(12, 12, 12, 8); top.BackColor = Theme.Bg;
            q = new TextBox(); q.Dock = DockStyle.Fill; q.Font = Theme.F(12f); q.BackColor = Theme.Card; q.ForeColor = Theme.Text; q.BorderStyle = BorderStyle.FixedSingle;
            top.Controls.Add(q);
            top.Height = q.PreferredHeight + 20;

            status = new Label(); status.Dock = DockStyle.Bottom; status.AutoSize = false; status.ForeColor = Theme.Muted; status.Font = Theme.F(9f);
            status.Padding = new Padding(12, 0, 12, 0); status.TextAlign = ContentAlignment.MiddleLeft;
            status.Height = TextRenderer.MeasureText("Ag", status.Font).Height + 12;
            status.Text = "Loading the spawns from TibiaLoot...";

            // left: all spawns (filtered while typing), right: the chosen one's bookings
            list = new ListBox();
            list.Dock = DockStyle.Left; list.Width = Math.Max(360, TextRenderer.MeasureText("Ab'Dendriel Wasp Cave (lower floor)", nameFont).Width + 40); list.BorderStyle = BorderStyle.None; list.BackColor = Theme.Side; list.ForeColor = Theme.Text;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = TextRenderer.MeasureText("Ag", nameFont).Height + TextRenderer.MeasureText("Ag", subFont).Height + 10;
            list.IntegralHeight = false;
            list.DrawItem += DrawSpawn;
            list.SelectedIndexChanged += (s, e) => ShowSpawn();
            detail = new FlowLayoutPanel();
            detail.Dock = DockStyle.Fill; detail.FlowDirection = FlowDirection.TopDown; detail.WrapContents = false; detail.AutoScroll = true;
            detail.Padding = new Padding(16, 6, 12, 12); detail.BackColor = Theme.Bg;

            Controls.Add(detail); Controls.Add(list); Controls.Add(status); Controls.Add(top);
            q.TextChanged += (s, e) => Filter();
            q.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Down && list.Items.Count > 0) { list.Focus(); if (list.SelectedIndex < 0) list.SelectedIndex = 0; e.Handled = true; }
                if (e.KeyCode == Keys.Enter && list.Items.Count > 0) { e.SuppressKeyPress = true; list.SelectedIndex = 0; }
            };
            ActiveControl = q;
            Shown += (s, e) => { Front.Take(this, q); LoadSpawns(); };
        }

        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }

        public void Bring() { Front.Take(this, q); }

        void LoadSpawns()
        {
            if (cachedNames != null && (DateTime.UtcNow - cachedAt).TotalMinutes < 2) { names = cachedNames; res = cachedRes; Filter(); return; }
            string server = Server != null ? Server() : "";
            if (string.IsNullOrEmpty(server)) { status.Text = "Set your TibiaLoot reservation board on the Bookings page first."; return; }
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                List<string> n = null; List<TibiaLoot.Reservation> r = null; string err = null;
                try
                {
                    string html = TibiaLoot.Get(TibiaLoot.BoardUrl(server, ""));
                    n = TibiaLoot.SpotNames(html);
                    r = TibiaLoot.Parse(html);
                }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed) return;
                        if (n == null) { status.Text = "Couldn't read TibiaLoot (" + err + ")"; return; }
                        names = n; res = r; cachedNames = n; cachedRes = r; cachedAt = DateTime.UtcNow;
                        Filter();
                    }));
                }
                catch { }
            });
        }

        Dictionary<string, List<TibiaLoot.Reservation>> bySpawn;
        List<TibiaLoot.Reservation> bySpawnOf;
        DateTime bySpawnAt;

        // bookings of one spawn, sorted - worked out once for all spawns (the list draws this for every line while scrolling)
        List<TibiaLoot.Reservation> Of(string spawn)
        {
            DateTime now = DateTime.Now;
            if (bySpawn == null || bySpawnOf != res || (now - bySpawnAt).TotalSeconds > 30)
            {
                bySpawn = new Dictionary<string, List<TibiaLoot.Reservation>>();
                foreach (TibiaLoot.Reservation r in res)
                {
                    if (r.End <= now) continue;
                    List<TibiaLoot.Reservation> x;
                    if (!bySpawn.TryGetValue(r.Spawn, out x)) bySpawn[r.Spawn] = x = new List<TibiaLoot.Reservation>();
                    x.Add(r);
                }
                foreach (List<TibiaLoot.Reservation> x in bySpawn.Values) x.Sort((a, b) => a.Start.CompareTo(b.Start));
                bySpawnOf = res; bySpawnAt = now;
            }
            List<TibiaLoot.Reservation> l;
            if (!bySpawn.TryGetValue(spawn, out l)) return new List<TibiaLoot.Reservation>();
            return l.FindAll(r => r.End > now);
        }

        void Filter()
        {
            string t = q.Text.Trim().ToLowerInvariant();
            string keep = list.SelectedItem as string;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (string n in names)
            {
                string nl = n.ToLowerInvariant();
                bool ok = true;
                foreach (string w in t.Split(' ')) if (w.Length > 0 && nl.IndexOf(w, StringComparison.Ordinal) < 0) ok = false;
                if (ok) list.Items.Add(n);
            }
            list.EndUpdate();
            if (keep != null && list.Items.Contains(keep)) list.SelectedItem = keep;
            else if (list.Items.Count == 1) list.SelectedIndex = 0;
            status.Text = list.Items.Count + " of " + names.Count + " spawns" + (t.Length > 0 ? " with \"" + q.Text.Trim() + "\"" : "") + "   -   type to search, click one for its bookings";
        }

        // one line: name; under it: free / taken by ... until ... / next ...
        void DrawSpawn(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            string n = (string)list.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush bg = new SolidBrush(sel ? Theme.CardHover : Theme.Side)) e.Graphics.FillRectangle(bg, e.Bounds);
            int nh = TextRenderer.MeasureText("Ag", nameFont).Height;
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            Rectangle r1 = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - 16, nh);
            TextRenderer.DrawText(e.Graphics, n, nameFont, r1, Theme.Text, f);
            List<TibiaLoot.Reservation> l = Of(n);
            DateTime now = DateTime.Now;
            string sub; Color c;
            if (l.Count > 0 && now >= l[0].Start) { sub = "taken: " + l[0].Who + " until " + l[0].End.ToString("HH:mm") + (l.Count > 1 ? "   (+" + (l.Count - 1) + ")" : ""); c = Theme.Accent; }
            else if (l.Count > 0) { sub = "free until " + When(l[0].Start, now) + " - then " + l[0].Who; c = Theme.Green; }
            else { sub = "free - no bookings"; c = Theme.Green; }
            TextRenderer.DrawText(e.Graphics, sub, subFont, new Rectangle(r1.X, r1.Bottom + 2, r1.Width, e.Bounds.Bottom - r1.Bottom - 2), c, f);
        }

        static string When(DateTime t, DateTime now)
        {
            string day = t.Date == now.Date ? "" : t.Date == now.Date.AddDays(1) ? "tomorrow " : t.ToString("ddd ", CultureInfo.InvariantCulture);
            return day + t.ToString("HH:mm");
        }

        void ShowSpawn()
        {
            string n = list.SelectedItem as string;
            detail.SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in detail.Controls) old.Add(c);
            detail.Controls.Clear();
            foreach (Control c in old) c.Dispose();
            try { Fill(n); }
            finally { detail.ResumeLayout(true); }
        }

        void Fill(string n)
        {
            if (n == null) return;
            DateTime now = DateTime.Now;
            Label h = new Label(); h.Text = n; h.AutoSize = true; h.MaximumSize = new Size(Math.Max(200, detail.ClientSize.Width - 30), 0);
            h.Font = Theme.F(13f, FontStyle.Bold); h.ForeColor = Theme.Text; h.Margin = new Padding(0, 4, 0, 8);
            detail.Controls.Add(h);
            List<TibiaLoot.Reservation> l = Of(n);
            foreach (SpawnTime.Row row in SpawnTime.Rows(l, now))
            {
                if (row.Day != null)
                {
                    Label d = new Label(); d.Text = row.Day; d.AutoSize = true; d.Font = Theme.F(8.5f, FontStyle.Bold); d.ForeColor = Theme.Muted; d.Margin = new Padding(0, 8, 0, 2);
                    detail.Controls.Add(d);
                    continue;
                }
                detail.Controls.Add(new BookingRow(row.Parts));
            }
            FlowLayoutPanel btns = new FlowLayoutPanel(); btns.AutoSize = true; btns.Margin = new Padding(0, 12, 0, 0);
            FlatBtn pin = new FlatBtn("Show on screen", true);
            string spn = n;
            pin.Click += (s, e) => { if (Pin != null) Pin(spn, Of(spn)); };
            btns.Controls.Add(pin);
            // booking itself happens on TibiaLoot (you're logged in there with Discord)
            string slug = null;
            foreach (TibiaLoot.Reservation r in res) if (r.Spawn == n && r.Slug.Length > 0) { slug = r.Slug; break; }
            if (slug == null) slug = SlugOf != null ? SlugOf(n) : null;
            FlatBtn book = new FlatBtn("Book on TibiaLoot", false);
            string server = Server != null ? Server() : "";
            string url = slug != null ? "https://tibialoot.com/servers/" + server + "/spots/" + slug : "https://tibialoot.com/servers/" + server + "/reservations?q=" + Uri.EscapeDataString(n);
            book.Click += (s, e) => { try { System.Diagnostics.Process.Start(url); } catch { } };
            btns.Controls.Add(book);
            detail.Controls.Add(btns);
            // levels / vocations of the people on it (then draw again)
            // each name is asked only once - a name TibiaData doesn't know used to redraw the page over and over (the window froze)
            List<string> who = new List<string>();
            lock (lookedUp)
                foreach (TibiaLoot.Reservation r in l)
                    foreach (string w in r.Who.Split('/'))
                    {
                        string ww = w.Trim();
                        if (ww.Length > 0 && !Presence.Known(ww) && lookedUp.Add(ww)) who.Add(ww);
                    }
            if (who.Count > 0)
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    bool any = false;
                    foreach (string w in who) { try { Presence.Lookup(w); if (Presence.Known(w)) any = true; } catch { } }
                    if (!any) return;
                    try { BeginInvoke((Action)(() => { if (!IsDisposed && list.SelectedItem as string == spn) ShowSpawn(); })); } catch { }
                });
        }

        // "18:25 - 19:59   Superego Thora 650 EK" - name green online / red offline, level + vocation in its colour
        class BookingRow : Control
        {
            readonly List<KeyValuePair<string, Color>> parts = new List<KeyValuePair<string, Color>>();
            public BookingRow(List<KeyValuePair<string, Color>> p)
            {
                Font = Theme.F(10.5f);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                parts.AddRange(p);
                int w = 0;
                foreach (var q in parts) w += TextRenderer.MeasureText(q.Key, Font, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                Size = new Size(w + 4, TextRenderer.MeasureText("Ag", Font).Height + 6);
                Margin = new Padding(0, 0, 0, 2);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(Theme.Bg);
                int x = 0;
                foreach (var p in parts)
                {
                    TextRenderer.DrawText(e.Graphics, p.Key, Font, new Point(x, 3), p.Value, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                    x += TextRenderer.MeasureText(p.Key, Font, new Size(9999, 99), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                }
            }
        }
    }

    // ======================================================================
    // Ctrl + Alt + T: paste a raid message / own timer / stopwatch
    // ======================================================================
    class QuickWindow : Form
    {
        public Action<QuickItem> Start;
        public static Point? LastPos;   // set from the settings; the window opens where it was last
        readonly Panel body = new Panel();
        readonly FlatBtn bRaid, bTimer, bWatch;

        public QuickWindow(string page)
        {
            Text = "TibiaTimers - quick timer";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            if (LastPos != null)
            {
                Rectangle at = new Rectangle(LastPos.Value, new Size(560, 300));
                foreach (Screen sc in Screen.AllScreens)
                    if (sc.WorkingArea.IntersectsWith(at)) { StartPosition = FormStartPosition.Manual; Location = LastPos.Value; break; }
            }
            TopMost = true;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.F(10f);
            ClientSize = new Size(560, 330);
            KeyPreview = true;

            FlowLayoutPanel top = new FlowLayoutPanel();
            top.Dock = DockStyle.Top; top.Height = 46; top.Padding = new Padding(10, 8, 10, 0); top.BackColor = Theme.Bg;
            bRaid = new FlatBtn("Paste raid message", false);
            bTimer = new FlatBtn("Timer", false);
            bWatch = new FlatBtn("Stopwatch", false);
            bRaid.Click += (s, e) => ShowPage("raid");
            bTimer.Click += (s, e) => ShowPage("timer");
            bWatch.Click += (s, e) => ShowPage("stopwatch");
            top.Controls.Add(bRaid); top.Controls.Add(bTimer); top.Controls.Add(bWatch);
            body.Dock = DockStyle.Fill; body.Padding = new Padding(12); body.BackColor = Theme.Bg;
            Controls.Add(body);
            Controls.Add(top);
            ShowPage(page);
            Shown += (s, e) => Bring();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        Label L(string t, bool muted)
        {
            Label l = new Label(); l.Text = t; l.AutoSize = true; l.ForeColor = muted ? Theme.Muted : Theme.Text; l.Font = Theme.F(muted ? 9.5f : 10f);
            l.MaximumSize = new Size(520, 0);   // long hints wrap instead of pushing everything out of the window
            l.UseMnemonic = false;
            return l;
        }

        TextBox T(int w)
        {
            TextBox t = new TextBox(); t.Width = w; t.Font = Theme.F(11f);
            return t;
        }

        public void Bring() { Front.Take(this, ActiveControl); }

        static void Mark(FlatBtn b, bool on)
        {
            b.BackColor = on ? Theme.Accent : Theme.Card;
            b.ForeColor = on ? Color.FromArgb(20, 20, 20) : Theme.Text;
        }

        void ShowPage(string page)
        {
            Mark(bRaid, page == "raid"); Mark(bTimer, page == "timer"); Mark(bWatch, page == "stopwatch");
            body.Controls.Clear();
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Fill; f.FlowDirection = FlowDirection.TopDown; f.WrapContents = false; f.BackColor = Theme.Bg;
            f.AutoScroll = true;   // never anything out of reach
            body.Controls.Add(f);
            page_f = f;

            if (page == "raid")
            {
                f.Controls.Add(L("Paste the raid message(s) - with Tibia's time in front (e.g. \"19:05 The seals on Ferumbras' old citadel are glowing...\").", true));
                TextBox box = T(520); box.Multiline = true; box.Height = 150; box.ScrollBars = ScrollBars.Vertical; box.Font = Theme.F(10f);
                Label found = L("", false); found.MaximumSize = new Size(520, 0);
                FlatBtn go = new FlatBtn("Start", true); go.Enabled = false;
                RaidHit hit = null;
                box.TextChanged += (s, e) =>
                {
                    hit = Raids.Find(box.Text, DateTime.Now);
                    if (hit == null) { found.Text = box.Text.Trim().Length == 0 ? "" : "No raid recognised in that."; go.Enabled = false; return; }
                    found.Text = hit.Raid.Name + "  -  message " + (MsgNumber(hit) + 1) + " of " + MsgCount(hit.Raid) + " at " + hit.At.ToString("HH:mm:ss") +
                                 (hit.Raid.City.Length > 0 ? "  (" + hit.Raid.City + ")" : "");
                    go.Enabled = true;
                };
                go.Click += (s, e) =>
                {
                    if (hit == null) return;
                    QuickItem it = new QuickItem();
                    it.Kind = "raid"; it.Raid = hit; it.Title = hit.Raid.Name; it.Start = hit.Start;
                    it.Pictures.AddRange(hit.Raid.Mobs);
                    if (Start != null) Start(it);
                    Close();
                };
                f.Controls.Add(box); f.Controls.Add(found); f.Controls.Add(go);
                found.SizeChanged += (s, e) => FitToContent();
                ActiveControl = box;
                FitToContent();
                return;
            }

            bool timer = page == "timer";
            TextBox time = null;
            Label parsed = null;
            if (timer)
            {
                f.Controls.Add(L("How long", true));
                time = T(200);
                parsed = L("e.g. 15m, 15 min, 1h, 1 hour 30 min, 90s, 1:30", true);
                parsed.Margin = new Padding(3, 2, 3, 10);
                f.Controls.Add(time); f.Controls.Add(parsed);
            }
            f.Controls.Add(L("What for (can stay empty)", true));
            TextBox reason = T(300);
            f.Controls.Add(reason);
            Label ph = L("Picture (optional): item / creature name, a link (e.g. imgur) or drop a picture here", true);
            ph.Margin = new Padding(3, 10, 3, 0);
            f.Controls.Add(ph);
            TextBox pic = T(300);
            AcceptPictures(pic);
            f.Controls.Add(pic);
            FlatBtn start = new FlatBtn(timer ? "Start timer" : "Start stopwatch", true);
            start.Margin = new Padding(0, 14, 0, 0);
            f.Controls.Add(start);
            if (timer)
            {
                TextBox tb = time; Label pl = parsed;
                tb.TextChanged += (s, e) =>
                {
                    TimeSpan? d = Durations.Parse(tb.Text);
                    pl.Text = tb.Text.Trim().Length == 0 ? "e.g. 15m, 15 min, 1h, 1 hour 30 min, 90s, 1:30" : d == null ? "Not understood" : "= " + Durations.Text(d.Value) + "  (until " + DateTime.Now.Add(d.Value).ToString("HH:mm") + ")";
                    start.Enabled = d != null;
                };
                start.Enabled = false;
            }
            Action go2 = () =>
            {
                QuickItem it = new QuickItem();
                it.Kind = timer ? "timer" : "stopwatch";
                it.Title = reason.Text.Trim();
                it.Start = DateTime.Now;
                if (timer)
                {
                    TimeSpan? d = Durations.Parse(time.Text);
                    if (d == null) return;
                    it.End = it.Start.Add(d.Value);
                    if (it.Title.Length == 0) it.Title = "Timer " + Durations.Text(d.Value);
                }
                else if (it.Title.Length == 0) it.Title = "Stopwatch";
                if (pic.Text.Trim().Length > 0) it.Pictures.Add(pic.Text.Trim());
                if (Start != null) Start(it);
                Close();
            };
            start.Click += (s, e) => go2();
            KeyEventHandler enter = (s, e) => { if (e.KeyCode == Keys.Enter && start.Enabled) { e.SuppressKeyPress = true; go2(); } };
            reason.KeyDown += enter; pic.KeyDown += enter;
            if (time != null) time.KeyDown += enter;
            ActiveControl = timer ? time : reason;
            FitToContent();
        }

        FlowLayoutPanel page_f;

        // the window is as tall as what's on the page (never cut off), at most the screen
        void FitToContent()
        {
            if (page_f == null) return;
            int need = 46 + 24;
            foreach (Control c in page_f.Controls) need += c.Height + c.Margin.Vertical;
            Rectangle wa = Screen.FromPoint(Location.IsEmpty ? Cursor.Position : Location).WorkingArea;
            int h = Math.Min(Math.Max(220, need + 8), wa.Height - 60);
            int w = 560;
            if (ClientSize.Height != h || ClientSize.Width != w) ClientSize = new Size(w, h);
            if (Bottom > wa.Bottom && StartPosition == FormStartPosition.Manual) Top = Math.Max(wa.Top, wa.Bottom - Height);
        }

        // drop a picture file, a picture from the browser or a link onto the box
        static void AcceptPictures(TextBox box)
        {
            box.AllowDrop = true;
            box.DragEnter += (s, e) =>
            {
                IDataObject d = e.Data;
                e.Effect = d.GetDataPresent(DataFormats.FileDrop) || d.GetDataPresent(DataFormats.Bitmap) || d.GetDataPresent(DataFormats.UnicodeText) || d.GetDataPresent(DataFormats.Html)
                    ? DragDropEffects.Copy : DragDropEffects.None;
            };
            box.DragDrop += (s, e) =>
            {
                string v = DroppedPicture(e.Data);
                if (v != null) box.Text = v;
            };
        }

        static string DroppedPicture(IDataObject d)
        {
            try
            {
                if (d.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = d.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0) return files[0];
                }
                // dragged out of a browser: the picture's address
                if (d.GetDataPresent(DataFormats.Html))
                {
                    string html = d.GetData(DataFormats.Html) as string ?? "";
                    Match m = Regex.Match(html, "<img[^>]+src=\"([^\"]+)\"", RegexOptions.IgnoreCase);
                    if (m.Success && m.Groups[1].Value.StartsWith("http")) return System.Net.WebUtility.HtmlDecode(m.Groups[1].Value);
                }
                if (d.GetDataPresent(DataFormats.UnicodeText))
                {
                    string t = (d.GetData(DataFormats.UnicodeText) as string ?? "").Trim();
                    if (t.StartsWith("http")) return t.Split('\n')[0].Trim();
                }
                if (d.GetDataPresent(DataFormats.Bitmap))
                {
                    Image im = d.GetData(DataFormats.Bitmap) as Image;
                    if (im != null)
                    {
                        string dir = Path.Combine(IconStore.Folder, "quick");
                        Directory.CreateDirectory(dir);
                        string f = Path.Combine(dir, "drop_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                        im.Save(f, System.Drawing.Imaging.ImageFormat.Png);
                        return f;
                    }
                }
            }
            catch { }
            return null;
        }

        static int MsgCount(Raid r) { int n = 0; foreach (var e in r.Events) if (e.Value.Length > 0) n++; return n; }
        static int MsgNumber(RaidHit h) { int n = 0; for (int i = 0; i < h.Index; i++) if (h.Raid.Events[i].Value.Length > 0) n++; return n; }
    }
}
