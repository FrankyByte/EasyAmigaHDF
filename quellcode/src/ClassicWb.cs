using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Hst.Amiga.FileSystems;

namespace EasyAmigaHdf
{
    /// <summary>ZIP mit Amiga-Namen und Schutzbits. Selbst gelesen, weil ZipArchive die Namen und Bits nicht sauber hergibt.</summary>
    public static class ZipFile
    {
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        static int U16(byte[] d, int p) { return d[p] | d[p + 1] << 8; }
        static long U32(byte[] d, int p) { return (uint)(d[p] | d[p + 1] << 8 | d[p + 2] << 16 | d[p + 3] << 24); }

        public static Node Read(byte[] d, Func<string, bool> want = null)
        {
            try { return ReadAll(d, want); }
            catch (Exception e) when (e is IndexOutOfRangeException || e is ArgumentException || e is OverflowException) { throw new InvalidDataException(L.T("Die ZIP-Datei ist beschädigt.")); }
        }

        static Node ReadAll(byte[] d, Func<string, bool> want)
        {
            var end = d.Length - 22;
            while (end >= 0 && U32(d, end) != 0x06054b50) end--;
            if (end < 0) throw new InvalidDataException(L.T("Die ZIP-Datei ist unvollständig."));
            var root = Node.Dir(""); var p = (int)U32(d, end + 16);
            for (var i = U16(d, end + 10); i > 0; i--)
            {
                if (U32(d, p) != 0x02014b50) throw new InvalidDataException(L.T("Die ZIP-Datei ist beschädigt."));
                int host = d[p + 5], method = U16(d, p + 10), time = U16(d, p + 12), day = U16(d, p + 14), packed = (int)U32(d, p + 20), size = (int)U32(d, p + 24);
                int nl = U16(d, p + 28), xl = U16(d, p + 30), cl = U16(d, p + 32), at = (int)U32(d, p + 42); var attr = (int)(U32(d, p + 38) >> 16);
                var name = Latin.GetString(d, p + 46, nl).Replace('\\', '/'); p += 46 + nl + xl + cl;
                var parts = name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts.Any(x => x == ".." || x.Contains(":")) || (want != null && !want(name))) continue;
                if (name.EndsWith("/")) { root.MakeDir(name); continue; }
                var from = at + 30 + U16(d, at + 26) + U16(d, at + 28);
                var b = new byte[size];
                if (method == 0) Array.Copy(d, from, b, 0, size);
                else if (method == 8)
                    using (var s = new DeflateStream(new MemoryStream(d, from, packed, false), CompressionMode.Decompress))
                        {
                        for (int n = 0, r; n < size; n += r) if ((r = s.Read(b, n, size - n)) <= 0) throw new InvalidDataException(L.T("Die ZIP-Datei ist beschädigt."));
                    }
                else throw new InvalidDataException(L.T("Unbekannte Packmethode in der ZIP-Datei."));
                var f = new Node { Name = parts[parts.Length - 1], Data = b, Date = Date(day, time) };
                if (host == 1) f.Bits = Bits(attr);
                root.MakeDir(string.Join("/", parts.Take(parts.Length - 1))).Put(f);
            }
            return root;
        }

        static DateTime Date(int day, int time)
        {
            try { return new DateTime(1980 + (day >> 9), day >> 5 & 15, day & 31, time >> 11, time >> 5 & 63, (time & 31) * 2); }
            catch (ArgumentOutOfRangeException) { return DateTime.Now; }
        }

        static ProtectionBits Bits(int a)
        {
            ProtectionBits b = 0;
            if ((a & 8) != 0) b |= ProtectionBits.Read;
            if ((a & 4) != 0) b |= ProtectionBits.Write;
            if ((a & 2) != 0) b |= ProtectionBits.Executable;
            if ((a & 1) != 0) b |= ProtectionBits.Delete;
            if ((a & 0x20) != 0) b |= ProtectionBits.Pure;
            if ((a & 0x40) != 0) b |= ProtectionBits.Script;
            return b;
        }
    }

    /// <summary>
    /// ClassicWB von Bloodwych über AmigaOS 3.2.3. Grundlage sind die Pakete von Henrik Nørfjand Stengaard für den HstWB Installer,
    /// die Schritte folgen deren Installationsskript mit den Vorgaben: ClassicWB-Aussehen, 16 bzw. 8 Farben, kein Thema.
    /// </summary>
    public static class ClassicWb
    {
        static readonly Encoding Latin = Encoding.GetEncoding(28591);

        public static readonly Package Lite = Pack("LITE", "7a2c798e21d1e28ca025c59aac5ef3764506bf6a");
        public static readonly Package K68 = Pack("68K", "e3ef44cc4be455de632c29ae03819f9c5dc93bc7");
        public static Package For(string version) { return version == "68K" ? K68 : Lite; }

        static Package Pack(string v, string commit)
        {
            var l = v.ToLowerInvariant();
            return new Package { Key = "ClassicWB_" + v, Name = "ClassicWB " + v, Files = new[] { "ClassicWB_" + v + "_v28.zip" }, DefaultUrl = "https://github.com/henrikstengaard/classicwb-" + l + "-package/archive/" + commit + ".zip", Ok = n => Inner(n) != null && n.Find("package/Patches/SystemDir/S") != null };
        }

        /// <summary>Was mit ClassicWB nicht angehakt werden darf. Wert: schon dabei (true) oder passt nicht (false).</summary>
        public static Dictionary<string, bool> Blocked(string version)
        {
            var r = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (version == null) return r;
            foreach (var k in new[] { "opus", "lha", "sysinfo", "toolsdaemon" }) r[k] = true;
            r["noclick"] = false;                     // nur für die originale Workbench, ClassicWB hat ToggleClick
            r["govd"] = false;                        // liegt über der Leiste von ClassicWB
            if (version == "68K") r["igame"] = false; // braucht einen 68020
            else r["mui"] = true;
            return r;
        }

        static Node Inner(Node repo)
        {
            var p = repo.Find("package");
            return p == null ? null : p.Children.Values.FirstOrDefault(n => !n.IsDir && Regex.IsMatch(n.Name, @"^classicwb_.*\.zip$", RegexOptions.IgnoreCase));
        }

        /// <summary>Aus dem Archiv von GitHub nur den Ordner package. Der äußere Ordner heißt je nach Version anders.</summary>
        public static Node ReadRepo(byte[] data)
        {
            var z = ZipFile.Read(data, n => n.IndexOf("/package/", StringComparison.Ordinal) > 0);
            return z.Children.Values.FirstOrDefault(n => n.IsDir && n.Find("package") != null) ?? z;
        }

        public static async Task Install(Node sys, string version, List<string> places, Action<string> log)
        {
            var repo = await For(version).Open(places, log);
            var td = await Addon.Td22.Open(places, log);
            log(L.T("Installiere ClassicWB ") + version);
            var z = ZipFile.Read(Inner(repo).Data);

            // Teile, die nicht zu AmigaOS 3.2 passen (Liste aus dem Paket)
            Drop(z, "LoadModule|LoadResource|MakeLink|SetPatch|CDFileSystem|CrossDOSFileSystem|FastFileSystem|DANSK.crossdos|INTL.crossdos|MAC.crossdos|68040.library|asl.library|Icon.Library|lowlevel.library|nonvolatile.library|realtime.library".Split('|'));
            foreach (var n in new[] { "PatchRam", "MinStack", "TagLiFE", "PatchWB", "StackAttack", "RamSnap" })
            {
                var f = z.Find("C/" + n);
                if (f != null) { z.Remove("C/" + n); z.Find("C").Put(f, n + "_disabled"); }
            }

            // ToolsDaemon 2.1a zeigt unter AmigaOS 3.2 zwar sein Menü, startet daraus aber nichts und blockiert danach die Workbench.
            // 2.2 geht, aber nur wenn MagicMenu nicht läuft. MagicMenu liegt deshalb in Storage.
            foreach (var n in new[] { "WBStartup/ToolsDaemon", "L/ToolsDaemon-Handler", "Prefs/ToolsPrefs" })
            {
                var f = z.Find(n); var p = td.Find(n.Substring(n.IndexOf('/') + 1).Replace("Handler", "handler") + ".pch");
                if (f != null) f.Data = Spatch.Apply(f.Data, p.Data);
            }

            foreach (var n in new[] { "MagicMenu", "MagicMenu.info" })
            {
                var f = z.Find("WBStartup/" + n);
                if (f != null) { z.Remove("WBStartup/" + n); sys.MakeDir("Storage/WBStartup").Put(f); }
            }

            // Symbole mit Rahmen, wie auf der Seite von ClassicWB. Der Rest von Temp ist nur für die Installation da.
            var t = z.Find("Temp");
            if (t != null)
            {
                var icons = t.Find("oldiconsd.zip");
                if (icons != null) Over(z, ZipFile.Read(icons.Data));
                foreach (var n in t.Children.Keys.Where(k => Regex.IsMatch(k, @"(\.zip|_enable|_disable)$", RegexOptions.IgnoreCase)).ToList()) t.Children.Remove(n);
            }
            var science = z.Find("T/Science"); z.Children.Remove("T");
            foreach (var n in new[] { "Startup-Sequence", "User-Startup" }) { var f = z.Find("S/" + n); if (f != null) { z.Remove("S/" + n); z.Find("S").Put(f, n + ".CWB"); } }
            if (science != null) z.Find("S").Put(science, "Startup-Sequence.CWB");
            foreach (var n in new[] { "locale.prefs", "input.prefs" }) { z.Remove("Prefs/Env-Archive/Sys/" + n); z.Remove("S/Env-Archive/Sys/" + n); } // Sprache und Tastatur bleiben deutsch
            foreach (var n in new[] { "gb", "gb.info" }) z.Remove("Devs/Keymaps/" + n);   // liegt bei AmigaOS 3.2 in Storage

            Merge(sys, z, "");
            sys.MakeDir("S").Merge(repo.Find("package/Patches/SystemDir/S"));
            var mui = repo.Find("package/Patches/mui38usr.lha");
            if (mui != null) Over(sys.MakeDir("System/MUI"), (await LhaFile.Read(mui.Data)).Find("MUI"));

            var s = Latin.GetString(sys.Find("S/Startup-Sequence").Data).Replace("\r", "");
            s = Before(s, "SetPatch", "If Exists S:BootMenu-Startup\n  Execute S:BootMenu-Startup\nEndIf\n");
            s = Before(s, "BindDrivers", "If Exists S:BootPatches-Startup\n  Execute S:BootPatches-Startup\nEndIf\n");
            sys.MakeDir("S").PutText("Startup-Sequence", s);
            AddonContext.Startup(sys, "ClassicWB", "If Exists S:WorkbenchPatches-Startup\n  Execute S:WorkbenchPatches-Startup\nEndIf\n");
        }

        /// <summary>Mit Network und Games ist die Menüleiste bei 640 Punkten voll. Software und Workbench werden deshalb ein Menü, sonst kommt man an die hinteren nicht heran.</summary>
        public static void Tighten(Node sys)
        {
            var m = sys.Find("S/ToolsDaemon.menu"); if (m == null) return;
            var t = Latin.GetString(m.Data); if (!t.Contains("TITLE Software\n") || !t.Contains("TITLE Workbench\n")) return;
            sys.Find("S").PutText("ToolsDaemon.menu", t.Replace("TITLE RUN ->\n", "TITLE RUN\n").Replace("TITLE Software\n", "TITLE WB\n").Replace("TITLE Workbench\n", "\tITEMBAR\n"));
        }

        /// <summary>Namen für Profile.ini: alle Icons wie von ClassicWB oder aufgeräumt.</summary>
        public static readonly string[] Views = { "classic", "minimal" };
        static readonly string[] Away = { "MyFiles", "Files", "Temp", "Icons", "CXHdler", "Shell", "Help", "ClearRAM", "Run" };

        /// <summary>
        /// Was auf dem Bildschirm der Workbench liegt, steht je Laufwerk in .backdrop. Minimal nimmt Zeilen heraus, das ist dasselbe wie "Zurücklegen", die Dateien bleiben.
        /// Games und Demos von ClassicWB sind leer bis auf die Beispiele. Gibt es eigene auf Work, kommen die an dieselbe Stelle.
        /// </summary>
        public static void Desktop(Node sys, Node extra, bool one, bool minimal, bool games, bool demos)
        {
            var o = sys.Find(".backdrop"); if (o == null) return;
            var l = Latin.GetString(o.Data).Replace("\r", "").Split('\n').Where(x => x != "").ToList(); Func<string, string> leaf = x => x.Substring(Math.Max(x.LastIndexOf('/'), x.LastIndexOf(':')) + 1);
            if (minimal) l.RemoveAll(x => Away.Contains(leaf(x), StringComparer.OrdinalIgnoreCase));
            var work = new List<string>(); var top = one ? extra == null ? null : extra.Find("FrankyByte") : extra;
            foreach (var n in new[] { games ? "Games" : null, demos ? "Demos" : null }.Where(x => x != null))
            {
                var at = l.FindIndex(x => x.Equals(":" + n, StringComparison.OrdinalIgnoreCase)); var i = sys.Find(n + ".info"); if (at < 0 || i == null || top == null || top.Find(n) == null) continue;
                top.Put(i, n + ".info"); if (one) l[at] = ":FrankyByte/" + n; else { l.RemoveAt(at); work.Add(":" + n); }   // das Icon samt Platz von ClassicWB
            }
            if (minimal)
            {
                // Games und Demos untereinander an den rechten Rand, da war vorher Help. Bei 640 Punkten sind im Fenster etwa 610 nutzbar
                var y = 4; foreach (var n in new[] { "Games", "Demos" }) { if (l.Contains(":" + n, StringComparer.OrdinalIgnoreCase)) Move(sys, n, 552, y); else if (top != null) Move(top, n, 552, y); y += 38; }
            }
            if (l.Count > 0) sys.PutText(".backdrop", string.Concat(l.Select(x => x + "\n"))); else sys.Remove(".backdrop"); if (work.Count > 0) extra.PutText(".backdrop", string.Concat(work.Select(x => x + "\n")));
        }

        static void Move(Node dir, string name, int x, int y)
        {
            var i = dir.Find(name + ".info"); if (i == null || i.Bytes().Length < 78 || i.Bytes()[0] != 0xE3) return;
            var d = (byte[])i.Bytes().Clone(); d[58] = d[59] = d[62] = d[63] = 0; d[60] = (byte)(x >> 8); d[61] = (byte)x; d[64] = (byte)(y >> 8); d[65] = (byte)y; dir.Put(new Node { Name = i.Name, Data = d, Bits = i.Bits, Date = i.Date, Comment = i.Comment });
        }

        static string Before(string t, string word, string ins)
        {
            var m = Regex.Match(t, @"^(?!\s*;).*\b" + word + @"\b.*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            if (!m.Success) throw new UserException(L.T("In der Startup-Sequence fehlt ") + word + L.T(". ClassicWB lässt sich so nicht einbauen."));
            return t.Insert(m.Index, ins);
        }

        static void Drop(Node d, string[] names)
        {
            foreach (var c in d.Children.Values.ToList())
                if (c.IsDir) Drop(c, names);
                else if (names.Contains(c.Name, StringComparer.OrdinalIgnoreCase)) d.Children.Remove(c.Name);
        }

        static void Over(Node to, Node from) { foreach (var c in from.Children.Values) if (c.IsDir) Over(to.MakeDir(c.Name), c); else to.Put(c); }

        /// <summary>AmigaOS 3.2.3 behält seine Programme. Von ClassicWB kommen Neues, die Icons, S: und die Voreinstellungen.</summary>
        static void Merge(Node to, Node from, string path)
        {
            foreach (var c in from.Children.Values)
            {
                if (c.IsDir) { Merge(to.MakeDir(c.Name), c, path + c.Name + "/"); continue; }
                Node old;
                var os = to.Children.TryGetValue(c.Name, out old);
                var icon = c.Name.EndsWith(".info", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(path, "^(C|Classes|L|Devs|Libs|Storage)/", RegexOptions.IgnoreCase);
                var prefs = Regex.IsMatch(path, "^(S|Prefs/Env-Archive)/", RegexOptions.IgnoreCase);
                if (!os || icon || prefs) to.Put(c);
            }
        }
    }
}
