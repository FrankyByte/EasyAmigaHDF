using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Hst.Compression.Lzx;

namespace EasyAmigaHdf
{
    /// <summary>Directory Opus 4 nach SYS:Tools/DOpus. Grundlage ist DOpus416JRbin, die Programmdateien aus DOpus417pre21 ersetzen die älteren.</summary>
    public static class Opus
    {
        static readonly Func<Node, bool> BaseDir = n => n.Find("DirectoryOpus") != null && n.Find("modules/ConfigOpus") != null && n.Find("libs/dopus.library") != null;
        static readonly Func<Node, bool> UpdateDir = n => n.Find("DirectoryOpus") != null && n.Find("ConfigOpus") != null && n.Find("dopus.library") != null;
        public static bool IsBase(Node n) { return Holder(n, "", BaseDir) != null; }
        public static bool IsUpdate(Node n) { return Holder(n, "", UpdateDir) != null; }

        public static async Task Install(Node sys, List<string> places, Action<string> log)
        {
            var root = await Package.Opus.Open(places, log);
            var update = await Package.OpusNew.Open(places, log);
            log(L.T("Installiere Directory Opus ") + (update == null ? "4.16" : "4.17pre21") + L.T(" nach Tools"));
            var b = Holder(root, "", BaseDir);
            var o = sys.MakeDir("Tools/DOpus");
            foreach (var f in new[] { "DirectoryOpus", "DirectoryOpus.info", "Docs.info" }) Copy(b, f, o);
            CopyDir(b, "c", o, n => true); CopyDir(b, "libs", o, n => true); CopyDir(b, "modules", o, n => true);
            CopyDir(b, "s", o, n => Regex.IsMatch(n, @"(Opus|_Deutsch)\.HLP$", RegexOptions.IgnoreCase));
            CopyDir(b, "catalogs/deutsch", o, n => true);
            var docs = b.Find("Docs/English"); if (docs != null) o.MakeDir("Docs").Merge(docs);
            var ico = Holder(root, "", n => n.Find("DOpus.info") != null);
            if (ico != null) Copy(ico, "DOpus.info", sys.MakeDir("Tools"));

            if (update != null)
            {
                var u = Holder(update, "", UpdateDir);
                Copy(u, "DirectoryOpus", o); Copy(u, "DOpusRT", o.MakeDir("c")); Copy(u, "dopus.library", o.MakeDir("libs"));
                foreach (var m in new[] { "ConfigOpus", "DOpus_Disk", "DOpus_Icon", "DOpus_Print" }) Copy(u, m, o.MakeDir("modules"));
            }

            var i = sys.Find("Tools/DOpus.info");
            if (i == null) // ohne eigenes Icon das der Tools-Schublade nehmen
            {
                var t = sys.Find("Tools.info");
                if (t != null) { sys.MakeDir("Tools").Put(t, "DOpus.info"); i = sys.Find("Tools/DOpus.info"); }
            }
            AddonContext.FreePosition(i); // Position von der Workbench wählen lassen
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
