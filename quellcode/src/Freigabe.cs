using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace EasyAmigaHdf
{
    /// <summary>Netzlaufwerk vom PC oder NAS (SMB 2 und 3) am Amiga, mit Icon auf der Workbench.</summary>
    public class Freigabe
    {
        public string Host = "", Share = "", User = "", Key = "";
        const string Dev = "SMB0", Ok = "Verbunden. Icon liegt auf der Workbench.";

        public static readonly Package Handler = new Package { Key = "smb2fs", Name = L.T("smb2fs (Netzlaufwerke)"), Files = new[] { "smb2fs.m68k-amigaos.lha" }, DefaultUrl = "https://aminet.net/disk/misc/smb2fs.m68k-amigaos.lha", Ok = n => n.Find("smb2fs/L/smb2-handler.020") != null };
        public static readonly Package Box = new Package { Key = "filesysbox", Name = "filesysbox.library", Files = new[] { "filesysbox.m68k-amigaos.lha" }, DefaultUrl = "https://aminet.net/util/libs/filesysbox.m68k-amigaos.lha", Ok = n => n.Find("filesysbox/Libs/filesysbox.library.020") != null && n.Find("filesysbox/C/FbxDismount") != null };

        /// <summary>Macht aus Eingaben wie \\192.168.1.5\Daten oder smb://nas/Daten Rechner und Freigabe.</summary>
        public static void Split(string text, out string host, out string share)
        {
            var t = Regex.Replace(text.Trim(), "^smb:", "", RegexOptions.IgnoreCase).Replace('\\', '/').Trim('/'); var i = t.IndexOf('/');
            host = i < 0 ? t : t.Substring(0, i); share = i < 0 ? "" : t.Substring(i + 1).Trim('/');
        }

        /// <summary>null, wenn alles passt.</summary>
        public string Check()
        {
            if (Host == "") return L.T("Bitte die IP-Adresse vom PC oder NAS eintragen.");
            if (!Regex.IsMatch(Host, @"^[A-Za-z0-9._-]+(:\d+)?$")) return L.T("Die IP-Adresse vom Netzlaufwerk stimmt nicht.");
            if (Share.Trim('/', '\\') == "") return L.T("Bitte den Namen der Freigabe eintragen.");
            if (Share.Any(c => c < 32 || c > 255 || "\"*:;<>|?@%".IndexOf(c) >= 0)) return L.T("Im Namen der Freigabe ist ein Zeichen, das nicht geht.");
            if (User.Any(c => c < 32 || c > 255 || "\"*;".IndexOf(c) >= 0)) return L.T("Im Nutzernamen ist ein Zeichen, das nicht geht.");
            return User == "" && Key != "" ? L.T("Zum Passwort fehlt der Nutzer.") : null;
        }

        /// <summary>NTLM-Hash (MD4 über das Passwort in UTF-16). Den nimmt smb2-handler anstelle vom Passwort.</summary>
        public static string Ntlm(string key)
        {
            var m = Encoding.Unicode.GetBytes(key); var n = (m.Length + 8) / 64 * 64 + 64; var b = new byte[n]; m.CopyTo(b, 0); b[m.Length] = 0x80; BitConverter.GetBytes((long)m.Length * 8).CopyTo(b, n - 8);
            uint a = 0x67452301, c0 = 0xEFCDAB89, c = 0x98BADCFE, d = 0x10325476; Func<uint, int, uint> rol = (v, s) => v << s | v >> 32 - s;
            int[] o2 = { 0, 4, 8, 12, 1, 5, 9, 13, 2, 6, 10, 14, 3, 7, 11, 15 }, o3 = { 0, 8, 4, 12, 2, 10, 6, 14, 1, 9, 5, 13, 3, 11, 7, 15 }; int[][] rot = { new[] { 3, 7, 11, 19 }, new[] { 3, 5, 9, 13 }, new[] { 3, 9, 11, 15 } };
            for (var p = 0; p < n; p += 64)
            {
                uint A = a, B = c0, C = c, D = d;
                for (var i = 0; i < 48; i++)
                {
                    var r = i / 16; var k = r == 0 ? i : r == 1 ? o2[i - 16] : o3[i - 32];
                    var f = r == 0 ? B & C | ~B & D : r == 1 ? (B & C | B & D | C & D) + 0x5A827999 : (B ^ C ^ D) + 0x6ED9EBA1;
                    var t = rol(unchecked(A + f + BitConverter.ToUInt32(b, p + k * 4)), rot[r][i % 4]); A = D; D = C; C = B; B = t;
                }
                a += A; c0 += B; c += C; d += D;
            }
            return string.Concat(new[] { a, c0, c, d }.SelectMany(BitConverter.GetBytes).Select(x => x.ToString("X2")));
        }

        public string Volume { get { var s = Share.Replace('\\', '/').Trim('/'); return Regex.Replace(s.Substring(s.LastIndexOf('/') + 1), "[:/]", "_"); } }

        /// <summary>Die Zeile für den Handler. Sie steht als Merkmal im Icon: In der Datei selbst lässt Mount keine Anführungszeichen zu, und ohne die gehen keine Leerzeichen. Sie darf auch nicht damit anfangen.</summary>
        internal string Args()
        {
            Func<string, string> q = s => "\"" + s + "\"";
            return "VOLUME=" + q(Volume) + (User == "" ? " NOPASSWORDREQ" : " USER=" + q(User) + (Key == "" ? "" : " PASSWORD=ntlm:" + Ntlm(Key))) + " URL=" + q("smb://" + Host + "/" + Share.Replace('\\', '/').Trim('/'));
        }
        const string MountText = "/* Netzlaufwerk, angelegt von EasyAmigaHDF.\n   Adresse, Nutzer und Passwort stehen in den Merkmalen vom Icon, Zeile STARTUP.\n   Bei PASSWORD= geht auch das Passwort im Klartext. */\nHandler   = L:smb2-handler\nStackSize = 262144\nPriority  = 5\nGlobVec   = -1\nActivate  = 1\n";

        public static void Install(AddonContext c)
        {
            var f = c.Share; var s = c.Sys; var box = c.Open(Box).Find("filesysbox");
            s.MakeDir("L").Put(c.Open(Handler).Find("smb2fs/L/smb2-handler.020"), "smb2-handler");
            s.MakeDir("Libs").Put(box.Find("Libs/filesysbox.library.020"), "filesysbox.library"); s.MakeDir("C").Put(box.Find("C/FbxDismount"));
            s.MakeDir("Libs").Put(c.Open(Addon.Req).Find("reqtools.library"));   // fragt nach dem Passwort, wenn keins eingetragen ist
            var dd = s.MakeDir("Storage/DOSDrivers"); dd.PutText(Dev, MountText);
            var ic = new[] { "Devs/DOSDrivers/PIPE.info", "Storage/DOSDrivers/PIPE.info", "Prefs/Env-Archive/Sys/def_project.info", "Utilities/Clock.info" }.Select(p => s.Find(p)).FirstOrDefault(n => n != null);
            if (ic == null) throw new UserException(L.T("Für das Netzlaufwerk fehlt ein Icon auf der Workbench-Diskette."));
            dd.Put(new Node { Name = Dev + ".info", Data = Picasso.ToolTypes(ic.Data, new List<string> { "STARTUP=" + f.Args() }, "C:Mount") }); AddonContext.FreePosition(dd.Find(Dev + ".info"));
            s.MakeDir("S").PutText("Netzlaufwerk-Start",
                "; Netzlaufwerk verbinden (EasyAmigaHDF)\nFailAt 30\nSet wlanfenster 1\nC:GetNetStatus >NIL: CHECK=INTERFACES,DEFAULTROUTE\nIf WARN\n  Execute S:WLAN-Start\nEndIf\n" +
                "Assign >NIL: \"" + f.Volume + ":\" EXISTS\nIf NOT WARN\n  Echo \"Das Netzlaufwerk ist schon da.\"\n  Wait 4\nElse\n" +
                "Echo \"Verbinde mit " + f.Host + " ...\"\nC:FbxDismount >NIL: " + Dev + ":\nMount >NIL: SYS:Storage/DOSDrivers/" + Dev + "\nWait 5\n" +
                // EndIf setzt den Rückgabewert zurück, deshalb verschachtelt
                "Assign >NIL: \"" + f.Volume + ":\" EXISTS\nIf NOT WARN\n  Echo \"" + Ok + "\"\n  Wait 4\nElse\n  Wait " + (f.User != "" && f.Key == "" ? 40 : 10) + "\n  Assign >NIL: \"" + f.Volume + ":\" EXISTS\n  If NOT WARN\n    Echo \"" + Ok + "\"\n    Wait 4\n  Else\n" +
                "    Echo \"Keine Verbindung. Laeuft der PC? Stimmen\"\n    Echo \"Adresse, Freigabe, Nutzer, Passwort?\"\n    Wait 10\n  EndIf\nEndIf\nEndIf\n");
            s.Find("S").PutText("Netzlaufwerk-Stop", "; Netzlaufwerk trennen (EasyAmigaHDF)\nFailAt 30\nC:FbxDismount >NIL: " + Dev + ":\nIf WARN\n  Echo \"Geht nicht. Erst alle Fenster und Dateien\"\n  Echo \"davon schliessen.\"\n  Wait 8\nElse\n  Echo \"Getrennt.\"\n  Wait 4\nEndIf\n");
            c.Script("WLAN", "Netzlaufwerk", "Execute S:Netzlaufwerk-Start", "Netz.info", false); c.Script("WLAN", "Netzlaufwerk trennen", "Execute S:Netzlaufwerk-Stop", "NetzAus.info", false);
        }
    }
}
