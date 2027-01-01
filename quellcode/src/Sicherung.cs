using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>Sichert Profile.ini, Spiele.ini und Downloads.ini beim Beenden, einmal im Benutzerordner und einmal neben der EXE. Importiert wird aus dem Benutzerordner.</summary>
    public static class Sicherung
    {
        public static readonly string[] Files = { "Spiele.ini", "Profile.ini", "Downloads.ini" };
        const string Stamp = "yyyy-MM-dd_HH-mm-ss"; const int Keep = 20;
        public static string UserRoot { get { return Path.Combine(Ini.UserDir, "Sicherung"); } }
        public static string HereRoot { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sicherung"); } }

        public class Entry { public string Dir; public DateTime Date; public int Games, Profiles; }

        static bool Quiet(Action a) { try { a(); return true; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }

        static IEnumerable<string> Dirs(string root)
        {
            DateTime d; if (!Directory.Exists(root)) return new string[0];
            return Directory.GetDirectories(root).Where(x => DateTime.TryParseExact(Path.GetFileName(x), Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)).OrderByDescending(x => Path.GetFileName(x), StringComparer.Ordinal);
        }

        /// <summary>Neueste zuerst.</summary>
        public static List<Entry> List()
        {
            var l = new List<Entry>();
            Quiet(() => { foreach (var d in Dirs(UserRoot)) l.Add(new Entry { Dir = d, Date = DateTime.ParseExact(Path.GetFileName(d), Stamp, CultureInfo.InvariantCulture), Games = Count(d, "Spiele.ini"), Profiles = Count(d, "Profile.ini") }); });
            return l;
        }
        static int Count(string dir, string file) { return Ini.Read(Path.Combine(dir, file)).Sections.Count; }

        static bool Same(string a, string b)
        {
            if (!File.Exists(a) || !File.Exists(b)) return File.Exists(a) == File.Exists(b);
            return File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }

        /// <summary>Legt nur etwas an, wenn sich seit der letzten Sicherung etwas geändert hat. Gibt zurück, ob beide Ordner auf dem Stand sind.</summary>
        public static bool Run()
        {
            var src = Files.Select(f => new { f, p = Ini.Locate(f) }).ToList();
            if (!src.Take(2).Any(x => File.Exists(x.p))) return true;   // ohne eigene Spiele und Profile gibt es nichts zu sichern
            var name = DateTime.Now.ToString(Stamp, CultureInfo.InvariantCulture); var ok = true;
            foreach (var root in new[] { UserRoot, HereRoot })
                ok &= Quiet(() =>
                {
                    var last = Dirs(root).FirstOrDefault();
                    if (last != null && src.All(x => Same(x.p, Path.Combine(last, x.f)))) return;
                    // erst fertig kopieren, dann umbenennen, damit keine halbe Sicherung in der Liste steht
                    var to = Path.Combine(root, name); var tmp = to + ".neu"; if (Directory.Exists(to)) return;
                    Directory.CreateDirectory(tmp); foreach (var x in src) if (File.Exists(x.p)) File.Copy(x.p, Path.Combine(tmp, x.f), true);
                    Directory.Move(tmp, to);
                    foreach (var old in Dirs(root).Skip(Keep).ToList()) Directory.Delete(old, true);
                });
            return ok;
        }

        /// <summary>Holt Spiele und Profile aus einem Ordner. Was es hier noch nicht gibt oder anders ist, kommt von dort, alles Übrige bleibt. Downloads.ini bleibt liegen, sonst kämen alte Adressen zurück.</summary>
        public static string Import(string dir)
        {
            var n = new int[2]; var heads = new[] { SpieleEigene.Head, MainForm.ProfileHead };
            for (var i = 0; i < 2; i++)
            {
                var from = Ini.Read(Path.Combine(dir, Files[i])); if (from.Sections.Count == 0) continue;
                var f = Ini.Locate(Files[i]); var to = Ini.Read(f); foreach (var s in from.Sections) to.Set(s.Key, s.Value);
                to.Write(f, heads[i]); n[i] = from.Sections.Count;
            }
            return Text(n[0], n[1]);
        }
        public static string Text(int games, int profiles) { return games + (games == 1 ? L.T(" Spiel") : L.T(" Spiele")) + L.T(" und ") + profiles + (profiles == 1 ? L.T(" Profil") : L.T(" Profile")); }
        public static bool Usable(string dir) { return Files.Take(2).Any(f => File.Exists(Path.Combine(dir, f))) || Directory.Exists(Path.Combine(dir, "Pakete")); }

        /// <summary>Kopiert schon geladene Archive einer älteren Version, dann müssen sie nicht noch einmal aus dem Netz.</summary>
        public static int Packages(string dir)
        {
            var from = Path.Combine(dir, "Pakete"); var n = 0; if (!Directory.Exists(from) || Path.GetFullPath(from).TrimEnd('\\', '/').Equals(Path.GetFullPath(Package.Cache).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)) return 0;
            Directory.CreateDirectory(Package.Cache);
            foreach (var f in Directory.GetFiles(from).Where(q => !q.EndsWith(".neu"))) { var t = Path.Combine(Package.Cache, Path.GetFileName(f)); if (!File.Exists(t)) { File.Copy(f, t); n++; } }
            return n;
        }
    }

    public class SicherungForm : Form
    {
        readonly ListView lv = new ListView(); public bool Changed;

        public SicherungForm(Font font)
        {
            Text = L.T("Sicherung"); Font = font; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(600, 400); BackColor = Look.Grey;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            Controls.Add(new Label { Text = L.T("Beim Beenden sichert das Tool deine Spiele-Zuordnungen und Profile, wenn sich etwas geändert hat. Eine Kopie liegt im Benutzerordner, eine im Ordner Sicherung neben der EXE. Importiert wird aus dem Benutzerordner."), Bounds = new Rectangle(14, 12, 572, 50) });
            lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.MultiSelect = false; lv.SetBounds(14, 66, 572, 210); Controls.Add(lv);
            lv.Columns.Add(L.T("Gesichert am"), 220); lv.Columns.Add(L.T("Bearbeitete Spiele"), 160); lv.Columns.Add(L.T("Profile"), 160);
            Controls.Add(new Label { Text = L.T("Importieren holt die Einträge aus der Sicherung zurück. Was du seitdem neu angelegt hast, bleibt. Vorher sichert das Tool den jetzigen Stand."), ForeColor = (Look.Wb ? Look.Dim : Color.FromArgb(90, 90, 90)), Bounds = new Rectangle(14, 284, 572, 36) });
            var imp = Btn(L.T("Importieren"), 14, 326, 130); imp.Click += (s, e) => { if (lv.SelectedItems.Count > 0) Import(((Sicherung.Entry)lv.SelectedItems[0].Tag).Dir); };
            Btn(L.T("Jetzt sichern"), 152, 326, 130).Click += (s, e) => { var ok = Sicherung.Run(); Fill(); Say(ok ? L.T("Der jetzige Stand ist gesichert.") : L.T("In einen der beiden Ordner ließ sich nicht schreiben:\n") + Sicherung.UserRoot + "\n" + Sicherung.HereRoot); };
            Btn(L.T("Aus altem Ordner ..."), 290, 326, 150).Click += (s, e) => Old();
            Btn(L.T("Ordner öffnen"), 448, 326, 138).Click += (s, e) => { try { Directory.CreateDirectory(Sicherung.UserRoot); Process.Start("explorer.exe", "\"" + Sicherung.UserRoot + "\""); } catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is System.ComponentModel.Win32Exception) { Say(Sicherung.UserRoot); } };
            var close = Btn(L.T("Schließen"), 448, 362, 138); close.DialogResult = DialogResult.OK; CancelButton = close;
            lv.SelectedIndexChanged += (s, e) => imp.Enabled = lv.SelectedItems.Count > 0; Fill(); imp.Enabled = lv.SelectedItems.Count > 0; Look.Apply(this);
        }

        Button Btn(string t, int x, int y, int w) { var b = new Button { Text = t, FlatStyle = FlatStyle.Flat, BackColor = Look.Button }; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); b.SetBounds(x, y, w, 28); Controls.Add(b); return b; }
        void Say(string t) { MessageBox.Show(this, t, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void Fill()
        {
            lv.Items.Clear();
            foreach (var e in Sicherung.List()) lv.Items.Add(new ListViewItem(new[] { e.Date.ToString("dd.MM.yyyy  HH:mm:ss"), e.Games.ToString(), e.Profiles.ToString() }) { Tag = e });
            if (lv.Items.Count > 0) lv.Items[0].Selected = true;
        }

        void Old()
        {
            using (var d = new FolderBrowserDialog { Description = L.T("Ordner einer älteren Version, in dem die alte EasyAmigaHDF.exe liegt"), ShowNewFolderButton = false })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!Sicherung.Usable(d.SelectedPath)) { Say(L.T("In diesem Ordner liegen keine Daten von EasyAmigaHDF.")); return; }
                Import(d.SelectedPath);
            }
        }

        void Import(string dir)
        {
            try { Sicherung.Run(); var t = Sicherung.Import(dir); var n = Sicherung.Packages(dir); Changed = true; Fill(); Say(L.T("Importiert: ") + t + (n == 0 ? "" : L.T(", dazu ") + n + (n == 1 ? L.T(" geladenes Archiv") : L.T(" geladene Archive"))) + "."); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say(L.T("Das Importieren hat nicht geklappt:\n") + e.Message); }
        }
    }
}
