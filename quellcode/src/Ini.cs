using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>Einfache INI-Datei: [Abschnitt], name=wert, Kommentare mit ; oder #. Reihenfolge bleibt erhalten.</summary>
    public class Ini
    {
        public readonly List<KeyValuePair<string, List<KeyValuePair<string, string>>>> Sections = new List<KeyValuePair<string, List<KeyValuePair<string, string>>>>();

        public List<KeyValuePair<string, string>> this[string name]
        {
            get { return Sections.FirstOrDefault(s => s.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value; }
        }

        public void Set(string name, List<KeyValuePair<string, string>> values)
        {
            var i = Sections.FindIndex(s => s.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
            var n = new KeyValuePair<string, List<KeyValuePair<string, string>>>(name, values);
            if (i < 0) Sections.Add(n); else Sections[i] = n;
        }

        public void Remove(string name) { Sections.RemoveAll(s => s.Key.Equals(name, StringComparison.OrdinalIgnoreCase)); }

        public static Ini Read(string file)
        {
            var r = new Ini();
            if (!File.Exists(file)) return r;
            List<KeyValuePair<string, string>> cur = null;
            foreach (var raw in Text(File.ReadAllBytes(file)).Split('\n'))
            {
                var z = raw.Trim();
                if (z == "" || z[0] == ';' || z[0] == '#') continue;
                if (z[0] == '[' && z.EndsWith("]"))
                {
                    var name = z.Substring(1, z.Length - 2).Trim();
                    cur = r[name];
                    if (cur == null) r.Set(name, cur = new List<KeyValuePair<string, string>>());
                    continue;
                }
                var i = z.IndexOf('=');
                if (i > 0 && cur != null) cur.Add(new KeyValuePair<string, string>(z.Substring(0, i).Trim(), z.Substring(i + 1).Trim()));
            }
            return r;
        }

        public void Write(string file, string head)
        {
            var b = new StringBuilder();
            foreach (var h in head.Split('\n')) b.Append("; " + h + "\r\n");
            foreach (var s in Sections)
            {
                b.Append("\r\n[" + s.Key + "]\r\n");
                foreach (var v in s.Value) b.Append(v.Key + "=" + v.Value + "\r\n");
            }
            // erst daneben schreiben, damit bei einem Fehler die alte Datei bleibt
            File.WriteAllText(file + ".neu", b.ToString(), new UTF8Encoding(true));
            if (File.Exists(file)) File.Delete(file);
            File.Move(file + ".neu", file);
        }

        static string Text(byte[] d)
        {
            if (d.Length > 1 && d[0] == 0xFF && d[1] == 0xFE) return Encoding.Unicode.GetString(d, 2, d.Length - 2);
            var skip = d.Length > 2 && d[0] == 0xEF && d[1] == 0xBB && d[2] == 0xBF ? 3 : 0;
            try { return new UTF8Encoding(false, true).GetString(d, skip, d.Length - skip); }
            catch (ArgumentException) { return Encoding.Default.GetString(d); } // als ANSI gespeichert
        }

        static string userDir;
        /// <summary>Benutzerordner. Bis Version 1.4 hieß das Tool EasyTangHDF, dessen Dateien werden einmal übernommen.</summary>
        public static string UserDir
        {
            get
            {
                if (userDir != null) return userDir;
                var a = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                var d = Path.Combine(a, "EasyAmigaHDF"); var old = Path.Combine(a, "EasyTangHDF");
                try
                {
                    if (!Directory.Exists(d) && Directory.Exists(old))
                    {
                        Directory.CreateDirectory(d);
                        foreach (var f in Directory.GetFiles(old, "*", SearchOption.AllDirectories))
                        {
                            var t = Path.Combine(d, f.Substring(old.Length).TrimStart(Path.DirectorySeparatorChar));
                            Directory.CreateDirectory(Path.GetDirectoryName(t)); File.Copy(f, t, true);
                        }
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return userDir = d;
            }
        }

        /// <summary>INI neben der EXE. Darf dort nicht geschrieben werden (zum Beispiel unter C:\Programme), liegt sie im Benutzerordner.</summary>
        public static string Locate(string name)
        {
            var here = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
            if (File.Exists(here) || CanWrite(Path.GetDirectoryName(here))) return here;
            var d = UserDir;
            try { Directory.CreateDirectory(d); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return Path.Combine(d, name);
        }

        internal static bool CanWrite(string dir)
        {
            try { var t = Path.Combine(dir, "~ethdf.tmp"); File.WriteAllText(t, ""); File.Delete(t); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>Adressen aus Downloads.ini. Was dort fehlt oder leer ist, nimmt die eingebaute Adresse.</summary>
    public static class Downloads
    {
        public static string FilePath { get { return Ini.Locate("Downloads.ini"); } }

        public static void Load()
        {
            var v = new List<KeyValuePair<string, string>>(); var f = FilePath;
            try
            {
                if (File.Exists(f))
                {
                    v = Ini.Read(f)["Downloads"] ?? v;
                    // Neue Programme in eine ältere Datei nachtragen. Vorhandene Zeilen bleiben, wie sie sind.
                    var raw = File.ReadAllBytes(f); var miss = Package.All.Where(p => v.All(x => !x.Key.Equals(p.Key, StringComparison.OrdinalIgnoreCase))).ToList();
                    if (v.Count > 0 && miss.Count > 0 && raw.Length > 2 && raw[0] != 0xFF)
                        File.AppendAllText(f, (raw[raw.Length - 1] == 10 ? "" : "\r\n") + string.Concat(miss.Select(p => p.Key + "=" + p.DefaultUrl + "\r\n")), new UTF8Encoding(false));
                }
                else Create(f);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            foreach (var p in Package.All) p.Custom = v.Where(x => x.Key.Equals(p.Key, StringComparison.OrdinalIgnoreCase) && x.Value != "" && x.Value != p.DefaultUrl).Select(x => x.Value).LastOrDefault();
        }

        static void Create(string f)
        {
            var i = new Ini();
            i.Set("Downloads", Package.All.Select(p => new KeyValuePair<string, string>(p.Key, p.DefaultUrl)).ToList());
            i.Write(f, L.T("EasyAmigaHDF by FrankyByte: Adressen der Amiga-Programme\n") +
                "\n" +
                L.T("Stimmt eine Adresse nicht mehr, trage hier die neue ein und speichere die Datei.\n") +
                L.T("Im Tool danach auf \"Neu laden\" klicken oder es neu starten.\n") +
                L.T("Die Adresse muss direkt auf das Archiv zeigen (.lha, .lzx oder .zip), nicht auf eine Webseite.\n") +
                L.T("Ist ein Eintrag leer, nimmt das Tool seine eingebaute Adresse.\n") +
                L.T("Alles wieder wie am Anfang: diese Datei löschen, das Tool legt sie neu an."));
        }
    }
}
