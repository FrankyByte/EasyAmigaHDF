using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasyTangHdf
{
    public class MainForm : Form
    {
        public const string Version = "1.3 BETA";
        static readonly Color Grey = Color.FromArgb(217, 217, 217), Red = Color.FromArgb(163, 32, 26), Gold = Color.FromArgb(212, 160, 23),
            Blue = Color.FromArgb(68, 105, 145), Dim = Color.FromArgb(105, 105, 105), Green = Color.FromArgb(24, 130, 60);

        readonly RadioButton rOs = new RadioButton(), rEmpty = new RadioButton();
        readonly TextBox tAdf = new TextBox(), tExtra = new TextBox(), tTarget = new TextBox(), tTools = new TextBox(), tKick = new TextBox();
        readonly Button bAdf = new Button(), bExtra = new Button(), bExtraX = new Button(), bTarget = new Button(), bGo = new Button(), bList = new Button(), bReload = new Button(), bTools = new Button(), bKick = new Button();
        readonly Label lDisks = new Label(), lParts = new Label(), lHint = new Label(), lOpus = new Label(), lKick = new Label(), lPack = new Label(), lLha = new Label();
        readonly CheckBox cGlow = new CheckBox(), cOne = new CheckBox(), cOpus = new CheckBox(), cWhd = new CheckBox(), cLha = new CheckBox();
        readonly NumericUpDown nSize = new NumericUpDown(), nSys = new NumericUpDown();
        readonly ProgressBar bar = new ProgressBar();
        readonly TextBox log = new TextBox();
        readonly List<Button> sizes = new List<Button>();
        readonly List<Control> inputs = new List<Control>();
        List<DiskInfo> disks;
        GroupBox gx;
        int scanNo;
        CancellationTokenSource running;
        static string Settings { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyTangHDF", "einstellungen.txt"); } }

        public MainForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            Text = "EasyTang HDF " + Version + " by FrankyByte";
            BackColor = Grey;
            ClientSize = new Size(1136, 640);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            var h = new Label { Text = "EasyTang HDF", Font = new Font("Segoe UI", 17f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 6) };
            Controls.Add(h);
            Controls.Add(new Label { Text = "by FrankyByte", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Gold, AutoSize = true, Location = new Point(196, 15) });
            Controls.Add(new Label { Text = "Festplatten-Image für den NanoMig", ForeColor = Dim, AutoSize = true, Location = new Point(318, 18) });
            var help = Btn(this, new Button(), "Hilfe", 1052, 11, 72, 28); help.Click += (s, e) => ShowHelp();

            // 1 Inhalt
            var g1 = Box("1  Was soll auf die Festplatte?", 12, 50, 600, 226);
            rOs.Text = "AmigaOS 3.2.3 auf Deutsch, fertig installiert"; Place(g1, rOs, 14, 24, 380, 22); rOs.Font = new Font(Font, FontStyle.Bold); rOs.Checked = true;
            Lab(g1, "ADF-Disketten:", 32, 55); Place(g1, tAdf, 152, 52, 332, 23); Btn(g1, bAdf, "Ordner ...", 492, 50, 94, 27);
            Place(g1, lDisks, 152, 80, 332, 34); lDisks.ForeColor = Dim; Btn(g1, bReload, "Neu laden", 492, 80, 94, 27); Btn(g1, bList, "Liste ...", 492, 110, 94, 27);
            tip.SetToolTip(bReload, "Liest alle gewählten Ordner neu ein, zum Beispiel wenn du Dateien dazukopiert hast.");
            cGlow.Text = "bunte Symbole (GlowIcons), 16 Farben, langsamer"; Place(g1, cGlow, 152, 115, 334, 22);
            rEmpty.Text = "Leere Festplatte, nur eingeteilt und formatiert"; Place(g1, rEmpty, 14, 144, 380, 22); rEmpty.Font = new Font(Font, FontStyle.Bold);
            Lab(g1, "Ordner für Work:", 14, 179); Place(g1, tExtra, 134, 176, 316, 23); Btn(g1, bExtraX, "x", 456, 174, 28, 27); Btn(g1, bExtra, "Ordner ...", 492, 174, 94, 27);
            Lab(g1, "Der Inhalt landet am Amiga in der Schublade \"FrankyByte\". Kann leer bleiben.", 134, 202); g1.Controls[g1.Controls.Count - 1].ForeColor = Dim;

            // Zusätze
            gx = Box("Zusätze für die Workbench", 624, 50, 500, 226);
            Lab(gx, "Tools-Ordner:", 14, 27); Place(gx, tTools, 134, 24, 250, 23); Btn(gx, bTools, "Ordner ...", 392, 22, 94, 27);
            Lab(gx, "Hier liegen die LHA- und LZX-Dateien, gepackt lassen.", 134, 51); gx.Controls[gx.Controls.Count - 1].ForeColor = Dim;
            cOpus.Text = "Directory Opus"; Place(gx, cOpus, 14, 75, 118, 22); Place(gx, lOpus, 134, 78, 354, 20);
            cWhd.Text = "WHDLoad"; Place(gx, cWhd, 14, 99, 118, 22); Place(gx, lPack, 134, 102, 354, 20);
            cLha.Text = "LHA-Entpacker"; Place(gx, cLha, 14, 123, 118, 22); Place(gx, lLha, 134, 126, 354, 20);
            Lab(gx, "Kickstarts:", 14, 159); Place(gx, tKick, 134, 156, 250, 23); Btn(gx, bKick, "Ordner ...", 392, 154, 94, 27);
            Place(gx, lKick, 134, 184, 354, 36); lKick.ForeColor = Dim;
            tip.SetToolTip(tKick, "Nur für WHDLoad. Gibt es im Tools-Ordner einen Ordner Kickstarts, trägt das Tool ihn hier ein.");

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
            lHint.Text = "Als dh0.hdf im Hauptverzeichnis der SD-Karte findet der NanoMig sie von selbst.";

            Btn(this, bGo, "HDF erstellen", 12, 540, 200, 46); bGo.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            bar.SetBounds(224, 552, 388, 22); Controls.Add(bar);
            Controls.Add(new Label { Text = "Version " + Version + "  ·  nutzt Hst.Amiga (H. N. Stengaard) und pfs3aio (M. Pelt, T. Wilen)", ForeColor = Dim, AutoSize = true, Location = new Point(12, 612) });

            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.BackColor = Color.FromArgb(17, 17, 17); log.ForeColor = Color.FromArgb(220, 220, 220);
            log.Font = new Font("Consolas", 9f); log.BorderStyle = BorderStyle.FixedSingle; log.SetBounds(624, 286, 500, 342); Controls.Add(log);

            inputs.AddRange(new Control[] { g1, g2, g3, gx });

            bAdf.Click += (s, e) => { var d = PickFolder("Ordner mit den AmigaOS-3.2- und 3.2.3-Disketten (ADF). Unterordner werden mit durchsucht.", tAdf.Text); if (d != null) { tAdf.Text = d; rOs.Checked = true; } };
            bExtra.Click += (s, e) => { var d = PickFolder("Ordner, dessen Inhalt mit auf die Festplatte soll", tExtra.Text); if (d != null) tExtra.Text = d; };
            bExtraX.Click += (s, e) => tExtra.Text = "";
            bReload.Click += async (s, e) => { Say("Lese die Ordner neu ein."); await ScanDisks(); if (disks != null) Say(lDisks.Text.Replace("\r\n", " ")); await ScanTools(); await ScanKick(); };
            bTools.Click += (s, e) =>
            {
                var d = PickFolder("Ordner mit DOpus416JRbin.lha, Whdload_usr.lha, skick346.lha und LHA. Die Dateien bleiben gepackt.", tTools.Text);
                if (d == null) return;
                tTools.Text = d;
                var k = Path.Combine(d, "Kickstarts");
                if (Directory.Exists(k)) tKick.Text = k;
                if (Opus.Find(d) != null) cOpus.Checked = true;
                if (Package.Whd.FindLocal(new[] { d }) != null) cWhd.Checked = true;
            };
            tTools.TextChanged += async (s, e) => await ScanTools();
            foreach (var c in new[] { cOpus, cWhd, cLha }) c.CheckedChanged += (s, e) => Enabled_();
            bKick.Click += (s, e) => { var d = PickFolder("Ordner mit deinen Kickstart-ROMs. WHDLoad braucht vor allem 1.3 (A500) und 3.1 (A1200).", tKick.Text); if (d != null) { tKick.Text = d; cWhd.Checked = true; } };
            tKick.TextChanged += async (s, e) => await ScanKick();
            bTarget.Click += (s, e) => PickTarget();
            bList.Click += (s, e) => ShowDisks();
            bGo.Click += async (s, e) => await Go();
            tAdf.TextChanged += async (s, e) => await ScanDisks();
            rOs.CheckedChanged += (s, e) => { Enabled_(); Parts(); };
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
            cLha.Checked = true;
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

        void Enabled_() { foreach (Control c in new Control[] { tAdf, bAdf, cGlow, bList, bReload }) c.Enabled = rOs.Checked; if (gx != null && running == null) gx.Enabled = rOs.Checked; tKick.Enabled = bKick.Enabled = lKick.Enabled = cWhd.Checked; var _ = ScanTools(); }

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
            if (s > 8192) t += "\r\nÜber 8 GB ist auf dem Tang noch nicht getestet.";
            else if (HdfBuilder.ImageBytes(s) >= 4294967295) t += "\r\nDie SD-Karte muss mit exFAT formatiert sein, FAT32 kann nur Dateien bis 4 GB.";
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

        /// <summary>Zeigt zu jedem Zusatz, ob alles im Tools-Ordner liegt.</summary>
        int toolsNo;
        async Task ScanTools()
        {
            var no = ++toolsNo; var dir = tTools.Text.Trim();
            await Task.Delay(200);
            if (no != toolsNo) return;
            var bad = dir != "" && !Directory.Exists(dir);
            var o = Opus.Find(dir);
            Stat(lOpus, cOpus, o != null, o != null ? "Version " + o.Version + ", kommt nach Tools, braucht einen 68020" : bad ? "Den Tools-Ordner gibt es nicht." : "Im Tools-Ordner fehlt DOpus416JRbin.lha.");
            var pl = Package.Places(dir);
            Func<Package[], string> miss = p => string.Join(" und ", p.Where(x => x.FindLocal(pl) == null).Select(x => x.Files[0]));
            var w = miss(new[] { Package.Whd, Package.Rtb }); var l = miss(new[] { Package.Lha });
            Stat(lPack, cWhd, w == "", w == "" ? "alles da" : "lädt " + w + " aus dem Netz");
            Stat(lLha, cLha, l == "", l == "" ? "alles da, Aufruf in der Shell: lha x archiv.lha" : "lädt " + l + " aus dem Netz");
        }

        void Stat(Label l, CheckBox c, bool ok, string text) { l.Text = c.Checked ? text : "wird nicht installiert"; l.ForeColor = !c.Checked ? Dim : ok ? Green : Red; }

        void ShowDisks()
        {
            var l = disks ?? Workbench.Disks();
            var t = string.Join("\r\n", l.Select(d => (d.Path == null ? (d.Needed ? "FEHLT     " : "optional  ") : d.Verified ? "ok        " : "geändert  ") + d.Volume.PadRight(20) + (d.Path == null ? "" : d.Path)));
            TextWindow("Benötigte Disketten", "Erkannt wird am Inhalt, die Dateinamen sind egal.\r\n\"geändert\" heißt: Diskettenname passt, Inhalt weicht vom Original ab.\r\nDie Modul-Disketten braucht nur, wer kein Kickstart 3.2.3 im Tang hat.\r\n\r\n" + t, true);
        }

        // ---------- Erstellen ----------
        async Task Go()
        {
            if (running != null) { running.Cancel(); return; }
            var j = new HdfJob
            {
                Target = tTarget.Text.Trim(), SizeMb = (long)nSize.Value, SystemMb = cOne.Checked ? 0 : (long)nSys.Value,
                InstallOs = rOs.Checked, AdfFolder = tAdf.Text.Trim(), GlowIcons = cGlow.Checked, ExtraFolder = tExtra.Text.Trim(),
                ToolsFolder = tTools.Text.Trim(), Opus = cOpus.Checked,
                Lha = cLha.Checked, Whdload = cWhd.Checked, KickFolder = tKick.Text.Trim()
            };
            if (rOs.Checked && cOpus.Checked && tTools.Text.Trim() == "") { Warn("Bitte den Tools-Ordner wählen oder den Haken bei Directory Opus entfernen."); return; }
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
            Save();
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
            Say(""); Say("Jetzt die Datei auf die SD-Karte kopieren,"); Say("im NanoMig-Menü (F12) als Harddisk DH0"); Say("auswählen und den Amiga starten.");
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
        void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Settings));
                File.WriteAllLines(Settings, new[] { "adf=" + tAdf.Text, "eigene=" + tExtra.Text, "ziel=" + tTarget.Text, "mb=" + nSize.Value, "dh0=" + nSys.Value, "eine=" + cOne.Checked, "glow=" + cGlow.Checked, "leer=" + rEmpty.Checked, "tools=" + tTools.Text, "opusan=" + cOpus.Checked, "kick=" + tKick.Text, "whd=" + cWhd.Checked, "lha=" + cLha.Checked });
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
            foreach (var z in l)
            {
                var i = z.IndexOf('='); if (i < 0) continue;
                string k = z.Substring(0, i), v = z.Substring(i + 1); long n; long.TryParse(v, out n);
                if (k == "adf") tAdf.Text = v;
                else if (k == "eigene") tExtra.Text = v;
                else if (k == "ziel") tTarget.Text = v;
                else if (k == "mb" && n >= nSize.Minimum && n <= nSize.Maximum) nSize.Value = n;
                else if (k == "dh0" && n >= nSys.Minimum && n <= nSys.Maximum) nSys.Value = n;
                else if (k == "eine") cOne.Checked = v == "True";
                else if (k == "glow") cGlow.Checked = v == "True";
                else if (k == "tools") tTools.Text = v;
                else if (k == "opusan") cOpus.Checked = v == "True";
                else if (k == "kick") tKick.Text = v;
                else if (k == "whd") cWhd.Checked = v == "True";
                else if (k == "lha") cLha.Checked = v == "True";
                else if (k == "leer") rEmpty.Checked = v == "True";
            }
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
