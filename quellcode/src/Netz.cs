using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace EasyAmigaHdf
{
    /// <summary>WLAN vom Raspberry Pi am Amiga: Treiber, Anmeldung am Router und TCP/IP, wahlweise AmiTCP_NG oder Roadshow.</summary>
    public static class Netz
    {
        public static readonly string[] Stacks = { "amitcp_ng", "roadshow", "roadshow_gekauft" }, StackNames = { L.T("AmiTCP_NG (frei)"), L.T("Roadshow Demo (15 Minuten)"), L.T("Roadshow (gekauft)") };
        const string Hatcher = "https://raw.githubusercontent.com/rootrootde/emu68hatcher/e03271821507e97fb0702d830d4acca5794bda25/src/main/python/emu68hatcher/data/local_packages/";

        public static readonly Package Driver = new Package { Key = "Emu68_Tools", Name = L.T("WLAN-Treiber (Emu68-tools 1.1)"), Files = new[] { "Emu68-tools-1.1.zip" }, DefaultUrl = "https://github.com/michalsc/Emu68-tools/releases/download/v1.1/Emu68-tools.zip", Zip = true, Ok = n => n.Find("Emu68-WiFi/Devs/Networks/wifipi.device") != null && n.Find("WaitUntilConnected/WaitUntilConnected") != null };
        // Prism2v2 2.8 mit WirelessManager 1.3. Der neuere (1.5) schafft laut Emu68 Hatcher mit wifipi.device keine WPA-Anmeldung.
        public static readonly Package Manager = new Package { Key = "WirelessManager", Name = "WirelessManager 1.3", Files = new[] { "Prism2v2-2.8.lha" }, DefaultUrl = Hatcher + "Prism2v2.lha", Ok = n => n.Find("prism2v2/C/WirelessManager") != null };
public static readonly Package Sntp = new Package { Key = "SNTP", Name = L.T("sntp (Uhrzeit)"), Files = new[] { "sntp.lha" }, DefaultUrl = "https://aminet.net/comm/net/sntp.lha", Ok = n => n.Find("sntp/sntp") != null };
        // ARexx rechnet aus, ob Sommerzeit ist: letzter Sonntag im März bis letzter Sonntag im Oktober. Das Programm sntp kennt nur den festen Abstand.
        const string Up = "C:GetNetStatus >NIL: CHECK=INTERFACES,DEFAULTROUTE\n";   // meldet WARN, solange kein Netz da ist
        const string IpScript = @"/* Zeigt die eigene Adresse aus T:WLAN.txt (EasyAmigaHDF) */
if ~open(f, 'T:WLAN.txt', 'R') then exit 5
do until eof(f)
  z = readln(f)
  /* Roadshow antwortet auf Deutsch, AmiTCP_NG auf Englisch. In beiden steht hinter der eigenen Adresse der Name der Schnittstelle in Anfuehrungszeichen */
  if pos('=', z) > 0 & pos(""'"", z) > 0 then do
    parse var z '=' ip .
    if verify(ip, '0123456789.') = 0 & ip ~= '' then do
      say 'Verbunden. IP-Adresse:' ip
      exit 0
    end
  end
end
exit 5
";
        const string TimeScript = @"/* Uhrzeit aus dem Internet holen, deutsche Zeit mit Sommerzeit (EasyAmigaHDF) */
OPTIONS FAILAT 100
ADDRESS COMMAND
SAY 'Hole die Uhrzeit aus dem Internet ...'
'C:SetEnv TZONE CET-1'
server = 'de.pool.ntp.org'
'C:sntp >T:SyncTime.txt' server 'QUIET'
IF RC ~= 0 THEN DO
  server = 'ptbtime1.ptb.de'
  'C:sntp >T:SyncTime.txt' server 'QUIET'
END
IF RC ~= 0 THEN DO
  SAY 'Das hat nicht geklappt. Steht die Verbindung zum Internet?'
  'Type T:SyncTime.txt'
  EXIT 5
END
IF Sommer() THEN DO
  'C:SetEnv TZONE CET-1CEST'
  'C:sntp >T:SyncTime.txt' server 'QUIET'
END
'Date'
EXIT 0

/* Die Uhr steht hier noch auf Winterzeit, umgestellt wird beide Male um 2 Uhr */
Sommer: PROCEDURE
  d = DATE('S'); m = SUBSTR(d,5,2) + 0; t = SUBSTR(d,7,2) + 0
  w = POS(LEFT(DATE('W'),3), 'SunMonTueWedThuFriSat') % 3
  IF m > 3 & m < 10 THEN RETURN 1
  IF m < 3 | m > 10 THEN RETURN 0
  /* w: 0 = Sonntag. s: Datum vom letzten Sonntag bis heute */
  s = t - w
  spaet = s > 24 & (w > 0 | TIME('H') >= 2)
  IF m = 3 THEN RETURN spaet
  RETURN ~spaet
";
        public static readonly Package AmiTcp = new Package { Key = "AmiTCP_NG", Name = "AmiTCP_NG 4.1.8", Files = new[] { "AmiTCP_NG-v4.1.8.lha" }, DefaultUrl = "https://github.com/MW0MWZ/AmiTCP_NG/releases/download/v4.1.8/AmiTCP_NG-v4.1.8.lha", Ok = n => n.Find("AmiTCP_NG/data/Libs/bsdsocket.library") != null && n.Find("AmiTCP_NG/data/C/AddNetInterface") != null };
        public static readonly Package Roadshow = new Package { Key = "Roadshow", Name = "Roadshow", Files = new[] { "Roadshow-Demo-1.15.lha" }, DefaultUrl = Hatcher + "Roadshow-Demo-1.15.lha", Ok = n => Root(n) != null };
/// <summary>Der Ordner im Archiv, der die Schublade Workbench mit bsdsocket.library hat.</summary>
        static Node Root(Node n, int depth = 0)
        {
            if (n.Find("Workbench/Libs/bsdsocket.library") != null) return n;
            return depth > 2 ? null : n.Children.Values.Where(d => d.IsDir).Select(d => Root(d, depth + 1)).FirstOrDefault(d => d != null);
        }

        /// <summary>Archive, die bei dieser Auswahl nicht gebraucht werden. Die gekaufte Fassung kommt aus einem Ordner vom PC.</summary>
        public static bool Skip(Package p, int stack) { return p == AmiTcp && stack != 0 || p == Roadshow && stack != 1; }

        /// <summary>Sucht das gekaufte Archiv. Angegeben ist ein Ordner oder gleich die Datei, leer heißt: in den Ordnern vom Tool.</summary>
        public static string FindBought(string path, IEnumerable<string> places)
        {
            try
            {
                if (path != "" && File.Exists(path)) return path;
                foreach (var d in path != "" ? new[] { path } : places)
                    if (Directory.Exists(d))
                    {
                        var f = Directory.GetFiles(d, "*.lha").Where(q => Path.GetFileName(q).IndexOf("roadshow", StringComparison.OrdinalIgnoreCase) >= 0 && Path.GetFileName(q).IndexOf("demo", StringComparison.OrdinalIgnoreCase) < 0).OrderByDescending(q => Path.GetFileName(q), StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                        if (f != null) return f;
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
            return null;
        }

        public static async Task<Node> ReadBought(string file)
        {
            Node n; if (file == null) throw new UserException(L.T("Die gekaufte Roadshow-Datei fehlt. Bitte im Tab Config den Ordner wählen, in dem Roadshow als .lha liegt."));
            try { n = await LhaFile.Read(File.ReadAllBytes(file)); }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException) { throw new UserException(file + L.T("\n\nlässt sich nicht lesen: ") + e.Message); }
            var r = Root(n); if (r == null) throw new UserException(file + L.T("\n\nist kein Roadshow-Archiv, das ich kenne. Es fehlt Workbench/Libs/bsdsocket.library."));
            if (r.Name.IndexOf("demo", StringComparison.OrdinalIgnoreCase) >= 0) throw new UserException(file + L.T("\n\nist die Demo von Roadshow. Wähle bei TCP/IP-Stack die Demo oder nimm die gekaufte Datei."));
            return n;
        }

        /// <summary>null, wenn Name und Passwort passen.</summary>
        public static string Check(string ssid, string key)
        {
            var n = Encoding.UTF8.GetByteCount(ssid);
            if (n == 0) return L.T("Bitte den Namen vom WLAN eintragen.");
            if (n > 32) return L.T("Der WLAN-Name ist zu lang, höchstens 32 Zeichen.");
            if (key == "") return null;
            var k = Encoding.UTF8.GetByteCount(key);
            return k < 8 || k > 63 ? L.T("Ein WLAN-Passwort hat 8 bis 63 Zeichen.") : null;
        }

        /// <summary>Schlüssel nach WPA2: PBKDF2 mit SHA-1, 4096 Runden. Das Passwort selbst steht damit nicht auf der Amiga-Platte.</summary>
        public static string Psk(string ssid, string key)
        {
            var r = new List<byte>(); var salt = Encoding.UTF8.GetBytes(ssid);
            using (var h = new HMACSHA1(Encoding.UTF8.GetBytes(key)))
                for (byte block = 1; block <= 2; block++)
                {
                    var u = h.ComputeHash(salt.Concat(new byte[] { 0, 0, 0, block }).ToArray()); var t = (byte[])u.Clone();
                    for (var i = 1; i < 4096; i++) { u = h.ComputeHash(u); for (var k = 0; k < t.Length; k++) t[k] ^= u[k]; }
                    r.AddRange(t);
                }
            return string.Concat(r.Take(32).Select(b => b.ToString("x2")));
        }

        public static string Prefs(string ssid, string key)
        {
            // Sonderzeichen im Namen als Hexzahl, dann gibt es keinen Streit um Anführungszeichen und Umlaute
            var name = ssid.All(c => c >= 32 && c < 127 && c != '"' && c != '\\') ? "\"" + ssid + "\"" : string.Concat(Encoding.UTF8.GetBytes(ssid).Select(b => b.ToString("x2")));
            return "# WLAN, angelegt von EasyAmigaHDF. Bei einem anderen Netz ssid und psk aendern.\n# Das Passwort darf auch im Klartext stehen, dann in Anfuehrungszeichen: psk=\"passwort\"\nnetwork={\n\tssid=" + name + "\n\t" + (key == "" ? "key_mgmt=NONE" : "psk=" + Psk(ssid, key)) + "\n}\n";
        }

        public static void Install(AddonContext c)
        {
            var sys = c.Sys; var d = c.Open(Driver);
            sys.MakeDir("Devs").Merge(d.Find("Emu68-WiFi/Devs"));
            sys.MakeDir("C").Put(d.Find("WaitUntilConnected/WaitUntilConnected"));
            foreach (var f in new[] { "WirelessManager", "wpa_passphrase" }) if (c.Open(Manager).Find("prism2v2/C/" + f) != null) sys.MakeDir("C").Put(c.Open(Manager).Find("prism2v2/C/" + f));
            sys.MakeDir("Prefs/Env-Archive/Sys").Put(new Node { Name = "Wireless.prefs", Data = Encoding.ASCII.GetBytes(Prefs(c.Ssid, c.WlanKey)) });

            var auto = c.Stack == 0 ? AmiTcpNg(c) : RoadshowIn(c);
            sys.MakeDir("S").PutText("WLAN-Start",
                "; WLAN vom Raspberry Pi verbinden (EasyAmigaHDF)\nFailAt 30\nStack 32768\n" + Up + "If WARN\n  Echo \"Verbinde mit dem WLAN, bis zu 1 Minute ...\"\n" +
                // immer C:Status, sonst nimmt die Shell das Icon "Status" aus derselben Schublade
                // WaitUntilConnected wartet auf das Anmelden selbst. Steht das WLAN schon, kommt das nie, dann bricht es nach einer Minute ab. Also nur nach einem frischen Start warten.
                "  C:Status >NIL: COM=C:WirelessManager\n  If WARN\n    Run >NIL: <NIL: C:WirelessManager DEVICE=\"wifipi.device\" UNIT=0 CONFIG=\"ENVARC:Sys/Wireless.prefs\"\n" +
                "    C:WaitUntilConnected DEVICE=\"DEVS:Networks/wifipi.device\" UNIT=0 DELAY=100\n  Else\n    Wait 5\n  EndIf\nEndIf\n" +
                Up + "If WARN\n  C:AddNetInterface DEVS:NetInterfaces/wifipi TIMEOUT=50\nEndIf\n" +
                Up + "If WARN\n  Echo \"Keine Verbindung. Name, Passwort und\"\n  Echo \"Router pruefen: nur WPA2 mit AES, 2,4 GHz.\"\n" +
                // nur im Fenster, beim Start vom Amiga soll nichts warten. Quit beendet auch das Skript, das dieses hier aufruft, deshalb hier warten
                "  If \"$wlanfenster\" EQ \"1\"\n    Wait 10\n  EndIf\n  Quit 5\nEndIf\n" +
                "C:ShowNetStatus >T:WLAN.txt\nSYS:Rexxc/RX >T:WLAN-IP.txt S:WLAN-IP.rexx\nIf WARN\n  Echo \"Verbunden.\"\nElse\n  Type T:WLAN-IP.txt\nEndIf\n");
            sys.Find("S").PutText("WLAN-IP.rexx", IpScript.Replace("\r", ""));
            sys.Find("S").PutText("WLAN-Stop", "; WLAN trennen (EasyAmigaHDF)\nFailAt 30\nC:NetShutdown >NIL:\nC:Status >NIL: COM=C:WirelessManager\nIf NOT WARN\n  C:Break `C:Status COM=C:WirelessManager` C\nEndIf\nEcho \"Getrennt.\"\n");

            var p = c.Programs().MakeDir("WLAN"); AddonContext.Icon(sys, c.Programs(), "WLAN");
            c.Script("WLAN", "Verbinden", "FailAt 30\nSet wlanfenster 1\nExecute S:WLAN-Start\nWait 5", null, false); c.Script("WLAN", "Trennen", "Execute S:WLAN-Stop\nWait 4", null, false);
            c.Script("WLAN", "Status", "FailAt 30\n" + Up + "If WARN\n  Echo \"Nicht verbunden.\"\nElse\n  C:ShowNetStatus >T:WLAN.txt\n  SYS:Rexxc/RX >T:WLAN-IP.txt S:WLAN-IP.rexx\n  If WARN\n    Echo \"Verbunden.\"\n  Else\n    Type T:WLAN-IP.txt\n  EndIf\nEndIf\nWait 6", null, false);
            sys.MakeDir("C").Put(c.Open(Sntp).Find("sntp/sntp"), "sntp"); sys.Find("S").PutText("SyncTime.rexx", TimeScript.Replace("\r", ""));
            c.Script(sys.MakeDir("Utilities"), "SyncTime", "FailAt 30\nSYS:Rexxc/RX S:SyncTime.rexx\nWait 5", "Uhr.info", false);
            c.Script("WLAN", "Einstellen", "Ed ENVARC:Sys/Wireless.prefs", null, false);
            if (auto) c.Startup("WLAN", "Run >NIL: <NIL: Execute S:WLAN-Start\n");
        }

        /// <summary>Wie der Installer von AmiTCP_NG, damit er später auch ein Update machen kann.</summary>
        static bool AmiTcpNg(AddonContext c)
        {
            var s = c.Sys; var a = c.Open(AmiTcp).Find("AmiTCP_NG"); var n = a.Find("data");
            s.MakeDir("Libs").Merge(n.Find("Libs")); s.MakeDir("C").Merge(n.Find("C")); s.MakeDir("S").Merge(n.Find("S"));
            s.MakeDir("Storage/NetInterfaces").Merge(n.Find("Storage/NetInterfaces")); s.MakeDir("Devs/Internet").Merge(n.Find("Devs/Internet"));
            s.MakeDir("Devs/NetInterfaces").Put(n.Find("Storage/NetInterfaces/wifipi"));
            var p = c.Programs().MakeDir("AmiTCP"); p.MakeDir("db").Merge(n.Find("db")); foreach (var f in new[] { "ReadMe", "COPYING", "COPYRIGHTS" }) if (a.Find(f) != null) p.Put(a.Find(f));
            s.Find("Libs").PutText("AmiTCP_NG.version", "$VER: AmiTCP_NG 4.1.8\n"); s.Find("Storage").PutText("AmiTCP_NG-fullinstall", "AmiTCP_NG full-install marker.\n");
            foreach (var f in n.Find("C").Children.Keys) s.MakeDir("Storage/AmiTCP_NG-installed").PutText(f, "AmiTCP_NG installed this command.\n");
            c.Startup("AmiTCP_NG", "Assign >NIL: AmiTCP: SYS:Programs/AmiTCP\n");
            return true;
        }

        /// <summary>Die Demo zählt ihre 15 Minuten ab dem ersten Zugriff, deshalb verbindet sie sich nicht von selbst.</summary>
        static bool RoadshowIn(AddonContext c)
        {
            var s = c.Sys; var r = Root(c.Open(Roadshow)); var w = r.Find("Workbench"); var full = c.Stack == 2;
            foreach (var f in new[] { "C", "Locale", "Storage", "Devs", "Libs" }) if (w.Find(f) != null) s.MakeDir(f).Merge(w.Find(f), q => q.Name != "020");
            foreach (var f in new[] { "Libs", "Devs/Networks" }) if (w.Find(f + "/020") != null) s.MakeDir(f).Merge(w.Find(f + "/020"));
            s.MakeDir("S").Merge(w.Find("S"), q => !q.Name.Equals("User-Startup", StringComparison.OrdinalIgnoreCase));
            var p = c.Programs().MakeDir("Roadshow"); AddonContext.Icon(s, c.Programs(), "Roadshow"); if (r.Find("Documentation") != null) p.Merge(r.Find("Documentation")); if (r.Find("ReadMe") != null) p.Put(r.Find("ReadMe"));
            s.MakeDir("Devs/NetInterfaces").PutText("wifipi", "# WLAN vom Raspberry Pi (EasyAmigaHDF)\ndevice=wifipi.device\nconfigure=dhcp\nrequiresinitdelay=no\niprequests=128\nwriterequests=128\n");
            return full;
        }

        // ---------- Passwort in den Einstellungen ----------
        /// <summary>Verschlüsselt mit dem Windows-Konto. Auf einem anderen PC lässt es sich nicht lesen, dann ist das Feld leer.</summary>
        public static string Hide(string s)
        {
            if (s == "") return "";
            try { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); } catch (CryptographicException) { return ""; } catch (NotSupportedException) { return ""; }
        }
        public static string Show(string s)
        {
            if (s == "") return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); } catch (CryptographicException) { return ""; } catch (FormatException) { return ""; } catch (NotSupportedException) { return ""; }
        }
    }
}
