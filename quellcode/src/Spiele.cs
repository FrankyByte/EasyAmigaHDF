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
    /// <summary>Spiele vom PC nach Work:Games, Archive werden dabei entpackt. Dazu die fertige Liste für iGame.</summary>
    public class Spiele
    {
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        static readonly Regex Archive = new Regex(@"\.(lha|lzh|lzx|zip)$", RegexOptions.IgnoreCase);

        public Action<string> Log = s => { };
        public CancellationToken Cancel = CancellationToken.None;
        public int Known, Like, Mine;   // in der Datenbank gefunden, davon über ähnliche Namen, vom Nutzer zugeordnet
        public SpieleEigene Own; SpieleDb.Game last; string lang; public bool Langs;   // lang: Sprache laut Datenbank, die braucht nur die Vorschau
        readonly Dictionary<Node, string> from = new Dictionary<Node, string>();   // Schublade aus welchem Archiv
        public int Unpacked, Bad, Skipped, Clipped;
        FileStream blob; string blobPath; long bytes, limit;

        readonly Dictionary<Node, string> owner = new Dictionary<Node, string>();   // wie from, auch bei mehreren Schubladen im Archiv. Nur für die Favoriten
        List<Entry> found = new List<Entry>();

        class Entry { public string Title, Genre = "Unknown", Path, File, Chipset = ""; public int Year, Players, Instance; public bool Fav, Demo; public Node Dir; }

        /// <summary>Kurzer Blick in den Ordner, für die Anzeige im Fenster.</summary>
        public static string Info(string folder)
        {
            int a = 0, s = 0, n = 200000; Look(new DirectoryInfo(folder), 0, ref a, ref s, ref n);
            return a == 0 && s == 0 ? L.T("Darin sind keine WHDLoad-Spiele, weder als Archiv noch entpackt.") : L.T("Gefunden: ") + (a > 0 ? a + (a == 1 ? L.T(" Archiv") : L.T(" Archive")) : "") + (a > 0 && s > 0 ? L.T(" und ") : "") + (s > 0 ? s + (s == 1 ? L.T(" entpacktes Spiel") : L.T(" entpackte Spiele")) : "") + ".";
        }

        static void Look(DirectoryInfo d, int depth, ref int arch, ref int games, ref int budget)
        {
            if (depth > 12 || budget <= 0) return;
            FileSystemInfo[] l; try { l = d.GetFileSystemInfos(); } catch (IOException) { return; } catch (UnauthorizedAccessException) { return; }
            budget -= l.Length;
            if (l.Any(IsSlave)) { games++; return; }
            arch += l.Count(x => x is FileInfo && Archive.IsMatch(x.Name));
            foreach (var x in l.OfType<DirectoryInfo>().Where(q => (q.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) == 0)) Look(x, depth + 1, ref arch, ref games, ref budget);
        }

        static bool IsSlave(FileSystemInfo f) { return f is FileInfo && IsSlave(f.Name); }
        static bool IsSlave(string s) { return s.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0; }

        /// <summary>Liest den Ordner nach to. Entpacktes landet hintereinander in tmp, damit auch große Sammlungen nicht in den Speicher müssen.</summary>
        public async Task Read(string folder, Node to, string tmp, long maxBytes)
        {
            blobPath = tmp; limit = maxBytes;
            using (blob = new FileStream(tmp, System.IO.FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20)) await Dir(new DirectoryInfo(folder), to, 0, false);
        }

        async Task Dir(DirectoryInfo di, Node dir, int depth, bool game)
        {
            var l = di.GetFileSystemInfos().Where(e => (e.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) == 0).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            game |= l.Any(IsSlave);   // im Ordner eines Spiels bleibt alles, wie es ist
            // Erst die Ordner und Dateien, dann die Archive: So behalten entpackte Spiele ihren Namen
            foreach (var e in l.Where(x => !IsArchive(x, game)))
            {
                Cancel.ThrowIfCancellationRequested();
                if (!Good(e.Name) || depth > 30 || dir.Children.ContainsKey(e.Name)) { Skipped++; continue; }
                var n = new Node { Name = e.Name, Date = e.LastWriteTime.Year < 1978 ? DateTime.Now : e.LastWriteTime }; dir.Children[e.Name] = n;
                var sub = e as DirectoryInfo;
                if (sub != null) { n.IsDir = true; await Dir(sub, n, depth + 1, game); }
                else { n.HostPath = e.FullName; n.HostLength = ((FileInfo)e).Length; }
                Add(n.IsDir ? 0 : n.HostLength);
            }
            foreach (var e in l.Where(x => IsArchive(x, game)))
            {
                Cancel.ThrowIfCancellationRequested();
                Node a;
                try
                {
                    var b = File.ReadAllBytes(e.FullName); var x = e.Extension.ToLowerInvariant();
                    a = x == ".zip" ? await Task.Run(() => ZipFile.Read(b)) : x == ".lzx" ? await Task.Run(() => Opus.ReadLzx(b)) : await Task.Run(() => LhaFile.Read(b));
                    if (a.Children.Count == 0) throw new InvalidDataException("leer");
                }
                catch (Exception ex) when (!(ex is OperationCanceledException || ex is OutOfMemoryException)) { Bad++; Log(L.T("  Übersprungen, lässt sich nicht entpacken: ") + e.Name + " (" + ex.Message + ")"); continue; }
                Merge(a, Path.GetFileNameWithoutExtension(e.Name), dir, e.Name);
                if (++Unpacked % 50 == 0) Log("  " + Unpacked + L.T(" Archive entpackt"));
            }
        }

        // ---------- Nach Alphabet ----------

        static readonly Regex Abc = new Regex(@"^([A-Z]|0[_\-]9)$", RegexOptions.IgnoreCase);

        /// <summary>
        /// Jedes Spiel in eine Schublade 0_9 oder A bis Z, so wie SYS:Games bei ClassicWB aufgebaut ist. Es zählt der Name der Schublade.
        /// Eigene Sammelordner bleiben, wo sie sind: alles, was mit _ anfängt, und Ordner mit mehreren Spielen. Einzelne Dateien ganz oben auch.
        /// </summary>
        public void Sort(Node dir, Node sys, string kind, bool demo)
        {
            var l = dir.Children.Values.Where(d => d.IsDir && !d.Name.StartsWith("_") && !Group(d, demo)).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList(); var infos = new Dictionary<Node, Node>();
            foreach (var d in l) { Node i; if (dir.Children.TryGetValue(d.Name + ".info", out i) && !i.IsDir) { infos[d] = i; dir.Children.Remove(d.Name + ".info"); } dir.Children.Remove(d.Name); }
            foreach (var d in l)
            {
                var k = AgLaunch.Letter(d.Name); Node box, i; infos.TryGetValue(d, out i);
                if (k == "0_9") { var was = dir.Children.Values.FirstOrDefault(x => x.IsDir && x.Name.Length == 3 && Abc.IsMatch(x.Name)); if (was != null) k = was.Name; }   // der eigene Ordner heißt vielleicht 0-9
                if (dir.Children.TryGetValue(k, out box) && (!box.IsDir || box.Children.ContainsKey(d.Name))) { box = dir; if (dir.Children.ContainsKey(d.Name)) { Skipped++; continue; } } else box = dir.MakeDir(k);
                box.Children[d.Name] = d;
                // Die alten Plätze stammen aus vielen verschiedenen Fenstern und lägen übereinander, die Workbench verteilt neu
                if (i != null && i.Length < 300000) { var n = new Node { Name = i.Name, Data = i.Bytes(), Bits = i.Bits, Date = i.Date, Comment = i.Comment }; AddonContext.FreePosition(n); i = n; }
                if (i != null) box.Children[i.Name] = i; else if (sys != null) AddonContext.Icon(sys, box, d.Name);
            }
            // Icons ohne Spiel, zum Beispiel weil es in einem Sammelordner liegt. Auf dem Amiga führen sie ins Leere
            foreach (var i in dir.Children.Values.Where(x => !x.IsDir && x.Name.Length > 5 && x.Name.EndsWith(".info", StringComparison.OrdinalIgnoreCase) && !dir.Children.ContainsKey(x.Name.Substring(0, x.Name.Length - 5))).ToList()) dir.Children.Remove(i.Name);
            foreach (var b in dir.Children.Values.Where(x => x.IsDir && dir.Find(x.Name + ".info") == null).ToList())
            {
                Add(0); var i = sys == null ? null : sys.Find(kind + "/" + (b.Name.Length == 3 && Abc.IsMatch(b.Name) ? "0_9" : b.Name) + ".info");
                if (i != null && Abc.IsMatch(b.Name)) dir.Put(i, b.Name + ".info"); else if (sys != null) AddonContext.Icon(sys, dir, b.Name);
            }
        }

        /// <summary>Ein Ordner mit mehreren Spielen, kein einzelnes Spiel. Was aus einem Archiv kommt, ist immer ein Spiel.</summary>
        bool Group(Node d, bool demo)
        {
            if (owner.ContainsKey(d) || d.Children.Values.Any(f => !f.IsDir && Start(f, demo))) return false;
            if (Abc.IsMatch(d.Name)) return true;
            // Xenon2 mit Xenon21Disk und Xenon22Disk ist ein Spiel in mehreren Fassungen
            Func<string, string> plain = n => new string(n.Where(char.IsLetterOrDigit).ToArray()); var own = plain(d.Name);
            var l = d.Children.Values.Where(c => c.IsDir && Within(c, demo)).ToList();
            return l.Count > 1 && !(own != "" && l.All(c => plain(c.Name).StartsWith(own, StringComparison.OrdinalIgnoreCase)));
        }
        static bool Within(Node d, bool demo) { return d.Children.Values.Any(f => !f.IsDir && Start(f, demo)) || d.Children.Values.Any(c => c.IsDir && Within(c, demo)); }
        static bool Start(Node f, bool demo) { return IsSlave(f.Name) || f.Name.Equals("igame.data", StringComparison.OrdinalIgnoreCase) || demo && !Part.IsMatch(f.Name) && f.Length > 32 && Program(f); }

        static bool IsArchive(FileSystemInfo f, bool game) { return !game && f is FileInfo && Archive.IsMatch(f.Name); }
        static bool Good(string s) { return s.Length > 0 && s.Length <= 100 && s.All(c => c >= 32 && c <= 255 && c != ':' && c != '/'); }

        void Add(long n) { bytes += n + 1024; if (bytes > limit) throw new UserException(L.T("Die Spiele passen nicht auf die Festplatte. Dafür sind höchstens ") + limit / 1048576 + L.T(" MB da.\n\nNimm eine größere HDF oder weniger Spiele.")); }

        /// <summary>Ein Archiv einsortieren. Meist steckt darin genau eine Schublade mit ihrem Icon daneben. Lose Dateien bekommen eine eigene Schublade.</summary>
        void Merge(Node a, string name, Node dir, string file)
        {
            name = new string(name.Select(c => c < 32 || c > 255 || c == ':' ? '_' : c).ToArray()); if (name.Length > 90) name = name.Substring(0, 90);
            var dirs = a.Children.Values.Where(x => x.IsDir).ToList();
            var loose = a.Children.Values.Any(x => !x.IsDir && !(x.Name.EndsWith(".info", StringComparison.OrdinalIgnoreCase) && a.Find(x.Name.Substring(0, x.Name.Length - 5)) != null));
            if (dirs.Count == 0 || loose) { var one = dir.MakeDir(Free(dir, name)); from[one] = owner[one] = file; Store(a, one); return; }
            foreach (var d in dirs.Where(x => { var g = Good(x.Name); if (!g) Skipped++; return g; }))
            {
                // Zwei Fassungen eines Spiels heißen im Archiv oft gleich, die zweite heißt dann wie ihr Archiv
                var to = !dir.Children.ContainsKey(d.Name) ? d.Name : Free(dir, dirs.Count == 1 ? name : d.Name);
                var nd = dir.MakeDir(to); nd.Date = d.Date; owner[nd] = file; if (dirs.Count == 1) from[nd] = file; Store(d, nd); Add(0);
                var i = a.Find(d.Name + ".info"); if (i != null && !i.IsDir && !dir.Children.ContainsKey(to + ".info")) Store(i, dir, to + ".info");
            }
        }

        static string Free(Node dir, string name) { var s = name; for (var i = 2; dir.Children.ContainsKey(s); i++) s = name + "_" + i; return s; }

        void Store(Node from, Node dir)
        {
            foreach (var c in from.Children.Values)
            {
                if (!Good(c.Name)) { Skipped++; continue; }
                if (c.IsDir) { var n = dir.MakeDir(c.Name); n.Date = c.Date; Add(0); Store(c, n); } else Store(c, dir, c.Name);
            }
        }

        void Store(Node f, Node dir, string name)
        {
            Add(f.Data.Length);
            dir.Children[name] = new Node { Name = name, Bits = f.Bits, Date = f.Date, Comment = f.Comment, HostPath = blobPath, HostOffset = blob.Position, HostLength = f.Data.Length };
            blob.Write(f.Data, 0, f.Data.Length);
        }

        /// <summary>Legt zu jedem bekannten Spiel eine igame.data. Eine vorhandene bleibt, wie sie ist, außer der Nutzer hat selbst etwas zugeordnet.</summary>
        public void Describe(Node dir, SpieleDb db, string archive = null)
        {
            string f; if (from.TryGetValue(dir, out f)) archive = f;
            var s = dir.Children.Values.Where(n => !n.IsDir && n.Name.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0).Select(n => n.Name).ToList(); var has = dir.Children.ContainsKey("igame.data");
            if (s.Count > 0 || has)
            {
                var mine = Own == null ? null : Own.Find(archive ?? dir.Name); var g = mine ?? (db == null || has || s.Count == 0 ? null : db.Find(archive, dir.Name, s));
                if (g != null)
                {
                    var t = SpieleDb.Text(g);
                    if (has) t = Keep(dir.Find("igame.data"), t);
                    Add(256); dir.Remove("igame.data"); dir.PutText("igame.data", t); if (mine != null) Mine++; else { Known++; if (g.Like) Like++; } last = g;
                }
                if (Langs) { var q = g ?? (db == null || s.Count == 0 ? null : db.Find(archive, dir.Name, s)); if (q != null && string.IsNullOrEmpty(q.Lang) && db != null && s.Count > 0) q = db.Find(archive, dir.Name, s); if (q != null) lang = q.Lang; }
            }
            foreach (var d in dir.Children.Values.Where(n => n.IsDir && n.Name != "data" && n.Name != "Data").ToList()) Describe(d, db, archive);
        }

        /// <summary>exe und arguments aus der alten igame.data übernehmen, sonst startet ein Programm ohne WHDLoad nicht mehr.</summary>
        static string Keep(Node old, string text)
        {
            var l = Latin.GetString(old.Bytes()).Split('\n').Select(x => x.TrimEnd('\r')).ToList();
            foreach (var k in new[] { "exe=", "arguments=" }) { var v = l.FirstOrDefault(x => x.StartsWith(k)); if (v != null) text = text.Replace("\n" + k + "\n", "\n" + v + "\n"); }
            return text;
        }

        // ---------- Vorschau im Fenster ----------

        public class Row { public string Path, Bought = ""; public bool Prog; public string Key, File, Title, Genre, Chipset, State; public int Year, Players; public string Lang; public bool German; public SpieleDb.Game From; public bool Bad, Like, Mine, Broken, Fav, Demo; }

        /// <summary>Was später in iGame steht, ohne die Archive ganz zu entpacken.</summary>
        public static async Task<List<Row>> Preview(string folder, string demos, SpieleDb db, SpieleEigene own, CancellationToken cancel)
        {
            var l = new List<Row>(); if (folder != "") await Look(new DirectoryInfo(folder), "", 0, db, own, cancel, l, false); var n = l.Count;
            if (demos != "") { await Look(new DirectoryInfo(demos), "", 0, db, own, cancel, l, true); foreach (var r in l.Skip(n)) r.Demo = true; }
            Marks(l, own);
            return l.OrderBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static void Marks(List<Row> l, SpieleEigene own) { foreach (var r in l) { r.Fav = !r.Broken && own.Fav(r.Key); r.Bought = r.Broken ? "" : own.Bought(r.Key); r.German = IsGerman(r, own); } }

        /// <summary>Was der Nutzer markiert hat, geht vor. Sonst die Sprache aus der Datenbank oder der Name.</summary>
        public static bool IsGerman(Row r, SpieleEigene own) { return !r.Broken && (own.German(r.Key) ?? (r.Lang == "German" || Regex.IsMatch(r.File ?? "", @"(^|[\\/])_?(deutsch|german)[\\/]", RegexOptions.IgnoreCase) || SpieleDb.IsGerman(r.Key) || r.Path != null && SpieleDb.IsGerman(System.IO.Path.GetFileName(r.Path)))); }

        /// <summary>Neue Spiele aus einzelnen Ordnern und Archiven. Auch solche ohne WHDLoad, die einfach als Programm starten.</summary>
        public static async Task<List<Row>> PreviewNew(IEnumerable<string> sources, SpieleDb db, SpieleEigene own, CancellationToken cancel)
        {
            var l = new List<Row>();
            foreach (var p in sources)
            {
                if (File.Exists(p)) await One(new FileInfo(p), System.IO.Path.GetFileName(p), db, own, l, true); else if (Directory.Exists(p)) { var d = new DirectoryInfo(p); var was = l.Count; await Look(d, d.Name, 0, db, own, cancel, l, true); if (l.Count == was) l.Add(new Row { Key = d.Name, Broken = true, Bad = true, File = d.Name, Title = d.Name, State = HasDisk(d, 0) ? L.T("nur Disketten (ADF) darin") : L.T("nichts zum Starten darin") }); else try
                    {
                        // Unterordner, in denen nur Disketten liegen, sollen nicht einfach fehlen
                        foreach (var x in d.GetDirectories().Where(x => !l.Skip(was).Any(r => (r.Path + System.IO.Path.DirectorySeparatorChar).StartsWith(x.FullName + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || r.Path == d.FullName) && HasDisk(x, 1)).ToList())
                            l.Add(new Row { Key = x.Name, Broken = true, Bad = true, File = d.Name + "/" + x.Name, Title = x.Name, State = L.T("nur Disketten (ADF) darin") });
                    }
                    catch (IOException) { } catch (UnauthorizedAccessException) { } }
            }
            l = l.GroupBy(r => r.Path + "|" + r.File + "|" + r.Title, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList(); Marks(l, own);
            foreach (var r in l.Where(q => !q.Mine && !q.Broken)) { if (r.Prog) { r.Genre = ""; r.State = L.T("ohne WHDLoad"); } else if (r.Bad && r.Genre == "Demo") r.Genre = ""; }
            return l.OrderBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static async Task Look(DirectoryInfo di, string path, int depth, SpieleDb db, SpieleEigene own, CancellationToken cancel, List<Row> l, bool demo)
        {
            if (depth > 12) return; cancel.ThrowIfCancellationRequested();
            FileSystemInfo[] all; try { all = di.GetFileSystemInfos(); } catch (IOException) { return; } catch (UnauthorizedAccessException) { return; }
            all = all.Where(e => (e.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) == 0).ToArray();
            var data = all.OfType<FileInfo>().FirstOrDefault(f => f.Name.Equals("igame.data", StringComparison.OrdinalIgnoreCase)); var game = all.Any(IsSlave);
            if (game || data != null)
            {
                // Nur die Dateien, auf die es ankommt
                var n = Node.Dir(di.Name);
                foreach (var f in all.OfType<FileInfo>()) n.Children[f.Name] = new Node { Name = f == data ? "igame.data" : f.Name, HostPath = f.FullName, HostLength = f.Length };
                var was = l.Count; Rows(n, path == "" ? di.Name : path, null, db, own, l, demo); foreach (var r in l.Skip(was)) r.Path = di.FullName;
                if (game) return;
            }
            else if (demo)
            {
                var n = Node.Dir(di.Name); foreach (var f in all.OfType<FileInfo>()) n.Children[f.Name] = new Node { Name = f.Name, HostPath = f.FullName, HostLength = f.Length };
                var p = Programs(n, path == ""); var was = l.Count; foreach (var x in p) l.Add(Alone(path == "" ? x : di.Name, (path == "" ? "" : path + "/") + x, Name(n, x, p.Count, path == ""), own)); foreach (var r in l.Skip(was)) r.Path = di.FullName;
                if (p.Count > 0 && path != "") return;
            }
            foreach (var e in all.OrderBy(q => q.Name, StringComparer.OrdinalIgnoreCase))
            {
                cancel.ThrowIfCancellationRequested(); var name = path == "" ? e.Name : path + "/" + e.Name;
                if (e is DirectoryInfo) { await Look((DirectoryInfo)e, name, depth + 1, db, own, cancel, l, demo); continue; }
                if (IsArchive(e, false)) await One((FileInfo)e, name, db, own, l, demo);
            }
        }

        /// <summary>Ein Archiv ansehen.</summary>
        static async Task One(FileInfo e, string name, SpieleDb db, SpieleEigene own, List<Row> l, bool demo)
        {
            var was = l.Count; await Peek(e, name, db, own, l, demo); foreach (var r in l.Skip(was)) r.Path = e.FullName;
        }

        static async Task Peek(FileInfo e, string name, SpieleDb db, SpieleEigene own, List<Row> l, bool demo)
        {
                var mine = own.Find(e.Name); var g = mine ?? (db == null ? null : db.Archive(e.Name));
                if (g != null) { l.Add(new Row { Key = e.Name, Mine = mine != null, File = name, Title = g.Title, Genre = g.Genre, Chipset = g.Chipset, Year = g.Year, Players = g.Players, State = mine != null ? MineText : L.T("in der Datenbank"), Lang = mine == null || !string.IsNullOrEmpty(g.Lang) || db == null ? g.Lang : (db.Archive(e.Name) ?? g).Lang }); return; }
                try
                {
                    Node a; var x = e.Extension.ToLowerInvariant();
                    if (x == ".zip") a = ZipFile.Read(File.ReadAllBytes(e.FullName));
                    else if (x == ".lzx") a = await Opus.ReadLzx(File.ReadAllBytes(e.FullName));
                    else using (var s = File.OpenRead(e.FullName)) a = await LhaFile.Read(s, n => n.Equals("igame.data", StringComparison.OrdinalIgnoreCase));
                    if (a.Children.Count == 0) throw new InvalidDataException();
                    a.Name = Path.GetFileNameWithoutExtension(e.Name);
                    if (Rows(a, name, e.Name, db, own, l, false, demo)) return;
                    if (demo && x == ".lha" || demo && x == ".lzh") { a = await LhaFile.Read(File.ReadAllBytes(e.FullName)); a.Name = Path.GetFileNameWithoutExtension(e.Name); }   // Demos ohne WHDLoad erkennt man nur am Inhalt
                    if (!demo || !Rows(a, name, e.Name, db, own, l, true)) l.Add(new Row { Key = e.Name, Broken = true, File = name, Title = a.Name, State = Within(a, Archive) ? L.T("Archiv im Archiv, erst auspacken") : Within(a, Disk) ? L.T("nur Disketten (ADF) darin") : demo ? L.T("nichts zum Starten darin") : L.T("kein WHDLoad-Spiel darin"), Bad = true });
                }
                catch (Exception ex) when (!(ex is OperationCanceledException || ex is OutOfMemoryException)) { l.Add(new Row { Key = e.Name, Broken = true, File = name, Title = Path.GetFileNameWithoutExtension(e.Name), State = L.T("Archiv ist kaputt"), Bad = true }); }
        }

        static bool HasDisk(DirectoryInfo d, int depth)
        {
            try { return d.GetFiles().Any(f => Disk.IsMatch(f.Name)) || depth < 6 && d.GetDirectories().Any(x => HasDisk(x, depth + 1)); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        }
        static readonly Regex Disk = new Regex(@"\.(adf|adz|dms|ipf|hdf)$", RegexOptions.IgnoreCase);
        static bool Within(Node n, Regex r) { return n.Children.Values.Any(c => c.IsDir ? Within(c, r) : r.IsMatch(c.Name)); }

        public static readonly string MineText = L.T("von dir zugeordnet");

        static bool Rows(Node n, string file, string archive, SpieleDb db, SpieleEigene own, List<Row> l, bool demo, bool genre = false)
        {
            var s = new Spiele { limit = long.MaxValue, Own = own, Langs = true }; var data = Has(n); s.Describe(n, db, archive);
            var es = new List<Entry>(); s.Scan(n, "Work:Games", es, archive, demo);
            foreach (var e in es) l.Add(demo && !IsSlave(e.File) && !data ? Alone(archive ?? n.Name, file, e.Title, own) : new Row { Key = archive ?? n.Name, File = file, Title = e.Title, Genre = e.Genre == "Unknown" ? demo || genre ? "Demo" : "" : e.Genre, Chipset = e.Chipset, Year = e.Year, Players = e.Players, Lang = s.lang, From = s.last, Mine = s.Mine > 0, Like = s.Mine == 0 && s.Like > 0,
                State = s.Mine > 0 ? MineText : data ? L.T("eigene igame.data") : s.Like > 0 ? L.T("ähnlicher Name") : s.Known > 0 ? L.T("in der Datenbank") : db == null ? "" : L.T("nicht in der Datenbank"), Bad = db != null && !data && s.Mine + s.Known == 0 });
            return es.Count > 0;
        }

        static Row Alone(string key, string file, string title, SpieleEigene own)
        {
            var g = own.Find(key); return new Row { Prog = true, Key = key, File = file, Title = g == null ? title : g.Title, Genre = g == null ? "Demo" : g.Genre, Year = g == null ? 0 : g.Year, Players = g == null ? 0 : g.Players, Chipset = g == null ? "" : g.Chipset, Mine = g != null, State = g != null ? MineText : L.T("startet ohne WHDLoad") };
        }

        static bool Has(Node n) { return n.Children.Values.Any(c => c.IsDir ? Has(c) : c.Name.Equals("igame.data", StringComparison.OrdinalIgnoreCase)); }

        // ---------- Liste für iGame ----------

        /// <summary>Die Liste so, wie iGame 3 sie beim Einlesen selbst schreibt (examineFolder und slavesListSaveToCSV im Quelltext von iGame).</summary>
        public string List(Node games, string path, Node demos, string demoPath, out int count)
        {
            var l = new List<Entry>(); if (games != null) Scan(games, path, l); var first = l.Count; if (demos != null) Scan(demos, demoPath, l, null, true, true); foreach (var e in l.Skip(first)) e.Demo = true;
            l = l.OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase).ToList();
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var e in l) { int n; seen.TryGetValue(e.Title, out n); e.Instance = n; seen[e.Title] = n + 1; }
            count = l.Count; found = l;
            return string.Concat(l.Select(e => e.Instance + ";\"" + e.Title + "\";\"" + e.Genre + "\";\"" + e.Path + "\";" + (e.Fav ? 1 : 0) + ";0;0;0;0;\"\";" + e.Year + ";" + e.Players + ";\"" + e.Chipset + "\";\n"));
        }

        public int Demos { get { return found.Count(e => e.Demo); } }
        public int Favs { get { return found.Count(e => e.Fav); } }

        /// <summary>Dieselben Spiele für AGLaunch, die Pfade ab der Schublade Games.</summary>
        public List<AgLaunch.Item> Items(string games, string demos)
        {
            return found.Select(e => { var path = e.Demo ? demos : games; return new AgLaunch.Item { Demo = e.Demo, Title = e.Title, Genre = e.Genre, Year = e.Year, Fav = e.Fav, File = e.File, Node = e.Dir, Dir = e.Path.Substring(path.Length, e.Path.Length - path.Length - e.File.Length).Trim('/') }; }).ToList();
        }

        /// <summary>Gewählte Ordner und Archive nach to holen, jedes Spiel mit igame.data. Was ohne WHDLoad startet, bekommt darin den Namen vom Programm.</summary>
        public async Task Collect(IEnumerable<string> sources, Node to, string tmp, SpieleDb db, long maxBytes)
        {
            blobPath = tmp; limit = maxBytes;
            using (blob = new FileStream(tmp, System.IO.FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20))
                foreach (var p in sources)
                {
                    Cancel.ThrowIfCancellationRequested();
                    if (Directory.Exists(p))
                    {
                        var di = new DirectoryInfo(p); var n = Node.Dir(Good(di.Name) && !to.Children.ContainsKey(di.Name) ? di.Name : Free(to, Good(di.Name) ? di.Name : "Spiel")); to.Children[n.Name] = n; owner[n] = di.Name;
                        await Dir(di, n, 1, false); var i = new FileInfo(p.TrimEnd('\\', '/') + ".info"); if (i.Exists) to.Children[n.Name + ".info"] = new Node { Name = n.Name + ".info", HostPath = i.FullName, HostLength = i.Length };
                    }
                    else
                    {
                        var f = new FileInfo(p); var b = File.ReadAllBytes(p); var x = f.Extension.ToLowerInvariant();
                        var a = x == ".zip" ? await Task.Run(() => ZipFile.Read(b)) : x == ".lzx" ? await Task.Run(() => Opus.ReadLzx(b)) : await Task.Run(() => LhaFile.Read(b));
                        Merge(a, System.IO.Path.GetFileNameWithoutExtension(f.Name), to, f.Name);
                    }
                }
            Describe(to, db); var l = new List<Entry>(); Scan(to, "X", l, null, true);
            foreach (var d in l.Where(e => !IsSlave(e.File)).GroupBy(e => e.Dir))
            {
                var e = d.First(); if (d.Key.Children.ContainsKey("igame.data")) continue;
                d.Key.PutText("igame.data", SpieleDb.Text(new SpieleDb.Game { Title = e.Title, Genre = e.Genre == "Demo" && (Own.Find(Of(d.Key)) ?? new SpieleDb.Game()).Genre != "Demo" ? "" : e.Genre, Year = e.Year, Players = e.Players, Chipset = e.Chipset }).Replace("\nexe=\n", "\nexe=" + e.File + "\n"));
            }
        }
        string Of(Node d) { string o; return owner.TryGetValue(d, out o) ? o : d.Name; }

        /// <summary>Was EasyAddGames am Amiga zu den Spielen im Paket wissen muss. Pfade ab der Schublade für Spiele.</summary>
        public class Item { public string Dir, File, Title, Genre, Chipset; public int Year, Players; public bool Fav; }
        public List<Item> Items(Node to)
        {
            var l = new List<Entry>(); Scan(to, "X", l);
            return l.Select(e => new Item { Dir = e.Path.Length <= e.File.Length + 3 ? "" : e.Path.Substring(2, e.Path.Length - e.File.Length - 3), File = e.File, Title = e.Title, Genre = e.Genre, Chipset = e.Chipset, Year = e.Year, Players = e.Players, Fav = e.Fav }).ToList();
        }

        void Scan(Node dir, string path, List<Entry> l, string archive = null, bool demo = false, bool root = false)
        {
            string o; if (owner.TryGetValue(dir, out o)) archive = o; var was = l.Count;
            var info = dir.Children.Values.FirstOrDefault(n => !n.IsDir && n.Name == "igame.data");
            foreach (var s in dir.Children.Values.Where(n => !n.IsDir && n.Name.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0))
                Entries(info, dir, path, s.Name, l);
            if (info != null) Entries(info, dir, path, null, l);
            for (var i = was; demo && i < l.Count; i++) if (l[i].Genre == "Unknown") l[i].Genre = "Demo";
            var p = demo && info == null && l.Count == was ? Programs(dir, root) : new List<string>();
            foreach (var x in p)
            {
                var g = Own == null ? null : Own.Find(root ? x : archive ?? dir.Name); var e = new Entry { Title = Clean(Cut(g == null ? Name(dir, x, p.Count, root) : g.Title, 100)), Genre = g == null || string.IsNullOrEmpty(g.Genre) ? "Demo" : g.Genre, Year = g == null ? 0 : g.Year, Players = g == null ? 0 : g.Players, Chipset = g == null ? "" : g.Chipset, Path = path + "/" + x, File = x, Dir = dir };
                if (e.Path.Length > 250 || e.Path.IndexOfAny(new[] { ';', '"' }) >= 0) Clipped++; else { e.Fav = root && Own != null && Own.Fav(x); l.Add(e); }
            }
            if (root) was = l.Count;
            var fav = Own != null && Own.Fav(archive ?? dir.Name); for (var i = was; i < l.Count; i++) l[i].Fav = fav;
            if (p.Count > 0 && !root) return;   // darunter liegen nur noch Teile der Demo
            foreach (var d in dir.Children.Values.Where(n => n.IsDir && n.Name != "data" && n.Name != "Data")) Scan(d, path + "/" + d.Name, l, archive, demo);
        }

        static readonly Regex Part = new Regex(@"\.(library|device|datatype|handler|font|info|o|class|gadget|language|catalog|prefs)$", RegexOptions.IgnoreCase);

        /// <summary>Womit eine Demo ohne WHDLoad startet: Programme mit Icon, sonst das einzige Programm oder das mit dem Namen der Schublade.</summary>
        static List<string> Programs(Node dir, bool root)
        {
            var l = dir.Children.Values.Where(n => !n.IsDir && !Part.IsMatch(n.Name) && Good(n.Name) && n.Length > 32 && Program(n)).Select(n => n.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(); if (root || l.Count < 2) return l;
            var i = l.Where(n => dir.Find(n + ".info") != null).ToList(); if (i.Count > 0) return i;
            return l.Where(n => Regex.Replace(n, @"\.exe$", "", RegexOptions.IgnoreCase).Equals(dir.Name, StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
        }

        /// <summary>Amiga-Programme fangen mit 000003F3 an.</summary>
        static bool Program(Node n)
        {
            var b = n.Data;
            if (n.HostPath != null) { b = new byte[4]; try { using (var f = new FileStream(n.HostPath, System.IO.FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { f.Position = n.HostOffset; if (f.Read(b, 0, 4) < 4) return false; } } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
            return b != null && b.Length > 3 && b[0] == 0 && b[1] == 0 && b[2] == 3 && b[3] == 0xF3;
        }

        static string Name(Node dir, string file, int count, bool root) { return Title(root || count > 1 ? Regex.Replace(file, @"\.exe$", "", RegexOptions.IgnoreCase) : dir.Name); }

        void Entries(Node info, Node dir, string path, string file, List<Entry> l)
        {
            var e = new Entry(); string exe = null;
            if (info != null && info.Length < 65536)
                foreach (var line in Latin.GetString(info.Bytes()).Split('\n'))
                {
                    var i = line.IndexOf('='); if (i <= 0) continue;
                    var v = Clean(line.Substring(i + 1).Trim()); int n; if (v == "") continue;
                    switch (line.Substring(0, i))
                    {
                        case "title": e.Title = Cut(v, 100); break;
                        case "genre": e.Genre = Cut(v, 31); break;
                        case "chipset": e.Chipset = Cut(v, 15); break;
                        case "year": if (int.TryParse(v, out n) && n > 0) e.Year = n; break;
                        case "players": if (int.TryParse(v, out n) && n > 0) e.Players = n; break;
                        case "exe": if (v.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) < 0) exe = v; break;
                    }
                }
            if (file == null) { var x = exe == null ? null : dir.Find(exe); if (x == null || x.IsDir) return; file = exe; }   // Programme ohne WHDLoad
            e.Path = path + "/" + file; e.File = file; e.Dir = dir; if (string.IsNullOrEmpty(e.Title)) e.Title = Clean(Cut(Title(dir.Name), 100));
            if (e.Path.Length > 250 || e.Path.IndexOfAny(new[] { ';', '"' }) >= 0) { Clipped++; return; }   // mehr fasst iGame nicht, das Trennzeichen stört
            l.Add(e);
        }

        static string Cut(string s, int n) { return s.Length > n ? s.Substring(0, n) : s; }
        static string Clean(string s) { return s.Replace(";", ",").Replace("\"", "'").Replace("\r", ""); }

        /// <summary>DungeonHero_V1.04_WHDLoad wird DungeonHero</summary>
        public static string Bare(string s)
        {
            var t = Regex.Replace(s, @"[ _\-]+whd[ _\-]?load(?=$|[ _\-])", "", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"[ _\-]+v\d[\d.]*[a-z]?$", "", RegexOptions.IgnoreCase); return t == "" ? s : t;
        }

        /// <summary>Turrican_v1.0_NTSC (umbenannt, weil doppelt) wird Turrican v1.0 NTSC</summary>
        static string Title(string s) { s = Bare(s); var i = s.IndexOf('_'); return i <= 0 ? Spaces(s) : Spaces(s.Substring(0, i)) + s.Substring(i).Replace('_', ' '); }

        /// <summary>AlienBreed2 wird Alien Breed 2, nach denselben Regeln wie in iGame.</summary>
        static string Spaces(string s)
        {
            if (s.Skip(1).Any(char.IsWhiteSpace)) return s;
            var o = new StringBuilder(); int cap = 0, num = 0;
            for (var i = 0; i < s.Length; i++)
            {
                if (i > 0 && s[i] >= '0' && s[i] <= '9') { if (num < i - 1) o.Append(' '); num = i; }
                else if (i > 0 && s[i] >= 'A' && s[i] <= 'Z') { if (cap < i - 1) o.Append(' '); cap = i; }
                o.Append(s[i]);
            }
            return o.ToString();
        }
    }
}
