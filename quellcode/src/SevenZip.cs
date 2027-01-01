using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>Liest 7z-Archive mit LZMA, LZMA2 oder ohne Packen. Reicht für Archive, die mit den normalen Einstellungen von 7-Zip gemacht sind.</summary>
    public static class SevenZip
    {
        class Coder { public string Id; public byte[] Props = new byte[0]; }
        class Folder { public List<Coder> Coders = new List<Coder>(); public List<long> Sizes = new List<long>(); public int Parts = 1; public uint? Crc; }
        class Streams { public long PackPos; public List<long> Packed = new List<long>(); public List<Folder> Folders = new List<Folder>(); public List<long> Sizes = new List<long>(); public List<uint?> Crcs = new List<uint?>(); }

        class In
        {
            public byte[] B; public int P;
            public int Byte() { if (P >= B.Length) throw new InvalidDataException(L.T("7z-Archiv ist zu kurz")); return B[P++]; }
            public byte[] Bytes(long n) { if (n < 0 || n > B.Length - P) throw new InvalidDataException(L.T("7z-Archiv ist zu kurz")); var r = new byte[n]; Array.Copy(B, P, r, 0, n); P += (int)n; return r; }
            public long Num()
            {
                int first = Byte(), mask = 0x80; long v = 0;
                for (var i = 0; i < 8; i++) { if ((first & mask) == 0) return v | (long)(first & (mask - 1)) << 8 * i; v |= (long)Byte() << 8 * i; mask >>= 1; }
                return v;
            }
            public int Count() { var n = Num(); if (n < 0 || n > 1000000) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt")); return (int)n; }
            public uint U32() { return (uint)(Byte() | Byte() << 8 | Byte() << 16) | (uint)Byte() << 24; }
            public bool[] Bits(int n) { var r = new bool[n]; int b = 0, m = 0; for (var i = 0; i < n; i++) { if (m == 0) { b = Byte(); m = 0x80; } r[i] = (b & m) != 0; m >>= 1; } return r; }
            public bool[] AllOrBits(int n) { return Byte() != 0 ? Enumerable.Repeat(true, n).ToArray() : Bits(n); }
        }

        public static Node Read(byte[] file)
        {
            if (file.Length < 32 || file[0] != '7' || file[1] != 'z' || file[2] != 0xBC || file[3] != 0xAF) throw new InvalidDataException(L.T("kein 7z-Archiv"));
            long at = BitConverter.ToInt64(file, 12), len = BitConverter.ToInt64(file, 20);
            if (at < 0 || len <= 0 || at > file.Length || len > file.Length || 32 + at + len > file.Length) throw new InvalidDataException(L.T("7z-Archiv ist nicht vollständig"));
            var h = new In { B = file.Skip((int)(32 + at)).Take((int)len).ToArray() };
            if (Crc(h.B, 0, h.B.Length) != BitConverter.ToUInt32(file, 28)) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
            var id = h.Byte();
            while (id == 0x17) { var s = ReadStreams(h); h = new In { B = Unpack(file, s, 0) }; id = h.Byte(); }   // Verzeichnis selbst gepackt
            if (id != 1) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));

            Streams main = null; var names = new List<string>(); bool[] empty = null, emptyFile = null; var files = 0;
            for (id = h.Byte(); id != 0; id = h.Byte())
            {
                if (id == 4) main = ReadStreams(h);
                else if (id == 5)
                {
                    files = h.Count(); empty = new bool[files]; emptyFile = new bool[files];
                    for (var t = h.Num(); t != 0; t = h.Num())
                    {
                        var d = new In { B = h.Bytes(h.Num()) };
                        if (t == 0x0E) empty = d.Bits(files);
                        else if (t == 0x0F) { var x = d.Bits(empty.Count(q => q)); for (int i = 0, k = 0; i < files; i++) if (empty[i]) emptyFile[i] = x[k++]; }
                        else if (t == 0x11)
                        {
                            if (d.Byte() != 0) throw new InvalidDataException(L.T("7z-Archiv: Namen fehlen"));
                            for (var i = 0; i < files; i++) { var s = new StringBuilder(); for (; ; ) { var c = d.Byte() | d.Byte() << 8; if (c == 0) break; s.Append((char)c); } names.Add(s.ToString()); }
                        }
                    }
                }
                else throw new InvalidDataException(L.T("7z-Archiv hat ein unbekanntes Format"));
            }
            if (names.Count != files) throw new InvalidDataException(L.T("7z-Archiv: Namen fehlen"));

            var root = Node.Dir(""); int folder = -1, left = 0, stream = 0; byte[] data = null; long pos = 0;
            for (var i = 0; i < files; i++)
            {
                var p = names[i].Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                var bad = p.Length == 0 || p.Any(x => x == ".." || x.Contains(":"));
                byte[] content = null;
                if (!empty[i])
                {
                    if (main == null) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    while (left == 0) { if (++folder >= main.Folders.Count) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt")); left = main.Folders[folder].Parts; if (left > 0) { data = Unpack(file, main, folder); pos = 0; } }
                    var n = main.Sizes[stream]; if (n < 0 || pos + n > data.Length) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    content = new byte[n]; Array.Copy(data, pos, content, 0, n); pos += n; left--;
                    if (main.Crcs[stream] != null && Crc(content, 0, content.Length) != main.Crcs[stream]) throw new InvalidDataException(L.T("Prüfsumme stimmt nicht: ") + names[i]);
                    stream++;
                }
                else if (emptyFile[i]) content = new byte[0];
                if (bad) continue;
                if (content == null) root.MakeDir(string.Join("/", p));
                else root.MakeDir(string.Join("/", p.Take(p.Length - 1))).Put(new Node { Name = p[p.Length - 1], Data = content });
            }
            return root;
        }

        static Streams ReadStreams(In h)
        {
            var s = new Streams(); var id = h.Byte();
            if (id == 6)
            {
                s.PackPos = h.Num(); var n = h.Count();
                for (id = h.Byte(); id != 0; id = h.Byte())
                    if (id == 9) for (var i = 0; i < n; i++) s.Packed.Add(h.Num());
                    else if (id == 10) foreach (var b in h.AllOrBits(n)) { if (b) h.U32(); }
                    else throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                id = h.Byte();
            }
            if (id == 7)
            {
                if (h.Byte() != 11) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                var n = h.Count(); if (h.Byte() != 0) throw new InvalidDataException(L.T("7z-Archiv hat ein unbekanntes Format"));
                for (var i = 0; i < n; i++)
                {
                    var f = new Folder(); var c = h.Count();
                    for (var k = 0; k < c; k++)
                    {
                        var flag = h.Byte(); var m = new Coder { Id = BitConverter.ToString(h.Bytes(flag & 15)).Replace("-", "") };
                        if ((flag & 0x10) != 0) throw Unsupported(); if ((flag & 0x20) != 0) m.Props = h.Bytes(h.Num());
                        f.Coders.Add(m);
                    }
                    if (c != 1) throw Unsupported();   // Filter und Verschlüsselung
                    s.Folders.Add(f);
                }
                if (h.Byte() != 12) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                foreach (var f in s.Folders) f.Sizes.Add(h.Num());
                for (id = h.Byte(); id != 0; id = h.Byte())
                    if (id == 10) { var b = h.AllOrBits(n); for (var i = 0; i < n; i++) if (b[i]) s.Folders[i].Crc = h.U32(); }
                    else throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                id = h.Byte();
            }
            if (id == 8)
            {
                id = h.Byte();
                if (id == 13) { foreach (var f in s.Folders) f.Parts = h.Count(); id = h.Byte(); }
                foreach (var f in s.Folders)
                {
                    long sum = 0;
                    for (var i = 0; i < f.Parts; i++) { var v = i == f.Parts - 1 ? f.Sizes[0] - sum : id == 9 ? h.Num() : 0; s.Sizes.Add(v); sum += v; }
                }
                if (id == 9) id = h.Byte();
                var need = s.Folders.Where(f => f.Parts != 1 || f.Crc == null).Sum(f => f.Parts); var crcs = new Queue<uint?>();
                for (; id != 0; id = h.Byte())
                    if (id == 10) { foreach (var b in h.AllOrBits(need)) crcs.Enqueue(b ? 1u : (uint?)null); var q = crcs.ToArray(); crcs.Clear(); foreach (var b in q) crcs.Enqueue(b == null ? (uint?)null : h.U32()); }
                    else throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                foreach (var f in s.Folders) for (var i = 0; i < f.Parts; i++) s.Crcs.Add(f.Parts == 1 && f.Crc != null ? f.Crc : crcs.Count > 0 ? crcs.Dequeue() : null);
                id = h.Byte();
            }
            else foreach (var f in s.Folders) { s.Sizes.Add(f.Sizes[0]); s.Crcs.Add(f.Crc); }
            if (id != 0) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
            return s;
        }

        static Exception Unsupported() { return new InvalidDataException(L.T("Das 7z-Archiv ist auf eine Art gepackt, die das Tool nicht kennt")); }

        static byte[] Unpack(byte[] file, Streams s, int n)
        {
            var f = s.Folders[n]; long at = 32 + s.PackPos + s.Packed.Take(n).Sum(), size = f.Sizes[0];
            if (n >= s.Packed.Count || at < 32 || s.Packed[n] < 0 || at + s.Packed[n] > file.Length || size < 0 || size > 1L << 30) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
            var c = f.Coders[0]; var o = new byte[size]; var end = at + s.Packed[n];
            if (c.Id == "00") Array.Copy(file, at, o, 0, size);
            else if (c.Id == "030101") { var d = new Lzma(file, (int)at, (int)end, o); d.Props(c.Props[0]); d.Start(); d.Run((int)size); }
            else if (c.Id == "21") Lzma2(file, (int)at, (int)end, o);
            else throw Unsupported();
            if (f.Crc != null && Crc(o, 0, o.Length) != f.Crc) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
            return o;
        }

        static void Lzma2(byte[] b, int p, int end, byte[] o)
        {
            var d = new Lzma(b, p, end, o);
            while (true)
            {
                if (p >= end) throw new InvalidDataException(L.T("7z-Archiv ist zu kurz"));
                int c = b[p++]; if (c == 0) break;
                if (end - p < (c >= 0x80 ? 5 : 2)) throw new InvalidDataException(L.T("7z-Archiv ist zu kurz"));
                if (c < 0x80)
                {
                    if (c > 2) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    var n = (b[p] << 8 | b[p + 1]) + 1; p += 2; if (n > end - p || n > o.Length - d.Pos) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    Array.Copy(b, p, o, d.Pos, n); d.Pos += n; p += n;
                }
                else
                {
                    var n = ((c & 0x1F) << 16 | b[p] << 8 | b[p + 1]) + 1; var packed = (b[p + 2] << 8 | b[p + 3]) + 1; p += 4;
                    var reset = c >> 5 & 3; if (reset >= 2) d.Props(b[p++]); if (reset >= 1) d.Reset();
                    if (packed > end - p || n > o.Length - d.Pos) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    d.In = p; d.Range(); d.Run(d.Pos + n); p += packed;
                }
            }
            if (d.Pos != o.Length) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
        }

        /// <summary>LZMA. Der Ausgabepuffer ist zugleich das Wörterbuch.</summary>
        class Lzma
        {
            readonly byte[] b, o; readonly int end; public int In, Pos;
            uint range, code; int lc, lp, pb, state, r0, r1, r2, r3; ushort[] lit = new ushort[0];
            readonly ushort[] match = new ushort[192], rep = new ushort[12], g0 = new ushort[12], g1 = new ushort[12], g2 = new ushort[12], rep0 = new ushort[192], slot = new ushort[256], spec = new ushort[128], align = new ushort[16], len = new ushort[514], rlen = new ushort[514];

            public Lzma(byte[] b, int p, int end, byte[] o) { this.b = b; In = p; this.end = end; this.o = o; }
            public void Props(int v) { if (v >= 225) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt")); lc = v % 9; v /= 9; lp = v % 5; pb = v / 5; lit = new ushort[0x300 << lc + lp]; }
            public void Start() { Reset(); Range(); }
            public void Reset()
            {
                foreach (var a in new[] { lit, match, rep, g0, g1, g2, rep0, slot, spec, align, len, rlen }) for (var i = 0; i < a.Length; i++) a[i] = 1024;
                state = r0 = r1 = r2 = r3 = 0;
            }
            public void Range() { range = 0xFFFFFFFF; code = 0; Next(); for (var i = 0; i < 4; i++) code = code << 8 | Next(); }
            uint Next() { if (In >= end) throw new InvalidDataException(L.T("7z-Archiv ist zu kurz")); return b[In++]; }

            int Bit(ushort[] p, int i)
            {
                uint v = p[i], bound = (range >> 11) * v; int r;
                if (code < bound) { range = bound; p[i] = (ushort)(v + (2048 - v >> 5)); r = 0; } else { range -= bound; code -= bound; p[i] = (ushort)(v - (v >> 5)); r = 1; }
                if (range < 1 << 24) { range <<= 8; code = code << 8 | Next(); }
                return r;
            }
            int Tree(ushort[] p, int at, int bits) { var m = 1; for (var i = 0; i < bits; i++) m = m << 1 | Bit(p, at + m); return m - (1 << bits); }
            int Back(ushort[] p, int at, int bits) { int m = 1, r = 0; for (var i = 0; i < bits; i++) { var x = Bit(p, at + m); m = m << 1 | x; r |= x << i; } return r; }
            // 0, 1: Auswahl; ab 2 je 16 x 8 kurz, 16 x 8 mittel, 256 lang
            int Length(ushort[] p, int ps) { return Bit(p, 0) == 0 ? 2 + Tree(p, 2 + ps * 8, 3) : Bit(p, 1) == 0 ? 10 + Tree(p, 130 + ps * 8, 3) : 18 + Tree(p, 258, 8); }

            public void Run(int to)
            {
                while (Pos < to)
                {
                    var ps = Pos & (1 << pb) - 1; int n;
                    if (Bit(match, state * 16 + ps) == 0)
                    {
                        var at = 0x300 * (((Pos & (1 << lp) - 1) << lc) + ((Pos > 0 ? o[Pos - 1] : 0) >> 8 - lc)); var m = 1;
                        if (state >= 7)
                        {
                            int mb = o[Src(r0)];
                            do { var x = mb >> 7 & 1; mb <<= 1; var y = Bit(lit, at + (1 + x << 8) + m); m = m << 1 | y; if (x != y) break; } while (m < 0x100);
                        }
                        while (m < 0x100) m = m << 1 | Bit(lit, at + m);
                        o[Pos++] = (byte)m; state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6; continue;
                    }
                    if (Bit(rep, state) == 0)
                    {
                        r3 = r2; r2 = r1; r1 = r0; n = Length(len, ps); state = state < 7 ? 7 : 10;
                        var s = Tree(slot, Math.Min(n - 2, 3) * 64, 6);
                        if (s < 4) r0 = s;
                        else
                        {
                            var bits = (s >> 1) - 1; r0 = (2 | s & 1) << bits;
                            if (s < 14) r0 += Back(spec, r0 - s, bits);
                            else { uint d = 0; for (var i = 0; i < bits - 4; i++) { range >>= 1; var x = code >= range ? 1u : 0; if (x == 1) code -= range; d = d << 1 | x; if (range < 1 << 24) { range <<= 8; code = code << 8 | Next(); } } r0 += (int)(d << 4) + Back(align, 0, 4); }
                        }
                        if (r0 == -1) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    }
                    else
                    {
                        if (Bit(g0, state) == 0) { if (Bit(rep0, state * 16 + ps) == 0) { o[Pos] = o[Src(r0)]; Pos++; state = state < 7 ? 9 : 11; continue; } }
                        else { int d; if (Bit(g1, state) == 0) d = r1; else { if (Bit(g2, state) == 0) d = r2; else { d = r3; r3 = r2; } r2 = r1; } r1 = r0; r0 = d; }
                        n = Length(rlen, ps); state = state < 7 ? 8 : 11;
                    }
                    var from = Src(r0); if (n > to - Pos) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt"));
                    while (n-- > 0) o[Pos++] = o[from++];
                }
            }
            int Src(int d) { if (d < 0 || d >= Pos) throw new InvalidDataException(L.T("7z-Archiv ist beschädigt")); return Pos - d - 1; }
        }

        static uint[] table;
        static uint Crc(byte[] b, int at, int n)
        {
            if (table == null) { var t = new uint[256]; for (uint i = 0; i < 256; i++) { var v = i; for (var k = 0; k < 8; k++) v = (v & 1) != 0 ? v >> 1 ^ 0xEDB88320 : v >> 1; t[i] = v; } table = t; }
            var c = 0xFFFFFFFF; for (var i = at; i < at + n; i++) c = table[(c ^ b[i]) & 255] ^ c >> 8; return ~c;
        }
    }
}
