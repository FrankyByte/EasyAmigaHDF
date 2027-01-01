using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>Picasso96 mit VideoCore.card: die Workbench kommt vom Raspberry Pi über HDMI. Dazu das Laufwerk für die SD-Karte, das AGA-STORM braucht.</summary>
    public static class Picasso
    {
        // Auswahl für die Workbench. Erster Eintrag: Grafikkarte ist da, die Workbench bleibt aber auf dem Amiga-Bild.
        public static readonly string[] Screens = { "amiga", "800x600", "960x540", "1024x768", "1280x720", "1280x1024", "1366x768", "1600x900", "1920x1080" };
        public static readonly string[] ScreenNames = Screens.Select((s, i) => i == 0 ? L.T("Amiga-Monitor") : "HDMI " + s).ToArray();
        public const int Standard = 0;

        public static readonly Package P96 = new Package { Key = "Picasso96", Name = "Picasso96", Files = new[] { "Picasso96.lha" }, DefaultUrl = "https://aminet.net/driver/video/Picasso96.lha", Ok = n => n.Find("Picasso96Install/Libs/Picasso96/rtg.library") != null && n.Find("Picasso96Install/Devs/Monitors/Picasso96.info") != null };
        // 26.0 braucht VideoCore.card ab 1.5, mit 1.0.7 läuft die wieder nicht
        public static readonly Package Card15 = new Package { Key = "VideoCore_15", Name = "VideoCore.card 1.5", Files = new[] { "VideoCore-1.5.card" }, DefaultUrl = "https://github.com/michalsc/Emu68/releases/download/v1.1.0-beta.1/VideoCore.card", Raw = true, Ok = n => CardOf(n) != null };
        public static readonly Package Card13 = new Package { Key = "VideoCore_13", Name = "VideoCore.card 1.3 (Emu68-tools)", Files = new[] { "Emu68-tools-1.1.zip" }, DefaultUrl = "https://github.com/michalsc/Emu68-tools/releases/download/v1.1/Emu68-tools.zip", Zip = true, Ok = n => CardOf(n) != null };
        public static readonly Package Fat95 = new Package { Key = "fat95", Name = "fat95", Files = new[] { "fat95.lha" }, DefaultUrl = "https://aminet.net/disk/misc/fat95.lha", Ok = n => n.Find("fat95/l/fat95") != null };

        // Aminet löscht ältere Fassungen mit Datum im Namen, die bei GitHub bleiben
        public static readonly Package Cfd = new Package { Key = "cfd", Name = "compactflash.device 3.0", Files = new[] { "cfd.v20261127.lha" }, DefaultUrl = "https://github.com/pulchart/cfd/releases/download/v20261127/cfd.v20261127.lha", Ok = n => n.Find("cfd/small/68020/devs/compactflash.device") != null && n.Find("cfd/small/68000/devs/compactflash.device") != null };

        static Node CardOf(Node n)
        {
            var c = n.Find("VideoCore/VideoCore.card") ?? n.Children.Values.FirstOrDefault(x => !x.IsDir && x.Name.EndsWith(".card", StringComparison.OrdinalIgnoreCase));
            return c == null || c.Data.Length < 5000 || c.Data[2] != 3 || c.Data[3] != 0xF3 || !Encoding.ASCII.GetString(c.Data).Contains("$VER: VideoCore") ? null : c;
        }

        public static void Install(AddonContext c)
        {
            var p = c.Open(P96).Find("Picasso96Install"); var libs = c.Sys.MakeDir("Libs/Picasso96");
            c.Sys.MakeDir("Libs").Put(p.Find("Libs/Picasso96API.library"));
            foreach (var f in new[] { "rtg.library", "emulation.library", "fastlayers.library" }) libs.Put(p.Find("Libs/Picasso96/" + f));
            if (!c.Uae) libs.Put(CardOf(c.Open(c.OldEmu68 ? Card13 : Card15)), "VideoCore.card"); else libs.Put(p.Find("Libs/Picasso96/uaegfx.card"));
            // picture.datatype bleibt die von AmigaOS 3.2, die ist neuer
            var prefs = c.Sys.MakeDir("Prefs");
            foreach (var n in p.Find("Prefs").Children.Values.Where(x => !x.IsDir && !x.Name.StartsWith("ReadMe", StringComparison.OrdinalIgnoreCase))) { prefs.Put(n); AddonContext.FreePosition(prefs.Find(n.Name).Name.EndsWith(".info") ? prefs.Find(n.Name) : null); }
            var doc = c.Programs().MakeDir("Picasso96"); AddonContext.Icon(c.Sys, c.Programs(), "Picasso96"); doc.Put(p.Find("Picasso96.readme"));
            foreach (var f in new[] { "Documentation/Picasso96_deutsch.guide", "Documentation/Picasso96_deutsch.guide.info" }) if (p.Find(f) != null) doc.Put(p.Find(f));

            var name = c.Uae ? "uaegfx" : "VideoCore"; var mon = c.Sys.MakeDir("Devs/Monitors");
            mon.Put(p.Find("Devs/Monitors/Picasso96"), name); mon.Put(p.Find("Devs/Monitors/Picasso96.info"), name + ".info");
            var t = new List<string> { "BOARDTYPE=" + name, "SETTINGSFILE=SYS:Devs/Picasso96Settings", "IGNOREMASK=Yes" };
            if (!c.Uae) t.AddRange(new[] { "SOFTSPRITE=No", "VC4_SCALER=3", "VC4_PHASE=120", "VC4_KERNEL=1", "VC4_KERNEL_B=200", "VC4_KERNEL_C=400", "VC4_LEGACY_ID" }); // LEGACY_ID: Modusnummern wie in Settings()
            var i = mon.Find(name + ".info"); i.Data = ToolTypes(i.Data, t); AddonContext.FreePosition(i);
            c.Sys.MakeDir("Devs").Put(new Node { Name = "Picasso96Settings", Data = Settings(name) });
            // Mit Emu68 ist der Prozessor viel schneller als der Blitter vom Amiga
            c.Sys.MakeDir("Prefs/Env-Archive/Picasso96").Put(new Node { Name = "DisableAmigaBlitter", Data = Encoding.ASCII.GetBytes("YES") });
            // 0x303 in der Modusnummer: 32 Bit BGRA
            if (c.Screen > 0) c.Sys.MakeDir("Prefs/Env-Archive/Sys").Put(new Node { Name = "screenmode.prefs", Data = ScreenPrefs(Id(Screens[c.Screen]) | 0x303) });
        }

        /// <summary>CF-Karte im PCMCIA-Schacht von A600 und A1200: Treiber, fat95 und das Laufwerk CF0. Ohne das Automount vom Treiber, das müsste bei jedem Kaltstart einmal neu starten.</summary>
        public static void InstallCf(AddonContext c)
        {
            var p = c.Open(Cfd).Find("cfd"); c.Sys.MakeDir("Devs").Put(p.Find("small/" + (c.Plain ? "68000" : "68020") + "/devs/compactflash.device")); c.Sys.MakeDir("L").Put(c.Open(Fat95).Find("fat95/l/fat95"));
            var to = c.Sys.MakeDir("Devs/DOSDrivers");
            to.PutText("CF0", "/* CF-Karte im PCMCIA-Schacht, FAT16 oder FAT32 */\nFileSystem     = L:fat95\nDevice         = compactflash.device\nUnit           = 0\nFlags          = 0\nControl        = \"-d-D\"\nSurfaces       = 1\nBlocksPerTrack = 1\nBlockSize      = 512\nReserved       = 0\nLowCyl         = 0\nHighCyl        = 0\nBuffers        = 50\nBufMemType     = 1\nBootPri        = 0\nStackSize      = 8192\nPriority       = 5\nGlobVec        = -1\nDosType        = 0x46415401\nActivate       = 1\n");
            var i = p.Find("Storage/DOSDrivers/CF0.info"); if (i != null) { to.Put(i); AddonContext.FreePosition(to.Find("CF0.info")); }
            i = p.Find("def_CF0.info"); if (i != null) c.Sys.MakeDir("Prefs/Env-Archive/Sys").Put(i);
            c.Sys.MakeDir("C").Put(p.Find("c/CFInfo"));
            c.Script("CF-Karte", "CF-Info", "FailAt 21\nC:CFInfo\nIf WARN\n  Echo \"Keine Karte erkannt. Zieh sie heraus und steck sie wieder ein.\"\n  Echo \"Mehr als 4 MB Zorro-II-Speicher blockieren den Schacht.\"\nEndIf");
            AddonContext.Icon(c.Sys, c.Programs(), "CF-Karte");
        }

        /// <summary>fat95 und zwei Laufwerke für die FAT32-Karte im Pi. Beim Start wird angemeldet, was zum Pi passt.</summary>
        public static void InstallSd(AddonContext c)
        {
            var f = c.Open(Fat95).Find("fat95"); c.Sys.MakeDir("L").Put(f.Find("l/fat95"));
            var to = c.Sys.MakeDir("Storage/DOSDrivers"); var icon = f.Find("deutsch/MS0.info") ?? f.Find("english/MS0.info");
            foreach (var d in new[] { new[] { "SDPI3", "brcm-sdhc.device", "Raspberry Pi 3 und Zero 2 W" }, new[] { "SDPI4", "brcm-emmc.device", "Raspberry Pi 4 und CM4" } })
            {
                // LowCyl 0: fat95 sucht die Partition selbst
                to.PutText(d[0], "/* SD-Karte im " + d[2] + " */\nFileSystem     = L:fat95\nDevice         = " + d[1] + "\nUnit           = " + 0 + "\nFlags          = 0\nSurfaces       = 1\nBlocksPerTrack = 1\nBlockSize      = 512\nReserved       = 0\nLowCyl         = 0\nHighCyl        = 1\nBuffers        = 100\nBufMemType     = 1\nMaxTransfer    = 0x0001FE00\nMask           = 0x7FFFFFFC\nStackSize      = 16384\nPriority       = 5\nGlobVec        = -1\nDosType        = 0x46415401\nActivate       = 1\n");
                if (icon != null) { to.Put(icon, d[0] + ".info"); AddonContext.FreePosition(to.Find(d[0] + ".info")); }
            }
            // Emu68 26.0 hat nur den Treiber, der zum Pi passt. Fehlt er oder ist die Karte versteckt, passiert nichts.
            if (!c.OldEmu68) c.Startup("SD-Karte", "FailAt 30\nVersion >NIL: brcm-emmc.device\nIf NOT WARN\n  Mount >NIL: SYS:Storage/DOSDrivers/SDPI4\nElse\n  Version >NIL: brcm-sdhc.device\n  If NOT WARN\n    Mount >NIL: SYS:Storage/DOSDrivers/SDPI3\n  EndIf\nEndIf\nFailAt 10\n");
        }

        // ---------- Dateien von Picasso96 ----------
        // Breite, Höhe und die Nummer im Bildschirmmodus 0x50nn1000
        static readonly int[,] Modes = {
            { 320, 200, 0x00 }, { 320, 240, 0x01 }, { 640, 400, 0x02 }, { 640, 480, 0x03 }, { 720, 400, 0x04 }, { 768, 576, 0x05 }, { 800, 600, 0x06 }, { 1024, 768, 0x07 }, { 640, 272, 0x08 }, { 1280, 720, 0x0A }, { 640, 200, 0x0B },
            { 800, 480, 0x10 }, { 848, 480, 0x13 }, { 720, 480, 0x14 }, { 960, 540, 0x17 }, { 640, 360, 0x18 }, { 320, 256, 0x19 }, { 1366, 768, 0x1B }, { 640, 256, 0x1D }, { 640, 512, 0x1E }, { 640, 240, 0x2C },
            { 1920, 1080, 0x31 }, { 1280, 1024, 0x32 }, { 1600, 900, 0x34 }, { 1920, 1200, 0x36 }, { 1680, 1050, 0x37 } };

        public static uint Id(string screen)
        {
            var p = screen.Split('x').Select(int.Parse).ToArray();
            for (var i = 0; i < Modes.GetLength(0); i++) if (Modes[i, 0] == p[0] && Modes[i, 1] == p[1]) return 0x50001000u | (uint)Modes[i, 2] << 16;
            throw new ArgumentException(screen);
        }

        class Out
        {
            public readonly List<byte> B = new List<byte>();
            public Out W(params int[] v) { foreach (var x in v) { B.Add((byte)(x >> 8)); B.Add((byte)x); } return this; }
            public Out L(uint v) { return W((int)(v >> 16), (int)(v & 0xFFFF)); }
            public Out C(params int[] v) { foreach (var x in v) B.Add((byte)x); return this; }
            public Out S(string s, int len) { for (var i = 0; i < len; i++) B.Add(i < s.Length ? (byte)s[i] : (byte)0); return this; }
            public Out Chunk(string id, Out d) { S(id, 4).L((uint)d.B.Count); B.AddRange(d.B); if (d.B.Count % 2 == 1) B.Add(0); return this; }
        }

        /// <summary>Devs/Picasso96Settings mit allen Auflösungen. Aufbau (FORM P96S) wie in Emu68 Hatcher beschrieben.</summary>
        public static byte[] Settings(string board)
        {
            var o = new Out().S("P96S", 4);
            o.Chunk("ANNO", new Out().S("\0$VER: Picasso96Settings V1.1 (21.07.97)", 42));
            o.Chunk("STHD", new Out().L(14).W(0, 0).S("", 30)).Chunk("BDNM", new Out().S(board, 32));
            for (var i = 0; i < Modes.GetLength(0); i++)
            {
                int w = Modes[i, 0], h = Modes[i, 1], ht = Math.Max(w + 128, w * 5 / 4), vt = h * 11 / 10;
                o.Chunk("RSHD", new Out().L(0x50001000u | (uint)Modes[i, 2] << 16).W(w, h, 1, 3, 2).S(board + ":" + w + "x" + h, 22));
                foreach (var depth in new[] { 8, 16, 24, 32 })
                    o.Chunk("MIHD", new Out().W(0, 1, w, h).C(depth, w >= 640 && h <= 272 ? 28 : 24).W(ht, 0, 16, 64).C(0, 0).W(vt, 0, 2, 8).C(0, 1).L((uint)(ht * vt * 60)));
            }
            return new Out().Chunk("FORM", o).B.ToArray();
        }

        /// <summary>Bildschirmmodus der Workbench. Fehlt der Modus (kein Pi, kein Treiber), nimmt die Workbench von selbst das Amiga-Bild.</summary>
        public static byte[] ScreenPrefs(uint id)
        {
            var d = new Out().L(0).L(0).L(0).L(0).L(id).W(0xFFFF, 0xFFFF, 24, 1);
            return new Out().Chunk("FORM", new Out().S("PREF", 4).Chunk("PRHD", new Out().C(0, 0).L(0)).Chunk("SCRM", d)).B.ToArray();
        }

        /// <summary>Setzt die Merkmale (Tooltypes) in einem Icon neu.</summary>
        public static byte[] ToolTypes(byte[] icon, List<string> types, string tool = null)
        {
            Func<int, int> w = o => icon[o] << 8 | icon[o + 1]; Func<int, uint> l = o => (uint)w(o) << 16 | (uint)w(o + 2);
            if (icon.Length < 78 || w(0) != 0xE310) throw new UserException(L.T("Das Icon hat ein unbekanntes Format."));
            var p = 78; if (l(66) != 0) p += 56;
            foreach (var g in new[] { 22, 26 }) if (l(g) != 0) p += 20 + (l(p + 10) == 0 ? 0 : (w(p + 4) + 15) / 16 * 2 * w(p + 6) * w(p + 8));
            var front = p; if (l(50) != 0) p += 4 + (int)l(p);           // Standardprogramm
            var rest = p; if (l(54) != 0) { var n = (int)(l(p) / 4) - 1; rest += 4; for (var i = 0; i < n; i++) rest += 4 + (int)l(rest); }
            var r = new Out(); if (tool == null) r.B.AddRange(icon.Take(p)); else { r.B.AddRange(icon.Take(front)); r.L((uint)tool.Length + 1).S(tool, tool.Length + 1); } r.L((uint)(types.Count + 1) * 4);
            foreach (var t in types) r.L((uint)t.Length + 1).S(t, t.Length + 1);
            r.B.AddRange(icon.Skip(rest));
            var a = r.B.ToArray(); a[54] = a[55] = a[56] = 0; a[57] = 1;
            if (tool != null) { a[48] = 4; a[50] = a[51] = a[52] = 0; a[53] = 1; a[74] = a[75] = 0; a[76] = 0x40; a[77] = 0; }   // Projekt, Stack 16384
            return a;
        }
    }
}
