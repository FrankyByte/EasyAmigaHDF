using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>SD-Karte, mit der ein PiStorm nur Turbokarte ist: Emu68 und Kickstart auf FAT32, keine Amiga-Partition. Der Amiga startet dann von seiner eigenen Platte.</summary>
    public static class Emu68
    {
        public static readonly string[] Boards = { "a500", "a600", "a1200", "a1200pi5" };   // Namen in Profile.ini
        public static readonly string[] BoardNames = { L.T("PiStorm im Amiga 500, 1000 oder 2000"), L.T("PiStorm600 im Amiga 600"), L.T("PiStorm32-lite im Amiga 1200"), L.T("PiStorm32-lite mit Raspberry Pi 5 im Amiga 1200") };
        public static readonly string[] Versions = { "26.0", "1.0.7" }, VersionNames = { L.T("Emu68 26.0 (neu)"), L.T("Emu68 1.0.7 (alt)") };

        // Feste Versionen, denn die Archive wechseln ihre Namen: "Emu68-pistorm.zip" ist bei 1.0.7 für den kleinen PiStorm, bei 26.0 für den PiStorm32-lite.
        const string Old = "https://github.com/michalsc/Emu68/releases/download/v1.0.7/", New = "https://github.com/michalsc/Emu68/releases/download/v26.0/";
        public static readonly Package Classic = new Package { Key = "Emu68_PiStorm", Name = L.T("Emu68 1.0.7 für PiStorm"), Files = new[] { "Emu68-1.0.7-pistorm.zip" }, DefaultUrl = Old + "Emu68-pistorm.zip", Zip = true, Ok = Complete };
        public static readonly Package Lite = new Package { Key = "Emu68_PiStorm32lite", Name = L.T("Emu68 1.0.7 für PiStorm32-lite"), Files = new[] { "Emu68-1.0.7-pistorm32lite.zip" }, DefaultUrl = Old + "Emu68-pistorm32lite.zip", Zip = true, Ok = Complete };
        public static readonly Package Classic26 = new Package { Key = "Emu68_26_PiStorm", Name = L.T("Emu68 26.0 für PiStorm"), Files = new[] { "Emu68-26.0-pistorm-classic.zip", "Emu68-pistorm-classic.zip" }, DefaultUrl = New + "Emu68-pistorm-classic.zip", Zip = true, Ok = Complete26 };
        public static readonly Package Lite26 = new Package { Key = "Emu68_26_PiStorm32lite", Name = L.T("Emu68 26.0 für PiStorm32-lite"), Files = new[] { "Emu68-26.0-pistorm32lite.zip" }, DefaultUrl = New + "Emu68-pistorm.zip", Zip = true, Ok = Complete26 };
        public static readonly Package Pi5 = new Package { Key = "Emu68_26_Pi5", Name = L.T("Emu68 26.0 für PiStorm32-lite mit Pi 5"), Files = new[] { "Emu68-26.0-pistorm5.zip", "Emu68-pistorm5.zip" }, DefaultUrl = New + "Emu68-pistorm5.zip", Zip = true, Ok = Complete26 };
        public static Package For(int board, int version) { return board == 3 ? Pi5 : version == 0 ? (board == 2 ? Lite26 : Classic26) : board == 2 ? Lite : Classic; }

        static string Config(Node z) { var c = z.Find("config.txt"); return c == null ? "" : Encoding.UTF8.GetString(c.Data); }

        static bool Complete(Node z)
        {
            var k = Regex.Match(Config(z), @"^\s*kernel\s*=\s*(\S+)", RegexOptions.Multiline); if (!k.Success || z.Find(k.Groups[1].Value) == null) return false;
            return z.Find("bcm2712-rpi-5-b.dtb") != null || z.Find("bootcode.bin") != null && z.Find("start.elf") != null;   // der Pi 5 hat seinen Starter im EEPROM
        }
        static bool Complete26(Node z) { return Complete(z) && z.Find("overlays/unicam.dtbo") != null && z.Find("overlays/sdhc.dtbo") != null && z.Find("overlays/emmc.dtbo") != null; }

        /// <summary>Alle Dateien für die Karte.</summary>
        public static Node Files(Node zip, byte[] rom, int board, Picture pic, AgaStorm.Pack aga = null, bool show = false, string folder = null)
        {
            var r = Node.Dir(""); r.Merge(zip); if (aga != null) AgaStorm.Add(r, aga);
            if (!string.IsNullOrEmpty(folder)) show = true;
            if (show || aga != null)
            {
                var own = r.MakeDir(Own); r.Put(new Node { Name = Own + ".info", Data = HdfBuilder.Resource("FrankyByte.info") }); AddonContext.FreePosition(r.Find(Own + ".info"));
                if (!string.IsNullOrEmpty(folder)) { long skipped = 0; FromPc(new DirectoryInfo(folder), own, 0, ref skipped); }
            }
            r.Children["kick.rom"] = new Node { Name = "kick.rom", Data = rom };
            // Nur eine initramfs-Zeile, die auf unser Kickstart zeigt. Die Auflösung kommt aus dem Tool.
            var t = Regex.Replace(Config(zip).Replace("\r", ""), @"^[ \t]*(initramfs|hdmi_group|hdmi_mode|hdmi_cvt)\b.*\n?", "", RegexOptions.Multiline).TrimEnd('\n');
            var modern = zip.Find("overlays/unicam.dtbo") != null; var l = new List<string> { "", "# EasyAmigaHDF", "[all]", "initramfs kick.rom" };
            var m = Picture.Modes[pic.Hdmi];
            if (m.W > 0 && board == 3) l.Add("dtoverlay=vc5-hdmi,width=" + m.W + ",height=" + m.H + ",refresh=" + m.Hz);
            else if (m.W > 0) { l.Add("hdmi_group=" + m.Group); l.Add("hdmi_mode=" + m.Mode); }
            // Die SD-Karte vor dem Amiga verstecken oder zum Schreiben freigeben: sdhc für Pi 3 und Zero 2, emmc für Pi 4 und 5
            if (modern) { if (aga == null && !show) { l.Add("dtoverlay=sdhc,disable"); l.Add("dtoverlay=emmc,disable"); } if (pic.On) l.Add(pic.Overlay()); if (aga != null) l.AddRange(AgaStorm.Block); else if (show) l.AddRange(board == 3 ? new[] { "dtoverlay=emmc,unit0=rw" } : new[] { "[pi3]", "dtoverlay=sdhc,unit0=rw", "[pi02]", "dtoverlay=sdhc,unit0=rw", "[pi4]", "dtoverlay=emmc,unit0=rw", "[all]" }); }
            else r.Children["cmdline.txt"] = new Node { Name = "cmdline.txt", Data = Encoding.ASCII.GetBytes((show ? "sd.unit0=rw emmc.unit0=rw" : "sd.unit0=off emmc.unit0=off") + (pic.On ? " " + pic.CmdLine() : "") + "\n") };
            r.Children["config.txt"] = new Node { Name = "config.txt", Data = Encoding.UTF8.GetBytes(t + "\n" + string.Join("\n", l) + "\n") };
            return r;
        }

        public const string Own = "FrankyByte";   // Schublade für eigene Dateien auf der SD-Karte
        public static readonly string HowTo = L.T("Am Amiga erscheint die SD-Karte beim Start als EMU68 auf der Workbench, darin liegt die Schublade FrankyByte.\r\nWenn nicht: Storage/DOSDrivers öffnen und SDPI3 (Pi 3, Zero 2 W) oder SDPI4 (Pi 4, CM4) doppelt anklicken.");

        /// <summary>Ordner vom PC, die Dateien selbst liest erst der Schreiber. skipped: zu groß für FAT32 oder nicht lesbar.</summary>
        public static void FromPc(DirectoryInfo d, Node to, int depth, ref long skipped)
        {
            foreach (var e in d.GetFileSystemInfos())
            {
                if ((e.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue;
                if (depth > 30 || e.Name.Length > 100) { skipped++; continue; }
                var n = new Node { Name = e.Name, Date = e.LastWriteTime }; var sub = e as DirectoryInfo;
                if (sub != null)
                {
                    n.IsDir = true;
                    try { FromPc(sub, n, depth + 1, ref skipped); } catch (UnauthorizedAccessException) { skipped++; continue; }
                }
                else { n.HostPath = e.FullName; n.HostLength = ((FileInfo)e).Length; if (n.HostLength > 4294967294) { skipped++; continue; } }
                to.Children[e.Name] = n;
            }
        }

        public class Rom { public byte[] Data; public string Text; public bool Good, Ide; }

        public static Rom ReadRom(string path)
        {
            byte[] b, key = null;
            try
            {
                if (!File.Exists(path)) return new Rom { Text = L.T("Die Datei gibt es nicht.") };
                if (new FileInfo(path).Length > 2200000) return new Rom { Text = L.T("Das ist kein Kickstart, die Datei ist zu groß.") };
                b = File.ReadAllBytes(path); var k = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "rom.key"); if (File.Exists(k)) key = File.ReadAllBytes(k);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return new Rom { Text = L.T("Die Datei lässt sich nicht lesen: ") + e.Message }; }
            b = KickRom.Normalize(b, key);
            if (b == null) return new Rom { Text = L.T("Das Kickstart ist verschlüsselt (Amiga Forever). Leg die Datei rom.key in denselben Ordner.") };
            if (b.Length != 262144 && b.Length != 524288 && b.Length != 1048576 && b.Length != 2097152) return new Rom { Text = L.T("Das ist kein Kickstart. Es müssen genau 256 KB, 512 KB, 1 MB oder 2 MB sein.") };
            if (b[0] == 0x14 && b[1] == 0x11 || b[0] == 0x16 && b[1] == 0x11) for (int i = 0; i < b.Length; i += 2) { var t = b[i]; b[i] = b[i + 1]; b[i + 1] = t; } // für EPROM gedreht
            // Bei 1 und 2 MB liegt das eigentliche Kickstart am Ende
            var o = b.Length <= 524288 ? 0 : b.Length - 524288;
            if (b[o] != 0x11) return new Rom { Text = L.T("Das ist kein Kickstart, der Anfang der Datei passt nicht.") };
            int v = b[o + 12] << 8 | b[o + 13], r = b[o + 14] << 8 | b[o + 15];
            var name = v >= 47 ? (r >= 115 ? "3.2.3" : r >= 111 ? "3.2.2" : r >= 102 ? "3.2.1" : "3.2") : v == 46 ? "3.1.4" : v == 45 ? "3.X" : v == 40 ? "3.1" : v == 39 ? "3.0" : v == 37 ? "2.0" : v == 34 ? "1.3" : v == 33 ? "1.2" : "";
            return new Rom { Data = b, Good = true, Ide = Encoding.ASCII.GetString(b).Contains("scsi.device"), Text = "Kickstart " + (name == "" ? "" : name + L.T(", Version ")) + v + "." + r };
        }
    }

    /// <summary>Bild am HDMI-Anschluss vom Raspberry Pi: Auflösung und Framethrower.</summary>
    public class Picture
    {
        public class HdmiMode { public int W, H, Hz, Group, Mode; public string Key { get { return W == 0 ? "auto" : W + "x" + H + "-" + Hz; } } public string Name { get { return W == 0 ? L.T("Automatisch") : W + " x " + H + ", " + Hz + " Hz"; } } }
        static HdmiMode M(int w, int h, int hz, int group, int mode) { return new HdmiMode { W = w, H = h, Hz = hz, Group = group, Mode = mode }; }
        public static readonly HdmiMode[] Modes = { M(0, 0, 0, 0, 0), M(1920, 1080, 50, 1, 31), M(1280, 720, 50, 1, 19), M(1920, 1080, 60, 2, 82), M(1280, 720, 60, 2, 85), M(1920, 1200, 60, 2, 68), M(1600, 900, 60, 2, 83), M(1366, 768, 60, 2, 86), M(1280, 1024, 60, 2, 35), M(1024, 768, 60, 2, 16), M(800, 600, 60, 2, 9) };
        public static readonly string[] Lines = { L.T("aus"), L.T("schwach"), L.T("mittel"), L.T("stark"), L.T("ganz stark") };   // Emu68 zählt andersherum: 4 ist aus, 0 am stärksten

        public int Hdmi, B = 200, C = 400, Scan, ScanLace; public bool On, C790, Boot = true, Smooth = true;
        public Picture Copy() { return (Picture)MemberwiseClone(); }

        public string Overlay()
        {
            var l = new List<string> { "dtoverlay=unicam" }; if (Boot) l.Add("boot");
            if (Smooth) { l.Add("smooth"); l.Add("b=" + B); l.Add("c=" + C); } else l.Add("int");
            if (C790) l.Add("type=c790"); else { l.Add("sc=" + (4 - Scan)); l.Add("scl=" + (4 - ScanLace)); }
            return string.Join(",", l);
        }
        public string CmdLine() { return (Boot ? "unicam.boot " : "") + (Smooth ? "unicam.smooth unicam.b=" + B + " unicam.c=" + C : "unicam.integer"); }
        public string Describe(bool old)
        {
            return (C790 && !old ? "C790" : "Framethrower") + (Boot ? L.T(", ab dem Einschalten") : L.T(", startet nicht von selbst")) + ", " + (Smooth ? L.T("weich skaliert (B ") + B + ", C " + C + ")" : L.T("nur ganze Stufen"))
                + (old || C790 ? "" : ", Scanlines " + Lines[Scan] + (ScanLace == Scan ? "" : L.T(", bei Interlace ") + Lines[ScanLace]));
        }
    }

    /// <summary>Einstellungen zum Framethrower.</summary>
    public class PictureForm : Form
    {
        public PictureForm(Picture p, bool old, Font font)
        {
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Font = font; Text = L.T("Framethrower einstellen"); BackColor = Color.FromArgb(217, 217, 217);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(430, 372);
            var type = Combo(L.T("Gerät:"), 16, "Framethrower", L.T("C790 (HDMI auf CSI)")); type.SelectedIndex = p.C790 && !old ? 1 : 0; type.Enabled = !old;
            var boot = new CheckBox { Text = L.T("Beim Einschalten starten"), Checked = p.Boot, Bounds = new Rectangle(150, 48, 264, 22) }; Controls.Add(boot);
            var scale = Combo(L.T("Skalierung:"), 80, L.T("weich"), L.T("nur ganze Stufen (x1, x2, x3)")); scale.SelectedIndex = p.Smooth ? 0 : 1;
            var b = Num(L.T("B-Wert:"), 112, p.B); var c = Num(L.T("C-Wert:"), 144, p.C);
            var scan = Combo("Scanlines:", 176, Picture.Lines); scan.SelectedIndex = p.Scan; var lace = Combo(L.T("bei Interlace:"), 208, Picture.Lines); lace.SelectedIndex = p.ScanLace;
            Controls.Add(new Label { ForeColor = Color.FromArgb(105, 105, 105), Bounds = new Rectangle(16, 244, 398, 68), Text = L.T("B und C bestimmen, wie weich das Bild wird. Normal sind 200 und 400.") + (old ? L.T("\nC790 und Scanlines gehen erst mit Emu68 26.0.") : L.T("\nScanlines gehen nur mit dem Framethrower, nicht mit dem C790.")) });
            Action look = () => { b.Enabled = c.Enabled = scale.SelectedIndex == 0; scan.Enabled = lace.Enabled = !old && type.SelectedIndex == 0; }; look();
            type.SelectedIndexChanged += (s, e) => look(); scale.SelectedIndexChanged += (s, e) => look();
            var reset = Button(L.T("Zurücksetzen"), 16); var ok = Button("OK", 222); var no = Button(L.T("Abbrechen"), 322); no.DialogResult = DialogResult.Cancel; CancelButton = no; AcceptButton = ok;
            reset.Click += (s, e) => { if (!old) type.SelectedIndex = 0; boot.Checked = true; scale.SelectedIndex = 0; b.Value = 200; c.Value = 400; if (!old) scan.SelectedIndex = lace.SelectedIndex = 0; };
            ok.Click += (s, e) =>
            {
                if (!old) { p.C790 = type.SelectedIndex == 1; p.Scan = scan.SelectedIndex; p.ScanLace = lace.SelectedIndex; }
                p.Boot = boot.Checked; p.Smooth = scale.SelectedIndex == 0; p.B = (int)b.Value; p.C = (int)c.Value; DialogResult = DialogResult.OK;
            };
        }
        void Lab(string t, int y) { Controls.Add(new Label { Text = t, Bounds = new Rectangle(16, y + 3, 130, 20) }); }
        ComboBox Combo(string t, int y, params string[] items) { Lab(t, y); var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(150, y, 264, 23) }; c.Items.AddRange(items); Controls.Add(c); return c; }
        NumericUpDown Num(string t, int y, int v) { Lab(t, y); var n = new NumericUpDown { Maximum = 1000, Value = v, Increment = 10, Bounds = new Rectangle(150, y, 80, 23) }; Controls.Add(n); return n; }
        Button Button(string t, int x) { var b = new Button { Text = t, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(240, 240, 240), Bounds = new Rectangle(x, 326, 92, 30) }; Controls.Add(b); return b; }
    }

    /// <summary>Der zweite Tab.</summary>
    public class EmuPage : TabPage
    {
        static readonly Color Dim = Color.FromArgb(105, 105, 105), Red = Color.FromArgb(163, 32, 26), Green = Color.FromArgb(24, 130, 60), Grey = Color.FromArgb(217, 217, 217);
        readonly ComboBox cBoard = new ComboBox(), cVer = new ComboBox(), cHdmi = new ComboBox(); readonly CheckBox xFt = new CheckBox(); readonly Button bFt = new Button(); readonly TextBox tOwn = new TextBox(); readonly Button bOwn = new Button(), bOwnX = new Button(); readonly Label lOwn = new Label(); readonly Label lPic = new Label(), lAga = new Label(); Picture pic = new Picture(); string told = ""; readonly TextBox tRom = new TextBox(), log = new TextBox(); readonly ListBox list = new ListBox();
        readonly Button bRom = new Button(), bScan = new Button(), bEject = new Button(), bGo = new Button(); readonly ProgressBar bar = new ProgressBar(); readonly Label lBoard = new Label(), lRom = new Label(), lCard = new Label();
        List<CardInfo> cards = new List<CardInfo>(); bool busy, scanning; Emu68.Rom rom;
        public Func<List<string>> Places = () => Package.Places(null);

        public int Board { get { return Math.Max(0, cBoard.SelectedIndex); } set { cBoard.SelectedIndex = value; } }
        bool AgaOk { get { return Board < 2 && Version == 0; } }
        public string OwnPath { get { return tOwn.Text.Trim(); } set { tOwn.Text = value; } }
        public event Action Picked;   // Ordner gewählt, der erste Tab prüft dann den Treiber
        int countNo;
        async Task Count()
        {
            var no = ++countNo; var d = OwnPath;
            if (d == "") { lOwn.ForeColor = Dim; lOwn.Text = L.T("Der Inhalt kommt auf der Karte in den Ordner FrankyByte, mit Icon für die Workbench. Kann leer bleiben."); Check(); return; }
            lOwn.ForeColor = Dim; lOwn.Text = L.T("Zähle die Dateien ..."); await Task.Delay(300); if (no != countNo) return;
            var t = await Task.Run(() =>
            {
                if (!Directory.Exists(d)) return null;
                var n = Node.Dir(""); long skipped = 0; try { Emu68.FromPc(new DirectoryInfo(d), n, 0, ref skipped); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
                int files = 0; long size = 0; Action<Node> walk = null; walk = q => { foreach (var k in q.Children.Values) if (k.IsDir) walk(k); else { files++; size += k.Length; } }; walk(n);
                return files + (files == 1 ? L.T(" Datei, ") : L.T(" Dateien, ")) + Package.SizeText(size) + (skipped > 0 ? ", " + skipped + L.T(" übersprungen (zu groß oder gesperrt)") : "") + L.T(". Am Amiga: EMU68 öffnen, dann FrankyByte. Fehlt EMU68: Storage/DOSDrivers, SDPI3 oder SDPI4.");
            });
            if (no != countNo || IsDisposed) return;
            lOwn.ForeColor = t == null ? Red : Dim; lOwn.Text = t ?? L.T("Den Ordner gibt es nicht oder er lässt sich nicht lesen."); Check();
        }
        // Haken und Datei stehen im Tab Config
        bool agaOn, fatOn; string agaPath = "";
        public bool Fat { get { return fatOn; } set { if (fatOn != value) { fatOn = value; Check(); } } }
        public bool Aga { get { return agaOn; } set { if (agaOn != value) { agaOn = value; Check(); } } }
        public string AgaPath { get { return agaPath; } set { value = value.Trim(); if (agaPath != value) { agaPath = value; Check(); } } }
        string agaKey, agaFound;
        public string FindAga() { return AgaStorm.Locate(AgaPath, Places()); }
        /// <summary>Beim Pi 5 gibt es nur 26.0.</summary>
        public int Version { get { return Board == 3 ? 0 : Math.Max(0, cVer.SelectedIndex); } set { cVer.SelectedIndex = value; } }
        public Picture Pic { get { return pic; } set { pic = value; cHdmi.SelectedIndex = pic.Hdmi; xFt.Checked = pic.On; Check(); } }
        public string RomPath { get { return tRom.Text.Trim(); } set { tRom.Text = value; } }

        public EmuPage(Font font, ToolTip tip)
        {
            Text = L.T("EMU68 Turbokarte"); BackColor = Grey; Font = font;
            var g1 = Box(L.T("1  Welcher PiStorm?"), 8, 4, 600, 92);
            cBoard.DropDownStyle = cVer.DropDownStyle = cHdmi.DropDownStyle = ComboBoxStyle.DropDownList; cBoard.Items.AddRange(Emu68.BoardNames); cBoard.SelectedIndex = 0; Place(g1, cBoard, 14, 25, 330, 23);
            cVer.Items.AddRange(Emu68.VersionNames); cVer.SelectedIndex = 0; Place(g1, cVer, 354, 25, 232, 23);
            Place(g1, lBoard, 14, 54, 574, 34); lBoard.ForeColor = Dim;
            var g2 = Box("2  Kickstart-ROM", 8, 100, 600, 92);
            Place(g2, tRom, 14, 25, 470, 23); Btn(g2, bRom, L.T("Datei ..."), 492, 23, 94, 27); Place(g2, lRom, 14, 54, 574, 34);
            var g3 = Box(L.T("3  Bild am HDMI-Anschluss vom Raspberry Pi"), 8, 196, 600, 92);
            Place(g3, new Label { Text = L.T("Auflösung:") }, 14, 28, 72, 20); cHdmi.Items.AddRange(Picture.Modes.Select(m => m.Name).ToArray()); cHdmi.SelectedIndex = 0; Place(g3, cHdmi, 88, 25, 170, 23);
            xFt.Text = L.T("Framethrower einschalten"); Place(g3, xFt, 290, 26, 190, 22); Btn(g3, bFt, L.T("Einstellen ..."), 492, 23, 94, 27); Place(g3, lPic, 14, 54, 574, 34);
            var g4 = Box(L.T("4  Welche SD-Karte?"), 8, 292, 600, 264);
            Place(g4, list, 14, 25, 470, 164); list.IntegralHeight = false; list.HorizontalScrollbar = true; Btn(g4, bScan, L.T("Neu suchen"), 492, 25, 94, 27); Btn(g4, bEject, L.T("Sicher\nauswerfen"), 492, 58, 94, 42); bEject.Click += async (s, e) => await Eject();
            Place(g4, lCard, 14, 195, 574, 36);
            var w = new Label { Text = L.T("Achtung: Auf der gewählten Karte wird alles gelöscht.") }; Place(g4, w, 14, 237, 574, 20); w.ForeColor = Red; w.Font = new Font(font, FontStyle.Bold);
            Btn(this, bGo, L.T("SD-Karte erstellen"), 8, 566, 220, 46); bGo.Font = new Font("Segoe UI", 12f, FontStyle.Bold);

            bar.SetBounds(240, 578, 368, 22); Controls.Add(bar);

            var g5 = Box(L.T("PiStorm nur als Turbokarte"), 620, 4, 500, 176);
            Place(g5, new Label { Text = L.T("Die SD-Karte bekommt nur Emu68 und dein Kickstart, keine Amiga-Festplatte. Der Amiga startet dann von der CF-Karte oder Festplatte an seinem eigenen IDE-Port.\n\nDie SD-Karte kommt in den Raspberry Pi. Die CF-Karte dafür machst du im ersten Tab: Modell wählen, bei Prozessor \"PiStorm mit Emu68\" und bei Kickstart dieselbe Version wie hier.\n\nEmu68 für den PiStorm32-lite läuft nicht auf dem kleinen PiStorm und umgekehrt, also oben den richtigen wählen. Beim Raspberry Pi zählt nur, ob es ein Pi 5 ist, für alle anderen liegen die Dateien auf der Karte.\n\nEine Amiga-Festplatte auf der SD-Karte macht der Emu68 Imager.") }, 14, 24, 474, 146);
            lAga.Font = font; lAga.SetBounds(12, 618, 596, 34); Controls.Add(lAga);
            var g6 = Box(L.T("Deine Dateien auf der SD-Karte"), 620, 188, 500, 104);
            Place(g6, new Label { Text = L.T("Ordner:") }, 14, 28, 54, 20); Place(g6, tOwn, 70, 25, 280, 23); Btn(g6, bOwnX, "x", 356, 23, 28, 27); Btn(g6, bOwn, L.T("Ordner ..."), 392, 23, 94, 27); Place(g6, lOwn, 14, 56, 474, 44);
            tip.SetToolTip(tOwn, L.T("Der Inhalt kommt auf der SD-Karte in den Ordner FrankyByte. So holst du dir Dateien vom PC auf den Amiga. Kann leer bleiben."));
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.BackColor = Color.FromArgb(17, 17, 17); log.ForeColor = Color.FromArgb(220, 220, 220); log.BorderStyle = BorderStyle.FixedSingle;
            log.SetBounds(620, 300, 500, 350); Controls.Add(log); log.Font = new Font("Consolas", 9f);

            tip.SetToolTip(bScan, L.T("Liest die eingesteckten Karten neu ein.")); tip.SetToolTip(bGo, L.T("Lädt Emu68 aus dem Netz und schreibt die Karte. Windows fragt dafür nach Administratorrechten."));
            tip.SetToolTip(cHdmi, L.T("Für PAL sind 50 Hz am besten, sonst ruckelt oder reißt das Bild vom Framethrower. Der Monitor muss 50 Hz können.")); tip.SetToolTip(xFt, L.T("Bringt das normale Amiga-Bild über den Raspberry Pi auf HDMI. Dafür muss ein Framethrower oder C790 eingebaut sein."));
            cHdmi.SelectedIndexChanged += (s, e) => { pic.Hdmi = cHdmi.SelectedIndex; Check(); }; xFt.CheckedChanged += (s, e) => { pic.On = xFt.Checked; Check(); };
            bFt.Click += (s, e) => { var p = pic.Copy(); using (var f = new PictureForm(p, Version == 1, Font)) if (f.ShowDialog(FindForm()) == DialogResult.OK) Pic = p; };
            cVer.SelectedIndexChanged += (s, e) => Check(); cBoard.SelectedIndexChanged += (s, e) => Check(); tRom.TextChanged += (s, e) => { rom = null; Check(); };
            bRom.Click += (s, e) =>
            {
                using (var d = new OpenFileDialog { Title = L.T("Kickstart-ROM wählen"), Filter = L.T("Kickstart (*.rom;*.bin;*.a500;*.a600;*.a1200)|*.rom;*.bin;*.a500;*.a600;*.a1200|Alle Dateien (*.*)|*.*") })
                {
                    try { var p = Path.GetDirectoryName(RomPath); if (Directory.Exists(p)) d.InitialDirectory = p; } catch (ArgumentException) { }
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) tRom.Text = d.FileName;
                }
            };
            tOwn.TextChanged += async (s, e) => await Count(); bOwnX.Click += (s, e) => tOwn.Text = "";
            bOwn.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { Description = L.T("Ordner, dessen Inhalt auf der SD-Karte in FrankyByte landen soll"), ShowNewFolderButton = false })
                {
                    if (Directory.Exists(OwnPath)) d.SelectedPath = OwnPath;
                    if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                    tOwn.Text = d.SelectedPath; if (Picked != null) Picked();
                }
            };
            bScan.Click += async (s, e) => { told = ""; await Scan(); }; list.SelectedIndexChanged += (s, e) => Check(); bGo.Click += async (s, e) => await Go();
            var _ = Count();
        }

        GroupBox Box(string t, int x, int y, int w, int h) { var g = new GroupBox { Text = t, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }; g.SetBounds(x, y, w, h); Controls.Add(g); return g; }
        void Place(Control p, Control c, int x, int y, int w, int h) { c.Font = Font; c.SetBounds(x, y, w, h); p.Controls.Add(c); }
        void Btn(Control p, Button b, string t, int x, int y, int w, int h) { b.Text = t; b.BackColor = Color.FromArgb(240, 240, 240); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); Place(p, b, x, y, w, h); }
        void Say(string s) { if (InvokeRequired) { BeginInvoke(new Action<string>(Say), s); return; } log.AppendText(s + Environment.NewLine); }
        void Warn(string s) { MessageBox.Show(FindForm(), s, FindForm().Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

        public async Task Scan()
        {
            if (busy || scanning) return;
            scanning = true; agaKey = null; Check();
            var f = await Win.Search(null); scanning = false; if (IsDisposed) return;
            var old = list.SelectedIndex < 0 || list.SelectedIndex >= cards.Count ? null : cards[list.SelectedIndex];
            cards = f.Cards; list.Items.Clear(); foreach (var c in cards) list.Items.Add(c.ToString());
            if (old != null) list.SelectedIndex = cards.FindIndex(c => c.SameAs(old));
            var h = string.Join(Environment.NewLine, f.Hidden); if (h != told && h != "") Say(h); told = h;   // beim Wechseln der Tabs nicht jedes Mal
            Check();
        }

        void Check()
        {
            lBoard.Text = (Board == 0 ? L.T("Der Amiga 500 hat keinen IDE-Port, die Festplatte muss an einer Erweiterung hängen.\n") : L.T("Der Amiga startet von seinem internen IDE-Port.\n"))
                + (Board == 3 ? L.T("Die Karte passt nur für Raspberry Pi 5 und CM5, dafür gibt es nur Emu68 26.0.") : Board == 1 && Version == 0 ? L.T("Achtung: Am A600 mit Zero 2 W gab es mit 26.0 Fehler beim Laden von Libraries. Mit 1.0.7 lief es.") : L.T("Die Karte passt für Raspberry Pi Zero 2 W, 3 und 4."));
            lBoard.ForeColor = Board == 1 && Version == 0 ? Red : Dim;
            cVer.Enabled = !busy && Board != 3; bFt.Enabled = !busy && pic.On; cHdmi.Enabled = xFt.Enabled = !busy;
            var slow = pic.On && pic.Hdmi > 0 && Picture.Modes[pic.Hdmi].Hz != 50;
            lPic.ForeColor = slow ? Red : Dim; lPic.Text = !pic.On ? L.T("Ohne Framethrower bleibt das normale Amiga-Bild am Amiga-Anschluss.") : pic.Describe(Version == 1) + (slow ? L.T(".\nMit einem PAL-Amiga lieber 50 Hz nehmen, sonst reißt das Bild.") : ".");
            if (RomPath == "") { lRom.ForeColor = Dim; lRom.Text = L.T("Dein Kickstart als Datei. Am besten 3.2.3 (47.115) für dein Modell."); }
            else
            {
                if (rom == null) rom = Emu68.ReadRom(RomPath);
                var no = rom.Good && !rom.Ide && Board > 0;
                lRom.ForeColor = !rom.Good || no ? Red : Green;
                lRom.Text = rom.Text + (!rom.Good ? "" : no ? L.T(". Darin ist kein IDE-Treiber, der Amiga findet damit seine Festplatte nicht.") : rom.Ide ? L.T(", mit IDE-Treiber.") : ".");
            }
            var aga = AgaOk && Aga;
            if (aga && agaKey != AgaPath) { agaKey = AgaPath; agaFound = FindAga(); }   // nicht bei jedem Klick neu suchen, der Ordner kann im Netz liegen
            var there = !aga || agaFound != null; lAga.ForeColor = !Aga || aga && there ? Dim : Red;
            var own = OwnPath != ""; tOwn.Enabled = bOwn.Enabled = bOwnX.Enabled = !busy;
            lAga.Text = !Aga ? (Fat ? L.T("Der Amiga darf auf diese SD-Karte zugreifen, weil der Zugriff im Tab Config angehakt ist.") : own ? L.T("Achtung: Im Tab Config fehlt der Haken bei \"Zugriff auf die SD-Karte (FAT32)\". Ohne den Treiber sieht der Amiga die Karte nicht.") : "") : Board >= 2 ? L.T("AGA-STORM ist im Tab Config angehakt, geht aber nicht mit dem PiStorm32-lite. Es kommt nicht mit.") : Version != 0 ? L.T("AGA-STORM ist im Tab Config angehakt, geht hier aber nur mit Emu68 26.0. Es kommt nicht mit.")
                : !there ? L.T("AGA-STORM ist im Tab Config angehakt, dort fehlt aber noch die Datei.") : L.T("AGA-STORM kommt mit auf die Karte, weil es im Tab Config angehakt ist. Der Amiga darf damit auf die SD-Karte schreiben.");
            var c = list.SelectedIndex < 0 || list.SelectedIndex >= cards.Count ? null : cards[list.SelectedIndex];
            lCard.ForeColor = c != null && c.Fixed ? Red : Dim; bScan.Enabled = list.Enabled = !busy && !scanning;
            lCard.Text = scanning ? L.T("Suche Karten ...") : cards.Count == 0 ? L.T("Keine Karte gefunden. SD-Karte einstecken und auf \"Neu suchen\" klicken.") : c == null ? L.T("Karte in der Liste anklicken. USB-Sticks stehen auch darin.") : c.Fixed ? L.T("Meldet sich als feste USB-Platte. Bitte genau prüfen, ob das deine SD-Karte ist.") : L.T("Die Karte wird mit FAT32 formatiert.");
            bEject.Enabled = !busy && !scanning && c != null;
            bGo.Enabled = !busy && !scanning && c != null && rom != null && rom.Good && there;
        }

        /// <summary>Zeigt an, was der Prozess mit Administratorrechten seit dem letzten Mal gemeldet hat.</summary>
        int Follow(string job, int seen)
        {
            var l = CardJob.Status(job);
            for (; seen < l.Count; seen++) { int p; if (l[seen].StartsWith("%") && int.TryParse(l[seen].Substring(1), out p)) bar.Value = Math.Max(0, Math.Min(100, p)); else Say(l[seen]); }
            return seen;
        }

        async Task Eject()
        {
            var c = cards[list.SelectedIndex]; busy = true; Check(); Say(L.T("Werfe die Karte aus ...")); string text = null;
            try
            {
                try { text = await Task.Run(() => Win.Eject(c)) ? Win.Out : Win.Flushed; }
                catch (UnauthorizedAccessException)
                {
                    Say(L.T("Windows fragt dafür nach Administratorrechten."));
                    var code = await Win.RunAsAdmin("--auswerfen " + c.Number + " " + c.Size);
                    text = code == 0 ? Win.Out : code == 2 ? Win.Flushed : code == null ? L.T("Ohne Administratorrechte geht das Auswerfen hier nicht.") : L.T("Die Karte ist nicht ausgeworfen.");
                }
            }
            catch (UserException e) { text = e.Message; Warn(e.Message); }
            Say(text); busy = false; await Scan();
        }

        async Task Go()
        {
            var c = cards[list.SelectedIndex]; var b = Board; var ver = Version; var p = pic.Copy(); var fat = Fat; var folder = OwnPath; if (folder != "" && !Directory.Exists(folder)) { Warn(L.T("Den Ordner für FrankyByte gibt es nicht:\n") + folder); return; } var agaFile = AgaOk && Aga ? AgaStorm.Locate(AgaPath, Places()) : null; rom = Emu68.ReadRom(RomPath);
            if (!rom.Good) { Check(); return; }
            if (b > 0 && !rom.Ide && MessageBox.Show(FindForm(), L.T("In diesem Kickstart ist kein IDE-Treiber. Der Amiga findet damit seine interne Festplatte nicht.\n\nTrotzdem weitermachen?"), FindForm().Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            if (MessageBox.Show(FindForm(), c.Question(), FindForm().Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            busy = true; bar.Value = 0; Say(""); Check(); cBoard.Enabled = tRom.Enabled = bRom.Enabled = false; string job = null;
            try
            {
                Downloads.Load();
                var zip = await Emu68.For(b, ver).Open(Places(), Say);
                AgaStorm.Pack aga = null;
                if (agaFile != null) { Say(L.T("Entpacke ") + Path.GetFileName(agaFile) + L.T(", das dauert ein paar Sekunden.")); aga = await Task.Run(() => AgaStorm.Read(agaFile)); Say("AGA-STORM " + aga.Version + L.T(" kommt mit auf die Karte.")); }
                Say(rom.Text + L.T(" kommt als kick.rom auf die Karte.")); Say("HDMI: " + Picture.Modes[p.Hdmi].Name + ". Framethrower: " + (p.On ? p.Describe(ver == 1) : L.T("aus")) + ".");
                if (folder != "") Say(L.T("Aus ") + folder + L.T(" kommt alles nach FrankyByte."));
                job = await Task.Run(() => CardJob.Save(c, Emu68.Files(zip, rom.Data, b, p, aga, fat, folder), "EMU68", Say));
                Say(L.T("Windows fragt jetzt nach Administratorrechten."));
                var run = Win.RunAsAdmin("--emu68 \"" + job + "\""); var seen = 0;
                while (!run.IsCompleted) { await Task.WhenAny(run, Task.Delay(150)); seen = Follow(job, seen); }
                var code = await run; Follow(job, seen);
                if (code == 0 && (fat || folder != "") && aga == null) Say(Emu68.HowTo);
                if (code != 0) bar.Value = 0; else if (aga != null) Say(L.T("AGA-STORM am Amiga fertig machen:\r\n1. Die SD-Karte erscheint auf der Workbench als EMU68. Wenn nicht: Storage/DOSDrivers öffnen, SDPI3 (Pi 3, Zero 2) oder SDPI4 (Pi 4, CM4) doppelt anklicken.\r\n2. Auf Work (oder auf EMU68, das ist die SD-Karte) die Schublade AGA-Storm öffnen und Install starten.\r\n3. Als System \"AmigaOS 3.x / AGS\" wählen, am Ende den Pi neu starten lassen."));
                Say(code == 0 ? L.T("Fertig. SD-Karte in den Raspberry Pi stecken, CF-Karte an den IDE-Port und einschalten.") : code == null ? L.T("Ohne Administratorrechte geht das Schreiben auf die Karte nicht.") : L.T("Die Karte ist nicht fertig geworden."));
            }
            catch (UserException e) { Say(L.T("FEHLER: ") + e.Message); Warn(e.Message); }
            catch (IOException e) { Say(L.T("FEHLER: ") + e.Message); Warn(e.Message); }
            catch (UnauthorizedAccessException e) { Say(L.T("FEHLER: ") + e.Message); Warn(e.Message); }
            catch (Exception e) { Say(e.ToString()); Warn(L.T("Unerwarteter Fehler: ") + e.Message); }
            CardJob.Delete(job);
            busy = false; cBoard.Enabled = tRom.Enabled = bRom.Enabled = true; await Scan();
        }
    }

    /// <summary>Übergibt Karte und Dateien an den Prozess mit Administratorrechten.</summary>
    public static class CardJob
    {
        public static string Save(CardInfo c, Node files, string label, Action<string> say = null)
        {
            var d = Path.Combine(Path.GetTempPath(), "EasyAmigaHDF_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d);
            try
            {
                File.WriteAllLines(Path.Combine(d, "karte.txt"), new[] { c.Number.ToString(), c.Size.ToString(), c.Name, label }.Concat(c.Volumes));
                var links = new List<string>(); Put(files, Path.Combine(d, "inhalt"), "", links, say ?? (x => { })); File.WriteAllLines(Path.Combine(d, "dateien.txt"), links); return d;
            }
            catch { Delete(d); throw; }
        }
        /// <summary>Netzlaufwerke gibt es für den Administrator nicht, und die Karte selbst wird gerade überschrieben. Was dort liegt, wird vorher kopiert.</summary>
        static bool Far(string real)
        {
            if (real.StartsWith(@"\\")) return true;
            try { var t = new DriveInfo(Path.GetPathRoot(real)).DriveType; return t == DriveType.Network || t == DriveType.Removable; } catch (ArgumentException) { return false; }
        }
        static void Put(Node n, string to, string rel, List<string> links, Action<string> say)
        {
            Directory.CreateDirectory(to); bool? far = null; string dir = null, real = null;
            foreach (var k in n.Children.Values)
                if (k.IsDir) Put(k, Path.Combine(to, k.Name), rel + k.Name + "\\", links, say);
                else if (k.HostPath == null) File.WriteAllBytes(Path.Combine(to, k.Name), k.Data);
                else
                {
                    // Alle Dateien einer Schublade liegen im selben Ordner, der muss nur einmal geprüft werden
                    if (far == null || dir != Path.GetDirectoryName(k.HostPath)) { dir = Path.GetDirectoryName(k.HostPath); real = Path.GetDirectoryName(Win.RealPath(k.HostPath)) ?? dir; far = Far(Win.RealPath(k.HostPath)); }
                    if (far != true) { links.Add(rel + k.Name + "|" + Path.Combine(real, Path.GetFileName(k.HostPath))); continue; }
                    if (new DriveInfo(Path.GetPathRoot(to)).AvailableFreeSpace < k.HostLength + 104857600) throw new UserException(L.T("Der Ordner liegt auf einem Netz- oder Wechsellaufwerk und wird erst auf diesen PC kopiert. Dafür fehlt Platz auf ") + Path.GetPathRoot(to) + ".");
                    say(L.T("Hole ") + k.Name + "  (" + Package.SizeText(k.HostLength) + ")"); File.Copy(k.HostPath, Path.Combine(to, k.Name));
                }
        }
        static Node Get(string from)
        {
            var n = Node.Dir(Path.GetFileName(from));
            foreach (var f in Directory.GetFiles(from)) n.Children[Path.GetFileName(f)] = new FileInfo(f).Length > 1048576 ? new Node { Name = Path.GetFileName(f), HostPath = f, HostLength = new FileInfo(f).Length, Date = File.GetLastWriteTime(f) } : new Node { Name = Path.GetFileName(f), Data = File.ReadAllBytes(f), Date = File.GetLastWriteTime(f) };
            foreach (var d in Directory.GetDirectories(from)) n.Children[Path.GetFileName(d)] = Get(d);
            return n;
        }
        public static CardInfo Load(string d, out Node files, out string label)
        {
            var l = File.ReadAllLines(Path.Combine(d, "karte.txt")); label = l[3]; files = Get(Path.Combine(d, "inhalt"));
            if (File.Exists(Path.Combine(d, "dateien.txt")))
                foreach (var x in File.ReadAllLines(Path.Combine(d, "dateien.txt")))
                {
                    var q = x.Split('|'); var i = q[0].LastIndexOf('\\'); var p = new FileInfo(q[1]); if (!p.Exists) throw new UserException(L.T("Diese Datei ist nicht mehr da:\n") + q[1]);
                    var name = q[0].Substring(i + 1); files.MakeDir(i < 0 ? "" : q[0].Substring(0, i).Replace('\\', '/')).Children[name] = new Node { Name = name, HostPath = p.FullName, HostLength = p.Length, Date = p.LastWriteTime };
                }
            return new CardInfo { Number = int.Parse(l[0]), Size = long.Parse(l[1]), Name = l[2], Volumes = l.Skip(4).ToList() };
        }
        public static void Tell(string d, string line)
        {
            try { using (var f = new FileStream(Path.Combine(d, "status.txt"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { var b = Encoding.UTF8.GetBytes(line + "\n"); f.Write(b, 0, b.Length); } }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        /// <summary>Nur ganze Zeilen, die letzte kann noch halb geschrieben sein.</summary>
        public static List<string> Status(string d)
        {
            try
            {
                var p = Path.Combine(d, "status.txt"); if (!File.Exists(p)) return new List<string>();
                using (var r = new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8)) { var l = r.ReadToEnd().Split('\n').ToList(); l.RemoveAt(l.Count - 1); return l; }
            }
            catch (IOException) { return new List<string>(); } catch (UnauthorizedAccessException) { return new List<string>(); }
        }
        public static void Delete(string d) { try { if (d != null) Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    /// <summary>Kleines Fenster mit Administratorrechten, schreibt die vorbereitete SD-Karte.</summary>
    public class EmuForm : Form
    {
        public int Code = 1; bool work;
        EmuForm(string job)
        {
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Segoe UI", 9f);
            Text = L.T("EasyAmigaHDF: SD-Karte für Emu68"); ClientSize = new Size(460, 90); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            var state = new Label { Text = L.T("Bereite die Karte vor ..."), Bounds = new Rectangle(16, 16, 428, 20) }; var bar = new ProgressBar { Bounds = new Rectangle(16, 44, 428, 22) }; Controls.Add(state); Controls.Add(bar);
            FormClosing += (s, e) => { if (work) e.Cancel = true; };
            Shown += async (s, e) =>
            {
                Activate(); work = true; string error = null; var last = -1; CardInfo card = null;
                try
                {
                    await Task.Run(() =>
                    {
                        Node files; string label; var want = CardJob.Load(job, out files, out label); List<string> hidden;
                        var c = Win.Cards(null, out hidden).FirstOrDefault(x => x.SameAs(want));
                        if (c == null) throw new UserException(L.T("Die Karte hat sich geändert. Bitte auf \"Neu suchen\" klicken und noch einmal auswählen."));
                        var pieces = Fat32.Build(c.Size, files, label);
                        card = c;
                        using (var d = new Win.Disk(c)) new CardWriter
                        {
                            Note = n => CardJob.Tell(job, n),
                            Progress = (p, t) => { if (p != last) CardJob.Tell(job, "%" + (last = p)); BeginInvoke(new Action(() => { bar.Value = p; state.Text = t; })); }
                        }.Run(pieces, d);
                    });
                }
                catch (UserException x) { error = x.Message; }
                catch (IOException x) { error = x.Message; }
                catch (Exception x) { error = L.T("Unerwarteter Fehler: ") + x; }
                work = false;
                if (error != null) CardJob.Tell(job, L.T("FEHLER: ") + error);
                if (error != null) MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                {
                    Code = 0;
                    if (MessageBox.Show(this, L.T("Die SD-Karte ist fertig und verglichen. Sie kommt in den Raspberry Pi vom PiStorm.\n\nJetzt sicher auswerfen?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        string t; work = true; state.Text = L.T("Werfe die Karte aus ...");
                        try { t = await Task.Run(() => Win.Eject(card)) ? Win.Out : Win.Flushed; } catch (UserException x) { t = x.Message; } catch (UnauthorizedAccessException) { t = L.T("Windows lässt das Auswerfen nicht zu."); }
                        work = false; CardJob.Tell(job, t); if (t != Win.Out) MessageBox.Show(this, t, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                Close();
            };
        }
        public static int Start(string job)
        {
            if (!Win.IsAdmin()) { MessageBox.Show(L.T("Zum Schreiben auf die Karte braucht das Tool Administratorrechte."), "EasyAmigaHDF", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
            var f = new EmuForm(job); Application.Run(f); return f.Code;
        }
    }
}
