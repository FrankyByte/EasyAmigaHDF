using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Hst.Amiga.FileSystems;
using Hst.Amiga.FileSystems.FastFileSystem;

namespace EasyAmigaHdf
{
    /// <summary>Datei oder Schublade mit Amiga-Eigenschaften, komplett im Speicher.</summary>
    public class Node
    {
        public string Name;
        public bool IsDir;
        public byte[] Data;
        public string HostPath; public long HostLength, HostOffset;   // Datei vom PC, wird erst beim Schreiben gelesen
        public long Length { get { return HostPath != null ? HostLength : Data.Length; } }
        public byte[] Bytes()
        {
            if (HostPath == null) return Data;
            var b = new byte[HostLength];
            using (var h = new FileStream(HostPath, System.IO.FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { h.Position = HostOffset; for (int n = 0, r; n < b.Length; n += r) if ((r = h.Read(b, n, b.Length - n)) <= 0) throw new EndOfStreamException(HostPath); }
            return b;
        }
        public ProtectionBits Bits = ProtectionBits.Read | ProtectionBits.Write | ProtectionBits.Executable | ProtectionBits.Delete;
        public DateTime Date = DateTime.Now;
        public string Comment = "";
        public readonly Dictionary<string, Node> Children = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);

        public static Node Dir(string name) { return new Node { Name = name, IsDir = true }; }

        public Node Find(string path)
        {
            var n = this;
            foreach (var p in path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries))
                if (!n.IsDir || !n.Children.TryGetValue(p, out n)) return null;
            return n;
        }

        public Node MakeDir(string path)
        {
            var n = this;
            foreach (var p in path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Node c;
                if (!n.Children.TryGetValue(p, out c)) n.Children[p] = c = Dir(p);
                if (!c.IsDir) throw new IOException(L.T("Ist eine Datei, keine Schublade: ") + path);
                n = c;
            }
            return n;
        }

        /// <summary>Datei ablegen. Eine vorhandene Datei wird ersetzt, ihre Schreibweise bleibt.</summary>
        public void Put(Node src, string newName = null)
        {
            var name = newName ?? src.Name;
            Node old;
            if (Children.TryGetValue(name, out old)) { if (old.IsDir) throw new IOException(L.T("Ist eine Schublade: ") + name); name = old.Name; }
            Children[name] = new Node { Name = name, Data = src.Data, Bits = src.Bits, Date = src.Date, Comment = src.Comment };
        }

        public void PutText(string name, string text)
        {
            Put(new Node { Name = name, Data = System.Text.Encoding.GetEncoding(28591).GetBytes(text) });
        }

        public void Remove(string path)
        {
            var i = path.LastIndexOf('/');
            var d = i < 0 ? this : Find(path.Substring(0, i));
            if (d != null) d.Children.Remove(path.Substring(i + 1));
        }

        /// <summary>Kopiert den Inhalt von src hierher. ".Z" wird dabei entpackt.</summary>
        public void Merge(Node src, Func<Node, bool> filter = null, bool recursive = true)
        {
            foreach (var c in src.Children.Values)
            {
                if (filter != null && !filter(c)) continue;
                if (c.IsDir) { if (recursive) MakeDir(c.Name).Merge(c); }
                else PutUnpacked(c);
            }
        }

        public void PutUnpacked(Node c)
        {
            if (c.Name.EndsWith(".Z", StringComparison.OrdinalIgnoreCase) && LzwZ.IsPacked(c.Data))
            {
                var name = c.Name.Substring(0, c.Name.Length - 2);
                Put(new Node { Name = name, Data = LzwZ.Unpack(c.Data), Bits = c.Bits, Date = c.Date, Comment = c.Comment });
            }
            else Put(c);
        }

        public void Count(ref int files, ref int dirs, ref long bytes)
        {
            foreach (var c in Children.Values)
            {
                if (c.IsDir) { dirs++; c.Count(ref files, ref dirs, ref bytes); }
                else { files++; bytes += c.Length; }
            }
        }
    }

    public static class Adf
    {
        public const int Size = 901120;

        public static string VolumeName(byte[] adf)
        {
            if (adf.Length != Size || adf[0] != 'D' || adf[1] != 'O' || adf[2] != 'S') return null;
            const int root = 880 * 512;
            if (adf[root + 3] != 2 || adf[root + 511] != 1) return null;
            int len = adf[root + 432];
            if (len < 1 || len > 30) return null;
            return System.Text.Encoding.GetEncoding(28591).GetString(adf, root + 433, len);
        }

        public static async Task<Node> Read(byte[] adf)
        {
            var vol = await FastFileSystemVolume.MountAdf(new MemoryStream(adf, false));
            var root = Node.Dir(vol.Name);
            await ReadDir(vol, "/", root);
            return root;
        }

        private static async Task ReadDir(IFileSystemVolume vol, string path, Node dir)
        {
            await vol.ChangeDirectory(path == "/" ? path : path.TrimEnd('/'));
            var entries = (await vol.ListEntries()).ToList();
            foreach (var e in entries)
            {
                var n = new Node { Name = e.Name, Bits = e.ProtectionBits, Date = e.Date, Comment = e.Comment ?? "" };
                dir.Children[e.Name] = n;
                if (e.Type == EntryType.File)
                {
                    using (var s = await vol.OpenFile(e.Name, Hst.Amiga.FileSystems.FileMode.Read, false, true))
                    {
                        var data = new byte[e.Size];
                        var p = 0;
                        while (p < data.Length)
                        {
                            var r = s.Read(data, p, data.Length - p);
                            if (r <= 0) throw new IOException(L.T("Lesefehler in ") + path + e.Name);
                            p += r;
                        }
                        n.Data = data;
                    }
                }
                else if (e.Type == EntryType.Dir) n.IsDir = true;
                else dir.Children.Remove(e.Name);
            }
            foreach (var n in dir.Children.Values.Where(x => x.IsDir).ToList())
                await ReadDir(vol, path + n.Name + "/", n);
        }
    }

    /// <summary>Entpackt Unix-compress-Dateien (.Z), wie sie auf den 3.2-Disketten liegen.</summary>
    public static class LzwZ
    {
        public static bool IsPacked(byte[] d) { return d != null && d.Length > 3 && d[0] == 0x1f && d[1] == 0x9d; }

        public static byte[] Unpack(byte[] d)
        {
            int maxBits = d[2] & 0x1f; bool block = (d[2] & 0x80) != 0;
            if (maxBits < 9 || maxBits > 16) throw new InvalidDataException(L.T("Unbekanntes .Z-Format"));
            var prefix = new int[1 << maxBits]; var suffix = new byte[1 << maxBits]; var stack = new byte[(1 << maxBits) + 1];
            for (int i = 0; i < 256; i++) suffix[i] = (byte)i;
            var o = new MemoryStream(d.Length * 3);
            int bits = 9, free = block ? 257 : 256, prev = -1; byte first = 0;
            long pos = 24, end = d.Length * 8L, groupStart = 24;
            while (pos + bits <= end)
            {
                int code = 0;
                for (int i = 0; i < bits; i++) if ((d[(pos + i) >> 3] >> (int)((pos + i) & 7) & 1) != 0) code |= 1 << i;
                pos += bits;
                if (block && code == 256)
                {
                    // Codes liegen in Gruppen zu 8, der Rest der Gruppe wird übersprungen
                    Align(ref pos, groupStart, bits); groupStart = pos;
                    bits = 9; free = 257; prev = -1;
                    // compress schreibt nach CLEAR den ersten Code wieder als Literal
                    continue;
                }
                int c = code, sp = 0;
                if (prev < 0)
                {
                    if (code > 255) throw new InvalidDataException(L.T(".Z-Datei beschädigt"));
                    first = (byte)code; o.WriteByte(first); prev = code; continue;
                }
                if (c >= free) { if (c > free) throw new InvalidDataException(L.T(".Z-Datei beschädigt")); stack[sp++] = first; c = prev; }
                while (c > 255) { stack[sp++] = suffix[c]; c = prefix[c]; }
                first = (byte)c; stack[sp++] = first;
                while (sp > 0) o.WriteByte(stack[--sp]);
                if (free < 1 << maxBits)
                {
                    prefix[free] = prev; suffix[free] = first; free++;
                    if (free == 1 << bits && bits < maxBits) { Align(ref pos, groupStart, bits); groupStart = pos; bits++; }
                }
                prev = code;
            }
            return o.ToArray();
        }

        private static void Align(ref long pos, long start, int bits)
        {
            long g = bits * 8, r = (pos - start) % g;
            if (r != 0) pos += g - r;
        }
    }
}
