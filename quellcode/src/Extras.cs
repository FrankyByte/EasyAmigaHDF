using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Hst.Amiga.FileSystems;
using Hst.Compression.Lha;

namespace EasyAmigaHdf
{
    /// <summary>Archive aus dem Netz: WHDLoad, RTB-Dateien, LHA. Erst auf dem PC suchen, sonst laden.</summary>
    public class Package
    {
        public string Key;                  // Name in Downloads.ini
        public string DefaultUrl, Custom;   // Custom: abweichende Adresse aus Downloads.ini
        public string Url { get { return Custom ?? DefaultUrl; } }

        public string Name, Must;      // Must: Datei, die im Archiv sein muss
        public Func<Node, bool> Ok;         // oder eine eigene Prüfung
        public string[] Files;              // mögliche Dateinamen auf dem PC

        public bool Raw;   // einzelne Datei ohne Archiv
        public bool Zip;   // normales ZIP, kein ClassicWB-Paket
        public static readonly Package Whd = new Package { Key = "WHDLoad", Name = "WHDLoad", Files = new[] { "WHDLoad_usr.lha", "Whdload_usr.lha" }, DefaultUrl = "http://whdload.de/whdload/WHDLoad_usr.lha", Must = "WHDLoad/C/WHDLoad" };
        public static readonly Package Rtb = new Package { Key = "Kickstart_RTB", Name = L.T("RTB-Dateien"), Files = new[] { "skick346.lha" }, DefaultUrl = "https://aminet.net/util/boot/skick346.lha", Must = "Kickstarts/kick34005.A500.RTB" };
        public static readonly Package Lha = new Package { Key = "LHA", Name = "LHA", Files = new[] { "lha_68k.lha", "lha_40.lha" }, DefaultUrl = "https://aminet.net/util/arc/lha_68k.lha", Must = null };

        // Ohne 68030/68040/68060.library hält die Startup-Sequence von AmigaOS 3.2 mit solchen Prozessoren an
        public static readonly Package CpuLibs = new Package { Key = "CPU_LIBS", Name = L.T("CPU-Bibliotheken (68030, 68040, 68060)"), Files = new[] { "Mu680x0Libs.lha" }, DefaultUrl = "https://aminet.net/util/sys/Mu680x0Libs.lha", Must = null };

        // Directory Opus: 4.16 aus dem Aminet ist die Grundlage, 4.17 liefert neuere Programmdateien und darf fehlen
        public static readonly Package Opus = new Package { Key = "DirectoryOpus", Name = "Directory Opus", Files = new[] { "DOpus416JRbin.lha" }, DefaultUrl = "https://aminet.net/util/dopus/DOpus416JRbin.lha", Ok = n => EasyAmigaHdf.Opus.IsBase(n) };
        public static readonly Package OpusNew = new Package { Key = "DirectoryOpus417", Name = "Directory Opus 4.17", Files = new[] { "DOpus417pre21.lzx" }, DefaultUrl = "http://dopus.free.fr/betas/DOpus417pre21.lzx", Ok = n => EasyAmigaHdf.Opus.IsUpdate(n), Optional = true };
        public bool Optional;               // ohne geht es auch, dann nur kurz versuchen

        /// <summary>Archive, die das Tool selbst kennt. Alles andere im Tools-Ordner sind eigene Extras.</summary>
        public static bool IsKnown(string file)
        {
            return All.Any(p => p.Names.Contains(file, StringComparer.OrdinalIgnoreCase)) || Regex.IsMatch(file, @"^(DOpus41\d|WHDLoad_|skick\d|lha_|mui38usr|MCC_|igame|SysInfo|ToolsDaemon2|Reqtools|CopyIcon44|GoVD|WBRun_fix|additem|Roadshow).*\.(lha|lzx)$", RegexOptions.IgnoreCase);
        }

        public static IEnumerable<Package> All { get { return new[] { ClassicWb.Lite, ClassicWb.K68, Opus, OpusNew, Whd, Rtb, Lha, CpuLibs, SpieleDb.Source, Emu68.Classic26, Emu68.Lite26, Emu68.Pi5, Emu68.Classic, Emu68.Lite }.Concat(Addon.All.SelectMany(a => a.Packages)).Distinct(); } }

        /// <summary>Dateinamen, unter denen das Archiv auf dem PC liegen kann. Bei eigener Adresse zählt nur deren Name, sonst käme die alte Version wieder.</summary>
        public string[] Names
        {
            get
            {
                if (Custom == null) return Files;
                Uri u; var n = "";
                if (Uri.TryCreate(Custom, UriKind.Absolute, out u)) n = Path.GetFileName(Uri.UnescapeDataString(u.AbsolutePath));
                if (Regex.IsMatch(n, @"^[^\\/:*?""<>|]+\.(lha|lzx|zip)$", RegexOptions.IgnoreCase) && Path.GetExtension(n).Equals(".zip", StringComparison.OrdinalIgnoreCase) == Files[0].EndsWith(".zip")) return new[] { n };
                uint h = 2166136261; foreach (var c in Custom) h = unchecked((h ^ c) * 16777619);
                return new[] { Key + "-" + h.ToString("x8") + Path.GetExtension(Files[0]) };
            }
        }

        static string cache; static readonly object cacheLock = new object();

        /// <summary>Ordner Pakete neben der EXE. Bis 2.9 lag er im Benutzerordner, von dort zieht er einmal um. Geht das Schreiben neben der EXE nicht, bleibt es beim Benutzerordner.</summary>
        public static string Cache
        {
            get
            {
                lock (cacheLock)
                {
                    if (cache != null) return cache;
                    var old = Path.Combine(Ini.UserDir, "Pakete"); var here = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pakete");
                    try { Directory.CreateDirectory(here); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    if (!Directory.Exists(here) || !Ini.CanWrite(here)) return cache = old;
                    try
                    {
                        if (Directory.Exists(old))
                        {
                            foreach (var f in Directory.GetFiles(old))
                                try { var t = Path.Combine(here, Path.GetFileName(f)); if (!File.Exists(t)) File.Move(f, t); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                            if (Directory.GetFileSystemEntries(old).Length == 0) Directory.Delete(old);
                        }
                    }
                    catch (IOException) { } catch (UnauthorizedAccessException) { }
                    return cache = here;
                }
            }
        }

        public string FindLocal(IEnumerable<string> folders)
        {
            foreach (var d in folders)
                foreach (var f in Names)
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
            l.Add(AppDomain.CurrentDomain.BaseDirectory); l.Add(Cache); l.Add(Path.Combine(Ini.UserDir, "Pakete"));
            return l;
        }

        public async Task<Node> Open(List<string> places, Action<string> log)
        {
            var f = FindLocal(places);
            if (f != null)
            {
                try { var n = await Read(f); log(Name + ": " + f); return n; }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is UserException) { log(Name + ": " + f + L.T(" ist beschädigt, lade neu.")); }
            }
            log(Name + L.T(": lade ") + Url);
            Uri uri;
            if (!Uri.TryCreate(Url, UriKind.Absolute, out uri) || !(uri.Scheme == "http" || uri.Scheme == "https" || uri.Scheme == "ftp"))
                throw new UserException(L.T("Die Adresse für ") + Name + L.T(" stimmt nicht:\n") + Url + L.T("\n\nSie muss mit http:// oder https:// anfangen. Ändern kannst du sie in:\n") + Downloads.FilePath);
            var to = Path.Combine(Cache, Names[0]);
            var part = new Part(); try { File.Delete(to + ".neu"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            for (var go = 1; ; go++)
            {
                var whole = false; // Datei kam vollständig an, dann hilft ein neuer Versuch nicht
                try
                {
                    Directory.CreateDirectory(Cache);
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    var got = await Task.Run(() => Fetch(uri, to + ".neu", part, log)); whole = part.Total >= 0;
                    log(L.T("  geladen, ") + SizeText(got));
                    var n = await Read(to + ".neu");
                    if (File.Exists(to)) File.Delete(to);
                    File.Move(to + ".neu", to);
                    return n;
                }
                catch (Exception e) when (e is WebException || e is IOException || e is UserException || e is InvalidDataException || e is UnauthorizedAccessException)
                {
                    var web = e as WebException; var gone = web != null && web.Response is HttpWebResponse && (int)((HttpWebResponse)web.Response).StatusCode / 100 == 4;
                    if (part.New > 0) go = 1;   // es kam etwas an, also dranbleiben
                    var again = !Optional && go < 4 && !whole && !gone && !(e is UnauthorizedAccessException);
                    if (!again) try { File.Delete(to + ".neu"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    if (Optional) { log(L.T("  nicht erreichbar, geht auch ohne")); return null; }
                    if (again) { log(L.T("  Verbindung gestört (") + e.Message + ")" + (part.Have > 0 ? L.T(", mache bei ") + SizeText(part.Have) + L.T(" weiter") : L.T(", Versuch ") + (go + 1))); await Task.Delay(1000 * go, Cancel); continue; }
                    throw new UserException(Name + L.T(" ließ sich nicht laden (") + e.Message + L.T(").\n\nAdresse: ") + Url + L.T("\n\nHat sich die Adresse geändert, trage unter \"Adressen ...\" die neue ein (") + Key + L.T("). Du kannst die Datei auch im Browser laden und als ") + Names[0] + L.T(" in diesen Ordner legen:\n") + Cache);
                }
            }
        }

        public static CancellationToken Cancel;   // beim Erstellen der HDF gesetzt
        class Part { public long Have, New, Total = -1; public string Tag; }

        /// <summary>Lädt eine Datei. Kam sie beim letzten Versuch nur zum Teil an, holt er den Rest. Bricht ab, wenn 30 Sekunden lang nichts kommt.</summary>
        long Fetch(Uri uri, string file, Part p, Action<string> log)
        {
            p.New = 0; p.Have = File.Exists(file) ? new FileInfo(file).Length : 0; var end = DateTime.UtcNow.AddSeconds(25);
            var q = WebRequest.Create(uri); q.Timeout = 30000; var h = q as HttpWebRequest;
            if (h != null) { h.UserAgent = "EasyAmigaHDF"; h.ReadWriteTimeout = 30000; if (p.Have > 0 && p.Tag != null) { h.AddRange(p.Have); h.Headers["If-Range"] = p.Tag; } }
            using (var a = q.GetResponse())
            {
                var w = a as HttpWebResponse; var more = w != null && w.StatusCode == HttpStatusCode.PartialContent; if (!more) p.Have = 0;
                if (w != null && !more) { p.Tag = w.Headers["ETag"]; if (p.Tag != null && p.Tag.StartsWith("W/")) p.Tag = null; }
                if (a.ContentLength >= 0) p.Total = p.Have + a.ContentLength; else if (!more) p.Total = -1;
                long step = Zip ? 1 : 5, told = p.Have / 1048576 + step; var b = new byte[65536];
                using (var i = a.GetResponseStream()) using (var o = new FileStream(file, more ? System.IO.FileMode.Append : System.IO.FileMode.Create, FileAccess.Write))
                    for (int n; (n = i.Read(b, 0, b.Length)) > 0;)
                    {
                        Cancel.ThrowIfCancellationRequested(); o.Write(b, 0, n); p.Have += n; p.New += n;
                        if (Optional && DateTime.UtcNow > end) throw new IOException(L.T("zu langsam"));
                        if (p.Have / 1048576 >= told) { told = p.Have / 1048576 + step; log("  " + p.Have / 1048576 + (p.Total > 0 ? L.T(" von ") + (p.Total / 1048576.0).ToString("0.0") : "") + " MB"); }
                    }
            }
            if (p.Total >= 0 && p.Have != p.Total) throw new IOException(L.T("nur ") + p.Have / 1024 + L.T(" von ") + p.Total / 1024 + L.T(" KB angekommen"));
            return p.Have;
        }

        public static string SizeText(long n) { return n >= 1048576 ? (n / 1048576.0).ToString("0.0") + " MB" : n >= 1024 ? n / 1024 + " KB" : n + " Byte"; }

        static Node Single(string file) { var n = Node.Dir(""); n.Put(new Node { Name = Path.GetFileName(file).Replace(".neu", ""), Data = File.ReadAllBytes(file) }); return n; }

        private async Task<Node> Read(string file)
        {
            var root = Raw ? Single(file) : Zip ? ZipFile.Read(File.ReadAllBytes(file)) : Files[0].EndsWith(".zip") ? ClassicWb.ReadRepo(File.ReadAllBytes(file)) : file.EndsWith(".lzx", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".lzx.neu", StringComparison.OrdinalIgnoreCase) ? await EasyAmigaHdf.Opus.ReadLzx(File.ReadAllBytes(file)) : await LhaFile.Read(File.ReadAllBytes(file));
            if (Ok != null) { if (!Ok(root)) throw new UserException(L.T("Im Archiv fehlen Dateien")); return root; }
            if (Must != null && root.Find(Must) == null) throw new UserException(L.T("Im Archiv fehlt ") + Must);
            if (this == CpuLibs) { if (Extras.Libs(root) == null) throw new UserException(L.T("Im Archiv fehlt die 68030.library")); return root; }
            if (Must == null && LhaBinary(root) == null) throw new UserException(L.T("Im Archiv ist kein LhA-Programm"));
            return root;
        }

        public static Node LhaBinary(Node a) { return a.Find("lha_68k") ?? a.Find("Lha"); }
    }

    public static class LhaFile
    {
        /// <summary>want: welche Dateien wirklich entpackt werden, die übrigen bleiben leer.</summary>
        public static Task<Node> Read(byte[] data) { return Read(new MemoryStream(data, false), n => true); }
        public static async Task<Node> Read(Stream data, Func<string, bool> want)
        {
            var root = Node.Dir("");
            using (var a = new LhaArchive(data, new LhaOptions { Encoding = Encoding.GetEncoding(28591) }))
                foreach (var e in (await a.EntriesAsync()).ToList())
                {
                    // LhA am Amiga hängt den Dateikommentar hinter einem Nullzeichen an den Namen
                    var z = e.Name.IndexOf('\0'); var name = z < 0 ? e.Name : e.Name.Substring(0, z); var note = z < 0 ? "" : e.Name.Substring(z + 1).Trim('\0');
                    var p = name.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length == 0 || p.Any(x => x == ".." || x.Contains(":"))) continue;
                    if (e.Method == LhaMethod.Lhd || name.EndsWith("\\")) { root.MakeDir(string.Join("/", p)); continue; }
                    var m = new MemoryStream();
                    if (want(p[p.Length - 1])) await a.ExtractAsync(e, m);
                    root.MakeDir(string.Join("/", p.Take(p.Length - 1))).Put(new Node { Name = p[p.Length - 1], Data = m.ToArray(), Date = e.Date.Year < 1978 ? DateTime.Now : e.Date, Comment = note.Length > 79 ? note.Substring(0, 79) : note });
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

        internal static byte[] Normalize(byte[] b, byte[] key)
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
            log(L.T("  LhA liegt in C:, Aufruf in der Shell: lha x archiv.lha"));
        }

        public static async Task InstallCpuLibs(Node sys, List<string> places, Action<string> log)
        {
            var a = await Package.CpuLibs.Open(places, log);
            var l = Libs(a);
            sys.MakeDir("Libs").Merge(l, n => n.IsDir ? false : n.Name.EndsWith(".library", StringComparison.OrdinalIgnoreCase));
            log(L.T("  CPU-Bibliotheken für Turbokarten liegen in Libs"));
        }

        internal static Node Libs(Node n)
        {
            if (n.Children.Keys.Any(k => k.Equals("68030.library", StringComparison.OrdinalIgnoreCase))) return n;
            return n.Children.Values.Where(c => c.IsDir).Select(Libs).FirstOrDefault(x => x != null);
        }

        public static readonly string[] QuitNames = { L.T("wie im Spiel vorgesehen"), "F8", "F10", "ESC", "Help", L.T("* (Ziffernblock)"), L.T("PrtSc (dieselbe Taste wie *)") }, QuitValues = { "spiel", "f8", "f10", "esc", "help", "stern", "prtsc" };
        public static readonly int[] QuitCodes = { 0, 0x57, 0x59, 0x45, 0x5F, 0x5D, 0x5D };

        /// <summary>Taste zum Beenden und Schublade für die Spielstände in S:WHDLoad.prefs, dazu das Programm, mit dem man beides am Amiga ändert.</summary>
        public static void WhdPrefs(Node sys, int quit, string save, Action<string> log)
        {
            if (sys.Find("C/WHDLoad") == null) return;
            foreach (var f in new[] { "WHDPrefs", "WHDPrefs.info" }) sys.MakeDir("Prefs").Put(new Node { Name = f, Data = HdfBuilder.Resource(f) });
            if (quit > 0) { Option(sys, "QuitKey", "$" + quit.ToString("x2")); log(L.T("  WHDLoad: Beenden mit ") + QuitNames[Array.IndexOf(QuitCodes, quit)]); }
            if (save != "") { Option(sys, "SavePath", save); log(L.T("  WHDLoad: Spielstände nach ") + save); }
        }

        /// <summary>
        /// Bei Franky war die Tastatur mit ClassicWB trotz input.prefs amerikanisch. EasyKeymap stellt am Ende der User-Startup ein, was in den Voreinstellungen steht, und sieht nach 10 Sekunden noch einmal nach, falls IPrefs später kommt.
        /// </summary>
        public static void Keymap(Node sys)
        {
            sys.MakeDir("C").Put(new Node { Name = "EasyKeymap", Data = HdfBuilder.Resource("EasyKeymap") });
            AddonContext.Startup(sys, "Tastatur", "C:EasyKeymap >NIL:\nRun >NIL: <NIL: C:EasyKeymap 10\n");
        }

        /// <summary>EasyAddGames kopiert am Amiga neue Spiele auf die Platte und trägt sie in iGame und AGLaunch ein.</summary>
        public static bool AddGames(Node sys) { return sys != null && sys.Find("C/WHDLoad") != null && (sys.Find("Programs/iGame/iGame") != null || AgLaunch.In(sys)); }
        public static void InstallAddGames(Node sys, SpieleDb db, Action<string> log)
        {
            if (sys.Find("Programs.info") == null) { var t = sys.Find("Tools.info"); if (t != null) { sys.Put(t, "Programs.info"); AddonContext.FreePosition(sys.Find("Programs.info")); } }
            var p = sys.MakeDir("Programs"); var d = p.MakeDir("EasyAddGames"); AddonContext.Icon(sys, p, "EasyAddGames");
            foreach (var f in new[] { "EasyAddGames", "EasyAddGames.info" }) d.Put(new Node { Name = f, Data = HdfBuilder.Resource(f) });
            if (db != null) d.Put(new Node { Name = "Spiele.db", Data = db.Small() });
            log(L.T("EasyAddGames ist dabei, damit kommen neue Spiele am Amiga in die Listen"));
        }

        static void Option(Node sys, string key, string value)
        {
            var s = sys.MakeDir("S"); var o = s.Find("WHDLoad.prefs"); var t = o == null ? "" : Encoding.GetEncoding(28591).GetString(o.Bytes()); var z = key + "=" + value;
            // eine eingeschaltete Zeile geht vor, sonst das Beispiel hinter dem Strichpunkt nehmen
            foreach (var p in new[] { "", ";[ \\t]*" })
            {
                var r = new Regex(@"^[ \t]*" + p + key + @"[ \t]*=[^\r\n]*", RegexOptions.Multiline | RegexOptions.IgnoreCase); if (!r.IsMatch(t)) continue;
                s.PutText("WHDLoad.prefs", r.Replace(t, z.Replace("$", "$$"), 1)); return;
            }
            s.PutText("WHDLoad.prefs", t + (t == "" || t.EndsWith("\n") ? "" : "\n") + z + "\n");
        }

        /// <summary>null: in Ordnung.</summary>
        public static string CheckSave(string p) { return p == "" || Regex.IsMatch(p, @"^[^:/;""]+:[^:;""]*[^:;""/ ]$") && p.Length < 190 && p.All(c => c >= 32 && c < 256) ? null : L.T("Die Schublade für die Spielstände stimmt nicht: ") + p + L.T("\n\nSie braucht ein Laufwerk und einen Namen, zum Beispiel DH1:WHDSaves."); }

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
            foreach (var r in roms) { k.Put(new Node { Name = r.WhdName, Data = r.Data }); log("  Kickstart " + r.Label + L.T(" als ") + r.WhdName); }
            if (roms.All(r => r.WhdName != "kick34005.A500")) log(L.T("  Hinweis: Kickstart 1.3 fehlt. Viele Spiele starten ohne nicht."));
        }
    }
}
