using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace EasyAmigaHdf
{
    /// <summary>Titel, Genre, Jahr, Spieler und Chipsatz aus der WHDLoad-Database von MrV2K. Wird beim Erstellen geladen, nicht mitgeliefert.</summary>
    public class SpieleDb
    {
        public const string Page = "https://github.com/MrV2K/WHDLoad-Database";
        public static readonly Package Source = new Package { Key = "WHDLoad_Database", Name = L.T("Spiele-Datenbank"), Files = new[] { "WHDLoad_Database.csv" }, DefaultUrl = "https://raw.githubusercontent.com/MrV2K/WHDLoad-Database/main/WHDLoad_Database.csv", Raw = true, Optional = true, Ok = n => n.Children.Count > 0 };

        public class Game { public string Title, Genre, By, Chipset, Lemon, Hol, Pouet, Full, Brief, File, Folder, Slave, Lang; public int Year, Players; public bool Real, Like; }   // Like: nur über einen ähnlichen Namen gefunden

        readonly Dictionary<string, Game> archives = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase), slaves = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase), dirs = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase);
        readonly List<Game> list = new List<Game>(); readonly Dictionary<string, List<Game>> keys = new Dictionary<string, List<Game>>();
        public int Count;
        public static readonly string[] Genres = { "Action", "Adult", "Adventure", "Bat and ball", "Beat 'em up", "Board", "Cards", "Demo", "Gambling", "Maze", "Misc", "Pinball", "Platform", "Puzzle", "Quiz", "Racing", "RPG", "Shoot 'em up", "Simulation", "Sports", "Strategy" };

        public static async Task<SpieleDb> Load(List<string> places, Action<string> log)
        {
            // Die Datenbank wächst, deshalb nach einem Monat neu holen. Geht das nicht, tut es auch die alte
            var own = Path.Combine(Package.Cache, Source.Names[0]); var old = own + ".alt";
            try { if (File.Exists(own) && DateTime.Now - File.GetLastWriteTime(own) > TimeSpan.FromDays(30)) { File.Delete(old); File.Move(own, old); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            var n = await Source.Open(places, log);
            try
            {
                if (n == null && File.Exists(old)) { if (File.Exists(own)) File.Delete(own); File.Move(old, own); log(L.T("  nehme die Datenbank vom letzten Mal")); n = await Source.Open(places, log); }
                else if (n != null) File.Delete(old);
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            var f = n == null ? null : n.Children.Values.FirstOrDefault(x => !x.IsDir); if (f == null) return null;
            var db = new SpieleDb(); db.Parse(f.Data); if (db.Count > 0) return db;
            log(L.T("  Die Spiele-Datenbank hat einen unbekannten Aufbau, es geht ohne weiter.")); return null;
        }

        void Parse(byte[] b)
        {
            foreach (var line in Encoding.GetEncoding(28591).GetString(b).Split('\n'))
            {
                var r = line.TrimEnd('\r').Split(';'); if (r.Length < 30 || r[20].IndexOf('.') < 0 || r[16] == "") continue;
                int y, p; int.TryParse(r[8], out y); int.TryParse(r[10], out p);
                var g = new Game { Title = Title(r[0], r[1]), Genre = Genre(r[4]), By = r[5], Chipset = r[11], Lang = r[9], Year = y, Players = p, Hol = Id(r[26]), Lemon = Id(r[28]), Pouet = Id(r[29]), Full = r[0], Brief = r[1] != "" ? r[1] : r[0], File = r[20], Folder = r[14], Slave = r[16], Real = r[2] == "Game" }; Count++; Index(g);
                Put(archives, r[20], g); Put(slaves, r[14] + "/" + r[16], g); Put(slaves, r[16], g); Put(dirs, r[14], g);
            }
        }

        /// <summary>Dieselben Angaben klein für EasyAddGames am Amiga. Eine Zeile pro Spiel, getrennt durch Tabulator, Aufbau steht in EasyAddGames.c.</summary>
        public byte[] Small()
        {
            Func<string, string> c = s => (s ?? "").Replace('\t', ' ').Trim();
            Func<string, string> key = s => new string(s.Replace("&", " and ").Normalize(NormalizationForm.FormD).ToLowerInvariant().Where(x => x >= 'a' && x <= 'z' || x >= '0' && x <= '9').Take(60).ToArray());
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var b = new StringBuilder();
            foreach (var g in list.OrderBy(q => (q.Real ? 0 : 10) + Regex.Matches(q.Full, @"\(([^)]*)\)").Cast<Match>().Sum(m => m.Groups[1].Value == "Files" || m.Groups[1].Value == "Image" ? 1 : 2)))   // Spiele vor Demos und die einfachste Fassung zuerst, beim Vergleich zählt der erste Treffer
            {
                if (!seen.Add(g.Folder + "/" + g.Slave)) continue;
                var l = string.Join("\t", new[] { g.Folder, g.Slave, key(g.Brief), g.Title, g.Genre, g.By, g.Year > 0 ? g.Year.ToString() : "", g.Players > 0 ? g.Players.ToString() : "", g.Chipset, g.Lemon, g.Hol, g.Pouet }.Select(c)); if (l.Length < 500) b.Append(l).Append('\n');
            }
            return Encoding.GetEncoding(28591).GetBytes(b.ToString());
        }

        static void Put(Dictionary<string, Game> d, string k, Game g) { if (k != "" && !d.ContainsKey(k)) d[k] = g; }
        static string Id(string url) { var m = Regex.Match(url, @"(\d+)/?$"); return m.Success ? m.Groups[1].Value : ""; }

        public Game Archive(string file) { Game g; return archives.TryGetValue(file, out g) ? g : null; }

        /// <summary>Zuerst über den Namen vom Archiv, der ist eindeutig. Sonst über Schublade und Slave.</summary>
        public Game Find(string archive, string dir, IEnumerable<string> slave)
        {
            Game g; if (archive != null && archives.TryGetValue(archive, out g)) return g;
            foreach (var s in slave) if (slaves.TryGetValue(dir + "/" + s, out g)) return g;
            foreach (var s in slave) if (slaves.TryGetValue(s, out g)) return g;
            if (dirs.TryGetValue(dir, out g)) return g;
            // Dann ähnliche Namen: Fire&Ice und FireAndIce, OutRunSega und OutRun
            foreach (var n in new[] { dir, archive == null ? "" : Regex.Replace(Path.GetFileNameWithoutExtension(archive), @"_v\d.*$", "") }.Concat(slave.Select(s => Regex.Replace(s, @"\.slave.*$", "", RegexOptions.IgnoreCase)))) if ((g = Near(n)) != null) return g;
            return null;
        }

        static readonly Regex GermanName = new Regex(@"_(?:En|Fr|It|Es)*De(?:En|Fr|It|Es)*(?=[_.&]|$)|[_ (\-](?:German|Deutsch)(?=[_. )\-]|$)");
        /// <summary>Steht im Namen vom Archiv oder Ordner, dass es (auch) eine deutsche Fassung ist? Zum Beispiel Ambermoon_v2.3_De.lha oder Elf_v1.3_Ocean_EnFrDe_0473.lha.</summary>
        public static bool IsGerman(string name) { return name != null && GermanName.IsMatch(name); }

        // ---------- Ähnliche Namen ----------

        static readonly Regex Word = new Regex(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+");
        /// <summary>Zusätze, die nichts am Spiel ändern: Fassung, Sprache, Zahl der Disketten, Kickstart, Hersteller.</summary>
        static readonly Regex Extra = new Regex(@"^(?:1|(?:(?:(?:\d+ )?(?:disks?|mb|kb|meg)|kick(?:start)?(?: \d+)*|v(?: \d+)+|cd 32|cdtv|cd|us gold|sega|de|deutsch|german|ger|fr|french|it|italian|es|spanish|en|english|uk|us|usa|ntsc|pal|aga|ecs|ocs|files?|image|alt|fix(?:ed)?|hd|whd(?:load)?|install|arcadia)(?: |$))+)$");
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string> { { "internationalkarateplus", "ikplus" } };

        /// <summary>FireAndIce2 wird Fire And Ice 2.</summary>
        public static string Words(string s) { return Regex.Replace(string.Join(" ", Parts(s)), @"\bplus\b", "+"); }

        static List<string> Parts(string s)
        {
            s = s.Normalize(NormalizationForm.FormD); s = new string(s.Where(c => c < 0x300 || c > 0x36F).ToArray());
            return Word.Matches(s.Replace("&", " And ").Replace("+", " plus ").Replace("'", "")).Cast<Match>().Select(m => m.Value).ToList();
        }

        static string Plain(string w) { w = w.ToLowerInvariant(); return w == "ii" ? "2" : w == "iii" ? "3" : w == "iv" ? "4" : w == "vi" ? "6" : w; }
        static string Key(IEnumerable<string> w, bool the) { var k = string.Concat(w.Select(Plain).Where(x => the || x != "the")); string a; return Alias.TryGetValue(k, out a) ? a : k; }

        void Index(Game g)
        {
            list.Add(g); var all = new HashSet<string>(); var full = Regex.Replace(g.Full, @"\s*\([^)]*\)", ""); var cut = full.IndexOf(" - ", StringComparison.Ordinal);
            foreach (var n in new[] { g.Folder, g.Brief, full, cut > 0 ? full.Substring(0, cut) : full })
            {
                var w = Parts(n); if (w.Count == 0) continue; all.Add(Key(w, true)); all.Add(Key(w, false));
                if (n == g.Folder) { var m = Head(w); all.Add(Key(w.Take(m), true)); }
            }
            foreach (var k in all.Where(q => q.Length > 1)) { List<Game> l; if (!keys.TryGetValue(k, out l)) keys[k] = l = new List<Game>(); l.Add(g); }
        }

        /// <summary>Wie viele Wörter vorn zum Namen gehören, wenn der Rest nur aus Zusätzen besteht.</summary>
        static int Head(List<string> w)
        {
            for (var n = 1; n < w.Count; n++) if (Rest(w, n)) return n;
            return w.Count;
        }
        static bool Rest(List<string> w, int n) { return Extra.IsMatch(string.Join(" ", w.Skip(n)).ToLowerInvariant()); }

        Game Near(string name)
        {
            var w = Parts(name);
            for (var n = w.Count; n > 0; n--)
            {
                if (n < w.Count && !Rest(w, n)) continue;
                List<Game> l; if (!keys.TryGetValue(Key(w.Take(n), true), out l) && !keys.TryGetValue(Key(w.Take(n), false), out l)) continue;
                var low = " " + string.Join(" ", w).ToLowerInvariant() + " "; Func<string, bool> has = t => low.Contains(" " + t + " ");
                var g = l.OrderBy(q => (q.Real ? 0 : 4) + Regex.Matches(q.Full, @"\(([^)]*)\)").Cast<Match>().Sum(m =>
                {
                    var t = m.Groups[1].Value; var hit = t == "German" ? has("de") || has("german") || has("ger") || has("deutsch") : t == "French" ? has("fr") || has("french") : t == "Italian" ? has("it") || has("italian") : t == "Spanish" ? has("es") || has("spanish") : t == "CD32" ? has("cd 32") : has(t.ToLowerInvariant());
                    return hit ? -2 : t == "Files" || t == "Image" ? 1 : 2;
                })).First();
                var rest = string.Join(" ", w.Skip(n)); if (rest == "1") rest = "";
                return new Game { Title = (Key(Parts(g.Folder), true) == Key(w.Take(n), true) ? g.Title : g.Brief) + (rest == "" ? "" : " (" + rest + ")"), Genre = g.Genre, By = g.By, Chipset = g.Chipset, Lemon = g.Lemon, Hol = g.Hol, Pouet = g.Pouet, Year = g.Year, Players = g.Players, Full = g.Full, Brief = g.Brief, File = g.File, Folder = g.Folder, Lang = has("de") || has("german") || has("ger") || has("deutsch") ? "German" : g.Lang, Real = g.Real, Like = true };
            }
            return null;
        }

        /// <summary>Vorschläge zum Suchtext, die besten zuerst.</summary>
        public List<Game> Similar(string text, int max)
        {
            var w = Parts(text).Select(Plain).Where(x => x != "the").ToList(); if (w.Count == 0) return new List<Game>();
            var q = Pairs(Key(w, false));
            return list.Select(g =>
            {
                var a = Key(Parts(g.Full + " " + g.Folder), false); var hits = w.Count(x => a.Contains(x)) / (double)w.Count;
                var best = 0.0; foreach (var n in new[] { g.Brief, g.Folder }) { var p = Pairs(Key(Parts(n), false)); best = Math.Max(best, 2.0 * q.Count(p.Contains) / Math.Max(1, q.Count + p.Count)); }
                return new { g, s = best + hits + (g.Real ? 0.05 : 0) };
            }).Where(x => x.s > 0.6).OrderByDescending(x => x.s).ThenBy(x => x.g.Full, StringComparer.OrdinalIgnoreCase).Take(max).Select(x => x.g).ToList();
        }

        static HashSet<string> Pairs(string s) { var h = new HashSet<string>(); s = "^" + s; for (var i = 0; i + 1 < s.Length; i++) h.Add(s.Substring(i, 2)); return h; }

        static readonly Regex Tag = new Regex(@"\((AGA|CD32|CDTV|Arcadia|NTSC|Game Demo|Beta|Files|Image|Cover Disk|\d+(?:\.\d)?(?:MB|KB)|German|French|Italian|Spanish|Polish|Czech|Danish|Swedish|Greek|Finnish|Dutch|Croatian)\)");

        /// <summary>Kurzer Titel, dazu in Klammern, was die Fassungen eines Spiels unterscheidet.</summary>
        static string Title(string full, string brief)
        {
            var t = brief != "" ? brief : full;
            foreach (Match m in Tag.Matches(full)) if (t.IndexOf(m.Value, StringComparison.OrdinalIgnoreCase) < 0) t += " " + m.Value.Replace("Game Demo", "Demo");
            return t;
        }

        /// <summary>Auf die Genres, die iGame in seiner Liste hat.</summary>
        static string Genre(string s)
        {
            if (s.Contains("/ Adult")) return "Adult";
            if (s.StartsWith("Action / Shooter")) return "Shoot 'em up";
            if (s.StartsWith("Action / Fighter")) return "Beat 'em up";
            if (s.StartsWith("Tabletop / Card")) return "Cards";
            var a = s.Split('/')[0].Trim();
            switch (a)
            {
                case "Beat 'Em Up": return "Beat 'em up";
                case "Sport": return "Sports";
                case "Simulator": return "Simulation";
                case "Management": return "Strategy";
                case "Tabletop": return "Board";
                case "Bat & Ball": return "Bat and ball";
                case "Action": case "Adventure": case "Demo": case "Gambling": case "Maze": case "Pinball": case "Platform": case "Puzzle": case "Quiz": case "Racing": case "RPG": case "Strategy": return a;
                default: return "Misc";
            }
        }

        /// <summary>Inhalt von igame.data. iGame liest Zeilen nur bis 63 Zeichen.</summary>
        public static string Text(Game g)
        {
            Func<string, string, string> l = (k, v) => { v = k + "=" + v; return (v.Length > 60 ? v.Substring(0, 60).TrimEnd() : v) + "\n"; };
            return l("title", g.Title) + l("year", g.Year > 0 ? g.Year.ToString() : "") + l("by", g.By) + l("chipset", g.Chipset) + l("genre", g.Genre) + l("players", g.Players > 0 ? g.Players.ToString() : "") + "exe=\narguments=\n" + l("lemon", g.Lemon) + l("hol", g.Hol) + l("pouet", g.Pouet);
        }
    }
}
