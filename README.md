# EasyTang HDF by FrankyByte

**Version 1.3 BETA** · Windows-Programm für den NanoMig auf dem Tang Nano 20K · [Download im Release](https://github.com/FrankyByte/EasyTangHDF/releases) · YouTube: FrankyByte · [www.franky-net.de](https://franky-net.de)

*English summary below.*

EasyTang HDF erstellt eine Amiga-Festplatte als HDF-Datei für den NanoMig. Du gibst deine Disketten-Images von AmigaOS 3.2 und 3.2.3 an, wählst die Größe und bekommst eine `dh0.hdf`, von der der Amiga direkt bootet. Die Workbench ist dann schon installiert, auf Deutsch und mit deutscher Tastatur. Disketten wechseln und Installer durchklicken entfällt.

![Das Fenster von EasyTang HDF](bilder/ethdf_01_fenster.png)

*Links die Workbench, die Größe und der Speicherort, rechts die Zusätze.*

> BETA: Auf meinem Tang bootet die HDF, Directory Opus läuft und ein WHDLoad-Spiel auch. Wenn dir etwas auffällt, schreib es mir in die Kommentare auf meinem Kanal FrankyByte oder hier als Issue. Benutzung auf eigene Gefahr.

## Was das Tool kann

- AmigaOS 3.2 mit Update 3.2.3 installieren, so wie es die Original-Installer machen. Sprache, Land, Zeitzone und Tastatur stehen danach auf Deutsch.
- Oder eine leere HDF anlegen, eingeteilt und formatiert.
- Größe frei wählen, von 64 MB bis etwa 32 GB, mit einer oder zwei Partitionen (Workbench und Work). Das Dateisystem ist PFS3.
- Directory Opus 4, WHDLoad mit deinen Kickstarts und den LHA-Entpacker gleich mit installieren.
- Einen Ordner vom PC auf die Amiga-Festplatte kopieren. Er liegt dort auf Work in der Schublade FrankyByte.
- Auf Wunsch die bunten GlowIcons mit 16 Farben.

## Was du brauchst

- einen PC mit Windows 10 oder 11. Installieren muss man nichts.
- den Tang Nano 20K mit NanoMig und einer SD-Karte
- die ADF-Dateien von AmigaOS 3.2 und vom Update 3.2.3. AmigaOS ist nicht dabei, du brauchst deine eigenen Disketten.
- ein Kickstart im Tang: am besten 3.2.3, es gehen auch 3.1 und 3.2. Mit Kickstart 1.3 geht es nicht.

Kickstarts flashst du zum Beispiel mit [EasyTang Flash](https://github.com/FrankyByte/EasyTangFlash) auf den Tang.

## So geht's

1. Im [Release](https://github.com/FrankyByte/EasyTangHDF/releases) die `EasyTangHDF_1.3_BETA.zip` herunterladen und entpacken.
2. `EasyTangHDF.exe` starten. Windows kann beim ersten Mal warnen, weil die EXE nicht signiert ist. Dann auf "Weitere Informationen" und "Trotzdem ausführen" klicken.
3. Bei "ADF-Disketten" den Ordner mit deinen Disketten wählen. Unterordner werden mit durchsucht, und die Dateinamen sind egal, denn das Tool erkennt die Disketten am Inhalt. Fehlt eine, steht es rot darunter. "Liste ..." zeigt alle im Einzelnen.
4. Wenn du willst, rechts den Tools-Ordner für die Zusätze wählen (siehe unten).
5. Größe wählen. DH0 bekommt die Workbench, der Rest wird DH1 mit dem Namen Work.
6. Speicherort wählen und auf "HDF erstellen" klicken.
7. Die `dh0.hdf` ins Hauptverzeichnis der SD-Karte kopieren. Mit diesem Namen nimmt der NanoMig sie von selbst. Heißt sie anders, wählst du sie im Menü (F12) bei "Harddisk DH0" aus.

![Fertige HDF](bilder/ethdf_02_fertig.png)

*Fertig. Rechts unten steht, was das Tool gemacht hat.*

Die SD-Karte formatierst du am besten mit exFAT. Bei FAT32 ist bei 4 GB pro Datei Schluss.

Mit Kickstart 3.1 oder 3.2 im Tang lädt der Amiga beim ersten Einschalten neuere Teile von der Festplatte nach und startet dabei einmal neu. Das ist bei AmigaOS 3.2 normal. Dafür müssen die Disketten `ModulesA500_3.2.3`, `ModulesA600_3.2.3` und `ModulesA1200_3.2.3` mit im ADF-Ordner liegen.

<details>
<summary>Welche Disketten braucht das Tool?</summary>

Von AmigaOS 3.2: Install3.2, Workbench3.2, DiskDoctor, Locale, Locale-DE, Locale-EN, Extras3.2, Classes3.2, Fonts und Storage3.2.

Vom Update 3.2.3: Update3.2.3, Classes3.2.3, DiskDoctor3.2.3, Extras3.2.3, Locale3.2.3-DE und Locale3.2.3-EN.

Nicht nötig, aber gut: Backdrops3.2, GlowIcons3.2 (für die bunten Symbole) und die drei Modul-Disketten von 3.2.3.

</details>

## Zusätze: der Tools-Ordner

Lege dir einen Ordner an, egal wo, und kopiere diese Dateien hinein. Bitte gepackt lassen.

| Datei | Wofür | Woher |
|---|---|---|
| `DOpus416JRbin.lha` | Directory Opus 4 | [Aminet](https://aminet.net/package/util/dopus/DOpus416JRbin) |
| `DOpus417pre21.lzx` | neuere Programmdateien für Opus, muss nicht sein | [dopus.free.fr](http://dopus.free.fr/betas/DOpus417pre21.lzx) |
| `WHDLoad_usr.lha` | WHDLoad | [whdload.de](http://whdload.de/whdload/WHDLoad_usr.lha) |
| `skick346.lha` | RTB-Dateien, braucht WHDLoad zu den Kickstarts | [Aminet](https://aminet.net/package/util/boot/skick346) |
| `lha_68k.lha` oder `lha_40.lha` | LHA-Entpacker | [Aminet](https://aminet.net/package/util/arc/lha_68k) |
| Ordner `Kickstarts` | deine ROM-Dateien für WHDLoad | eigene ROMs |

Danach im Tool bei "Tools-Ordner" diesen Ordner wählen. Neben jedem Zusatz steht, ob alles da ist. Fehlen WHDLoad, skick346 oder LHA, lädt das Tool sie beim Erstellen selbst aus dem Netz. Directory Opus musst du dazulegen.

### Directory Opus

Er liegt am Amiga in `Tools/DOpus` und hat deutsche Texte. Opus 4.16 und 4.17 brauchen einen 68020. Mit dem Amiga-1200-Kern läuft er, mit dem Amiga-500-Kern (68000) startet er nicht.

![Directory Opus auf der Workbench](bilder/ethdf_05_directory_opus.png)

### WHDLoad und Kickstarts

Viele WHDLoad-Spiele brauchen ein altes Kickstart als Datei. Am wichtigsten sind 1.3 vom Amiga 500 und 3.1 vom Amiga 1200. Das Tool erkennt deine ROMs am Inhalt, benennt sie richtig (zum Beispiel `kick34005.A500`) und legt sie mit den RTB-Dateien nach `DEVS:Kickstarts`. Verschlüsselte ROMs von Amiga Forever gehen auch, wenn die Datei `rom.key` dabei liegt. Kickstart 3.2 kann WHDLoad dafür nicht verwenden.

Spiele sind nicht dabei.

### LHA

LhA liegt in `C:` und geht in jeder Shell. Erst eine Schublade anlegen, dann entpacken:

```
makedir Work:Spiele
lha x Work:FrankyByte/spiel.lha Work:Spiele/
```

## Eigene Dateien mitnehmen

Bei "Ordner für Work" wählst du einen Ordner auf dem PC. Sein Inhalt landet am Amiga in `Work:FrankyByte`. Die Schublade hat ein eigenes Icon und zeigt auch Dateien ohne Icon an. Bei nur einer Partition liegt sie direkt auf der Workbench-Partition. LHA-Archive kopiert das Tool mit, entpackt sie aber nicht.

![Workbench mit der Schublade FrankyByte](bilder/ethdf_03_workbench.png)

*Die normale Workbench mit vier Farben, hier mit Tools und der Schublade FrankyByte.*

![Workbench mit GlowIcons](bilder/ethdf_04_glowicons.png)

*Dasselbe mit GlowIcons und 16 Farben. Sieht schöner aus, ist aber langsamer.*

![Landes-Voreinsteller auf Deutsch](bilder/ethdf_06_deutsch.png)

*Sprache, Land und Zeitzone sind schon eingestellt. Einzelne Meldungen in der Shell bleiben englisch, die stecken so in den Befehlen von AmigaOS.*

Die Bilder vom Amiga sind aus einem Emulator.

## Wenn etwas nicht klappt

- "Es fehlen Disketten": Über "Liste ..." nachsehen, welche. Nach dem Dazukopieren auf "Neu laden" klicken.
- "Dort passt keine Datei mit 4 GB oder mehr": Die SD-Karte ist mit FAT32 formatiert. Auf exFAT umformatieren oder eine kleinere HDF nehmen.
- Der Amiga meldet "Required V47+ ROM modules not found": Im Tang steckt ein älteres Kickstart, und die Modul-Disketten fehlten beim Erstellen. Disketten dazulegen und die HDF neu erstellen.
- Directory Opus meldet "Need a 68020 or higher CPU": Es läuft der Amiga-500-Kern. Den Amiga-1200-Kern nehmen.
- WHDLoad findet ein Kickstart nicht: Im Tool prüfen, ob es bei "Kickstarts" unter "Gefunden" steht.

Über 8 GB habe ich am Tang noch nicht getestet. Im Emulator lief auch eine HDF mit 30 GB.

Eine vorhandene HDF kann das Tool nicht ändern, es erstellt immer eine neue. Vorher also sichern, was du auf der alten gespeichert hast.

## Quellcode

Der Quellcode liegt im Ordner [quellcode](quellcode) und steht unter der [MIT-Lizenz](LICENSE). Die Lizenzen der verwendeten Bibliotheken stehen in [LIZENZEN.txt](LIZENZEN.txt).

## Danke

An Henrik Nørfjand Stengaard für die Hst-Bibliotheken, ohne die es das Tool nicht gäbe. An Michiel Pelt und Toni Wilen für PFS3, an Till Harbaum für den NanoMig. Die Idee kam vom Amiga Imager für den Mac von Thomas Luebker. Von dort und vom Emu68 Hatcher von rootrootde stammen auch die Prüfsummen und die Reihenfolge der Disketten. Programmiert mit Hilfe außerirdischer Intelligenz.

AmigaOS ist Software von Hyperion Entertainment. Dieses Projekt hat mit Hyperion nichts zu tun.

---

## English summary

EasyTang HDF is a Windows tool that creates a bootable Amiga hard disk image (HDF) for the **NanoMig** core on the Tang Nano 20K. Point it to your own AmigaOS 3.2 and 3.2.3 ADF files, choose a size and you get a `dh0.hdf` with **AmigaOS 3.2.3 already installed**. The program and the installed system are in German; you can switch the Workbench to English in Prefs/Locale and pick another keymap from Storage/Keymaps.

- Sizes from 64 MB to about 32 GB, one or two partitions, PFS3. It can also create an empty, formatted image.
- Optional extras from a "tools folder": Directory Opus 4 (needs a 68020), WHDLoad with your Kickstart ROMs and LhA. Leave the archives packed. See the table above for file names and links.
- A folder from your PC can be copied to `Work:FrankyByte`.
- Works with Kickstart 3.1, 3.2 or 3.2.3 in the Tang. For 3.1 and 3.2 add the 3.2.3 module disks (A500, A600, A1200) to the ADF folder.
- Copy `dh0.hdf` to the root of the SD card. Use exFAT, FAT32 cannot hold files of 4 GB or more.

Download the ZIP from [Releases](https://github.com/FrankyByte/EasyTangHDF/releases), unpack it and run `EasyTangHDF.exe`. AmigaOS, Kickstart ROMs and games are not included. Beta, use at your own risk. Source code is in [quellcode](quellcode), MIT license.
