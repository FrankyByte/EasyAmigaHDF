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
        public Freigabe Share = new Freigabe();
        public int Stack; public string RoadshowPath = "", Ssid = "", WlanKey = "";   // WLAN
        public string AgaStormPath;   // Archiv oder Ordner, null: nicht mit auf die Platte
        public int Screen;   // Eintrag aus Picasso.Screens
        public bool OldEmu68, Uae;   // Uae: nur zum Testen im Emulator
        public string IbKey;   // Key-Datei für IBrowse
        public string SavePath; // Schublade für die Spielstände von WHDLoad, leer: beim Spiel
        public int QuitKey;    // Taste zum Beenden für WHDLoad als Rawkey, 0: wie im Spiel
        public bool GlowIcons;
        public string ClassicWb;       // null, "LITE" oder "68K"
        public bool Alphabet = true;   // Spiele und Demos in Schubladen 0_9 und A bis Z
        public bool Minimal;           // ClassicWB mit aufgeräumtem Bildschirm
        public string ToolsFolder;     // eigene Programme, kann leer sein
        public bool Opus;
        public bool Lha, Whdload;
        public List<string> Addons = new List<string>();   // Schlüssel aus Addon.All
        public string KickFolder;      // Kickstart-ROMs für WHDLoad
        public Target For = new Target();
        public string DemosFolder;     // optional, landet in Work:Demos
        public string GamesFolder;     // optional, Spiele für iGame, landen in Work:Games
        public bool GamesDb = true;    // Titel, Genre usw. aus der WHDLoad-Database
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

        public static void CopySparse(string from, string to, Action<int> progress)
        {
            using (var a = new FileStream(from, System.IO.FileMode.Open, FileAccess.Read, FileShare.Read)) using (var b = new FileStream(to, System.IO.FileMode.Create, FileAccess.Write))
            {
                int r, n; var buf = new byte[1 << 20]; long done = 0; var last = -1;
                if (Environment.OSVersion.Platform == PlatformID.Win32NT) DeviceIoControl(b.SafeFileHandle, 0x900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out r, IntPtr.Zero);
                b.SetLength(a.Length);
                while ((n = a.Read(buf, 0, buf.Length)) > 0)
                {
                    var i = 0; while (i < n && buf[i] == 0) i++;
                    if (i < n) { b.Position = done; b.Write(buf, 0, n); }
                    done += n; var p = (int)(done * 100 / a.Length); if (p != last) progress(last = p);
                }
            }
        }

        public static void Check(HdfJob j)
        {
            if (string.IsNullOrWhiteSpace(j.Target)) throw new UserException(L.T("Bitte wählen, wohin die HDF gespeichert werden soll."));
            if (j.SizeMb < MinMb || j.SizeMb > MaxMb) throw new UserException(L.T("Die Größe muss zwischen ") + MinMb + L.T(" MB und ") + MaxMb + L.T(" MB liegen."));
            if (j.SystemMb != 0 && (j.SystemMb < 32 || j.SystemMb > j.SizeMb - 32)) throw new UserException(L.T("Die Systempartition passt nicht zur Gesamtgröße."));
            var se = j.For.SizeError(j.SizeMb, j.SystemMb); if (se != null) throw new UserException(se);
            if (j.InstallOs && j.ClassicWb == "LITE" && j.For.Cpu == 0) throw new UserException(L.T("ClassicWB LITE braucht einen 68020. Mit dem 68000 geht ClassicWB 68K."));
            if (j.InstallOs && (j.SystemMb == 0 ? j.SizeMb : j.SystemMb) < MinOsMb) throw new UserException(L.T("Für AmigaOS 3.2.3 muss die Systempartition mindestens ") + MinOsMb + L.T(" MB haben."));
            if (j.InstallOs && !Directory.Exists(j.AdfFolder ?? "")) throw new UserException(L.T("Bitte den Ordner mit den AmigaOS-Disketten (ADF) wählen."));
            if (j.InstallOs && j.ClassicWb != null && (j.SystemMb == 0 ? j.SizeMb : j.SystemMb) < MinCwbMb) throw new UserException(L.T("Für ClassicWB muss die Systempartition mindestens ") + MinCwbMb + L.T(" MB haben."));
            if (!string.IsNullOrEmpty(j.ExtraFolder) && !Directory.Exists(j.ExtraFolder)) throw new UserException(L.T("Den Ordner mit den eigenen Dateien gibt es nicht: ") + j.ExtraFolder);
            if (!string.IsNullOrEmpty(j.GamesFolder) && !Directory.Exists(j.GamesFolder)) throw new UserException(L.T("Den Ordner mit den Spielen gibt es nicht: ") + j.GamesFolder);
            if (!string.IsNullOrEmpty(j.DemosFolder) && !Directory.Exists(j.DemosFolder)) throw new UserException(L.T("Den Ordner mit den Demos gibt es nicht: ") + j.DemosFolder);
            if (j.InstallOs && !string.IsNullOrEmpty(j.ToolsFolder) && !Directory.Exists(j.ToolsFolder)) throw new UserException(L.T("Den Tools-Ordner gibt es nicht: ") + j.ToolsFolder);
            if (j.InstallOs && j.Whdload && !string.IsNullOrEmpty(j.KickFolder) && !Directory.Exists(j.KickFolder)) throw new UserException(L.T("Den Kickstart-Ordner gibt es nicht: ") + j.KickFolder);
            var full = Path.GetFullPath(j.Target);
            if (!Directory.Exists(Path.GetDirectoryName(full))) throw new UserException(L.T("Den Zielordner gibt es nicht."));
            DriveInfo di = null;
            try { di = new DriveInfo(Path.GetPathRoot(full)); } catch (ArgumentException) { }
            if (di != null && di.IsReady)
            {
                var need = ImageBytes(j.SizeMb);
                if (di.DriveFormat.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) && need >= 4L * 1073741824 - 1)
                    throw new UserException(L.T("Das Ziellaufwerk ist mit ") + di.DriveFormat + L.T(" formatiert. Dort passt keine Datei mit 4 GB oder mehr. Bitte exFAT nehmen."));
                var free = di.AvailableFreeSpace + (File.Exists(full) ? new FileInfo(full).Length : 0);
                if (free < need) throw new UserException(L.T("Auf ") + di.Name + L.T(" sind nur ") + free / 1048576 + L.T(" MB frei."));
            }
        }

        public async Task Run(HdfJob j)
        {
            Check(j); Package.Cancel = Cancel;
            Node os = null, extra = null;
            Progress(1);
            if (j.InstallOs)
            {
                Log(L.T("Suche Disketten in ") + j.AdfFolder);
                var disks = Workbench.Scan(j.AdfFolder);
                foreach (var m in j.For.Modules) if (disks.All(d => !d.Needed || d.Path != null) && disks.Any(d => d.Volume == m && d.Path == null))
                    throw new UserException(L.T("Für Kickstart ") + Target.Kicks[j.For.Kick] + L.T(" fehlt die Diskette ") + m + L.T(".\nOhne sie startet dieser Amiga nicht von der Festplatte. Leg die ADF in den Ordner mit den Disketten."));
                os = await Workbench.Build(disks, j.GlowIcons && j.ClassicWb == null, Log, p => { Progress(1 + p * 24 / 100); Cancel.ThrowIfCancellationRequested(); });
                var places = Package.Places(j.ToolsFolder);
                // Was ClassicWB schon hat oder nicht verträgt, wird nie zusätzlich installiert
                var no = j.For.Blocked(j.ClassicWb);
                if (j.ClassicWb != null) await EasyAmigaHdf.ClassicWb.Install(os, j.ClassicWb, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Opus && !no.ContainsKey("opus")) await EasyAmigaHdf.Opus.Install(os, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Lha && !no.ContainsKey("lha")) await Extras.InstallLha(os, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.For.CpuLibs) await Extras.InstallCpuLibs(os, places, Log);
                Cancel.ThrowIfCancellationRequested();
                if (j.Whdload) await Extras.InstallWhdload(os, j.KickFolder, places, Log);
                var addons = Addon.Resolve(j.Addons.Where(a => !no.ContainsKey(a))).Where(a => !no.ContainsKey(a.Key)).ToList();
                if (addons.Count > 0) await Addon.InstallAll(os, addons, places, j.SystemMb > 0 ? "Work:" : "SYS:FrankyByte", j, Log, Cancel);
                var save = j.SavePath ?? ""; if (j.SystemMb == 0) save = System.Text.RegularExpressions.Regex.Replace(save, "^(DH1|Work):", "SYS:", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                Extras.WhdPrefs(os, j.QuitKey, save, Log);
                if (save != "" && os.Find("C/WHDLoad") != null)
                {
                    var at = save.IndexOf(':'); var dev = save.Substring(0, at).ToUpperInvariant();
                    if (dev == "DH1" || dev == "WORK") (extra = extra ?? Node.Dir("Work")).MakeDir(save.Substring(at + 1)); else if (dev == "DH0" || dev == "SYS" || dev == "WORKBENCH") os.MakeDir(save.Substring(at + 1));
                }
                var own = OwnTools.Find(j.ToolsFolder);
                if (own.Count > 0)
                {
                    extra = extra ?? Node.Dir("Work"); var one = j.SystemMb == 0; var top = one ? extra.MakeDir("FrankyByte") : extra;
                    if (one) Drawer(os, extra, "FrankyByte");
                    await OwnTools.Install(os, top.MakeDir("Tools"), (one ? "FrankyByte" : "Work:").Replace(":", "") + "/Tools", own, Log, Cancel); AddonContext.Icon(os, top, "Tools");
                }
                if (Extras.AddGames(os)) Extras.InstallAddGames(os, await Db(j), Log);
                AddonContext.Menus(os);
                if (j.ClassicWb != null) EasyAmigaHdf.Opus.Drives(os);
                Extras.Keymap(os);
                // Leere Schublade für eigene Sachen in der Workbench-Partition (Wunsch von Franky)
                os.MakeDir("Franky"); Drawer(os, os, "Franky");
                Cancel.ThrowIfCancellationRequested();
            }
            if (!string.IsNullOrEmpty(j.ExtraFolder))
            {
                extra = extra ?? Node.Dir("Work");
                skipped = 0;
                ReadHostDir(new DirectoryInfo(j.ExtraFolder), extra.MakeDir("FrankyByte"), 0);
                Drawer(os, extra, "FrankyByte");
                if (skipped > 0) Log(L.T("Hinweis: ") + skipped + L.T(" Einträge übersprungen (Name passt nicht zum Amiga)."));
            }

            if (j.InstallOs && j.AgaStormPath != null && j.Addons.Contains("agastorm") && !j.For.Blocked(j.ClassicWb).ContainsKey("agastorm"))
            {
                Log(L.T("Entpacke AGA-STORM: ") + j.AgaStormPath); var a = await Task.Run(() => AgaStorm.Read(j.AgaStormPath)); Log("  AGA-STORM " + a.Version + L.T(" kommt in die Schublade AGA-Storm"));
                if (extra == null) extra = Node.Dir("Work"); extra.Merge(AgaStorm.ForDisk(a));
            }

            // Erst daneben schreiben. Eine vorhandene HDF wird nur ersetzt, wenn alles geklappt hat.
            var tmp = j.Target + ".neu"; var gtmp = j.Target + ".spiele";
            try
            {
                if (!string.IsNullOrEmpty(j.GamesFolder) || !string.IsNullOrEmpty(j.DemosFolder)) { if (extra == null) extra = Node.Dir("Work"); await Games(j, os, extra, gtmp); }
                if (os != null && j.ClassicWb != null) EasyAmigaHdf.ClassicWb.Desktop(os, extra, j.SystemMb == 0, j.Minimal, !string.IsNullOrEmpty(j.GamesFolder), !string.IsNullOrEmpty(j.DemosFolder));
                await Write(j, tmp, os, extra);
                if (File.Exists(j.Target)) File.Delete(j.Target);
                File.Move(tmp, j.Target);
            }
            catch
            {
                try { File.Delete(tmp); } catch (IOException) { }
                throw;
            }
            finally { foreach (var f in new[] { gtmp, gtmp + "2" }) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            Progress(100);
            Log(L.T("Fertig: ") + j.Target);
        }

        /// <summary>Icon für eine Schublade: dasselbe Bild wie bei den anderen Schubladen der gewählten Workbench. Ohne AmigaOS gibt es keins, dann das eigene.</summary>
        static void Drawer(Node os, Node top, string name)
        {
            if (os != null) AddonContext.Icon(os, top, name);
            if (top.Find(name + ".info") == null) top.Put(new Node { Name = name + ".info", Data = Resource("FrankyByte.info") });
        }

        SpieleDb db; bool dbTried;
        async Task<SpieleDb> Db(HdfJob j) { if (!dbTried && j.GamesDb) { dbTried = true; db = await SpieleDb.Load(Package.Places(j.ToolsFolder), Log); } return db; }

        /// <summary>Spiele nach Work:Games und Demos nach Work:Demos, bei nur einer Partition nach FrankyByte/Games und FrankyByte/Demos (ClassicWB hat selbst eine Schublade Games).</summary>
        private async Task Games(HdfJob j, Node os, Node extra, string tmp)
        {
            var one = j.SystemMb == 0; var top = one ? extra.MakeDir("FrankyByte") : extra; var root = one ? "SYS:FrankyByte/" : "Work:";
            if (one) Drawer(os, extra, "FrankyByte");
            var s = new Spiele { Log = Log, Cancel = Cancel, Own = SpieleEigene.Load() }; var room = (one ? j.SizeMb : j.SizeMb - j.SystemMb) * 1048576;
            Func<string, string, string, Task<Node>> read = async (from, name, file) =>
            {
                if (string.IsNullOrEmpty(from)) return null; Log((name == "Games" ? L.T("Spiele: ") : "Demos: ") + from); var d = top.MakeDir(name);
                Drawer(os, top, name);
                await s.Read(from, d, file, room); if (j.Alphabet) s.Sort(d, os, name, name == "Demos"); return d;
            };
            var g = await read(j.GamesFolder, "Games", tmp); var q = await read(j.DemosFolder, "Demos", tmp + "2");
            var db = await Db(j); if (g != null) s.Describe(g, db); if (q != null) s.Describe(q, db);
            if (db != null) Log("  " + s.Known + L.T(" in der Datenbank erkannt") + (s.Like > 0 ? L.T(", davon ") + s.Like + L.T(" über einen ähnlichen Namen") : ""));
            if (s.Mine > 0) Log("  " + s.Mine + L.T(" von dir zugeordnet"));
            int n; string gp = root + "Games", dp = root + "Demos"; var list = s.List(g, gp, q, dp, out n);
            if (s.Bad + s.Skipped > 0) Log(L.T("Hinweis: ") + (s.Bad > 0 ? s.Bad + L.T(" Archive nicht entpackt. ") : "") + (s.Skipped > 0 ? s.Skipped + L.T(" Einträge übersprungen (Name passt nicht zum Amiga).") : ""));
            if (s.Clipped > 0) Log(L.T("Hinweis: ") + s.Clipped + L.T(" Einträge stehen nicht in der Liste, ihr Pfad ist zu lang oder enthält ein Semikolon."));
            var i = os == null ? null : os.Find("Programs/iGame");
            if (i != null && n > 0) i.PutText("spiele.csv", list);   // iGame bildet den Namen aus der Sammlung "Spiele"
            var ag = n > 0 && AgLaunch.In(os); if (ag) { var it = s.Items(gp, dp); AgLaunch.Write(os, it, g == null ? null : gp, q == null ? null : dp); var no = AgLaunch.RunMenu(os, it); if (no > 0) Log(L.T("Hinweis: ") + no + L.T(" ohne eigenes Icon, die fehlen im Menü RUN. In AGLaunch stehen sie.")); }
            int m = s.Demos, k = n - m; var what = (g != null || k > 0 ? k + (k == 1 ? L.T(" Spiel") : L.T(" Spiele")) : "") + (g != null && q != null ? L.T(" und ") : "") + (q != null ? m + (m == 1 ? L.T(" Demo") : L.T(" Demos")) : "");
            Log("  " + what + L.T(" gefunden") + (n == 0 ? "" : i != null && ag ? L.T(", stehen in den Listen von iGame und AGLaunch") : i != null ? L.T(", stehen in der Liste von iGame") : ag ? L.T(", stehen in der Liste von AGLaunch") : L.T(", iGame ist nicht mit dabei")) + (s.Favs > 0 ? ", " + s.Favs + (s.Favs == 1 ? L.T(" Favorit") : L.T(" Favoriten")) : ""));
        }

        private async Task Write(HdfJob j, string path, Node os, Node extra)
        {
            var rdb = RigidDiskBlock.Create(ImageBytes(j.SizeMb));
            rdb.DiskVendor = "FRANKY"; rdb.DiskProduct = "EASYAMIGAHDF"; rdb.DiskRevision = "1.0";
            rdb.ControllerVendor = "FRANKY"; rdb.ControllerProduct = j.For.Tag; // daran erkennt "Auf Karte schreiben", wofür die HDF ist
            rdb.AddFileSystem("PDS3", Resource("pfs3aio"));
            if (j.SystemMb > 0) rdb.AddPartition("DH0", j.SystemMb * 1048576, bootable: true).AddPartition("DH1");
            else rdb.AddPartition("DH0", bootable: true);

            Log(L.T("Lege HDF an: ") + rdb.DiskSize / 1048576 + " MB (" + rdb.Cylinders + L.T(" Zylinder, ") + rdb.Heads + L.T(" Köpfe, ") + rdb.Sectors + L.T(" Sektoren)"));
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
                    Log(L.T("Formatiere ") + parts[i].DriveName + L.T(": als \"") + name + L.T("\" mit PFS3"));
                    await Pfs3Formatter.FormatPartition(f, parts[i], name);
                }
                Progress(30);
                if (os != null) { Log(L.T("Schreibe AmigaOS 3.2.3 auf DH0:")); await CopyTo(f, parts[0], os, 30, extra == null ? 92 : 65); }
                if (extra != null)
                {
                    var p = parts[parts.Count - 1];
                    Log(L.T("Schreibe nach ") + p.DriveName + ": " + string.Join(", ", extra.Children.Values.Where(q => q.IsDir).Select(q => q.Name)));
                    await CopyTo(f, p, extra, os == null ? 30 : 65, 92);
                }
                f.Flush(true);

                Log(L.T("Prüfe das Dateisystem"));
                foreach (var p in parts)
                {
                    var vol = Pfs3Doctor.OpenVolume(f, p);
                    var doc = await Pfs3Doctor.Run(vol, Mode.Check);
                    if (!Healthy(doc)) throw new UserException(L.T("Die Prüfung von ") + p.DriveName + L.T(": hat Fehler gefunden (") + doc.Result + ").");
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
                if (bytes + (files + dirs) * 1024L > vol.Free) throw new UserException(part.DriveName + L.T(": ist zu klein für ") + bytes / 1048576 + L.T(" MB Daten."));
                long done = 0; int last = -1;
                await CopyDir(vol, "/", tree, n =>
                {
                    done += n + 1024;
                    var p = from + (int)((to - from) * Math.Min(1.0, done / (double)(bytes + files * 1024L + 1)));
                    if (p != last) { last = p; Progress(p); }
                });
            }
            finally { await vol.DisposeAsync(); }
            Log("  " + files + L.T(" Dateien, ") + dirs + L.T(" Schubladen, ") + (bytes / 1048576.0).ToString("0.0") + " MB");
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
                        else if (n.HostLength < 1 << 24) { var b = n.Bytes(); s.Write(b, 0, b.Length); }
                        else using (var h = File.OpenRead(n.HostPath))
                        {
                            // auch aus der Zwischendatei mit den entpackten Spielen, deshalb Anfang und Länge
                            h.Position = n.HostOffset; var b = new byte[1 << 20]; int r;
                            for (var left = n.HostLength; left > 0; left -= r) { if ((r = h.Read(b, 0, (int)Math.Min(left, b.Length))) <= 0) throw new EndOfStreamException(n.HostPath); s.Write(b, 0, r); }
                        }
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
