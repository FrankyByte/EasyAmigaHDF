using System;
using System.Collections.Generic;
using System.Linq;

namespace EasyAmigaHdf
{
    /// <summary>Für welchen Amiga die Festplatte ist: Modell, Prozessor und Kickstart.</summary>
    public class Target
    {
        public static readonly string[] Models = { "nanomig", "a500", "a600", "a1200" };                      // Namen in Profile.ini
        public static readonly string[] ModelNames = { "NanoMig (Tang Nano 20K)", "Amiga 500", "Amiga 600", "Amiga 1200" };
        public static readonly string[] Cpus = { "68000", "68020", "pistorm" };
        public static readonly string[] CpuNames = { "68000", L.T("ab 68020 (auch mit Turbokarte)"), L.T("PiStorm mit Emu68") };
        public static readonly string[] Kicks = { "3.2.3", "3.2", "3.1" };

        // Kickstart 3.1 sieht beim Booten nur die ersten 4 GB, und sein IDE-Treiber kommt mit CHS bis 16383 Zylinder
        public const long OldBootMb = 4000, OldMaxMb = 8000;

        public int Model, Cpu = 1, Kick;
        public string Tag { get { return "M" + Model + "C" + Cpu + "K" + Kick; } }
        public string Text { get { return ModelNames[Model] + ", " + (Cpu == 0 ? "68000" : Cpu == 1 ? L.T("ab 68020") : "PiStorm") + ", Kickstart " + Kicks[Kick]; } }
        public static Target FromTag(string t)
        {
            if (t == null || t.Length != 6 || t[0] != 'M' || t[2] != 'C' || t[4] != 'K') return null;
            var r = new Target { Model = t[1] - '0', Cpu = t[3] - '0', Kick = t[5] - '0' };
            return r.Model < 0 || r.Model >= Models.Length || r.Cpu < 0 || r.Cpu >= Cpus.Length || r.Kick < 0 || r.Kick >= Kicks.Length ? null : r;
        }
        public bool Real { get { return Model > 0; } }
        /// <summary>Emu68 bringt seine 68040.library selbst mit, auf die Platte gehört dann keine.</summary>
        public bool CpuLibs { get { return Real && Cpu == 1; } }
        public bool Old { get { return Kick == 2; } }

        /// <summary>Die Modul-Disketten, die dieser Amiga braucht. Mit Kickstart 3.2.3 keine.</summary>
        public string[] Modules
        {
            get
            {
                if (Kick == 0) return new string[0];
                var a = new[] { "ModulesA500_3.2.3", "ModulesA600_3.2.3", "ModulesA1200_3.2.3" };
                return Real ? new[] { a[Model - 1] } : new[] { a[Cpu == 0 ? 0 : 2] };
            }
        }

        /// <summary>Was mit ClassicWB und diesem Prozessor nicht geht. true: schon dabei, false: geht nicht.</summary>
        public Dictionary<string, bool> Blocked(string classicWb)
        {
            var r = ClassicWb.Blocked(classicWb);
            if (Cpu == 0) foreach (var k in new[] { "opus", "igame", "ibrowse" }) if (!r.ContainsKey(k)) r[k] = false;
            if (!Real || Cpu != 2) r["picasso96"] = r["fat32"] = r["wlan"] = r["smb"] = r["whdwrapper"] = r["emucontrol"] = false;
            if (!Real) r["ibrowse"] = false;   // der NanoMig hat kein Netzwerk
            if (!Real) r["noclick"] = false;   // der NanoMig hat kein echtes Laufwerk
            if (Model < 2) r["cfcard"] = false;   // nur A600 und A1200 haben PCMCIA
            r["agastorm"] = false;   // abgeschaltet: Der Kern baut auf Emu68 1.1 auf, damit fehlen am A600 mit Zero 2 W beim Start Bibliotheken
            return r;
        }

        /// <summary>null, wenn die Größe passt.</summary>
        public string SizeError(long sizeMb, long systemMb)
        {
            if (!Old) return null;
            if (sizeMb > OldMaxMb) return L.T("Mit Kickstart 3.1 gehen höchstens ") + OldMaxMb + " MB.";
            if ((systemMb == 0 ? sizeMb : systemMb) > OldBootMb) return L.T("Mit Kickstart 3.1 darf DH0 höchstens ") + OldBootMb + L.T(" MB haben, sonst startet der Amiga nicht davon.");
            return null;
        }

        /// <summary>Karten haben immer etwas weniger, als draufsteht. Für den NanoMig zählt nur die Dateigröße.</summary>
        public long CardMb(int gbMb) { return !Real ? gbMb : gbMb == 512 ? 470 : gbMb * 1000L / 1024 * 9375 / 10000 / 10 * 10; }
    }
}
