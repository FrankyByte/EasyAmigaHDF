using System;
namespace EasyAmigaHdf
{
    static class Cli
    {
        static Target Dev(string s) { var p = s.Split(','); return new Target { Model = Array.IndexOf(Target.Models, p[0]), Cpu = Array.IndexOf(Target.Cpus, p[1]), Kick = Array.IndexOf(Target.Kicks, p[2]) }; }

        // Für Tests: EasyAmigaHDF.exe --build ziel.hdf MB systemMB adfOrdner|- extraOrdner|- [glow|lite|68k|-] [toolsOrdner|-, schaltet Opus, WHDLoad und LHA ein] [kickOrdner] [Pakete, z. B. igame,sysinfo] [Gerät, z. B. a1200,68020,3.1]
        public static int Run(string[] a)
        {
            if (a[0] == "--karte-datei") // Test ohne echte Karte
            {
                try { CardWriter.CheckHdf(a[1]); using (var d = new FileBlocks(a[2])) new CardWriter { Progress = (p, s) => { if (p % 10 == 0) Console.WriteLine(p + " " + s); } }.Run(a[1], d); return 0; }
                catch (UserException e) { Console.WriteLine(L.T("FEHLER: ") + e.Message); return 1; }
            }
            Downloads.Load();
            if (a[0] == "--paket") // Paket für EasyAddGames: ziel.lha, Unterordner oder -, dann Ordner und Archive
            {
                try { var db = SpieleDb.Load(Package.Places(null), Console.WriteLine).GetAwaiter().GetResult(); var own = SpieleEigene.Load(); var rows = Spiele.PreviewNew(System.Linq.Enumerable.Skip(a, 3), db, own, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                    foreach (var r in rows) Console.WriteLine((r.Broken ? "- " : "+ ") + r.Title + " | " + r.Genre + " | " + r.State + " | " + r.File);
                    Console.WriteLine(NewPage.Pack(System.Linq.Enumerable.ToList(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(rows, r => !r.Broken), r => r.Path))), a[2] == "-" ? "" : a[2], a[1], db, own, System.Threading.CancellationToken.None, p => { }).GetAwaiter().GetResult() + " Spiele gepackt"); return 0; }
                catch (UserException e) { Console.WriteLine(L.T("FEHLER: ") + e.Message); return 1; }
            }
            if (a[0] == "--emu68-datei") // Test ohne echte Karte: Kartendatei, Gerät (0 bis 3), Kickstart, dazu Version (0, 1), HDMI (0 bis 10), Framethrower (aus, ein, c790, ganz)
            {
                try
                {
                    var rom = Emu68.ReadRom(a[3]); Console.WriteLine(rom.Text + " IDE=" + rom.Ide); if (!rom.Good) return 1;
                    var z = Emu68.For(int.Parse(a[2]), a.Length > 4 ? int.Parse(a[4]) : 0).Open(Package.Places(null), Console.WriteLine).GetAwaiter().GetResult();
                    var f = a.Length > 6 ? a[6] : "aus"; var pic = new Picture { Hdmi = a.Length > 5 ? int.Parse(a[5]) : 0, On = f != "aus", C790 = f == "c790", Smooth = f != "ganz", Scan = f == "ein" ? 1 : 0 };
                    using (var d = new FileBlocks(a[1])) new CardWriter { Note = Console.WriteLine }.Run(Fat32.Build(d.Size, Emu68.Files(z, rom.Data, int.Parse(a[2]), pic, a.Length > 7 && a[7] != "fat" ? AgaStorm.Read(a[7]) : null, a.Length > 7, a.Length > 8 ? a[8] : null), "EMU68"), d); return 0;
                }
                catch (UserException e) { Console.WriteLine(L.T("FEHLER: ") + e.Message); return 1; }
            }
            var b = new HdfBuilder { Log = Console.WriteLine };
            try
            {
                b.Run(new HdfJob { Target = a[1], SizeMb = long.Parse(a[2]), SystemMb = long.Parse(a[3]), InstallOs = a[4] != "-", AdfFolder = a[4],
                    ExtraFolder = a[5] == "-" ? null : a[5], GamesFolder = Environment.GetEnvironmentVariable("EASY_SPIELE"), DemosFolder = Environment.GetEnvironmentVariable("EASY_DEMOS"), GamesDb = Environment.GetEnvironmentVariable("EASY_DB") != "0", Alphabet = Environment.GetEnvironmentVariable("EASY_ABC") != "0", Minimal = Environment.GetEnvironmentVariable("EASY_ANSICHT") == "minimal", SavePath = Environment.GetEnvironmentVariable("EASY_SAVE"), QuitKey = int.Parse(Environment.GetEnvironmentVariable("EASY_QUIT") ?? "0"), IbKey = Environment.GetEnvironmentVariable("EASY_IBKEY"), GlowIcons = a.Length > 6 && a[6] == "glow", ClassicWb = a.Length > 6 && a[6] == "lite" ? "LITE" : a.Length > 6 && a[6] == "68k" ? "68K" : null, ToolsFolder = a.Length > 7 && a[7] != "-" ? a[7] : null,
                    Opus = a.Length > 7, Lha = a.Length > 7, Whdload = a.Length > 7, KickFolder = a.Length > 8 ? a[8] : null, For = a.Length > 10 ? Dev(a[10]) : new Target(), Stack = a.Length > 14 ? int.Parse(a[14]) : 0, Ssid = a.Length > 15 ? a[15] : "", RoadshowPath = a.Length > 21 ? a[21] : "", WlanKey = a.Length > 16 ? a[16] : "", Share = a.Length > 20 ? new Freigabe { Host = a[17], Share = a[18], User = a[19], Key = a[20] } : new Freigabe(), AgaStormPath = a.Length > 13 ? AgaStorm.Locate(a[13], new string[0]) : null, Screen = a.Length > 11 ? int.Parse(a[11]) : 0, Uae = a.Length > 12 && a[12] == "uae", OldEmu68 = a.Length > 12 && a[12] == "alt", Addons = a.Length > 9 ? new System.Collections.Generic.List<string>(a[9].Split(',')) : new System.Collections.Generic.List<string>() }).GetAwaiter().GetResult();
                return 0;
            }
            catch (UserException e) { Console.WriteLine(L.T("FEHLER: ") + e.Message); return 1; }
        }
    }
}
