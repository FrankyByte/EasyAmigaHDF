using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>Baut eine Karte mit einer FAT32-Partition samt Dateien. Windows selbst formatiert mit FAT32 oft nur bis 32 GB.</summary>
    public class Fat32
    {
        public class Piece { public long Pos; public byte[] Data; public string Name, HostPath; public long Length; public long Size { get { return HostPath == null ? Data.Length : Length; } } }
        class Run { public uint First; public byte[] Data; public string Name, HostPath; public long Length; }

        const int Sector = 512, Reserved = 32, Root = 2;
        const uint Start = 8192;                       // 4 MB, daran richten sich SD-Karten aus
        const uint Eoc = 0x0FFFFFFF;

        readonly List<Run> runs = new List<Run>(); readonly int cluster; uint next = Root; readonly Random rnd = new Random();
        Fat32(int c) { cluster = c; }

        static void P16(byte[] b, int p, int v) { b[p] = (byte)v; b[p + 1] = (byte)(v >> 8); }
        static void P32(byte[] b, int p, uint v) { P16(b, p, (int)(v & 0xFFFF)); P16(b, p + 2, (int)(v >> 16)); }

        /// <summary>Alles, was auf die Karte muss. Das erste Stück ist der Sektor 0 (MBR), der gehört ganz zum Schluss geschrieben.</summary>
        public static List<Piece> Build(long cardSize, Node files, string label)
        {
            var total = Math.Min(cardSize / Sector, uint.MaxValue - 1L);
            var size = (uint)((total - Start) / 2048 * 2048);
            if (total < Start || size < 131072) throw new UserException(L.T("Die Karte ist zu klein, sie braucht mindestens 100 MB."));
            var mb = size / 2048;
            var spc = mb <= 260 ? 1 : mb <= 8192 ? 8 : mb <= 16384 ? 16 : mb <= 32768 ? 32 : 64;
            var f = new Fat32(spc * Sector);

            // Rechnung aus der FAT-Beschreibung von Microsoft
            uint t1 = size - Reserved, t2 = (uint)(256 * spc + 2) / 2, fat = (t1 + t2 - 1) / t2;
            uint clusters = (size - Reserved - 2 * fat) / (uint)spc;

            f.Dir(files, 0, true, label);
            var used = f.next - Root;
            if (used + 10 > clusters) throw new UserException(L.T("Die Dateien passen nicht auf die Karte."));

            var id = (uint)f.rnd.Next(1, int.MaxValue);
            var bs = new byte[Sector];
            new byte[] { 0xEB, 0x58, 0x90 }.CopyTo(bs, 0); Encoding.ASCII.GetBytes("MSWIN4.1").CopyTo(bs, 3);
            P16(bs, 11, Sector); bs[13] = (byte)spc; P16(bs, 14, Reserved); bs[16] = 2; bs[21] = 0xF8; P16(bs, 24, 63); P16(bs, 26, 255);
            P32(bs, 28, Start); P32(bs, 32, size); P32(bs, 36, fat); P32(bs, 44, Root); P16(bs, 48, 1); P16(bs, 50, 6);
            bs[64] = 0x80; bs[66] = 0x29; P32(bs, 67, id); Encoding.ASCII.GetBytes(label.PadRight(11).Substring(0, 11)).CopyTo(bs, 71); Encoding.ASCII.GetBytes("FAT32   ").CopyTo(bs, 82);
            P16(bs, 510, 0xAA55);
            var fs = new byte[Sector]; P32(fs, 0, 0x41615252); P32(fs, 484, 0x61417272); P32(fs, 488, clusters - used); P32(fs, 492, f.next); P32(fs, 508, 0xAA550000);
            var res = new byte[Reserved * Sector];
            foreach (var o in new[] { 0, 6 }) { bs.CopyTo(res, o * Sector); fs.CopyTo(res, (o + 1) * Sector); P32(res, (o + 2) * Sector + 508, 0xAA550000); }

            var table = new byte[(long)fat * Sector];
            P32(table, 0, 0x0FFFFFF8); P32(table, 4, Eoc);
            foreach (var r in f.runs) { var n = (uint)((r.Length + f.cluster - 1) / f.cluster); for (uint i = 0; i < n; i++) P32(table, (int)(r.First + i) * 4, i == n - 1 ? Eoc : r.First + i + 1); }

            var mbr = new byte[Sector]; P32(mbr, 440, id);
            new byte[] { 0x80, 0xFE, 0xFF, 0xFF, 0x0C, 0xFE, 0xFF, 0xFF }.CopyTo(mbr, 446); P32(mbr, 454, Start); P32(mbr, 458, size); P16(mbr, 510, 0xAA55);

            long at = (long)Start * Sector, data = at + (Reserved + 2L * fat) * Sector;
            var l = new List<Piece> { new Piece { Pos = 0, Data = mbr }, new Piece { Pos = at, Data = res }, new Piece { Pos = at + res.Length, Data = table }, new Piece { Pos = at + res.Length + table.Length, Data = table } };
            foreach (var r in f.runs)
            {
                if (r.HostPath != null) { l.Add(new Piece { Pos = data + (long)(r.First - Root) * f.cluster, HostPath = r.HostPath, Name = r.Name, Length = r.Length }); continue; }
                var b = r.Data; if (b.Length % f.cluster != 0) Array.Resize(ref b, (b.Length / f.cluster + 1) * f.cluster);
                l.Add(new Piece { Pos = data + (long)(r.First - Root) * f.cluster, Data = b, Name = r.Name, Length = r.Data.Length });
            }
            return l;
        }

        uint Take(long bytes) { var c = next; next += (uint)((bytes + cluster - 1) / cluster); return c; }

        /// <summary>Verzeichnis anlegen, danach alles, was darin liegt. Zurück kommt der erste Cluster.</summary>
        uint Dir(Node d, uint parent, bool root, string label)
        {
            var kids = d.Children.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
            var taken = new HashSet<string>(); var entries = new List<byte[]>(); var own = new Dictionary<Node, byte[]>();
            if (root) entries.Add(Entry(Encoding.ASCII.GetBytes(label.PadRight(11).Substring(0, 11)), 8, 0, DateTime.Now));
            else { entries.Add(Entry(Encoding.ASCII.GetBytes(".          "), 16, 0, d.Date)); entries.Add(Entry(Encoding.ASCII.GetBytes("..         "), 16, 0, d.Date)); }
            foreach (var k in kids)
            {
                bool lng; byte cas; var s = Short(k.Name, taken, out lng, out cas);
                if (lng) entries.AddRange(Long(k.Name, s));
                var e = Entry(s, k.IsDir ? 16 : 32, cas, k.Date); entries.Add(e); own[k] = e;
            }
            var run = new Run { First = Take(Math.Max(1, entries.Count) * 32 + 32) }; runs.Add(run); // + Endmarke
            if (!root) { SetFirst(entries[0], run.First); SetFirst(entries[1], parent); }
            foreach (var k in kids)
            {
                if (k.IsDir) { SetFirst(own[k], Dir(k, root ? 0 : run.First, false, null)); continue; }
                P32(own[k], 28, (uint)k.Length);
                if (k.Length == 0) continue;
                var r = new Run { First = Take(k.Length), Data = k.Data, HostPath = k.HostPath, Length = k.Length, Name = k.Name }; runs.Add(r); SetFirst(own[k], r.First);
            }
            run.Data = new byte[entries.Count * 32 + 32]; run.Length = run.Data.Length;
            for (int i = 0; i < entries.Count; i++) entries[i].CopyTo(run.Data, i * 32);
            return run.First;
        }

        static void SetFirst(byte[] e, uint c) { P16(e, 26, (int)(c & 0xFFFF)); P16(e, 20, (int)(c >> 16)); }

        static byte[] Entry(byte[] name, int attr, byte cas, DateTime t)
        {
            if (t.Year < 1980 || t.Year > 2107) t = DateTime.Now;
            var e = new byte[32]; name.CopyTo(e, 0); e[11] = (byte)attr; e[12] = cas;
            int tm = t.Hour << 11 | t.Minute << 5 | t.Second / 2, dt = t.Year - 1980 << 9 | t.Month << 5 | t.Day;
            P16(e, 14, tm); P16(e, 16, dt); P16(e, 18, dt); P16(e, 22, tm); P16(e, 24, dt); return e;
        }

        const string Good = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789$%'-_@~`!(){}^#&";

        static byte[] Short(string name, HashSet<string> taken, out bool lng, out byte cas)
        {
            var dot = name.LastIndexOf('.'); string b = dot > 0 ? name.Substring(0, dot) : name, x = dot > 0 ? name.Substring(dot + 1) : "";
            string B = b.ToUpperInvariant(), X = x.ToUpperInvariant(); cas = 0;
            Func<string, bool> one = s => s == s.ToUpperInvariant() || s == s.ToLowerInvariant();
            lng = !(B.Length > 0 && B.Length <= 8 && X.Length <= 3 && (B + X).All(c => Good.IndexOf(c) >= 0) && one(b) && one(x));
            if (!lng)
            {
                if (b != B) cas |= 8; if (x != X) cas |= 16;
                if (taken.Add(B.PadRight(8) + X.PadRight(3))) return Encoding.ASCII.GetBytes(B.PadRight(8) + X.PadRight(3));
                lng = true; cas = 0;
            }
            var bb = new string(B.Where(c => Good.IndexOf(c) >= 0).ToArray()); var xx = new string(X.Where(c => Good.IndexOf(c) >= 0).Take(3).ToArray());
            for (int i = 1; ; i++)
            {
                var tail = "~" + i; var s = (bb.Substring(0, Math.Min(bb.Length, 8 - tail.Length)) + tail).PadRight(8) + xx.PadRight(3);
                if (taken.Add(s)) return Encoding.ASCII.GetBytes(s);
            }
        }

        static IEnumerable<byte[]> Long(string name, byte[] s)
        {
            byte sum = 0; foreach (var c in s) sum = (byte)(((sum & 1) << 7) + (sum >> 1) + c);
            var at = new[] { 1, 3, 5, 7, 9, 14, 16, 18, 20, 22, 24, 28, 30 }; var n = (name.Length + 12) / 13;
            for (int i = n; i >= 1; i--)
            {
                var e = new byte[32]; e[0] = (byte)(i | (i == n ? 64 : 0)); e[11] = 15; e[13] = sum;
                for (int k = 0; k < 13; k++) { var p = (i - 1) * 13 + k; P16(e, at[k], p < name.Length ? name[p] : p == name.Length ? 0 : 0xFFFF); }
                yield return e;
            }
        }
    }
}
