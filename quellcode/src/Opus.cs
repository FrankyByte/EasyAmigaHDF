using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Hst.Compression.Lzx;

namespace EasyTangHdf
{
    /// <summary>
    /// Directory Opus 4 aus dem Tools-Ordner nach SYS:Tools/DOpus. Grundlage ist DOpus416JRbin (Aminet), gepackt oder ausgepackt.
    /// Liegt DOpus417pre... daneben, ersetzen dessen Programmdateien die älteren.
    /// </summary>
    public class Opus
    {
        public string Base, Update;     // Archiv oder Ordner

        public string Version
        {
            get
            {
                var m = Regex.Match(Path.GetFileName(Update ?? Base), @"^DOpus4(\d\d)(pre\d+)?", RegexOptions.IgnoreCase);
                return m.Success ? "4." + m.Groups[1].Value + m.Groups[2].Value.ToLowerInvariant() : "4";
            }
        }

        /// <summary>null, wenn das Grundpaket fehlt.</summary>
        public static Opus Find(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return null;
            string[] all;
            try { all = Directory.GetFileSystemEntries(folder); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            // Archive vor Ordnern, neuere Version zuerst
            Func<string, IEnumerable<string>> pick = rx => all.Where(p => Regex.IsMatch(Path.GetFileName(p), rx, RegexOptions.IgnoreCase))
                .Where(p => Directory.Exists(p) || Regex.IsMatch(p, @"\.(lha|lzx)$", RegexOptions.IgnoreCase))
                .OrderByDescending(p => int.Parse("0" + Regex.Match(Path.GetFileName(p), @"pre(\d+)", RegexOptions.IgnoreCase).Groups[1].Value))
                .ThenBy(p => Directory.Exists(p) ? 1 : 0);
            var o = new Opus { Base = pick(@"^DOpus416JR").FirstOrDefault(), Update = pick(@"^DOpus417pre\d+").FirstOrDefault() };
            return o.Base == null ? null : o;
        }

        public async Task Install(Node sys)
        {
            var root = await Open(Base);
            var b = Holder(root, "", n => n.Find("DirectoryOpus") != null && n.Find("modules/ConfigOpus") != null && n.Find("libs/dopus.library") != null);
            if (b == null) throw new UserException("In " + Base + " fehlen Teile von Directory Opus.");
            var o = sys.MakeDir("Tools/DOpus");
            foreach (var f in new[] { "DirectoryOpus", "DirectoryOpus.info", "Docs.info" }) Copy(b, f, o);
            CopyDir(b, "c", o, n => true); CopyDir(b, "libs", o, n => true); CopyDir(b, "modules", o, n => true);
            CopyDir(b, "s", o, n => Regex.IsMatch(n, @"(Opus|_Deutsch)\.HLP$", RegexOptions.IgnoreCase));
            CopyDir(b, "catalogs/deutsch", o, n => true);
            var docs = b.Find("Docs/English"); if (docs != null) o.MakeDir("Docs").Merge(docs);
            var ico = Holder(root, "", n => n.Find("DOpus.info") != null);
            if (ico != null) Copy(ico, "DOpus.info", sys.MakeDir("Tools"));

            if (Update != null)
            {
                var u = Holder(await Open(Update), "", n => n.Find("DirectoryOpus") != null && n.Find("ConfigOpus") != null && n.Find("dopus.library") != null);
                if (u == null) throw new UserException("In " + Update + " fehlen Teile von Directory Opus.");
                Copy(u, "DirectoryOpus", o); Copy(u, "DOpusRT", o.MakeDir("c")); Copy(u, "dopus.library", o.MakeDir("libs"));
                foreach (var m in new[] { "ConfigOpus", "DOpus_Disk", "DOpus_Icon", "DOpus_Print" }) Copy(u, m, o.MakeDir("modules"));
            }

            var i = sys.Find("Tools/DOpus.info");
            if (i == null) // ohne eigenes Icon das der Tools-Schublade nehmen
            {
                var t = sys.Find("Tools.info");
                if (t != null) { sys.MakeDir("Tools").Put(t, "DOpus.info"); i = sys.Find("Tools/DOpus.info"); }
            }
            if (i != null && i.Data.Length > 78 && i.Data[0] == 0xE3) // Position von der Workbench wählen lassen
            {
                var d = (byte[])i.Data.Clone();
                foreach (var p in new[] { 58, 62 }) { d[p] = 0x80; d[p + 1] = d[p + 2] = d[p + 3] = 0; }
                i.Data = d;
            }
        }

        private static async Task<Node> Open(string p)
        {
            try
            {
                if (Directory.Exists(p)) { var r = Node.Dir(""); FromPc(p, r, 0); return r; }
                return p.EndsWith(".lzx", StringComparison.OrdinalIgnoreCase) ? await ReadLzx(File.ReadAllBytes(p)) : await LhaFile.Read(File.ReadAllBytes(p));
            }
            catch (UserException) { throw; }
            catch (UnauthorizedAccessException) { throw new UserException(p + " lässt sich nicht lesen."); }
            catch (Exception e) when (!(e is OperationCanceledException)) { throw new UserException(p + " ist beschädigt oder nicht lesbar (" + e.Message + ")."); }
        }

        public static async Task<Node> ReadLzx(byte[] data)
        {
            var root = Node.Dir("");
            using (var a = new LzxArchive(new MemoryStream(data, false)))
            {
                LzxEntry e;
                while ((e = await a.NextAsync()) != null)
                {
                    var m = new MemoryStream();
                    await a.ExtractCurrentAsync(m);
                    var p = e.Name.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length == 0 || p.Any(x => x == ".." || x.Contains(":"))) continue;
                    root.MakeDir(string.Join("/", p.Take(p.Length - 1))).Put(new Node { Name = p[p.Length - 1], Data = m.ToArray(), Date = e.Date.Year < 1978 ? DateTime.Now : e.Date });
                }
            }
            return root;
        }

        private static void FromPc(string dir, Node to, int depth)
        {
            foreach (var f in Directory.GetFiles(dir)) to.Put(new Node { Name = Path.GetFileName(f), Data = File.ReadAllBytes(f), Date = File.GetLastWriteTime(f).Year < 1978 ? DateTime.Now : File.GetLastWriteTime(f) });
            if (depth < 5) foreach (var d in Directory.GetDirectories(dir)) FromPc(d, to.MakeDir(Path.GetFileName(d)), depth + 1);
        }

        /// <summary>Erste Schublade, auf die die Bedingung passt.</summary>
        private static Node Holder(Node n, string path, Func<Node, bool> ok)
        {
            if (ok(n)) return n;
            foreach (var c in n.Children.Values.Where(x => x.IsDir)) { var r = Holder(c, path, ok); if (r != null) return r; }
            return null;
        }

        private static void Copy(Node from, string name, Node to) { var n = from.Find(name); if (n != null && !n.IsDir) to.Put(n); }

        private static void CopyDir(Node from, string dir, Node to, Func<string, bool> ok)
        {
            var n = from.Find(dir);
            if (n != null) to.MakeDir(dir).Merge(n, x => ok(x.Name), false);
        }
    }
}
