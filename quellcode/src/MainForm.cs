using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    public class MainForm : Form
    {
        public const string Version = "1.5 BETA";
        static readonly Color Grey = Color.FromArgb(217, 217, 217), Red = Color.FromArgb(163, 32, 26), Gold = Color.FromArgb(212, 160, 23),
            Blue = Color.FromArgb(68, 105, 145), Dim = Color.FromArgb(105, 105, 105), Green = Color.FromArgb(24, 130, 60);

        readonly RadioButton rOs = new RadioButton(), rEmpty = new RadioButton();
        readonly TextBox tAdf = new TextBox(), tExtra = new TextBox(), tTarget = new TextBox(), tTools = new TextBox(), tKick = new TextBox();
        readonly Button bAdf = new Button(), bExtra = new Button(), bExtraX = new Button(), bTarget = new Button(), bGo = new Button(), bList = new Button(), bReload = new Button(), bTools = new Button(), bToolsX = new Button(), bKick = new Button();
        readonly Label lDisks = new Label(), lParts = new Label(), lHint = new Label(), lKick = new Label(), lPack = new Label();
        readonly ComboBox cDesk = new ComboBox();
        static readonly string[] Desks = { "normal", "glowicons", "classicwb-lite", "classicwb-68k" };   // Namen in Profile.ini
        readonly CheckBox cOne = new CheckBox(), cOpus = new CheckBox(), cWhd = new CheckBox(), cLha = new CheckBox();
        readonly NumericUpDown nSize = new NumericUpDown(), nSys = new NumericUpDown();
        readonly ComboBox cProf = new ComboBox();
        readonly Button bProfSave = new Button(), bProfDel = new Button(), bUrls = new Button();
        readonly ProgressBar bar = new ProgressBar();
        readonly TextBox log = new TextBox();
        readonly List<Button> sizes = new List<Button>();
        readonly List<Control> inputs = new List<Control>();
        List<DiskInfo> disks;
        readonly Dictionary<string, CheckBox> adds = new Dictionary<string, CheckBox>();
        readonly Label lAdds = new Label();
        readonly Dictionary<string, CheckBox> boxes = new Dictionary<string, CheckBox>(); // alle Programme, auch Opus, WHDLoad und LHA
        readonly Dictionary<string, bool> before = new Dictionary<string, bool>();        // Haken von gesperrten Programmen
        readonly HashSet<string> locked = new HashSet<string>();   // Enabled taugt dafür nicht, das ist auch bei gesperrter Gruppe false
        bool locking;
        GroupBox gx, gp;
        int scanNo;
        CancellationTokenSource running;
        static string Settings { get { return Path.Combine(Ini.UserDir, "einstellungen.txt"); } }

        public MainForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            Text = "EasyAmigaHDF v" + Version + " by FrankyByte";
            BackColor = Grey;
            ClientSize = new Size(1136, 640);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            var h = new Label { Text = "EasyAmigaHDF", Font = new Font("Segoe UI", 17f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 6) };
            Controls.Add(h);
            Controls.Add(new Label { Text = "by FrankyByte", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Gold, AutoSize = true, Location = new Point(196, 15) });
            Controls.Add(new Label { Text = "Für original Amiga und NanoMig (Tang Nano 20K)", ForeColor = Dim, AutoSize = true, Location = new Point(318, 18) });
            Controls.Add(new Label { Text = "Profil:", AutoSize = true, Location = new Point(636, 16) });
            cProf.DropDownStyle = ComboBoxStyle.DropDown; cProf.MaxLength = 40; Place(this, cProf, 684, 13, 190, 23);
            Btn(this, bProfSave, "Speichern", 880, 11, 82, 28); Btn(this, bProfDel, "Löschen", 966, 11, 74, 28);
            tip.SetToolTip(cProf, "Profil auswählen oder einen neuen Namen eintippen und auf Speichern klicken.");
            tip.SetToolTip(bProfSave, "Speichert alle Ordner, Größen und Haken unter diesem Namen in Profile.ini.");
            var help = Btn(this, new Button(), "Hilfe", 1052, 11, 72, 28); help.Click += (s, e) => ShowHelp();

            // 1 Inhalt
            var g1 = Box("1  Was soll auf die Festplatte?", 12, 50, 600, 226);
            rOs.Text = "AmigaOS 3.2.3 auf Deutsch, fertig installiert"; Place(g1, rOs, 14, 24, 380, 22); rOs.Font = new Font(Font, FontStyle.Bold); rOs.Checked = true;
            Lab(g1, "ADF-Disketten:", 32, 55); Place(g1, tAdf, 152, 52, 332, 23); Btn(g1, bAdf, "Ordner ...", 492, 50, 94, 27);
            Place(g1, lDisks, 152, 80, 332, 34); lDisks.ForeColor = Dim; Btn(g1, bReload, "Neu laden", 492, 80, 94, 27); Btn(g1, bList, "Liste ...", 492, 110, 94, 27);
            tip.SetToolTip(bReload, "Liest alle gewählten Ordner neu ein, zum Beispiel wenn du Dateien dazukopiert hast.");
            Lab(g1, "Workbench:", 32, 117); cDesk.DropDownStyle = ComboBoxStyle.DropDownList; Place(g1, cDesk, 152, 113, 332, 23);
            cDesk.Items.AddRange(new object[] { "normal", "mit GlowIcons, 16 Farben, langsamer", "ClassicWB LITE, 16 Farben, ab 68020 (Amiga 1200)", "ClassicWB 68K, 8 Farben, auch 68000 (Amiga 500)" }); cDesk.SelectedIndex = 0;
            tip.SetToolTip(cDesk, "ClassicWB ist eine fertig eingerichtete Workbench von Bloodwych mit vielen Programmen.\nDas Tool lädt sie aus dem Netz, etwa 20 MB. Ihre Programme sind auf Englisch.");
            rEmpty.Text = "Leere Festplatte, nur eingeteilt und formatiert"; Place(g1, rEmpty, 14, 144, 380, 22); rEmpty.Font = new Font(Font, FontStyle.Bold);
            Lab(g1, "Ordner für Work:", 14, 179); Place(g1, tExtra, 134, 176, 316, 23); Btn(g1, bExtraX, "x", 456, 174, 28, 27); Btn(g1, bExtra, "Ordner ...", 492, 174, 94, 27);
            Lab(g1, "Der Inhalt landet am Amiga in der Schublade \"FrankyByte\". Kann leer bleiben.", 134, 202); g1.Controls[g1.Controls.Count - 1].ForeColor = Dim;

            // Programme zum Anhaken
            gp = Box("Programme", 624, 50, 500, 128);
            cOpus.Text = "Directory Opus"; tip.SetToolTip(cOpus, "Dateimanager, kommt nach Tools. Braucht einen 68020, mit dem Amiga-500-Kern startet er nicht.");
            cWhd.Text = "WHDLoad"; tip.SetToolTip(cWhd, "Startet Spiele von der Festplatte. Braucht deine Kickstarts, vor allem 1.3 und 3.1.");
            cLha.Text = "LHA-Entpacker"; tip.SetToolTip(cLha, "Aufruf in der Shell: lha x archiv.lha");
            boxes["opus"] = cOpus; boxes["whdload"] = cWhd; boxes["lha"] = cLha;
            var ai = 0;
            foreach (var c in new[] { cOpus, cWhd, cLha }) { Place(gp, c, 14 + ai % 3 * 160, 24, 150, 22); ai++; }
            foreach (var a in Addon.All.OrderBy(q => Array.IndexOf(new[] { "igame", "mui", "sysinfo", "toolsdaemon", "copyicon", "govd" }, q.Key)))
            {
                var c = new CheckBox { Text = a.Name }; adds[a.Key] = boxes[a.Key] = c;
                Place(gp, c, 14 + ai % 3 * 160, 24 + ai / 3 * 24, 150, 22); tip.SetToolTip(c, a.Tip); ai++;
                c.CheckedChanged += (s, e) =>
                {
                    if (locking) return;
                    if (c.Checked) foreach (var k in a.Needs.Where(q => !locked.Contains(q))) adds[k].Checked = true;
                    else foreach (var o in Addon.All.Where(q => q.Needs.Contains(a.Key))) adds[o.Key].Checked = false;
                    if (c.Checked && a.Key == "igame") cWhd.Checked = true;
                    var _ = ScanTools();
                };
            }
            Place(gp, lAdds, 14, 100, 370, 20); Btn(gp, bUrls, "Adressen ...", 392, 95, 94, 27);
            tip.SetToolTip(bUrls, "Öffnet Downloads.ini. Dort stehen die Adressen, von denen das Tool lädt.");

            // Eigenes
            gx = Box("Deine Dateien", 624, 186, 500, 156);
            Lab(gx, "Kickstarts:", 14, 27); Place(gx, tKick, 134, 24, 250, 23); Btn(gx, bKick, "Ordner ...", 392, 22, 94, 27);
            Place(gx, lKick, 134, 52, 354, 34); lKick.ForeColor = Dim;
            Lab(gx, "Tools-Ordner:", 14, 93); Place(gx, tTools, 134, 90, 216, 23); Btn(gx, bToolsX, "x", 356, 88, 28, 27); Btn(gx, bTools, "Ordner ...", 392, 88, 94, 27);
            Place(gx, lPack, 134, 118, 354, 34); lPack.ForeColor = Dim;
            tip.SetToolTip(tKick, "Nur für WHDLoad. Liegt im Tools-Ordner ein Ordner Kickstarts, trägt das Tool ihn hier ein.");
            tip.SetToolTip(tTools, "Nur für eigene Programme, die nicht oben in der Liste stehen: LHA, LZX oder fertige Programmordner. Sie landen am Amiga in Programs. Kann leer bleiben.");

            // 2 Größe
            var g2 = Box("2  Wie groß?", 12, 284, 600, 148);
            var x = 14;
            foreach (var s in new[] { new { t = "512 MB", v = 512 }, new { t = "1 GB", v = 1024 }, new { t = "2 GB", v = 2048 }, new { t = "4 GB", v = 4096 }, new { t = "8 GB", v = 8192 }, new { t = "16 GB", v = 16384 } })
            {
                var b = Btn(g2, new Button { Tag = s.v }, s.t, x, 24, 66, 34); x += 71; sizes.Add(b);
                b.Click += (o, e) => { nSize.Value = (int)((Button)o).Tag; SuggestSystem(); };
            }
            Num(g2, nSize, 446, 30, 90, HdfBuilder.MinMb, HdfBuilder.MaxMb, 4096); Lab(g2, "MB", 542, 33);
            Lab(g2, "davon Workbench (DH0):", 14, 74); Num(g2, nSys, 160, 71, 80, 32, HdfBuilder.MaxMb - 32, 1024); Lab(g2, "MB", 246, 74);
            cOne.Text = "alles in einer Partition"; Place(g2, cOne, 300, 72, 200, 22);
            Place(g2, lParts, 14, 101, 574, 40); lParts.ForeColor = Dim;

            // 3 Ziel
            var g3 = Box("3  Wohin?", 12, 440, 600, 88);
            Place(g3, tTarget, 14, 25, 470, 23); Btn(g3, bTarget, "Speichern ...", 492, 23, 94, 27);
            Place(g3, lHint, 14, 55, 574, 28); lHint.ForeColor = Dim;
            lHint.Text = "NanoMig: als dh0.hdf ins Hauptverzeichnis der SD-Karte kopieren.\r\nOriginal Amiga: HDF auf eine CF- oder SD-Karte schreiben, siehe Hilfe.";

            Btn(this, bGo, "HDF erstellen", 12, 540, 200, 46); bGo.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            bar.SetBounds(224, 552, 388, 22); Controls.Add(bar);
            Controls.Add(new Label { Text = "Version " + Version + "  ·  nutzt Hst.Amiga (H. N. Stengaard) und pfs3aio (M. Pelt, T. Wilen)", ForeColor = Dim, AutoSize = true, Location = new Point(12, 612) });

            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.BackColor = Color.FromArgb(17, 17, 17); log.ForeColor = Color.FromArgb(220, 220, 220);
            log.Font = new Font("Consolas", 9f); log.BorderStyle = BorderStyle.FixedSingle; log.SetBounds(624, 352, 500, 276); Controls.Add(log);

            inputs.AddRange(new Control[] { g1, g2, g3, gx, gp, cProf, bProfSave, bProfDel });

            bAdf.Click += (s, e) => { var d = PickFolder("Ordner mit den AmigaOS-3.2- und 3.2.3-Disketten (ADF). Unterordner werden mit durchsucht.", tAdf.Text); if (d != null) { tAdf.Text = d; rOs.Checked = true; } };
            bExtra.Click += (s, e) => { var d = PickFolder("Ordner, dessen Inhalt mit auf die Festplatte soll", tExtra.Text); if (d != null) tExtra.Text = d; };
            bExtraX.Click += (s, e) => tExtra.Text = "";
            cProf.SelectionChangeCommitted += (s, e) => { if (cProf.SelectedItem != null) UseProfile((string)cProf.SelectedItem); };
            bProfSave.Click += (s, e) => SaveProfile();
            bProfDel.Click += (s, e) => DeleteProfile();
            bUrls.Click += (s, e) =>
            {
                Downloads.Load(); var f = Downloads.FilePath;
                if (!File.Exists(f)) { Warn("Downloads.ini lässt sich nicht anlegen:\n" + f); return; }
                try { Process.Start("notepad.exe", "\"" + f + "\""); Say("Downloads.ini geöffnet. Nach dem Speichern auf \"Neu laden\" klicken."); }
                catch (System.ComponentModel.Win32Exception) { Warn("Der Editor startet nicht. Die Datei liegt hier:\n" + f); }
            };
            bReload.Click += async (s, e) => { Say("Lese die Ordner neu ein."); Downloads.Load(); ListProfiles(); await ScanDisks(); if (disks != null) Say(lDisks.Text.Replace("\r\n", " ")); await ScanTools(); await ScanKick(); };
            bTools.Click += (s, e) =>
            {
                var d = PickFolder("Ordner mit deinen eigenen Amiga-Programmen (LHA, LZX oder Programmordner). Sie landen am Amiga in Programs.", tTools.Text);
                if (d == null) return;
                tTools.Text = d;
                var k = Path.Combine(d, "Kickstarts");
                if (Directory.Exists(k)) tKick.Text = k;
            };
            bToolsX.Click += (s, e) => tTools.Text = "";
            tTools.TextChanged += async (s, e) => await ScanTools();
            foreach (var c in new[] { cOpus, cWhd, cLha }) c.CheckedChanged += (s, e) => Enabled_();
            bKick.Click += (s, e) => { var d = PickFolder("Ordner mit deinen Kickstart-ROMs. WHDLoad braucht vor allem 1.3 (A500) und 3.1 (A1200).", tKick.Text); if (d != null) { tKick.Text = d; cWhd.Checked = true; } };
            tKick.TextChanged += async (s, e) => await ScanKick();
            bTarget.Click += (s, e) => PickTarget();
            bList.Click += (s, e) => ShowDisks();
            bGo.Click += async (s, e) => await Go();
            tAdf.TextChanged += async (s, e) => await ScanDisks();
            rOs.CheckedChanged += (s, e) => { Enabled_(); Parts(); };
            cDesk.SelectedIndexChanged += (s, e) =>
            {
                Lock();
                if (Cwb != null) Say("ClassicWB " + Cwb + " bringt schon mit: Directory Opus, LHA, SysInfo, ToolsDaemon" + (Cwb == "LITE" ? " und MUI. GoVD passt nicht dazu." : ". GoVD passt nicht dazu, iGame braucht einen 68020."));
            };
            nSize.ValueChanged += (s, e) => Parts();
            nSys.ValueChanged += (s, e) => Parts();
            cOne.CheckedChanged += (s, e) => { nSys.Enabled = !cOne.Checked; Parts(); };
            DragEnter += (s, e) => { if (running == null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) =>
            {
                var f = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (running != null || f == null || f.Length == 0) return;
                var d = Directory.Exists(f[0]) ? f[0] : Path.GetDirectoryName(f[0]);
                tAdf.Text = d; rOs.Checked = true;
            };
            FormClosing += (s, e) =>
            {
                if (running == null) { Save(); return; }
                e.Cancel = true;
                if (MessageBox.Show(this, "Die HDF wird gerade erstellt. Abbrechen?", Text, MessageBoxButtons.YesNo) == DialogResult.Yes && running != null) running.Cancel();
            };
            ResumeLayout(false);
            PerformLayout();

            tTarget.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "dh0.hdf");
            cOpus.Checked = cWhd.Checked = cLha.Checked = true;
            Downloads.Load(); ListProfiles();
            LoadSettings();
            if (tKick.Text == "") { var _k = ScanKick(); }
            Enabled_(); Parts();
            if (tAdf.Text == "") DiskText("Ordner mit den 3.2- und 3.2.3-Disketten wählen. Unterordner werden mit durchsucht.", Dim);
            Say("Bereit.");
        }

        readonly ToolTip tip = new ToolTip();

        // ---------- kleine Helfer fürs Fenster ----------
        GroupBox Box(string t, int x, int y, int w, int h)
        {
            var g = new GroupBox { Text = t, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            g.SetBounds(x, y, w, h); Controls.Add(g); return g;
        }
        void Place(Control p, Control c, int x, int y, int w, int h) { c.Font = Font; c.SetBounds(x, y, w, h); p.Controls.Add(c); }
        void Lab(Control p, string t, int x, int y) { p.Controls.Add(new Label { Text = t, Font = Font, AutoSize = true, Location = new Point(x, y) }); }
        Button Btn(Control p, Button b, string t, int x, int y, int w, int h) { b.Text = t; b.BackColor = Color.FromArgb(240, 240, 240); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); Place(p, b, x, y, w, h); return b; }
        void Num(Control p, NumericUpDown n, int x, int y, int w, long min, long max, long v) { n.Minimum = min; n.Maximum = max; n.Value = v; n.ThousandsSeparator = true; n.Increment = 256; Place(p, n, x, y, w, 23); }

        void Say(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Say), s); return; }
            log.AppendText(s + Environment.NewLine);
        }
        void DiskText(string s, Color c) { lDisks.Text = s; lDisks.ForeColor = c; }

        string Cwb { get { return cDesk.SelectedIndex == 2 ? "LITE" : cDesk.SelectedIndex == 3 ? "68K" : null; } }

        /// <summary>Sperrt Programme, die ClassicWB schon mitbringt oder nicht verträgt. Beim Zurückschalten kommen die Haken wieder.</summary>
        void Lock()
        {
            var no = ClassicWb.Blocked(Cwb);
            locking = true;
            foreach (var b in boxes)
            {
                bool has; var c = b.Value; var stop = no.TryGetValue(b.Key, out has);
                if (c.Tag == null) c.Tag = c.Text;
                if (stop) { if (c.Checked || !before.ContainsKey(b.Key)) before[b.Key] = c.Checked; c.Checked = false; c.Enabled = false; locked.Add(b.Key); }
                else if (locked.Remove(b.Key)) { c.Enabled = true; c.Checked = before.ContainsKey(b.Key) && before[b.Key]; before.Remove(b.Key); }
                c.Text = (stop ? ((string)c.Tag).Replace("LHA-Entpacker", "LhA") : (string)c.Tag) + (!stop ? "" : has ? " (dabei)" : " (geht nicht)");
            }
            locking = false;
            // iGame ohne MUI geht nur, wenn ClassicWB MUI mitbringt
            foreach (var a in Addon.All) if (adds[a.Key].Checked) foreach (var k in a.Needs.Where(q => !locked.Contains(q))) adds[k].Checked = true;
            Enabled_();
        }

        void Enabled_() { foreach (Control c in new Control[] { tAdf, bAdf, cDesk, bList, bReload }) c.Enabled = rOs.Checked; if (gx != null && running == null) gx.Enabled = gp.Enabled = rOs.Checked; tKick.Enabled = bKick.Enabled = lKick.Enabled = cWhd.Checked; var _ = ScanTools(); }

        void SuggestSystem()
        {
            var s = (long)nSize.Value;
            nSys.Value = s >= 4096 ? 1024 : s >= 1024 ? 512 : s >= 256 ? 200 : Math.Max(32, s / 2);
        }

        void Parts()
        {
            long s = (long)nSize.Value, y = (long)nSys.Value;
            foreach (var b in sizes) { var on = (int)b.Tag == s; b.BackColor = on ? Red : Color.FromArgb(240, 240, 240); b.ForeColor = on ? Color.White : Color.Black; }
            string t;
            if (cOne.Checked) t = "DH0: Workbench " + Mb(s);
            else if (y > s - 32) t = "Die Workbench-Partition ist größer als die Festplatte.";
            else t = "DH0: Workbench " + Mb(y) + "   ·   DH1: Work " + Mb(s - y);
            t += "   ·   Dateisystem PFS3";
            if (s > 8192) t += "\r\nÜber 8 GB ist noch nicht getestet.";
            else if (HdfBuilder.ImageBytes(s) >= 4294967295) t += "\r\nFür den NanoMig muss die SD-Karte exFAT haben, FAT32 kann nur Dateien bis 4 GB.";
            lParts.Text = t;
        }
        static string Mb(long m) { return m >= 1024 ? (m / 1024.0).ToString("0.##") + " GB" : m + " MB"; }

        string PickFolder(string text, string start)
        {
            using (var d = new FolderBrowserDialog { Description = text, ShowNewFolderButton = false })
            {
                if (Directory.Exists(start)) d.SelectedPath = start;
                return d.ShowDialog(this) == DialogResult.OK ? d.SelectedPath : null;
            }
        }

        void PickTarget()
        {
            using (var d = new SaveFileDialog { Filter = "Amiga-Festplatte (*.hdf)|*.hdf", DefaultExt = "hdf", FileName = "dh0.hdf", OverwritePrompt = false })
            {
                try
                {
                    var p = Path.GetDirectoryName(tTarget.Text);
                    if (Directory.Exists(p)) d.InitialDirectory = p;
                    if (Path.GetFileName(tTarget.Text) != "") d.FileName = Path.GetFileName(tTarget.Text);
                }
                catch (ArgumentException) { }
                if (d.ShowDialog(this) == DialogResult.OK) tTarget.Text = d.FileName;
            }
        }

        // ---------- Disketten ----------
        async Task ScanDisks()
        {
            var no = ++scanNo; var dir = tAdf.Text.Trim(); disks = null;
            if (!Directory.Exists(dir)) { DiskText(dir == "" ? "Ordner mit den 3.2- und 3.2.3-Disketten wählen. Unterordner werden mit durchsucht." : "Den Ordner gibt es nicht.", dir == "" ? Dim : Red); return; }
            DiskText("Suche Disketten ...", Dim);
            await Task.Delay(300);
            if (no != scanNo) return;
            var r = await Task.Run(() => Workbench.Scan(dir));
            if (no != scanNo) return;
            disks = r;
            var miss = r.Where(d => d.Needed && d.Path == null).ToList();
            var opt = r.Where(d => !d.Needed && d.Path == null).ToList();
            if (miss.Count == 0) DiskText("Alles da: " + r.Count(d => d.Path != null) + " von " + r.Count + " Disketten gefunden." + (opt.Count > 0 ? "\r\nEs fehlen nur optionale." : ""), Green);
            else DiskText((miss.Count == 1 ? "Es fehlt eine Diskette: " : "Es fehlen " + miss.Count + " Disketten: ") + string.Join(", ", miss.Take(3).Select(d => d.Volume)) + (miss.Count > 3 ? " ..." : ""), Red);
        }

        int kickNo;
        async Task ScanKick()
        {
            var no = ++kickNo; var dir = tKick.Text.Trim();
            if (!Directory.Exists(dir)) { lKick.Text = dir == "" ? "Ordner mit deinen Kickstart-ROMs wählen, vor allem 1.3 und 3.1." : "Den Ordner gibt es nicht."; lKick.ForeColor = dir == "" ? Dim : Red; return; }
            lKick.Text = "Suche Kickstarts ..."; lKick.ForeColor = Dim;
            await Task.Delay(300);
            if (no != kickNo) return;
            var r = await Task.Run(() => KickRom.Scan(dir));
            if (no != kickNo) return;
            var ok = r.Any(x => x.WhdName == "kick34005.A500");
            lKick.Text = (r.Count == 0 ? "Kein passendes Kickstart gefunden." : "Gefunden: " + string.Join(", ", r.Select(x => x.Label)) + ".") + (ok ? "" : "\r\nKickstart 1.3 fehlt, viele Spiele brauchen es.");
            lKick.ForeColor = ok ? Green : Red;
        }

        /// <summary>Zeigt, was noch geladen wird und welche eigenen Programme im Tools-Ordner liegen.</summary>
        int toolsNo;
        async Task ScanTools()
        {
            var no = ++toolsNo; var dir = tTools.Text.Trim();
            await Task.Delay(200);
            if (no != toolsNo) return;
            var stop = ClassicWb.Blocked(Cwb);
            var want = Addon.Resolve(AddKeys()).Where(x => !stop.ContainsKey(x.Key)).SelectMany(x => x.Packages).ToList();
            if (Cwb != null) { want.Add(ClassicWb.For(Cwb)); want.Add(Addon.Td22); }
            if (cOpus.Checked) { want.Add(Package.Opus); }
            if (cWhd.Checked) { want.Add(Package.Whd); want.Add(Package.Rtb); }
            if (cLha.Checked) want.Add(Package.Lha);
            var pl = Package.Places(dir); var get = want.Count(x => x.FindLocal(pl) == null);
            lAdds.Text = want.Count == 0 ? "Haken setzen, das Tool lädt alles Nötige aus dem Netz." : get == 0 ? "Alles schon geladen." : "Lädt beim Erstellen " + (get == 1 ? "ein Archiv" : get + " Archive") + " aus dem Netz.";
            lAdds.ForeColor = want.Count > 0 && get == 0 ? Green : Dim;

            if (dir == "") { lPack.Text = "Nur für eigene Programme, die oben nicht stehen. Kann leer bleiben."; lPack.ForeColor = Dim; }
            else if (!Directory.Exists(dir)) { lPack.Text = "Den Ordner gibt es nicht."; lPack.ForeColor = Red; }
            else
            {
                var own = await Task.Run(() => OwnTools.Find(dir));
                if (no != toolsNo) return;
                lPack.Text = own.Count == 0 ? "Keine eigenen Programme drin." : "Kommt nach Programs: " + string.Join(", ", own.Take(4).Select(x => Path.GetFileName(x))) + (own.Count > 4 ? " und " + (own.Count - 4) + " weitere" : "");
                lPack.ForeColor = own.Count == 0 ? Dim : Green;
            }
        }

        List<string> AddKeys() { return adds.Where(x => x.Value.Checked).Select(x => x.Key).ToList(); }

        void ShowDisks()
        {
            var l = disks ?? Workbench.Disks();
            var t = string.Join("\r\n", l.Select(d => (d.Path == null ? (d.Needed ? "FEHLT     " : "optional  ") : d.Verified ? "ok        " : "geändert  ") + d.Volume.PadRight(20) + (d.Path == null ? "" : d.Path)));
            TextWindow("Benötigte Disketten", "Erkannt wird am Inhalt, die Dateinamen sind egal.\r\n\"geändert\" heißt: Diskettenname passt, Inhalt weicht vom Original ab.\r\nDie Modul-Disketten braucht nur, wer kein Kickstart 3.2.3 hat.\r\n\r\n" + t, true);
        }

        // ---------- Erstellen ----------
        async Task Go()
        {
            if (running != null) { running.Cancel(); return; }
            var j = new HdfJob
            {
                Target = tTarget.Text.Trim(), SizeMb = (long)nSize.Value, SystemMb = cOne.Checked ? 0 : (long)nSys.Value,
                InstallOs = rOs.Checked, AdfFolder = tAdf.Text.Trim(), GlowIcons = cDesk.SelectedIndex == 1, ClassicWb = Cwb, ExtraFolder = tExtra.Text.Trim(),
                ToolsFolder = tTools.Text.Trim(), Opus = cOpus.Checked,
                Lha = cLha.Checked, Whdload = cWhd.Checked, KickFolder = tKick.Text.Trim(), Addons = AddKeys()
            };
            try
            {
                if (j.Target != "" && Directory.Exists(j.Target)) j.Target = Path.Combine(j.Target, "dh0.hdf");
                if (j.Target != "" && Path.GetExtension(j.Target) == "") j.Target += ".hdf";
                HdfBuilder.Check(j);
                if (File.Exists(j.Target) && MessageBox.Show(this, j.Target + "\n\ngibt es schon. Beim Ersetzen geht alles verloren, was auf dieser Amiga-Festplatte liegt.\n\nErsetzen?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }
            catch (UserException e) { Warn(e.Message); return; }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is NotSupportedException || e is UnauthorizedAccessException) { Warn("Der Zielpfad stimmt nicht: " + e.Message); return; }

            tTarget.Text = j.Target;
            Save(); Downloads.Load();
            running = new CancellationTokenSource();
            foreach (var c in inputs) c.Enabled = false;
            bGo.Text = "Abbrechen"; log.Clear(); bar.Value = 0;
            string error = null; var stopped = false;
            try
            {
                var b = new HdfBuilder { Log = Say, Cancel = running.Token, Progress = p => BeginInvoke(new Action(() => bar.Value = Math.Max(0, Math.Min(100, p)))) };
                await Task.Run(() => b.Run(j));
            }
            catch (OperationCanceledException) { stopped = true; }
            catch (UserException e) { error = e.Message; }
            catch (UnauthorizedAccessException) { error = "In den Zielordner darf nicht geschrieben werden."; }
            catch (IOException e) { error = e.Message; }
            catch (Exception e) { error = "Unerwarteter Fehler: " + e.Message; Say(e.ToString()); }
            running = null;
            foreach (var c in inputs) c.Enabled = true;
            Enabled_();
            bGo.Text = "HDF erstellen";
            if (stopped) { bar.Value = 0; Say("Abgebrochen."); return; }
            if (error != null) { bar.Value = 0; Say("FEHLER: " + error); Warn(error); return; }
            Say(""); Say("NanoMig: Datei auf die SD-Karte kopieren und im Menü (F12) als Harddisk DH0 auswählen."); Say("Original Amiga: Datei auf eine CF- oder SD-Karte schreiben, siehe Hilfe.");
            if (MessageBox.Show(this, "Die Festplatte ist fertig:\n" + j.Target + "\n\nOrdner öffnen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                try { Process.Start("explorer.exe", "/select,\"" + j.Target + "\""); } catch (System.ComponentModel.Win32Exception) { }
        }

        void Warn(string s) { MessageBox.Show(this, s, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

        void TextWindow(string title, string text, bool mono)
        {
            using (var f = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(760, 480), MinimizeBox = false, ShowInTaskbar = false })
            {
                var t = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, WordWrap = !mono, BackColor = Color.White, Font = mono ? new Font("Consolas", 9f) : new Font("Segoe UI", 10f), Text = text };
                f.Controls.Add(t); t.Select(0, 0); f.ShowDialog(this);
            }
        }

        void ShowHelp()
        {
            TextWindow("Hilfe", System.Text.Encoding.UTF8.GetString(HdfBuilder.Resource("hilfe.txt")).Replace("\r", "").Replace("\n", "\r\n"), false);
        }

        // ---------- Einstellungen merken ----------
        /// <summary>Alles, was im Fenster eingestellt ist. Gilt für die gemerkten Einstellungen und für Profile.</summary>
        List<KeyValuePair<string, string>> Values()
        {
            var l = new List<KeyValuePair<string, string>>();
            Action<string, object> add = (k, v) => l.Add(new KeyValuePair<string, string>(k, v is bool ? ((bool)v ? "ja" : "nein") : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
            add("amigaos_installieren", rOs.Checked); add("adf_ordner", tAdf.Text); add("workbench", Desks[cDesk.SelectedIndex]); add("work_ordner", tExtra.Text);
            add("groesse_mb", (long)nSize.Value); add("workbench_mb", (long)nSys.Value); add("eine_partition", cOne.Checked); add("ziel", tTarget.Text);
            add("directory_opus", cOpus.Checked); add("whdload", cWhd.Checked); add("lha", cLha.Checked); add("programme", string.Join(",", AddKeys()));
            add("kickstarts", tKick.Text); add("tools_ordner", tTools.Text);
            return l;
        }

        void Apply(IEnumerable<KeyValuePair<string, string>> values)
        {
            foreach (var z in values)
            {
                string k = z.Key.ToLowerInvariant(), v = z.Value; long n; long.TryParse(v, out n);
                var on = v.Equals("ja", StringComparison.OrdinalIgnoreCase) || v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
                switch (k) // zweiter Name: bis Version 1.3
                {
                    case "adf_ordner": case "adf": tAdf.Text = v; break;
                    case "work_ordner": case "eigene": tExtra.Text = v; break;
                    case "ziel": tTarget.Text = v; break;
                    case "groesse_mb": case "mb": if (n >= nSize.Minimum && n <= nSize.Maximum) nSize.Value = n; break;
                    case "workbench_mb": case "dh0": if (n >= nSys.Minimum && n <= nSys.Maximum) nSys.Value = n; break;
                    case "eine_partition": case "eine": cOne.Checked = on; break;
                    case "glowicons": case "glow": cDesk.SelectedIndex = on ? 1 : 0; break; // bis Version 1.4
                    case "workbench": var di = Array.FindIndex(Desks, q => q.Equals(v, StringComparison.OrdinalIgnoreCase)); if (di >= 0) cDesk.SelectedIndex = di; break;
                    case "tools_ordner": case "tools": tTools.Text = v; break;
                    case "directory_opus": case "opusan": cOpus.Checked = on; break;
                    case "kickstarts": case "kick": tKick.Text = v; break;
                    case "whdload": case "whd": cWhd.Checked = on; break;
                    case "lha": cLha.Checked = on; break;
                    case "programme":
                        var want = v.Split(',').Select(x => x.Trim()).ToList();
                        foreach (var a in adds) a.Value.Checked = false;
                        foreach (var a in adds) if (want.Contains(a.Key, StringComparer.OrdinalIgnoreCase)) a.Value.Checked = true;
                        break;
                    case "amigaos_installieren": if (on) rOs.Checked = true; else rEmpty.Checked = true; break;
                    case "leer": if (on) rEmpty.Checked = true; else rOs.Checked = true; break;
                    case "profil": cProf.Text = v; break;
                }
            }
            Lock();
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Settings));
                File.WriteAllLines(Settings, Values().Select(x => x.Key + "=" + x.Value).Concat(new[] { "profil=" + (cProf.Items.Contains(cProf.Text) ? cProf.Text : "") }));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void LoadSettings()
        {
            string[] l;
            try { if (!File.Exists(Settings)) return; l = File.ReadAllLines(Settings); }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            Apply(l.Where(z => z.IndexOf('=') > 0).Select(z => new KeyValuePair<string, string>(z.Substring(0, z.IndexOf('=')), z.Substring(z.IndexOf('=') + 1))));
        }

        // ---------- Profile ----------
        static string ProfileFile { get { return Ini.Locate("Profile.ini"); } }
        const string ProfileHead = "EasyAmigaHDF by FrankyByte: deine Profile\nJeder Abschnitt in eckigen Klammern ist ein Profil. Du kannst die Werte auch hier ändern.\nSchalter stehen auf ja oder nein. Danach im Tool auf \"Neu laden\" klicken und das Profil auswählen.";

        Ini Profiles()
        {
            try { return Ini.Read(ProfileFile); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Profile.ini lässt sich nicht lesen:\n" + e.Message); return null; }
        }

        void ListProfiles()
        {
            var i = Profiles(); if (i == null) return;
            var t = cProf.Text; cProf.Items.Clear();
            foreach (var s in i.Sections) cProf.Items.Add(s.Key);
            cProf.Text = t;
        }

        void UseProfile(string name)
        {
            var i = Profiles(); if (i == null) return;
            var p = i[name];
            if (p == null) { Warn("Das Profil \"" + name + "\" gibt es nicht mehr."); ListProfiles(); return; }
            Apply(p); Enabled_(); Parts();
            Say("Profil \"" + name + "\" geladen.");
        }

        void SaveProfile()
        {
            var name = cProf.Text.Replace("[", "").Replace("]", "").Trim().TrimStart(';', '#').Trim();
            if (name == "") { Warn("Bitte oben bei Profil einen Namen eintippen."); cProf.Focus(); return; }
            var i = Profiles(); if (i == null) return;
            if (i[name] != null && MessageBox.Show(this, "Das Profil \"" + name + "\" gibt es schon. Überschreiben?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            i.Set(name, Values());
            if (!WriteProfiles(i)) return;
            cProf.Text = name; ListProfiles();
            Say("Profil \"" + name + "\" gespeichert in " + ProfileFile);
        }

        void DeleteProfile()
        {
            var name = cProf.Text.Trim(); var i = Profiles(); if (i == null) return;
            if (i[name] == null) { Warn("Bitte erst ein gespeichertes Profil auswählen."); return; }
            if (MessageBox.Show(this, "Profil \"" + name + "\" löschen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            i.Remove(name);
            if (!WriteProfiles(i)) return;
            cProf.Text = ""; ListProfiles();
            Say("Profil \"" + name + "\" gelöscht.");
        }

        bool WriteProfiles(Ini i)
        {
            try { i.Write(ProfileFile, ProfileHead); return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Profile.ini lässt sich nicht speichern:\n" + e.Message); return false; }
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] a)
        {
            if (a.Length >= 6 && a[0] == "--build") return Cli.Run(a);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
