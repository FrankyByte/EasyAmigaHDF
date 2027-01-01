using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>
    /// Die Sprache vom Fenster. Im Quellcode stehen die deutschen Texte, L.T holt die Übersetzung aus sprachen.txt.
    /// Jede Zeile dort: Deutsch, Englisch, Plattdeutsch, mit Tabulator getrennt. Was fehlt, bleibt deutsch.
    /// </summary>
    public static class L
    {
        public static readonly string[] Codes = { "de", "en", "nds" };
        public static readonly string[] Names = { "Deutsch", "English", "Plattdüütsch" };
        public static readonly string Code;
        static readonly Dictionary<string, string> words = new Dictionary<string, string>();
        static string FilePath { get { return Path.Combine(Ini.UserDir, "sprache.txt"); } }

        static L()
        {
            // --sprache geht an das Fenster mit Administratorrechten, das kann unter einem anderen Nutzer laufen
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, "--sprache");
            var c = i > 0 && i + 1 < a.Length ? a[i + 1] : Read();
            if (!Codes.Contains(c)) { c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; if (c != "de") c = "en"; }
            Code = c; if (c == "de") return;
            var col = Array.IndexOf(Codes, c);
            foreach (var z in Encoding.UTF8.GetString(HdfBuilder.Resource("sprachen.txt")).Replace("\r", "").Split('\n'))
            {
                var p = z.Split('\t'); if (p.Length == Codes.Length) words[Plain(p[0])] = Plain(p[col]);
            }
        }

        static string Read()
        {
            try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : ""; }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }

        public static void Save(string code) { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, code); }

        static string Plain(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var b = new StringBuilder();
            for (var i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 == s.Length) { b.Append(s[i]); continue; }
                var c = s[++i]; b.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c);
            }
            return b.ToString();
        }

        /// <summary>Der Text in der eingestellten Sprache.</summary>
        public static string T(string german) { string t; return words.TryGetValue(german, out t) ? t : german; }

        /// <summary>Die Hilfe gibt es als eigene Datei je Sprache.</summary>
        public static string Help { get { return Encoding.UTF8.GetString(HdfBuilder.Resource(Code == "de" ? "hilfe.txt" : "hilfe_" + Code + ".txt")); } }
    }
}
