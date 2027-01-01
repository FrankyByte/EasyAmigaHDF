using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace EasyAmigaHdf
{
    /// <summary>Die Spieleliste für AGLaunch, das bei ClassicWB dabei ist. Dessen eigene Liste ist fest und passt nur zu einer bestimmten Sammlung.</summary>
    public static class AgLaunch
    {
        const string Home = "System/AGLaunch";
        static readonly Encoding Latin = Encoding.GetEncoding(28591);
        static readonly Regex Plain = new Regex(@"^[A-Za-z0-9_.&+!:/,\-]{1,150}$");

        public class Item { public string Title, Genre, Dir, File; public int Year; public bool Fav, Demo; public Node Node; }   // Dir: Pfad ab A-Games: oder A-Demos:, ohne / am Ende

        public static bool In(Node sys) { return sys != null && sys.Find(Home + "/Guides/AG-Launch.guide") != null && sys.Find("S/Assign-Startup") != null; }

        /// <summary>Ersetzt die Liste und lässt A-Games: und A-Demos: auf die eigenen Schubladen zeigen. SYS:Games und SYS:Demos bleiben dahinter, dort liegen die Beispiele von ClassicWB.</summary>
        public static void Write(Node sys, List<Item> items, string games, string demos)
        {
            var home = sys.Find(Home); home.Remove("Guides"); home.Remove("Start"); var guides = home.MakeDir("Guides"); var n = 0;
            Func<Item, string, string> line = (g, name) =>
            {
                var cmd = Command(home, g, ref n); var l = Cut(name, 48);
                return ("    @{\"" + l + "\" SYSTEM \"" + cmd + "\"}" + new string(' ', 50 - l.Length) + (g.Genre == "Unknown" ? "" : g.Genre).PadRight(15) + (g.Year > 0 ? g.Year.ToString() : "")).TrimEnd() + "\n";
            };
            items = items.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList();
            // Gibt es einen Titel mehrfach, steht die Schublade dabei, bei mehreren Fassungen in einer Schublade die Datei
            var groups = items.GroupBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToDictionary(q => q.Key, q => q.ToList(), StringComparer.OrdinalIgnoreCase);
            Func<Item, string> leaf = g => g.Dir.Substring(g.Dir.LastIndexOf('/') + 1), stem = g => Regex.Replace(g.File, @"\.slave.*$", "", RegexOptions.IgnoreCase);
            Func<Item, string> title = g =>
            {
                var l = groups[g.Title]; if (l.Count == 1) return g.Title; Func<Func<Item, string>, bool> alone = k => l.Count(x => k(x).Equals(k(g), StringComparison.OrdinalIgnoreCase)) == 1;
                var f = " (" + Cut(alone(leaf) ? leaf(g) : alone(stem) ? stem(g) : leaf(g) + "/" + stem(g), 30) + ")"; return Cut(g.Title, 48 - f.Length) + f;
            };
            var lines = items.Select(g => new { g, key = Letter(g.Title), t = line(g, title(g)) }).ToList();

            var names = new[] { "0_9" }.Concat(Enumerable.Range('A', 26).Select(c => ((char)c).ToString())).ToList(); var b = new StringBuilder();
            int dc = items.Count(g => g.Demo), gc = items.Count - dc;
            b.Append("@database AG-Launch.guide\n@node Main \"AGLaunch\"\n\n  AGLaunch: " + (gc > 0 || dc == 0 ? gc + (gc == 1 ? " Spiel" : " Spiele") : "") + (gc > 0 && dc > 0 ? " und " : "") + (dc > 0 ? dc + (dc == 1 ? " Demo" : " Demos") : "") + "\n\n  Spiele nach Buchstaben\n\n");
            for (var i = 0; i < names.Count; i += 9)
                b.Append("    " + string.Join("  ", names.Skip(i).Take(9).Select(k => { var t = k == "0_9" ? " 0-9 " : i % 9 == 0 && k == names[i] ? "  " + k + "  " : " " + k + " "; return lines.Any(q => !q.g.Demo && q.key == k) ? "@{\"" + t + "\" LINK agl:guides/agl-" + k + ".guide/main}" : t; })).TrimEnd() + "\n");
            b.Append("\n");
            if (dc > 0) b.Append("    @{\" Demos \" LINK agl:guides/agl-Demos.guide/main}\n\n");
            b.Append("  Favoriten\n\n");
            var fav = lines.Where(q => q.g.Fav).ToList(); if (fav.Count == 0) b.Append("    Noch keine. Du markierst sie am PC in EasyAmigaHDF, Tab GAMES.\n"); foreach (var q in fav) b.Append(q.t);
            guides.PutText("AG-Launch.guide", b.Append("\n@endnode\n").ToString());
            Action<string, string> page = (k, t) => guides.PutText("agl-" + k + ".guide", "@database agl-" + k + ".guide\n@node Main \"AGLaunch: " + k.Replace('_', '-') + "\"\n@toc agl:guides/ag-launch.guide/main\n\n" + t + "\n@endnode\n");
            foreach (var k in names.Where(q => lines.Any(x => !x.g.Demo && x.key == q))) page(k, string.Concat(lines.Where(q => !q.g.Demo && q.key == k).Select(q => q.t)));
            if (dc > 0) page("Demos", string.Concat(lines.Where(q => q.g.Demo).Select(q => q.t)));

            var s = Latin.GetString(sys.Find("S/Assign-Startup").Data).Replace("\r", "");
            foreach (var x in new[] { new[] { "Games", games }, new[] { "Demos", demos } }.Where(x => x[1] != null))
                s = Regex.Replace(s, "^Assign >NIL: A-" + x[0] + @": .*\n?", "", RegexOptions.Multiline | RegexOptions.IgnoreCase).TrimEnd('\n') + "\nAssign >NIL: A-" + x[0] + ": " + x[1] + "\nIf Exists SYS:" + x[0] + "\n  Assign >NIL: A-" + x[0] + ": SYS:" + x[0] + " ADD\nEndIf\n";
            sys.Find("S").PutText("Assign-Startup", s);

            // Auch ins Menü Games, dort steht schon iGame
            var m = sys.Find("S/ToolsDaemon.menu"); if (m == null) return; var u = Latin.GetString(m.Data); const string at = "TITLE Games\n", ig = "\tITEM iGame\n\t(WB) SYS:Programs/iGame/iGame\n"; const string own = "\tITEM AGLaunch\n\t(WB) SYS:System/AGLaunch/AG-Launch\n";
            var p = u.IndexOf(at, StringComparison.Ordinal); if (p < 0) return; p += at.Length; if (u.IndexOf(ig, p, StringComparison.Ordinal) == p) p += ig.Length;
            sys.Find("S").PutText("ToolsDaemon.menu", u.Insert(p, own));
        }

        // ---------- Menü RUN von ClassicWB ----------

        const string Files = "System/BMenu/Files", Bench = "System/BMenu/LBench", Env = "Prefs/Env-Archive";
        public const string FavItem = "FrankyGames", FavName = "FrankyFav";   // Menüpunkt und Programm. Der Name steckt im Programm und muss 9 Zeichen haben

        /// <summary>
        /// Games, Demos und Other im Menü RUN öffnen GamesMenu, DemosMenu und OtherMenu. Das ist dreimal dasselbe Programm (OtherMenu 1.20 von W. Pirani), ClassicWB hat nur den Namen darin getauscht.
        /// Die Listen sind Textdateien, je Zeile ein Icon ohne .info. Aus Other wird FrankyGames mit den Favoriten. Rückgabe: wie viele kein Icon haben und deshalb fehlen.
        /// </summary>
        public static int RunMenu(Node sys, List<Item> items)
        {
            var files = sys.Find(Files); if (files == null) return 0; var miss = 0;
            var all = items.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).Select(g => { var i = Icon(g.Node, g.File); if (i == null) miss++; return new { g, path = i == null ? null : (g.Demo ? "A-Demos:" : "A-Games:") + g.Dir + (g.Dir == "" ? "" : "/") + i }; }).Where(q => q.path != null).ToList();
            Action<string, IEnumerable<string>> list = (name, l) => { var t = string.Concat(l.Distinct(StringComparer.OrdinalIgnoreCase).Select(p => p + "\n")); var d = files.Find(name); if (t != "" && d != null) d.PutText(name + ".menu", t); };
            list("GamesMenu", all.Where(q => !q.g.Demo).Select(q => q.path)); list("DemosMenu", all.Where(q => q.g.Demo).Select(q => q.path));
            var fav = all.Where(q => q.g.Fav).Select(q => q.path).ToList(); if (fav.Count == 0) return miss;
            list("OtherMenu", fav);   // die Knopfleiste (Pfeil) öffnet weiter OtherMenu, dort stehen dann auch die Favoriten

            // FrankyFav ist eine Kopie von OtherMenu, das Original bleibt
            var prog = sys.Find(Bench + "/OtherMenu"); var m = sys.Find("S/ToolsDaemon.menu"); const string item = " Other\n\t(WB) SYS:" + Bench + "/OtherMenu\n"; if (prog == null || m == null) return miss;
            var u = Latin.GetString(m.Data).Replace("\r", ""); if (u.IndexOf(item, StringComparison.Ordinal) < 0) return miss;
            var b = Latin.GetString(prog.Data).Replace("OtherMenu", FavName); var ok = b.Length == prog.Data.Length && b.Contains("LAUNCH:" + FavName + "/" + FavName + ".menu");
            if (ok)
            {
                var bench = sys.Find(Bench); bench.Put(new Node { Name = FavName, Data = Latin.GetBytes(b), Bits = prog.Bits, Date = prog.Date }); if (bench.Find("OtherMenu.info") != null) bench.Put(bench.Find("OtherMenu.info"), FavName + ".info");
                var own = files.MakeDir(FavName); foreach (var x in new[] { ".menu", ".menu.info" }) { var o = files.Find("OtherMenu/OtherMenu" + x); if (o != null) own.Put(o, FavName + x); }
                var i = files.Find("OtherMenu.info"); if (i != null) { files.Put(i, FavName + ".info"); AddonContext.FreePosition(files.Find(FavName + ".info")); }
                var p = sys.Find(Env + "/OtherMenu/OtherMenu.prefs"); if (p != null) sys.MakeDir(Env + "/" + FavName).Put(p, FavName + ".prefs");
            }
            sys.Find("S").PutText("ToolsDaemon.menu", u.Replace(item, " " + FavItem + "\n\t(WB) SYS:" + Bench + "/" + (ok ? FavName : "OtherMenu") + "\n")); return miss;
        }

        /// <summary>Am liebsten über das Icon, darin stehen die Einstellungen vom Spiel. Leerzeichen und fehlende Icons gehen nur über ein kleines Skript.</summary>
        static string Command(Node home, Item g, ref int n)
        {
            var icon = Icon(g.Node, g.File); var dir = (g.Demo ? "A-Demos:" : "A-Games:") + g.Dir; var full = dir + (g.Dir == "" ? "" : "/") + icon;
            if (icon != null && Plain.IsMatch(full)) return "agl:c/wbrun " + full;
            Func<string, string> q = x => "\"" + x.Replace("*", "**") + "\""; var slave = g.File.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0;
            var t = icon != null ? "AGL:C/wbrun " + q(full) + "\n" : "CD " + q(dir) + "\n" + (slave ? "C:WHDLoad " + q(g.File) + " PRELOAD\n" : "Stack 20000\nRun >NIL: <NIL: " + q(g.File) + "\n");
            home.MakeDir("Start").PutText((++n).ToString(), t); return "Execute agl:Start/" + n;
        }

        /// <summary>Das Icon zu diesem Slave, ohne .info. Eine Schublade kann mehrere haben, zum Beispiel für AGA.</summary>
        static string Icon(Node dir, string file)
        {
            var slave = file.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0; var l = new List<KeyValuePair<string, string>>();
            foreach (var c in dir.Children.Values.Where(x => !x.IsDir && x.Name.EndsWith(".info", StringComparison.OrdinalIgnoreCase) && x.Length > 78 && x.Length < 300000))
            {
                var name = c.Name.Substring(0, c.Name.Length - 5); if (!slave) { if (name.Equals(file, StringComparison.OrdinalIgnoreCase)) return name; continue; }
                var b = c.Bytes(); if (b[0] != 0xE3 || b[1] != 0x10 || b[48] != 3 && b[48] != 4) continue;   // Programm oder Projekt
                var t = Latin.GetString(b).ToLowerInvariant(); if (t.Contains("whdload")) l.Add(new KeyValuePair<string, string>(name, t));
            }
            if (!slave) return null; var low = file.ToLowerInvariant(); var stem = Regex.Replace(low, @"\.slave.*$", "");
            Func<KeyValuePair<string, string>, bool> same = x => x.Key.Equals(stem, StringComparison.OrdinalIgnoreCase);
            var hit = l.Where(x => Slave(x.Value) == low).OrderBy(x => same(x) ? 0 : 1).Concat(l.Where(x => same(x) && Slave(x.Value) == null)).ToList();
            return hit.Count > 0 ? hit[0].Key : null;
        }

        /// <summary>Der Merkmal-Eintrag SLAVE= aus dem Icon. Vor jedem Eintrag steht seine Länge, so zählen auskommentierte nicht mit.</summary>
        static string Slave(string t)
        {
            for (var i = t.IndexOf("slave=", StringComparison.Ordinal); i >= 0; i = t.IndexOf("slave=", i + 1, StringComparison.Ordinal))
            {
                var e = t.IndexOf('\0', i); if (e < 0 || i < 4) continue; var n = e - i + 1;
                if ((t[i - 4] << 24 | t[i - 3] << 16 | t[i - 2] << 8 | t[i - 1]) == n) return t.Substring(i + 6, e - i - 6).Trim();
            }
            return null;
        }

        internal static string Letter(string t)
        {
            foreach (var c in t.Normalize(NormalizationForm.FormD)) { var u = char.ToUpperInvariant(c); if (u >= 'A' && u <= 'Z') return u.ToString(); if (u >= '0' && u <= '9') return "0_9"; }
            return "0_9";
        }

        static string Cut(string s, int n) { s = s.Replace('\\', '/').Replace('"', '\''); return s.Length > n ? s.Substring(0, n).TrimEnd() : s; }
    }
}
