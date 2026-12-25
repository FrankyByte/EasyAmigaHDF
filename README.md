# EasyAmigaHDF by FrankyByte

**v1.5 BETA** · Windows-Programm für original Amigas und den NanoMig auf dem Tang Nano 20K · [Download im Release](https://github.com/FrankyByte/EasyAmigaHDF/releases) · YouTube: FrankyByte · [www.franky-net.de](https://franky-net.de)

*[English version](README_EN.md)*

**Die HDF läuft auf original Amiga-Hardware und auf dem NanoMig (Tang Nano 20K).**

EasyAmigaHDF erstellt eine Amiga-Festplatte als HDF-Datei. Du gibst deine ADFs von AmigaOS 3.2 und 3.2.3 an, hakst die Programme an, die du haben willst, und bekommst eine `dh0.hdf`, von der der Amiga direkt bootet. Die Workbench ist dann fertig installiert, auf Deutsch und mit deutscher Tastatur. Directory Opus, WHDLoad, iGame und die anderen Programme lädt das Tool selbst aus dem Netz und richtet sie mit ein.

![Das Fenster von EasyAmigaHDF](bilder/ethdf_01_fenster.png)

*Links Disketten, Größe und Speicherort, rechts die Programme und deine eigenen Dateien.*

Bis Version 1.4 hieß das Tool EasyTang HDF. Deine Profile von dort gehen weiter.

> BETA: Auf meinem Tang bootet die HDF, iGame startet ein WHDLoad-Spiel, Directory Opus, ToolsDaemon und GoVD laufen. Wenn dir etwas auffällt, schreib es mir in die Kommentare auf meinem Kanal FrankyByte oder hier als Issue. Benutzung auf eigene Gefahr.

**Inhalt:** [Was ist neu](#was-ist-neu-in-15) · [Voraussetzungen](#was-du-brauchst) · [Windows warnt beim Start](#windows-warnt-beim-ersten-start) · [Anleitung](#so-gehts) · [Original Amiga](#auf-einem-original-amiga) · [ClassicWB](#classicwb) · [Programme](#die-programme) · [Eigene Dateien](#eigene-dateien) · [Profile](#profile) · [Download-Adressen](#download-adressen-ändern) · [Probleme](#wenn-etwas-nicht-klappt)

## Was ist neu in 1.5

- Neuer Name: Aus EasyTang HDF wird EasyAmigaHDF, weil die HDF auch auf original Amigas läuft.
- ClassicWB LITE und ClassicWB 68K lassen sich als Workbench auswählen.
- Programme, die ClassicWB schon mitbringt oder nicht verträgt, sind dann gesperrt.
- Die Hilfe erklärt, wie die HDF auf die Karte für einen original Amiga kommt.

<details>
<summary>Neu in 1.4</summary>

- Alle Programme kommen automatisch aus dem Netz, auch Directory Opus, WHDLoad und LHA. Vorher musste man die Archive selbst zusammensuchen.
- Neu dabei: iGame, MUI 3.8, SysInfo, ToolsDaemon, CopyIcon 44 und GoVD.
- Profile: Alle Ordner, Größen und Haken lassen sich unter einem Namen speichern.
- Die Download-Adressen stehen in einer INI-Datei und lassen sich ändern.
- Der Tools-Ordner ist jetzt für eigene Programme da, die nicht in der Liste stehen.
- HDFs bis 512 MB laufen jetzt auch in WinUAE und FS-UAE mit Kickstart 3.1.

</details>

<details>
<summary>Ältere Versionen</summary>

- 1.3: ein Tools-Ordner für alle Zusätze, alle Ordner frei wählbar, mehr Kickstarts werden erkannt
- 1.2: WHDLoad mit Kickstarts, LHA-Entpacker
- 1.1: Directory Opus, Ordner vom PC landet auf Work, Knopf "Neu laden"
- 1.0: AmigaOS 3.2.3 fertig auf Deutsch installiert oder leere HDF

</details>

## Was du brauchst

- einen PC mit Windows 10 oder 11, beim ersten Erstellen mit Internet. Installieren muss man das Tool nicht.
- einen original Amiga mit IDE-Anschluss, dazu eine CF- oder SD-Karte mit passendem Adapter und einen Kartenleser am PC
- oder den Tang Nano 20K mit NanoMig und einer SD-Karte
- die ADF-Dateien von AmigaOS 3.2 und vom Update 3.2.3. AmigaOS ist nicht dabei, du brauchst deine eigenen Disketten.
- ein Kickstart im Amiga oder im Tang: am besten 3.2.3, es gehen auch 3.1 und 3.2. Mit Kickstart 1.3 geht es nicht.
- für WHDLoad deine Kickstart-ROMs als Dateien, vor allem 1.3 vom Amiga 500 und 3.1 vom Amiga 1200

Kickstarts flashst du zum Beispiel mit [EasyTang Flash](https://github.com/FrankyByte/EasyTangFlash) auf den Tang.

## Windows warnt beim ersten Start

Beim ersten Start melden sich Windows Defender und SmartScreen. Das sieht nach einem Virenfund aus, ist aber keiner. So kommst du durch:

| 1 | 2 | 3 |
|:---:|:---:|:---:|
| ![Sicherheitsüberprüfung erforderlich](bilder/warnung_1_pruefung.jpg) | ![Weitere Informationen](bilder/warnung_2_weitere_informationen.jpg) | ![Trotzdem ausführen](bilder/warnung_3_trotzdem_ausfuehren.jpg) |
| Windows prüft die Datei. Ein paar Sekunden warten. | Auf "Weitere Informationen" klicken. | Auf "Trotzdem ausführen" klicken. |

Nicht jeder sieht alle drei Meldungen, das hängt von den Einstellungen in Windows ab.

### Warum kommt die Meldung?

**Die Prüfung (Bild 1)** kommt vom Virenschutz. Defender kennt die Datei noch nicht und fragt deshalb bei Microsoft in der Cloud nach, bevor sie starten darf. Mit "Ihr Administrator" ist nur gemeint, dass diese Prüfung in Windows eingeschaltet ist.

**Das blaue Fenster (Bild 2 und 3)** ist SmartScreen. Es schaut auf zwei Dinge: Ist die EXE von einem bekannten Herausgeber signiert? Und haben schon viele Leute genau diese Datei geladen, ohne dass etwas war? Beides trifft hier nicht zu:

- Die EXE ist nicht signiert. Ein Zertifikat dafür kostet laufend Geld, und das Tool ist ein kostenloses Hobbyprojekt. Deshalb steht dort "Unbekannter Herausgeber".
- Die Datei ist neu und wurde noch selten geladen. Ohne Signatur fängt das bei jeder neuen Version wieder von vorn an, die Warnung kommt also auch bei der nächsten Version.

SmartScreen sagt damit "kenne ich nicht" und nicht "ist gefährlich". Mehr dazu steht bei Microsoft: [SmartScreen](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) und [Cloud-Prüfung](https://support.microsoft.com/en-us/security/what-is-a-cloud-security-scan).

Lade das Tool nur hier aus dem [Release](https://github.com/FrankyByte/EasyAmigaHDF/releases). Dort steht auch die SHA-256-Prüfsumme der ZIP-Datei, damit kannst du sehen, ob dein Download unverändert ist. Wer der EXE nicht traut, lädt sie vorher bei [VirusTotal](https://www.virustotal.com) hoch oder baut sie aus dem [Quellcode](quellcode) selbst. Meldet dein Virenschutz dagegen einen konkreten Virus mit Namen, starte die Datei nicht und schreib mir.

## So geht's

1. Im [Release](https://github.com/FrankyByte/EasyAmigaHDF/releases) die `EasyAmigaHDF_1.5_BETA.zip` herunterladen und in einen eigenen Ordner entpacken. Das Tool legt dort seine beiden INI-Dateien an.
2. `EasyAmigaHDF.exe` starten und die Windows-Meldungen [wie oben](#windows-warnt-beim-ersten-start) bestätigen.
3. Bei "ADF-Disketten" den Ordner mit deinen Disketten wählen. Unterordner werden mit durchsucht. Die Dateinamen sind egal, das Tool erkennt die Disketten am Inhalt. Fehlt eine, steht es rot darunter, und "Liste ..." zeigt alle im Einzelnen.
4. Rechts die Programme anhaken. Für WHDLoad den Ordner mit deinen Kickstarts wählen.
5. Größe wählen. DH0 bekommt die Workbench, der Rest wird DH1 mit dem Namen Work. Mit "alles in einer Partition" gibt es nur DH0.
6. Speicherort wählen und auf "HDF erstellen" klicken. Beim ersten Mal dauert es länger, weil das Tool die Programme lädt.
7. Die HDF auf die Karte bringen: beim NanoMig als Datei [kopieren](#auf-dem-nanomig), beim original Amiga auf die Karte [schreiben](#auf-einem-original-amiga).

![Fertige HDF](bilder/ethdf_02_fertig.png)

*Fertig. Rechts unten steht, was das Tool gemacht hat.*

### Auf dem NanoMig

Die `dh0.hdf` ins Hauptverzeichnis der SD-Karte kopieren. Mit diesem Namen nimmt der NanoMig sie von selbst. Heißt sie anders, wählst du sie im Menü (F12) bei "Harddisk DH0" aus.

Die SD-Karte formatierst du am besten mit exFAT. Bei FAT32 ist bei 4 GB pro Datei Schluss.

### Auf einem original Amiga

Hier kopierst du die HDF nicht als Datei, du schreibst sie Block für Block auf eine CF- oder SD-Karte. Das geht zum Beispiel mit [Win32 Disk Imager](https://sourceforge.net/projects/win32diskimager/):

1. Karte in den Kartenleser stecken und Win32 Disk Imager starten.
2. Bei der Dateiauswahl unten rechts auf `*.*` umstellen, sonst siehst du die HDF nicht. Dann die HDF wählen.
3. Bei "Device" den Laufwerksbuchstaben der Karte wählen und auf "Write" klicken.
4. Fragt Windows danach, ob es die Karte formatieren soll, auf "Abbrechen" klicken. Windows kann das Dateisystem vom Amiga nicht lesen.
5. Karte mit dem Adapter an den IDE-Anschluss vom Amiga stecken und einschalten.

> Achtung: Das Schreiben löscht alles auf der Karte. Prüf vorher genau, ob es das richtige Laufwerk ist.

Die Karte muss mindestens so groß sein wie die HDF. Auf eine Karte mit 4 GB passen oft nur etwa 3,7 GB, nimm die HDF dann etwas kleiner, zum Beispiel 3600 MB.

### Ältere Kickstarts

Mit Kickstart 3.1 oder 3.2 lädt der Amiga beim ersten Einschalten neuere Teile von der Festplatte nach und startet dabei einmal neu. Das ist bei AmigaOS 3.2 normal. Dafür müssen die Disketten `ModulesA500_3.2.3`, `ModulesA600_3.2.3` und `ModulesA1200_3.2.3` mit im ADF-Ordner liegen. Andere Modul-Disketten kennt das Tool nicht. In einem Amiga 3000 oder 4000 sollte also ein Kickstart 3.2.3 stecken.

<details>
<summary>Welche Disketten braucht das Tool?</summary>

Von AmigaOS 3.2: Install3.2, Workbench3.2, DiskDoctor, Locale, Locale-DE, Locale-EN, Extras3.2, Classes3.2, Fonts und Storage3.2.

Vom Update 3.2.3: Update3.2.3, Classes3.2.3, DiskDoctor3.2.3, Extras3.2.3, Locale3.2.3-DE und Locale3.2.3-EN.

Nicht nötig, aber gut: Backdrops3.2, GlowIcons3.2 (für die bunten Symbole) und die drei Modul-Disketten von 3.2.3.

</details>

### Die HDF

- Größe von 64 MB bis etwa 32 GB, mit einer oder zwei Partitionen
- Dateisystem PFS3 (pfs3aio 19.2 im RDB)
- 16 Köpfe und 63 Sektoren, so wie der NanoMig sie aus dem RDB liest
- Übertragungswerte für den IDE-Anschluss im Amiga passend eingestellt (MaxTransfer 0x1FE00)
- Auf Wunsch auch leer, nur eingeteilt und formatiert

## ClassicWB

Bei "Workbench" kannst du auch [ClassicWB](https://classicwb.abime.net) wählen. Das ist eine fertig eingerichtete Workbench von Bloodwych mit Startleiste, eigenen Icons und vielen Programmen. Darunter liegt weiter dein AmigaOS 3.2.3.

![ClassicWB LITE mit dem Menü RUN](bilder/ethdf_08_classicwb.png)

*ClassicWB LITE. iGame steht im Menü "RUN".*

| | ClassicWB LITE | ClassicWB 68K |
|---|---|---|
| Prozessor | 68020 | auch 68000 |
| Farben | 16 | 8 |
| schon dabei | Directory Opus, LhA, SysInfo, ToolsDaemon, MUI | Directory Opus, LhA, SysInfo, ToolsDaemon |
| geht nicht | GoVD | GoVD, iGame |
| wählbar | WHDLoad, CopyIcon, iGame | WHDLoad, CopyIcon, MUI |

Was dabei ist oder nicht geht, zeigt das Tool grau an, dort lässt sich kein Haken setzen. Schaltest du zurück auf "normal", sind deine alten Haken wieder da.

LITE läuft auch auf einem Amiga 1200 ohne Speichererweiterung. 68K braucht auf einem Amiga 600 mit Kickstart 3.1 mindestens 1 MB mehr als die 2 MB Chip-RAM. DH0 muss mindestens 150 MB haben, und beim ersten Mal lädt das Tool etwa 20 MB.

Die Menüs von AmigaOS und die Tastatur bleiben deutsch, die Programme und Menüs von ClassicWB sind englisch. ToolsDaemon bringt das Tool auf Version 2.2, und MagicMenu liegt in `Storage/WBStartup`. Sonst startet unter AmigaOS 3.2 nichts aus den Menüs.

![Eine Schublade in ClassicWB](bilder/ethdf_09_classicwb_schublade.png)

*Die Leiste unten öffnet die Schubladen für Spiele, Demos und Programme.*

## Die Programme

Haken setzen, den Rest macht das Tool. Was ein Programm noch braucht, kommt automatisch mit. Die Archive merkt sich das Tool, beim nächsten Mal geht es ohne Internet.

| Programm | Was es macht | Liegt am Amiga in |
|---|---|---|
| Directory Opus 4 | Dateimanager mit deutschen Texten, braucht einen 68020 | `Tools/DOpus` |
| WHDLoad | startet Spiele von der Festplatte | `C:` und `S:` |
| LHA-Entpacker | entpackt LHA-Archive in der Shell | `C:` |
| iGame 3.0 | zeigt deine WHDLoad-Spiele als Liste und startet sie, braucht einen 68020 | `Programs/iGame` |
| MUI 3.8 | Oberfläche, die viele Programme brauchen. Freie Version, einige Einstellungen lassen sich nicht speichern. | `Programs/MUI` |
| SysInfo 4.4 | zeigt Prozessor, Speicher und Tempo | `Programs/SysInfo` |
| ToolsDaemon 2.2 | eigene Menüs in der Workbench | `WBStartup`, `Prefs/ToolsPrefs` |
| CopyIcon 44 | kopiert in der Shell das Bild eines Icons auf andere Icons | `C:` |
| GoVD | vier virtuelle Workbench-Oberflächen zum Umschalten | `WBStartup`, `Prefs/GoVD-conf` |

Einen 68020 hat der Amiga 1200, im Tang ist es der Amiga-1200-Kern. Auf einem Amiga 500 oder 600 mit 68000 und mit dem Amiga-500-Kern starten Directory Opus und iGame nicht.

![Workbench mit dem Menü Starten](bilder/ethdf_03_workbench.png)

*ToolsDaemon legt die Menüs "Starten" und "Einstellungen" an. Unten sitzt GoVD mit seinen vier Oberflächen.*

![Workbench mit GlowIcons](bilder/ethdf_04_glowicons.png)

*Dasselbe mit GlowIcons und 16 Farben. Sieht schöner aus, ist aber langsamer.*

### iGame und WHDLoad

Viele WHDLoad-Spiele brauchen ein altes Kickstart als Datei. Das Tool erkennt deine ROMs am Inhalt, benennt sie richtig (zum Beispiel `kick34005.A500`) und legt sie mit den passenden RTB-Dateien nach `DEVS:Kickstarts`. Erkannt werden 1.2, 1.3, 2.04, 3.0 und 3.1. Verschlüsselte ROMs von Amiga Forever gehen auch, wenn die Datei `rom.key` dabei liegt. Kickstart 3.2 kann WHDLoad dafür nicht verwenden.

Deine Spiele legst du ausgepackt auf Work, zum Beispiel nach `Work:Spiele`. In iGame ist schon eine Liste angelegt, die auf Work schaut. Beim ersten Mal drückst du in iGame die rechte Amiga-Taste und R, dann liest es die Spiele ein. Im deutschen Menü "Sammlungen" heißt dieser Punkt nur "Spiel".

![iGame](bilder/ethdf_07_igame.png)

*iGame nach dem Einlesen. Das Testspiel ist nur eine leere Datei für das Bild.*

Spiele sind nicht dabei.

### LHA

LhA geht in jeder Shell. Erst eine Schublade anlegen, dann entpacken:

```
makedir Work:Spiele
lha x Work:FrankyByte/spiel.lha Work:Spiele/
```

### Directory Opus

Das Tool nimmt Version 4.17pre21 von dopus.free.fr. Ist die Seite nicht erreichbar, bleibt es bei 4.16 aus dem Aminet. Welche es geworden ist, steht im Textfenster.

![Directory Opus auf der Workbench](bilder/ethdf_05_directory_opus.png)

## Eigene Dateien

**Ordner für Work:** Der Inhalt dieses Ordners landet am Amiga in `Work:FrankyByte`. Die Schublade hat ein eigenes Icon und zeigt auch Dateien ohne Icon an. Bei nur einer Partition liegt sie direkt auf der Workbench-Partition. LHA-Archive kopiert das Tool mit, entpackt sie aber nicht.

**Tools-Ordner:** Hier legst du eigene Programme hinein, die nicht in der Liste stehen, als LHA, LZX oder fertigen Programmordner. Das Tool entpackt sie und legt sie in die Schublade `Programs` auf der Workbench. Unter dem Feld steht, was es gefunden hat. Braucht ein Programm mehr als seine Schublade, zum Beispiel Dateien in `Libs`, startest du am Amiga noch sein Installationsprogramm. Der Ordner kann leer bleiben.

## Profile

Tipp oben bei "Profil" einen Namen ein und klick auf "Speichern". Das Profil merkt sich alle Ordner, die Größen, den Speicherort und die Haken. Zum Laden wählst du es in der Liste aus.

Die Profile stehen in `Profile.ini` neben der EXE. Du kannst die Datei mit dem Editor ändern oder auf einen anderen PC mitnehmen:

```ini
[Spiele 4 GB]
amigaos_installieren=ja
adf_ordner=E:\Amiga\ADF
workbench=classicwb-lite
groesse_mb=4096
workbench_mb=1024
programme=igame,copyicon
```

Bei `workbench` geht `normal`, `glowicons`, `classicwb-lite` oder `classicwb-68k`.

## Download-Adressen ändern

Zieht ein Programm im Netz um, musst du nicht auf eine neue Version vom Tool warten. "Adressen ..." öffnet die Datei `Downloads.ini`. Dort trägst du die neue Adresse ein, speicherst und klickst im Tool auf "Neu laden". Die Adresse muss direkt auf das Archiv zeigen (`.lha`, `.lzx` oder `.zip`), nicht auf eine Webseite. Löschst du die Datei, legt das Tool sie mit den ursprünglichen Adressen neu an.

Bei einem Update nimmst du `Profile.ini` und `Downloads.ini` einfach mit in den neuen Ordner. Liegt die EXE dort, wo Windows das Schreiben verbietet (zum Beispiel unter `C:\Programme`), findest du beide in `%APPDATA%\EasyAmigaHDF`.

## Sprache und Tastatur

![Landes-Voreinsteller auf Deutsch](bilder/ethdf_06_deutsch.png)

*Sprache, Land und Zeitzone sind schon eingestellt.*

Einzelne Meldungen in der Shell bleiben englisch, die stecken so in den Befehlen von AmigaOS.

Die Bilder vom Amiga sind aus einem Emulator.

## Wenn etwas nicht klappt

- "Es fehlen Disketten": Über "Liste ..." nachsehen, welche. Nach dem Dazukopieren auf "Neu laden" klicken.
- Ein Programm "ließ sich nicht laden": In der Meldung stehen die Adresse und der Name des Eintrags in `Downloads.ini`. Entweder die Adresse ändern oder den Haken wegnehmen. Du kannst das Archiv auch von Hand laden und in den Tools-Ordner legen.
- "Dort passt keine Datei mit 4 GB oder mehr": Die SD-Karte ist mit FAT32 formatiert. Auf exFAT umformatieren oder eine kleinere HDF nehmen.
- Der Amiga meldet "Required V47+ ROM modules not found": Im Amiga oder im Tang steckt ein älteres Kickstart, und die Modul-Disketten fehlten beim Erstellen. Disketten dazulegen und die HDF neu erstellen.
- Directory Opus meldet "Need a 68020 or higher CPU": Der Amiga hat einen 68000. Im Tang den Amiga-1200-Kern nehmen.
- WHDLoad findet ein Kickstart nicht: Im Tool prüfen, ob es bei "Kickstarts" unter "Gefunden" steht.
- ClassicWB meldet "Datenträger RAM Disk ist voll": Der Amiga hat zu wenig Speicher. Die normale Workbench nehmen oder Speicher nachrüsten.
- Der original Amiga findet die Platte nicht: Die HDF muss auf die Karte geschrieben werden, als Datei kopiert findet er sie nicht. Auch prüfen, ob die Karte mindestens so groß ist wie die HDF.
- iGame zeigt keine Spiele: Rechte Amiga-Taste und R drücken. Die Spiele müssen ausgepackt auf Work liegen.

Über 8 GB habe ich noch nicht auf echter Hardware getestet. Im Emulator lief auch eine HDF mit 30 GB.

Eine vorhandene HDF kann das Tool nicht ändern, es erstellt immer eine neue. Vorher also sichern, was du auf der alten gespeichert hast.

## Quellcode

Der Quellcode liegt im Ordner [quellcode](quellcode) und steht unter der [MIT-Lizenz](LICENSE). Die Lizenzen der verwendeten Bibliotheken stehen in [LIZENZEN.txt](LIZENZEN.txt). Die Amiga-Programme sind nicht im Download enthalten, das Tool holt sie von ihren eigenen Seiten. Für sie gelten die Bedingungen ihrer Autoren.

## Danke

An Henrik Nørfjand Stengaard für die Hst-Bibliotheken, ohne die es das Tool nicht gäbe. An Michiel Pelt und Toni Wilen für PFS3, an Till Harbaum für den NanoMig, an Bloodwych für ClassicWB und an die Autoren der Amiga-Programme. Die Idee kam vom Amiga Imager für den Mac von Thomas Luebker. Von dort und vom Emu68 Hatcher von rootrootde stammen auch die Prüfsummen, die Reihenfolge der Disketten und ein Teil der Paketliste. Programmiert mit Hilfe außerirdischer Intelligenz.

AmigaOS ist Software von Hyperion Entertainment. Dieses Projekt hat mit Hyperion nichts zu tun.
