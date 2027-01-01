using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace EasyAmigaHdf
{
    public class DiskInfo
    {
        public string Volume, Md5, Label; public bool Needed;
        public string Path; public bool Verified;
    }

    /// <summary>Baut AmigaOS 3.2.3 so zusammen, wie es die beiden Original-Installer (3.2 und 3.2.3) machen.</summary>
    public static class Workbench
    {
        // Prüfsummen der Hyperion-Disketten: Amiga Imager / Emu68 Hatcher / Emu68 Imager
        public static List<DiskInfo> Disks()
        {
            var l = new List<DiskInfo>();
            Action<string, string, bool> a = (v, m, n) => l.Add(new DiskInfo { Volume = v, Md5 = m, Label = v, Needed = n });
            a("Install3.2", "71EDC1249C013D60380D3DB81FD87AE7", true);
            a("Workbench3.2", "5EDF0B7A10409EF992EA351565EF8B6C", true);
            a("DiskDoctor", "497D0AA96229A0E7FD2C475163D7462A", true);
            a("Locale", "B697A03F0620B5E06947B5E9D7B16142", true);
            a("Locale-DE", "3D36568BCE19234B84FE88AA9629F5BF", true);
            a("Locale-EN", "7170C0BC81B7DAEEE39552279DADA58C", true);
            a("Extras3.2", "4F0C3383A10E62FDEA5E5758A9238223", true);
            a("Classes3.2", "FD11E54B038D5F236248A941125065DB", true);
            a("Fonts", "E03EB0505FB244AAF1C7486F6FE61EDE", true);
            a("Storage3.2", "3726FAB6EC5CFC48F7C2368005964D90", true);
            a("Backdrops3.2", "2236629E7C316FF907B7E0CB1EE0AD18", false);
            a("GlowIcons3.2", "26EF4D09CF71B7FDBD9CC68F333B7373", false);
            a("Update3.2.3", "58AFF9A5C27D8BB0C5D7C43CEEEADD6B", true);
            a("Classes3.2.3", "58AF923F36F1FE0EE16BB62216FBB44E", true);
            a("DiskDoctor3.2.3", "CC19B8ACF0FB41A7ABD79304E224390A", true);
            a("Extras3.2.3", "1BE9C9A15900EE655564777D185C5929", true);
            a("Locale3.2.3-DE", "F523DD8F7922761DFC87743E400B51E6", true);
            a("Locale3.2.3-EN", "4355F9FD19A05152289818AB19F7333D", true);
            a("ModulesA500_3.2.3", "371EF369B13DC7234043B0E95C08AA46", false);
            a("ModulesA600_3.2.3", "4B489ADF76A41C72D8850028D298CF48", false);
            a("ModulesA1200_3.2.3", "A44B18AA3AAB9E0474E4B1B958365F28", false);
            return l;
        }

        /// <summary>Sucht die Disketten im Ordner samt Unterordnern. Dateinamen spielen keine Rolle.</summary>
        public static List<DiskInfo> Scan(string folder)
        {
            var disks = Disks();
            foreach (var f in AdfFiles(folder, 0))
            {
                byte[] b;
                try { if (new FileInfo(f).Length != Adf.Size) continue; b = File.ReadAllBytes(f); }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                string md5;
                using (var m = MD5.Create()) md5 = BitConverter.ToString(m.ComputeHash(b)).Replace("-", "");
                var hit = disks.FirstOrDefault(d => d.Md5 == md5);
                if (hit != null) { if (!hit.Verified) { hit.Path = f; hit.Verified = true; } continue; }
                var vol = Adf.VolumeName(b);
                if (vol == null) continue;
                hit = disks.FirstOrDefault(d => d.Path == null && d.Volume.Equals(vol, StringComparison.OrdinalIgnoreCase));
                if (hit != null) hit.Path = f;
            }
            return disks;
        }

        private static IEnumerable<string> AdfFiles(string dir, int depth)
        {
            string[] files, dirs;
            try { files = Directory.GetFiles(dir); dirs = depth < 5 ? Directory.GetDirectories(dir) : new string[0]; }
            catch (IOException) { yield break; }
            catch (UnauthorizedAccessException) { yield break; }
            foreach (var f in files.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                if (f.EndsWith(".adf", StringComparison.OrdinalIgnoreCase)) yield return f;
            foreach (var d in dirs.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                foreach (var f in AdfFiles(d, depth + 1)) yield return f;
        }

        private static readonly string[] UpdateDirs = {
            "C", "Classes", "Classes/DataTypes", "Classes/Gadgets", "Classes/Images", "Devs", "L", "Libs",
            "Locale/Countries", "Prefs", "System", "Tools", "Tools/Commodities", "Tools/TextEditFileTypes",
            "Utilities", "WBStartup" };

        public static async Task<Node> Build(List<DiskInfo> disks, bool glowIcons, Action<string> log, Action<int> progress)
        {
            var missing = disks.Where(d => d.Needed && d.Path == null).Select(d => d.Volume).ToList();
            if (missing.Count > 0) throw new UserException(L.T("Es fehlen Disketten: ") + string.Join(", ", missing));
            if (glowIcons && disks.First(x => x.Volume == "GlowIcons3.2").Path == null)
                throw new UserException(L.T("Für die bunten Symbole fehlt die Diskette GlowIcons3.2."));

            var d = new Dictionary<string, Node>();
            var have = disks.Where(x => x.Path != null).ToList();
            for (int i = 0; i < have.Count; i++)
            {
                log(L.T("Lese ") + have[i].Volume);
                d[have[i].Volume] = await Adf.Read(File.ReadAllBytes(have[i].Path));
                progress(100 * (i + 1) / have.Count);
            }

            Func<string, string, Node> get = (disk, path) =>
            {
                var n = path == "" ? d[disk] : d[disk].Find(path);
                if (n == null) throw new UserException(L.T("Auf der Diskette ") + disk + L.T(" fehlt ") + path + ".");
                return n;
            };
            Func<Node, bool> noDiskInfo = n => !Is(n, "Disk.info");

            var t = Node.Dir("Workbench");
            foreach (var s in ("C|S|L|T|Prefs/Env-Archive/Sys|Prefs/Env-Archive/Versions|Prefs/Presets/Backdrops|Prefs/Presets/Pointers|" +
                "Fonts|Expansion|WBStartup|Locale/Catalogs|Locale/Languages|Locale/Countries|Locale/Help|Classes/Gadgets|" +
                "Classes/DataTypes|Classes/Images|Devs/Monitors|Devs/DataTypes|Devs/DOSDrivers|Devs/Printers|Devs/Keymaps|" +
                "Storage/DOSDrivers|Storage/Printers|Storage/Monitors|Storage/Keymaps|Storage/DataTypes|Libs|Tools|System|Rexxc|Utilities").Split('|'))
                t.MakeDir(s);

            // ---------- 3.2 ----------
            log(L.T("Installiere AmigaOS 3.2"));
            t.MakeDir("Tools").Merge(get("Install3.2", "HDTools"), n => n.Name.StartsWith("hd", StringComparison.OrdinalIgnoreCase));
            t.MakeDir("System").Put(get("Install3.2", "Installer"));
            t.MakeDir("C").Put(get("Install3.2", "Installer"));   // viele Installationen (auch AGA-STORM) suchen ihn dort
            t.MakeDir("Libs").Put(get("Install3.2", "Libs/workbench.library"));
            t.MakeDir("Libs").Put(get("Install3.2", "Libs/icon.library"));
            t.Merge(get("Workbench3.2", ""), n => noDiskInfo(n) && !Is(n, "Locale"));
            t.MakeDir("C").Put(get("DiskDoctor", "C/DAControl"));
            t.MakeDir("C").Put(get("DiskDoctor", "C/DiskDoctor"));
            t.MakeDir("Devs").Put(get("DiskDoctor", "Devs/trackfile.device"));

            t.MakeDir("Locale/Countries").Merge(get("Locale", "Countries"));
            foreach (var lang in new[] { "DE", "EN" })
                foreach (var part in new[] { "Languages", "Catalogs", "Help" })
                {
                    var n = d["Locale-" + lang].Find(part);
                    if (n != null) t.MakeDir("Locale/" + part).Merge(n);
                }

            t.Merge(get("Extras3.2", ""), noDiskInfo);
            t.Merge(get("Classes3.2", ""), noDiskInfo);
            t.MakeDir("Fonts").Merge(get("Fonts", ""), noDiskInfo);

            t.MakeDir("Storage").Merge(get("Storage3.2", ""), n => !n.IsDir && noDiskInfo(n));
            t.MakeDir("Classes/DataTypes").Merge(get("Storage3.2", "Classes/DataTypes"));
            t.MakeDir("C").Merge(get("Storage3.2", "C"));
            t.MakeDir("Prefs/Env-Archive/Sys").Merge(get("Storage3.2", "DefIcons"), n => n.Name.EndsWith(".info", StringComparison.OrdinalIgnoreCase));
            t.MakeDir("Prefs/Presets/Pointers").Merge(get("Storage3.2", "Presets/Pointers"));
            t.MakeDir("Storage/Monitors").Merge(get("Storage3.2", "Monitors"));
            t.MakeDir("Storage/DOSDrivers").Merge(get("Storage3.2", "DOSDrivers"));
            t.MakeDir("Storage/Printers").Merge(get("Storage3.2", "Printers"));
            t.MakeDir("Storage/Keymaps").Merge(get("Storage3.2", "Keymaps"), n => !Is(n, "d") && !Is(n, "d.info"));
            t.MakeDir("WBStartup").Merge(get("Storage3.2", "WBStartup"));
            t.MakeDir("Prefs/Env-Archive").Put(get("Storage3.2", "Env-Archive/deficons.prefs"));
            t.MakeDir("Prefs/Env-Archive/Sys").Put(get("Storage3.2", "Env-Archive/Pointer.prefs"));
            t.MakeDir("Devs/Keymaps").Put(get("Storage3.2", "Keymaps/d"));
            t.MakeDir("Devs/Keymaps").Put(get("Storage3.2", "Keymaps/d.info"));
            t.MakeDir("Libs").Merge(get("Storage3.2", "Libs"));
            if (d.ContainsKey("Backdrops3.2")) t.MakeDir("Prefs/Presets/Backdrops").Merge(d["Backdrops3.2"], noDiskInfo);
            if (glowIcons)
            {
                t.Merge(d["GlowIcons3.2"], n => !Is(n, "Trashcan.info"));
            }
            else t.Put(get("Install3.2", "Update/disk.info"), "Disk.info");

            // Module nur für ältere ROMs. Die Startup-Sequence prüft beim Booten selbst, ob sie nötig sind.
            var mods = 0;
            foreach (var m in new[] { "ModulesA500_3.2.3", "ModulesA600_3.2.3", "ModulesA1200_3.2.3" })
                if (d.ContainsKey(m))
                {
                    foreach (var p in new[] { "Devs", "L", "Libs" }) t.MakeDir(p).Merge(get(m, p));
                    mods++;
                }
            if (mods == 0) log(L.T("Hinweis: keine Modul-Disketten gefunden. Die HDF braucht dann ein Kickstart 3.2.3."));

            // PAL-Monitor aktivieren
            foreach (var f in new[] { "PAL", "PAL.info" })
            {
                t.MakeDir("Devs/Monitors").Put(get2(t, "Storage/Monitors/" + f));
                t.Remove("Storage/Monitors/" + f);
            }

            // ---------- 3.2.3 ----------
            log(L.T("Installiere Update 3.2.3"));
            t.Remove("Tools/TextEditFileTypes/Default4Types");
            foreach (var disk in new[] { "Update3.2.3", "Classes3.2.3", "Extras3.2.3" })
                foreach (var dir in UpdateDirs)
                {
                    var n = d[disk].Find(dir);
                    if (n != null) t.MakeDir(dir).Merge(n, x => x.Name.EndsWith(".Z", StringComparison.OrdinalIgnoreCase), false);
                }
            t.MakeDir("Prefs/Env-Archive/Versions").Put(get("Update3.2.3", "Update/Release"));
            PutStartup(t, get("Update3.2.3", "Update/Startup-HardDrive.Z"), "Startup-Sequence");
            PutStartup(t, get("Update3.2.3", "Update/Startup-HardDrive_NOMEMFKICK.Z"), "Startup-Sequence_NOMEMFKICK");
            foreach (var f in "DAControl|DiskDoctor|Eval|Execute|List|MakeDir|Protect|SetPatch|Type".Split('|'))
                t.MakeDir("C").Put(get("DiskDoctor3.2.3", "C/" + f));
            t.MakeDir("Devs").Put(get("DiskDoctor3.2.3", "Devs/trackfile.device"));
            foreach (var lang in new[] { "DE", "EN" })
                foreach (var part in new[] { "Languages", "Catalogs", "Help" })
                {
                    var n = d["Locale3.2.3-" + lang].Find(part);
                    if (n != null) t.MakeDir("Locale/" + part).Merge(n);
                }

            // ---------- Deutsch ----------
            log(L.T("Stelle Sprache und Tastatur auf Deutsch"));
            var sys = t.MakeDir("Prefs/Env-Archive/Sys");
            sys.Put(new Node { Name = "locale.prefs", Data = LocalePrefs(get("Locale", "Countries/deutschland.country").Data) });
            sys.Put(new Node { Name = "input.prefs", Data = InputPrefs("d") });

            if (!glowIcons)
            {
                IconPos(t, "Prefs", 12, 20); IconPos(t, "Prefs/Printer", 160, 48);
                IconPos(t, "Utilities", 98, 4); IconPos(t, "Utilities/Clock", 91, 11); IconPos(t, "Utilities/MultiView", 11, 11);
                IconPos(t, "Tools", 98, 38); IconPos(t, "Tools/IconEdit", 111, 45); IconPos(t, "Tools/HDToolBox", 202, 4);
                IconPos(t, "System", 184, 4, height: 150); IconPos(t, "WBStartup", 184, 38); IconPos(t, "Devs", 270, 4);
                t.Put(get2(t, "Devs.info"), "Storage.info");
                IconPos(t, "Storage", 270, 38, 480, 77, 110, 199);
                IconPos(t, "Storage/Monitors", null, null, 156, 77, 270, 199);
                IconPos(t, "Storage/Printers", null, null, 480, 77, 107, 199);
                IconPos(t, "Expansion", 356, 20);
                IconPos(t, "Disk", null, null, 28, 39, 462, 103);
            }
            return t;
        }

        private static Node get2(Node t, string p)
        {
            var n = t.Find(p);
            if (n == null) throw new UserException(L.T("Datei fehlt nach dem Kopieren: ") + p);
            return n;
        }

        private static bool Is(Node n, string name) { return n.Name.Equals(name, StringComparison.OrdinalIgnoreCase); }

        private static void PutStartup(Node t, Node z, string name)
        {
            var latin = Encoding.GetEncoding(28591); var s = latin.GetString(LzwZ.IsPacked(z.Data) ? LzwZ.Unpack(z.Data) : z.Data);
            // Geht ARexx nicht, bleibt AmigaOS sonst hier stehen, ohne den Grund zu nennen
            s = System.Text.RegularExpressions.Regex.Replace(s, @"^[ \t]*SYS:System/RexxMast >NIL:[ \t]*(?=\r?$)", "  FailAt 21\n  SYS:System/RexxMast >T:RexxMast.txt\n  If FAIL\n    Echo \"ARexx startet nicht. Es geht gleich ohne ARexx weiter. Grund:\"\n    Type T:RexxMast.txt\n    Echo \"\"\n    Wait 8\n  EndIf\n  FailAt 10", System.Text.RegularExpressions.RegexOptions.Multiline);
            t.MakeDir("S").Put(new Node { Name = name, Data = latin.GetBytes(s), Bits = z.Bits, Date = z.Date }, name);
        }

        private static void IconPos(Node t, string icon, int? x, int? y, int? left = null, int? top = null, int? width = null, int? height = null)
        {
            var n = t.Find(icon + ".info");
            if (n == null || n.Data.Length < 86 || n.Data[0] != 0xE3 || n.Data[1] != 0x10) return;
            var b = (byte[])n.Data.Clone();
            Action<int, int> l = (o, v) => { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; };
            Action<int, int> w = (o, v) => { b[o] = (byte)(v >> 8); b[o + 1] = (byte)v; };
            if (x.HasValue) l(58, x.Value);
            if (y.HasValue) l(62, y.Value);
            if ((b[66] | b[67] | b[68] | b[69]) != 0) // DrawerData vorhanden
            {
                if (left.HasValue) w(78, left.Value);
                if (top.HasValue) w(80, top.Value);
                if (width.HasValue) w(82, width.Value);
                if (height.HasValue) w(84, height.Value);
            }
            n.Data = b;
        }

        // ---------- Voreinsteller-Dateien ----------
        private static byte[] Prefs(string chunk, byte[] body)
        {
            var m = new MemoryStream();
            Action<string> s = x => m.Write(Encoding.ASCII.GetBytes(x), 0, 4);
            Action<int> l = v => m.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }, 0, 4);
            var pad = body.Length & 1;
            s("FORM"); l(4 + 14 + 8 + body.Length + pad); s("PREF");
            s("PRHD"); l(6); m.Write(new byte[6], 0, 6);
            s(chunk); l(body.Length); m.Write(body, 0, body.Length);
            if (pad == 1) m.WriteByte(0);
            return m.ToArray();
        }

        private static byte[] LocalePrefs(byte[] country)
        {
            // CTRY-Block (struct CountryPrefs, 504 Byte) aus der Original-Länderdatei übernehmen
            int p = 12;
            while (p + 8 <= country.Length)
            {
                var id = Encoding.ASCII.GetString(country, p, 4);
                int len = country[p + 4] << 24 | country[p + 5] << 16 | country[p + 6] << 8 | country[p + 7];
                if (id == "CTRY")
                {
                    if (len != 504 || p + 8 + len > country.Length) break;
                    var b = new byte[356 + 504];
                    Encoding.ASCII.GetBytes("deutschland").CopyTo(b, 16);
                    Encoding.ASCII.GetBytes("deutsch").CopyTo(b, 48);
                    int gmt = -60; // Minuten westlich von Greenwich
                    b[348] = (byte)(gmt >> 24); b[349] = (byte)(gmt >> 16); b[350] = (byte)(gmt >> 8); b[351] = unchecked((byte)gmt);
                    Array.Copy(country, p + 8, b, 356, 504);
                    return Prefs("LCLE", b);
                }
                p += 8 + len + (len & 1);
            }
            throw new UserException(L.T("Die Datei deutschland.country auf der Locale-Diskette ist beschädigt."));
        }

        private static byte[] InputPrefs(string keymap)
        {
            var b = new byte[116];
            Encoding.ASCII.GetBytes(keymap).CopyTo(b, 0);
            Action<int, int> l = (o, v) => { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; };
            b[17] = 1;                       // Mausgeschwindigkeit normal
            l(18, 1); l(22, 500000);         // Doppelklick 1,5 s
            l(26, 0); l(30, 600000);         // Tastenwiederholung: Verzögerung
            l(34, 0); l(38, 40000);          // Tastenwiederholung: Tempo
            Encoding.ASCII.GetBytes(keymap).CopyTo(b, 48);
            return Prefs("INPT", b);
        }
    }

    /// <summary>Fehler, dessen Text der Benutzer so lesen soll.</summary>
    public class UserException : Exception { public UserException(string m) : base(m) { } }
}
