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
        public static Color BarColor = Color.FromArgb(232, 178, 54);
        public static bool WikiImages = true;
        public static bool DrainRight = false;
        public static string IconShape = "square"; // square | round | small
    }

    // Combo with Windows sounds / no sound / your own file + Test button
    class SoundPicker : FlowLayoutPanel
    {
        readonly ComboBox box;
        string custom;
        public Func<int> Volume = () => 80;
        public event EventHandler Changed;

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
            box.SelectionChangeCommitted += (s, e) =>
            {
                if (box.SelectedItem.ToString().StartsWith("Your own")) Browse();
                if (Changed != null) Changed(this, EventArgs.Empty);
            };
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

}
