using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>AGA-STORM von Astair86 (GPL 2). Das Archiv lädt der Nutzer selbst, das Tool macht damit den Schritt am PC (sonst SD-Setup). Den Rest macht der Installer am Amiga.</summary>
    public static class AgaStorm
    {
        public const string Page = "https://astair86.itch.io/aga-storm";

        public class Pack { public Node Amiga; public string Version; }

        /// <summary>Sucht das Archiv (die neueste Fassung) oder den schon entpackten Ordner. null: nichts gefunden.</summary>
        public static string Locate(string path, System.Collections.Generic.IEnumerable<string> places)
        {
            foreach (var d in string.IsNullOrWhiteSpace(path) ? places : new[] { path.Trim() })
            {
                try
                {
                    if (File.Exists(d)) return d; if (!Directory.Exists(d)) continue;
                    foreach (var s in new[] { d, Path.Combine(d, "Amiga") }) if (File.Exists(Path.Combine(s, "AGA-Storm", "Install"))) return s;
                    var f = Directory.GetFiles(d).Where(x => Regex.IsMatch(Path.GetFileName(x), @"^AGA-?_?(Storm|PiStorm).*\.(7z|zip)$", RegexOptions.IgnoreCase)).OrderByDescending(File.GetLastWriteTime).FirstOrDefault();
                    if (f != null) return f;
                    foreach (var s in Directory.GetDirectories(d, "AGA*").Select(x => Path.Combine(x, "Amiga"))) if (File.Exists(Path.Combine(s, "AGA-Storm", "Install"))) return s;
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { }
            }
            return null;
        }

        /// <summary>Dateiauswahl, beginnt im Ordner der bisherigen Datei.</summary>
        public static string Pick(IWin32Window w, string now)
        {
            using (var d = new OpenFileDialog { Title = L.T("Heruntergeladene Datei von AGA-STORM wählen (AGA-Storm_universal_...)"), Filter = L.T("AGA-STORM (*.7z;*.zip)|*.7z;*.zip|Alle Dateien (*.*)|*.*") })
            {
                try { var p = Directory.Exists(now) ? now : Path.GetDirectoryName(now); if (Directory.Exists(p)) d.InitialDirectory = p; } catch (ArgumentException) { }
                return d.ShowDialog(w) == DialogResult.OK ? d.FileName : null;
            }
        }

        static Node Disk(string dir)
        {
            var n = Node.Dir(Path.GetFileName(dir));
            foreach (var f in Directory.GetFiles(dir)) n.Put(new Node { Name = Path.GetFileName(f), Data = File.ReadAllBytes(f) });
            foreach (var d in Directory.GetDirectories(dir)) n.Children[Path.GetFileName(d)] = Disk(d);
            return n;
        }

        public static void OpenPage(IWin32Window w)
        {
            try { System.Diagnostics.Process.Start(Page); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException) { MessageBox.Show(w, L.T("Der Browser startet nicht. Die Adresse ist:\n") + Page, "EasyAmigaHDF"); }
        }

        /// <summary>Schublade für die Amiga-Platte.</summary>
        public static Node ForDisk(Pack p) { var n = Node.Dir(""); n.MakeDir("AGA-Storm").Merge(p.Amiga.Find("AGA-Storm")); var i = p.Amiga.Find("AGA-Storm.info"); if (i != null) { n.Put(i); AddonContext.FreePosition(n.Find("AGA-Storm.info")); } return n; }

        public static Pack Read(string path)
        {
            Node z;
            try { z = Directory.Exists(path) ? Disk(path) : path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ZipFile.Read(File.ReadAllBytes(path)) : SevenZip.Read(File.ReadAllBytes(path)); }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is IndexOutOfRangeException || e is ArgumentException) { throw new UserException(L.T("Das Archiv von AGA-STORM lässt sich nicht lesen (") + e.Message + L.T(").\n\nLade es bitte noch einmal von ") + Page + "."); }
            var a = Look(z, 3); var s = a == null ? null : a.Find("AGA-Storm/Install");
            if (a == null || new[] { "Files/Kernel/Emu68-classic-aga.gz", "Files/Kernel/Emu68-classic-aga-pi3.gz", "Files/Overlays/sdhc.dtbo", "Files/Overlays/emmc.dtbo", "Files/C/agaboot" }.Any(f => a.Find("AGA-Storm/" + f) == null))
                throw new UserException(L.T("Das ist nicht das Archiv von AGA-STORM, oder es ist anders aufgebaut als Version 1.129.\n\nGesucht ist die Datei AGA-Storm_universal_... von ") + Page + ".");
            var v = Regex.Match(Encoding.GetEncoding(28591).GetString(s.Data), @"\$VER: Install AGA-STORM (\S+)");
            return new Pack { Amiga = a, Version = v.Success ? v.Groups[1].Value : "?" };
        }

        /// <summary>Der Ordner "Amiga", auch wenn im Archiv noch ein Ordner darüber liegt.</summary>
        static Node Look(Node n, int depth)
        {
            if (n.Find("AGA-Storm/Install") != null) return n;
            return depth == 0 ? null : n.Children.Values.Where(c => c.IsDir).Select(c => Look(c, depth - 1)).FirstOrDefault(c => c != null);
        }

        /// <summary>Schublade und fehlende Overlays auf die Karte.</summary>
        public static void Add(Node card, Pack p)
        {
            card.MakeDir("AGA-Storm").Merge(p.Amiga.Find("AGA-Storm")); if (p.Amiga.Find("AGA-Storm.info") != null) card.Put(p.Amiga.Find("AGA-Storm.info"));
            var o = card.MakeDir("overlays"); foreach (var f in p.Amiga.Find("AGA-Storm/Files/Overlays").Children.Values) if (!f.IsDir && !o.Children.ContainsKey(f.Name)) o.Put(f);
        }

        /// <summary>Dieselben Zeilen, die SD-Setup einträgt. An den Markierungen erkennt der Installer am Amiga seinen Block und baut ihn neu.</summary>
        public static readonly string[] Block = {
            "# AGA-PISTORM { added by the AGA-PISTORM installer - its uninstaller removes this block", "[all]", "gpu_mem=128",
            "[pi3]", "dtoverlay=sdhc,unit0=rw", "[pi02]", "dtoverlay=sdhc,unit0=rw", "[pi4]", "dtoverlay=emmc,unit0=rw", "force_turbo=1", "core_freq=500", "[all]", "# AGA-PISTORM }" };
    }
}
