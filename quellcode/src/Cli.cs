using System;
namespace EasyAmigaHdf
{
    static class Cli
    {
        // Für Tests: EasyAmigaHDF.exe --build ziel.hdf MB systemMB adfOrdner|- extraOrdner|- [glow|lite|68k|-] [toolsOrdner|-, schaltet Opus, WHDLoad und LHA ein] [kickOrdner] [Pakete, z. B. igame,sysinfo]
        public static int Run(string[] a)
        {
            Downloads.Load();
            var b = new HdfBuilder { Log = Console.WriteLine };
            try
            {
                b.Run(new HdfJob { Target = a[1], SizeMb = long.Parse(a[2]), SystemMb = long.Parse(a[3]), InstallOs = a[4] != "-", AdfFolder = a[4],
                    ExtraFolder = a[5] == "-" ? null : a[5], GlowIcons = a.Length > 6 && a[6] == "glow", ClassicWb = a.Length > 6 && a[6] == "lite" ? "LITE" : a.Length > 6 && a[6] == "68k" ? "68K" : null, ToolsFolder = a.Length > 7 && a[7] != "-" ? a[7] : null,
                    Opus = a.Length > 7, Lha = a.Length > 7, Whdload = a.Length > 7, KickFolder = a.Length > 8 ? a[8] : null, Addons = a.Length > 9 ? new System.Collections.Generic.List<string>(a[9].Split(',')) : new System.Collections.Generic.List<string>() }).GetAwaiter().GetResult();
                return 0;
            }
            catch (UserException e) { Console.WriteLine("FEHLER: " + e.Message); return 1; }
        }
    }
}
