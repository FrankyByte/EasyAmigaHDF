using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Hst.Amiga.FileSystems;
using Hst.Compression.Lha;

namespace EasyTangHdf
{
    /// <summary>Archive aus dem Netz: WHDLoad, RTB-Dateien, LHA. Erst auf dem PC suchen, sonst laden.</summary>
    public class Package
    {
        public string Name, Url, Must;      // Must: Datei, die im Archiv sein muss
        public string[] Files;              // mögliche Dateinamen auf dem PC

        public static readonly Package Whd = new Package { Name = "WHDLoad", Files = new[] { "WHDLoad_usr.lha", "Whdload_usr.lha" }, Url = "http://whdload.de/whdload/WHDLoad_usr.lha", Must = "WHDLoad/C/WHDLoad" };
        public static readonly Package Rtb = new Package { Name = "RTB-Dateien", Files = new[] { "skick346.lha" }, Url = "https://aminet.net/util/boot/skick346.lha", Must = "Kickstarts/kick34005.A500.RTB" };
        public static readonly Package Lha = new Package { Name = "LHA", Files = new[] { "lha_68k.lha", "lha_40.lha" }, Url = "https://aminet.net/util/arc/lha_68k.lha", Must = null };

        public static string Cache { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasyTangHDF", "Pakete"); } }

        public string FindLocal(IEnumerable<string> folders)
        {
            foreach (var d in folders)
                foreach (var f in Files)
                {
                    try { var p = Path.Combine(d, f); if (File.Exists(p)) return p; }
                    catch (ArgumentException) { }
                }
            return null;
        }

        /// <summary>Wo die Archive gesucht werden: im gewählten Tools-Ordner, dann neben der EXE, dann frühere Downloads.</summary>
        public static List<string> Places(string tools)
        {
            var l = new List<string>();
            if (!string.IsNullOrWhiteSpace(tools)) l.Add(tools);
            l.Add(AppDomain.CurrentDomain.BaseDirectory); l.Add(Cache);
            return l;
        }

        public async Task<Node> Open(List<string> places, Action<string> log)
        {
            var f = FindLocal(places);
            if (f != null)
            {
                try { var n = await Read(f); log(Name + ": " + f); return n; }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is UserException) { log(Name + ": " + f + " ist beschädigt, lade neu."); }
            }
            log(Name + ": lade " + Url);
            var to = Path.Combine(Cache, Files[0]);
            try
            {
                Directory.CreateDirectory(Cache);
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var w = new WebClient())
                {
                    w.Headers.Add("User-Agent", "EasyTangHDF");
                    await w.DownloadFileTaskAsync(new Uri(Url), to + ".neu");
                }
                var n = await Read(to + ".neu");
                if (File.Exists(to)) File.Delete(to);
                File.Move(to + ".neu", to);
                return n;
            }
            catch (Exception e) when (e is WebException || e is IOException || e is UserException || e is InvalidDataException || e is UnauthorizedAccessException)
            {
                try { File.Delete(to + ".neu"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw new UserException(Name + " ließ sich nicht laden (" + e.Message + ").\n\nLade die Datei selbst herunter und lege sie in den Tools-Ordner:\n" + Url);
            }
        }

        private async Task<Node> Read(string file)
        {
            var root = await LhaFile.Read(File.ReadAllBytes(file));
            if (Must != null && root.Find(Must) == null) throw new UserException("Im Archiv fehlt " + Must);
            if (Must == null && LhaBinary(root) == null) throw new UserException("Im Archiv ist kein LhA-Programm");
            return root;
        }

        public static Node LhaBinary(Node a) { return a.Find("lha_68k") ?? a.Find("Lha"); }
    }

    public static class LhaFile
    {
        public static async Task<Node> Read(byte[] data)
        {
            var root = Node.Dir("");
            using (var a = new LhaArchive(new MemoryStream(data, false)))
                foreach (var e in (await a.EntriesAsync()).ToList())
                {
                    var p = e.Name.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length == 0 || p.Any(x => x == ".." || x.Contains(":"))) continue;
                    if (e.Method == LhaMethod.Lhd || e.Name.EndsWith("\\")) { root.MakeDir(string.Join("/", p)); continue; }
                    var m = new MemoryStream();
                    await a.ExtractAsync(e, m);
                    root.MakeDir(string.Join("/", p.Take(p.Length - 1))).Put(new Node { Name = p[p.Length - 1], Data = m.ToArray(), Date = e.Date.Year < 1978 ? DateTime.Now : e.Date });
                }
            return root;
        }
    }

    /// <summary>Kickstart-ROMs erkennen und so benennen, wie WHDLoad sie in DEVS:Kickstarts erwartet.</summary>
    public class KickRom
    {
        public string WhdName, Label, Path; public byte[] Data;

        private static readonly string[,] Known = {
            { "82a21c1890cae844b3df741f2762d48d", "kick34005.A500", "1.3" },
            { "85ad74194e87c08904327de1a9443b7a", "kick33180.A500", "1.2" },
            { "e40a5dfb3d017ba8779faba30cbd1c8e", "kick40063.A600", "3.1 A600" },
            { "646773759326fbac3b2311fd8c8793ee", "kick40068.A1200", "3.1 A1200" },
            { "9bdedde6a4f33555b4a270c8ca53297d", "kick40068.A4000", "3.1 A4000" },
            { "dc10d7bdd1b6f450773dfb558477c230", "kick37175.A500", "2.04" },
            { "b7cc148386aa631136f510cd29e42fc3", "kick39106.A1200", "3.0 A1200" },
            { "1fa1f93d3d7b51271dd1356b8b2b45a9", "kick31034.A1000", "1.0" } };

        public static List<KickRom> Scan(string folder)
        {
            var r = new List<KickRom>(); var files = new List<string>(); var n = 5000;
            Collect(folder, 5, files, ref n);
            var keys = files.Where(f => System.IO.Path.GetFileName(f).Equals("rom.key", StringComparison.OrdinalIgnoreCase)).ToList();
            byte[] key = keys.Count > 0 ? Load(keys[0]) : null;
            foreach (var f in files)
            {
                var b = Load(f); if (b == null) continue;
                b = Normalize(b, key); if (b == null) continue;
                string md5; using (var m = MD5.Create()) md5 = BitConverter.ToString(m.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
                for (var i = 0; i < Known.GetLength(0); i++)
                    if (Known[i, 0] == md5 && r.All(x => x.WhdName != Known[i, 1])) r.Add(new KickRom { WhdName = Known[i, 1], Label = Known[i, 2], Path = f, Data = b });
            }
            // Schon passend benannte Dateien übernehmen, auch wenn die Prüfsumme unbekannt ist
            foreach (var f in files)
            {
                var name = System.IO.Path.GetFileName(f);
                for (var i = 0; i < Known.GetLength(0); i++)
                    if (name.Equals(Known[i, 1], StringComparison.OrdinalIgnoreCase) && r.All(x => x.WhdName != Known[i, 1]))
                    { var b = Load(f); if (b != null) r.Add(new KickRom { WhdName = Known[i, 1], Label = Known[i, 2], Path = f, Data = b }); }
            }
            return r.OrderBy(x => x.Label, StringComparer.Ordinal).ToList();
        }

        private static byte[] Load(string f)
        {
            try { return File.ReadAllBytes(f); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static byte[] Normalize(byte[] b, byte[] key)
        {
            const string tag = "AMIROMTYPE1"; // verschlüsselte ROMs von Cloanto, dazu gehört rom.key
            if (b.Length > 11 && Encoding.ASCII.GetString(b, 0, 11) == tag)
            {
                if (key == null || key.Length == 0) return null;
                var o = new byte[b.Length - 11];
                for (var i = 0; i < o.Length; i++) o[i] = (byte)(b[i + 11] ^ key[i % key.Length]);
                b = o;
            }
            if (b.Length == 524288) // 1.2/1.3 doppelt gebrannt
            {
                var same = true;
                for (var i = 0; i < 262144 && same; i++) same = b[i] == b[i + 262144];
                if (same) b = b.Take(262144).ToArray();
            }
            return b;
        }

        private static void Collect(string d, int depth, List<string> l, ref int n)
        {
            try
            {
                foreach (var f in Directory.GetFiles(d))
                {
                    if (n-- <= 0) return;
                    var s = new FileInfo(f).Length;
                    if (s == 262144 || s == 524288 || s == 262155 || s == 524299 || (s > 0 && s < 65536 && f.EndsWith("rom.key", StringComparison.OrdinalIgnoreCase))) l.Add(f);
                }
                if (depth > 0) foreach (var x in Directory.GetDirectories(d)) Collect(x, depth - 1, l, ref n);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

    }

    public static class Extras
    {
        public static async Task InstallLha(Node sys, List<string> places, Action<string> log)
        {
            var a = await Package.Lha.Open(places, log);
            sys.MakeDir("C").Put(Package.LhaBinary(a), "LhA");
            log("  LhA liegt in C:, Aufruf in der Shell: lha x archiv.lha");
        }

        public static async Task InstallWhdload(Node sys, string kickFolder, List<string> places, Action<string> log)
        {
            var w = await Package.Whd.Open(places, log);
            var rtb = await Package.Rtb.Open(places, log);
            sys.MakeDir("C").Merge(w.Find("WHDLoad/C"));
            var s = w.Find("WHDLoad/S");
            if (s != null) sys.MakeDir("S").Merge(s);
            var k = sys.MakeDir("Devs/Kickstarts");
            k.Merge(rtb.Find("Kickstarts"), n => n.Name.StartsWith("kick", StringComparison.OrdinalIgnoreCase) && n.Name.IndexOf("BETA", StringComparison.OrdinalIgnoreCase) < 0);
            var roms = string.IsNullOrEmpty(kickFolder) ? new List<KickRom>() : KickRom.Scan(kickFolder);
            foreach (var r in roms) { k.Put(new Node { Name = r.WhdName, Data = r.Data }); log("  Kickstart " + r.Label + " als " + r.WhdName); }
            if (roms.All(r => r.WhdName != "kick34005.A500")) log("  Hinweis: Kickstart 1.3 fehlt. Viele Spiele starten ohne nicht.");
        }
    }
}
