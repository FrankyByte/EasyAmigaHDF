using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace EasyAmigaHdf
{
    /// <summary>Block für Block lesen und schreiben. Für Tests gibt es das auch mit einer normalen Datei.</summary>
    public interface IBlocks : IDisposable
    {
        long Size { get; }
        void Read(long pos, byte[] buf, int count);
        void Write(long pos, byte[] buf, int count);
        void Flush();
    }

    public class FileBlocks : IBlocks
    {
        readonly FileStream f;
        public FileBlocks(string path) { f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite); }
        public long Size { get { return f.Length; } }
        public void Read(long pos, byte[] buf, int count) { f.Position = pos; CardWriter.Fill(f, buf, count); }
        public void Write(long pos, byte[] buf, int count) { f.Position = pos; f.Write(buf, 0, count); }
        public void Flush() { f.Flush(true); }
        public void Dispose() { f.Dispose(); }
    }

    /// <summary>Schreibt eine HDF auf eine Karte und liest sie danach zum Vergleich zurück.</summary>
    public class CardWriter
    {
        public const int Block = 1 << 20;
        public Action<int, string> Progress = (p, s) => { };
        public Action<string> Note = s => { };   // Zeilen fürs Statusfenster
        public CancellationToken Cancel = CancellationToken.None;
        /// <summary>Alles ist geschrieben, es wird nur noch verglichen.</summary>
        public volatile bool Written;

        public static void Fill(Stream s, byte[] b, int count)
        {
            for (int n = 0, r; n < count; n += r) if ((r = s.Read(b, n, count - n)) <= 0) throw new EndOfStreamException(L.T("Die HDF ist kürzer als erwartet."));
        }

        static bool Zero(byte[] b, int n) { for (int i = 0; i < n; i++) if (b[i] != 0) return false; return true; }
        static bool Same(byte[] a, byte[] b, int n) { for (int i = 0; i < n; i++) if (a[i] != b[i]) return false; return true; }

        /// <summary>Eine HDF für echte Amigas hat in den ersten 16 Blöcken einen RDB. Zurück kommt, wofür sie erstellt wurde, null bei Version 1.6 und älter.</summary>
        public static Target CheckHdf(string path)
        {
            if (!File.Exists(path)) throw new UserException(L.T("Die HDF gibt es nicht: ") + path);
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (f.Length < 1048576 || f.Length % 512 != 0) throw new UserException(L.T("Das ist keine passende HDF: ") + path);
                var b = new byte[16 * 512]; Fill(f, b, b.Length);
                for (int i = 0; i < 16; i++) if (Encoding.ASCII.GetString(b, i * 512, 4) == "RDSK") return Target.FromTag(Encoding.ASCII.GetString(b, i * 512 + 196, 16).Trim('\0', ' '));
            }
            throw new UserException(L.T("In der HDF ist keine Amiga-Partitionstabelle (RDB). Davon kann ein echter Amiga nicht starten:\n") + path);
        }

        /// <summary>Schreibt einzelne Stücke, das erste davon (Sektor 0) ganz zum Schluss, und vergleicht alles.</summary>
        public void Run(List<Fat32.Piece> pieces, IBlocks card)
        {
            var zero = new byte[Block]; var b = new byte[Block]; long sum = pieces.Sum(p => p.Size), done = 0;
            Note(L.T("Formatiere die Karte mit FAT32"));
            card.Write(0, zero, Block);
            card.Write((card.Size - Block) / 512 * 512, zero, Block);
            foreach (var check in new[] { false, true })
            {
                done = 0; if (check) Note(L.T("Lese die Karte zurück und vergleiche"));
                foreach (var p in pieces.Skip(1).Concat(pieces.Take(1)))
                {
                    if (!check && p.Name != null) Note(L.T("Kopiere ") + p.Name + "  (" + Package.SizeText(p.Length) + ")");
                    using (var h = p.HostPath == null ? null : new FileStream(p.HostPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16))
                    for (long at = 0; at < p.Size; at += Block)
                    {
                        var n = (int)Math.Min(Block, p.Size - at); var whole = (n + 511) / 512 * 512; var a = new byte[whole];
                        if (h == null) Array.Copy(p.Data, at, a, 0, n);
                        else try { Fill(h, a, n); } catch (EndOfStreamException) { throw new UserException(L.T("Diese Datei hat sich beim Kopieren geändert:\n") + p.HostPath); }
                        if (!check) card.Write(p.Pos + at, a, whole);
                        else { card.Read(p.Pos + at, b, whole); if (!Same(a, b, whole)) throw new UserException(L.T("Beim Vergleich stimmt der Inhalt nicht") + (p.Name == null ? "" : " (" + p.Name + ")") + L.T(". Die Karte ist wahrscheinlich defekt. Bitte eine andere nehmen.")); }
                        done += n; Progress((int)((check ? 50 : 0) + done * 50 / sum), (check ? L.T("Vergleiche: ") : L.T("Schreibe: ")) + done / 1048576 + L.T(" von ") + sum / 1048576 + " MB");
                    }
                }
                card.Flush();
                if (check) Note(L.T("Vergleich stimmt"));
            }
        }

        public void Run(string hdf, IBlocks card)
        {
            using (var f = new FileStream(hdf, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                long size = f.Length; var n = (int)((size + Block - 1) / Block);
                if (size > card.Size) throw new UserException(L.T("Die HDF ist größer als die Karte."));
                byte[] a = new byte[Block], b = new byte[Block], zero = new byte[Block];
                Func<int, int> len = i => (int)Math.Min(Block, size - (long)i * Block);
                var written = new bool[n]; var many = 0;

                // Den Anfang erst leeren und ganz am Schluss schreiben. Bricht etwas ab, sieht man der Karte an, dass sie nicht fertig ist.
                card.Write(0, zero, len(0));
                // Am Ende kann noch die Kopie einer alten GPT-Partitionstabelle liegen
                if (card.Size - size >= Block) card.Write((card.Size - Block) / 512 * 512, zero, Block);

                for (int i = 1; i <= n; i++)
                {
                    Cancel.ThrowIfCancellationRequested();
                    var k = i == n ? 0 : i; var l = len(k); var pos = (long)k * Block;
                    f.Position = pos; Fill(f, a, l);
                    var need = true;
                    // Leere Bereiche nur schreiben, wenn auf der Karte noch etwas anderes steht. Das schont die Karte und geht schneller.
                    if (k != 0 && Zero(a, l)) { card.Read(pos, b, l); need = !Zero(b, l); }
                    if (need) { card.Write(pos, a, l); written[k] = true; many++; }
                    Progress((int)(i * 70L / n), L.T("Schreibe: ") + i + L.T(" von ") + n + " MB");
                }
                card.Flush(); Written = true;

                int done = 0;
                for (int i = 0; i < n; i++)
                {
                    if (!written[i]) continue;
                    Cancel.ThrowIfCancellationRequested();
                    var l = len(i); var pos = (long)i * Block;
                    f.Position = pos; Fill(f, a, l); card.Read(pos, b, l);
                    if (!Same(a, b, l)) throw new UserException(L.T("Beim Vergleich stimmt der Inhalt bei ") + i + L.T(" MB nicht. Die Karte ist wahrscheinlich defekt oder kleiner als angegeben. Bitte eine andere nehmen."));
                    done++; Progress(70 + (int)(done * 30L / many), L.T("Vergleiche: ") + done + L.T(" von ") + many + " MB");
                }
            }
        }
    }

    /// <summary>Eine eingesteckte Karte unter Windows.</summary>
    public class CardInfo
    {
        public int Number;
        public long Size;
        public string Name = "";
        public List<string> Letters = new List<string>();
        public List<string> Volumes = new List<string>();   // \\?\Volume{...}, auch ohne Buchstaben
        public string Content = "";

        public bool Fixed;   // USB, meldet sich aber nicht als Wechseldatenträger
        public string Question() { return L.T("Diese Karte wird komplett gelöscht:\n\n") + Mb + "\n" + Drives + "\n" + Name + (Content == "" ? "" : L.T("\nInhalt: ") + Content) + (Fixed ? L.T("\n\nSie meldet sich als feste USB-Platte. Das machen manche Kartenleser, es kann aber auch eine Festplatte sein!") : "") + L.T("\n\nIst das die richtige?"); }
        public string Drives { get { return Letters.Count == 0 ? L.T("ohne Laufwerksbuchstaben") : L.T("Laufwerk ") + string.Join(", ", Letters); } }
        public override string ToString() { return Mb + L.T("  ·  ") + Drives + L.T("  ·  ") + Name + (Content == "" ? "" : L.T("  ·  ") + Content) + (Fixed ? "  ·  feste USB-Platte" : ""); }
        public string Mb { get { return (Size / 1048576).ToString("N0") + " MB"; } }
        public bool SameAs(CardInfo o) { return o != null && o.Number == Number && o.Size == Size && o.Name == Name && o.Volumes.OrderBy(x => x).SequenceEqual(Volumes.OrderBy(x => x)); }
    }

    static class Win
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[] i, int il, byte[] o, int ol, out int ret, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetFilePointerEx(SafeFileHandle h, long pos, IntPtr np, uint method);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadFile(SafeFileHandle h, byte[] b, int n, out int done, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteFile(SafeFileHandle h, byte[] b, int n, out int done, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool FlushFileBuffers(SafeFileHandle h);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr FindFirstVolume(StringBuilder name, int len);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool FindNextVolume(IntPtr h, StringBuilder name, int len);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool FindVolumeClose(IntPtr h);

        const uint ReadWrite = 0xC0000000, Share = 3;

        static SafeFileHandle Open(string path, uint access) { return CreateFile(path, access, Share, IntPtr.Zero, 3, 0, IntPtr.Zero); }

        static byte[] Ask(SafeFileHandle h, uint code, byte[] input, int len)
        {
            var o = new byte[len]; int r;
            return DeviceIoControl(h, code, input, input == null ? 0 : input.Length, o, len, out r, IntPtr.Zero) ? o : null;
        }

        static string Str(byte[] b, int at)
        {
            var o = BitConverter.ToInt32(b, at); if (o <= 0 || o >= b.Length) return "";
            var e = Array.IndexOf(b, (byte)0, o); return Encoding.ASCII.GetString(b, o, (e < 0 ? b.Length : e) - o).Trim();
        }

        /// <summary>Nummer der Platte, auf der ein Volume liegt, sonst -1.</summary>
        static int DiskOf(string volume)
        {
            using (var h = Open(volume, 0))
            {
                if (h.IsInvalid) return -1;
                var b = Ask(h, 0x2D1080, null, 12);                      // IOCTL_STORAGE_GET_DEVICE_NUMBER
                return b == null || BitConverter.ToInt32(b, 0) != 7 ? -1 : BitConverter.ToInt32(b, 4); // 7 = FILE_DEVICE_DISK
            }
        }

        static List<string> AllVolumes()
        {
            var l = new List<string>(); var s = new StringBuilder(260);
            var h = FindFirstVolume(s, s.Capacity); if (h == new IntPtr(-1)) return l;
            do l.Add(s.ToString().TrimEnd('\\')); while (FindNextVolume(h, s, s.Capacity));
            FindVolumeClose(h); return l;
        }

        /// <summary>Nur Wechseldatenträger mit eingelegter Karte. Platten mit Windows, dem Tool oder der HDF sind nie dabei.</summary>
        /// <summary>Netzlaufwerke nicht fragen: Sie sind keine Karte, und wenn der Server schläft, dauert die Antwort lange.</summary>
        static bool Net(string root) { try { return new DriveInfo(root).DriveType == DriveType.Network; } catch (ArgumentException) { return false; } }

        public class Found { public List<CardInfo> Cards = new List<CardInfo>(); public List<string> Hidden = new List<string>(); }
        /// <summary>Sucht im Hintergrund, damit das Fenster nicht stehen bleibt.</summary>
        public static Task<Found> Search(string hdf)
        {
            return Task.Run(() =>
            {
                var f = new Found();
                try { f.Cards = Cards(hdf, out f.Hidden); }
                catch (Exception e) { f.Cards = new List<CardInfo>(); f.Hidden = new List<string> { L.T("Die Laufwerke lassen sich nicht abfragen: ") + e.Message }; }
                return f;
            });
        }

        public static List<CardInfo> Cards(string hdf, out List<string> hidden)
        {
            hidden = new List<string>(); var empty = 0;
            var never = new HashSet<int>();
            foreach (var p in new[] { Environment.SystemDirectory, Application.ExecutablePath, hdf, Path.GetTempPath() })
            {
                var root = string.IsNullOrEmpty(p) ? null : Path.GetPathRoot(Path.GetFullPath(p));
                if (root != null && root.Length >= 2 && root[1] == ':' && !Net(root)) never.Add(DiskOf(@"\\.\" + root.Substring(0, 2)));
            }
            var vols = AllVolumes().Select(v => new { v, d = DiskOf(v) }).ToList();
            var drives = DriveInfo.GetDrives().Where(d => d.DriveType != DriveType.Network).Select(d => new { d, n = DiskOf(@"\\.\" + d.Name.Substring(0, 2)) }).ToList();
            var r = new List<CardInfo>();
            for (int n = 0; n < 64; n++)
            {
                using (var h = Open(@"\\.\PhysicalDrive" + n, 0))
                {
                    if (h.IsInvalid) continue;
                    var q = Ask(h, 0x2D1400, new byte[12], 1024);        // IOCTL_STORAGE_QUERY_PROPERTY
                    if (q == null) continue;
                    var bus = BitConverter.ToInt32(q, 28);
                    var loose = q[10] != 0 || bus == 12 || bus == 13;    // Wechselmedium, SD- oder MMC-Karte
                    if (!loose && bus != 7) continue;                    // nicht über USB, also eine eingebaute Platte
                    var g = Ask(h, 0x700A0, null, 256);                  // IOCTL_DISK_GET_DRIVE_GEOMETRY_EX
                    if (g == null || BitConverter.ToInt32(g, 20) != 512) { if (loose) empty++; continue; } // Kartenleser ohne Karte
                    var c = new CardInfo { Number = n, Size = BitConverter.ToInt64(g, 24), Name = (Str(q, 12) + " " + Str(q, 16)).Trim() };
                    if (c.Size < 1048576) continue;
                    c.Volumes = vols.Where(v => v.d == n).Select(v => v.v).ToList();
                    foreach (var d in drives.Where(d => d.n == n))
                    {
                        c.Letters.Add(d.d.Name.Substring(0, 2));
                        try
                        {
                            if (d.d.IsReady && c.Content == "") c.Content = (d.d.VolumeLabel == "" ? "" : "\"" + d.d.VolumeLabel + "\", ") + (d.d.TotalSize - d.d.TotalFreeSpace) / 1048576 + L.T(" MB belegt");
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                    c.Fixed = !loose;
                    if (never.Contains(n)) { hidden.Add(L.T("Nicht in der Liste: ") + c + L.T(". Darauf liegt das Tool, Windows oder die HDF.")); continue; }
                    if (c.Fixed && c.Size > 137438953472) { hidden.Add(L.T("Nicht in der Liste: ") + c.Mb + ", " + c.Drives + ", " + c.Name + L.T(". Das ist eine USB-Festplatte.")); continue; }
                    r.Add(c);
                }
            }
            if (r.Count == 0 && empty > 0) hidden.Add(L.T("Kartenleser gefunden, aber es steckt keine lesbare Karte darin."));
            return r;
        }

        /// <summary>Startet das Tool mit Administratorrechten und wartet. null: abgelehnt.</summary>
        public static async Task<int?> RunAsAdmin(string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, args + " --sprache " + L.Code) { UseShellExecute = true, Verb = "runas" }))
                { await Task.Run(() => p.WaitForExit()); return p.ExitCode; }
            }
            catch (Win32Exception e) when (e.NativeErrorCode == 1223) { return null; }
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern uint QueryDosDevice(string name, StringBuilder target, int len);

        /// <summary>Mit subst angelegte Laufwerke gibt es für den Administrator nicht, deshalb den echten Pfad nehmen.</summary>
        public static string RealPath(string p)
        {
            var s = new StringBuilder(1024);
            if (p.Length < 3 || p[1] != ':' || QueryDosDevice(p.Substring(0, 2), s, s.Capacity) == 0) return p;
            var t = s.ToString(); if (!t.StartsWith(@"\??\")) return p;
            t = t.Substring(4); return (t.StartsWith(@"UNC\") ? @"\\" + t.Substring(4) : t).TrimEnd('\\') + p.Substring(2);
        }

        public static bool IsAdmin()
        {
            using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static readonly string Out = L.T("Die Karte ist ausgeworfen und kann heraus."), Flushed = L.T("Alles ist geschrieben und die Karte ist abgemeldet, du kannst sie herausnehmen. Der Kartenleser kann nicht auswerfen, deshalb bleibt sie in der Liste.");

        /// <summary>Schreibt alles fertig, meldet die Laufwerke ab und wirft die Karte aus. Der Kartenleser selbst bleibt angemeldet. false: Der Leser kann nicht auswerfen, die Karte ist aber abgemeldet.</summary>
        public static bool Eject(CardInfo c)
        {
            var locks = new List<SafeFileHandle>(); int r;
            try
            {
                foreach (var v in c.Volumes)
                {
                    var l = Open(v, ReadWrite); locks.Add(l);
                    if (l.IsInvalid) { var n = Marshal.GetLastWin32Error(); if (n == 5) throw new UnauthorizedAccessException(); throw new UserException(L.T("Die Karte lässt sich nicht öffnen: ") + new Win32Exception(n).Message); }
                    FlushFileBuffers(l); var ok = false;
                    for (int i = 0; i < 12 && !(ok = DeviceIoControl(l, 0x90018, null, 0, null, 0, out r, IntPtr.Zero)); i++) Thread.Sleep(250); // FSCTL_LOCK_VOLUME
                    if (!ok) throw new UserException(L.T("Ein anderes Programm benutzt die Karte noch. Bitte alle Fenster schließen, in denen sie offen ist, und noch einmal versuchen."));
                    if (!DeviceIoControl(l, 0x90020, null, 0, null, 0, out r, IntPtr.Zero)) throw new UserException(L.T("Die Karte lässt sich nicht abmelden: ") + new Win32Exception(Marshal.GetLastWin32Error()).Message); // FSCTL_DISMOUNT_VOLUME
                }
                using (var h = Open(@"\\.\PhysicalDrive" + c.Number, ReadWrite))
                {
                    if (h.IsInvalid) { var n = Marshal.GetLastWin32Error(); if (n == 5 && locks.Count == 0) throw new UnauthorizedAccessException(); if (n != 5) throw new UserException(L.T("Die Karte lässt sich nicht öffnen: ") + new Win32Exception(n).Message); }
                    else FlushFileBuffers(h);
                    foreach (var d in locks.Concat(new[] { h }).Where(x => !x.IsInvalid))
                    {
                        DeviceIoControl(d, 0x2D4804, new byte[1], 1, null, 0, out r, IntPtr.Zero);                 // IOCTL_STORAGE_MEDIA_REMOVAL: Entnahme erlauben
                        if (DeviceIoControl(d, 0x2D4808, null, 0, null, 0, out r, IntPtr.Zero)) return true;       // IOCTL_STORAGE_EJECT_MEDIA
                    }
                }
                return false;
            }
            finally { foreach (var l in locks) l.Dispose(); }
        }

        /// <summary>Auswerfen im Prozess mit Administratorrechten. 0: ausgeworfen, 2: nur abgemeldet, 1: Fehler (schon gemeldet).</summary>
        public static int EjectAsAdmin(string number, string bytes)
        {
            try
            {
                int n; long size; List<string> hidden; if (!int.TryParse(number, out n) || !long.TryParse(bytes, out size)) return 1;
                var c = Cards(null, out hidden).FirstOrDefault(x => x.Number == n && x.Size == size);
                if (c == null) throw new UserException(L.T("Die Karte ist nicht mehr da. Bitte auf \"Neu suchen\" klicken."));
                return Eject(c) ? 0 : 2;
            }
            catch (UserException e) { MessageBox.Show(e.Message, "EasyAmigaHDF", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
            catch (UnauthorizedAccessException) { MessageBox.Show(L.T("Windows lässt das Auswerfen nicht zu."), "EasyAmigaHDF", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
        }

        /// <summary>Die ganze Karte. Sperrt vorher alle Laufwerke darauf, damit Windows nicht dazwischenschreibt.</summary>
        public class Disk : IBlocks
        {
            readonly SafeFileHandle h; readonly List<SafeFileHandle> locks = new List<SafeFileHandle>(); readonly long size;
            public long Size { get { return size; } }

            public Disk(CardInfo c, string path = null)
            {
                size = c.Size; int r;
                try
                {
                    foreach (var v in c.Volumes)
                    {
                        var l = Open(v, ReadWrite); locks.Add(l);
                        if (l.IsInvalid) throw Error(L.T("Das Laufwerk auf der Karte lässt sich nicht öffnen"));
                        var ok = false;
                        for (int i = 0; i < 20 && !(ok = DeviceIoControl(l, 0x90018, null, 0, null, 0, out r, IntPtr.Zero)); i++) Thread.Sleep(250); // FSCTL_LOCK_VOLUME
                        if (!ok)
                        {
                            // Ein offenes Explorer-Fenster reicht schon. Erst abmelden, dann noch einmal sperren.
                            DeviceIoControl(l, 0x90020, null, 0, null, 0, out r, IntPtr.Zero);
                            ok = DeviceIoControl(l, 0x90018, null, 0, null, 0, out r, IntPtr.Zero);
                        }
                        if (!ok) throw new UserException(L.T("Ein anderes Programm benutzt die Karte gerade. Bitte alle Fenster schließen, in denen sie offen ist, und noch einmal versuchen."));
                        if (!DeviceIoControl(l, 0x90020, null, 0, null, 0, out r, IntPtr.Zero)) throw Error(L.T("Die Karte lässt sich nicht freigeben")); // FSCTL_DISMOUNT_VOLUME
                    }
                    h = Open(path ?? @"\\.\PhysicalDrive" + c.Number, ReadWrite);
                    if (h.IsInvalid) throw Error(L.T("Die Karte lässt sich nicht zum Schreiben öffnen"));
                }
                catch { Dispose(); throw; }
            }

            static UserException Error(string s)
            {
                var n = Marshal.GetLastWin32Error();
                return new UserException(s + ": " + new Win32Exception(n).Message + (n == 19 ? L.T("\nBei SD-Karten den kleinen Schieber an der Seite prüfen.") : ""));
            }

            void Seek(long pos) { if (!SetFilePointerEx(h, pos, IntPtr.Zero, 0)) throw Error(L.T("Fehler auf der Karte")); }
            public void Read(long pos, byte[] b, int n) { int d; Seek(pos); if (!ReadFile(h, b, n, out d, IntPtr.Zero) || d != n) throw Error(L.T("Die Karte lässt sich bei ") + pos / 1048576 + L.T(" MB nicht lesen")); }
            public void Write(long pos, byte[] b, int n) { int d; Seek(pos); if (!WriteFile(h, b, n, out d, IntPtr.Zero) || d != n) throw Error(L.T("Die Karte lässt sich bei ") + pos / 1048576 + L.T(" MB nicht beschreiben")); }
            public void Flush() { FlushFileBuffers(h); }

            public void Dispose()
            {
                int r;
                if (h != null && !h.IsInvalid) { FlushFileBuffers(h); DeviceIoControl(h, 0x70140, null, 0, null, 0, out r, IntPtr.Zero); h.Dispose(); } // IOCTL_DISK_UPDATE_PROPERTIES
                foreach (var l in locks) l.Dispose();
            }
        }
    }

    /// <summary>Eigenes Fenster, läuft mit Administratorrechten. Ohne die lässt Windows niemanden direkt auf eine Karte schreiben.</summary>
    public class CardForm : Form
    {
        readonly string hdf; readonly long size;
        readonly ListBox list = new ListBox(); readonly Button bGo = new Button(), bScan = new Button(), bClose = new Button(), bEject = new Button();
        readonly ProgressBar bar = new ProgressBar(); readonly Label state = new Label();
        List<CardInfo> cards = new List<CardInfo>(); CancellationTokenSource running; CardWriter writer;

        public CardForm(string hdf, string shown)
        {
            this.hdf = hdf; size = new FileInfo(hdf).Length;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Segoe UI", 9f);
            Text = L.T("EasyAmigaHDF: auf Karte schreiben"); BackColor = Color.FromArgb(217, 217, 217); ClientSize = new Size(700, 340);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            var icon = new Label { Text = L.T("Für original Amiga"), Font = new Font("Segoe UI", 13f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 10) }; Controls.Add(icon);
            Controls.Add(new Label { Text = "HDF: " + shown + "  (" + (size / 1048576).ToString("N0") + L.T(" MB, vom ") + File.GetLastWriteTime(hdf).ToString("dd.MM.yyyy HH:mm") + ")", AutoEllipsis = true, Bounds = new Rectangle(14, 42, 672, 20) });
            Controls.Add(new Label { Text = L.T("Auf welche Karte? Es stehen nur Wechseldatenträger in der Liste."), AutoSize = true, Location = new Point(14, 70) });
            list.SetBounds(14, 92, 574, 94); list.IntegralHeight = false; list.HorizontalScrollbar = true; Controls.Add(list);
            Add(bScan, L.T("Neu suchen"), 596, 92, 90, 28);
            Controls.Add(new Label { Text = L.T("Achtung: Auf der gewählten Karte wird alles gelöscht."), ForeColor = Color.FromArgb(163, 32, 26), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoSize = true, Location = new Point(14, 194) });
            bar.SetBounds(14, 222, 672, 20); Controls.Add(bar);
            state.SetBounds(14, 248, 672, 36); Controls.Add(state);
            Add(bGo, L.T("Karte schreiben"), 14, 292, 180, 36); bGo.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); Add(bClose, L.T("Schließen"), 596, 292, 90, 36); Add(bEject, L.T("Sicher auswerfen"), 456, 292, 130, 36); bEject.Enabled = false; bEject.Click += async (s, e) => await Eject();
            bScan.Click += async (s, e) => await Scan(); bClose.Click += (s, e) => Close(); bGo.Click += async (s, e) => await Go();
            list.SelectedIndexChanged += (s, e) => Pick();
            FormClosing += (s, e) =>
            {
                if (running == null) return;
                e.Cancel = true;
                if (MessageBox.Show(this, writer != null && writer.Written ? L.T("Die Karte ist fertig geschrieben und wird gerade verglichen. Vergleich abbrechen? Die Karte ist benutzbar, nur eben nicht geprüft.") : L.T("Die Karte wird gerade beschrieben. Abbrechen? Sie ist dann nicht benutzbar, bis du sie neu schreibst."), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes && running != null) running.Cancel();
            };
            ResumeLayout(false); PerformLayout();
            Shown += async (s, e) => { Activate(); await Scan(); };
        }

        void Add(Button b, string t, int x, int y, int w, int h) { b.Text = t; b.BackColor = Color.FromArgb(240, 240, 240); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); b.SetBounds(x, y, w, h); Controls.Add(b); }

        async Task Scan()
        {
            if (!bScan.Enabled) return;
            bScan.Enabled = bGo.Enabled = bEject.Enabled = list.Enabled = false; state.ForeColor = Color.Black; state.Text = L.T("Suche Karten ...");
            var f = await Win.Search(hdf); if (IsDisposed) return;
            bScan.Enabled = list.Enabled = true; cards = f.Cards; var hidden = f.Hidden;
            list.Items.Clear(); foreach (var c in cards) list.Items.Add(c.ToString());
            Pick(); bar.Value = 0;
            if (cards.Count == 0) state.Text = hidden.Count > 0 ? string.Join("\n", hidden) : L.T("Keine Karte gefunden. Karte in den Kartenleser stecken und auf \"Neu suchen\" klicken.");
        }

        void Pick()
        {
            var c = list.SelectedIndex < 0 ? null : cards[list.SelectedIndex];
            bGo.Enabled = c != null && c.Size >= size; bEject.Enabled = c != null;
            state.ForeColor = c != null && c.Size < size ? Color.FromArgb(163, 32, 26) : Color.Black;
            state.Text = c == null ? L.T("Karte in der Liste anklicken.") : c.Size < size ? L.T("Die HDF passt nicht auf diese Karte. Erstell sie neu mit höchstens ") + c.Size / 1048576 / 10 * 10 + " MB." : L.T("Passt.");
        }

        async Task Eject()
        {
            if (running != null || list.SelectedIndex < 0) return;
            var c = cards[list.SelectedIndex]; string text = null, error = null;
            bGo.Enabled = bScan.Enabled = bEject.Enabled = list.Enabled = false; state.ForeColor = Color.Black; state.Text = L.T("Werfe die Karte aus ...");
            try { text = await Task.Run(() => Win.Eject(c)) ? Win.Out : Win.Flushed; }
            catch (UserException e) { error = e.Message; } catch (UnauthorizedAccessException) { error = L.T("Windows lässt das Auswerfen nicht zu."); }
            if (IsDisposed) return;
            bScan.Enabled = true; await Scan(); if (IsDisposed) return;
            state.ForeColor = error != null ? Color.FromArgb(163, 32, 26) : Color.FromArgb(24, 130, 60); state.Text = error ?? text;
        }

        async Task Go()
        {
            if (running != null) { running.Cancel(); return; }
            var c = cards[list.SelectedIndex];
            if (MessageBox.Show(this, c.Question(), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            // Zwischendurch könnte jemand die Karte gewechselt haben
            bGo.Enabled = bScan.Enabled = bEject.Enabled = list.Enabled = false; var now = await Win.Search(hdf); if (IsDisposed) return; bGo.Enabled = bScan.Enabled = bEject.Enabled = list.Enabled = true;
            if (!now.Cards.Any(c.SameAs)) { await Scan(); MessageBox.Show(this, L.T("Die Karte hat sich geändert. Bitte noch einmal auswählen."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            running = new CancellationTokenSource(); list.Enabled = bScan.Enabled = bClose.Enabled = bEject.Enabled = false; bGo.Text = L.T("Abbrechen"); state.ForeColor = Color.Black;
            string error = null; var stopped = false; var watch = Stopwatch.StartNew(); long last = -1000;
            var w = new CardWriter
            {
                Cancel = running.Token,
                Progress = (p, s) => { var t = watch.ElapsedMilliseconds; if (t - last < 200 && p < 100) return; last = t; BeginInvoke(new Action(() => { if (running == null) return; bar.Value = p; state.Text = s; if (writer.Written) bGo.Text = L.T("Vergleich abbrechen"); })); }
            };
            writer = w;
            try { await Task.Run(() => { using (var d = new Win.Disk(c)) w.Run(hdf, d); }); }
            catch (OperationCanceledException) { stopped = true; }
            catch (UserException e) { error = e.Message; }
            catch (Exception e) { error = L.T("Fehler: ") + e.Message; }
            running = null; list.Enabled = bScan.Enabled = bClose.Enabled = bEject.Enabled = true; bGo.Text = L.T("Karte schreiben");
            if (stopped && w.Written)
            {
                state.ForeColor = Color.FromArgb(150, 100, 0); state.Text = L.T("Fertig geschrieben, aber nicht zu Ende verglichen. Die Karte ist benutzbar. Macht der Amiga damit Fehler, schreib sie noch einmal mit Vergleich.");
                return;
            }
            if (error != null || stopped)
            {
                bar.Value = 0; state.ForeColor = Color.FromArgb(163, 32, 26); state.Text = stopped ? L.T("Abgebrochen. Die Karte ist jetzt nicht benutzbar, schreib sie noch einmal.") : L.T("Nicht fertig geworden.");
                if (error != null) MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            bar.Value = 100; state.Text = L.T("Fertig und verglichen. Die Karte kann jetzt in den Amiga.");
            if (MessageBox.Show(this, L.T("Die Karte ist fertig, der Vergleich hat gestimmt.\n\nJetzt sicher auswerfen?\n\nWenn Windows fragt, ob es die Karte formatieren soll: Abbrechen. Windows kann das Dateisystem vom Amiga nicht lesen."), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) await Eject();
        }

        /// <summary>Läuft im Prozess mit Administratorrechten.</summary>
        public static int Start(string hdf, string shown)
        {
            try
            {
                CardWriter.CheckHdf(hdf);
                if (!Win.IsAdmin()) throw new UserException(L.T("Zum Schreiben auf die Karte braucht das Tool Administratorrechte."));
                Application.Run(new CardForm(hdf, shown)); return 0;
            }
            catch (UserException e) { MessageBox.Show(e.Message, "EasyAmigaHDF", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
            catch (Exception e) { MessageBox.Show(L.T("Unerwarteter Fehler:\n\n") + e, "EasyAmigaHDF", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
        }
    }
}
