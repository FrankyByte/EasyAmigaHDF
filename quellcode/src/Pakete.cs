using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace EasyAmigaHdf
{
    /// <summary>Programm zum Anhaken: woher es kommt, was es noch braucht und wohin es installiert wird.</summary>
    public class Addon
    {
        public string Key, Name, Tip;
        public string[] Needs = new string[0];
        public Package[] Packages;
        public Action<AddonContext> Install;

        const string Aminet = "https://aminet.net/";

        static readonly Package Mui = Pack("MUI", "MUI 3.8", "util/libs/mui38usr.lha", n => Has(n, "MUI/Libs/muimaster.library"));
        internal static readonly Package NList = Pack("NList", "NList", "dev/mui/MCC_NList-0.128.lha", n => Has(n, "MCC_NList/Libs/MUI/AmigaOS3/NList.mcc"));
        static readonly Package TextEd = new Package { Key = "TextEditor", Name = "TextEditor", Files = new[] { "MCC_TextEditor-15.56.lha" }, DefaultUrl = "https://github.com/amiga-mui/texteditor/releases/download/15.56/MCC_TextEditor-15.56.lha", Ok = n => Has(n, "MCC_TextEditor/Libs/MUI/AmigaOS3/TextEditor.mcc") };
        static readonly Package IGame = Pack("iGame", "iGame", "util/misc/igame.lha", n => IGameDir(n) != null);
        static readonly Package Sys = new Package { Key = "SysInfo", Name = "SysInfo", Files = new[] { "SysInfo.lha" }, DefaultUrl = "http://download.d0.se/pub/SysInfo.lha", Ok = n => Has(n, "SysInfo/SysInfo") };
        static readonly Package Td21 = Pack("ToolsDaemon21", "ToolsDaemon", "util/boot/ToolsDaemon21a.lha", n => Has(n, "ToolsDaemon/ToolsDaemon"));
        internal static readonly Package Td22 = Pack("ToolsDaemon22", "ToolsDaemon 2.2", "util/boot/ToolsDaemon22.lha", n => Has(n, "ToolsDaemon.pch"));
        internal static readonly Package Req = Pack("ReqTools", "ReqTools", "util/libs/Reqtools-Wide.lha", n => Has(n, "reqtools.library"));
        static readonly Package NoClick = Pack("NoClick", "NoClick", "disk/misc/NoClick.lha", n => Has(n, "NoClick/NoClick"));
        static readonly Package Copy = Pack("CopyIcon", "CopyIcon 44", "util/wb/CopyIcon44.lha", n => Has(n, "CopyIcon44/CopyIcon"));
        static readonly Package Govd = Pack("GoVD", "GoVD", "util/wb/GoVD.lha", n => Has(n, "GoVD/GoVD") && Has(n, "GoVD/GoVD-conf"));

        // Die feste Fassung 0.20 aus dem Archiv von emu68hatcher. Das Original liegt nur in einer Dropbox.
        static readonly Package Wrapper = new Package { Key = "WHDLoadWrapper", Name = "WHDLoadWrapper 0.20", Files = new[] { "WHDLoadWrapper.lha" }, DefaultUrl = "https://github.com/rootrootde/emu68-hatcher-archives/releases/download/archives/b7be793656776c8f7e3d153499e9fa1d-WHDLoadWrapper.lha", Ok = n => Has(n, "WHDLoadWrapper/C/WHDLoadWrapper") && Has(n, "WHDLoadWrapper/S/WHDLoad-Wrapper/StartupScript_NoScreenText") };

        // Reihenfolge = Reihenfolge der Installation. ToolsDaemon zuletzt, sein Menü zeigt, was schon da ist.
        public static readonly Addon[] All = {
            new Addon { Key = "mui", Name = "MUI 3.8", Tip = L.T("Oberfläche, die viele Amiga-Programme brauchen, zum Beispiel iGame."), Packages = new[] { Mui }, Install = InstallMui },
            new Addon { Key = "igame", Name = "iGame", Tip = L.T("Startet deine WHDLoad-Spiele aus einer Liste. Braucht MUI, WHDLoad und einen 68020."), Needs = new[] { "mui" }, Packages = new[] { IGame, NList, TextEd }, Install = InstallIGame },
            new Addon { Key = "sysinfo", Name = "SysInfo", Tip = L.T("Zeigt Prozessor, Speicher und Tempo."), Packages = new[] { Sys }, Install = c => c.Programs().MakeDir("SysInfo").Merge(c.Open(Sys).Find("SysInfo")) },
            new Addon { Key = "copyicon", Name = "CopyIcon 44", Tip = L.T("Befehl für die Shell: kopiert das Bild eines Icons auf andere Icons."), Packages = new[] { Copy }, Install = c => c.Sys.MakeDir("C").Put(c.Open(Copy).Find("CopyIcon44/CopyIcon")) },
            new Addon { Key = "govd", Name = "GoVD", Tip = L.T("Mehrere virtuelle Workbench-Oberflächen. Startet mit der Workbench, Einstellungen unter Prefs/GoVD-conf."), Packages = new[] { Govd }, Install = InstallGovd },
            new Addon { Key = "toolsdaemon", Name = "ToolsDaemon", Tip = L.T("Eigene Menüs in der Workbench. Die installierten Programme stehen schon drin, ändern kannst du sie mit Prefs/ToolsPrefs."), Packages = new[] { Td21, Td22, Req }, Install = InstallToolsDaemon },
            new Addon { Key = "picasso96", Name = "Picasso96", Tip = L.T("Grafiktreiber für den PiStorm: Programme können damit in hoher Auflösung über den HDMI-Anschluss des Raspberry Pi laufen.\nDarunter wählst du, ob auch die Workbench dort erscheint oder weiter am Amiga-Monitor."), Packages = new[] { Picasso.P96, Picasso.Card15, Picasso.Card13 }, Install = Picasso.Install },
            new Addon { Key = "fat32", Name = L.T("SD-Karte (FAT32)"), Tip = L.T("Der Amiga kann damit die FAT32-Karte im Raspberry Pi lesen und beschreiben, gut zum Übertragen von Dateien vom PC.\nTreiber ist fat95. Danach die SD-Karte im Tab EMU68 Turbokarte neu erstellen, sonst bleibt sie vor dem Amiga versteckt."), Packages = new[] { Picasso.Fat95 }, Install = Picasso.InstallSd },
            new Addon { Key = "wlan", Name = L.T("WLAN"), Tip = L.T("Der Amiga kommt über das WLAN vom Raspberry Pi ins Netz. Name und Passwort trägst du darunter ein.\nDer Router braucht WPA2 mit AES, am besten 2,4 GHz."), Packages = new[] { Netz.Driver, Netz.Manager, Netz.Sntp, Netz.AmiTcp, Netz.Roadshow }, Install = Netz.Install },
            new Addon { Key = "smb", Name = L.T("Netzlaufwerk"), Tip = L.T("Der Menüpunkt Network - Netzlaufwerk verbindet den Amiga mit einem freigegebenen Ordner auf dem PC oder NAS (SMB 2 und 3).\nBraucht WLAN. Adresse, Freigabe, Nutzer und Passwort trägst du darunter ein."), Needs = new[] { "wlan" }, Packages = new[] { Freigabe.Handler, Freigabe.Box, Req }, Install = Freigabe.Install },
            new Addon { Key = "whdwrapper", Name = "WHDLoadWrapper", Tip = L.T("Stellt Emu68 vor jedem WHDLoad-Spiel passend ein, zum Beispiel langsamer, wenn ein Spiel das braucht. Die Einstellungen stehen in einer Liste.\nBraucht WHDLoad und Emu68 ab 1.0. Das Spiel sollte aus der Retroplay-Sammlung sein, sonst erkennt er es vielleicht nicht."), Packages = new[] { Wrapper }, Install = InstallWrapper },
            new Addon { Key = "emucontrol", Name = "EmuControl", Tip = L.T("Fenster mit den Reglern von Emu68, dazu Tempo normal, gebremst und langsam im Menü Tools.\nGut für Spiele von Diskette und Demos, denen der PiStorm zu schnell ist. MUI kommt automatisch mit."), Needs = new[] { "mui" }, Packages = new[] { Netz.Driver }, Install = InstallEmuControl },
            new Addon { Key = "noclick", Name = "NoClick", Tip = L.T("Das Diskettenlaufwerk klickt nicht mehr, wenn keine Diskette drin ist. Startet bei jedem Einschalten mit.\nKlickt es danach immer noch, nimm den Haken wieder weg, sonst kann das Laufwerk Schaden nehmen."), Packages = new[] { NoClick }, Install = c => { c.Sys.MakeDir("C").Put(c.Open(NoClick).Find("NoClick/NoClick")); c.Startup("NoClick", "C:NoClick >NIL:\n"); } },
            new Addon { Key = "cfcard", Name = L.T("CF-Karte PCMCIA"), Tip = L.T("Der Amiga 600 und 1200 lesen und beschreiben damit eine CF-Karte im PCMCIA-Schacht an der Seite, gut zum Übertragen von Dateien vom PC.\nDie Karte muss mit FAT32 oder FAT16 formatiert sein. Treiber: compactflash.device und fat95."), Packages = new[] { Picasso.Cfd, Picasso.Fat95 }, Install = Picasso.InstallCf },
            new Addon { Key = "ibrowse", Name = "IBrowse 3.1", Tip = L.T("Browser fürs Internet, auch für https-Seiten. MUI, AmiSSL und OpenURL kommen automatisch mit.\nBraucht ein Netzwerk, mit PiStorm also WLAN aus dem Tab Config. Ohne Key-Datei läuft er als Demo."), Needs = new[] { "mui" }, Packages = new[] { IBrowse.Prog, IBrowse.Ssl, IBrowse.Url, NList }, Install = IBrowse.Install },
            new Addon { Key = "agastorm", Name = "AGA-STORM", Tip = L.T("Bereitet die Platte für AGA-STORM vor: Picasso96, WHDLoad und Zugriff auf die SD-Karte im Raspberry Pi.\nDie SD-Karte dazu machst du im Tab EMU68 Turbokarte. Nur für Amiga 500 und 600."), Needs = new[] { "picasso96", "fat32" }, Packages = new Package[0], Install = c => { } },
 };

        // Ändert nur die eine Zeile, alles andere in der Datei bleibt
        const string OnlineText = @"/* Onlinesuche vom WHDLoadWrapper: RX S:WHDOnline.rexx EIN oder AUS (EasyAmigaHDF) */
parse upper arg modus .
if modus ~= 'EIN' & modus ~= 'AUS' then do; say 'Aufruf: RX S:WHDOnline.rexx EIN oder AUS'; exit 5; end
datei = 'S:WHDLoad-Wrapper/Updater/WHDUpdate.conf'
neu = 'DisableOnlineChecks=' || (modus = 'AUS')
n = 0; da = 0
if open(f, datei, 'R') then do
  do until eof(f)
    z = readln(f)
    if z = '' then iterate
    if upper(left(z, 20)) = 'DISABLEONLINECHECKS=' then do; if da then iterate; z = neu; da = 1; end
    n = n + 1; zeile.n = z
  end
  call close(f)
end
if ~da then do; n = n + 1; zeile.n = neu; end
if ~open(f, datei, 'W') then do; say 'Die Datei' datei 'laesst sich nicht schreiben.'; exit 5; end
do i = 1 to n; call writeln(f, zeile.i); end
call close(f)
if modus = 'EIN' then do
  say 'Die Onlinesuche ist eingeschaltet.'
  say 'Der WHDLoadWrapper sucht vor jedem Spiel nach neuen Fassungen.'
  say 'Dafuer muss das WLAN verbunden sein.'
end
else say 'Die Onlinesuche ist ausgeschaltet.'
exit 0
";

        /// <summary>EmuControl aus Emu68-tools. Die Stufen setzen erst alles auf Standard, damit nichts von vorher übrig bleibt.</summary>
        static void InstallEmuControl(AddonContext c)
        {
            var e = c.Open(Netz.Driver).Find("EmuControl"); if (e == null || !Has(e, "EmuControl")) throw new UserException(L.T("In Emu68-tools fehlt EmuControl."));
            c.Sys.MakeDir("C").Put(e.Find("EmuControl"));
            var p = c.Programs().MakeDir("EmuControl"); p.Put(e.Find("EmuControl")); if (Has(e, "EmuControl.info")) { p.Put(e.Find("EmuControl.info")); AddonContext.FreePosition(p.Find("EmuControl.info")); }
            Action<string, string, string> step = (name, args, text) => c.Script(p, name, "FailAt 21\nC:EmuControl DEF S\n" + (args == "" ? "" : "C:EmuControl " + args + " S\n") + "If ERROR\n  Echo \"Das hat nicht geklappt. Läuft Emu68?\"\nElse\n  Echo \"" + text + "\"\nEndIf");
            step("TempoNormal", "", "Tempo normal: Emu68 läuft wieder mit voller Geschwindigkeit.");
            step("TempoGebremst", "NOCACHE DBF BW", "Tempo gebremst: Der schnelle Speicher von Emu68 ist aus, Warteschleifen laufen langsamer.");
            step("TempoLangsam", "NOCACHE ICNT=1 SC SCS=1 DBF BW", "Tempo langsam: Emu68 ist so weit gebremst, wie es geht.");
            AddonContext.Icon(c.Sys, c.Programs(), "EmuControl");
        }

        /// <summary>Wie der Installer vom WHDLoadWrapper: Er tritt an die Stelle von C:WHDLoad, das Original heißt danach WHDLoad.ori.</summary>
        static void InstallWrapper(AddonContext c)
        {
            var w = c.Open(Wrapper).Find("WHDLoadWrapper"); var cd = c.Sys.MakeDir("C"); var old = cd.Find("WHDLoad");
            if (old == null) throw new UserException(L.T("Der WHDLoadWrapper braucht WHDLoad. Hak es im ersten Tab mit an."));
            cd.Put(old, "WHDLoad.ori"); cd.Merge(w.Find("C")); cd.Put(w.Find("C/WHDLoadWrapper"), "WHDLoad");
            var to = c.Sys.MakeDir("S/WHDLoad-Wrapper");
            to.Merge(w.Find("S/WHDLoad-Wrapper"), n => !n.Name.StartsWith("StartupScript", StringComparison.OrdinalIgnoreCase) && n.Name != "UpdateDBs.info");
            to.Put(w.Find("S/WHDLoad-Wrapper/StartupScript_NoScreenText"), "StartupScript");
            to.Merge(w.Find("DB-General")); to.Merge(w.Find("DB")); to.Put(w.Find("ReadMe"));
            // Sonst fragt er vor jedem Spiel im Netz nach neuen Fassungen
            to.MakeDir("Updater").PutText("WHDUpdate.conf", "DisableOnlineChecks=1\nShowReadmeAfterUpdate=1\nCreateBackups=1\nSilentMode=0\nSilentModeDB=0\nWHDLoadURL=p.whdload.de\n");
            c.Sys.Find("S").PutText("WHDOnline.rexx", OnlineText.Replace("\r", ""));
            c.Script("WHDLoadWrapper", "OnlineEin", "FailAt 30\nSYS:Rexxc/RX S:WHDOnline.rexx EIN"); c.Script("WHDLoadWrapper", "OnlineAus", "FailAt 30\nSYS:Rexxc/RX S:WHDOnline.rexx AUS");
            AddonContext.Icon(c.Sys, c.Programs(), "WHDLoadWrapper");
        }

        static Package Pack(string key, string name, string path, Func<Node, bool> ok)
        {
            return new Package { Key = key, Name = name, Files = new[] { Path.GetFileName(path) }, DefaultUrl = Aminet + path, Ok = ok };
        }
        static bool Has(Node n, string p) { var f = n.Find(p); return f != null && !f.IsDir; }

        public static List<Addon> Resolve(IEnumerable<string> keys)
        {
            var want = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
            for (var more = true; more;) more = All.Where(a => want.Contains(a.Key)).SelectMany(a => a.Needs).ToList().Count(k => want.Add(k)) > 0;
            return All.Where(a => want.Contains(a.Key)).ToList();
        }

        public static async Task InstallAll(Node sys, List<Addon> addons, List<string> places, string gamesPath, HdfJob j, Action<string> log, CancellationToken cancel)
        {
            var c = new AddonContext { Sys = sys, GamesPath = gamesPath, Addons = addons, ClassicWb = j.ClassicWb, Screen = j.Screen, OldEmu68 = j.OldEmu68, PiStorm = j.For.Real && j.For.Cpu == 2, Plain = j.For.Cpu == 0, Uae = j.Uae, Stack = j.Stack, IbKey = j.IbKey ?? "", Share = j.Share, Ssid = j.Ssid, WlanKey = j.WlanKey };
            // Erst alles laden, damit ein fehlendes Archiv nichts halb Installiertes hinterlässt
            foreach (var p in addons.SelectMany(a => a.Packages).Where(q => q != (j.OldEmu68 ? Picasso.Card15 : Picasso.Card13) && !Netz.Skip(q, j.Stack))) { cancel.ThrowIfCancellationRequested(); c.Opened[p] = await p.Open(places, log); }
            if (j.Stack == 2 && addons.Any(a => a.Key == "wlan")) { var f = Netz.FindBought(j.RoadshowPath, places); c.Opened[Netz.Roadshow] = await Netz.ReadBought(f); log(L.T("Roadshow (gekauft): ") + f); }
            foreach (var a in addons) { a.Install(c); log("  " + a.Name + L.T(" installiert")); }
        }

        static void InstallMui(AddonContext c)
        {
            var m = c.Open(Mui).Find("MUI");
            var to = c.Programs().MakeDir("MUI");
            to.Merge(m, n => !Regex.IsMatch(n.Name, @"^(Demos|Demos\.info|Install-MUI|Install-MUI\.info|Installer433|Docs|Locale)$", RegexOptions.IgnoreCase));
            foreach (var d in new[] { "Docs/Deutsch", "Locale/Catalogs/deutsch" }) if (m.Find(d) != null) to.MakeDir(d).Merge(m.Find(d));
            c.Startup("MUI",
                "Assign >NIL: MUI: SYS:Programs/MUI\n" +
                "Assign >NIL: LIBS: MUI:Libs ADD\n" +
                "Assign >NIL: LOCALE: MUI:Locale ADD\n");
        }

        static Node IGameDir(Node n) { return n.Children.Values.FirstOrDefault(d => d.IsDir && Has(d, "iGame") && Has(d, "igame.iff")); }

        static void InstallIGame(AddonContext c)
        {
            var g = IGameDir(c.Open(IGame));
            var to = c.Programs().MakeDir("iGame");
            foreach (var f in new[] { "iGame", "iGame.info", "iGame.guide", "iGame.guide.info", "genres", "igame.iff", "logo.iff" }) if (Has(g, f)) to.Put(g.Find(f));
            // Eine Liste "Spiele" ist schon angelegt, in iGame fehlt nur noch das Einlesen
            to.PutText("collections.prefs", "[Spiele]\n" + c.GamesPath + "\n");
            to.PutText("igame.prefs", "default_collection=Spiele\n");
            var cat = c.Sys.MakeDir("Locale/Catalogs/deutsch");
            if (g.Find("catalogs/german") != null) cat.Merge(g.Find("catalogs/german"));
            // ClassicWB LITE hat MUI schon in System
            var mcc = c.ClassicWb != null ? c.Sys.MakeDir("System/MUI/Libs/mui") : c.Programs().MakeDir("MUI/Libs/mui");
            foreach (var p in new[] { NList, TextEd })
            {
                var r = c.Open(p).Children.Values.First(x => x.IsDir);
                mcc.Merge(r.Find("Libs/MUI/AmigaOS3"));
                if (r.Find("Locale/Catalogs/german") != null) cat.Merge(r.Find("Locale/Catalogs/german"));
            }
        }

        static void InstallGovd(AddonContext c)
        {
            var g = c.Open(Govd).Find("GoVD");
            c.Sys.MakeDir("WBStartup").Merge(g, n => n.Name == "GoVD" || n.Name == "GoVD.info", false);
            c.Sys.MakeDir("Prefs").Merge(g, n => n.Name.StartsWith("GoVD-conf"), false);
            foreach (var n in new[] { "WBStartup/GoVD.info", "Prefs/GoVD-conf.info" }) AddonContext.FreePosition(c.Sys.Find(n));
        }

        internal const string OwnMenu = "END\n";

        static void InstallToolsDaemon(AddonContext c)
        {
            var t = c.Open(Td21).Find("ToolsDaemon"); var p = c.Open(Td22);
            Action<string, string, string> put = (file, pch, dir) =>
            {
                var n = t.Find(file);
                c.Sys.MakeDir(dir).Put(new Node { Name = n.Name, Data = Spatch.Apply(n.Data, p.Find(pch).Data), Date = n.Date });
                var i = t.Find(file + ".info");
                if (i != null) { c.Sys.MakeDir(dir).Put(i); AddonContext.FreePosition(c.Sys.Find(dir + "/" + i.Name)); }
            };
            put("ToolsDaemon", "ToolsDaemon.pch", "WBStartup");
            put("ToolsDaemon-handler", "ToolsDaemon-handler.pch", "L");
            put("ToolsPrefs", "ToolsPrefs.pch", "Prefs");
            c.Sys.MakeDir("Libs").Put(c.Open(Req).Find("reqtools.library"));
            var cat = t.Find("Catalogs/deutsch");
            if (cat != null) c.Sys.MakeDir("Locale/Catalogs/deutsch").Merge(cat);

            c.Sys.MakeDir("S").PutText("ToolsDaemon.menu", OwnMenu);   // füllt AddonContext.Menus, wenn alles installiert ist
        }
    }

    public class AddonContext
    {
        public Node Sys; public string GamesPath, ClassicWb; public int Screen, Stack; public string Ssid, WlanKey, IbKey = ""; public Freigabe Share; public bool OldEmu68, Uae, PiStorm, Plain /* 68000 */; public List<Addon> Addons;
        public readonly Dictionary<Package, Node> Opened = new Dictionary<Package, Node>();
        public Node Open(Package p) { return Opened[p]; }

        /// <summary>SYS:Programs, beim ersten Mal mit dem Icon der Tools-Schublade.</summary>
        public Node Programs()
        {
            var p = Drawer(Sys);
            foreach (var d in new[] { "MUI", "iGame", "SysInfo" })
                if (Addons.Any(a => a.Key.Equals(d, StringComparison.OrdinalIgnoreCase))) Icon(Sys, p, d);
            return p;
        }

        public static void Icon(Node Sys, Node p, string d)
        {
            if (p.Find(d + ".info") != null || Sys.Find("Tools.info") == null) return;
            p.Put(Sys.Find("Tools.info"), d + ".info"); FreePosition(p.Find(d + ".info"));
        }

        public static Node Drawer(Node Sys)
        {
            if (Sys.Find("Programs.info") == null)
            {
                var t = Sys.Find("Tools.info");
                if (t != null) { Sys.Put(t, "Programs.info"); FreePosition(Sys.Find("Programs.info")); }
            }
            return Sys.MakeDir("Programs");
        }

        /// <summary>Icon-Position löschen, dann sucht die Workbench einen freien Platz.</summary>
        public static void FreePosition(Node i)
        {
            if (i == null || i.Data.Length < 78 || i.Data[0] != 0xE3) return;
            var d = (byte[])i.Data.Clone();
            foreach (var p in new[] { 58, 62 }) { d[p] = 0x80; d[p + 1] = d[p + 2] = d[p + 3] = 0; }
            i.Data = d;
        }

        /// <summary>Skript mit Icon in Programs, läuft beim Doppelklick in einem Fenster.</summary>
        public void Script(string drawer, string name, string lines, string image = null, bool wait = true) { Script(Programs().MakeDir(drawer), name, lines, image, wait); }
        /// <summary>NList und Verwandte in die Schublade für MUI-Klassen.</summary>
        public void NList(Node mcc) { mcc.Merge(Open(Addon.NList).Children.Values.First(x => x.IsDir).Find("Libs/MUI/AmigaOS3")); }
        public void Script(Node p, string name, string lines, string image = null, bool wait = true)
        {
            p.PutText(name, lines + "\n");
            var i = image != null ? new Node { Data = HdfBuilder.Resource(image) } : Sys.Find("Prefs/Env-Archive/Sys/def_project.info") ?? Sys.Find("Utilities/Clock.info"); if (i == null) return;
            try { p.Put(new Node { Name = name + ".info", Data = Picasso.ToolTypes(i.Data, new List<string> { "WINDOW=CON:" + (wait ? "20/40/600/140/" : "120/60/380/62/" /* schließt von selbst, 5 Zeilen mit 44 Zeichen */) + name + "/AUTO/CLOSE" + (wait ? "/WAIT" : ""), wait ? "DELAY=0" : "DELAY=1" /* bei 0 wartet IconX auf Strg-C */ }, "C:IconX") }); FreePosition(p.Find(name + ".info")); }
            catch (UserException) { }   // dann eben nur über die Shell
        }

        // Titel kurz halten: Bei 640 Punkten ist nach etwa 80 Zeichen Schluss, was rechts übersteht, sieht man nicht
        static readonly string[][] Network = {
            new[] { "IBrowse", "Programs/IBrowse/IBrowse" },
            new[] { "WLAN - Verbinden", "Programs/WLAN/Verbinden" }, new[] { "WLAN - Trennen", "Programs/WLAN/Trennen" }, new[] { "WLAN - Status", "Programs/WLAN/Status" },
            new[] { "Netzlaufwerk", "Programs/WLAN/Netzlaufwerk" }, new[] { "SyncTime", "Utilities/SyncTime" } };
        static readonly string[][] Games = { new[] { "iGame", "Programs/iGame/iGame" }, new[] { "EasyAddGames", "Programs/EasyAddGames/EasyAddGames" }, new[] { "WHDLoad Prefs", "Prefs/WHDPrefs" }, new[] { "Onlinesuche ein", "Programs/WHDLoadWrapper/OnlineEin" }, new[] { "Onlinesuche aus", "Programs/WHDLoadWrapper/OnlineAus" } };
        static readonly string[][] Tempo = { new[] { "EmuControl", "Programs/EmuControl/EmuControl" }, new[] { "Tempo normal", "Programs/EmuControl/TempoNormal" }, new[] { "Tempo gebremst", "Programs/EmuControl/TempoGebremst" }, new[] { "Tempo langsam", "Programs/EmuControl/TempoLangsam" } };
        static readonly string[][] Sd = { new[] { "SDPI3", "Storage/DOSDrivers/SDPI3" } };

        /// <summary>Die Menüs Network und Games. Gibt es ToolsDaemon, kommen sie dort hinein, er braucht kein ARexx. Sonst über MenuTools.</summary>
        public static void Menus(Node sys)
        {
            var d = sys.Find("S/ToolsDaemon.menu");
            if (d == null || sys.Find("WBStartup/ToolsDaemon") == null) { MenuTools(sys); return; }
            var t = Encoding.GetEncoding(28591).GetString(d.Data);
            Func<string, string[][], string> items = (title, l) =>
            {
                var x = string.Concat(l.Where(q => (sys.Find(q[1]) ?? sys.Find(q[1] + ".info")) != null).Select(q => "\tITEM " + q[0] + "\n\t(WB) SYS:" + q[1] + "\n"));
                return x == "" || title == null ? x : "TITLE " + title + "\n" + x;
            };
            if (t == Addon.OwnMenu)
                t = items("Tools", new[] { new[] { "Directory Opus", "Tools/DOpus/DirectoryOpus" }, Sd[0], new[] { "SysInfo", "Programs/SysInfo/SysInfo" }, new[] { "Texteditor", "Tools/TextEdit" }, new[] { "Shell", "System/Shell" } }.Concat(Tempo).ToArray()) +
                    items("Network", Network) + items("Games", Games) +
                    items("Prefs", new[] { new[] { "Bildschirm", "Prefs/ScreenMode" }, new[] { "Schrift", "Prefs/Font" }, new[] { "Palette", "Prefs/Palette" }, new[] { "Eingabe", "Prefs/Input" }, new[] { "MUI", "Programs/MUI/MUI" }, new[] { "GoVD", "Prefs/GoVD-conf" }, new[] { "Dieses Menü", "Prefs/ToolsPrefs" } }) + "END\n";
            else
            {
                // ClassicWB hat sein eigenes Menü
                var add = items("Network", Network) + items("Games", Games); var at = t.IndexOf("TITLE Software\n", StringComparison.Ordinal);
                if (at > 0) t = t.Insert(at, items(null, Sd.Concat(Tempo).ToArray()));
                t = add + t;
                sys.Find("S").PutText("ToolsDaemon.menu", t); if (add != "") EasyAmigaHdf.ClassicWb.Tighten(sys);
                return;
            }
            sys.Find("S").PutText("ToolsDaemon.menu", t);
        }

        /// <summary>Eigene Einträge in den Menüs der Workbench. MenuTools ist ein ARexx-Skript von AmigaOS 3.2 in WBStartup und zum Ändern gedacht.</summary>
        static void MenuTools(Node sys)
        {
            var m = sys.Find("WBStartup/MenuTools"); if (m == null) return;
            var t = Encoding.GetEncoding(28591).GetString(m.Data); var at = t.IndexOf("MENU ADD NAME MenuSeparator1", StringComparison.Ordinal); if (at < 0) return;
            var b = new StringBuilder(); var n = 0;
            Action<string, string[][]> add = (menu, l) => { foreach (var q in l) if (sys.Find(q[1]) != null) b.Append("MENU ADD NAME MenuEasy" + ++n + " TITLE '\"" + menu + q[0] + "\"' CMD \"'address command ''Run >NIL: C:WBLoad SYS:" + q[1] + "'''\"\n"); };
            add("", new[] { new[] { "Directory Opus", "Tools/DOpus/DirectoryOpus" } }); add("", Sd); add("", Tempo); add("\\Network\\", Network); add("\\Games\\", Games);
            if (b.Length > 0) sys.Find("WBStartup").PutText("MenuTools", t.Insert(at, b.ToString()));
        }

        /// <summary>Legt ein Icon zusätzlich auf die Workbench, so wie der Menüpunkt "Auslagern".</summary>
        public void Desktop(string path)
        {
            var o = Sys.Find(".backdrop"); var t = o == null ? "" : Encoding.GetEncoding(28591).GetString(o.Data); if (t != "" && !t.EndsWith("\n")) t += "\n";
            Sys.PutText(".backdrop", t + ":" + path + "\n");
        }

        public void Startup(string name, string lines) { Startup(Sys, name, lines); }
        public static void Startup(Node sys, string name, string lines)
        {
            var s = sys.MakeDir("S"); var old = s.Find("User-Startup");
            var t = old == null ? "" : Encoding.GetEncoding(28591).GetString(old.Data);
            if (t != "" && !t.EndsWith("\n")) t += "\n";
            s.PutText("User-Startup", t + ";BEGIN " + name + "\n" + lines + ";END " + name + "\n");
        }
    }

    /// <summary>Was der Nutzer selbst in den Tools-Ordner gelegt hat: Archive und Programmordner, die das Tool nicht kennt. Kommt nach Work:Tools (Wunsch von Franky).</summary>
    public static class OwnTools
    {
        public static List<string> Find(string folder)
        {
            var l = new List<string>();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return l;
            try
            {
                l.AddRange(Directory.GetFiles(folder).Where(f => Regex.IsMatch(f, @"\.(lha|lzx)$", RegexOptions.IgnoreCase) && !Package.IsKnown(Path.GetFileName(f))));
                l.AddRange(Directory.GetDirectories(folder).Where(IsProgram));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return l.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Ordner mit einem Amiga-Programm. Sammlungen von Disketten oder ROMs gehören nicht dazu.</summary>
        static bool IsProgram(string d)
        {
            if (Path.GetFileName(d).Equals("Kickstarts", StringComparison.OrdinalIgnoreCase)) return false;
            var files = Directory.GetFiles(d);
            return !files.Any(f => Regex.IsMatch(f, @"\.(adf|adz|dms|hdf|rom)$", RegexOptions.IgnoreCase)) && files.Any(IsHunk);
        }

        static bool IsHunk(string f)
        {
            using (var s = File.OpenRead(f)) return s.ReadByte() == 0 && s.ReadByte() == 0 && s.ReadByte() == 3 && s.ReadByte() == 0xF3;
        }

        public static async Task Install(Node sys, Node p, string place, List<string> items, Action<string> log, CancellationToken cancel)
        {
            foreach (var f in items)
            {
                cancel.ThrowIfCancellationRequested();
                var name = Path.GetFileName(f);
                if (Directory.Exists(f)) { FromPc(f, p.MakeDir(name), 0); AddonContext.Icon(sys, p, name); }
                else
                {
                    Node a;
                    try { a = f.EndsWith(".lzx", StringComparison.OrdinalIgnoreCase) ? await Opus.ReadLzx(File.ReadAllBytes(f)) : await LhaFile.Read(File.ReadAllBytes(f)); }
                    catch (Exception e) when (!(e is OperationCanceledException)) { throw new UserException(f + L.T(" lässt sich nicht entpacken (") + e.Message + L.T(").\n\nNimm die Datei aus dem Tools-Ordner und versuche es noch einmal.")); }
                    // Genau eine Schublade im Archiv, höchstens mit ihrem Icon daneben: so übernehmen. Sonst eine eigene Schublade anlegen.
                    var dirs = a.Children.Values.Where(x => x.IsDir).ToList();
                    var one = dirs.Count == 1 && a.Children.Values.All(x => x.IsDir || x.Name.Equals(dirs[0].Name + ".info", StringComparison.OrdinalIgnoreCase));
                    name = one ? dirs[0].Name : Path.GetFileNameWithoutExtension(f);
                    if (name.Length > 25) name = name.Substring(0, 25);
                    if (one) { p.MakeDir(name).Merge(dirs[0]); var i = a.Find(dirs[0].Name + ".info"); if (i != null) { p.Put(i, name + ".info"); AddonContext.FreePosition(p.Find(name + ".info")); } }
                    else p.MakeDir(name).Merge(a);
                    AddonContext.Icon(sys, p, name);
                }
                log(L.T("Eigenes Programm: ") + Path.GetFileName(f) + L.T(" nach ") + place + "/" + name);
            }
        }

        static void FromPc(string dir, Node to, int depth)
        {
            foreach (var f in Directory.GetFiles(dir))
                if (Path.GetFileName(f).All(c => c >= 32 && c < 256)) to.Put(new Node { Name = Path.GetFileName(f), Data = File.ReadAllBytes(f), Date = File.GetLastWriteTime(f).Year < 1978 ? DateTime.Now : File.GetLastWriteTime(f) });
            if (depth < 10) foreach (var d in Directory.GetDirectories(dir)) if (Path.GetFileName(d).All(c => c >= 32 && c < 256)) FromPc(d, to.MakeDir(Path.GetFileName(d)), depth + 1);
        }
    }

    /// <summary>Patchdateien von SPatch (IFF PTCH). ToolsDaemon 2.2 gibt es im Aminet nur als Patch für 2.1a. Format nach Emu68 Hatcher (rootrootde, MIT).</summary>
    public static class Spatch
    {
        static uint U32(byte[] d, int p) { return (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]); }

        public static byte[] Apply(byte[] src, byte[] pch)
        {
            try
            {
                var ck = new Dictionary<string, byte[]>();
                if (Encoding.ASCII.GetString(pch, 0, 4) != "FORM" || Encoding.ASCII.GetString(pch, 8, 4) != "PTCH") throw new InvalidDataException();
                for (int p = 12, end = 8 + (int)U32(pch, 4); p < end;)
                {
                    var len = (int)U32(pch, p + 4);
                    ck[Encoding.ASCII.GetString(pch, p, 4)] = pch.Skip(p + 8).Take(len).ToArray();
                    p += 8 + len + (len & 1);
                }
                Check(src, ck["INPF"]);
                var o = Decode(src, ck["PSEQ"]);
                Check(o, ck["OUTF"]);
                return o;
            }
            catch (Exception e) when (e is InvalidDataException || e is KeyNotFoundException || e is ArgumentException || e is IndexOutOfRangeException)
            { throw new UserException(L.T("ToolsDaemon 2.2 passt nicht zu ToolsDaemon 2.1a. Bitte beide Archive neu laden.")); }
        }

        static void Check(byte[] d, byte[] meta)
        {
            uint s = 0; foreach (var b in d) s += b;
            if (U32(meta, 0) != s || U32(meta, 4) != d.Length) throw new InvalidDataException();
        }

        static byte[] Decode(byte[] src, byte[] q)
        {
            var o = new MemoryStream(); int s = 0, p = 0;
            while (p < q.Length)
            {
                int c = q[p++];
                if (c == 0) break;
                if (c > 0xC0) { var n = c - 0xC0; s += n; o.Write(q, p, n); p += n; }
                else if (c >= 0xA0) o.WriteByte((byte)(src[s++] + c - 0xB0));
                else if (c > 0x80) { var n = c - 0x80; o.Write(src, s, n); s += n; }
                else
                {
                    var small = c >= 0x61; int n;
                    if (small) n = q[p++]; else { n = q[p] << 8 | q[p + 1]; p += 2; }
                    switch (small ? c - 32 : c)
                    {
                        case 'I': o.Write(q, p, n); p += n; break;
                        case 'R': s += n; o.Write(q, p, n); p += n; break;
                        case 'S': s += n; break;
                        case 'U': o.Write(src, s, n); s += n; break;
                        default: throw new InvalidDataException();
                    }
                }
            }
            return o.ToArray();
        }
    }
}
