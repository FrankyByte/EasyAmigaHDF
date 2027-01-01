using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace EasyAmigaHdf
{
    /// <summary>IBrowse 3 mit allem, was er braucht: MUI und NList, AmiSSL 6 für https und openurl.library, damit andere Programme Seiten darin öffnen.</summary>
    public static class IBrowse
    {
        public static readonly Package Prog = new Package { Key = "IBrowse", Name = "IBrowse 3.1", Files = new[] { "IBrowse3.1-OS3.lha" }, DefaultUrl = "https://www.ibrowse-dev.net/resources/IBrowse3.1-OS3.lha", Ok = n => Find(n) != null };
        public static readonly Package Ssl = new Package { Key = "AmiSSL", Name = "AmiSSL 6.2", Files = new[] { "AmiSSL-6.2-OS3.lha" }, DefaultUrl = "https://github.com/jens-maus/amissl/releases/download/6.2/AmiSSL-6.2-OS3.lha", Ok = n => n.Find("AmiSSL/Libs/AmigaOS3/amisslmaster.library") != null };
        public static readonly Package Url = new Package { Key = "OpenURL", Name = "OpenURL 7.18", Files = new[] { "OpenURL-7.18.lha" }, DefaultUrl = "https://aminet.net/comm/www/OpenURL-7.18.lha", Ok = n => n.Find("OpenURL/Libs/AmigaOS3/openurl.library") != null };

        static bool Hunk(Node n) { return !n.IsDir && n.Length > 4 && n.Bytes().Take(4).SequenceEqual(new byte[] { 0, 0, 3, 0xF3 }); }
        static readonly Regex Other = new Regex(@"^(AmigaOS4|OS4|MorphOS|MOS|PPC|AROS.*)$", RegexOptions.IgnoreCase);

        /// <summary>Die Schublade, in der das Programm IBrowse für den 68020 liegt.</summary>
        static Node Find(Node d)
        {
            var p = d.Find("IBrowse"); if (p != null && !p.IsDir && p.Length > 200000 && Hunk(p)) return d;
            return d.Children.Values.Where(c => c.IsDir && !Other.IsMatch(c.Name)).Select(Find).FirstOrDefault(x => x != null);
        }

        /// <summary>Passt der Patch nicht, bleibt die Datei, wie sie ist. Sie läuft auch so, nur langsamer.</summary>
        static void Patch(Node n, Node patch) { if (n == null || patch == null) return; try { n.Data = Spatch.Apply(n.Bytes(), patch.Bytes()); n.HostPath = null; } catch (UserException) { } }

        public static void Install(AddonContext c)
        {
            var s = c.Sys; var a = c.Open(Prog); var from = Find(a); var p = c.Programs().MakeDir("IBrowse");
            // Alles wie Install-IBrowse, nur ohne Fragen: Was in diesen Schubladen liegt, verteilt der Installer
            p.Merge(from, n => !Regex.IsMatch(n.Name, @"^(Install.*|Icons|Anims|javascript|mui|spatch|images-8bit|codecs0.*|Catalogs|ReadMe\.mui.*)$", RegexOptions.IgnoreCase) && !Other.IsMatch(n.Name));
            foreach (var d in new[] { "Cache", "Plugins" }) p.MakeDir(d);
            Action<string, Node, string> put = (src, to, name) => { var n = from.Find(src); if (n == null || n.IsDir) return; to.Put(n, name); if (name.EndsWith(".info")) AddonContext.FreePosition(to.Find(name)); };
            put("Icons/IBrowse.info", p, "IBrowse.info"); put("Icons/PluginsDrw.info", p, "Plugins.info");
            put("Icons/IBrowseDrw.info", c.Programs(), "IBrowse.info");
            // Knöpfe und bewegtes Logo: 32 Farben für den Amiga-Monitor, 256 für die Workbench über HDMI
            var hdmi = c.Screen > 0 && c.Addons.Any(x => x.Key == "picasso96"); var img = p.MakeDir("images"); if (hdmi && from.Find("images-8bit") != null) img.Merge(from.Find("images-8bit"));
            put(hdmi ? "Anims/TransferAnimation" : "Anims/TransferAnimation.5", img, "TransferAnimation"); put("Anims/TransferAnimation.info", img, "TransferAnimation.info");
            // Emu68 ist ein 68040 mit FPU, dafür liegen Patches bei. Sonst die Fassung für jeden 68020
            var fpu = c.PiStorm; put("javascript/javascript.library.020", p, "javascript.library");
            if (fpu)
            {
                Patch(p.Find("javascript.library"), from.Find("javascript/javascript.library.020-040fpu"));
                if (p.Find("codecs") != null) foreach (var n in p.Find("codecs").Children.Values.Where(q => !q.IsDir)) Patch(n, from.Find("codecs040fpu/" + n.Name + ".spatch"));
            }
            var cat = from.Find("Catalogs/german/iso") ?? from.Find("Catalogs/german"); if (cat != null) p.MakeDir("Catalogs/deutsch").Merge(cat, n => !n.IsDir && n.Name.EndsWith(".catalog", StringComparison.OrdinalIgnoreCase));
            // Die MUI-Klassen verteilt auch der Installer. Neuere von uns bleiben.
            var mcc = c.ClassicWb == "LITE" ? s.MakeDir("System/MUI/Libs/mui") : c.Programs().MakeDir("MUI/Libs/mui");
            // ClassicWB hat noch Newstring 16.10 als "NewString". Der Installer nimmt 16.18, und MUI achtet beim Namen auf Groß und Klein
            foreach (var n in new[] { "Newstring.mcc", "Newstring.mcp" }) if (from.Find("mui/" + n) != null) mcc.Children.Remove(n);
            c.NList(mcc); if (from.Find("mui") != null) mcc.Merge(from.Find("mui"), n => Regex.IsMatch(n.Name, @"\.(mcc|mcp)$", RegexOptions.IgnoreCase) && mcc.Find(n.Name) == null);
            if (c.IbKey != "") p.Put(new Node { Name = KeyName(c.IbKey), Data = File.ReadAllBytes(c.IbKey) });
            AddonContext.Icon(s, c.Programs(), "IBrowse"); c.Startup("IBrowse", "Assign >NIL: IBrowse: SYS:Programs/IBrowse\n");

            var l = c.Open(Ssl).Find("AmiSSL"); var to = c.Programs().MakeDir("AmiSSL");
            to.MakeDir("Libs").Put(l.Find("Libs/AmigaOS3/amisslmaster.library")); to.MakeDir("Libs/AmiSSL").Merge(l.Find("Libs/AmigaOS3/AmiSSL/68020-40"));
            to.MakeDir("Certs").Merge(l.Find("Certs")); foreach (var d in new[] { "UserCerts", "Private" }) to.MakeDir(d);
            to.Put(l.Find("C/AmigaOS3/OpenSSL")); to.Put(l.Find("C/openssl.cnf"));
            c.Startup("AmiSSL", "Assign >NIL: AmiSSL: SYS:Programs/AmiSSL\nAssign >NIL: LIBS: AmiSSL:Libs ADD\n");

            var u = c.Open(Url).Find("OpenURL"); s.MakeDir("Libs").Put(u.Find("Libs/AmigaOS3/openurl.library")); s.MakeDir("C").Put(u.Find("C/AmigaOS3/OpenURL"));
            s.MakeDir("Prefs").Merge(u.Find("Prefs/AmigaOS3")); AddonContext.FreePosition(s.Find("Prefs/OpenURL.info"));
            // openurl.library ruft den Befehl IBrowse auf und findet ihn so auch ohne Pfad
            s.Find("C").PutText("IBrowse", ".key URL\n.bra {\n.ket }\nFailAt 21\nStack 65536\nRun >NIL: <NIL: SYS:Programs/IBrowse/IBrowse \"{URL}\"\n"); s.Find("C/IBrowse").Bits |= Hst.Amiga.FileSystems.ProtectionBits.Script;
        }

        /// <summary>IBrowse findet den Key nur unter seinem Namen, neben dem Programm.</summary>
        public static string KeyName(string file) { var n = Path.GetFileName(file); return Regex.IsMatch(n, @"^IBrowse\d+Key$", RegexOptions.IgnoreCase) ? n : "IBrowse3Key"; }

        public static string CheckKey(string file)
        {
            if (file == "") return null;
            if (!File.Exists(file)) return L.T("Die Key-Datei für IBrowse gibt es nicht:\n") + file;
            var l = new FileInfo(file).Length; return l == 0 || l > 65536 ? L.T("Das ist keine Key-Datei für IBrowse:\n") + file : null;
        }
    }
}
