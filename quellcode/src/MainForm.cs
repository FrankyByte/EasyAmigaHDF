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
        public const string Version = "27/01/b4";
        static readonly Color Grey = Color.FromArgb(217, 217, 217), Red = Color.FromArgb(163, 32, 26), Gold = Color.FromArgb(212, 160, 23),
            Blue = Color.FromArgb(68, 105, 145), Dim = Color.FromArgb(105, 105, 105), Green = Color.FromArgb(24, 130, 60);

        readonly RadioButton rOs = new RadioButton(), rEmpty = new RadioButton();
        readonly TextBox tAdf = new TextBox(), tExtra = new TextBox(), tGames = new TextBox(), tDemos = new TextBox(), tTarget = new TextBox(), tTools = new TextBox(), tKick = new TextBox();
        readonly Button bAdf = new Button(), bExtra = new Button(), bExtraX = new Button(), bGames = new Button(), bGamesX = new Button(), bDemos = new Button(), bDemosX = new Button(), bTarget = new Button(), bGo = new Button(), bList = new Button(), bReload = new Button(), bTools = new Button(), bToolsX = new Button(), bKick = new Button();
        readonly Label lDev = new Label(), lDisks = new Label(), lParts = new Label(), lHint = new Label(), lKick = new Label(), lPack = new Label();
        readonly ComboBox cDesk = new ComboBox(), cModel = new ComboBox(), cCpu = new ComboBox(), cKick = new ComboBox();
        readonly Button bCard = new Button();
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
        readonly ComboBox cScreen = new ComboBox(), cStack = new ComboBox(); readonly TextBox tRoad = new TextBox(); readonly Button bRoad = new Button(); readonly Label lStack = new Label(); readonly TextBox tSsid = new TextBox(), tKey = new TextBox(); readonly CheckBox xKey = new CheckBox(); readonly Label lWlan = new Label(); readonly TextBox tAga = new TextBox(); readonly Button bAga = new Button(); readonly Label lAga = new Label();
        readonly Dictionary<string, CheckBox> adds = new Dictionary<string, CheckBox>();
        readonly Label lAdds = new Label(), lNeed = new Label(), lSum = new Label(), lSmb = new Label(); readonly Button bConfig = new Button();
        readonly TextBox tHost = new TextBox(), tShare = new TextBox(), tUser = new TextBox(), tPass = new TextBox(); readonly CheckBox xPass = new CheckBox();
        readonly TabPage conf = new TabPage("Config"), games = new TabPage("GAMES"); readonly CheckBox cDb = new CheckBox { Checked = true }; readonly Label lGames = new Label(), lGames1 = new Label(); int gameScan, lvSort = 1; bool lvDown, listed; readonly ListView lv = new ListView(); readonly CheckBox cMiss = new CheckBox(), cLike = new CheckBox(); readonly Button bRead = new Button(), bFine = new Button(); List<Spiele.Row> rows = new List<Spiele.Row>(); SpieleDb gameDb; SpieleEigene mine = SpieleEigene.Load(); CancellationTokenSource reader; Task reading; readonly List<GroupBox> confBoxes = new List<GroupBox>();
        static readonly Dictionary<string, string> PiNames = new Dictionary<string, string> { { "wlan", "WLAN vom Raspberry Pi benutzen" }, { "smb", "Netzlaufwerk vom PC oder NAS" }, { "picasso96", "Picasso96 installieren" }, { "fat32", "Zugriff auf die SD-Karte (FAT32)" }, { "agastorm", "AGA-STORM vorbereiten" }, { "whdwrapper", "WHDLoadWrapper: stellt Emu68 für jedes Spiel passend ein" }, { "emucontrol", "EmuControl: Tempo vom PiStorm selbst einstellen" } };
        readonly Dictionary<string, CheckBox> boxes = new Dictionary<string, CheckBox>(); // alle Programme, auch Opus, WHDLoad und LHA
        readonly Dictionary<string, bool> before = new Dictionary<string, bool>();        // Haken von gesperrten Programmen
        readonly HashSet<string> locked = new HashSet<string>();   // Enabled taugt dafür nicht, das ist auch bei gesperrter Gruppe false
        bool locking, applying, lite;   // lite: war ClassicWB LITE, bis der 68000 kam
        GroupBox gx, gp;
        readonly TabControl tabs = new TabControl(); readonly TabPage page = new TabPage("Amiga-Festplatte (HDF)"); EmuPage emu; NewPage news;
        int scanNo;
        CancellationTokenSource running;
        static string Settings { get { return Path.Combine(Ini.UserDir, "einstellungen.txt"); } }

        public MainForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            Text = "EasyAmigaHDF " + Version + " by FrankyByte";
            BackColor = Grey;
            ClientSize = new Size(1136, 730);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            var h = new Label { Text = "EasyAmigaHDF", Font = new Font("Segoe UI", 17f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 6) };
            Controls.Add(h);
            var logo = new Logo { Location = new Point(198, 6) }; Controls.Add(logo); logo.Click += (s, e) => OpenSite();
            var site = new LinkLabel { Text = "www.franky-net.de", AutoSize = true, LinkColor = Logo.Blue, ActiveLinkColor = Red, VisitedLinkColor = Logo.Blue, Location = new Point(195, 24) }; Controls.Add(site); site.LinkClicked += (s, e) => OpenSite();
            tip.SetToolTip(logo, Logo.Url); tip.SetToolTip(site, "Öffnet die Seite von FrankyByte im Browser.");
            Controls.Add(new Label { Text = "Für original Amiga und NanoMig (Tang Nano 20K)", ForeColor = Dim, AutoSize = true, Location = new Point(318, 18) });
            Controls.Add(new Label { Text = "Profil:", AutoSize = true, Location = new Point(636, 16) });
            cProf.DropDownStyle = ComboBoxStyle.DropDown; cProf.MaxLength = 40; Place(this, cProf, 684, 13, 152, 23);
            Btn(this, bProfSave, "Speichern", 842, 11, 78, 28); Btn(this, bProfDel, "Löschen", 924, 11, 68, 28); var bSave = Btn(this, new Button(), "Sicherung ...", 996, 11, 86, 28); bSave.Click += (s, e) => Backups(); inputs.Add(bSave);
            tip.SetToolTip(bSave, "Sichert deine Spiele-Zuordnungen und Profile oder holt sie zurück.");
            tip.SetToolTip(cProf, "Profil auswählen oder einen neuen Namen eintippen und auf Speichern klicken.");
            tip.SetToolTip(bProfSave, "Speichert alle Ordner, Größen und Haken unter diesem Namen in Profile.ini.");
            var help = Btn(this, new Button(), "Hilfe", 1086, 11, 42, 28); help.Click += (s, e) => ShowHelp();

            tabs.Font = new Font("Segoe UI", 10f, FontStyle.Bold); tabs.SetBounds(0, 44, 1136, 686); tabs.Padding = new Point(14, 4); Controls.Add(tabs);
            page.BackColor = Grey; tabs.TabPages.Add(page); conf.BackColor = Grey; tabs.TabPages.Add(conf); games.BackColor = Grey; tabs.TabPages.Add(games); news = new NewPage(Font, tip); tabs.TabPages.Add(news); inputs.Add(news); emu = new EmuPage(Font, tip); tabs.TabPages.Add(emu);
            news.Games = () => tGames.Text.Trim(); news.Own = () => mine; news.Back += () => tabs.SelectedTab = page; news.Changed += () => { listed = false; sized.Clear(); var _ = Use(); };   // der Tab GAMES liest dann neu ein
            news.Db = async () => { if (cDb.Checked && gameDb == null) { var pl = Package.Places(tTools.Text.Trim()); gameDb = await Task.Run(() => SpieleDb.Load(pl, q => { })); } return cDb.Checked ? gameDb : null; };
            emu.Places = () => Package.Places(tTools.Text.Trim());
            tabs.SelectedIndexChanged += async (s, e) => { if (tabs.SelectedTab == games && !listed && running == null && AnyGames) reading = GamesText(); if (tabs.SelectedTab == news) news.Refresh_(); if (tabs.SelectedTab == emu) await emu.Scan(); };

            // Zielgerät
            var g0 = Box("Für welchen Amiga?", 8, 2, 1112, 56);
            foreach (var c in new[] { cModel, cCpu, cKick }) c.DropDownStyle = ComboBoxStyle.DropDownList;
            Lab(g0, "Modell:", 14, 25); Place(g0, cModel, 72, 22, 200, 23); cModel.Items.AddRange(Target.ModelNames); cModel.SelectedIndex = 0;
            Lab(g0, "Prozessor:", 300, 25); Place(g0, cCpu, 376, 22, 210, 23); cCpu.Items.AddRange(Target.CpuNames); cCpu.SelectedIndex = 1;
            Lab(g0, "Kickstart:", 626, 25); Place(g0, cKick, 700, 22, 90, 23); cKick.Items.AddRange(Target.Kicks); cKick.SelectedIndex = 0;
            Place(g0, lDev, 804, 18, 300, 34); lDev.ForeColor = Dim;
            tip.SetToolTip(cCpu, "Mit Turbokarte zählt der Prozessor auf der Turbokarte.");
            tip.SetToolTip(cKick, "Das Kickstart im Amiga oder im Tang. Es hat nichts mit den Kickstarts für WHDLoad zu tun.");

            // 1 Inhalt
            var g1 = Box("1  Was soll auf die Festplatte?", 8, 62, 600, 236);
            rOs.Text = "AmigaOS 3.2.3 auf Deutsch, fertig installiert"; Place(g1, rOs, 14, 24, 380, 22); rOs.Font = new Font(Font, FontStyle.Bold); rOs.Checked = true;
            Lab(g1, "ADF-Disketten:", 32, 55); Place(g1, tAdf, 152, 52, 332, 23); Btn(g1, bAdf, "Ordner ...", 492, 50, 94, 27);
            Place(g1, lDisks, 152, 80, 332, 34); lDisks.ForeColor = Dim; Btn(g1, bReload, "Neu laden", 492, 80, 94, 27); Btn(g1, bList, "Liste ...", 492, 110, 94, 27);
            tip.SetToolTip(bReload, "Liest alle gewählten Ordner neu ein, zum Beispiel wenn du Dateien dazukopiert hast.");
            Lab(g1, "Workbench:", 32, 117); cDesk.DropDownStyle = ComboBoxStyle.DropDownList; Place(g1, cDesk, 152, 113, 332, 23);
            cDesk.Items.AddRange(new object[] { "normal", "mit GlowIcons, 16 Farben, langsamer", "ClassicWB LITE, 16 Farben, ab 68020 (Amiga 1200)", "ClassicWB 68K, 8 Farben, auch 68000 (Amiga 500)" }); cDesk.SelectedIndex = 0;
            tip.SetToolTip(cDesk, "ClassicWB ist eine fertig eingerichtete Workbench von Bloodwych mit vielen Programmen.\nDas Tool lädt sie aus dem Netz, etwa 20 MB. Ihre Programme sind auf Englisch.");
            rEmpty.Text = "Leere Festplatte, nur eingeteilt und formatiert"; Place(g1, rEmpty, 14, 144, 380, 22); rEmpty.Font = new Font(Font, FontStyle.Bold);
            Lab(g1, "Ordner für Work:", 14, 179); Place(g1, tExtra, 134, 176, 316, 23); Btn(g1, bExtraX, "x", 456, 174, 28, 27); Btn(g1, bExtra, "Ordner ...", 492, 174, 94, 27);
            tip.SetToolTip(tExtra, "Der Inhalt landet am Amiga in der Schublade \"FrankyByte\". Kann leer bleiben.");
            cPlay.Text = "Spiele auf Karte"; Place(g1, cPlay, 14, 206, 118, 22); cPlay.CheckedChanged += (s, e) => { PlayText(); var _ = Use(); };
            tip.SetToolTip(cPlay, "Mit Haken kommen die Spiele und Demos aus dem Tab GAMES mit auf die Festplatte.\nOhne Haken bleiben sie weg, die Ordner bleiben aber eingestellt.");
            Place(g1, lGames1, 134, 208, 350, 20); lGames1.AutoEllipsis = true; var toGames = Btn(g1, new Button(), "GAMES ...", 492, 203, 94, 27); toGames.Click += (s, e) => tabs.SelectedTab = games;

            // Programme zum Anhaken
            gp = Box("Programme", 620, 62, 500, 294);
            // Erklärung direkt unter den Haken, farbig abgesetzt
            gi.BackColor = Color.FromArgb(214, 227, 245); gi.Paint += (s, e) => { using (var b = new SolidBrush(Logo.Blue)) e.Graphics.FillRectangle(b, 0, 0, 4, gi.Height); using (var q = new Pen(Color.FromArgb(120, 155, 205))) e.Graphics.DrawRectangle(q, 0, 0, gi.Width - 1, gi.Height - 1); };
            Place(gp, gi, 10, 122, 480, 76); Place(gi, lInfoT, 12, 6, 356, 18); lInfoT.Font = new Font(Font, FontStyle.Bold); lInfoT.Text = "Wofür ist das?"; Place(gi, lInfo, 12, 28, 460, 46); lInfo.Text = "Fahr mit der Maus über ein Programm oder klick es an, dann steht hier, wofür es gut ist.";
            var bInfo = Btn(gi, new Button(), "Alle ...", 378, 4, 94, 23); bInfo.Click += (s, e) => AllInfos(); tip.SetToolTip(bInfo, "Zeigt alle Programme mit Erklärung, deine Auswahl zuerst.");
            cOpus.Text = "Directory Opus"; tip.SetToolTip(cOpus, "Dateimanager, kommt nach Tools. Braucht einen 68020.");
            cWhd.Text = "WHDLoad"; tip.SetToolTip(cWhd, "Startet Spiele von der Festplatte. Braucht deine Kickstarts, vor allem 1.3 und 3.1.");
            cLha.Text = "LHA-Entpacker"; tip.SetToolTip(cLha, "Aufruf in der Shell: lha x archiv.lha");
            boxes["opus"] = cOpus; boxes["whdload"] = cWhd; boxes["lha"] = cLha;
            var ai = 0;
            foreach (var c in new[] { cOpus, cWhd, cLha }) { Place(gp, c, 14 + ai % 3 * 160, 24, 150, 22); ai++; }
            Action<Addon, CheckBox> hook = (a, c) =>
            {
                adds[a.Key] = boxes[a.Key] = c; tip.SetToolTip(c, a.Tip);
                c.CheckedChanged += (s, e) =>
                {
                    if (locking) return;
                    if (c.Checked) foreach (var k in a.Needs.Where(q => !locked.Contains(q))) adds[k].Checked = true;
                    else foreach (var o in Addon.All.Where(q => q.Needs.Contains(a.Key))) adds[o.Key].Checked = false;
                    if (c.Checked && (a.Key == "igame" || a.Key == "agastorm" || a.Key == "whdwrapper")) cWhd.Checked = true;
                    if (a.Key == "agastorm") AgaText();
                    if (a.Key == "ibrowse" && c.Checked && !applying && !adds["wlan"].Checked) Say(locked.Contains("wlan") ? "IBrowse braucht ein Netzwerk. Ohne PiStorm richtest du Netzwerkkarte und TCP/IP selbst am Amiga ein." : "IBrowse braucht WLAN. Hak es im Tab Config an.");
                    if (a.Key == "fat32") emu.Fat = c.Checked;
                    if (a.Key == "wlan" || a.Key == "smb") WlanText();
                    cScreen.Enabled = adds["picasso96"].Checked;
                    var _ = ScanTools();
                };
            };
            foreach (var a in Addon.All.Where(q => !PiNames.ContainsKey(q.Key)).OrderBy(q => Array.IndexOf(new[] { "igame", "mui", "sysinfo", "toolsdaemon", "copyicon", "govd", "noclick", "ibrowse", "cfcard" }, q.Key)))
            {
                var c = new CheckBox { Text = a.Name }; Place(gp, c, 14 + ai % 3 * 160, 24 + ai / 3 * 24, 158, 22); hook(a, c); ai++;
            }
            Lab(gp, "IBrowse-Key:", 14, 209); Place(gp, tIb, 104, 206, 246, 23); Btn(gp, bIbX, "x", 356, 204, 28, 27); Btn(gp, bIb, "Datei ...", 392, 204, 94, 27);
            tip.SetToolTip(tIb, "Deine gekaufte Datei IBrowse3Key. Leer: IBrowse läuft als Demo."); bIbX.Click += (s, e) => tIb.Text = "";
            bIb.Click += (s, e) => { using (var d = new OpenFileDialog { Title = "Key-Datei für IBrowse", Filter = "IBrowse-Key (IBrowse*Key*)|IBrowse*Key*|Alle Dateien|*.*" }) { if (tIb.Text != "") try { d.InitialDirectory = Path.GetDirectoryName(tIb.Text); } catch (ArgumentException) { } if (d.ShowDialog(this) == DialogResult.OK) tIb.Text = d.FileName; } };
            foreach (var b in boxes.Where(q => !PiNames.ContainsKey(q.Key))) { var key = b.Key; tip.SetToolTip(b.Value, null); /* läge sonst über der Erklärung */ b.Value.MouseEnter += (s, e) => InfoText(key); b.Value.Enter += (s, e) => InfoText(key); b.Value.CheckedChanged += (s, e) => { if (!applying && !locking && b.Value.Focused) InfoText(key); }; }
            Place(gp, lAdds, 14, 237, 370, 20); Btn(gp, bUrls, "Adressen ...", 392, 233, 94, 27);
            tip.SetToolTip(bUrls, "Öffnet Downloads.ini. Dort stehen die Adressen, von denen das Tool lädt.");
            Place(gp, lSum, 14, 266, 370, 20); lSum.AutoEllipsis = true; Btn(gp, bConfig, "Config ...", 392, 262, 94, 27); bConfig.Click += (s, e) => tabs.SelectedTab = conf;
            tip.SetToolTip(bConfig, "Netzwerk, Grafik und SD-Karte für den PiStorm.");

            // Eigenes
            gx = Box("Deine Dateien", 620, 360, 500, 152);
            Lab(gx, "Kickstarts:", 14, 27); Place(gx, tKick, 134, 24, 250, 23); Btn(gx, bKick, "Ordner ...", 392, 22, 94, 27);
            Place(gx, lKick, 134, 52, 354, 34); lKick.ForeColor = Dim;
            Lab(gx, "Tools-Ordner:", 14, 93); Place(gx, tTools, 134, 90, 216, 23); Btn(gx, bToolsX, "x", 356, 88, 28, 27); Btn(gx, bTools, "Ordner ...", 392, 88, 94, 27);
            Place(gx, lPack, 134, 117, 354, 30); lPack.ForeColor = Dim;
            tip.SetToolTip(tKick, "Nur für WHDLoad. Liegt im Tools-Ordner ein Ordner Kickstarts, trägt das Tool ihn hier ein.");
            tip.SetToolTip(tTools, "Nur für eigene Programme, die nicht oben in der Liste stehen: LHA, LZX oder fertige Programmordner. Sie landen am Amiga auf Work in der Schublade Tools. Kann leer bleiben.");
            emu.Picked += () =>
            {
                var t = "Der Inhalt kommt auf der SD-Karte in den Ordner FrankyByte.\n\n" + Emu68.HowTo.Replace("\r\n", "\n\n");
                if (adds["fat32"].Checked) { MessageBox.Show(this, t, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                t += "\n\nDafür braucht der Amiga den Treiber für FAT32, der ist im Tab Config noch nicht angehakt. ";
                if (locked.Contains("fat32")) { Warn(t + "Stell im ersten Tab zuerst Modell und Prozessor (\"PiStorm mit Emu68\") ein und hake dann bei Config \"Zugriff auf die SD-Karte (FAT32)\" an."); return; }
                if (MessageBox.Show(this, t + "Soll ich \"Zugriff auf die SD-Karte (FAT32)\" jetzt anhaken? Die HDF musst du danach neu erstellen.", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) adds["fat32"].Checked = true;
            };

            // ---------- Tab Config ----------
            Place(conf, lNeed, 12, 10, 1100, 20); lNeed.Font = new Font(Font, FontStyle.Bold);
            Func<string, string, int, int, int, int, GroupBox> pi = (key, title, x0, y0, w0, h0) =>
            {
                var g = new GroupBox { Text = title, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }; g.SetBounds(x0, y0, w0, h0); (key == "whdwrapper" ? games : conf).Controls.Add(g); confBoxes.Add(g);
                var c = new CheckBox { Text = PiNames[key] }; Place(g, c, 14, 26, w0 - 28, 22); c.Font = new Font(Font, FontStyle.Bold); hook(Addon.All.First(q => q.Key == key), c); return g;
            };
            Action<GroupBox, string, int, int, int, int> note = (g, t, x0, y0, w0, h0) => { var l = new Label { Text = t, ForeColor = Dim }; Place(g, l, x0, y0, w0, h0); };

            var n1 = pi("wlan", "Netzwerk", 8, 38, 550, 238);
            Lab(n1, "TCP/IP-Stack:", 32, 61); cStack.DropDownStyle = ComboBoxStyle.DropDownList; cStack.Items.AddRange(Netz.StackNames); cStack.SelectedIndex = 0; Place(n1, cStack, 152, 58, 240, 23);
            Place(n1, tRoad, 152, 88, 282, 23); Btn(n1, bRoad, "Ordner ...", 442, 86, 94, 27); Place(n1, lStack, 152, 86, 384, 34);
            tip.SetToolTip(tRoad, "Der Ordner, in dem deine gekaufte Roadshow-Datei (.lha) liegt. Sie bleibt gepackt.\nLeer: Das Tool sucht im Tools-Ordner und neben der EXE."); tRoad.TextChanged += (s, e) => WlanText();
            bRoad.Click += (s, e) => { var d = PickFolder("Ordner mit der gekauften Roadshow-Datei (.lha)", tRoad.Text); if (d != null) tRoad.Text = d; };
            tip.SetToolTip(cStack, "Netzwerk-Software für den Amiga.\nAmiTCP_NG ist frei und verbindet sich beim Start von selbst.\nRoadshow Demo: läuft 15 Minuten, dann ist ein Neustart nötig.\nRoadshow (gekauft): verbindet sich beim Start von selbst.");
            cStack.SelectedIndexChanged += (s, e) => { WlanText(); var _ = ScanTools(); };
            Lab(n1, "WLAN-Name:", 32, 129); Place(n1, tSsid, 152, 126, 240, 23); Lab(n1, "Passwort:", 32, 161); Place(n1, tKey, 152, 158, 240, 23); Place(n1, xKey, 402, 159, 100, 20); Place(n1, lWlan, 152, 188, 384, 36);
            tKey.UseSystemPasswordChar = true; xKey.Text = "verdeckt"; xKey.Checked = true; xKey.CheckedChanged += (s, e) => tKey.UseSystemPasswordChar = xKey.Checked; tSsid.MaxLength = 32; tKey.MaxLength = 63;
            tip.SetToolTip(tSsid, "Name vom WLAN (SSID), Groß- und Kleinschreibung genau wie am Router."); tip.SetToolTip(tKey, "Auf die Amiga-Platte kommt nur der daraus berechnete Schlüssel, nicht das Passwort.\nAm PC speichert das Tool es verschlüsselt, lesbar nur mit deinem Windows-Konto.");
            tSsid.TextChanged += (s, e) => WlanText(); tKey.TextChanged += (s, e) => WlanText();

            var n2 = pi("smb", "Netzlaufwerk (SMB)", 8, 286, 550, 264);
            Lab(n2, "PC oder NAS (IP):", 32, 61); Place(n2, tHost, 152, 58, 240, 23); Lab(n2, "Freigabe:", 32, 93); Place(n2, tShare, 152, 90, 240, 23);
            Lab(n2, "Nutzer:", 32, 125); Place(n2, tUser, 152, 122, 240, 23); Lab(n2, "Passwort:", 32, 157); Place(n2, tPass, 152, 154, 240, 23); Place(n2, xPass, 402, 155, 100, 20); Place(n2, lSmb, 152, 184, 384, 70);
            tPass.UseSystemPasswordChar = true; xPass.Text = "verdeckt"; xPass.Checked = true; xPass.CheckedChanged += (s, e) => tPass.UseSystemPasswordChar = xPass.Checked; tHost.MaxLength = 200; tShare.MaxLength = 100; tUser.MaxLength = 60; tPass.MaxLength = 100;
            tip.SetToolTip(tHost, "Zum Beispiel 192.168.178.20. Du kannst auch \\\\192.168.178.20\\Daten einfügen, das Tool teilt es auf."); tip.SetToolTip(tShare, "Der Name, unter dem der Ordner im Netz freigegeben ist, nicht der Pfad auf dem PC.");
            tip.SetToolTip(tUser, "Nutzer am PC oder NAS. Leer lassen, wenn die Freigabe ohne Anmeldung geht."); tip.SetToolTip(tPass, "Auf die Amiga-Platte kommt nur der NTLM-Hash davon. Leer lassen, dann fragt der Amiga beim Verbinden danach.");
            foreach (var t in new[] { tHost, tShare, tUser, tPass }) t.TextChanged += (s, e) => SmbText();
            tHost.Leave += (s, e) => { string h1, s1; Freigabe.Split(tHost.Text, out h1, out s1); if (tHost.Text != h1) tHost.Text = h1; if (s1 != "") tShare.Text = s1; };

            var n3 = pi("picasso96", "Grafik", 570, 38, 550, 142);
            Lab(n3, "Workbench auf:", 32, 61); cScreen.DropDownStyle = ComboBoxStyle.DropDownList; cScreen.Items.AddRange(Picasso.ScreenNames); cScreen.SelectedIndex = Picasso.Standard; Place(n3, cScreen, 152, 58, 240, 23);
            tip.SetToolTip(cScreen, "Wo die Workbench erscheint. Amiga-Monitor: wie immer am Amiga.\nHDMI: nur noch am Raspberry Pi, der Amiga-Monitor zeigt dann keine Workbench mehr.");
            note(n3, "Damit laufen Programme in hoher Auflösung über den HDMI-Anschluss vom Raspberry Pi. Mit \"Amiga-Monitor\" bleibt die Workbench, wo sie ist. Die Auflösung für HDMI stellst du im Tab EMU68 Turbokarte ein.", 32, 90, 504, 46);
            cScreen.SelectionChangeCommitted += (s, e) =>
            {
                if (cScreen.SelectedIndex > 0 && MessageBox.Show(this, "Mit dieser Einstellung kommt die Workbench nur noch aus dem HDMI-Anschluss vom Raspberry Pi. Der alte Amiga-Monitor zeigt keine Workbench mehr.\n\nNimm das nur, wenn am Raspberry Pi ein Monitor hängt. Er muss " + Picasso.Screens[cScreen.SelectedIndex] + " können.\n\nSpiele und Programme mit normaler Amiga-Grafik kommen weiter über den Amiga-Anschluss, außer du hast einen Framethrower.\n\nWorkbench auf HDMI umstellen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) cScreen.SelectedIndex = 0;
            };

            var n4 = pi("fat32", "SD-Karte im Raspberry Pi", 570, 186, 550, 98);
            note(n4, "Installiert den Treiber fat95. Die SD-Karte erscheint am Amiga als EMU68, gut zum Übertragen von Dateien. Danach im Tab EMU68 Turbokarte auch die SD-Karte neu erstellen.", 32, 50, 504, 46);

            var n5 = pi("agastorm", "AGA-STORM", 570, 290, 550, 200);
            Lab(n5, "Datei (.7z):", 32, 61); Place(n5, tAga, 152, 58, 282, 23); Btn(n5, bAga, "Datei ...", 442, 56, 94, 27);
            Place(n5, lAga, 152, 86, 384, 34); var web = new LinkLabel { Text = "Download-Seite öffnen" }; Place(n5, web, 152, 121, 200, 18);
            note(n5, "Bringt AGA-Spiele auf den Amiga 500 und 600. Picasso96, der Zugriff auf die SD-Karte und WHDLoad kommen automatisch dazu. Die Datei lädst du selbst herunter und lässt sie gepackt. Sie gilt auch für die SD-Karte.", 32, 146, 504, 50);
            tip.SetToolTip(tAga, "Die Datei AGA-Storm_universal_... von " + AgaStorm.Page + ". Sie bleibt gepackt.");
            tAga.TextChanged += (s, e) => { emu.AgaPath = tAga.Text; AgaText(); };
            bAga.Click += (s, e) => { var d = AgaStorm.Pick(this, tAga.Text.Trim()); if (d == null) return; tAga.Text = d; if (!locked.Contains("agastorm")) adds["agastorm"].Checked = true; };
            web.LinkClicked += (s, e) => AgaStorm.OpenPage(this);
            var back = Btn(conf, new Button(), "Zurück zur Festplatte", 8, 566, 200, 40); back.Click += (s, e) => tabs.SelectedTab = page;
            var hint = new Label { Text = "Diese Einstellungen kommen mit auf die Amiga-Festplatte, sobald du dort auf \"HDF erstellen\" klickst. Nach jeder Änderung die HDF neu erstellen und auf die Karte schreiben.", ForeColor = Dim }; Place(conf, hint, 220, 569, 896, 36);

            // ---------- Tab GAMES ----------
            Func<string, int, int, int, int, GroupBox> gb = (title, x0, y0, w0, h0) => { var g = new GroupBox { Text = title, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }; g.SetBounds(x0, y0, w0, h0); games.Controls.Add(g); inputs.Add(g); return g; };
            var s1 = gb("Spiele und Demos für iGame und AGLaunch", 8, 6, 1112, 160);
            Lab(s1, "Ordner mit Spielen:", 14, 29); Place(s1, tGames, 152, 26, 806, 23); Btn(s1, bGamesX, "x", 964, 24, 28, 27); Btn(s1, bGames, "Ordner ...", 1000, 24, 98, 27);
            Lab(s1, "Ordner mit Demos:", 14, 58); Place(s1, tDemos, 152, 55, 806, 23); Btn(s1, bDemosX, "x", 964, 53, 28, 27); Btn(s1, bDemos, "Ordner ...", 1000, 53, 98, 27);
            tip.SetToolTip(tDemos, "Demos für WHDLoad und solche, die einfach als Programm starten. Kommen nach Work:Demos, bei nur einer Partition nach FrankyByte/Demos.\nDisketten-Images (ADF, DMS) kopiert das Tool mit, starten kann es sie nicht.");
            note(s1, "Kommt nach Work:Games und Work:Demos und steht dann in iGame, bei ClassicWB auch in AGLaunch. Archive (LHA, LZX, ZIP) entpackt das Tool dabei.", 152, 82, 946, 20);
            Lab(s1, "QuitKey WHDload Games:", 14, 112); cQuit.DropDownStyle = ComboBoxStyle.DropDownList; cQuit.Items.AddRange(Extras.QuitNames); cQuit.SelectedIndex = 0; Place(s1, cQuit, 176, 109, 210, 23); Place(s1, lQuit, 176, 136, 922, 20); lQuit.AutoEllipsis = true;
            cSave.Text = "Spielstände getrennt speichern in"; cSave.Checked = true; Place(s1, cSave, 400, 109, 224, 22); tSave.Text = "DH1:WHDSaves"; Place(s1, tSave, 628, 109, 240, 23); cSave.CheckedChanged += (s, e) => tSave.Enabled = cSave.Checked;
            foreach (var c in new Control[] { cSave, tSave }) tip.SetToolTip(c, "Steht als SavePath in S:WHDLoad.prefs. Jedes Spiel bekommt darin eine eigene Schublade.\nOhne Haken speichert WHDLoad im Ordner vom Spiel.");
            tip.SetToolTip(cQuit, "Steht als QuitKey in S:WHDLoad.prefs und gilt für alle WHDLoad-Spiele."); cQuit.SelectedIndexChanged += (s, e) => QuitText();
            tip.SetToolTip(tGames, "Unterordner bleiben erhalten. Bei nur einer Partition kommen die Spiele nach FrankyByte/Games.\nBeim Erstellen braucht das Tool neben der HDF kurz so viel Platz, wie die Spiele entpackt groß sind.");
            var s2 = gb("Angaben zu den Spielen", 8, 170, 550, 112);
            cDb.Text = "Titel, Genre, Jahr, Spielerzahl und Chipsatz eintragen"; Place(s2, cDb, 14, 24, 520, 22); cDb.Font = new Font(Font, FontStyle.Bold);
            note(s2, "Kommt aus der WHDLoad-Database von MrV2K. Jedes erkannte Spiel bekommt eine igame.data. Eine vorhandene bleibt, wie sie ist.", 32, 48, 504, 34);
            var dbl = new LinkLabel { Text = "WHDLoad-Database im Browser öffnen" }; Place(s2, dbl, 32, 86, 300, 18);
            dbl.LinkClicked += (s, e) => { try { Process.Start(SpieleDb.Page); } catch (System.ComponentModel.Win32Exception) { Warn("Der Browser lässt sich nicht öffnen. Die Adresse ist " + SpieleDb.Page); } };
            var s3 = pi("whdwrapper", "PiStorm", 570, 170, 550, 112);
            note(s3, "Macht das vor jedem WHDLoad-Spiel von selbst. Braucht Emu68 ab 1.0.", 32, 46, 504, 18);
            var ec = new CheckBox { Text = PiNames["emucontrol"] }; Place(s3, ec, 14, 66, 522, 22); ec.Font = new Font(Font, FontStyle.Bold); hook(Addon.All.First(q => q.Key == "emucontrol"), ec);
            note(s3, "Fenster mit Reglern und drei Tempo-Stufen im Menü Tools. MUI kommt automatisch mit.", 32, 88, 504, 18);
            var s4 = gb("Gefundene Spiele und Demos", 8, 286, 1112, 310);
            Place(s4, lGames, 14, 26, 690, 20); lGames.AutoEllipsis = true; Lab(s4, "Nur zeigen:", 14, 55); cFav.Text = "Favoriten"; Place(s4, cFav, 96, 53, 90, 22); cBought.Text = "Gekauft"; Place(s4, cBought, 190, 53, 84, 22); cLike.Text = "ähnliche Namen"; Place(s4, cLike, 278, 53, 126, 22); cMiss.Text = "nicht erkannte"; Place(s4, cMiss, 408, 53, 126, 22); Btn(s4, bFav, "Favorit", 716, 21, 80, 27); Btn(s4, bBought, "Gekauft", 802, 21, 80, 27);
            tip.SetToolTip(bBought, "Merkt sich die markierten Spiele als gekauft, mit dem heutigen Datum, oder nimmt das wieder weg."); bBought.Click += (s, e) => Favorite(false); cBought.CheckedChanged += (s, e) => ShowRows(); tip.SetToolTip(cBought, "Spiele, die du gekauft hast, zum Beispiel bei itch.io. Ein Klick auf die Spalte Gekauft sortiert nach Datum.");
            tip.SetToolTip(bFav, "Macht die markierten Spiele zu Favoriten oder nimmt sie wieder heraus. Geht auch mit der Leertaste.\nMehrere markieren: mit Strg oder Umschalt anklicken."); bFav.Click += (s, e) => Favorite(); cFav.CheckedChanged += (s, e) => ShowRows(); tip.SetToolTip(cFav, "Am Amiga stehen sie in AGLaunch auf der ersten Seite, in iGame unter Favoriten."); Btn(s4, bFine, "Stimmt so", 888, 21, 90, 27);
            tip.SetToolTip(cLike, "Diese Spiele hat das Tool nur über einen ähnlichen Namen gefunden. Schau nach, ob sie stimmen."); tip.SetToolTip(cMiss, "Nicht in der Datenbank oder Archiv kaputt.");
            tip.SetToolTip(bFine, "Bestätigt die markierten orangen Spiele, sie gelten danach als geprüft.\nMehrere markieren: mit Strg oder Umschalt anklicken, alle mit Strg+A."); bFine.Click += (s, e) => Confirm(); lv.SelectedIndexChanged += (s, e) => FineText(); FineText(); Btn(s4, bRead, "Neu einlesen", 984, 21, 114, 27);
            lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.ShowItemToolTips = true; lv.SmallImageList = Star(); Place(s4, lv, 14, 82, 1084, 216);
            foreach (var c in new[] { new { t = "Favorit", w = 54 }, new { t = "Titel am Amiga", w = 256 }, new { t = "Genre", w = 110 }, new { t = "Jahr", w = 50 }, new { t = "Spieler", w = 60 }, new { t = "Chipsatz", w = 70 }, new { t = "Gekauft", w = 80 }, new { t = "Angaben", w = 150 }, new { t = "Archiv oder Ordner", w = 225 } }) lv.Columns.Add(c.t, c.w);
            lv.ColumnClick += (s, e) => { lvDown = lvSort == e.Column && !lvDown; lvSort = e.Column; ShowRows(); };
            cMiss.CheckedChanged += (s, e) => ShowRows(); cLike.CheckedChanged += (s, e) => ShowRows(); bRead.Click += (s, e) => reading = GamesText(); cDb.CheckedChanged += (s, e) => { if (AnyGames) reading = GamesText(); };
            lv.DoubleClick += (s, e) => EditGame(); lv.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; EditGame(); } if (e.KeyCode == Keys.Space) { e.Handled = e.SuppressKeyPress = true; Favorite(); } if (e.KeyCode == Keys.A && e.Control) { e.Handled = true; lv.BeginUpdate(); foreach (ListViewItem i in lv.Items) i.Selected = true; lv.EndUpdate(); } };
            var hint2 = new Label { Text = "Doppelklick: Titel, Genre und Jahr ändern. \"Favorit\" oder Leertaste: als Favorit markieren. \"Gekauft\": mit Datum merken. Alles steht in Spiele.ini.\nRot heißt nicht erkannt oder kaputt, Orange über einen ähnlichen Namen gefunden. Stimmt ein oranges Spiel, markieren und auf \"Stimmt so\" klicken.", ForeColor = Dim }; Place(games, hint2, 220, 604, 896, 36);
            var back2 = Btn(games, new Button(), "Zurück zur Festplatte", 8, 604, 200, 40); back2.Click += (s, e) => tabs.SelectedTab = page;
            tGames.TextChanged += (s, e) => reading = GamesText(); tDemos.TextChanged += (s, e) => reading = GamesText(); reading = GamesText();

            // 2 Größe
            var g2 = Box("2  Wie groß?", 8, 306, 600, 168);
            var x = 14;
            foreach (var s in new[] { new { t = "512 MB", v = 512 }, new { t = "1 GB", v = 1024 }, new { t = "2 GB", v = 2048 }, new { t = "4 GB", v = 4096 }, new { t = "8 GB", v = 8192 }, new { t = "16 GB", v = 16384 } })
            {
                var b = Btn(g2, new Button { Tag = s.v }, s.t, x, 24, 66, 34); x += 71; sizes.Add(b);
                b.Click += (o, e) => { nSize.Value = Dev.CardMb((int)((Button)o).Tag); SuggestSystem(); };
            }
            Num(g2, nSize, 446, 30, 90, HdfBuilder.MinMb, HdfBuilder.MaxMb, 4096); Lab(g2, "MB", 542, 33);
            Lab(g2, "davon Workbench (DH0):", 14, 74); Num(g2, nSys, 160, 71, 80, 32, HdfBuilder.MaxMb - 32, 1024); Lab(g2, "MB", 246, 74);
            cOne.Text = "alles in einer Partition"; Place(g2, cOne, 300, 72, 180, 22);
            Place(g2, lParts, 14, 99, 574, 32); lParts.ForeColor = Dim; Place(g2, lUse, 14, 132, 574, 32);
            Btn(g2, bFit, "Passend", 492, 69, 94, 27); bFit.Click += (s, e) => Fit(); tip.SetToolTip(bFit, "Stellt die kleinste Größe ein, in die deine Spiele, Tools und Dateien passen, mit etwas Platz für Spielstände.");

            // 3 Ziel
            var g3 = Box("3  Wohin?", 8, 478, 600, 108);
            Place(g3, tTarget, 14, 25, 470, 23); Btn(g3, bTarget, "Speichern ...", 492, 23, 94, 27);
            Place(g3, lHint, 14, 55, 574, 28); lHint.ForeColor = Dim;

            Btn(page, bGo, "HDF erstellen", 8, 604, 180, 46); bGo.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            Btn(page, bCard, "Auf Karte schreiben ...", 196, 604, 170, 46);
            tip.SetToolTip(bCard, "Schreibt die HDF auf eine CF- oder SD-Karte für einen original Amiga. Windows fragt dafür nach Administratorrechten.");
            bar.SetBounds(378, 616, 230, 22); page.Controls.Add(bar);

            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.BackColor = Color.FromArgb(17, 17, 17); log.ForeColor = Color.FromArgb(220, 220, 220);
            log.Font = new Font("Consolas", 9f); log.BorderStyle = BorderStyle.FixedSingle; log.SetBounds(620, 520, 500, 130); page.Controls.Add(log);

            inputs.AddRange(new Control[] { g0, bCard, g1, g2, g3, gx, gp, cProf, bProfSave, bProfDel }); inputs.AddRange(confBoxes);

            bAdf.Click += (s, e) => { var d = PickFolder("Ordner mit den AmigaOS-3.2- und 3.2.3-Disketten (ADF). Unterordner werden mit durchsucht.", tAdf.Text); if (d != null) { tAdf.Text = d; rOs.Checked = true; } };
            bExtra.Click += (s, e) => { var d = PickFolder("Ordner, dessen Inhalt mit auf die Festplatte soll", tExtra.Text); if (d != null) tExtra.Text = d; };
            bExtraX.Click += (s, e) => tExtra.Text = ""; bGamesX.Click += (s, e) => tGames.Text = ""; bDemosX.Click += (s, e) => tDemos.Text = "";
            bDemos.Click += (s, e) => { var d = PickFolder("Ordner mit deinen Demos, gepackt oder entpackt. Unterordner kommen mit.", tDemos.Text); if (d != null) tDemos.Text = d; };
            bGames.Click += (s, e) =>
            {
                var d = PickFolder("Ordner mit deinen WHDLoad-Spielen, gepackt oder entpackt. Unterordner kommen mit.", tGames.Text); if (d == null) return;
                tGames.Text = d; if (rOs.Checked && !locked.Contains("igame")) adds["igame"].Checked = true;
            };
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
            bReload.Click += async (s, e) => { Say("Lese die Ordner neu ein."); sized.Clear(); var _u = Use(); Downloads.Load(); ListProfiles(); await ScanDisks(); if (disks != null) Say(lDisks.Text.Replace("\r\n", " ")); await ScanTools(); await ScanKick(); };
            bTools.Click += (s, e) =>
            {
                var d = PickFolder("Ordner mit deinen eigenen Amiga-Programmen (LHA, LZX oder Programmordner). Sie landen am Amiga in Programs.", tTools.Text);
                if (d == null) return;
                tTools.Text = d;
                var k = Path.Combine(d, "Kickstarts");
                if (Directory.Exists(k)) tKick.Text = k;
            };
            bToolsX.Click += (s, e) => tTools.Text = "";
            tTools.TextChanged += async (s, e) => await ScanTools(); foreach (var q in new[] { tTools, tGames, tDemos, tExtra }) q.TextChanged += (s, e) => { var _ = Use(); };
            foreach (var c in new[] { cOpus, cWhd, cLha }) c.CheckedChanged += (s, e) => Enabled_();
            cWhd.CheckedChanged += (s, e) => { if (!locking && !cWhd.Checked) adds["whdwrapper"].Checked = false; };
            bKick.Click += (s, e) => { var d = PickFolder("Ordner mit deinen Kickstart-ROMs. WHDLoad braucht vor allem 1.3 (A500) und 3.1 (A1200).", tKick.Text); if (d != null) { tKick.Text = d; cWhd.Checked = true; } };
            tKick.TextChanged += async (s, e) => await ScanKick();
            bTarget.Click += (s, e) => PickTarget();
            bList.Click += (s, e) => ShowDisks();
            bGo.Click += async (s, e) => await Go();
            tAdf.TextChanged += async (s, e) => await ScanDisks();
            rOs.CheckedChanged += (s, e) => { Enabled_(); Parts(); var _ = Use(); };
            cDesk.SelectedIndexChanged += (s, e) =>
            {
                if (applying) return;
                lite = false;
                if (Cwb == "LITE" && Dev.Cpu == 0) { Say("ClassicWB LITE braucht einen 68020, mit dem 68000 geht ClassicWB 68K."); cDesk.SelectedIndex = 3; return; }
                Lock();
                if (Cwb != null) Say("ClassicWB " + Cwb + " bringt schon mit: Directory Opus, LHA, SysInfo, ToolsDaemon" + (Cwb == "LITE" ? " und MUI. GoVD passt nicht dazu." : ". GoVD passt nicht dazu. iGame gibt es nur mit ClassicWB LITE oder der normalen Workbench."));
            };
            cModel.SelectedIndexChanged += (s, e) =>
            {
                if (!applying)
                {
                    cCpu.SelectedIndex = cModel.SelectedIndex == 1 || cModel.SelectedIndex == 2 ? 0 : 1;
                    // Ist eine der Größen vom anderen Gerät eingestellt, die passende nehmen
                    foreach (var b in sizes) { var g = (int)b.Tag; if (nSize.Value == g || nSize.Value == new Target { Model = 1 }.CardMb(g)) { nSize.Value = Dev.CardMb(g); break; } }
                }
                Device();
            };
            cCpu.SelectedIndexChanged += (s, e) => Device();
            cKick.SelectedIndexChanged += (s, e) => Device();
            bCard.Click += (s, e) => WriteCard();
            nSize.ValueChanged += (s, e) => Parts();
            nSys.ValueChanged += (s, e) => Parts();
            cOne.CheckedChanged += (s, e) => { nSys.Enabled = !cOne.Checked; Parts(); };
            DragEnter += (s, e) => { if (running == null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) =>
            {
                var f = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (running != null || f == null || f.Length == 0) return;
                if (tabs.SelectedTab == emu) { if (File.Exists(f[0])) emu.RomPath = f[0]; return; }
                var d = Directory.Exists(f[0]) ? f[0] : Path.GetDirectoryName(f[0]);
                tAdf.Text = d; rOs.Checked = true;
            };
            FormClosing += (s, e) =>
            {
                if (running == null) { Save(); Sicherung.Run(); return; }
                e.Cancel = true;
                if (MessageBox.Show(this, "Die HDF wird gerade erstellt. Abbrechen?", Text, MessageBoxButtons.YesNo) == DialogResult.Yes && running != null) running.Cancel();
            };
            ResumeLayout(false);
            PerformLayout();

            tTarget.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "dh0.hdf");
            cOpus.Checked = cWhd.Checked = cLha.Checked = true; adds["whdwrapper"].Checked = adds["cfcard"].Checked = true;
            Downloads.Load(); ListProfiles();
            LoadSettings();
            if (tKick.Text == "") { var _k = ScanKick(); }
            Enabled_(); Device();
            if (tAdf.Text == "") DiskText("Ordner mit den 3.2- und 3.2.3-Disketten wählen. Unterordner werden mit durchsucht.", Dim);
            Say("Version " + Version + ", nutzt Hst.Amiga (H. N. Stengaard) und pfs3aio (M. Pelt, T. Wilen).");
            Say("Bereit."); Shown += (s, e) => OfferBackup();
        }

        readonly ToolTip tip = new ToolTip();

        // ---------- kleine Helfer fürs Fenster ----------
        GroupBox Box(string t, int x, int y, int w, int h)
        {
            var g = new GroupBox { Text = t, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            g.SetBounds(x, y, w, h); page.Controls.Add(g); return g;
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

        Target Dev { get { return new Target { Model = Math.Max(0, cModel.SelectedIndex), Cpu = Math.Max(0, cCpu.SelectedIndex), Kick = Math.Max(0, cKick.SelectedIndex) }; } }

        /// <summary>Alles, was sich mit Modell, Prozessor und Kickstart ändert.</summary>
        void Device()
        {
            if (applying) return;
            var d = Dev;
            if (Cwb == "LITE" && d.Cpu == 0) { Say("ClassicWB LITE braucht einen 68020, jetzt ist ClassicWB 68K gewählt."); cDesk.SelectedIndex = 3; lite = true; }
            else if (lite && d.Cpu != 0 && Cwb == "68K") cDesk.SelectedIndex = 2;
            else Lock();
            if (running == null) bCard.Enabled = d.Real;
            lHint.Text = d.Real ? "Danach mit \"Auf Karte schreiben\" auf eine CF- oder SD-Karte bringen.\r\nAls Datei kopiert findet der Amiga die HDF nicht." : "Als dh0.hdf ins Hauptverzeichnis der SD-Karte kopieren, dann findet der NanoMig sie von selbst.";
            ModuleText(); Parts();
        }

        void ModuleText()
        {
            var m = Dev.Modules;
            if (m.Length == 0) { lDev.Text = "Kickstart 3.2.3 braucht keine Modul-Diskette."; lDev.ForeColor = Dim; return; }
            var miss = disks != null && disks.Any(q => q.Volume == m[0] && q.Path == null);
            lDev.Text = (miss ? "Es fehlt die Diskette " : "Braucht die Diskette ") + m[0] + (disks != null && !miss ? ", ist da." : ".");
            lDev.ForeColor = miss ? Red : disks != null ? Green : Dim;
        }

        /// <summary>Startet das Tool noch einmal mit Administratorrechten, nur für die Karte.</summary>
        async void WriteCard()
        {
            var f = tTarget.Text.Trim(); Target made; long mb; string tmp = null;
            try { if (f != "" && Path.GetExtension(f) == "") f += ".hdf"; f = Path.GetFullPath(f); made = CardWriter.CheckHdf(f); mb = new FileInfo(f).Length; }
            catch (UserException e) { Warn(File.Exists(f) ? e.Message : "Die HDF gibt es noch nicht:\n" + f + "\n\nBitte erst auf \"HDF erstellen\" klicken."); return; }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is NotSupportedException || e is UnauthorizedAccessException) { Warn("Die HDF lässt sich nicht öffnen: " + e.Message); return; }

            // Oft wird erst nach dem Erstellen auf einen echten Amiga umgestellt. Dann passt die Datei nicht.
            var wrong = mb != HdfBuilder.ImageBytes((long)nSize.Value) || made != null && made.Tag != Dev.Tag;
            if (wrong && MessageBox.Show(this, "Diese HDF wurde mit anderen Einstellungen erstellt:\n\nHDF: " + mb / 1048576 + " MB" + (made == null ? "" : ", " + made.Text) + "\nEingestellt: " + (long)nSize.Value + " MB, " + Dev.Text +
                "\n\nBesser erst noch einmal auf \"HDF erstellen\" klicken. Trotzdem diese HDF schreiben?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            bCard.Enabled = bGo.Enabled = false;
            try
            {
                var open = Win.RealPath(f); var root = Path.GetPathRoot(open);
                // Netzlaufwerke gibt es für den Administrator nicht, und von der Karte, die beschrieben wird, kann nicht gelesen werden. Dann eine Kopie nehmen.
                var far = root.StartsWith(@"\\"); if (!far) { var t = new DriveInfo(root).DriveType; far = t == DriveType.Network || t == DriveType.Removable; }
                if (far)
                {
                    tmp = Path.Combine(Path.GetTempPath(), "EasyAmigaHDF_" + Guid.NewGuid().ToString("N") + ".hdf");
                    if (new DriveInfo(Path.GetPathRoot(tmp)).AvailableFreeSpace < mb + 104857600) throw new UserException("Für die Kopie der HDF fehlt Platz auf " + Path.GetPathRoot(tmp) + ". Speicher die HDF auf eine eingebaute Festplatte.");
                    Say("Die HDF liegt auf " + root + ", ich lege erst eine Kopie auf diesem PC an."); bar.Value = 0;
                    await Task.Run(() => HdfBuilder.CopySparse(f, tmp, p => BeginInvoke(new Action(() => bar.Value = p)))); open = tmp;
                }
                Say("Fenster zum Schreiben der Karte geöffnet.");
                if (await Win.RunAsAdmin("--karte \"" + open + "\" \"" + f + "\"") == null) Say("Ohne Administratorrechte geht das Schreiben auf die Karte nicht.");
                else Say("Fenster für die Karte geschlossen.");
            }
            catch (UserException e) { Warn(e.Message); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception || e is ArgumentException) { Say(e.Message); Warn("Das geht so nicht: " + e.Message); }
            if (tmp != null) try { File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            bGo.Enabled = true; Device();
        }

        /// <summary>Sperrt Programme, die ClassicWB schon mitbringt oder nicht verträgt. Beim Zurückschalten kommen die Haken wieder.</summary>
        void Lock()
        {
            var no = Dev.Blocked(Cwb);
            locking = true;
            foreach (var b in boxes)
            {
                bool has; var c = b.Value; var stop = no.TryGetValue(b.Key, out has);
                if (c.Tag == null) c.Tag = c.Text;
                if (stop) { if (c.Checked || !before.ContainsKey(b.Key)) before[b.Key] = c.Checked; c.Checked = false; c.Enabled = false; locked.Add(b.Key); }
                else if (locked.Remove(b.Key)) { c.Enabled = true; c.Checked = before.ContainsKey(b.Key) && before[b.Key]; before.Remove(b.Key); }
                c.Text = (stop ? ((string)c.Tag).Replace("LHA-Entpacker", "LhA").Replace("CF-Karte PCMCIA", "CF-Karte") : (string)c.Tag) + (!stop ? "" : has ? " (dabei)" : " (geht nicht)");
            }
            locking = false; cScreen.Enabled = adds["picasso96"].Checked; AgaText(); WlanText(); emu.Fat = adds["fat32"].Checked;
            // iGame ohne MUI geht nur, wenn ClassicWB MUI mitbringt
            foreach (var a in Addon.All) if (adds[a.Key].Checked) foreach (var k in a.Needs.Where(q => !locked.Contains(q))) adds[k].Checked = true;
            Enabled_();
        }

        void Enabled_() { foreach (Control c in new Control[] { tAdf, bAdf, cDesk, bList, bReload }) c.Enabled = rOs.Checked; if (gx != null && running == null) { gx.Enabled = gp.Enabled = rOs.Checked; foreach (var g in confBoxes) g.Enabled = rOs.Checked; } NeedText(); tKick.Enabled = bKick.Enabled = lKick.Enabled = cWhd.Checked; var _ = ScanTools(); }

        // ---------- Wie viel Platz gebraucht wird ----------
        readonly Dictionary<string, long> sized = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);   // schon gezählte Ordner
        long useSys, usePlay, useTools, useOwn; int useNo; bool useKnown; CancellationTokenSource useStop;
        long UseWork { get { return usePlay + useTools + useOwn; } }

        /// <summary>Zählt im Hintergrund, die Ordner können auf dem Netzlaufwerk liegen.</summary>
        async Task Use()
        {
            var no = ++useNo; if (useStop != null) useStop.Cancel(); var stop = useStop = new CancellationTokenSource(); useKnown = false; UseText();
            await Task.Delay(500); if (no != useNo || IsDisposed) return;
            string g = cPlay.Checked ? tGames.Text.Trim() : "", d = cPlay.Checked ? tDemos.Text.Trim() : "", x = tExtra.Text.Trim(), t = rOs.Checked ? tTools.Text.Trim() : "";
            Func<string, string, Func<long>, long> get = (kind, dir, f) => { if (dir == "") return 0; long n; lock (sized) if (sized.TryGetValue(kind + dir, out n)) return n; n = Directory.Exists(dir) ? f() : 0; lock (sized) sized[kind + dir] = n; return n; };
            Func<string, bool, long> folder = (dir, unpack) => get(unpack ? "u" : "r", dir, () => Platz.Folder(new DirectoryInfo(dir), unpack, stop.Token));
            try
            {
                var r = await Task.Run(() => new[] { folder(g, true) + folder(d, true), get("t", t, () => OwnTools.Find(t).Sum(p => Directory.Exists(p) ? Platz.Folder(new DirectoryInfo(p), false, stop.Token) : Platz.Unpacked(new FileInfo(p)))), folder(x, false) });
                if (no != useNo || IsDisposed) return; usePlay = r[0]; useTools = r[1]; useOwn = r[2]; useKnown = true; UseText();
            }
            catch (OperationCanceledException) { }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException || e is System.Security.SecurityException) { }
        }

        static long Meg(long bytes) { return (bytes + 1048575) / 1048576; }

        void UseText()
        {
            if (!useKnown) { lUse.ForeColor = Dim; lUse.Text = "Rechne aus, wie viel Platz du brauchst ..."; bFit.Enabled = false; return; }
            bFit.Enabled = true; long s = (long)nSize.Value, y = (long)nSys.Value, sys = Meg(useSys), work = Meg(UseWork); var one = cOne.Checked;
            var parts = new[] { new { n = "Spiele", v = usePlay }, new { n = "Tools", v = useTools }, new { n = "eigene", v = useOwn } }.Where(q => q.v > 0).ToList();
            var t = "Gebraucht etwa: Workbench " + Mb(sys) + ", Work " + Mb(work) + (parts.Count == 0 ? "" : parts.Count == 1 ? " (" + parts[0].n + ")" : " (" + string.Join(", ", parts.Select(q => q.n + " " + Mb(Meg(q.v)))) + ")");
            long room = one ? s - sys - work : s - y - work, sroom = one ? room : y - sys;
            var bad = room < 0 || sroom < 0; lUse.ForeColor = bad ? Red : Green;
            lUse.Text = (one ? (bad ? "Das reicht nicht, es fehlen " + Mb(-room) + "." : "Passt, etwa " + Mb(room) + " bleiben frei.") : room < 0 ? "Work ist zu klein, es fehlen " + Mb(-room) + "." : sroom < 0 ? "Die Workbench-Partition ist zu klein, es fehlen " + Mb(-sroom) + "." : "Passt, auf Work bleiben etwa " + Mb(room) + " frei.") + "\r\n" + t;
        }

        static long SystemFor(long s) { return s >= 3500 ? 1024 : s >= 900 ? 512 : s >= 256 ? 200 : Math.Max(32, s / 2); }

        /// <summary>Kleinste Kartengröße, in die alles passt, mit Reserve für Spielstände.</summary>
        void Fit()
        {
            long sys = Meg(useSys) * 5 / 4 + 20, work = Meg(UseWork) * 21 / 20 + 50; var one = cOne.Checked; var max = Dev.Old ? Target.OldMaxMb : HdfBuilder.MaxMb;
            Func<long, bool> ok = s => s <= max && (one ? s >= sys + work : SystemFor(s) >= sys && s - SystemFor(s) >= work);
            var hit = sizes.Select(b => Dev.CardMb((int)b.Tag)).Where(ok).DefaultIfEmpty(0).Min(); if (hit == 0) { var s = (1024 + sys + work + 999) / 1000 * 1000; if (ok(s)) hit = s; }
            if (hit == 0) { Warn("So viel passt nicht auf eine Festplatte" + (Dev.Old ? " mit Kickstart 3.1, da gehen höchstens " + Target.OldMaxMb + " MB" : "") + ". Nimm weniger Spiele."); return; }
            nSize.Value = hit; SuggestSystem(); Say("Größe eingestellt: " + Mb(hit) + ".");
        }

        void SuggestSystem()
        {
            var s = (long)nSize.Value;
            nSys.Value = SystemFor(s);
        }

        void Parts()
        {
            long s = (long)nSize.Value, y = (long)nSys.Value;
            foreach (var b in sizes) { var on = Dev.CardMb((int)b.Tag) == s; b.Enabled = !Dev.Old || Dev.CardMb((int)b.Tag) <= Target.OldMaxMb; b.BackColor = on ? Red : Color.FromArgb(240, 240, 240); b.ForeColor = on ? Color.White : Color.Black; }
            string t;
            if (cOne.Checked) t = "DH0: Workbench " + Mb(s);
            else if (y > s - 32) t = "Die Workbench-Partition ist größer als die Festplatte.";
            else t = "DH0: Workbench " + Mb(y) + "   ·   DH1: Work " + Mb(s - y);
            t += "   ·   Dateisystem PFS3";
            var bad = Dev.SizeError(s, cOne.Checked ? 0 : y);
            lParts.ForeColor = bad != null ? Red : Dim;
            if (bad != null) t += "\r\n" + bad;
            else if (s > 8192) t += "\r\nÜber 8 GB ist noch nicht getestet.";
            else if (Dev.Real && sizes.Any(b => Dev.CardMb((int)b.Tag) == s)) t += "\r\nPasst auf eine Karte mit " + sizes.First(b => Dev.CardMb((int)b.Tag) == s).Text + ". Karten haben immer etwas weniger, als draufsteht.";
            else if (!Dev.Real && HdfBuilder.ImageBytes(s) >= 4294967295) t += "\r\nFür den NanoMig muss die SD-Karte exFAT haben, FAT32 kann nur Dateien bis 4 GB.";
            lParts.Text = t; UseText();
        }
        static string Mb(long m) { return m >= 1024 ? (m / 1024.0).ToString("0.##") + " GB" : m + " MB"; }

        void OpenSite()
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Logo.Url) { UseShellExecute = true }); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is IOException) { Warn("Der Browser lässt sich nicht öffnen. Die Adresse ist " + Logo.Url); }
        }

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
            var no = ++scanNo; var dir = tAdf.Text.Trim(); disks = null; ModuleText();
            if (!Directory.Exists(dir)) { DiskText(dir == "" ? "Ordner mit den 3.2- und 3.2.3-Disketten wählen. Unterordner werden mit durchsucht." : "Den Ordner gibt es nicht.", dir == "" ? Dim : Red); return; }
            DiskText("Suche Disketten ...", Dim);
            await Task.Delay(300);
            if (no != scanNo) return;
            var r = await Task.Run(() => Workbench.Scan(dir));
            if (no != scanNo) return;
            disks = r; ModuleText();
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
            var stop = Dev.Blocked(Cwb);
            var want = Addon.Resolve(AddKeys()).Where(x => !stop.ContainsKey(x.Key)).SelectMany(x => x.Packages).Where(x => x != (emu.Version == 1 ? Picasso.Card15 : Picasso.Card13) && !Netz.Skip(x, cStack.SelectedIndex)).ToList();
            if (Cwb != null) { want.Add(ClassicWb.For(Cwb)); want.Add(Addon.Td22); }
            if (cOpus.Checked) { want.Add(Package.Opus); }
            if (cWhd.Checked) { want.Add(Package.Whd); want.Add(Package.Rtb); }
            if (cLha.Checked) want.Add(Package.Lha);
            if (Dev.CpuLibs) want.Add(Package.CpuLibs);
            NeedText(); var pl = Package.Places(dir); var get = want.Count(x => x.FindLocal(pl) == null);
            lAdds.Text = want.Count == 0 ? "Haken setzen, das Tool lädt alles Nötige aus dem Netz." : get == 0 ? "Alles schon geladen." : "Lädt beim Erstellen " + (get == 1 ? "ein Archiv" : get + " Archive") + " aus dem Netz.";
            // Grob: die leere Workbench gemessen, dazu die Programme ungefähr so groß wie ausgepackt
            useSys = !rOs.Checked ? 0 : (Cwb == "LITE" ? 48 : Cwb != null ? 42 : cDesk.SelectedIndex == 1 ? 14 : 10) * 1048576L + (cWhd.Checked ? 3145728 : 0) + await Task.Run(() => want.Where(x => !x.Key.StartsWith("ClassicWB") && !x.Key.StartsWith("SpieleDb")).Sum(x => { var f = x.FindLocal(pl); return f == null ? 1048576 : Platz.Unpacked(new FileInfo(f)); }));
            if (no != toolsNo) return; if (useKnown) UseText();
            lAdds.ForeColor = want.Count > 0 && get == 0 ? Green : Dim;

            if (dir == "") { lPack.Text = "Nur für eigene Programme, die oben nicht stehen. Kann leer bleiben."; lPack.ForeColor = Dim; }
            else if (!Directory.Exists(dir)) { lPack.Text = "Den Ordner gibt es nicht."; lPack.ForeColor = Red; }
            else
            {
                var own = await Task.Run(() => OwnTools.Find(dir));
                if (no != toolsNo) return;
                lPack.Text = own.Count == 0 ? "Keine eigenen Programme drin." : "Kommt nach Work/Tools: " + string.Join(", ", own.Take(4).Select(x => Path.GetFileName(x))) + (own.Count > 4 ? " und " + (own.Count - 4) + " weitere" : "");
                lPack.ForeColor = own.Count == 0 ? Dim : Green;
            }
        }

        void WlanText()
        {
            var on = adds["wlan"].Checked; tSsid.Enabled = tKey.Enabled = xKey.Enabled = cStack.Enabled = tRoad.Enabled = bRoad.Enabled = on; SmbText(); var own = cStack.SelectedIndex == 2; tRoad.Visible = bRoad.Visible = own; lStack.Visible = !own; lStack.ForeColor = Dim;
            lStack.Text = cStack.SelectedIndex == 0 ? "Verbindet sich beim Start von selbst." : "Läuft 15 Minuten, dann den Amiga neu starten. Zum Verbinden Programs/WLAN öffnen und \"Verbinden\" anklicken.";
            var road = on && own ? Netz.FindBought(tRoad.Text.Trim(), Package.Places(tTools.Text.Trim())) : null; var e = on ? Netz.Check(tSsid.Text.Trim(), tKey.Text) : null;
            if (e == null && on && own && road == null) e = "Im Ordner liegt keine Roadshow-Datei (.lha). Die Demo zählt hier nicht.";
            lWlan.ForeColor = e != null ? Red : Dim;
            lWlan.Text = locked.Contains("wlan") ? "Geht nur mit Prozessor \"PiStorm mit Emu68\"." : !on ? "Oben anhaken, dann Name und Passwort eintragen." : e ?? (tKey.Text == "" ? "Ohne Passwort, also ein offenes WLAN." : (road != null ? "Gefunden: " + Path.GetFileName(road) + ". " : "") + "Der Router braucht WPA2 mit AES, am besten 2,4 GHz.");
        }

        Freigabe Share { get { string h, s; Freigabe.Split(tHost.Text, out h, out s); return new Freigabe { Host = h, Share = s != "" ? s : tShare.Text.Trim().Trim('\\', '/'), User = tUser.Text.Trim(), Key = tPass.Text }; } }

        void SmbText()
        {
            var on = adds["smb"].Checked; foreach (var c in new Control[] { tHost, tShare, tUser, tPass, xPass }) c.Enabled = on;
            var e = on ? Share.Check() : null; lSmb.ForeColor = e != null ? Red : Dim;
            lSmb.Text = locked.Contains("smb") ? "Geht nur mit Prozessor \"PiStorm mit Emu68\"." : !on ? "Am Amiga gibt es dann im Menü Network den Punkt \"Netzlaufwerk\". Damit verbindet er sich mit dem Ordner. Braucht WLAN." : e ??
                (tUser.Text.Trim() == "" ? "Ohne Nutzer klappt es oft nicht. Trag besser einen Nutzer mit Passwort ein." : tPass.Text == "" ? "Ohne Passwort fragt der Amiga beim Verbinden danach." : "Am Amiga im Menü Network \"Netzlaufwerk\" wählen. Danach liegt \"" + Share.Volume + "\" auf der Workbench.");
        }

        bool AnyGames { get { return tGames.Text.Trim() != "" || tDemos.Text.Trim() != ""; } }

        /// <summary>Was im Spieleordner liegt, im Tab GAMES und kurz im ersten Tab. Sucht im Hintergrund, der Ordner kann auf dem Netzlaufwerk liegen.</summary>
        async Task GamesText()
        {
            listed = false; var id = ++gameScan; if (reader != null) reader.Cancel(); var stop = reader = new CancellationTokenSource(); rows.Clear(); ShowRows();
            string d = tGames.Text.Trim(), dd = tDemos.Text.Trim(); Action<string, string, Color> show = (l, k, c) => { lGames.Text = l; lGames.ForeColor = c; brief1 = k; color1 = c; PlayText(); };
            if (!AnyGames) { show("Noch kein Ordner gewählt.", "keine, Ordner im Tab GAMES wählen", Dim); return; }
            show("Suche ...", "Suche ...", Dim); await Task.Delay(300); if (id != gameScan) return;
            Func<string, string> look = x => { try { return Directory.Exists(x) ? Spiele.Info(x) : null; } catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException || e is NotSupportedException) { return null; } };
            var t = d == "" ? "" : await Task.Run(() => look(d)); var td = dd == "" ? "" : await Task.Run(() => look(dd));
            if (id != gameScan || IsDisposed) return;
            if (t == null || td == null) { var w = t == null ? "Den Ordner mit den Spielen gibt es nicht." : "Den Ordner mit den Demos gibt es nicht."; show(w, w, Red); return; }
            var none = t.StartsWith("Darin sind keine") && dd == ""; var brief = t.Replace("Gefunden: ", "").TrimEnd('.') + (dd == "" ? "" : t == "" ? "nur Demos" : ", dazu Demos"); if (t == "") t = "Demos gewählt."; show(t, brief, none ? Red : Green);
            // Die Liste erst, wenn der Tab offen ist, denn dafür lädt das Tool die Datenbank
            if (none || tabs.SelectedTab != games) return;
            show(t + " Lese sie ein ...", brief, Green); var use = cDb.Checked; var places = Package.Places(tTools.Text.Trim());
            try
            {
                if (use && gameDb == null) gameDb = await Task.Run(() => SpieleDb.Load(places, s => { }));
                if (id != gameScan || IsDisposed) return;
                var db = use ? gameDb : null; var own = mine = SpieleEigene.Load(); var r = await Task.Run(() => Spiele.Preview(d, dd, db, own, stop.Token));
                if (id != gameScan || IsDisposed) return;
                rows = r; ShowRows(); listed = true; CountText(use && db == null);
            }
            catch (OperationCanceledException) { }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is UserException) { if (id == gameScan && !IsDisposed) show("Die Liste geht gerade nicht: " + e.Message, brief, Red); }
        }

        string brief1 = ""; Color color1 = Dim;
        void PlayText() { lGames1.Text = cPlay.Checked || !AnyGames ? brief1 : "bleiben weg (" + brief1 + ")"; lGames1.ForeColor = cPlay.Checked ? color1 : Dim; cPlay.Enabled = AnyGames; }

        void CountText(bool noDb)
        {
            int miss = rows.Count(q => q.Bad), like = rows.Count(q => q.Like); int dc = rows.Count(q => q.Demo), gc = rows.Count - dc; var all = (gc > 0 || dc == 0 ? gc + (gc == 1 ? " Spiel" : " Spiele") : "") + (gc > 0 && dc > 0 ? ", " : "") + (dc > 0 ? dc + (dc == 1 ? " Demo" : " Demos") : "");
            lGames.Text = noDb ? all + ", die Datenbank ließ sich nicht laden." : !cDb.Checked ? all + "." : all + (miss == 0 ? ", alle erkannt" : ", davon " + miss + " nicht erkannt") + (like > 0 ? ", " + like + " über ähnliche Namen" : "") + ".";
            lGames.ForeColor = noDb || cDb.Checked && miss > 0 ? Amber : Green;
        }

        static readonly Color Amber = Color.FromArgb(170, 100, 0);

        void EditGame()
        {
            if (lv.SelectedItems.Count == 0) return; var r = (Spiele.Row)lv.SelectedItems[0].Tag;
            if (r.Broken) { Warn(r.File + "\n\n" + (r.State == "Archiv ist kaputt" ? "Das Archiv lässt sich nicht lesen und kommt nicht mit auf die Platte. Lade es neu herunter." : "In dem Archiv ist kein WHDLoad-Spiel, zuordnen geht deshalb nicht.")); return; }
            using (var f = new SpieleWahl(Font, gameDb, r, mine.Find(r.Key) != null))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                try { mine.Set(r.Key, f.Forget ? null : f.Result); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Die Zuordnung lässt sich nicht speichern:\n" + e.Message); return; }
                if (f.Forget) { reading = GamesText(); return; }
                var g = f.Result;
                foreach (var q in rows.Where(q => q.Key.Equals(r.Key, StringComparison.OrdinalIgnoreCase) && !q.Broken)) { q.Title = g.Title; q.Genre = g.Genre; q.Year = g.Year; q.Players = g.Players; q.Chipset = g.Chipset; q.State = Spiele.MineText; q.Mine = true; q.Bad = q.Like = false; }
            }
            Refill();
        }

        void Refill() { var top = lv.TopItem == null ? 0 : lv.TopItem.Index; ShowRows(); CountText(false); if (lv.Items.Count > 0) lv.TopItem = lv.Items[Math.Min(top, lv.Items.Count - 1)]; }
        readonly CheckBox cFav = new CheckBox(); readonly Button bFav = new Button(); readonly CheckBox cBought = new CheckBox(); readonly Button bBought = new Button();

        /// <summary>Der Stern für Favoriten, gezeichnet, weil ihn nicht jede Schrift hat.</summary>
        public static ImageList Star()
        {
            var b = new Bitmap(16, 16, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) using (var p = new SolidBrush(Color.FromArgb(215, 150, 0)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillPolygon(p, Enumerable.Range(0, 10).Select(i => { var r = i % 2 == 0 ? 7.2 : 3.0; var a = Math.PI * (i / 5.0 - 0.5); return new PointF((float)(8 + r * Math.Cos(a)), (float)(8.4 + r * Math.Sin(a))); }).ToArray());
            }
            var l = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit }; l.Images.Add(b); return l;
        }

        /// <summary>Sind alle markierten schon Favorit (oder gekauft), kommen sie heraus, sonst kommen alle dazu.</summary>
        void Favorite(bool fav = true)
        {
            var l = lv.SelectedItems.Cast<ListViewItem>().Select(i => (Spiele.Row)i.Tag).Where(r => !r.Broken).ToList(); if (l.Count == 0) return; var on = l.Any(r => fav ? !r.Fav : r.Bought == ""); var keys = new HashSet<string>(l.Select(r => r.Key), StringComparer.OrdinalIgnoreCase);
            try { if (fav) mine.Fav(keys, on); else mine.Bought(keys, on); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Das lässt sich nicht speichern:\n" + e.Message); return; }
            foreach (var q in rows.Where(q => !q.Broken && keys.Contains(q.Key))) if (fav) q.Fav = on; else q.Bought = mine.Bought(q.Key);
            Refill();
            foreach (ListViewItem i in lv.Items) if (l.Contains((Spiele.Row)i.Tag)) { i.Selected = true; if (i.Tag == l[0]) i.Focused = true; }
        }

        void FineText() { bFav.Enabled = bBought.Enabled = lv.SelectedItems.Count > 0; bFine.Enabled = lv.SelectedItems.Count > 0 && lv.SelectedItems.Cast<ListViewItem>().Any(i => ((Spiele.Row)i.Tag).Like); }

        /// <summary>Markierte Spiele mit ähnlichem Namen so übernehmen, wie sie in der Liste stehen.</summary>
        void Confirm()
        {
            var l = lv.SelectedItems.Cast<ListViewItem>().Select(i => (Spiele.Row)i.Tag).Where(r => r.Like && r.From != null).ToList();
            try { mine.Set(l.Select(r => new KeyValuePair<string, SpieleDb.Game>(r.Key, r.From))); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Die Zuordnung lässt sich nicht speichern:\n" + e.Message); return; }
            foreach (var q in rows.Where(q => q.Like && l.Any(r => r.Key.Equals(q.Key, StringComparison.OrdinalIgnoreCase)))) { q.State = Spiele.MineText; q.Mine = true; q.Like = false; }
            Refill();
        }

        void ShowRows()
        {
            Func<Spiele.Row, string[]> cells = r => new[] { "", r.Title, r.Genre, r.Year > 0 ? r.Year.ToString() : "", r.Players > 0 ? r.Players.ToString() : "", r.Chipset, NewPage.Day(r.Bought), r.State, r.File };
            var l = rows.Where(r => !cMiss.Checked && !cLike.Checked && !cFav.Checked && !cBought.Checked || cBought.Checked && r.Bought != "" || cFav.Checked && r.Fav || cMiss.Checked && r.Bad || cLike.Checked && r.Like).Select(r => new { r, c = cells(r) }).ToList();
            var o = lvSort == 4 ? l.OrderBy(q => q.r.Players) : lvSort == 6 ? l.OrderByDescending(q => q.r.Bought).ThenBy(q => q.r.Title, StringComparer.CurrentCultureIgnoreCase) : lvSort == 0 ? l.OrderBy(q => q.r.Fav ? 0 : 1).ThenBy(q => q.r.Title, StringComparer.CurrentCultureIgnoreCase) : l.OrderBy(q => q.c[lvSort] ?? "", StringComparer.CurrentCultureIgnoreCase); l = (lvDown ? o.Reverse() : o).ToList();
            lv.BeginUpdate(); lv.Items.Clear(); lv.Items.AddRange(l.Select(q => new ListViewItem(q.c.Select(z => z ?? "").ToArray()) { Tag = q.r, ImageIndex = q.r.Fav ? 0 : -1, ForeColor = q.r.Bad ? Red : q.r.Like ? Amber : lv.ForeColor }).ToArray()); lv.EndUpdate(); FineText();
        }

        /// <summary>Kopfzeile im Tab Config und die Kurzfassung im ersten Tab.</summary>
        void NeedText()
        {
            var on = Dev.Real && Dev.Cpu == 2; var l = AddKeys();
            lNeed.ForeColor = !rOs.Checked || !on ? Red : Green;
            lNeed.Text = !rOs.Checked ? "Im ersten Tab ist \"Leere Festplatte\" gewählt. Dann kommt hiervon nichts auf die Platte." : on ? "Einstellungen für " + Target.ModelNames[Dev.Model] + " mit PiStorm und Emu68" : "Geht nur mit einem PiStorm. Stell im ersten Tab dein Modell und bei Prozessor \"PiStorm mit Emu68\" ein.";
            var names = new[] { new[] { "wlan", "WLAN" }, new[] { "smb", "Netzlaufwerk" }, new[] { "picasso96", "Picasso96" }, new[] { "fat32", "SD-Karte" }, new[] { "agastorm", "AGA-STORM" }, new[] { "whdwrapper", "WHDLoadWrapper" }, new[] { "emucontrol", "EmuControl" } }.Where(q => l.Contains(q[0])).Select(q => q[1]).ToList();
            tIb.Enabled = bIb.Enabled = bIbX.Enabled = l.Contains("ibrowse"); QuitText();
            lSum.ForeColor = on && names.Count > 0 ? Green : Dim; lSum.Text = !on ? "PiStorm-Extras: nur mit Prozessor \"PiStorm mit Emu68\"." : names.Count == 0 ? "PiStorm-Extras: nichts gewählt." : "PiStorm: " + string.Join(", ", names);
        }

        /// <summary>Die Zeile AGA-STORM im Tab Config.</summary>
        void AgaText()
        {
            string f = emu.AgaPath, found = emu.FindAga(); bool no = locked.Contains("agastorm"), on = adds["agastorm"].Checked;
            tAga.Enabled = bAga.Enabled = !no; emu.Aga = on;   // die SD-Karte braucht es dann auch
            lAga.ForeColor = no ? Dim : found != null ? Green : f != "" || on ? Red : Dim;
            lAga.Text = no ? "Zurzeit abgeschaltet. Am Amiga 600 mit Pi Zero 2 W startet der Amiga danach mit Fehlern." : found != null ? "Gefunden" + (f == "" || Directory.Exists(f) ? ": " + Path.GetFileName(found) : ".") + (on ? " Kommt nach Work." + (emu.Version == 1 ? " Braucht Emu68 26.0, eingestellt ist 1.0.7." : "") : " Oben noch anhaken.") : f != "" ? "Die Datei gibt es nicht." : on ? "Bitte die heruntergeladene Datei wählen." : "Für AGA-Spiele auf Amiga 500 und 600 mit PiStorm.";
        }

        readonly TextBox tIb = new TextBox(); readonly Button bIb = new Button(), bIbX = new Button(); readonly ComboBox cQuit = new ComboBox(); readonly CheckBox cSave = new CheckBox(); readonly TextBox tSave = new TextBox(); readonly Label lQuit = new Label(), lInfo = new Label(); readonly Panel gi = new Panel(); readonly Label lInfoT = new Label();
        readonly CheckBox cPlay = new CheckBox { Checked = true }; readonly Label lUse = new Label(); readonly Button bFit = new Button();

        void QuitText()
        {
            var num = Extras.QuitCodes[cQuit.SelectedIndex] == 0x5D; var bad = num && Dev.Model == 2; lQuit.ForeColor = bad ? Red : Dim;
            lQuit.Text = bad ? "Der Amiga 600 hat keinen Ziffernblock, da fehlt diese Taste. Nimm F8, F10, ESC oder Help." : cQuit.SelectedIndex == 0 ? "Meist F10, manche Spiele haben eine eigene Taste. Ändern kannst du es auch am Amiga mit WHDLoad Prefs im Menü Games." : Extras.QuitValues[cQuit.SelectedIndex] == "esc" ? "Gilt für alle Spiele. Braucht ein Spiel ESC selbst, beendet die Taste es trotzdem." : "Gilt für alle WHDLoad-Spiele. Ändern kannst du es auch am Amiga mit WHDLoad Prefs im Menü Games.";
        }

        static readonly Dictionary<string, string> Infos = new Dictionary<string, string> {
            { "opus", "Dateimanager mit zwei Fenstern nebeneinander: kopieren, löschen, umbenennen, Archive ansehen. Liegt in Tools/DOpus. Braucht einen 68020." },
            { "whdload", "Startet Spiele und Demos von der Festplatte, die sonst nur von Diskette laufen. Braucht deine Kickstart-ROMs, vor allem 1.3 und 3.1." },
            { "lha", "Packt LHA-Archive aus, das übliche Format im Aminet. Aufruf in der Shell: lha x archiv.lha" },
            { "igame", "Zeigt deine WHDLoad-Spiele als Liste und startet sie per Doppelklick. Den Ordner mit den Spielen wählst du im Tab GAMES." },
            { "mui", "Baukasten für Fenster und Knöpfe. Allein tut MUI nichts, iGame, EmuControl und IBrowse brauchen es." },
            { "sysinfo", "Zeigt, was im Amiga steckt: Prozessor, Speicher, Chipsatz, Laufwerke. Misst auch das Tempo." },
            { "toolsdaemon", "Eigene Menüs oben in der Workbench. Deine Programme stehen schon drin, ändern kannst du sie mit Prefs/ToolsPrefs." },
            { "copyicon", "Befehl für die Shell. Gibt einer Datei oder Schublade das Bild von einem anderen Icon." },
            { "govd", "Mehrere Workbench-Oberflächen, zwischen denen du umschaltest. Einstellungen in Prefs/GoVD-conf." },
            { "noclick", "Das Diskettenlaufwerk klickt nicht mehr, wenn keine Diskette drin ist. Klickt es trotzdem weiter, lass NoClick weg, sonst kann das Laufwerk Schaden nehmen." },
            { "cfcard", "Für eine CF-Karte im PCMCIA-Schacht an der Seite, nicht für die eingebaute. Sie muss mit FAT32 formatiert sein und erscheint dann auf der Workbench. Nur A600 und A1200." },
            { "ibrowse", "Browser fürs Internet. MUI, AmiSSL 6 (für https) und OpenURL kommen mit. Braucht WLAN oder ein anderes Netzwerk. Ohne Key läuft er als Demo." },
            { "wlan", "Bringt den Amiga über das WLAN vom Raspberry Pi ins Netz." }, { "smb", "Öffnet einen freigegebenen Ordner vom PC oder NAS als Laufwerk auf der Workbench. Braucht WLAN." },
            { "picasso96", "Grafiktreiber: Programme laufen in hoher Auflösung über den HDMI-Anschluss vom Raspberry Pi." }, { "fat32", "Der Amiga liest und beschreibt damit die SD-Karte im Raspberry Pi, gut zum Übertragen von Dateien." },
            { "whdwrapper", "Stellt Emu68 vor jedem WHDLoad-Spiel passend ein." }, { "emucontrol", "Fenster mit den Reglern von Emu68 und drei Tempo-Stufen, für Spiele, denen der PiStorm zu schnell ist." } };

        void InfoText(string key)
        {
            string t; if (running != null || !Infos.TryGetValue(key, out t)) return;
            lInfoT.Text = "Wofür ist das?  " + Name_(key); lInfo.Text = t;
        }
        string Name_(string key) { var a = Addon.All.FirstOrDefault(q => q.Key == key); return a != null ? a.Name : key == "opus" ? "Directory Opus" : key == "lha" ? "LHA-Entpacker" : "WHDLoad"; }

        void AllInfos()
        {
            Func<bool, string> part = on => string.Join("\r\n\r\n", Infos.Where(q => boxes[q.Key].Checked == on).Select(q => Name_(q.Key) + "\r\n" + q.Value)); string a = part(true), b = part(false);
            TextWindow("Programme", "DEINE AUSWAHL\r\n\r\n" + (a == "" ? "Noch nichts angehakt." : a) + (b == "" ? "" : "\r\n\r\n\r\nNICHT GEWÄHLT\r\n\r\n" + b), false);
        }

        void Backups()
        {
            using (var f = new SicherungForm(Font)) { f.ShowDialog(this); if (f.Changed) Imported(); }
        }
        void Imported() { ListProfiles(); if (AnyGames) reading = GamesText(); Say("Spiele-Zuordnungen und Profile sind importiert."); }

        /// <summary>Frisch ausgepackte Version ohne eigene Daten: die letzte Sicherung anbieten.</summary>
        void OfferBackup()
        {
            if (File.Exists(ProfileFile) || File.Exists(SpieleEigene.FilePath)) return;
            var b = Sicherung.List().FirstOrDefault(); if (b == null) return;
            try
            {
                if (MessageBox.Show(this, "Diese Version ist noch leer. Es gibt eine Sicherung vom " + b.Date.ToString("dd.MM.yyyy HH:mm") + ". Darin: " + Sicherung.Text(b.Games, b.Profiles) + ".\n\nJetzt übernehmen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { Sicherung.Import(b.Dir); Imported(); }
                else new Ini().Write(SpieleEigene.FilePath, SpieleEigene.Head);   // sonst käme die Frage bei jedem Start
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn("Das Importieren hat nicht geklappt:\n" + e.Message); }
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
            var aga = rOs.Checked && adds["agastorm"].Checked;
            if (aga && emu.FindAga() == null) { Warn("AGA-STORM ist angehakt, aber die Datei fehlt noch.\n\nLade sie über \"Download-Seite öffnen\" herunter und wähle sie im Tab Config aus, oder nimm den Haken weg."); return; }
            var net = rOs.Checked && adds["wlan"].Checked ? Netz.Check(tSsid.Text.Trim(), tKey.Text) : null; if (net != null) { tabs.SelectedTab = conf; Warn("WLAN: " + net); return; }
            if (rOs.Checked && adds["wlan"].Checked && cStack.SelectedIndex == 2) try { await Netz.ReadBought(Netz.FindBought(tRoad.Text.Trim(), Package.Places(tTools.Text.Trim()))); } catch (UserException e) { tabs.SelectedTab = conf; Warn(e.Message); return; }
            var ibk = rOs.Checked && adds["ibrowse"].Checked ? IBrowse.CheckKey(tIb.Text.Trim()) : null; if (ibk != null) { Warn(ibk); return; }
            var sv = rOs.Checked && cWhd.Checked && cSave.Checked ? tSave.Text.Trim() == "" ? "Im Tab GAMES fehlt die Schublade für die Spielstände." : Extras.CheckSave(tSave.Text.Trim()) : null; if (sv != null) { tabs.SelectedTab = games; Warn(sv); return; }
            var smb = rOs.Checked && adds["smb"].Checked ? Share : null; if (smb != null && smb.Check() != null) { tabs.SelectedTab = conf; Warn("Netzlaufwerk: " + smb.Check()); return; }
            var j = new HdfJob
            {
                Target = tTarget.Text.Trim(), SizeMb = (long)nSize.Value, SystemMb = cOne.Checked ? 0 : (long)nSys.Value,
                InstallOs = rOs.Checked, AdfFolder = tAdf.Text.Trim(), GlowIcons = cDesk.SelectedIndex == 1, ClassicWb = Cwb, ExtraFolder = tExtra.Text.Trim(), GamesFolder = cPlay.Checked ? tGames.Text.Trim() : "", DemosFolder = cPlay.Checked ? tDemos.Text.Trim() : "", GamesDb = cDb.Checked, IbKey = tIb.Text.Trim(), QuitKey = Extras.QuitCodes[cQuit.SelectedIndex], SavePath = cSave.Checked ? tSave.Text.Trim() : "",
                ToolsFolder = tTools.Text.Trim(), Opus = cOpus.Checked,
                Lha = cLha.Checked, Whdload = cWhd.Checked, KickFolder = tKick.Text.Trim(), Addons = AddKeys(), For = Dev, Stack = cStack.SelectedIndex, RoadshowPath = tRoad.Text.Trim(), Ssid = tSsid.Text.Trim(), WlanKey = tKey.Text, Share = smb, Screen = cScreen.SelectedIndex, AgaStormPath = aga ? emu.FindAga() : null, OldEmu68 = emu.Version == 1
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
            if (reading != null && !reading.IsCompleted) { Say("Warte auf die Spieleliste ..."); if (reader != null) reader.Cancel(); await reading; }   // sonst laden beide zugleich die Datenbank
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
            Enabled_(); Device();
            bGo.Text = "HDF erstellen";
            if (stopped) { bar.Value = 0; Say("Abgebrochen."); return; }
            if (error != null) { bar.Value = 0; Say("FEHLER: " + error); Warn(error); return; }
            Say(""); Say(j.For.Real ? "Jetzt mit \"Auf Karte schreiben\" auf eine CF- oder SD-Karte bringen." : "Datei auf die SD-Karte kopieren und im Menü (F12) als Harddisk DH0 auswählen.");
            if (j.For.Real)
            {
                if (MessageBox.Show(this, "Die Festplatte ist fertig:\n" + j.Target + "\n\nJetzt auf eine Karte schreiben?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) WriteCard();
                return;
            }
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
            add("modell", Target.Models[Dev.Model]); add("prozessor", Target.Cpus[Dev.Cpu]); add("kickstart_version", Target.Kicks[Dev.Kick]);
            add("amigaos_installieren", rOs.Checked); add("adf_ordner", tAdf.Text); add("workbench", Desks[cDesk.SelectedIndex]); add("work_ordner", tExtra.Text); add("spiele_ordner", tGames.Text); add("demos_ordner", tDemos.Text); add("spiele_auf_karte", cPlay.Checked); add("spiele_datenbank", cDb.Checked); bool wr, wc; add("whdloadwrapper", adds["whdwrapper"].Checked || locked.Contains("whdwrapper") && before.TryGetValue("whdwrapper", out wr) && wr); add("cf_karte", adds["cfcard"].Checked || locked.Contains("cfcard") && before.TryGetValue("cfcard", out wc) && wc); add("quittaste", Extras.QuitValues[cQuit.SelectedIndex]); add("ibrowse_key", tIb.Text.Trim()); add("spielstaende", cSave.Checked); add("spielstaende_ordner", tSave.Text.Trim());
            add("groesse_mb", (long)nSize.Value); add("workbench_mb", (long)nSys.Value); add("eine_partition", cOne.Checked); add("ziel", tTarget.Text);
            add("directory_opus", cOpus.Checked); add("whdload", cWhd.Checked); add("lha", cLha.Checked); add("programme", string.Join(",", AddKeys())); add("workbench_monitor", Picasso.Screens[cScreen.SelectedIndex]);
            add("emu68_pistorm", Emu68.Boards[emu.Board]); add("emu68_kickstart", emu.RomPath); add("aga_storm_datei", emu.AgaPath); add("sd_ordner", emu.OwnPath); add("netzwerk", Netz.Stacks[cStack.SelectedIndex]); add("roadshow_ordner", tRoad.Text.Trim()); add("wlan_name", tSsid.Text.Trim()); add("wlan_passwort", Netz.Hide(tKey.Text)); var sh = Share; add("smb_adresse", sh.Host); add("smb_freigabe", sh.Share); add("smb_nutzer", sh.User); add("smb_passwort", Netz.Hide(tPass.Text));
            var p = emu.Pic; add("emu68_version", Emu68.Versions[emu.Version]); add("emu68_hdmi", Picture.Modes[p.Hdmi].Key); add("framethrower", p.On); add("framethrower_typ", p.C790 ? "c790" : "framethrower"); add("framethrower_beim_start", p.Boot);
            add("framethrower_weich", p.Smooth); add("framethrower_b", p.B); add("framethrower_c", p.C); add("framethrower_scanlines", p.Scan); add("framethrower_scanlines_interlace", p.ScanLace);
            add("kickstarts", tKick.Text); add("tools_ordner", tTools.Text);
            return l;
        }

        void Apply(IEnumerable<KeyValuePair<string, string>> values)
        {
            applying = true; var cf = true; var wrap = true;   // steht nichts da, ist der WHDLoadWrapper an, auch bei Profilen aus älteren Versionen
            tGames.Text = tDemos.Text = ""; cDb.Checked = cPlay.Checked = true;
            cModel.SelectedIndex = 0; cCpu.SelectedIndex = 1; cKick.SelectedIndex = 0;   // Profile bis Version 1.5 waren für den NanoMig
            var pic = new Picture(); emu.Version = 0; cScreen.SelectedIndex = Picasso.Standard;
            foreach (var z in values)
            {
                string k = z.Key.ToLowerInvariant(), v = z.Value; long n; long.TryParse(v, out n);
                var on = v.Equals("ja", StringComparison.OrdinalIgnoreCase) || v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
                switch (k) // zweiter Name: bis Version 1.3
                {
                    case "modell": n = Array.FindIndex(Target.Models, q => q.Equals(v, StringComparison.OrdinalIgnoreCase)); if (n >= 0) cModel.SelectedIndex = (int)n; break;
                    case "prozessor": n = Array.IndexOf(Target.Cpus, v); if (n >= 0) cCpu.SelectedIndex = (int)n; break;
                    case "kickstart_version": n = Array.IndexOf(Target.Kicks, v); if (n >= 0) cKick.SelectedIndex = (int)n; break;
                    case "emu68_pistorm": n = Array.IndexOf(Emu68.Boards, v.ToLowerInvariant()); if (n >= 0) emu.Board = (int)n; break;
                    case "workbench_monitor": n = Array.IndexOf(Picasso.Screens, v.ToLowerInvariant()); if (n >= 0) cScreen.SelectedIndex = (int)n; break;
                    case "aga_storm_ordner": case "aga_storm_datei": tAga.Text = v; break;
                    case "sd_ordner": emu.OwnPath = v; break;
                    case "netzwerk": n = Array.IndexOf(Netz.Stacks, v.ToLowerInvariant()); if (n >= 0) cStack.SelectedIndex = (int)n; break;
                    case "wlan_name": tSsid.Text = v; break;
                    case "wlan_passwort": tKey.Text = Netz.Show(v); break;
                    case "roadshow_ordner": tRoad.Text = v; break;
                    case "smb_adresse": tHost.Text = v; break;
                    case "smb_freigabe": tShare.Text = v; break;
                    case "smb_nutzer": tUser.Text = v; break;
                    case "smb_passwort": tPass.Text = Netz.Show(v); break;
                    case "emu68_kickstart": emu.RomPath = v; break;
                    case "emu68_version": n = Array.IndexOf(Emu68.Versions, v); if (n >= 0) emu.Version = (int)n; break;
                    case "emu68_hdmi": n = Array.FindIndex(Picture.Modes, q => q.Key == v.ToLowerInvariant()); if (n >= 0) pic.Hdmi = (int)n; break;
                    case "framethrower": pic.On = on; break;
                    case "framethrower_typ": pic.C790 = v.Equals("c790", StringComparison.OrdinalIgnoreCase); break;
                    case "framethrower_beim_start": pic.Boot = on; break;
                    case "framethrower_weich": pic.Smooth = on; break;
                    case "framethrower_b": if (n >= 0 && n <= 1000) pic.B = (int)n; break;
                    case "framethrower_c": if (n >= 0 && n <= 1000) pic.C = (int)n; break;
                    case "framethrower_scanlines": if (n >= 0 && n <= 4) pic.Scan = (int)n; break;
                    case "framethrower_scanlines_interlace": if (n >= 0 && n <= 4) pic.ScanLace = (int)n; break;
                    case "adf_ordner": case "adf": tAdf.Text = v; break;
                    case "work_ordner": case "eigene": tExtra.Text = v; break;
                    case "spiele_ordner": tGames.Text = v; break;
                    case "spiele_auf_karte": cPlay.Checked = on; break;
                    case "demos_ordner": tDemos.Text = v; break;
                    case "spielstaende": cSave.Checked = on; break;
                    case "spielstaende_ordner": tSave.Text = v; break;
                    case "whdloadwrapper": wrap = on; break;
                    case "cf_karte": cf = on; break;
                    case "ibrowse_key": tIb.Text = v; break;
                    case "quittaste": cQuit.SelectedIndex = Math.Max(0, Array.IndexOf(Extras.QuitValues, v)); break;
                    case "spiele_datenbank": cDb.Checked = on; break;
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
            adds["whdwrapper"].Checked = wrap && cWhd.Checked; adds["cfcard"].Checked = cf;   // auch bei Profilen aus älteren Versionen an
            foreach (var k in locked) before[k] = boxes[k].Checked;   // sonst kommen beim Entsperren die Haken von vorher zurück
            emu.Pic = pic; applying = false;
            Device();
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
        internal const string ProfileHead = "EasyAmigaHDF by FrankyByte: deine Profile\nJeder Abschnitt in eckigen Klammern ist ein Profil. Du kannst die Werte auch hier ändern.\nSchalter stehen auf ja oder nein. Danach im Tool auf \"Neu laden\" klicken und das Profil auswählen.";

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
            if (a.Length >= 6 && a[0] == "--build" || a.Length >= 4 && a[0] == "--paket" || a.Length == 3 && a[0] == "--karte-datei" || a.Length >= 4 && a[0] == "--emu68-datei") return Cli.Run(a);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (a.Length == 2 && a[0] == "--karte") return CardForm.Start(a[1], a[1]);
            if (a.Length == 3 && a[0] == "--karte") return CardForm.Start(a[1], a[2]);
            if (a.Length == 3 && a[0] == "--auswerfen") return Win.EjectAsAdmin(a[1], a[2]);
            if (a.Length == 2 && a[0] == "--emu68") return EmuForm.Start(a[1]);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
