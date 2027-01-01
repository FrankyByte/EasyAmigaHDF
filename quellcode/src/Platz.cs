using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace EasyAmigaHdf
{
    /// <summary>Wie viel Platz Ordner und Archive auf der Amiga-Platte brauchen. Von Archiven liest es nur die Köpfe, ausgepackt wird nichts.</summary>
    public static class Platz
    {
        const int Extra = 1024;   // je Datei und Schublade, so rechnet auch HdfBuilder beim Schreiben

        /// <summary>unpack: Archive zählen so viel, wie sie ausgepackt brauchen. In der Schublade eines Spiels bleiben sie gepackt.</summary>
        public static long Folder(DirectoryInfo d, bool unpack, CancellationToken stop, int depth = 0)
        {
            stop.ThrowIfCancellationRequested(); if (depth > 30) return 0;
            FileSystemInfo[] l; try { l = d.GetFileSystemInfos(); } catch (IOException) { return 0; } catch (UnauthorizedAccessException) { return 0; }
            if (l.Any(f => f is FileInfo && f.Name.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0)) unpack = false;
            long n = 0;
            foreach (var e in l.Where(x => (x.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) == 0))
            {
                var sub = e as DirectoryInfo;
                if (sub != null) n += Extra + Folder(sub, unpack, stop, depth + 1); else n += unpack && Regex.IsMatch(e.Name, @"\.(lha|lzh|lzx|zip)$", RegexOptions.IgnoreCase) ? Unpacked((FileInfo)e) : ((FileInfo)e).Length + Extra;
            }
            return n;
        }

        /// <summary>Größe ausgepackt. Lässt sich der Inhalt nicht lesen, das Doppelte vom Archiv.</summary>
        public static long Unpacked(FileInfo f)
        {
            try
            {
                using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096))
                {
                    var x = f.Extension.ToLowerInvariant(); var n = x == ".zip" ? Zip(s) : x == ".lzx" ? Lzx(s) : Lha(s); if (n > 0) return n;
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            return f.Length * 2;
        }

        static bool Read(Stream s, byte[] b, int at, int n) { for (int r; n > 0; at += r, n -= r) if ((r = s.Read(b, at, n)) <= 0) return false; return true; }
        static long U32(byte[] b, int p) { return BitConverter.ToUInt32(b, p); }

        static long Lha(Stream s)
        {
            long n = 0, pos = 0; var h = new byte[22];
            while (pos + 22 <= s.Length)
            {
                s.Position = pos; if (!Read(s, h, 0, 22) || h[0] == 0 && h[20] != 2) break;
                if (h[2] != '-' || h[6] != '-' || h[20] > 2) return 0;
                // Stufe 0 und 1: erstes Byte ohne die zwei am Anfang. Stufe 2: 16 Bit über alles
                n += U32(h, 11) + Extra; pos += (h[20] == 2 ? h[0] | h[1] << 8 : h[0] + 2) + U32(h, 7);
            }
            return n;
        }

        static long Lzx(Stream s)
        {
            var h = new byte[31]; if (!Read(s, h, 0, 10) || h[0] != 'L' || h[1] != 'Z' || h[2] != 'X') return 0; long n = 0, pos = 10;
            while (pos + 31 <= s.Length) { s.Position = pos; if (!Read(s, h, 0, 31)) break; n += U32(h, 2) + Extra; pos += 31 + h[14] + h[30] + U32(h, 6); }
            return n;
        }

        static long Zip(Stream s)
        {
            var b = new byte[(int)Math.Min(s.Length, 65557)]; s.Position = s.Length - b.Length; if (!Read(s, b, 0, b.Length)) return 0;
            var e = b.Length - 22; while (e >= 0 && U32(b, e) != 0x06054B50) e--; if (e < 0) return 0;
            long len = U32(b, e + 12), at = U32(b, e + 16), n = 0; if (len > 50000000 || at + len > s.Length) return 0;
            var d = new byte[len]; s.Position = at; if (!Read(s, d, 0, d.Length)) return 0;
            for (var p = 0; p + 46 <= d.Length && U32(d, p) == 0x02014B50; p += 46 + BitConverter.ToUInt16(d, p + 28) + BitConverter.ToUInt16(d, p + 30) + BitConverter.ToUInt16(d, p + 32)) n += U32(d, p + 24) + Extra;
            return n;
        }
    }
}
