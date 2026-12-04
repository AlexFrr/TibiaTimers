// Timer list (incl. key-only timers), appearance settings and the sound picker.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TibiaTimers
{
    // how timer boxes look (set from Settings, read by every TimerWindow)
    static class Look
    {
        public static string Style = "box";   // box | bar
        public static int Opacity = 93;       // 30-100
        public static bool ShowIcon = true;
        public static bool ShowName = false;
    }

    // Combo with Windows sounds / no sound / your own file + Test button
    class SoundPicker : FlowLayoutPanel
    {
        readonly ComboBox box;
        string custom;
        public Func<int> Volume = () => 80;

        public SoundPicker(string value, bool allowDefault)
        {
            AutoSize = true;
            WrapContents = false;
            Margin = new Padding(0);
            box = new ComboBox();
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.Width = 180;
            if (allowDefault) box.Items.Add("Default");
            foreach (string b in Sounds.BuiltIn) box.Items.Add(b);
            box.Items.Add("No sound");
            box.Items.Add("Your own file...");
            Button test = new Button();
            test.Text = "\u25B6";
            test.Width = 30;
            test.Click += (s, e) => Sounds.Play(Value, Volume());
            box.SelectionChangeCommitted += (s, e) => { if (box.SelectedItem.ToString().StartsWith("Your own")) Browse(); };
            Controls.Add(box);
            Controls.Add(test);
            Value = value;
        }

        void Browse()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Pick a sound";
                d.Filter = "Sounds|*.wav;*.mp3|All files|*.*";
                if (d.ShowDialog(FindForm()) == DialogResult.OK) Value = d.FileName;
                else Value = custom ?? "";
            }
        }

        public string Value
        {
            get
            {
                string t = box.SelectedItem == null ? "Default" : box.SelectedItem.ToString();
                if (t == "Default") return "";
                if (t == "No sound") return "none";
                if (t.StartsWith("Your own") || (custom != null && t == System.IO.Path.GetFileName(custom))) return custom ?? "";
                return "builtin:" + t;
            }
            set
            {
                // remove an old custom entry
                for (int i = box.Items.Count - 1; i >= 0; i--)
                {
                    string t = box.Items[i].ToString();
                    if (t != "Default" && t != "No sound" && !t.StartsWith("Your own") && Array.IndexOf(Sounds.BuiltIn, t) < 0) box.Items.RemoveAt(i);
                }
                custom = null;
                if (string.IsNullOrEmpty(value)) box.SelectedItem = box.Items.Contains("Default") ? "Default" : "Exclamation";
                else if (value == "none") box.SelectedItem = "No sound";
                else if (value.StartsWith("builtin:")) box.SelectedItem = value.Substring(8);
                else
                {
                    custom = value;
                    string n = System.IO.Path.GetFileName(value);
                    box.Items.Insert(box.Items.Count - 1, n);
                    box.SelectedItem = n;
                }
                if (box.SelectedIndex < 0) box.SelectedIndex = 0;
            }
        }
    }

    // ======================================================================
    // All timers of the profile, incl. ones you start only by a key
    // ======================================================================
    class TimersForm : Form
    {
        readonly ListView list;
        readonly Func<List<Zone>> getZones;
        readonly Func<Rectangle> getClient;
        public Action Changed;
        public Action<Zone> StartNow;

        public TimersForm(Func<List<Zone>> zones, Func<Rectangle> client)
        {
            getZones = zones;
            getClient = client;
            Text = "TibiaTimers - Timers";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(820, 480);

            list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.Dock = DockStyle.Fill;
            list.Columns.Add("Name", 200);
            list.Columns.Add("Time", 70);
            list.Columns.Add("Starts by", 200);
            list.Columns.Add("Type", 60);
            list.Columns.Add("Sound", 140);
            list.Columns.Add("Warning", 90);
            list.DoubleClick += (s, e) => EditSelected();

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.AutoSize = true;
            bar.Padding = new Padding(6);
            Button add = B("Add key-only timer...");
            add.Click += (s, e) => AddKeyOnly();
            Button edit = B("Edit...");
            edit.Click += (s, e) => EditSelected();
            Button del = B("Delete");
            del.Click += (s, e) => DeleteSelected();
            Button start = B("Start now (test)");
            start.Click += (s, e) => { Zone z = Selected(); if (z != null && StartNow != null) StartNow(z); };
            bar.Controls.Add(add);
            bar.Controls.Add(edit);
            bar.Controls.Add(del);
            bar.Controls.Add(start);

            Label hint = new Label();
            hint.Dock = DockStyle.Bottom;
            hint.AutoSize = true;
            hint.Padding = new Padding(8);
            hint.Text = "Slot timers come from setup (double-click the tray icon). Key-only timers have no slot: they start when you press their key in Tibia, and their box can be moved with Ctrl + drag like any other.";

            Controls.Add(list);
            Controls.Add(hint);
            Controls.Add(bar);
            Fill();
        }

        static Button B(string t) { Button b = new Button(); b.Text = t; b.AutoSize = true; b.MinimumSize = new Size(0, 30); return b; }

        void Fill()
        {
            list.Items.Clear();
            foreach (Zone z in getZones())
            {
                string by = z.KeyOnly ? "" : (z.OnClick ? "click on slot" : "");
                if (z.Key != Keys.None) by += (by.Length > 0 ? " or " : "") + z.KeyName;
                ListViewItem it = new ListViewItem(new string[] {
                    z.Name + (z.KeyOnly ? "  (key-only)" : ""), Zone.TimeText(z.Seconds), by.Length > 0 ? by : "-",
                    z.IsSpell ? "Spell" : "Item", Sounds.Describe(z.Sound),
                    z.WarnSec > 0 ? z.WarnSec + " s before" : "-" });
                it.Tag = z;
                list.Items.Add(it);
            }
        }

        Zone Selected()
        {
            return list.SelectedItems.Count == 0 ? null : (Zone)list.SelectedItems[0].Tag;
        }

        void AddKeyOnly()
        {
            Zone z = new Zone();
            z.KeyOnly = true;
            z.OnClick = false;
            z.Name = "";
            z.W = 32; z.H = 32;
            Rectangle c = getClient();
            Size cs = c.IsEmpty ? new Size(1280, 720) : c.Size;
            z.RefW = cs.Width; z.RefH = cs.Height;
            int n = 0;
            foreach (Zone o in getZones()) if (o.KeyOnly) n++;
            z.X = cs.Width / 2 - 60; z.Y = 60 + n * 40;
            z.CustomPos = true; z.OffX = 0; z.OffY = 0;
            using (ZoneDialog d = new ZoneDialog(z, null, true, null))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (z.Key == Keys.None)
                {
                    MessageBox.Show(this, "A key-only timer needs a key - set one with 'Set key...'.", "TibiaTimers");
                    return;
                }
                LearnedIcon li = IconStore.Find(z.Name);
                if (li != null) z.Icon = li.File;
                getZones().Add(z);
            }
            Fill();
            if (Changed != null) Changed();
        }

        void EditSelected()
        {
            Zone z = Selected();
            if (z == null) return;
            Bitmap icon = IconStore.LoadImage(z.Icon);
            try
            {
                Zone copy = z.Clone();
                using (ZoneDialog d = new ZoneDialog(copy, icon, false, null))
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    List<Zone> zones = getZones();
                    int i = zones.IndexOf(z);
                    if (d.DeleteRequested) zones.RemoveAt(i);
                    else zones[i] = copy;
                }
            }
            finally { if (icon != null) icon.Dispose(); }
            Fill();
            if (Changed != null) Changed();
        }

        void DeleteSelected()
        {
            Zone z = Selected();
            if (z == null) return;
            if (MessageBox.Show(this, "Delete \"" + z.Name + "\"?", "TibiaTimers", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            getZones().Remove(z);
            Fill();
            if (Changed != null) Changed();
        }
    }

    // ======================================================================
    // Appearance of the timer boxes
    // ======================================================================
    class AppearanceForm : Form
    {
        public string Style;
        public int OpacityPct;
        public bool ShowIcon, ShowName;

        public AppearanceForm()
        {
            Text = "TibiaTimers - Appearance";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 1;
            t.AutoSize = true;
            t.Padding = new Padding(14);

            RadioButton box = new RadioButton(); box.Text = "Box: icon + time (compact)"; box.AutoSize = true;
            RadioButton bar = new RadioButton(); bar.Text = "Countdown bar: icon + name + time, the bar shrinks as time runs out"; bar.AutoSize = true;
            box.Checked = Look.Style != "bar"; bar.Checked = Look.Style == "bar";
            t.Controls.Add(box);
            t.Controls.Add(bar);

            CheckBox icon = new CheckBox(); icon.Text = "Show the item icon"; icon.AutoSize = true; icon.Checked = Look.ShowIcon;
            icon.Margin = new Padding(3, 10, 3, 3);
            CheckBox name = new CheckBox(); name.Text = "Show the name (box style)"; name.AutoSize = true; name.Checked = Look.ShowName;
            t.Controls.Add(icon);
            t.Controls.Add(name);

            Label ol = new Label(); ol.AutoSize = true; ol.Margin = new Padding(3, 12, 3, 0);
            TrackBar op = new TrackBar(); op.Minimum = 6; op.Maximum = 20; op.Width = 380; op.TickFrequency = 2;
            op.Value = Math.Max(6, Math.Min(20, (int)Math.Round(Look.Opacity / 5.0)));
            ol.Text = "Visibility: " + op.Value * 5 + "%";
            op.ValueChanged += (s, e) => ol.Text = "Visibility: " + op.Value * 5 + "%";
            t.Controls.Add(ol);
            t.Controls.Add(op);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.AutoSize = true; cancel.MinimumSize = new Size(90, 30); cancel.DialogResult = DialogResult.Cancel;
            Button ok = new Button(); ok.Text = "Save"; ok.AutoSize = true; ok.MinimumSize = new Size(90, 30); ok.DialogResult = DialogResult.OK;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            t.Controls.Add(buttons);
            Controls.Add(t);
            AcceptButton = ok; CancelButton = cancel;

            FormClosing += (s, e) =>
            {
                Style = bar.Checked ? "bar" : "box";
                OpacityPct = op.Value * 5;
                ShowIcon = icon.Checked;
                ShowName = name.Checked;
            };
        }
    }
}
