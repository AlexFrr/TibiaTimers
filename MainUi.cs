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
            Size = new Size(620, string.IsNullOrEmpty(hint) ? 34 : 50);
            Margin = new Padding(0, 0, 0, 6);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF track = new RectangleF(2, 8, 40, 20);
            using (GraphicsPath p = Theme.Round(track, 10))
            using (SolidBrush b = new SolidBrush(Checked ? Theme.Accent : Theme.Border))
                g.FillPath(b, p);
            float kx = Checked ? track.Right - 18 : track.X + 2;
            using (SolidBrush k = new SolidBrush(Color.White)) g.FillEllipse(k, kx, track.Y + 2, 16, 16);
            TextRenderer.DrawText(g, Text, Theme.F(10f), new Point(54, 7), Enabled ? Theme.Text : Theme.Muted);
            if (!string.IsNullOrEmpty(Hint))
                TextRenderer.DrawText(g, Hint, Theme.F(8.5f), new Point(54, 28), Theme.Muted);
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
            TextRenderer.DrawText(g, Text, Theme.F(10f, Selected ? FontStyle.Bold : FontStyle.Regular), new Rectangle(52, 0, Width - 56, Height), c, TextFormatFlags.VerticalCenter);
        }
    }

    partial class App
    {
        MainForm mainForm;
        string lastInput = "nothing yet";

        void OpenMain(string page)
        {
            if (mainForm == null || mainForm.IsDisposed) mainForm = new MainForm(this);
            mainForm.ShowPage(page ?? "timers");
            if (!mainForm.Visible) mainForm.Show();
            if (mainForm.WindowState == FormWindowState.Minimized) mainForm.WindowState = FormWindowState.Normal;
            mainForm.Activate();
        }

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
            string page = "timers";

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
                    TextRenderer.DrawText(e.Graphics, "TibiaTimers", Theme.F(13f, FontStyle.Bold), new Point(58, 16), Theme.Text);
                    TextRenderer.DrawText(e.Graphics, "v" + Updater.CurrentText, Theme.F(8.5f), new Point(60, 40), Theme.Muted);
                };
                FlowLayoutPanel navPanel = new FlowLayoutPanel();
                navPanel.Dock = DockStyle.Fill;
                navPanel.FlowDirection = FlowDirection.TopDown;
                navPanel.WrapContents = false;
                navPanel.BackColor = Theme.Side;
                navPanel.Padding = new Padding(0, 6, 0, 0);
                AddNav(navPanel, "\uE916", "Timers", "timers");
                AddNav(navPanel, "\uE790", "Appearance", "look");
                AddNav(navPanel, "\uE7F4", "Behaviour", "behaviour");
                AddNav(navPanel, "\uE767", "Sounds", "sounds");
                AddNav(navPanel, "\uE77B", "Profiles", "profiles");
                AddNav(navPanel, "\uE713", "App & updates", "app");
                AddNav(navPanel, "\uE897", "How to use", "help");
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

                content = new Panel();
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
                page = key;
                foreach (NavItem n in nav) { n.Selected = n.Key == key; n.Invalidate(); }
                RefreshPage();
            }

            public void RefreshPage()
            {
                int scroll = content.VerticalScroll.Value;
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
                    case "look": pageTitle.Text = "Appearance"; BuildLook(f); break;
                    case "behaviour": pageTitle.Text = "Behaviour"; BuildBehaviour(f); break;
                    case "sounds": pageTitle.Text = "Sounds"; BuildSounds(f); break;
                    case "profiles": pageTitle.Text = "Profiles"; BuildProfiles(f); break;
                    case "app": pageTitle.Text = "App & updates"; BuildApp(f); break;
                    case "help": pageTitle.Text = "How to use"; BuildHelp(f); break;
                    default: pageTitle.Text = "Timers"; BuildTimers(f); break;
                }
                content.Controls.Add(f);
                content.ResumeLayout();
                try { content.VerticalScroll.Value = Math.Min(scroll, content.VerticalScroll.Maximum); } catch { }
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
                f.Controls.Add(Note("Take a screenshot in Tibia, then set up your slots on it. Clicking a slot or pressing its hotkey in Tibia starts the timer next to it."));
                FlowLayoutPanel r = Row();
                FlatBtn setup = new FlatBtn("\u2795  Set up slots from latest screenshot", true);
                setup.Click += (s, e) => app.OpenSetup();
                FlatBtn pick = new FlatBtn("Pick a screenshot...", false);
                pick.Click += (s, e) => app.OpenSetupPick();
                FlatBtn keyOnly = new FlatBtn("Add key-only timer", false);
                keyOnly.Click += (s, e) => { app.AddKeyOnly(this); RefreshPage(); };
                FlatBtn track = new FlatBtn("Track a spell / item", false);
                track.Click += (s, e) =>
                {
                    string n = InputForm.Ask("Track a spell / item",
                        "Name or spell words, e.g. \"exori gran ico\" or \"Bullseye Potion\".\n\n" +
                        "A box stays on screen and shows the cooldown whenever you use it through a slot, hotkey or multi action you set up here. 0:00 = ready.",
                        "", GameDb.Suggestions());
                    if (n.Trim().Length == 0) return;
                    app.AddTracker(n);
                    RefreshPage();
                };
                r.Controls.Add(setup); r.Controls.Add(pick); r.Controls.Add(keyOnly); r.Controls.Add(track);
                f.Controls.Add(r);

                // trackers
                List<Extra> trackers = app.settings.Extras.FindAll(x => x.Track);
                if (trackers.Count > 0)
                {
                    f.Controls.Add(Section("Tracked spells / items  (" + trackers.Count + ")"));
                    foreach (Extra tx in trackers) f.Controls.Add(TrackerRow(tx));
                }

                List<Zone> zones = app.settings.Zones;
                f.Controls.Add(Section("Your timers  (" + zones.Count + ")" + "   -   profile: " + app.settings.Active));
                if (zones.Count == 0)
                {
                    f.Controls.Add(Note("No timers yet. Press 'Set up slots from latest screenshot' above."));
                    return;
                }
                foreach (Zone z in zones) f.Controls.Add(TimerRow(z));
            }

            Control TrackerRow(Extra ex)
            {
                Panel p = new Panel();
                p.Size = new Size(660, 52);
                p.BackColor = Theme.Card;
                p.Margin = new Padding(0, 0, 0, 6);
                Bitmap icon = Wiki.CachedImage(ex.Name);
                DbEntry de = GameDb.Find(ex.Name);
                bool covered = false; // is it used by any slot / hotkey / multi action?
                string k = Extra.Canon(ex.Name);
                foreach (Zone z in app.settings.Zones)
                {
                    if (z.Disabled) continue;
                    if (!z.Multi && Extra.Canon(z.Name) == k) covered = true;
                    if (z.Multi) foreach (Zone.MultiAction a in z.ActionList) if (Extra.Canon(a.Name) == k) covered = true;
                }
                p.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    if (icon != null) g.DrawImage(icon, new Rectangle(12, 10, 32, 32));
                    else using (SolidBrush b = new SolidBrush(Theme.Border)) g.FillRectangle(b, 12, 10, 32, 32);
                    TextRenderer.DrawText(g, ex.Name, Theme.F(10.5f, FontStyle.Bold), new Point(56, 6), Theme.Text);
                    string sub = (de != null ? "cooldown " + Zone.TimeText(de.Shown) : "unknown cooldown") + "   \u00B7   " +
                                 (covered ? "used by your slots / hotkeys" : "not on any slot or hotkey yet - it can't start");
                    TextRenderer.DrawText(g, sub, Theme.F(9f), new Point(56, 28), covered ? Theme.Muted : Theme.Accent);
                    TextRenderer.DrawText(g, "always show", Theme.F(8.5f), new Point(p.Width - 140, 18), Theme.Muted);
                };
                p.Disposed += (s, e) => { if (icon != null) icon.Dispose(); };

                FlatBtn del = new FlatBtn("Remove", false);
                del.MinimumSize = new Size(0, 30);
                del.Location = new Point(p.Width - 240, 11);
                del.Click += (s, e) => { app.settings.Extras.Remove(ex); app.settings.Save(); RefreshPage(); };
                p.Controls.Add(del);

                Toggle on = new Toggle("", ex.Always, null);
                on.Size = new Size(46, 34);
                on.Location = new Point(p.Width - 52, 9);
                on.BackColor = Theme.Card;
                on.CheckedChanged += (s, e) => { ex.Always = on.Checked; app.settings.Save(); };
                p.Controls.Add(on);
                return p;
            }

            Control TimerRow(Zone z)
            {
                Panel p = new Panel();
                p.Size = new Size(660, 62);
                p.BackColor = Theme.Card;
                p.Margin = new Padding(0, 0, 0, 6);
                Bitmap icon = IconStore.DisplayImage(z);
                p.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    if (icon != null)
                    {
                        using (SolidBrush bb = new SolidBrush(Color.Black)) g.FillRectangle(bb, 12, 11, 40, 40);
                        g.DrawImage(icon, new Rectangle(12, 11, 40, 40));
                    }
                    else using (SolidBrush b = new SolidBrush(Theme.Border)) g.FillRectangle(b, 12, 11, 40, 40);
                    TextRenderer.DrawText(g, z.Name + (z.Disabled ? "   (off)" : ""), Theme.F(10.5f, FontStyle.Bold), new Point(64, 10), z.Disabled ? Theme.Muted : Theme.Text);
                    if (z.Disabled) using (SolidBrush dim = new SolidBrush(Color.FromArgb(150, Theme.Card))) g.FillRectangle(dim, 12, 11, 40, 40);
                    string by = z.KeyOnly ? "" : (z.OnClick ? "click" : "");
                    if (z.Key != Keys.None) by += (by.Length > 0 ? " or " : "") + z.KeyName;
                    string sub = Zone.TimeText(z.Seconds) + "   \u00B7   " + (by.Length > 0 ? by : "no trigger") + "   \u00B7   " +
                                 (z.IsSpell ? "Spell" : "Item") + (z.KeyOnly ? "   \u00B7   key-only" : "") +
                                 (z.WarnSec > 0 ? "   \u00B7   warns " + z.WarnSec + "s before" : "");
                    if (z.Multi)
                    {
                        List<string> an = new List<string>();
                        foreach (Zone.MultiAction ma in z.ActionList) an.Add(ma.Name + " " + Zone.TimeText(ma.Seconds));
                        sub = "Multi action:  " + (an.Count > 0 ? string.Join("  \u2192  ", an.ToArray()) : "add actions (Edit)") + "   \u00B7   " + (by.Length > 0 ? by : "no trigger");
                    }
                    TextRenderer.DrawText(g, sub, Theme.F(9f), new Point(64, 34), Theme.Muted);
                };
                p.Disposed += (s, e) => { if (icon != null) icon.Dispose(); };

                FlowLayoutPanel b2 = new FlowLayoutPanel();
                b2.FlowDirection = FlowDirection.RightToLeft;
                b2.BackColor = Theme.Card;
                b2.Size = new Size(260, 40);
                b2.Location = new Point(p.Width - 322, 14);

                // on / off switch at the end
                Toggle on = new Toggle("", !z.Disabled, null);
                on.Size = new Size(46, 34);
                on.Location = new Point(p.Width - 52, 16);
                on.BackColor = Theme.Card;
                on.CheckedChanged += (s, e) =>
                {
                    z.Disabled = !on.Checked;
                    app.settings.Save();
                    if (z.Disabled) app.StopGroup(z.ItemKey);
                    p.Invalidate();
                };
                p.Controls.Add(on);
                FlatBtn del = new FlatBtn("Delete", false);
                del.Click += (s, e) =>
                {
                    if (MessageBox.Show(this, "Delete \"" + z.Name + "\"?", "TibiaTimers", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    app.settings.Zones.Remove(z);
                    app.settings.Save();
                    app.RefreshBoxes();
                    RefreshPage();
                };
                FlatBtn edit = new FlatBtn("Edit", false);
                edit.Click += (s, e) => { app.EditZone(z, this); RefreshPage(); };
                FlatBtn test = new FlatBtn("\u25B6 Test", false);
                test.Click += (s, e) => { app.Trigger(z); app.lastInput = "Test: " + z.Name; };
                foreach (FlatBtn b in new FlatBtn[] { del, edit, test }) { b.MinimumSize = new Size(0, 30); b.Margin = new Padding(6, 0, 0, 0); }
                b2.Controls.Add(del); b2.Controls.Add(edit); b2.Controls.Add(test);
                p.Controls.Add(b2);
                return p;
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
                Slider sl = new Slider(30, 100, st.BoxOpacity);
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
                f.Controls.Add(Note("Each profile has its own slots, timers and positions - e.g. one per character."));
                AddToggle(f, "Switch automatically by character name", st.AutoProfile,
                    "A profile named exactly like the character you log in with is picked by itself.", v => st.AutoProfile = v);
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
                    p.Paint += (s, e) =>
                    {
                        if (active) using (SolidBrush a = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(a, 0, 0, 4, p.Height);
                        TextRenderer.DrawText(e.Graphics, pn, Theme.F(10.5f, FontStyle.Bold), new Point(18, 8), active ? Theme.Accent : Theme.Text);
                        TextRenderer.DrawText(e.Graphics, count + " timers" + (active ? "   \u00B7   active" : ""), Theme.F(9f), new Point(18, 28), Theme.Muted);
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
                r.Controls.Add(nw); r.Controls.Add(cp); r.Controls.Add(rn); r.Controls.Add(dl);
                f.Controls.Add(r);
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
