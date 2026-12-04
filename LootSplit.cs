// Loot Split: paste Tibia's Party Hunt Analyser, get who pays whom (with the in-game transfer command).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace TibiaTimers
{
    class LootPlayer
    {
        public string Name;
        public bool Leader;
        public long Loot, Supplies, Balance, Damage, Healing;
        public bool HasBalance;
    }

    class Transfer
    {
        public string From, To;
        public long Amount;
        public string Command { get { return "transfer " + Amount + " to " + To; } }
    }

    static class LootMath
    {
        static readonly Regex Line = new Regex(@"^\s*(Loot|Supplies|Balance|Damage|Healing)\s*:\s*(-?[\d,\.]+)\s*$", RegexOptions.IgnoreCase);

        public static List<LootPlayer> Parse(string text)
        {
            List<LootPlayer> list = new List<LootPlayer>();
            LootPlayer cur = null;
            foreach (string raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (!line.Contains(":"))
                {
                    // a player name line, e.g. "Pofpof (Leader)"
                    cur = new LootPlayer();
                    cur.Leader = line.EndsWith("(Leader)");
                    cur.Name = line.Replace("(Leader)", "").Trim();
                    list.Add(cur);
                    continue;
                }
                if (cur == null) continue; // header (session totals)
                Match m = Line.Match(line);
                if (!m.Success) continue;
                long v;
                if (!long.TryParse(m.Groups[2].Value.Replace(",", "").Replace(".", ""), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) continue;
                switch (m.Groups[1].Value.ToLowerInvariant())
                {
                    case "loot": cur.Loot = v; break;
                    case "supplies": cur.Supplies = v; break;
                    case "balance": cur.Balance = v; cur.HasBalance = true; break;
                    case "damage": cur.Damage = v; break;
                    case "healing": cur.Healing = v; break;
                }
            }
            list.RemoveAll(p => !p.HasBalance);
            return list;
        }

        // expenses: name -> amount that player paid for everyone (imbuements, boss fees...)
        public static List<Transfer> Split(List<LootPlayer> players, Dictionary<string, long> expenses, out long share, out long total)
        {
            share = 0; total = 0;
            List<Transfer> result = new List<Transfer>();
            if (players.Count == 0) return result;

            Dictionary<string, long> net = new Dictionary<string, long>();
            foreach (LootPlayer p in players)
            {
                long ex;
                expenses.TryGetValue(p.Name, out ex);
                net[p.Name] = p.Balance - ex;
                total += p.Balance - ex;
            }
            share = (long)Math.Floor((double)total / players.Count);

            // positive = has more than their share and pays, negative = gets paid
            List<KeyValuePair<string, long>> payers = new List<KeyValuePair<string, long>>();
            List<KeyValuePair<string, long>> takers = new List<KeyValuePair<string, long>>();
            foreach (KeyValuePair<string, long> kv in net)
            {
                long d = kv.Value - share;
                if (d > 0) payers.Add(new KeyValuePair<string, long>(kv.Key, d));
                else if (d < 0) takers.Add(new KeyValuePair<string, long>(kv.Key, -d));
            }
            payers.Sort((a, b) => b.Value.CompareTo(a.Value));
            takers.Sort((a, b) => b.Value.CompareTo(a.Value));

            int i = 0, j = 0;
            long pay = payers.Count > 0 ? payers[0].Value : 0, take = takers.Count > 0 ? takers[0].Value : 0;
            while (i < payers.Count && j < takers.Count)
            {
                long amt = Math.Min(pay, take);
                if (amt > 0)
                {
                    Transfer t = new Transfer();
                    t.From = payers[i].Key; t.To = takers[j].Key; t.Amount = amt;
                    result.Add(t);
                }
                pay -= amt; take -= amt;
                if (pay == 0 && ++i < payers.Count) pay = payers[i].Value;
                if (take == 0 && ++j < takers.Count) take = takers[j].Value;
            }
            return result;
        }

        public static string Gp(long v)
        {
            return v.ToString("#,0", CultureInfo.InvariantCulture);
        }
    }

    class LootSplitForm : Form
    {
        readonly TextBox input, search;
        readonly CheckedListBox players;
        readonly ComboBox expWho;
        readonly TextBox expAmount;
        readonly ListBox expList, history;
        readonly ListView result;
        readonly Label summary;
        readonly Panel stats;
        readonly Dictionary<string, long> expenses = new Dictionary<string, long>();
        List<LootPlayer> parsed = new List<LootPlayer>();
        bool loading;

        static string HistoryDir { get { return Path.Combine(Settings.Dir, "loot-history"); } }

        public LootSplitForm()
        {
            Text = "TibiaTimers - Loot Split";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(1100, 760);
            MinimumSize = new Size(900, 600);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 3;
            root.RowCount = 1;
            root.Padding = new Padding(8);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));

            // ---- column 1: paste + players + expenses ----
            TableLayoutPanel c1 = Column();
            c1.Controls.Add(Title("1. Paste the Party Hunt Analyser"));
            Button paste = Btn("Paste from clipboard");
            paste.Click += (s, e) => { if (Clipboard.ContainsText()) input.Text = Clipboard.GetText(); };
            c1.Controls.Add(paste);
            input = new TextBox();
            input.Multiline = true;
            input.ScrollBars = ScrollBars.Vertical;
            input.Dock = DockStyle.Fill;
            input.Font = new Font("Consolas", 9f);
            input.TextChanged += (s, e) => Reparse();
            c1.Controls.Add(input);
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            c1.Controls.Add(Title("2. Who's in the split (untick who left early)"));
            players = new CheckedListBox();
            players.Dock = DockStyle.Fill;
            players.CheckOnClick = true;
            players.ItemCheck += (s, e) => BeginInvoke((Action)Recalc);
            c1.Controls.Add(players);
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

            c1.Controls.Add(Title("3. Shared expenses (imbuements, boss fees...)"));
            FlowLayoutPanel er = new FlowLayoutPanel();
            er.AutoSize = true;
            er.WrapContents = false;
            expWho = new ComboBox();
            expWho.DropDownStyle = ComboBoxStyle.DropDownList;
            expWho.Width = 150;
            expAmount = new TextBox();
            expAmount.Width = 100;
            Button add = Btn("Add");
            add.Click += (s, e) => AddExpense();
            er.Controls.Add(Lbl("Paid by"));
            er.Controls.Add(expWho);
            er.Controls.Add(Lbl("gp"));
            er.Controls.Add(expAmount);
            er.Controls.Add(add);
            c1.Controls.Add(er);
            expList = new ListBox();
            expList.Dock = DockStyle.Fill;
            expList.DoubleClick += (s, e) => RemoveExpense();
            c1.Controls.Add(expList);
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

            // ---- column 2: result + stats ----
            TableLayoutPanel c2 = Column();
            c2.Controls.Add(Title("Who pays whom  (double-click = copy the transfer command)"));
            summary = new Label();
            summary.AutoSize = true;
            summary.Margin = new Padding(3, 3, 3, 6);
            c2.Controls.Add(summary);
            result = new ListView();
            result.View = View.Details;
            result.FullRowSelect = true;
            result.Dock = DockStyle.Fill;
            result.Columns.Add("From", 140);
            result.Columns.Add("To", 140);
            result.Columns.Add("Amount", 110, HorizontalAlignment.Right);
            result.Columns.Add("Command", 220);
            result.DoubleClick += (s, e) => CopySelected();
            c2.Controls.Add(result);
            Button copy = Btn("Copy transfer command");
            copy.Click += (s, e) => CopySelected();
            c2.Controls.Add(copy);
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c2.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            c2.Controls.Add(Title("Damage, healing and supplies"));
            stats = new Panel();
            stats.Dock = DockStyle.Fill;
            stats.BackColor = Color.FromArgb(28, 28, 32);
            stats.Paint += PaintStats;
            stats.Resize += (s, e) => stats.Invalidate();
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(stats, true, null);
            c2.Controls.Add(stats);
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c2.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

            // ---- column 3: history ----
            TableLayoutPanel c3 = Column();
            c3.Controls.Add(Title("History"));
            Button save = Btn("Save this hunt");
            save.Click += (s, e) => SaveHunt();
            c3.Controls.Add(save);
            search = new TextBox();
            search.Dock = DockStyle.Fill;
            search.TextChanged += (s, e) => LoadHistory();
            c3.Controls.Add(Lbl("Search player"));
            c3.Controls.Add(search);
            history = new ListBox();
            history.Dock = DockStyle.Fill;
            history.DoubleClick += (s, e) => OpenHunt();
            c3.Controls.Add(history);
            FlowLayoutPanel hb = new FlowLayoutPanel();
            hb.AutoSize = true;
            Button open = Btn("Open");
            open.Click += (s, e) => OpenHunt();
            Button del = Btn("Delete");
            del.Click += (s, e) => DeleteHunt();
            hb.Controls.Add(open);
            hb.Controls.Add(del);
            c3.Controls.Add(hb);
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            root.Controls.Add(c1, 0, 0);
            root.Controls.Add(c2, 1, 0);
            root.Controls.Add(c3, 2, 0);
            Controls.Add(root);

            if (Clipboard.ContainsText() && Clipboard.GetText().Contains("Balance:")) input.Text = Clipboard.GetText();
            LoadHistory();
        }

        static TableLayoutPanel Column()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.Margin = new Padding(6);
            return t;
        }
        static Label Title(string s)
        {
            Label l = new Label(); l.Text = s; l.AutoSize = true; l.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            l.Margin = new Padding(3, 8, 3, 4);
            return l;
        }
        static Label Lbl(string s) { Label l = new Label(); l.Text = s; l.AutoSize = true; l.Margin = new Padding(3, 7, 3, 3); return l; }
        static Button Btn(string s) { Button b = new Button(); b.Text = s; b.AutoSize = true; b.MinimumSize = new Size(0, 28); return b; }

        // ---------- logic ----------
        void Reparse()
        {
            parsed = LootMath.Parse(input.Text);
            loading = true;
            List<string> unchecked_ = new List<string>();
            for (int i = 0; i < players.Items.Count; i++) if (!players.GetItemChecked(i)) unchecked_.Add(players.Items[i].ToString());
            players.Items.Clear();
            expWho.Items.Clear();
            foreach (LootPlayer p in parsed)
            {
                players.Items.Add(p.Name, !unchecked_.Contains(p.Name));
                expWho.Items.Add(p.Name);
            }
            if (expWho.Items.Count > 0) expWho.SelectedIndex = 0;
            loading = false;
            Recalc();
        }

        List<LootPlayer> Included()
        {
            List<LootPlayer> l = new List<LootPlayer>();
            for (int i = 0; i < players.Items.Count; i++)
                if (players.GetItemChecked(i)) l.Add(parsed[i]);
            return l;
        }

        void Recalc()
        {
            if (loading) return;
            result.Items.Clear();
            List<LootPlayer> inc = Included();
            if (inc.Count == 0)
            {
                summary.Text = parsed.Count == 0 ? "Copy the Party Hunt Analyser in Tibia and paste it on the left." : "Nobody ticked.";
                stats.Invalidate();
                return;
            }
            Dictionary<string, long> ex = new Dictionary<string, long>();
            foreach (KeyValuePair<string, long> kv in expenses)
                foreach (LootPlayer p in inc) if (p.Name == kv.Key) ex[kv.Key] = kv.Value;
            long share, total;
            List<Transfer> ts = LootMath.Split(inc, ex, out share, out total);
            summary.Text = "Total profit: " + LootMath.Gp(total) + " gp   \u00B7   " + inc.Count + " players   \u00B7   each gets " + LootMath.Gp(share) + " gp" +
                (ts.Count == 0 ? "\nAlready even - nobody needs to pay." : "");
            foreach (Transfer t in ts)
            {
                ListViewItem it = new ListViewItem(new string[] { t.From, t.To, LootMath.Gp(t.Amount), t.Command });
                it.Tag = t;
                result.Items.Add(it);
            }
            stats.Invalidate();
        }

        void CopySelected()
        {
            if (result.SelectedItems.Count == 0) return;
            Transfer t = (Transfer)result.SelectedItems[0].Tag;
            try { Clipboard.SetText(t.Command); Toast.Popup("Copied: " + t.Command + "\n(paste it in Tibia's chat with the bank NPC)", false); } catch { }
        }

        void AddExpense()
        {
            if (expWho.SelectedItem == null) return;
            long v;
            if (!long.TryParse(expAmount.Text.Replace(",", "").Replace(".", "").Replace("k", "000").Trim(), out v) || v <= 0)
            {
                MessageBox.Show(this, "Type an amount in gp, e.g. 250000 or 250k.", "Loot Split");
                return;
            }
            string who = expWho.SelectedItem.ToString();
            long old;
            expenses.TryGetValue(who, out old);
            expenses[who] = old + v;
            expAmount.Text = "";
            RefreshExpenses();
            Recalc();
        }

        void RemoveExpense()
        {
            if (expList.SelectedItem == null) return;
            string who = expList.SelectedItem.ToString().Split(new string[] { "  paid " }, StringSplitOptions.None)[0];
            expenses.Remove(who);
            RefreshExpenses();
            Recalc();
        }

        void RefreshExpenses()
        {
            expList.Items.Clear();
            foreach (KeyValuePair<string, long> kv in expenses) expList.Items.Add(kv.Key + "  paid " + LootMath.Gp(kv.Value) + " gp  (double-click to remove)");
        }

        // ---------- stats ----------
        void PaintStats(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            List<LootPlayer> inc = Included();
            if (inc.Count == 0) return;
            long dmgSum = 0, healSum = 0;
            foreach (LootPlayer p in inc) { dmgSum += Math.Max(0, p.Damage); healSum += Math.Max(0, p.Healing); }
            Color[] colors = { Color.FromArgb(232, 178, 54), Color.FromArgb(110, 195, 255), Color.FromArgb(120, 210, 120), Color.FromArgb(230, 110, 110), Color.FromArgb(190, 140, 230), Color.FromArgb(240, 150, 60) };
            int w = stats.ClientSize.Width - 20;
            int y = 10;
            using (Font f = new Font("Segoe UI", 9f))
            using (Font fb = new Font("Segoe UI", 9f, FontStyle.Bold))
            {
                y = Bar(g, "Damage", inc, dmgSum, p => p.Damage, colors, fb, f, y, w);
                y = Bar(g, "Healing", inc, healSum, p => p.Healing, colors, fb, f, y + 8, w);
                y += 10;
                g.DrawString("Damage per 1 gp of supplies", fb, Brushes.White, 10, y);
                y += 20;
                for (int i = 0; i < inc.Count; i++)
                {
                    LootPlayer p = inc[i];
                    string v = p.Supplies > 0 ? ((double)p.Damage / p.Supplies).ToString("0.00", CultureInfo.InvariantCulture) : "-";
                    using (SolidBrush b = new SolidBrush(colors[i % colors.Length])) g.FillRectangle(b, 10, y + 4, 10, 10);
                    g.DrawString(p.Name + ":  " + v + "   (supplies " + LootMath.Gp(p.Supplies) + " gp)", f, Brushes.Gainsboro, 26, y);
                    y += 18;
                }
            }
        }

        int Bar(Graphics g, string title, List<LootPlayer> inc, long sum, Func<LootPlayer, long> get, Color[] colors, Font fb, Font f, int y, int w)
        {
            g.DrawString(title, fb, Brushes.White, 10, y);
            y += 20;
            float x = 10;
            for (int i = 0; i < inc.Count; i++)
            {
                float part = sum > 0 ? (float)Math.Max(0, get(inc[i])) / sum : 0;
                using (SolidBrush b = new SolidBrush(colors[i % colors.Length])) g.FillRectangle(b, x, y, part * w, 18);
                x += part * w;
            }
            y += 22;
            for (int i = 0; i < inc.Count; i++)
            {
                float part = sum > 0 ? (float)Math.Max(0, get(inc[i])) / sum : 0;
                using (SolidBrush b = new SolidBrush(colors[i % colors.Length])) g.FillRectangle(b, 10, y + 4, 10, 10);
                g.DrawString(inc[i].Name + "  " + (part * 100).ToString("0") + "%  (" + LootMath.Gp(get(inc[i])) + ")", f, Brushes.Gainsboro, 26, y);
                y += 18;
            }
            return y;
        }

        // ---------- history (kept on your PC) ----------
        void SaveHunt()
        {
            if (parsed.Count == 0) { MessageBox.Show(this, "Paste a Party Hunt Analyser first.", "Loot Split"); return; }
            try
            {
                Directory.CreateDirectory(HistoryDir);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < players.Items.Count; i++)
                    if (!players.GetItemChecked(i)) sb.Append("#excluded=").Append(players.Items[i]).Append("\n");
                foreach (KeyValuePair<string, long> kv in expenses) sb.Append("#expense=").Append(kv.Key).Append("\t").Append(kv.Value).Append("\n");
                sb.Append(input.Text.Replace("\r", ""));
                string names = "";
                foreach (LootPlayer p in parsed) names += (names.Length > 0 ? ", " : "") + p.Name;
                string file = Path.Combine(HistoryDir, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".txt");
                File.WriteAllText(file, sb.ToString());
                LoadHistory();
                Toast.Popup("Hunt saved.", false);
            }
            catch (Exception ex) { MessageBox.Show(this, "Couldn't save: " + ex.Message, "Loot Split"); }
        }

        class HuntEntry
        {
            public string File, Label, Text;
            public override string ToString() { return Label; }
        }

        void LoadHistory()
        {
            history.Items.Clear();
            try
            {
                if (!Directory.Exists(HistoryDir)) return;
                string[] files = Directory.GetFiles(HistoryDir, "*.txt");
                Array.Sort(files);
                Array.Reverse(files);
                string q = search.Text.Trim().ToLowerInvariant();
                foreach (string f in files)
                {
                    string text = File.ReadAllText(f);
                    List<LootPlayer> ps = LootMath.Parse(StripMeta(text));
                    string names = "";
                    long total = 0;
                    foreach (LootPlayer p in ps) { names += (names.Length > 0 ? ", " : "") + p.Name; total += p.Balance; }
                    if (q.Length > 0 && !names.ToLowerInvariant().Contains(q)) continue;
                    HuntEntry e = new HuntEntry();
                    e.File = f; e.Text = text;
                    e.Label = Path.GetFileNameWithoutExtension(f).Replace("_", "  ").Replace("-", ":").Substring(0, Math.Min(20, Path.GetFileNameWithoutExtension(f).Length)) +
                              "   " + LootMath.Gp(total) + " gp   " + names;
                    history.Items.Add(e);
                }
            }
            catch { }
        }

        static string StripMeta(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string l in text.Split('\n')) if (!l.StartsWith("#excluded=") && !l.StartsWith("#expense=")) sb.Append(l).Append("\n");
            return sb.ToString();
        }

        void OpenHunt()
        {
            HuntEntry e = history.SelectedItem as HuntEntry;
            if (e == null) return;
            expenses.Clear();
            List<string> excluded = new List<string>();
            foreach (string l in e.Text.Split('\n'))
            {
                if (l.StartsWith("#excluded=")) excluded.Add(l.Substring(10).Trim());
                else if (l.StartsWith("#expense="))
                {
                    string[] f = l.Substring(9).Split('\t');
                    long v;
                    if (f.Length == 2 && long.TryParse(f[1].Trim(), out v)) expenses[f[0]] = v;
                }
            }
            players.Items.Clear();
            input.Text = StripMeta(e.Text).Replace("\n", "\r\n");
            loading = true;
            for (int i = 0; i < players.Items.Count; i++) players.SetItemChecked(i, !excluded.Contains(players.Items[i].ToString()));
            loading = false;
            RefreshExpenses();
            Recalc();
        }

        void DeleteHunt()
        {
            HuntEntry e = history.SelectedItem as HuntEntry;
            if (e == null) return;
            if (MessageBox.Show(this, "Delete this saved hunt?", "Loot Split", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try { File.Delete(e.File); } catch { }
            LoadHistory();
        }
    }
}
