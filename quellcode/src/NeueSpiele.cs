using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>Liste mit Häkchen. Ein Doppelklick auf die Zeile setzt sonst auch das Häkchen um.</summary>
    public class CheckList : ListView
    {
        public event Action<ListViewItem> Open;
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x203) { var l = (long)m.LParam; var h = HitTest((short)(l & 0xFFFF), (short)(l >> 16 & 0xFFFF)); if (h.Item != null && h.Location != ListViewHitTestLocations.StateImage) { var i = h.Item; BeginInvoke(new Action(() => { if (Open != null) Open(i); })); return; } }
            base.WndProc(ref m);
        }
    }

    /// <summary>Tab ADD NEW Games: neue Spiele ansehen und bearbeiten, dann in den Spiele-Ordner kopieren oder als Paket für EasyAddGames speichern.</summary>
    public class NewPage : TabPage
    {
        static readonly Color Dim = Color.FromArgb(105, 105, 105), Red = Color.FromArgb(163, 32, 26), Green = Color.FromArgb(24, 130, 60), Amber = Color.FromArgb(170, 100, 0), Grey = Color.FromArgb(217, 217, 217);
        public const string BoughtDir = "_Gekaufte Games", OldDir = "Gekaufte Games";   // der Unterstrich bringt ihn im Explorer nach oben
        readonly CheckList lv = new CheckList(); readonly Label lState = new Label(), lDest = new Label(); readonly ComboBox cSub = new ComboBox(); readonly ProgressBar bar = new ProgressBar();
        readonly Button bDir = new Button(), bFile = new Button(), bClear = new Button(), bEdit = new Button(), bFav = new Button(), bBought = new Button(), bAll = new Button(), bNone = new Button(), bCopy = new Button(), bLha = new Button(), bBack = new Button();
        readonly List<string> sources = new List<string>(); List<Spiele.Row> rows = new List<Spiele.Row>(); readonly HashSet<string> off = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CancellationTokenSource running; int readNo, sort; bool filling, down; SpieleDb db; string lastDir = "", lastLha = "";

        public Func<Task<SpieleDb>> Db = () => Task.FromResult<SpieleDb>(null);   // null, wenn sie sich nicht laden lässt
        public Func<SpieleEigene> Own = SpieleEigene.Load;
        public Func<string> Games = () => "";     // Ordner mit Spielen aus dem Tab GAMES
        public event Action Changed, Back;        // Spiele.ini oder Spiele-Ordner geändert, Knopf Zurück
        public bool Busy { get { return running != null; } }

        public NewPage(Font font, ToolTip tip) : base("ADD NEW Games")
        {
            Font = font; BackColor = Grey;
            var g1 = Box(L.T("1  Neue Spiele holen"), 8, 6, 1112, 84);
            Btn(g1, bDir, L.T("Ordner ..."), 14, 24, 110, 27); Btn(g1, bFile, L.T("Archive ..."), 130, 24, 110, 27); Btn(g1, bClear, L.T("Liste leeren"), 246, 24, 110, 27);
            Note(g1, L.T("Zum Beispiel frisch gekaufte Spiele von itch.io. Ordner und Archive (LHA, LZX, ZIP) kannst du auch hierher ziehen. Mehrmals holen geht, alles kommt in dieselbe Liste."), 370, 20, 730, 34);
            Note(g1, L.T("Geht mit WHDLoad-Spielen und mit Spielen, die einfach als Programm starten. Reine Disketten (ADF) gehen nicht."), 14, 58, 850, 18);
            var itch = new LinkLabel { Text = L.T("Meine Sammlung bei itch.io öffnen") }; Place(g1, itch, 880, 58, 220, 18); itch.TextAlign = ContentAlignment.TopRight; itch.LinkClicked += (s, e) => Itch();
            tip.SetToolTip(bDir, L.T("Ein Ordner mit einem oder mehreren Spielen, Unterordner werden mit gelesen.")); tip.SetToolTip(bFile, L.T("Ein oder mehrere Archive auswählen."));

            var g2 = Box(L.T("2  Auswählen und bearbeiten"), 8, 94, 1112, 378);
            Place(g2, lState, 14, 26, 560, 20); lState.AutoEllipsis = true;
            Btn(g2, bEdit, L.T("Bearbeiten ..."), 584, 21, 104, 27); Btn(g2, bFav, L.T("Favorit"), 694, 21, 80, 27); Btn(g2, bBought, L.T("Gekauft"), 780, 21, 80, 27); Btn(g2, bAll, L.T("Alle ankreuzen"), 866, 21, 120, 27); Btn(g2, bNone, L.T("Keins"), 992, 21, 106, 27);
            lv.View = View.Details; lv.CheckBoxes = true; lv.FullRowSelect = true; lv.HideSelection = false; lv.ShowItemToolTips = true; lv.SmallImageList = MainForm.Star(); Place(g2, lv, 14, 54, 1084, 312);
            foreach (var c in new[] { new { t = L.T("Titel am Amiga"), w = 300 }, new { t = "Genre", w = 110 }, new { t = L.T("Jahr"), w = 50 }, new { t = L.T("Spieler"), w = 60 }, new { t = L.T("Chipsatz"), w = 70 }, new { t = L.T("Gekauft"), w = 84 }, new { t = L.T("Angaben"), w = 176 }, new { t = L.T("Archiv oder Ordner"), w = 206 } }) lv.Columns.Add(c.t, c.w);
            tip.SetToolTip(bFav, L.T("Macht die markierten Spiele zu Favoriten oder nimmt sie wieder heraus. Geht auch mit der Leertaste.")); tip.SetToolTip(bBought, L.T("Merkt sich die markierten Spiele als gekauft, mit dem heutigen Datum.\nIm Tab GAMES kannst du danach filtern."));

            var g3 = Box(L.T("3  Am PC ablegen"), 8, 476, 550, 120);
            Lab(g3, L.T("Unterordner:"), 14, 29); cSub.DropDownStyle = ComboBoxStyle.DropDown; cSub.MaxLength = 60; cSub.Text = BoughtDir; Place(g3, cSub, 104, 26, 210, 23); Btn(g3, bCopy, L.T("In den Spiele-Ordner kopieren"), 326, 23, 210, 30);
            Place(g3, lDest, 14, 60, 522, 50); lDest.ForeColor = Dim;
            tip.SetToolTip(cSub, L.T("Unterordner im Ordner mit Spielen aus dem Tab GAMES. Auswählen oder einen neuen Namen eintippen. Leer: direkt hinein.\nAm Amiga heißt die Schublade genauso, auch im LHA-Paket."));
            var g4 = Box(L.T("4  Für den Amiga"), 570, 476, 550, 120);
            Btn(g4, bLha, L.T("Als LHA exportieren ..."), 326, 23, 210, 30); Note(g4, L.T("Ein Paket für EasyAddGames."), 14, 29, 300, 20);
            Note(g4, L.T("Die LHA-Datei aufs Netzlaufwerk, die SD-Karte oder eine CF-Karte legen und am Amiga in EasyAddGames auswählen. Es prüft das Paket, kopiert die Spiele und trägt sie in iGame und AGLaunch ein."), 14, 60, 522, 50);

            Btn(this, bBack, L.T("Zurück zur Festplatte"), 8, 604, 200, 40); bBack.Click += (s, e) => { if (running != null) running.Cancel(); else if (Back != null) Back(); };
            Note(this, L.T("Haken: kommt mit. Doppelklick: Titel, Genre und Jahr ändern. Das Tool merkt sich alles in Spiele.ini, also gilt es später auch im Tab GAMES.\nDie Originale bleiben, wo sie sind, es wird nur kopiert."), 220, 604, 896, 34); Place(this, bar, 220, 640, 900, 10); bar.Visible = false;

            bDir.Click += (s, e) => { using (var d = new FolderBrowserDialog { Description = L.T("Ordner mit neuen Spielen"), ShowNewFolderButton = false, SelectedPath = Directory.Exists(lastDir) ? lastDir : "" }) if (d.ShowDialog(FindForm()) == DialogResult.OK) { lastDir = d.SelectedPath; Add(new[] { d.SelectedPath }); } };
            bFile.Click += (s, e) => { using (var d = new OpenFileDialog { Title = L.T("Archive mit neuen Spielen"), Multiselect = true, Filter = L.T("Archive (*.lha;*.lzx;*.zip)|*.lha;*.lzh;*.lzx;*.zip") }) if (d.ShowDialog(FindForm()) == DialogResult.OK) Add(d.FileNames); };
            bClear.Click += (s, e) => { sources.Clear(); off.Clear(); readNo++; rows = new List<Spiele.Row>(); Show_(); };
            bEdit.Click += (s, e) => Edit(); bFav.Click += (s, e) => Mark(true); bBought.Click += (s, e) => Mark(false); bAll.Click += (s, e) => CheckAll(true); bNone.Click += (s, e) => CheckAll(false);
            lv.ItemCheck += (s, e) => { if (!filling && ((Spiele.Row)lv.Items[e.Index].Tag).Broken) e.NewValue = CheckState.Unchecked; };
            lv.ItemChecked += (s, e) => { if (filling) return; var r = (Spiele.Row)e.Item.Tag; if (r == null || r.Broken) return; if (e.Item.Checked) off.Remove(r.Path); else off.Add(r.Path); filling = true; foreach (ListViewItem i in lv.Items) { var q = (Spiele.Row)i.Tag; if (!q.Broken && q.Path.Equals(r.Path, StringComparison.OrdinalIgnoreCase)) i.Checked = e.Item.Checked; } filling = false; State_(); };
            lv.SelectedIndexChanged += (s, e) => State_(); lv.Open += i => Edit((Spiele.Row)i.Tag);
            lv.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; Edit(); } if (e.KeyCode == Keys.Space) { e.Handled = e.SuppressKeyPress = true; Mark(true); } if (e.KeyCode == Keys.A && e.Control) { e.Handled = true; foreach (ListViewItem i in lv.Items) i.Selected = true; } };
            lv.ColumnClick += (s, e) => { down = sort == e.Column && !down; sort = e.Column; Show_(); };
            cSub.DropDown += (s, e) => Subs(); cSub.TextChanged += (s, e) => State_(); bCopy.Click += async (s, e) => await Copy_(); bLha.Click += async (s, e) => await Export();
            foreach (var c in new Control[] { this, lv }) { c.AllowDrop = true; c.DragEnter += (s, e) => { if (running == null && Enabled && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; }; c.DragDrop += (s, e) => Add((string[])e.Data.GetData(DataFormats.FileDrop)); }
            Show_();
        }

        // ---------- Liste ----------

        public void Add(IEnumerable<string> paths)
        {
            foreach (var p in paths.Where(x => Directory.Exists(x) || Regex.IsMatch(x, @"\.(lha|lzh|lzx|zip)$", RegexOptions.IgnoreCase))) if (!sources.Contains(p, StringComparer.OrdinalIgnoreCase)) sources.Add(p);
            var _ = Read();
        }

        public async Task Read()
        {
            var no = ++readNo; if (sources.Count == 0) { Show_(); return; } Say(L.T("Lese die Spiele ein ..."), Dim);
            try
            {
                db = await Db(); if (no != readNo || IsDisposed) return; var l = sources.ToList(); var own = Own();
                var r = await Task.Run(() => Spiele.PreviewNew(l, db, own, CancellationToken.None)); if (no != readNo || IsDisposed) return; rows = r; Show_();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is UserException) { if (no == readNo && !IsDisposed) Say(L.T("Das Einlesen geht gerade nicht: ") + e.Message, Red); }
        }

        void Show_()
        {
            var i = sort; Func<Spiele.Row, string[]> cells = r => new[] { r.Title, r.Genre, r.Year > 0 ? r.Year.ToString() : "", r.Players > 0 ? r.Players.ToString() : "", r.Chipset, Day(r.Bought), r.State, r.File };
            var l = rows.Select(r => new { r, c = cells(r) }).OrderBy(q => i == 5 ? q.r.Bought ?? "" : q.c[i] ?? "", StringComparer.CurrentCultureIgnoreCase).ToList(); if (down) l.Reverse();
            filling = true; lv.BeginUpdate(); lv.Items.Clear();
            lv.Items.AddRange(l.Select(q => new ListViewItem(q.c.Select(z => z ?? "").ToArray()) { Tag = q.r, ImageIndex = q.r.Fav ? 0 : -1, Checked = !q.r.Broken && !off.Contains(q.r.Path), ForeColor = q.r.Broken ? Red : q.r.Like || q.r.Bad ? Amber : lv.ForeColor }).ToArray());
            lv.EndUpdate(); filling = false; State_();
        }

        public static string Day(string d) { DateTime t; return DateTime.TryParseExact(d, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out t) ? t.ToString("dd.MM.yyyy") : d ?? ""; }

        public int Count { get { return rows.Count; } }
        List<string> Picked() { return rows.Where(r => !r.Broken && !off.Contains(r.Path)).Select(r => r.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); }
        List<Spiele.Row> Selected() { return lv.SelectedItems.Cast<ListViewItem>().Select(i => (Spiele.Row)i.Tag).Where(r => !r.Broken).ToList(); }

        void State_()
        {
            if (filling) return; var busy = running != null; int n = Picked().Count, sel = Selected().Count, bad = rows.Count(r => r.Broken), open = rows.Count(r => r.Bad && !r.Broken && !r.Mine);
            foreach (var b in new Control[] { bDir, bFile, lv, cSub }) b.Enabled = !busy; bClear.Enabled = !busy && sources.Count > 0; bEdit.Enabled = !busy && sel == 1; bFav.Enabled = bBought.Enabled = !busy && sel > 0; bAll.Enabled = bNone.Enabled = !busy && rows.Count > 0; bCopy.Enabled = bLha.Enabled = !busy && n > 0;
            bBack.Text = busy ? L.T("Abbrechen") : L.T("Zurück zur Festplatte"); bar.Visible = busy; if (busy) return;
            if (rows.Count == 0) Say(sources.Count == 0 ? L.T("Noch nichts gewählt.") : L.T("Darin ist nichts, was von der Festplatte startet."), sources.Count == 0 ? Dim : Red);
            else Say(n + L.T(" von ") + rows.Where(r => !r.Broken).Select(r => r.Path).Distinct().Count() + L.T(" angekreuzt") + (open > 0 ? ", " + open + L.T(" nicht erkannt: Doppelklick und Titel prüfen") : "") + (bad > 0 ? ", " + bad + (bad == 1 ? L.T(" geht") : L.T(" gehen")) + L.T(" nicht") : "") + ".", open + bad > 0 ? Amber : Green);
            var g = Games(); string s, err = Sub(out s); lDest.ForeColor = err != null ? Red : Dim;
            lDest.Text = err ?? (g == "" ? L.T("Im Tab GAMES ist noch kein Ordner mit Spielen gewählt. Beim Kopieren fragt das Tool danach.") : L.T("Kommt nach: ") + (s == "" ? g : Path.Combine(g, s)));
        }

        /// <summary>Der Unterordner, so dass ihn Windows und der Amiga nehmen. null: in Ordnung.</summary>
        string Sub(out string s)
        {
            s = Regex.Replace(cSub.Text.Trim().Replace('/', '\\').Trim('\\'), @"\s*\\+\s*", "\\"); if (s == "") return null;
            return s.Split('\\').Any(p => p == "" || p == "." || p == ".." || p.EndsWith(".") || p.Length > 30 || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || p.Any(c => c > 255)) ? L.T("Der Unterordner geht so nicht. Ohne Sonderzeichen wie : ? * und höchstens 30 Zeichen.") : null;
        }

        void Subs()
        {
            var l = new List<string> { "", BoughtDir }; try { var g = Games(); if (Directory.Exists(g)) l.AddRange(new DirectoryInfo(g).GetDirectories().Where(d => !d.GetFiles().Any(f => f.Name.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) >= 0 || f.Name.Equals("igame.data", StringComparison.OrdinalIgnoreCase))).Take(200).Select(d => d.Name)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            var t = cSub.Text; cSub.Items.Clear(); cSub.Items.AddRange(l.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()); cSub.Text = t;
        }

        void CheckAll(bool on) { off.Clear(); if (!on) foreach (var r in rows) off.Add(r.Path ?? ""); Show_(); }

        void Edit(Spiele.Row r = null)
        {
            if (running != null || r == null && lv.SelectedItems.Count == 0) return; if (r == null) r = (Spiele.Row)lv.SelectedItems[0].Tag;
            if (r.Broken) { Warn(r.File + "\n\n" + (r.State.Contains("ADF") ? L.T("Darin sind nur Disketten-Images. Die starten nicht von der Festplatte. Für viele Spiele gibt es ein WHDLoad-Paket auf whdload.de, damit geht es.") : r.State.StartsWith(L.T("Archiv im Archiv")) ? L.T("Pack das äußere Archiv am PC aus und hol dann den Ordner.") : r.State == L.T("Archiv ist kaputt") ? L.T("Das Archiv lässt sich nicht lesen. Lade es neu herunter.") : L.T("Darin ist weder ein WHDLoad-Spiel noch ein Amiga-Programm."))); return; }
            using (var f = new SpieleWahl(Font, db, r, Own().Find(r.Key) != null))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return; if (!Save(() => Own().Set(r.Key, f.Forget ? null : f.Result))) return;
                if (f.Forget) { var _ = Read(); return; }
                var g = f.Result; foreach (var q in rows.Where(q => !q.Broken && q.Key.Equals(r.Key, StringComparison.OrdinalIgnoreCase))) { q.Title = g.Title; q.Genre = g.Genre; q.Year = g.Year; q.Players = g.Players; q.Chipset = g.Chipset; q.State = Spiele.MineText; q.Mine = true; q.Bad = q.Like = false; }
            }
            Show_();
        }

        /// <summary>Sind alle markierten schon Favorit oder gekauft, kommt die Markierung weg, sonst kommt sie an alle.</summary>
        void Mark(bool fav)
        {
            var l = Selected(); if (l.Count == 0) return; var on = l.Any(r => fav ? !r.Fav : r.Bought == ""); var keys = new HashSet<string>(l.Select(r => r.Key), StringComparer.OrdinalIgnoreCase);
            if (!Save(() => { if (fav) Own().Fav(keys, on); else Own().Bought(keys, on); })) return;
            foreach (var q in rows.Where(q => !q.Broken && keys.Contains(q.Key))) if (fav) q.Fav = on; else q.Bought = Own().Bought(q.Key);
            Show_(); foreach (ListViewItem i in lv.Items) if (l.Contains((Spiele.Row)i.Tag)) i.Selected = true;
        }

        bool Save(Action a)
        {
            try { a(); if (Changed != null) Changed(); return true; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn(L.T("Das lässt sich nicht speichern:\n") + e.Message); return false; }
        }

        // ---------- Kopieren und Exportieren ----------

        async Task Copy_()
        {
            string sub, err = Sub(out sub); if (err != null) { Warn(err); return; } var g = Games();
            if (g == "" || !Directory.Exists(g)) { Warn(L.T("Wähle zuerst im Tab GAMES den Ordner mit deinen Spielen.")); return; }
            var to = sub == "" ? g : Path.Combine(g, sub); var was = Path.Combine(g, OldDir);
            if (sub.Equals(BoughtDir, StringComparison.OrdinalIgnoreCase) && Directory.Exists(was) && !Directory.Exists(to) && MessageBox.Show(FindForm(), L.T("Es gibt schon den Ordner ") + was + L.T(".\n\nSoll ich ihn in ") + BoughtDir + L.T(" umbenennen? Dann liegen alle gekauften Spiele zusammen."), FindForm().Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                try { Directory.Move(was, to); if (Changed != null) Changed(); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Warn(L.T("Das Umbenennen geht gerade nicht: ") + e.Message); return; }
            var l = Picked(); string done = null; var there = new List<string>(); var n = 0; var own = Own();
            await Work(async (stop, step) =>
            {
                Directory.CreateDirectory(to);
                foreach (var p in l)
                {
                    stop.ThrowIfCancellationRequested(); step(n * 100 / l.Count);
                    if (await CopyOne(p, to, own, stop)) n++; else there.Add(Path.GetFileName(p.TrimEnd('\\', '/')));
                }
                done = n + (n == 1 ? L.T(" Spiel") : L.T(" Spiele")) + L.T(" nach ") + to + L.T(" kopiert.") + (there.Count > 0 ? L.T("\n\nSchon vorhanden und nicht angerührt:\n") + string.Join("\n", there.Take(12)) + (there.Count > 12 ? "\n..." : "") : "");
            });
            if (n > 0 && Changed != null) Changed(); if (done != null) Info(done);
        }

        /// <summary>false: Gibt es dort schon.</summary>
        async Task<bool> CopyOne(string p, string to, SpieleEigene own, CancellationToken stop)
        {
            var name = Path.GetFileName(p.TrimEnd('\\', '/')); var dest = Path.Combine(to, name); if (Directory.Exists(dest) || File.Exists(dest)) return false;
            if (Path.GetFullPath(to).StartsWith(Path.GetFullPath(p).TrimEnd('\\', '/') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new UserException(L.T("Der Spiele-Ordner liegt in dem Ordner, der kopiert werden soll:\n") + p);
            var tmp = Path.Combine(to, "easyadd.tmp");
            try
            {
                var s = new Spiele { Cancel = stop, Own = own }; var root = Node.Dir(""); await s.Collect(new[] { p }, root, tmp, db, long.MaxValue); var items = s.Items(root); if (items.Count == 0) throw new UserException(name + L.T(" lässt sich nicht lesen."));
                // Spiele ohne WHDLoad brauchen eine igame.data mit dem Namen vom Programm, sonst findet sie später niemand
                var prog = items.Any(i => i.File.IndexOf(".slave", StringComparison.OrdinalIgnoreCase) < 0);
                if (File.Exists(p) && !prog) { File.Copy(p, dest); return true; }
                if (Directory.Exists(p))
                {
                    var half = dest + ".neu"; try { CopyDir(new DirectoryInfo(p), half, stop); if (prog) Data(root.Children.Values.First(c => c.IsDir), half); Directory.Move(half, dest); } finally { if (Directory.Exists(half)) Directory.Delete(half, true); }
                    if (File.Exists(p.TrimEnd('\\', '/') + ".info") && !File.Exists(dest + ".info")) File.Copy(p.TrimEnd('\\', '/') + ".info", dest + ".info"); return true;
                }
                foreach (var c in root.Children.Values.Where(c => c.IsDir)) if (Directory.Exists(Path.Combine(to, c.Name))) return false;
                foreach (var c in root.Children.Values) { if (c.IsDir) own.Copy(name, c.Name); Unpack(c, to, stop); } return true;
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        static void CopyDir(DirectoryInfo d, string to, CancellationToken stop)
        {
            Directory.CreateDirectory(to); foreach (var f in d.GetFiles()) { stop.ThrowIfCancellationRequested(); f.CopyTo(Path.Combine(to, f.Name)); } foreach (var x in d.GetDirectories().Where(x => (x.Attributes & FileAttributes.ReparsePoint) == 0)) CopyDir(x, Path.Combine(to, x.Name), stop);
        }
        static void Data(Node n, string dir)
        {
            foreach (var c in n.Children.Values) if (c.IsDir) Data(c, Path.Combine(dir, c.Name)); else if (c.Name == "igame.data" && c.HostPath == null && !File.Exists(Path.Combine(dir, c.Name))) File.WriteAllBytes(Path.Combine(dir, c.Name), c.Data);
        }
        static void Unpack(Node n, string dir, CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested(); if (n.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new UserException(L.T("Den Namen kann Windows nicht speichern: ") + n.Name + L.T("\nExportiere das Spiel als LHA, dort geht er."));
            var p = Path.Combine(dir, n.Name); if (!n.IsDir) { File.WriteAllBytes(p, n.Bytes()); return; } Directory.CreateDirectory(p); foreach (var c in n.Children.Values) Unpack(c, p, stop);
        }

        async Task Export()
        {
            string sub, err = Sub(out sub); if (err != null) { Warn(err); return; } string file; var l = Picked();
            using (var d = new SaveFileDialog { Title = L.T("Paket für EasyAddGames"), Filter = L.T("LHA-Archiv (*.lha)|*.lha"), DefaultExt = "lha", FileName = "NeueSpiele_" + DateTime.Now.ToString("yyyy-MM-dd") + ".lha", InitialDirectory = Directory.Exists(lastLha) ? lastLha : "" }) { if (d.ShowDialog(FindForm()) != DialogResult.OK) return; file = d.FileName; lastLha = Path.GetDirectoryName(file); }
            var n = 0; var ok = await Work(async (stop, step) => n = await Pack(l, sub, file, db, Own(), stop, step));
            if (ok && MessageBox.Show(FindForm(), L.T("Das Paket ist fertig: ") + n + (n == 1 ? L.T(" Spiel") : L.T(" Spiele")) + ", " + Package.SizeText(new FileInfo(file).Length) + ".\n" + file + L.T("\n\nKopiere es dorthin, wo der Amiga es lesen kann, und wähle es dort in EasyAddGames aus.\n\nOrdner öffnen?"), FindForm().Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch (System.ComponentModel.Win32Exception) { }
        }

        public static async Task<int> Pack(List<string> l, string sub, string file, SpieleDb db, SpieleEigene own, CancellationToken stop, Action<int> step)
        {
            var tmp = file + ".tmp";
            try
            {
                var s = new Spiele { Cancel = stop, Own = own }; var root = Node.Dir(""); await s.Collect(l, root.MakeDir(sub.Replace('\\', '/')), tmp, db, 2000000000); step(30);
                var items = s.Items(root).Where(i => i.Dir != "").ToList(); if (items.Count == 0) throw new UserException(L.T("Darin ist kein Spiel, das von der Festplatte startet."));
                if (s.Clipped > 0) throw new UserException(L.T("Ein Pfad ist zu lang für iGame oder enthält ein Semikolon. Nimm einen kürzeren Unterordner."));
                LhaSchreiber.Write(file, root, items, p => step(30 + p * 70 / 100), () => stop.IsCancellationRequested); return items.Select(i => i.Dir).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        async Task<bool> Work(Func<CancellationToken, Action<int>, Task> job)
        {
            var c = running = new CancellationTokenSource(); bar.Value = 0; State_(); Say(L.T("Bitte warten ..."), Dim); string error = null; var ok = false; var last = -1;
            Action<int> step = p => { p = Math.Max(0, Math.Min(100, p)); if (p != last) { last = p; BeginInvoke(new Action(() => bar.Value = p)); } };
            try { await Task.Run(() => job(c.Token, step)); ok = true; }
            catch (OperationCanceledException) { }
            catch (UserException e) { error = e.Message; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { error = e.Message; }
            running = null; if (IsDisposed) return false; State_(); if (error != null) Warn(error); return ok;
        }

        public static void Itch() { try { Process.Start("https://itch.io/my-collections"); } catch (System.ComponentModel.Win32Exception) { } }

        // ---------- Kleinkram ----------

        GroupBox Box(string t, int x, int y, int w, int h) { var g = new GroupBox { Text = t, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }; g.SetBounds(x, y, w, h); Controls.Add(g); return g; }
        void Place(Control p, Control c, int x, int y, int w, int h) { c.Font = Font; c.SetBounds(x, y, w, h); p.Controls.Add(c); }
        void Btn(Control p, Button b, string t, int x, int y, int w, int h) { b.Text = t; b.BackColor = Color.FromArgb(240, 240, 240); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); Place(p, b, x, y, w, h); }
        void Lab(Control p, string t, int x, int y) { p.Controls.Add(new Label { Text = t, Font = Font, AutoSize = true, Location = new Point(x, y) }); }
        void Note(Control p, string t, int x, int y, int w, int h) { var l = new Label { Text = t, ForeColor = Dim }; Place(p, l, x, y, w, h); }
        void Say(string t, Color c) { lState.Text = t; lState.ForeColor = c; }
        void Warn(string s) { MessageBox.Show(FindForm(), s, FindForm().Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        void Info(string s) { MessageBox.Show(FindForm(), s, FindForm().Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }
        /// <summary>Der Spiele-Ordner im Tab GAMES hat sich geändert.</summary>
        public void Refresh_() { State_(); }
    }
}
