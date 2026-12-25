using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Hst.Amiga;
using Hst.Amiga.Extensions;
using Hst.Amiga.FileSystems;
using Hst.Amiga.FileSystems.Pfs3;
using Hst.Amiga.FileSystems.Pfs3.Doctor;
using Hst.Amiga.RigidDiskBlocks;

namespace EasyAmigaHdf
{
    using Directory = System.IO.Directory;
    using File = System.IO.File;

    public class HdfJob
    {
        public string Target;
        public long SizeMb;
        public long SystemMb;          // 0 = nur eine Partition
        public bool InstallOs;
        public string AdfFolder;
        public bool GlowIcons;
        public string ClassicWb;       // null, "LITE" oder "68K"
        public string ToolsFolder;     // eigene Programme, kann leer sein
        public bool Opus;
        public bool Lha, Whdload;
        public List<string> Addons = new List<string>();   // Schlüssel aus Addon.All
        public string KickFolder;      // Kickstart-ROMs für WHDLoad
        public string ExtraFolder;     // optional, landet in der Schublade FrankyByte auf Work
    }

    public class HdfBuilder
    {
        // Der NanoMig rechnet Zylinder x 16 Köpfe x 63 Sektoren, der Zylinder passt in 16 Bit
        public const int Heads = 16, Sectors = 63;
        public const long CylBytes = Heads * Sectors * 512L;
        public const long MinMb = 64, MaxMb = 65535L * CylBytes / 1048576;
        public const long MinOsMb = 100, MinCwbMb = 150;

        /// <summary>Auf ganze Zylinder abgerundete Dateigröße.</summary>
        public static long ImageBytes(long mb)
        {
            var c = mb * 1048576 / CylBytes;
            // Der NanoMig liest Köpfe und Sektoren aus dem RDB. WinUAE und FS-UAE teilen Platten bis 512 MB selbst ein
            // und schneiden den Rest ab, dann findet PFS3 mit Kickstart 3.1 den letzten Block nicht. Also eine Größe ohne Rest nehmen.
            while (c > 64 && c <= 1040 && UaeRest(c * Heads * Sectors) != 0) c--;
            return c * CylBytes;
        }

        private static long UaeRest(long blocks)
        {
            foreach (var spt in new[] { 17, 63, 127 })
                for (var h = 4; h <= 16; h++) if (blocks / (h * spt) <= 1023) return blocks % (h * spt);
            return 0;
        }

        public Action<string> Log = s => { };
        public Action<int> Progress = p => { };
        public CancellationToken Cancel = CancellationToken.None;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, IntPtr i, int il, IntPtr o, int ol, out int ret, IntPtr ov);

        public static void Check(HdfJob j)
        {
            if (string.IsNullOrWhiteSpace(j.Target)) throw new UserException("Bitte wählen, wohin die HDF gespeichert werden soll.");
            if (j.SizeMb < MinMb || j.SizeMb > MaxMb) throw new UserException("Die Größe muss zwischen " + MinMb + " MB und " + MaxMb + " MB liegen.");
            if (j.SystemMb != 0 && (j.SystemMb < 32 || j.SystemMb > j.SizeMb - 32)) throw new UserException("Die Systempartition passt nicht zur Gesamtgröße.");
            if (j.InstallOs && (j.SystemMb == 0 ? j.SizeMb : j.SystemMb) < MinOsMb) throw new UserException("Für AmigaOS 3.2.3 muss die Systempartition mindestens " + MinOsMb + " MB haben.");
            if (j.InstallOs && !Directory.Exists(j.AdfFolder ?? "")) throw new UserException("Bitte den Ordner mit den AmigaOS-Disketten (ADF) wählen.");
            if (j.InstallOs && j.ClassicWb != null && (j.SystemMb == 0 ? j.SizeMb : j.SystemMb) < MinCwbMb) throw new UserException("Für ClassicWB muss die Systempartition mindestens " + MinCwbMb + " MB haben.");
            if (!string.IsNullOrEmpty(j.ExtraFolder) && !Directory.Exists(j.ExtraFolder)) throw new UserException("Den Ordner mit den eigenen Dateien gibt es nicht: " + j.ExtraFolder);
            if (j.InstallOs && !string.IsNullOrEmpty(j.ToolsFolder) && !Directory.Exists(j.ToolsFolder)) throw new UserException("Den Tools-Ordner gibt es nicht: " + j.ToolsFolder);
            if (j.InstallOs && j.Whdload && !string.IsNullOrEmpty(j.KickFolder) && !Directory.Exists(j.KickFolder)) throw new UserException("Den Kickstart-Ordner gibt es nicht: " + j.KickFolder);
            var full = Path.GetFullPath(j.Target);
            if (!Directory.Exists(Path.GetDirectoryName(full))) throw new UserException("Den Zielordner gibt es nicht.");
            DriveInfo di = null;
            try { di = new DriveInfo(Path.GetPathRoot(full)); } catch (ArgumentException) { }
            if (di != null && di.IsReady)
            {
                var need = ImageBytes(j.SizeMb);
                if (di.DriveFormat.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) && need >= 4L * 1073741824 - 1)
                    throw new UserException("Das Ziellaufwerk ist mit " + di.DriveFormat + " formatiert. Dort passt keine Datei mit 4 GB oder mehr. Bitte exFAT nehmen.");
                var free = di.AvailableFreeSpace + (File.Exists(full) ? new FileInfo(full).Length : 0);
                if (free < need) throw new UserException("Auf " + di.Name + " sind nur " + free / 1048576 + " MB frei.");
            }
        }

        public async Task Run(HdfJob j)
        {
            Check(j);
            Node os = null, extra = null;
            Progress(1);
            if (j.InstallOs)
            {
                Log("Suche Disketten in " + j.AdfFolder);
                var disks = Workbench.Scan(j.AdfFolder);
                os = await Workbench.Build(disks, j.GlowIcons && j.ClassicWb == null, Log, p => { Progress(1 + p * 24 / 100); Cancel.ThrowIfCancellationRequested(); });
                var places = Package.Places(j.ToolsFolder);
                // Was ClassicWB schon hat oder nicht verträgt, wird nie zusätzlich installiert
                var no = EasyAmigaHdf.ClassicWb.Blocked(j.ClassicWb);
                if (j.ClassicWb != null) await EasyAmigaHdf.ClassicWb.Install(os, j.ClassicWb, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Opus && !no.ContainsKey("opus")) await EasyAmigaHdf.Opus.Install(os, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Lha && !no.ContainsKey("lha")) await Extras.InstallLha(os, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Whdload) await Extras.InstallWhdload(os, j.KickFolder, places, Log);
                var addons = Addon.Resolve(j.Addons.Where(a => !no.ContainsKey(a))).Where(a => !no.ContainsKey(a.Key)).ToList();
                if (addons.Count > 0) await Addon.InstallAll(os, addons, places, j.SystemMb > 0 ? "Work:" : "SYS:FrankyByte", j.ClassicWb, Log, Cancel);
                var own = OwnTools.Find(j.ToolsFolder);
                if (own.Count > 0) await OwnTools.Install(os, own, Log, Cancel);
                Cancel.ThrowIfCancellationRequested();
            }
            if (!string.IsNullOrEmpty(j.ExtraFolder))
            {
                extra = Node.Dir("Work");
                skipped = 0;
                ReadHostDir(new DirectoryInfo(j.ExtraFolder), extra.MakeDir("FrankyByte"), 0);
                extra.Put(new Node { Name = "FrankyByte.info", Data = Resource("FrankyByte.info") });
                if (skipped > 0) Log("Hinweis: " + skipped + " Einträge übersprungen (Name passt nicht zum Amiga).");
            }

            // Erst daneben schreiben. Eine vorhandene HDF wird nur ersetzt, wenn alles geklappt hat.
            var tmp = j.Target + ".neu";
            try
            {
                await Write(j, tmp, os, extra);
                if (File.Exists(j.Target)) File.Delete(j.Target);
                File.Move(tmp, j.Target);
            }
            catch
            {
                try { File.Delete(tmp); } catch (IOException) { }
                throw;
            }
            Progress(100);
            Log("Fertig: " + j.Target);
        }

        private async Task Write(HdfJob j, string path, Node os, Node extra)
        {
            var rdb = RigidDiskBlock.Create(ImageBytes(j.SizeMb));
            rdb.DiskVendor = "FRANKY"; rdb.DiskProduct = "EASYTANG HDF"; rdb.DiskRevision = "1.0";
            rdb.AddFileSystem("PDS3", Resource("pfs3aio"));
            if (j.SystemMb > 0) rdb.AddPartition("DH0", j.SystemMb * 1048576, bootable: true).AddPartition("DH1");
            else rdb.AddPartition("DH0", bootable: true);

            Log("Lege HDF an: " + rdb.DiskSize / 1048576 + " MB (" + rdb.Cylinders + " Zylinder, " + rdb.Heads + " Köpfe, " + rdb.Sectors + " Sektoren)");
            using (var f = new FileStream(path, System.IO.FileMode.Create, FileAccess.ReadWrite, FileShare.None, 1 << 16))
            {
                int r;
                // Auf NTFS als Sparse-Datei: spart minutenlanges Vollschreiben mit Nullen. exFAT kennt das nicht, dann passiert nichts.
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    DeviceIoControl(f.SafeFileHandle, 0x900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out r, IntPtr.Zero);
                await rdb.WriteToStream(f);
                var parts = rdb.PartitionBlocks.ToList();
                for (int i = 0; i < parts.Count; i++)
                {
                    Cancel.ThrowIfCancellationRequested();
                    var name = i == 0 ? "Workbench" : "Work";
                    Log("Formatiere " + parts[i].DriveName + ": als \"" + name + "\" mit PFS3");
                    await Pfs3Formatter.FormatPartition(f, parts[i], name);
                }
                Progress(30);
                if (os != null) { Log("Schreibe AmigaOS 3.2.3 auf DH0:"); await CopyTo(f, parts[0], os, 30, extra == null ? 92 : 65); }
                if (extra != null)
                {
                    var p = parts[parts.Count - 1];
                    Log("Schreibe eigene Dateien nach " + p.DriveName + ":FrankyByte");
                    await CopyTo(f, p, extra, os == null ? 30 : 65, 92);
                }
                f.Flush(true);

                Log("Prüfe das Dateisystem");
                foreach (var p in parts)
                {
                    var vol = Pfs3Doctor.OpenVolume(f, p);
                    var doc = await Pfs3Doctor.Run(vol, Mode.Check);
                    if (!Healthy(doc)) throw new UserException("Die Prüfung von " + p.DriveName + ": hat Fehler gefunden (" + doc.Result + ").");
                }
                Progress(99);
            }
        }

        private static bool Healthy(Pfs3Doctor d) { return d.Result == Error.None && d.Stats.NumErrors == 0; }

        private async Task CopyTo(FileStream f, PartitionBlock part, Node tree, int from, int to)
        {
            int files = 0, dirs = 0; long bytes = 0;
            tree.Count(ref files, ref dirs, ref bytes);
            var vol = await Pfs3Volume.Mount(f, part);
            try
            {
                if (bytes + (files + dirs) * 1024L > vol.Free) throw new UserException(part.DriveName + ": ist zu klein für " + bytes / 1048576 + " MB Daten.");
                long done = 0; int last = -1;
                await CopyDir(vol, "/", tree, n =>
                {
                    done += n + 1024;
                    var p = from + (int)((to - from) * Math.Min(1.0, done / (double)(bytes + files * 1024L + 1)));
                    if (p != last) { last = p; Progress(p); }
                });
            }
            finally { await vol.DisposeAsync(); }
            Log("  " + files + " Dateien, " + dirs + " Schubladen, " + (bytes / 1048576.0).ToString("0.0") + " MB");
        }

        private async Task CopyDir(IFileSystemVolume vol, string path, Node dir, Action<long> done)
        {
            await vol.ChangeDirectory(path == "/" ? path : path.TrimEnd('/'));
            foreach (var n in dir.Children.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                Cancel.ThrowIfCancellationRequested();
                if (n.IsDir) await vol.CreateDirectory(n.Name);
                else
                {
                    using (var s = await vol.OpenFile(n.Name, Hst.Amiga.FileSystems.FileMode.Write, true, true))
                    {
                        if (n.HostPath == null) s.Write(n.Data, 0, n.Data.Length);
                        else using (var h = File.OpenRead(n.HostPath)) h.CopyTo(s, 1 << 16);
                    }
                    done(n.Length);
                }
                if (!string.IsNullOrEmpty(n.Comment)) await vol.SetComment(n.Name, n.Comment);
                await vol.SetDate(n.Name, n.Date);
                await vol.SetProtectionBits(n.Name, n.Bits);
            }
            foreach (var n in dir.Children.Values.Where(x => x.IsDir)) await CopyDir(vol, path + n.Name + "/", n, done);
        }

        private int skipped;
        private void ReadHostDir(DirectoryInfo di, Node dir, int depth)
        {
            foreach (var e in di.GetFileSystemInfos())
            {
                Cancel.ThrowIfCancellationRequested();
                if ((e.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue;
                if (e.Name.Length > 100 || e.Name.Any(c => c < 32 || c > 255 || c == ':') || depth > 30 || dir.Children.ContainsKey(e.Name)) { skipped++; continue; }
                var n = new Node { Name = e.Name, Date = e.LastWriteTime.Year < 1978 ? DateTime.Now : e.LastWriteTime };
                dir.Children[e.Name] = n;
                var sub = e as DirectoryInfo;
                if (sub != null) { n.IsDir = true; ReadHostDir(sub, n, depth + 1); }
                else { n.HostPath = e.FullName; n.HostLength = ((FileInfo)e).Length; }
            }
        }

        public static byte[] Resource(string name)
        {
            using (var s = typeof(HdfBuilder).Assembly.GetManifestResourceStream(name))
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }
    }
}
