using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>Was der Nutzer selbst zugeordnet hat. Spiele.ini neben der EXE, ein Abschnitt je Archiv oder Spieleordner.</summary>
    public class SpieleEigene
    {
        readonly Dictionary<string, SpieleDb.Game> all = new Dictionary<string, SpieleDb.Game>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> favs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> bought = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // gekauft, mit Datum
        readonly Dictionary<string, bool> german = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);   // vom Nutzer als deutsch markiert, false: doch nicht deutsch
        public static string FilePath { get { return Ini.Locate("Spiele.ini"); } }
        public const string Head = "EasyAmigaHDF by FrankyByte: Spiele, die du im Tab GAMES selbst zugeordnet oder als Favorit, gekauft oder deutsch markiert hast.\nIn eckigen Klammern steht der Name vom Archiv oder vom Spieleordner.";

        public static SpieleEigene Load()
        {
            var r = new SpieleEigene();
            foreach (var s in Ini.Read(FilePath).Sections)
            {
                Func<string, string> v = k => s.Value.Where(q => q.Key.Equals(k, StringComparison.OrdinalIgnoreCase)).Select(q => q.Value).LastOrDefault() ?? ""; int y, p;
                int.TryParse(v("jahr"), out y); int.TryParse(v("spieler"), out p); if (v("favorit") == "ja") r.favs.Add(s.Key); if (v("gekauft") != "") r.bought[s.Key] = v("gekauft"); if (v("deutsch") != "") r.german[s.Key] = v("deutsch") == "ja"; if (v("titel") == "") continue;
                r.all[s.Key] = new SpieleDb.Game { Title = v("titel"), Genre = v("genre"), Chipset = v("chipsatz"), Year = y, Players = p, By = v("von"), Lemon = v("lemon"), Hol = v("hol"), Pouet = v("pouet"), Lang = v("sprache") };
            }
            return r;
        }

        public SpieleDb.Game Find(string key) { SpieleDb.Game g; return key != null && all.TryGetValue(key, out g) ? g : null; }

        public bool Fav(string key) { return key != null && favs.Contains(key); }
        public void Fav(IEnumerable<string> keys, bool on) { foreach (var k in keys) if (on) favs.Add(k); else favs.Remove(k); Save(); }

        /// <summary>Kaufdatum als 2027-01-31, leer: nicht gekauft.</summary>
        public string Bought(string key) { string d; return key != null && bought.TryGetValue(key, out d) ? d : ""; }
        public void Bought(IEnumerable<string> keys, bool on) { foreach (var k in keys) if (!on) bought.Remove(k); else if (!bought.ContainsKey(k)) bought[k] = DateTime.Now.ToString("yyyy-MM-dd"); Save(); }

        /// <summary>Selbst als deutsch markiert? null: nicht angefasst, dann zählt die Datenbank.</summary>
        public bool? German(string key) { bool b; return key != null && german.TryGetValue(key, out b) ? b : (bool?)null; }
        public void German(IEnumerable<string> keys, bool on) { foreach (var k in keys) german[k] = on; Save(); }

        /// <summary>Alles, was zu einem Archiv gemerkt ist, auch für den entpackten Ordner merken.</summary>
        public void Copy(string from, string to)
        {
            if (from.Equals(to, StringComparison.OrdinalIgnoreCase)) return; SpieleDb.Game g; string d; bool b; if (german.TryGetValue(from, out b)) german[to] = b;
            if (all.TryGetValue(from, out g)) all[to] = g; if (favs.Contains(from)) favs.Add(to); if (bought.TryGetValue(from, out d)) bought[to] = d; Save();
        }

        public void Set(string key, SpieleDb.Game g) { Set(new[] { new KeyValuePair<string, SpieleDb.Game>(key, g) }); }
        public void Set(IEnumerable<KeyValuePair<string, SpieleDb.Game>> news)
        {
            foreach (var n in news) if (n.Value == null) all.Remove(n.Key); else all[n.Key] = n.Value;
            Save();
        }

        void Save()
        {
            var i = new Ini(); Action<List<KeyValuePair<string, string>>, string, string> add = (l, k, v) => { if (!string.IsNullOrEmpty(v) && v != "0") l.Add(new KeyValuePair<string, string>(k, v)); };
            foreach (var key in all.Keys.Union(favs, StringComparer.OrdinalIgnoreCase).Union(bought.Keys, StringComparer.OrdinalIgnoreCase).Union(german.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(q => q, StringComparer.OrdinalIgnoreCase))
            {
                var l = new List<KeyValuePair<string, string>>(); SpieleDb.Game x; if (favs.Contains(key)) add(l, "favorit", "ja"); add(l, "gekauft", Bought(key)); if (german.ContainsKey(key)) add(l, "deutsch", german[key] ? "ja" : "nein");
                if (all.TryGetValue(key, out x)) { add(l, "titel", x.Title); add(l, "genre", x.Genre); add(l, "jahr", x.Year.ToString()); add(l, "spieler", x.Players.ToString()); add(l, "chipsatz", x.Chipset); add(l, "von", x.By); add(l, "lemon", x.Lemon); add(l, "hol", x.Hol); add(l, "pouet", x.Pouet); add(l, "sprache", x.Lang); }
                i.Set(key, l);
            }
            i.Write(FilePath, Head);
        }
    }

    /// <summary>Fenster nach Doppelklick auf ein Spiel: aus der Datenbank wählen oder selbst eintragen.</summary>
    public class SpieleWahl : Form
    {
        readonly TextBox find = new TextBox(), title = new TextBox { MaxLength = 54 }; readonly ListView lv = new ListView(); readonly ComboBox genre = new ComboBox(), chip = new ComboBox();
        readonly NumericUpDown year = new NumericUpDown { Maximum = 2100 }, players = new NumericUpDown { Maximum = 99 }; readonly Timer wait = new Timer { Interval = 250 };
        readonly SpieleDb db; SpieleDb.Game from;
        public SpieleDb.Game Result; public bool Forget;

        public SpieleWahl(Font font, SpieleDb d, Spiele.Row r, bool own)
        {
            db = d; Font = font; Text = L.T("Spiel zuordnen: ") + r.File; ClientSize = new Size(820, 500); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            Action<Control, int, int, int, int> at = (c, x, y, w, h) => { c.SetBounds(x, y, w, h); Controls.Add(c); }; Action<string, int, int> lab = (t, x, y) => Controls.Add(new Label { Text = t, AutoSize = true, Location = new Point(x, y) });
            lab(L.T("In der Datenbank suchen:"), 14, 17); at(find, 170, 14, 636, 23);
            lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.MultiSelect = false; at(lv, 14, 46, 792, 270);
            foreach (var c in new[] { new { t = L.T("Titel"), w = 330 }, new { t = "Genre", w = 100 }, new { t = L.T("Jahr"), w = 45 }, new { t = L.T("Spieler"), w = 55 }, new { t = L.T("Chipsatz"), w = 65 }, new { t = L.T("Archiv in der Sammlung"), w = 172 } }) lv.Columns.Add(c.t, c.w);
            lab(db == null ? L.T("Die Datenbank ist nicht geladen. Du kannst die Angaben hier selbst eintragen.") : L.T("Ein Spiel anklicken übernimmt die Angaben nach unten. Dort kannst du alles ändern oder ganz selbst eintragen."), 14, 326);
            lab(L.T("Titel in iGame:"), 14, 359); at(title, 110, 356, 420, 23); lab("Genre:", 550, 359); at(genre, 606, 356, 200, 23);
            lab(L.T("Jahr:"), 14, 393); at(year, 110, 390, 70, 23); lab(L.T("Spieler:"), 200, 393); at(players, 254, 390, 50, 23); lab(L.T("Chipsatz:"), 330, 393); at(chip, 396, 390, 134, 23);
            var itch = new LinkLabel { Text = L.T("Meine Sammlung bei itch.io öffnen"), AutoSize = true, Location = new Point(550, 393) }; Controls.Add(itch); itch.LinkClicked += (s, e) => NewPage.Itch();
            genre.Items.AddRange(SpieleDb.Genres); chip.Items.AddRange(new[] { "", "OCS", "ECS", "AGA" });
            var ok = new Button { Text = L.T("Übernehmen"), UseVisualStyleBackColor = true }; var no = new Button { Text = L.T("Abbrechen"), DialogResult = DialogResult.Cancel, UseVisualStyleBackColor = true }; at(ok, 590, 450, 110, 34); at(no, 706, 450, 100, 34);
            if (own) { var del = new Button { Text = L.T("Meine Zuordnung löschen"), UseVisualStyleBackColor = true }; at(del, 14, 450, 180, 34); del.Click += (s, e) => { Forget = true; DialogResult = DialogResult.OK; }; }
            CancelButton = no; AcceptButton = ok; Look.Apply(this);
            Fill(new SpieleDb.Game { Title = r.Title, Genre = r.Genre, Year = r.Year, Players = r.Players, Chipset = r.Chipset }); from = null;
            ok.Click += (s, e) =>
            {
                var t = title.Text.Trim(); if (t == "") { MessageBox.Show(this, L.T("Der Titel fehlt noch."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Result = new SpieleDb.Game { Title = t, Genre = genre.Text.Trim(), Year = (int)year.Value, Players = (int)players.Value, Chipset = chip.Text.Trim(), By = from == null ? "" : from.By, Lemon = from == null ? "" : from.Lemon, Hol = from == null ? "" : from.Hol, Pouet = from == null ? "" : from.Pouet, Lang = from == null ? "" : from.Lang }; DialogResult = DialogResult.OK;
            };
            lv.SelectedIndexChanged += (s, e) => { if (lv.SelectedItems.Count > 0) Fill((SpieleDb.Game)lv.SelectedItems[0].Tag); };
            lv.DoubleClick += (s, e) => { if (lv.SelectedItems.Count > 0) ok.PerformClick(); };
            find.Enabled = lv.Enabled = db != null; wait.Tick += (s, e) => { wait.Stop(); Search(); }; find.TextChanged += (s, e) => { wait.Stop(); wait.Start(); };
            var leaf = r.File.Substring(r.File.LastIndexOf('/') + 1); leaf = Path.GetExtension(leaf).Length == 4 ? Path.GetFileNameWithoutExtension(leaf) : leaf;
            find.Text = SpieleDb.Words(Spiele.Bare(leaf)); wait.Stop(); Search();
        }

        void Fill(SpieleDb.Game g)
        {
            from = g; title.Text = g.Title; genre.Text = g.Genre ?? ""; chip.Text = g.Chipset ?? ""; year.Value = Math.Max(0, Math.Min(2100, g.Year)); players.Value = Math.Max(0, Math.Min(99, g.Players));
        }

        void Search()
        {
            if (db == null) return; lv.BeginUpdate(); lv.Items.Clear();
            foreach (var g in db.Similar(find.Text, 60)) lv.Items.Add(new ListViewItem(new[] { g.Full, g.Genre, g.Year > 0 ? g.Year.ToString() : "", g.Players > 0 ? g.Players.ToString() : "", g.Chipset, g.File }) { Tag = g });
            lv.EndUpdate();
        }

        protected override void Dispose(bool disposing) { if (disposing) wait.Dispose(); base.Dispose(disposing); }
    }
}
