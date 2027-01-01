using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>Schreibt das Paket für EasyAddGames: ein LHA-Archiv ohne Kompression (-lh0-). Das liest jedes LhA, und der Amiga muss nichts entpacken, was bei einem 68000 lange dauert.</summary>
    public static class LhaSchreiber
    {
        public const string ListName = "EasyAddGames.liste", ListHead = "EasyAddGames 1";
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        class File_ { public string Name; public Node Node; public long Size { get { return Node.IsDir ? 0 : Node.Length; } } }

        static readonly ushort[] table = Enumerable.Range(0, 256).Select(i => { var c = (ushort)i; for (var k = 0; k < 8; k++) c = (ushort)((c & 1) != 0 ? c >> 1 ^ 0xA001 : c >> 1); return c; }).ToArray();
        static ushort Crc(ushort c, byte[] b, int n) { for (var i = 0; i < n; i++) c = (ushort)(c >> 8 ^ table[(c ^ b[i]) & 255]); return c; }

        /// <summary>games: die Spiele mit ihren Unterordnern. Die Liste steht vorn im Archiv, darin auch, wo jedes Spiel anfängt.</summary>
        public static void Write(string path, Node games, List<Spiele.Item> items, Action<int> progress, Func<bool> stop)
        {
            var all = new List<File_>(); var start = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Collect(games, "", new HashSet<string>(items.Select(i => i.Dir), StringComparer.OrdinalIgnoreCase), all, start);
            var bad = all.FirstOrDefault(f => Head(f).Length > 255); if (bad != null) throw new UserException(L.T("Der Pfad ist zu lang für ein LHA-Archiv:\n") + bad.Name);
            var at = new long[all.Count + 1]; for (var i = 0; i < all.Count; i++) at[i + 1] = at[i] + Head(all[i]).Length + all[i].Size;
            if (at[all.Count] > 2000000000) throw new UserException(L.T("Das Paket wäre größer als 2 GB, das kann der Amiga nicht lesen. Nimm weniger Spiele auf einmal."));
            var b = new StringBuilder(ListHead + "\n"); Func<string, string> c = s => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');
            foreach (var g in items)
            {
                int first = start[g.Dir], n = first; long kb = 0; for (; n < all.Count && Of(all[n].Name, g.Dir); n++) kb += (all[n].Size + 1023) / 1024;
                b.Append(string.Join("\t", new[] { c(g.Dir), c(g.File), at[first].ToString(), (n - first).ToString(), kb.ToString(), c(g.Title), c(g.Genre), g.Year.ToString(), g.Players.ToString(), c(g.Chipset), g.Fav ? "1" : "0" })).Append('\n');
            }
            all.Insert(0, new File_ { Name = ListName, Node = new Node { Name = ListName, Data = Latin.GetBytes(b.ToString()) } });
            long total = at[all.Count - 1] + 1, done = 0; var buf = new byte[1 << 16]; var tmp = path + ".neu";
            try
            {
                using (var o = new FileStream(tmp, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 1 << 16))
                {
                    foreach (var f in all)
                    {
                        if (stop()) throw new OperationCanceledException(); var h = Head(f); var pos = o.Position; o.Write(h, 0, h.Length); if (f.Node.IsDir) continue;
                        ushort crc = 0; long size = 0;
                        using (var s = f.Node.HostPath == null ? (Stream)new MemoryStream(f.Node.Data, false) : new FileStream(f.Node.HostPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            s.Position = f.Node.HostPath == null ? 0 : f.Node.HostOffset;
                            for (int r; size < f.Size && (r = s.Read(buf, 0, (int)Math.Min(buf.Length, f.Size - size))) > 0; size += r, done += r) { o.Write(buf, 0, r); crc = Crc(crc, buf, r); progress((int)(done * 100 / total)); }
                        }
                        if (size != f.Size) throw new IOException(L.T("Die Datei hat sich beim Lesen geändert: ") + f.Name);
                        h[h.Length - 2] = (byte)crc; h[h.Length - 1] = (byte)(crc >> 8); h[1] = Sum(h); var end = o.Position; o.Position = pos; o.Write(h, 0, h.Length); o.Position = end;
                    }
                    o.WriteByte(0);
                }
                if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        static bool Of(string name, string dir) { return dir != "" && (name.Equals(dir + ".info", StringComparison.OrdinalIgnoreCase) || name.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase)); }

        /// <summary>Alles zu einem Spiel steht hintereinander, zuerst das Icon der Schublade.</summary>
        static void Collect(Node d, string path, HashSet<string> games, List<File_> all, Dictionary<string, int> start)
        {
            var mine = new HashSet<string>(d.Children.Values.Where(c => c.IsDir && games.Contains(path + c.Name)).Select(c => c.Name + ".info"), StringComparer.OrdinalIgnoreCase);
            foreach (var c in d.Children.Values.Where(x => !mine.Contains(x.Name)).OrderBy(x => x.IsDir ? 1 : 0).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                var name = path + c.Name; if (!c.IsDir) { all.Add(new File_ { Name = name, Node = c }); continue; }
                if (games.Contains(name)) { start[name] = all.Count; var i = d.Find(c.Name + ".info"); if (i != null && !i.IsDir) all.Add(new File_ { Name = name + ".info", Node = i }); }
                all.Add(new File_ { Name = name + "/", Node = c }); Collect(c, name + "/", games, all, start);
            }
        }

        /// <summary>Kopf der Stufe 0. Die Prüfsumme der Datei kommt nach dem Schreiben hinein.</summary>
        static byte[] Head(File_ f)
        {
            var n = Latin.GetBytes(f.Name); var h = new byte[24 + n.Length]; h[0] = (byte)(h.Length - 2); Encoding.ASCII.GetBytes(f.Node.IsDir ? "-lhd-" : "-lh0-").CopyTo(h, 2);
            BitConverter.GetBytes((uint)f.Size).CopyTo(h, 7); BitConverter.GetBytes((uint)f.Size).CopyTo(h, 11); var d = f.Node.Date.Year < 1980 || f.Node.Date.Year > 2099 ? DateTime.Now : f.Node.Date;
            BitConverter.GetBytes((uint)((d.Year - 1980) << 25 | d.Month << 21 | d.Day << 16 | d.Hour << 11 | d.Minute << 5 | d.Second / 2)).CopyTo(h, 15);
            h[21] = (byte)n.Length; n.CopyTo(h, 22); h[1] = Sum(h); return h;
        }
        static byte Sum(byte[] h) { var s = 0; for (var i = 2; i < h.Length; i++) s += h[i]; return (byte)s; }
    }
}
