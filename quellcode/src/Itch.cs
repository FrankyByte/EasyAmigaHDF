using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>
    /// Die Schnittstelle von itch.io, beschrieben unter itch.io/docs/api. Anmelden geht über den Browser (OAuth mit PKCE), das Passwort sieht das Tool nie.
    /// Der Schlüssel geht nur an api.itch.io, nie an die Server, auf denen die Dateien liegen.
    /// </summary>
    public static class Itch
    {
        internal static string Site = "https://itch.io", Api = "https://api.itch.io"; internal static Action<string> Open = u => Process.Start(u);   // zum Testen austauschbar
        const string Client = "1cc10d83d014caab04e39ba98e310589";   // die Client ID ist öffentlich, ein Geheimnis gibt es bei PKCE nicht
        const string Scope = "profile:me profile:collections profile:owned collection:view game:view:uploads";

        public class Game { public long Id, Key, Cents; public string Title = "", Url = "", By = "", Added = ""; public bool Bought; public bool Can { get { return Key > 0 || Cents == 0; } } }
        public class Coll { public long Id; public string Title, Url; public int Count; public override string ToString() { return Title + (Count >= 0 ? " (" + Count + ")" : ""); } }
        public class Upload
        {
            public Game Game; public long Id, Size; public string File = "", Name = "", Sig = "", Md5 = "", Hint = ""; public bool Away; public int Rank;   // 0 WHDLoad oder LHA, 1 anderes Archiv, 2 eher nicht
        }

        // ---------- Anmelden ----------

        static string Url64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
        static string Random() { var b = new byte[32]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return Url64(b); }
        static string Form(params string[] kv) { return string.Join("&", Enumerable.Range(0, kv.Length / 2).Select(i => kv[i * 2] + "=" + Uri.EscapeDataString(kv[i * 2 + 1]))); }

        /// <summary>Öffnet den Browser und wartet auf 127.0.0.1, bis itch.io mit dem Code zurückkommt. Gibt den Schlüssel zurück.</summary>
        public static async Task<string> Login(CancellationToken stop)
        {
            string secret = Random(), state = Random(), challenge; using (var h = SHA256.Create()) challenge = Url64(h.ComputeHash(Encoding.ASCII.GetBytes(secret)));
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var back = "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/itch";
            var got = new TaskCompletionSource<string>();
            using (stop.Register(() => got.TrySetCanceled()))
                try
                {
                    var _ = Task.Run(async () => { try { for (;;) { var c = await l.AcceptTcpClientAsync(); var x = Task.Run(() => Answer(c, state, got)); } } catch (SocketException) { } catch (ObjectDisposedException) { } catch (InvalidOperationException) { } });
                    Open(Site + "/user/oauth?" + Form("client_id", Client, "scope", Scope, "redirect_uri", back, "response_type", "code", "code_challenge", challenge, "code_challenge_method", "S256", "state", state));
                    var code = await got.Task;
                    var j = await Task.Run(() => Send("/oauth/token", null, Form("grant_type", "authorization_code", "code", code, "code_verifier", secret, "redirect_uri", back, "client_id", Client), stop));
                    var t = S(j, "access_token"); if (t == "") throw new UserException(L.T("itch.io hat keinen Zugang geschickt. Versuch es noch einmal.")); return t;
                }
                finally { l.Stop(); }
        }

        static void Answer(TcpClient c, string state, TaskCompletionSource<string> got)
        {
            try
            {
                using (c) using (var s = c.GetStream())
                {
                    s.ReadTimeout = s.WriteTimeout = 10000; var b = new byte[8192]; var n = 0; string t = "";
                    while (n < b.Length && t.IndexOf("\r\n\r\n", StringComparison.Ordinal) < 0) { var k = s.Read(b, n, b.Length - n); if (k <= 0) break; n += k; t = Encoding.ASCII.GetString(b, 0, n); }
                    var m = Regex.Match(t, @"^GET /itch\?(\S*) HTTP"); var q = new Dictionary<string, string>();
                    foreach (var p in m.Groups[1].Value.Split('&')) { var i = p.IndexOf('='); if (i > 0) q[p.Substring(0, i)] = Uri.UnescapeDataString(p.Substring(i + 1).Replace('+', ' ')); }
                    string code, was, err; q.TryGetValue("code", out code); q.TryGetValue("state", out was); q.TryGetValue("error", out err); var mine = m.Success && was == state; var ok = mine && !string.IsNullOrEmpty(code);
                    var text = ok ? L.T("Angemeldet. Du kannst dieses Fenster schließen und zurück zu EasyAmigaHDF gehen.") : L.T("Die Anmeldung hat nicht geklappt. Geh zurück zu EasyAmigaHDF und versuch es noch einmal.");
                    var page = Encoding.UTF8.GetBytes("<!DOCTYPE html><meta charset=utf-8><title>EasyAmigaHDF</title><body style=\"background:#0a56ad;color:#fff;font:22px sans-serif;padding:60px\"><h1>EasyAmigaHDF</h1><p>" + text);
                    var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + (ok ? "200 OK" : "400 Bad Request") + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + page.Length + "\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n");
                    s.Write(head, 0, head.Length); s.Write(page, 0, page.Length); s.Flush();
                    if (ok) got.TrySetResult(code); else if (mine && err != null) got.TrySetException(new UserException(err == "access_denied" ? L.T("Du hast den Zugriff bei itch.io abgelehnt.") : L.T("itch.io meldet: ") + err));
                }
            }
            catch (IOException) { } catch (SocketException) { } catch (ObjectDisposedException) { }
        }

        /// <summary>Gibt den Schlüssel zurück, danach ist er bei itch.io ungültig.</summary>
        public static void Logout(string key) { try { Send("/oauth/revoke", null, Form("token", key, "client_id", Client), CancellationToken.None); } catch (UserException) { } }

        // ---------- Abfragen ----------

        static HttpWebRequest Request(string url, string key) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "EasyAmigaHDF"; q.Timeout = q.ReadWriteTimeout = 30000; if (key != null) q.Headers["Authorization"] = "Bearer " + key; return q; }

        public class NoAccess : UserException { public NoAccess(string s) : base(s) { } }

        static object Send(string path, string key, string post, CancellationToken stop)
        {
            for (var go = 1; ; go++)
            {
                stop.ThrowIfCancellationRequested(); var q = Request(Api + path, key); q.AllowAutoRedirect = false;
                using (stop.Register(q.Abort))
                    try
                    {
                        if (post != null) { q.Method = "POST"; q.ContentType = "application/x-www-form-urlencoded"; var b = Encoding.ASCII.GetBytes(post); using (var o = q.GetRequestStream()) o.Write(b, 0, b.Length); }
                        using (var a = q.GetResponse()) using (var r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(r.ReadToEnd());
                    }
                    catch (WebException e)
                    {
                        stop.ThrowIfCancellationRequested(); var w = e.Response as HttpWebResponse; var code = w == null ? 0 : (int)w.StatusCode; var wait = w == null ? null : w.Headers["Retry-After"]; if (w != null) w.Close();
                        if (code == 401) throw new NoAccess(L.T("Die Anmeldung bei itch.io gilt nicht mehr. Melde dich neu an."));
                        if (code / 100 == 4 && code != 429) throw new UserException(L.T("itch.io lehnt die Anfrage ab (") + code + ").");
                        if (go == 4) throw new UserException(L.T("itch.io ist gerade nicht erreichbar: ") + e.Message);
                        int s; if (stop.WaitHandle.WaitOne(1000 * (int.TryParse(wait, out s) ? Math.Min(60, Math.Max(1, s)) : go * 2))) stop.ThrowIfCancellationRequested();
                    }
                    catch (ArgumentException) { throw new UserException(L.T("Die Antwort von itch.io lässt sich nicht lesen.")); }
            }
        }

        static object Get(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v : null; }
        static string S(object o, string k) { var v = Get(o, k); return v == null || v is Dictionary<string, object> || v is object[] ? "" : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); }
        static long N(object o, string k) { var v = Get(o, k); try { return v is int || v is long || v is decimal || v is double ? Convert.ToInt64(v) : 0; } catch (OverflowException) { return 0; } }
        static object[] A(object o, string k) { return Get(o, k) as object[] ?? new object[0]; }   // leere Listen schickt itch.io manchmal als {}

        public static string User(string key, CancellationToken stop) { var u = Get(Send("/profile", key, null, stop), "user"); var n = S(u, "display_name"); return n != "" ? n : S(u, "username"); }

        public static List<Coll> Collections(string key, CancellationToken stop)
        {
            return A(Send("/profile/collections", key, null, stop), "collections").Select(c => new Coll { Id = N(c, "id"), Title = S(c, "title"), Url = S(c, "url"), Count = (int)N(c, "games_count") }).Where(c => c.Id > 0).OrderBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static IEnumerable<object> Pages(string path, string list, string key, CancellationToken stop)
        {
            var seen = new HashSet<string>();
            for (var page = 1; page <= 200; page++)
            {
                var l = A(Send(path + "?page=" + page + "&per_page=500", key, null, stop), list).Where(x => seen.Add(S(x, "id") + "/" + S(x, "game_id"))).ToList(); if (l.Count == 0) yield break; foreach (var x in l) yield return x;
            }
        }

        static Game ToGame(object g, long id, string added) { return new Game { Id = id > 0 ? id : N(g, "id"), Title = S(g, "title").Trim(), Url = S(g, "url"), Cents = N(g, "min_price"), By = S(Get(g, "user"), "display_name") != "" ? S(Get(g, "user"), "display_name") : S(Get(g, "user"), "username"), Added = added.Length >= 10 ? added.Substring(0, 10) : "" }; }

        /// <summary>Alles, was dem Nutzer gehört: gekauft oder zu sich genommen.</summary>
        public static List<Game> Owned(string key, CancellationToken stop)
        {
            return Pages("/profile/owned-keys", "owned_keys", key, stop).Select(k => { var g = ToGame(Get(k, "game"), N(k, "game_id"), S(k, "created_at")); g.Key = N(k, "id"); g.Bought = N(k, "purchase_id") > 0; return g; }).Where(g => g.Id > 0 && g.Title != "").GroupBy(g => g.Id).Select(g => g.OrderByDescending(x => x.Bought).First()).ToList();
        }

        public static List<Game> Games(string key, Coll c, List<Game> owned, CancellationToken stop)
        {
            var mine = owned.ToDictionary(g => g.Id);
            var l = Pages("/collections/" + c.Id + "/collection-games", "collection_games", key, stop).Select(x => ToGame(Get(x, "game"), N(x, "game_id"), S(x, "created_at"))).Where(g => g.Id > 0 && g.Title != "").GroupBy(g => g.Id).Select(g => g.First()).ToList();
            foreach (var g in l) { Game o; if (mine.TryGetValue(g.Id, out o)) { g.Key = o.Key; g.Bought = o.Bought; } } return l;
        }

        public static List<Upload> Uploads(string key, Game g, CancellationToken stop)
        {
            return A(Send("/games/" + g.Id + "/uploads" + (g.Key > 0 ? "?download_key_id=" + g.Key : ""), key, null, stop), "uploads").Select(u =>
            {
                var r = new Upload { Game = g, Id = N(u, "id"), Size = N(u, "size"), File = S(u, "filename"), Name = S(u, "display_name"), Md5 = S(u, "md5_hash") };
                var s = S(u, "storage"); r.Away = s == "external"; var b = S(u, "build_id"); if (b == "") b = S(Get(u, "build"), "id"); r.Sig = (b != "" ? "b" + b : r.Md5 != "" ? r.Md5 : r.Size.ToString()); if (b != "") r.Md5 = "";
                Judge(r, A(u, "traits").Select(t => Convert.ToString(t)).ToList()); return r;
            }).Where(u => u.Id > 0 && u.File != "").ToList();
        }

        /// <summary>Was ist das für eine Datei? Nur ein Vorschlag für die Haken, entscheiden kann man selbst.</summary>
        internal static void Judge(Upload u, List<string> traits)
        {
            var n = (u.File + " " + u.Name).ToLowerInvariant(); var x = Path.GetExtension(Safe(u.File)).ToLowerInvariant(); Func<string, bool> has = p => Regex.IsMatch(n, @"(?<![a-z0-9])(" + p + @")(?![a-z0-9])");
            var amiga = n.Contains("amiga") || n.Contains("whdload") || has("lha|lzx|aga|ocs|ecs|pistorm|a500|a600|a1200|hd|hdd");
            if (u.Away) { u.Rank = 2; u.Hint = L.T("liegt auf einer anderen Seite, nur im Browser"); }
            else if (x == ".lha" || x == ".lzh" || x == ".lzx") u.Rank = 0;
            else if (Regex.IsMatch(x, @"^\.(pdf|txt|png|jpe?g|gif|mp3|ogg|wav|flac|mp4|doc|docx|epub)$") || has("manual|soundtrack|ost|artwork|anleitung|handbuch")) { u.Rank = 2; u.Hint = L.T("Anleitung, Bild oder Musik"); }
            else if (Regex.IsMatch(x, @"^\.(exe|msi|apk|dmg|deb|appimage)$") || !amiga && (has("windows|win|win32|win64|mac|macos|osx|linux|android") || traits.Any(t => t == "p_windows" || t == "p_osx" || t == "p_linux" || t == "p_android"))) { u.Rank = 2; u.Hint = L.T("für PC, Mac oder Handy"); }
            else if (Regex.IsMatch(x, @"^\.(d64|d71|d81|prg|crt|t64|tap)$") || !amiga && has("c64|d64|prg|crt")) { u.Rank = 2; u.Hint = L.T("für den C64"); }
            else if (Regex.IsMatch(x, @"^\.(iso|cue|bin|chd|img|nrg)$") || has("cd32|cdtv|iso")) { u.Rank = 2; u.Hint = L.T("CD-Fassung"); }
            else if (Regex.IsMatch(x, @"^\.(adf|dms|ipf|scp|adz|hdf)$") || has("adf|dms|ipf") && !n.Contains("whdload") && !has("lha|hd|hdd")) { u.Rank = 2; u.Hint = x == ".hdf" ? L.T("ganze Festplatte (HDF)") : L.T("Diskette (ADF), startet nicht von der Festplatte"); }
            else if (n.Contains("whdload") && x == ".zip") u.Rank = 0;
            else { u.Rank = 1; if (x == ".rar" || x == ".7z") u.Hint = L.T("musst du am PC selbst auspacken"); }
        }

        // ---------- Herunterladen ----------

        /// <summary>Ein Name, den Windows annimmt. Er kommt aus dem Netz, also auch ohne Pfade.</summary>
        public static string Safe(string s)
        {
            s = Regex.Replace(Regex.Replace(s ?? "", "[\\x00-\\x1F<>:\"/\\\\|?*]+", " "), @"\s+", " ").Trim().TrimEnd('.', ' '); if (s.Length > 100) { var x = Path.GetExtension(s); if (x.Length > 10) x = ""; s = s.Substring(0, 100 - x.Length).Trim() + x; }
            return s.Trim('.', ' ') == "" || Regex.IsMatch(s, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase) ? "_" + s : s;
        }

        /// <summary>Lädt eine Datei nach to. Ist dort schon eine andere mit dem Namen, bekommt die neue eine Nummer. Gibt den Pfad zurück.</summary>
        public static string Download(string key, Upload u, string dir, CancellationToken stop, Action<long> plus)
        {
            Directory.CreateDirectory(dir); var name = Safe(u.File); var to = Path.Combine(dir, name); for (var i = 2; File.Exists(to); i++) to = Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + " (" + i + ")" + Path.GetExtension(name));
            var tmp = Path.Combine(dir, "~" + u.Id + ".neu"); long had = 0;
            try
            {
                for (var go = 1; ; go++)
                {
                    had = 0;
                    try { Fetch(key, u, tmp, stop, n => { had += n; plus(n); }); break; }
                    catch (Exception e) when (e is WebException || e is IOException)
                    {
                        stop.ThrowIfCancellationRequested(); plus(-had); var w = e as WebException; var r = w == null ? null : w.Response as HttpWebResponse; var code = r == null ? 0 : (int)r.StatusCode; if (r != null) r.Close();
                        if (code == 401) throw new NoAccess(L.T("Die Anmeldung bei itch.io gilt nicht mehr. Melde dich neu an."));
                        if (go == 3 || code / 100 == 4 && code != 429 || e is IOException && !Directory.Exists(dir)) throw new UserException(u.File + L.T(" ließ sich nicht laden: ") + e.Message);
                        if (stop.WaitHandle.WaitOne(2000 * go)) stop.ThrowIfCancellationRequested();
                    }
                }
                File.Move(tmp, to); return to;
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        static void Fetch(string key, Upload u, string file, CancellationToken stop, Action<long> plus)
        {
            var url = Api + "/uploads/" + u.Id + "/download" + (u.Game.Key > 0 ? "?download_key_id=" + u.Game.Key : ""); var api = true;
            for (var hop = 0; hop < 8; hop++)
            {
                var q = Request(url, api ? key : null); q.AllowAutoRedirect = false;   // der Schlüssel darf nicht mit zum Dateiserver
                using (stop.Register(q.Abort)) using (var a = (HttpWebResponse)q.GetResponse())
                {
                    if ((int)a.StatusCode / 100 == 3)
                    {
                        var next = new Uri(new Uri(url), a.Headers["Location"] ?? ""); if (next.Scheme != "https" && new Uri(Api).Scheme == "https") throw new UserException(u.File + L.T(" liegt auf einer unsicheren Adresse, das Tool lädt sie nicht.")); url = next.AbsoluteUri; api = false; continue;
                    }
                    if ((a.ContentType ?? "").StartsWith("text/html")) throw new UserException(u.File + L.T(" gibt es nur im Browser."));
                    long n = 0; using (var md = MD5.Create()) using (var i = a.GetResponseStream()) using (var o = File.Create(file))
                    {
                        var b = new byte[65536]; for (int k; (k = i.Read(b, 0, b.Length)) > 0;) { stop.ThrowIfCancellationRequested(); o.Write(b, 0, k); md.TransformBlock(b, 0, k, null, 0); n += k; plus(k); } md.TransformFinalBlock(b, 0, 0);
                        if (a.ContentLength >= 0 && n != a.ContentLength) throw new IOException(L.T("nur ein Teil kam an"));
                        if (u.Md5.Length == 32 && !u.Md5.Equals(BitConverter.ToString(md.Hash).Replace("-", ""), StringComparison.OrdinalIgnoreCase)) throw new IOException(L.T("die Prüfsumme stimmt nicht"));
                    }
                    return;
                }
            }
            throw new IOException(L.T("zu viele Weiterleitungen"));
        }
    }

    /// <summary>Was sich das Tool zu itch.io merkt: %APPDATA%\EasyAmigaHDF\itch.ini. Der Schlüssel ist mit dem Windows-Konto verschlüsselt und kommt nicht in die Sicherung.</summary>
    public class ItchStore
    {
        static string FilePath { get { return Path.Combine(Ini.UserDir, "itch.ini"); } }
        readonly Ini ini; public string Key = "";
        public ItchStore() { try { ini = Ini.Read(FilePath); } catch (IOException) { ini = new Ini(); } catch (UnauthorizedAccessException) { ini = new Ini(); } Key = Netz.Show(this["itch", "schluessel"]); }
        public string this[string s, string k]
        {
            get { var l = ini[s]; return l == null ? "" : l.Where(x => x.Key.Equals(k, StringComparison.OrdinalIgnoreCase)).Select(x => x.Value).LastOrDefault() ?? ""; }
            set { var l = ini[s]; if (l == null) ini.Set(s, l = new List<KeyValuePair<string, string>>()); var i = l.FindIndex(x => x.Key.Equals(k, StringComparison.OrdinalIgnoreCase)); var n = new KeyValuePair<string, string>(k, (value ?? "").Replace("\r", " ").Replace("\n", " ")); if (i < 0) l.Add(n); else l[i] = n; }
        }
        public void Save() { this["itch", "schluessel"] = Netz.Hide(Key); Directory.CreateDirectory(Ini.UserDir); ini.Write(FilePath, L.T("EasyAmigaHDF by FrankyByte: itch.io. Der Zugang ist verschlüsselt und gilt nur für dieses Windows-Konto.")); }

        /// <summary>Spiele, die seit höchstens 14 Tagen neu in der Liste stehen. Beim ersten Mal ist nichts neu.</summary>
        public HashSet<long> News(string list, IEnumerable<long> ids)
        {
            var s = "liste " + list; var first = ini[s] == null; var today = DateTime.Now.ToString("yyyy-MM-dd"); var r = new HashSet<long>(); var was = (ini[s] ?? new List<KeyValuePair<string, string>>()).GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.Last().Value);
            foreach (var i in ids) { string d; var k = i.ToString(); if (!was.TryGetValue(k, out d)) was[k] = d = first ? "-" : today; DateTime t; if (DateTime.TryParseExact(d, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out t) && (DateTime.Now - t).TotalDays < 15) r.Add(i); }
            ini.Set(s, was.ToList()); return r;
        }

        public bool Has(long game) { return ini["spiel " + game] != null; }
        /// <summary>Merkt sich die geladene Datei und alles, was es sonst noch gab.</summary>
        public void Got(Itch.Upload u, string file, IEnumerable<Itch.Upload> all) { var s = "spiel " + u.Game.Id; this[s, "titel"] = u.Game.Title; this[s, "geladen"] = DateTime.Now.ToString("yyyy-MM-dd"); this[s, "alle"] = string.Join(",", all.Select(x => x.Id)); this[s, "d" + u.Id] = u.Sig + "|" + file; }
        public string Day(long game) { return this["spiel " + game, "geladen"]; }
        /// <summary>Ist die Datei genau so schon auf dem PC?</summary>
        public string Here(Itch.Upload u) { var v = this["spiel " + u.Game.Id, "d" + u.Id]; var i = v.IndexOf('|'); return i > 0 && v.Substring(0, i) == u.Sig && File.Exists(v.Substring(i + 1)) ? v.Substring(i + 1) : null; }
        public bool Newer(long game, List<Itch.Upload> now)
        {
            var s = "spiel " + game; var known = new HashSet<string>(this[s, "alle"].Split(',')); if (now.Any(u => u.Rank < 2 && !known.Contains(u.Id.ToString()))) return true;
            return now.Any(u => { var v = this[s, "d" + u.Id]; var i = v.IndexOf('|'); return i > 0 && v.Substring(0, i) != u.Sig; });
        }
    }

    /// <summary>Fragt, welche Dateien von den angehakten Spielen geladen werden.</summary>
    public class ItchFiles : Form
    {
        readonly CheckList lv = new CheckList(); readonly Label sum = new Label(); readonly Button ok = new Button(); readonly ItchStore store;
        public List<Itch.Upload> Picked { get { return lv.CheckedItems.Cast<ListViewItem>().Select(i => (Itch.Upload)i.Tag).ToList(); } }

        public ItchFiles(Font font, List<Itch.Upload> all, ItchStore st)
        {
            store = st; Font = font; Text = L.T("Welche Dateien?"); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; ClientSize = new Size(900, 520); BackColor = Look.Grey;
            Controls.Add(new Label { Text = L.T("Vorgeschlagen sind die Fassungen für die Festplatte. Was sonst noch dabei ist, kannst du anhaken."), Location = new Point(14, 14), Size = new Size(870, 20) });
            lv.View = View.Details; lv.CheckBoxes = true; lv.FullRowSelect = true; lv.ShowItemToolTips = true; lv.SetBounds(14, 40, 872, 420); Controls.Add(lv);
            lv.Columns.Add(L.T("Spiel"), 200); lv.Columns.Add(L.T("Datei"), 270); lv.Columns.Add(L.T("Größe"), 80, HorizontalAlignment.Right); lv.Columns.Add(L.T("Hinweis"), 295);
            foreach (var g in all.GroupBy(u => u.Game.Id))
            {
                var best = g.Min(u => u.Rank);
                foreach (var u in g.OrderBy(u => u.Rank)) { var here = store.Here(u) != null; lv.Items.Add(new ListViewItem(new[] { u.Game.Title, u.File + (u.Name != "" && u.Name != u.File ? "  (" + u.Name + ")" : ""), u.Size > 0 ? Package.SizeText(u.Size) : "", here ? L.T("schon geladen") : u.Hint }) { Tag = u, Checked = !here && u.Rank < 2 && u.Rank == best, ForeColor = u.Rank == 2 || here ? Color.Gray : lv.ForeColor }); }
            }
            lv.ItemCheck += (s, e) => { if (((Itch.Upload)lv.Items[e.Index].Tag).Away) e.NewValue = CheckState.Unchecked; }; lv.ItemChecked += (s, e) => { if (IsHandleCreated) BeginInvoke(new Action(Sum)); }; Shown += (s, e) => Sum(); lv.Open += i => i.Checked = !i.Checked;
            sum.SetBounds(14, 478, 560, 22); Controls.Add(sum);
            ok.Text = L.T("Herunterladen"); ok.SetBounds(620, 472, 130, 32); ok.DialogResult = DialogResult.OK; var no = new Button { Text = L.T("Abbrechen"), DialogResult = DialogResult.Cancel }; no.SetBounds(756, 472, 130, 32); Controls.Add(ok); Controls.Add(no); AcceptButton = ok; CancelButton = no;
            foreach (var b in new[] { ok, no }) b.BackColor = Look.Button; Sum(); Look.Apply(this);
        }
        void Sum() { var l = Picked; ok.Enabled = l.Count > 0; sum.Text = l.Count == 0 ? L.T("Nichts angehakt.") : l.Count + (l.Count == 1 ? L.T(" Datei, ") : L.T(" Dateien, ")) + Package.SizeText(l.Sum(u => u.Size)); }
    }

    /// <summary>Tab itch.io (Idee von Franky): anmelden, eigene Sammlung ansehen, Spiele in einen Ordner laden und an den Tab ADD NEW Games geben.</summary>
    public class ItchPage : TabPage
    {
        class Row { public Itch.Game G; public bool New, Newer; }
        readonly CheckList lv = new CheckList(); readonly Label lState = new Label(), lUser = new Label(); readonly ComboBox cColl = new ComboBox(); readonly TextBox tDir = new TextBox(); readonly ProgressBar bar = new LookBar();
        readonly CheckBox cCan = new CheckBox(), cNew = new CheckBox(), cNext = new CheckBox(), cStart = new CheckBox();
        readonly Button bLogin = new Button(), bLoad = new Button(), bAll = new Button(), bNone = new Button(), bDir = new Button(), bGet = new Button(), bBack = new Button(), bShow = new Button();
        readonly ItchStore store = new ItchStore(); readonly HashSet<long> on = new HashSet<long>(); List<Row> rows = new List<Row>(); List<Itch.Game> owned = new List<Itch.Game>();
        CancellationTokenSource running; bool filling, down, loaded; int sort = 5; string user = "";

        public event Action Back; public event Action<List<string>> Loaded;   // fertige Archive für ADD NEW Games
        public bool Busy { get { return running != null; } }
        public void Stop() { if (running != null) running.Cancel(); }
        const string TabName = "itch.io";

        public ItchPage(Font font, ToolTip tip) : base(TabName)
        {
            Font = font; BackColor = Look.Grey;
            var g1 = Box(L.T("1  Bei itch.io anmelden"), 8, 6, 1112, 84);
            Btn(g1, bLogin, "", 14, 24, 130, 27); Place(g1, lUser, 154, 29, 250, 20); lUser.AutoEllipsis = true;
            Lab(g1, L.T("Sammlung:"), 420, 29); cColl.DropDownStyle = ComboBoxStyle.DropDownList; Place(g1, cColl, 500, 26, 300, 23); Btn(g1, bLoad, L.T("Neu laden"), 810, 24, 110, 27); Btn(g1, bShow, L.T("Im Browser zeigen"), 926, 24, 170, 27);
            Note(g1, L.T("Die Anmeldung läuft im Browser auf der Seite von itch.io. Dein Passwort sieht das Tool nicht, und es kann bei itch.io nichts kaufen oder ändern."), 14, 58, 1080, 18);

            var g2 = Box(L.T("2  Spiele auswählen"), 8, 94, 1112, 378);
            Place(g2, lState, 14, 26, 490, 20); lState.AutoEllipsis = true; Check(g2, cCan, L.T("nur was ich laden kann"), 510, 24, 170); Check(g2, cNew, L.T("nur Neues"), 690, 24, 100);
            Btn(g2, bAll, L.T("Alle ankreuzen"), 866, 21, 120, 27); Btn(g2, bNone, L.T("Keins"), 992, 21, 106, 27);
            lv.View = View.Details; lv.CheckBoxes = true; lv.FullRowSelect = true; lv.HideSelection = false; lv.ShowItemToolTips = true; Place(g2, lv, 14, 54, 1084, 312);
            foreach (var c in new[] { new { t = L.T("Titel"), w = 360 }, new { t = L.T("Von"), w = 170 }, new { t = L.T("Preis"), w = 80 }, new { t = L.T("Zugriff"), w = 130 }, new { t = L.T("Stand"), w = 190 }, new { t = L.T("In der Liste seit"), w = 128 } }) lv.Columns.Add(c.t, c.w);
            tip.SetToolTip(cNew, L.T("Spiele, die in den letzten 14 Tagen dazugekommen sind, und geladene Spiele, von denen es eine neue Fassung gibt."));

            var g3 = Box(L.T("3  Herunterladen"), 8, 476, 1112, 120);
            Lab(g3, L.T("In den Ordner:"), 14, 31); Place(g3, tDir, 120, 28, 640, 23); tDir.ReadOnly = true; Btn(g3, bDir, L.T("Ordner ..."), 768, 26, 110, 27); Btn(g3, bGet, L.T("Herunterladen ..."), 888, 23, 210, 32);
            Check(g3, cNext, L.T("Danach im Tab ADD NEW Games zeigen, dort kommen die Spiele auf den Amiga"), 120, 60, 560); Check(g3, cStart, L.T("Beim Start vom Tool nach Neuem sehen"), 700, 60, 390);
            Note(g3, L.T("Jedes Spiel bekommt einen eigenen Ordner. Vorher fragt das Tool, welche Dateien du willst."), 120, 88, 970, 20);

            Btn(this, bBack, L.T("Zurück zur Festplatte"), 8, 604, 200, 40); bBack.Click += (s, e) => { if (running != null) running.Cancel(); else if (Back != null) Back(); };
            Note(this, L.T("Doppelklick: Seite vom Spiel im Browser öffnen. Laden kannst du, was kostenlos ist oder dir gehört.\nGekauft wird nur bei itch.io selbst. Danach hier auf \"Neu laden\" klicken."), 220, 604, 896, 34); Place(this, bar, 220, 640, 900, 10); bar.Visible = false;

            cCan.Checked = store["itch", "nur_ladbar"] == "ja"; cNext.Checked = store["itch", "weiter"] != "nein"; cStart.Checked = store["itch", "beim_start"] != "nein"; var d = store["itch", "ordner"]; tDir.Text = d != "" ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "itch.io Amiga"); user = store["itch", "name"];
            bLogin.Click += async (s, e) => { if (store.Key == "") await Login(); else await Logout(); }; bLoad.Click += async (s, e) => await Load_(false);
            cColl.SelectedIndexChanged += async (s, e) => { if (filling || cColl.SelectedItem == null) return; store["itch", "sammlung"] = ((Itch.Coll)cColl.SelectedItem).Id.ToString(); on.Clear(); await Load_(false); };
            bShow.Click += (s, e) => { var c = cColl.SelectedItem as Itch.Coll; Go(c != null && c.Id > 0 && c.Url != "" ? c.Url : c != null ? "https://itch.io/my-purchases" : "https://itch.io/my-collections"); };
            bAll.Click += (s, e) => { foreach (var r in Shown()) if (r.G.Can) on.Add(r.G.Id); Show_(); }; bNone.Click += (s, e) => { on.Clear(); Show_(); };
            cCan.CheckedChanged += (s, e) => { store["itch", "nur_ladbar"] = cCan.Checked ? "ja" : "nein"; Keep(); Show_(); }; cNew.CheckedChanged += (s, e) => Show_();
            cNext.CheckedChanged += (s, e) => { store["itch", "weiter"] = cNext.Checked ? "ja" : "nein"; Keep(); }; cStart.CheckedChanged += (s, e) => { store["itch", "beim_start"] = cStart.Checked ? "ja" : "nein"; Keep(); };
            bDir.Click += (s, e) => { using (var f = new FolderBrowserDialog { Description = L.T("Ordner für die Spiele von itch.io"), SelectedPath = Directory.Exists(tDir.Text) ? tDir.Text : "" }) if (f.ShowDialog(FindForm()) == DialogResult.OK) { tDir.Text = store["itch", "ordner"] = f.SelectedPath; Keep(); } };
            bGet.Click += async (s, e) => await Get_();
            lv.ItemCheck += (s, e) => { if (!filling && !((Row)lv.Items[e.Index].Tag).G.Can) e.NewValue = CheckState.Unchecked; };
            lv.ItemChecked += (s, e) => { if (filling || e.Item.Tag == null) return; var r = (Row)e.Item.Tag; if (e.Item.Checked) on.Add(r.G.Id); else on.Remove(r.G.Id); State_(); };
            lv.Open += i => Go(((Row)i.Tag).G.Url); lv.ColumnClick += (s, e) => { down = sort == e.Column && !down; sort = e.Column; Show_(); };
            down = true; Show_();
        }

        /// <summary>Beim ersten Öffnen vom Tab.</summary>
        public async Task Enter_() { if (store.Key != "" && !loaded && running == null) await Load_(false); }
        /// <summary>Nach dem Start vom Tool, ohne Meldungen. Gibt es Neues, steht es am Reiter.</summary>
        public async Task Start_() { if (store.Key != "" && cStart.Checked && store["itch", "sammlung"] != "" && !loaded && running == null) await Load_(true); }

        async Task Login()
        {
            string key = null, name = ""; var ok = await Work(L.T("Warte auf die Anmeldung im Browser ..."), false, async c => { using (var t = CancellationTokenSource.CreateLinkedTokenSource(c)) { t.CancelAfter(600000); key = await Itch.Login(t.Token); } name = await Task.Run(() => Itch.User(key, c)); });
            var f = FindForm(); if (f != null) f.Activate(); if (key == null) return; store.Key = key; store["itch", "name"] = user = name; Keep(); if (ok) await Load_(false); else State_();
        }

        async Task Logout()
        {
            if (MessageBox.Show(FindForm(), L.T("Bei itch.io abmelden? Deine geladenen Spiele bleiben."), FindForm().Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var k = store.Key; Clear(); await Work(L.T("Melde ab ..."), false, c => Task.Run(() => Itch.Logout(k))); Show_();
        }
        void Clear() { store.Key = ""; store["itch", "name"] = user = ""; Keep(); filling = true; cColl.Items.Clear(); filling = false; rows = new List<Row>(); on.Clear(); loaded = false; Text = TabName; }

        async Task Load_(bool quiet)
        {
            if (running != null || store.Key == "") return; var key = store.Key; long id; if (!long.TryParse(store["itch", "sammlung"], out id)) id = -1; List<Itch.Coll> colls = null; List<Itch.Game> mine = null; Itch.Coll pick = null; var r = new List<Row>();
            var ok = await Work(L.T("Lese deine Sammlung ..."), quiet, c => Task.Run(() =>
            {
                colls = Itch.Collections(key, c); mine = Itch.Owned(key, c); colls.Add(new Itch.Coll { Id = 0, Title = L.T("Alles, was mir gehört"), Url = "", Count = mine.Count });
                pick = colls.FirstOrDefault(x => x.Id == id) ?? colls.FirstOrDefault(x => x.Title.IndexOf("amiga", StringComparison.OrdinalIgnoreCase) >= 0) ?? colls[0];
                var l = pick.Id == 0 ? mine : Itch.Games(key, pick, mine, c); r = l.Select(g => new Row { G = g }).ToList();
                // geladene Spiele: gibt es etwas Neueres?
                foreach (var q in r.Where(q => q.G.Can && store.Has(q.G.Id))) try { q.Newer = store.Newer(q.G.Id, Itch.Uploads(key, q.G, c)); } catch (UserException e) when (!(e is Itch.NoAccess)) { }
            }));
            if (!ok) return; loaded = true; owned = mine; var n = store.News(pick.Id.ToString(), r.Select(q => q.G.Id)); foreach (var q in r) q.New = n.Contains(q.G.Id); rows = r; on.RemoveWhere(x => r.All(q => q.G.Id != x)); store["itch", "sammlung"] = pick.Id.ToString(); Keep();
            filling = true; cColl.Items.Clear(); cColl.Items.AddRange(colls.ToArray()); cColl.SelectedItem = pick; filling = false;
            var fresh = r.Count(q => q.Newer || q.New && !store.Has(q.G.Id)); Text = TabName + (fresh > 0 ? " (" + fresh + L.T(" neu)") : ""); Show_();
        }

        static string Price(Itch.Game g) { return g.Cents == 0 ? "" : (g.Cents / 100.0).ToString("0.00") + " $"; }
        string Stand(Row r) { return r.Newer ? L.T("neue Fassung da") : store.Has(r.G.Id) ? L.T("geladen am ") + NewPage.Day(store.Day(r.G.Id)) : r.New ? L.T("neu in der Sammlung") : ""; }
        IEnumerable<Row> Shown() { return rows.Where(r => (!cCan.Checked || r.G.Can) && (!cNew.Checked || r.Newer || r.New)); }

        void Show_()
        {
            Func<Row, string[]> cells = r => new[] { r.G.Title, r.G.By, Price(r.G), r.G.Key > 0 ? r.G.Bought ? L.T("gekauft") : L.T("gehört dir") : r.G.Cents == 0 ? L.T("kostenlos") : L.T("nicht gekauft"), Stand(r), NewPage.Day(r.G.Added) };
            var l = Shown().Select(r => new { r, c = cells(r) }); l = sort == 2 ? l.OrderBy(q => q.r.G.Cents) : sort == 5 ? l.OrderBy(q => q.r.G.Added, StringComparer.Ordinal) : l.OrderBy(q => q.c[sort], StringComparer.CurrentCultureIgnoreCase); var z = l.ToList(); if (down) z.Reverse();
            filling = true; lv.BeginUpdate(); lv.Items.Clear(); lv.Items.AddRange(z.Select(q => new ListViewItem(q.c) { Tag = q.r, Checked = q.r.G.Can && on.Contains(q.r.G.Id), ForeColor = !q.r.G.Can ? Color.Gray : q.r.Newer || q.r.New && !store.Has(q.r.G.Id) ? Look.Wb ? Look.WbBlue : Look.Green : lv.ForeColor, ToolTipText = q.r.G.Can ? "" : L.T("Erst bei itch.io kaufen. Doppelklick öffnet die Seite.") }).ToArray()); lv.EndUpdate(); filling = false; State_();
        }

        void State_()
        {
            var busy = running != null; var inn = store.Key != ""; var n = rows.Count(r => on.Contains(r.G.Id));
            bLogin.Text = inn ? L.T("Abmelden") : L.T("Anmelden ..."); bLogin.Enabled = !busy; lUser.Text = inn ? L.T("Angemeldet als ") + user : L.T("Nicht angemeldet"); cColl.Enabled = bLoad.Enabled = inn && !busy; lv.Enabled = cCan.Enabled = cNew.Enabled = bDir.Enabled = !busy; bAll.Enabled = bNone.Enabled = !busy && rows.Count > 0; bGet.Enabled = !busy && n > 0;
            bBack.Text = busy ? L.T("Abbrechen") : L.T("Zurück zur Festplatte"); bar.Visible = busy; if (busy) return;
            if (!inn) Say(L.T("Melde dich oben an, dann steht hier deine Sammlung."), Look.Dim); else if (!loaded) Say(L.T("Klick auf \"Neu laden\"."), Look.Dim); else if (rows.Count == 0) Say(L.T("Die Sammlung ist leer."), Look.Dim);
            else Say(n + L.T(" von ") + rows.Count + L.T(" angekreuzt, ") + rows.Count(r => r.G.Can) + L.T(" kannst du laden."), Look.Green);
        }

        async Task Get_()
        {
            var key = store.Key; var l = rows.Where(r => on.Contains(r.G.Id)).Select(r => r.G).ToList(); var all = new List<Itch.Upload>(); var none = new List<string>();
            if (!await Work(L.T("Sehe nach, welche Dateien es gibt ..."), false, c => Task.Run(() => { var i = 0; foreach (var g in l) { Step(i++ * 100 / l.Count); try { var u = Itch.Uploads(key, g, c); if (u.Count == 0) none.Add(g.Title); all.AddRange(u); } catch (UserException e) when (!(e is Itch.NoAccess)) { none.Add(g.Title); } } }))) return;
            if (all.Count == 0) { Warn(L.T("Dazu gibt es bei itch.io keine Dateien, die das Tool laden kann:\n") + string.Join("\n", none.Take(12))); return; }
            List<Itch.Upload> pick; using (var f = new ItchFiles(Font, all, store)) { if (f.ShowDialog(FindForm()) != DialogResult.OK) return; pick = f.Picked; }
            var dir = tDir.Text; var files = new List<string>(); var bad = new List<string>(); long sum = Math.Max(1, pick.Sum(u => u.Size)), have = 0;
            await Work("", false, c => Task.Run(() =>
            {
                try { var root = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))); if (root.IsReady && root.AvailableFreeSpace < sum + 50000000) throw new UserException(L.T("Auf dem Laufwerk ist zu wenig Platz. Gebraucht werden ") + Package.SizeText(sum) + "."); } catch (ArgumentException) { }   // Netzwerkpfad
                var i = 0;
                foreach (var u in pick)
                {
                    c.ThrowIfCancellationRequested(); var no = ++i; Tell(no + "/" + pick.Count + "  " + u.File);
                    try { var old = store.Here(u); var p = old ?? Itch.Download(key, u, Path.Combine(dir, Itch.Safe(u.Game.Title)), c, n => { have += n; Step((int)(have * 100 / sum)); }); files.Add(p); store.Got(u, p, all.Where(x => x.Game.Id == u.Game.Id)); Invoke(new Action(Keep)); }
                    catch (UserException e) when (!(e is Itch.NoAccess)) { bad.Add(e.Message); }
                }
            }));
            if (IsDisposed) return; foreach (var u in pick) if (store.Has(u.Game.Id)) { foreach (var r in rows.Where(r => r.G.Id == u.Game.Id)) r.Newer = false; on.Remove(u.Game.Id); } Show_(); if (files.Count == 0) { if (bad.Count > 0) Warn(string.Join("\n\n", bad.Take(8))); return; }
            var packs = files.Where(f => Regex.IsMatch(f, @"\.(lha|lzh|lzx|zip)$", RegexOptions.IgnoreCase)).ToList(); var next = cNext.Checked && packs.Count > 0;
            MessageBox.Show(FindForm(), files.Count + (files.Count == 1 ? L.T(" Datei ist da:\n") : L.T(" Dateien sind da:\n")) + dir + (bad.Count > 0 ? L.T("\n\nNicht geklappt hat:\n") + string.Join("\n", bad.Take(8)) : "") + (none.Count > 0 ? L.T("\n\nOhne Dateien für das Tool:\n") + string.Join("\n", none.Take(8)) : "") + (next ? L.T("\n\nWeiter geht es im Tab ADD NEW Games.") : ""), FindForm().Text, MessageBoxButtons.OK, bad.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            if (next && Loaded != null) Loaded(packs);
        }

        // ---------- Kleinkram ----------

        int last;
        void Step(int p) { p = Math.Max(0, Math.Min(100, p)); if (p == last) return; last = p; BeginInvoke(new Action(() => bar.Value = p)); }
        void Tell(string s) { BeginInvoke(new Action(() => Say(s, Look.Dim))); }

        async Task<bool> Work(string text, bool quiet, Func<CancellationToken, Task> job)
        {
            var c = running = new CancellationTokenSource(); last = 0; bar.Value = 0; State_(); if (text != "") Say(text, Look.Dim); string error = null; var ok = false; var gone = false;
            try { await job(c.Token); ok = true; }
            catch (OperationCanceledException) { }
            catch (Itch.NoAccess e) { error = e.Message; gone = true; }
            catch (UserException e) { error = e.Message; }
            catch (Exception e) when (e is WebException || e is IOException || e is UnauthorizedAccessException || e is SocketException || e is System.ComponentModel.Win32Exception) { error = e.Message; }
            running = null; if (IsDisposed) return false; if (gone) { Clear(); Show_(); } State_(); if (error != null && !quiet) Warn(error); return ok;
        }

        void Keep() { try { store.Save(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        static void Go(string u) { Uri x; if (Uri.TryCreate(u, UriKind.Absolute, out x) && (x.Scheme == "https" || x.Scheme == "http")) try { Process.Start(x.AbsoluteUri); } catch (System.ComponentModel.Win32Exception) { } }
        GroupBox Box(string t, int x, int y, int w, int h) { var g = new GroupBox { Text = t, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }; g.SetBounds(x, y, w, h); Controls.Add(g); return g; }
        void Place(Control p, Control c, int x, int y, int w, int h) { c.Font = Font; c.SetBounds(x, y, w, h); p.Controls.Add(c); }
        void Btn(Control p, Button b, string t, int x, int y, int w, int h) { b.Text = t; b.BackColor = Look.Button; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150); Place(p, b, x, y, w, h); }
        void Check(Control p, CheckBox c, string t, int x, int y, int w) { c.Text = t; Place(p, c, x, y, w, 22); }
        void Lab(Control p, string t, int x, int y) { p.Controls.Add(new Label { Text = t, Font = Font, AutoSize = true, Location = new Point(x, y) }); }
        void Note(Control p, string t, int x, int y, int w, int h) { var l = new Label { Text = t, ForeColor = Look.Dim }; Place(p, l, x, y, w, h); }
        void Say(string t, Color c) { lState.Text = t; lState.ForeColor = c; }
        void Warn(string s) { MessageBox.Show(FindForm(), s, FindForm().Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
