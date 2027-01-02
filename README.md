# EasyAmigaHDF by FrankyByte

Version 27/01/b11 · Windows-Programm für original Amigas, PiStorm und den NanoMig auf dem Tang Nano 20K · [Download im Release](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest) · YouTube: FrankyByte · [www.franky-net.de](https://franky-net.de)

*[English version](README_EN.md)*

EasyAmigaHDF erstellt eine fertige Amiga-Festplatte als HDF-Datei. Du gibst deine ADFs von AmigaOS 3.2 und 3.2.3 an, hakst die Programme an und klickst auf "HDF erstellen". Danach bootet der Amiga direkt davon, auf Deutsch und mit deutscher Tastatur.

Das Tool schreibt die Festplatte auch gleich auf die CF-Karte und macht für einen PiStorm die SD-Karte mit Emu68. Deine WHDLoad-Spiele und Demos kommen mit und stehen beim ersten Start schon in iGame, bei ClassicWB auch in AGLaunch. Hat der Amiga einen PiStorm, richtet das Tool WLAN, ein Netzlaufwerk zum PC und den Browser IBrowse mit ein.

![Das Fenster von EasyAmigaHDF](bilder/ethdf_01_fenster.png)

*Links Disketten, Größe und Speicherort, rechts die Programme und deine eigenen Dateien.*

> Bei mir läuft das auf einem Amiga 600 mit PiStorm600, Pi Zero 2 W und CF-Karte, auf einem Amiga 1200 und auf dem Tang Nano 20K mit NanoMig. Im Amiga 1200 ging es am internen IDE-Anschluss mit einem SD-Adapter und mit einer CF-Karte an der ACA1234. Den Rest habe ich im Emulator getestet. Benutzung auf eigene Gefahr. Fällt dir etwas auf, schreib es mir auf meinem Kanal FrankyByte in die Kommentare oder hier als Issue.

**Inhalt:** [Was ist neu](#was-ist-neu) · [Voraussetzungen](#was-du-brauchst) · [Windows warnt beim Start](#windows-warnt-beim-ersten-start) · [Anleitung](#so-gehts) · [Karte schreiben](#auf-karte-schreiben) · [NanoMig](#auf-dem-nanomig) · [PiStorm](#pistorm-die-sd-karte-mit-emu68) · [WLAN und Netzlaufwerk](#wlan-und-netzlaufwerk) · [Spiele](#spiele) · [Demos](#demos) · [Favoriten](#favoriten) · [itch.io](#spiele-von-itchio-laden) · [Neue Spiele: EasyAddGames](#neue-spiele-nachlegen-mit-easyaddgames) · [CF-Karte](#cf-karte-im-pcmcia-schacht) · [AGLaunch](#aglaunch) · [Programme](#die-programme) · [ClassicWB](#classicwb) · [Sicherung und Profile](#sicherung-und-profile) · [Probleme](#wenn-etwas-nicht-klappt)

## Was ist neu

Neu in 27/01/b11:

- Tab "itch.io": Du meldest dich mit deinem Konto von itch.io an, siehst deine Amiga-Sammlung und lädst kostenlose und gekaufte Spiele direkt herunter. Danach stehen sie im Tab "ADD NEW Games". Neue Spiele in der Sammlung und neue Fassungen zeigt das Tool beim Start an. Mehr dazu bei [Spiele von itch.io laden](#spiele-von-itchio-laden).

![Der Tab itch.io](bilder/ethdf_45_itch.png)

*Die eigene Sammlung im Tool. Die Spiele auf dem Bild sind erfunden.*

Neu in 27/01/b10:

- Spiele und Demos liegen am Amiga in Schubladen 0-9 und A bis Z. Den Haken dafür findest du im Tab "GAMES". Ordner, die mit `_` anfangen, und eigene Sammelordner bleiben daneben stehen.
- EasyAddGames 1.3 sortiert neue Spiele genauso ein und trägt sie bei ClassicWB auch ins Menü "RUN" ein.
- ClassicWB zeigt auf dem Bildschirm deine eigenen Spiele und Demos. Im Menü "RUN" stehen alle unter "Games" und "Demos", deine Favoriten unter "FrankyGames".
- Ansicht für ClassicWB im Tab "Config": "Classic" mit allen Icons oder "Minimal" nur mit den Laufwerken, Games und Demos.
- Deutsche Spiele bekommen in der Liste eine Flagge, mit Filter und eigenem Knopf.
- Aussehen "Workbench 1.3" in Blau und Orange, umschalten kannst du oben rechts.
- Directory Opus in ClassicWB hat die Laufwerke DF0, DH0, DH1, SMB0 und EMU68 gleich oben.
- Die Fenster für WLAN und Netzlaufwerk sind klein und schließen von selbst.
- Die deutsche Tastatur wird beim Start noch einmal eingestellt. Auf meinem Amiga waren mit ClassicWB Y und Z vertauscht. Sagt dir `EasyKeymap` in der Shell etwas anderes als "d", schreib mir.

![EasyAmigaHDF im Aussehen der Workbench 1.3](bilder/ethdf_41_workbench13.png)

*Dasselbe Fenster mit dem Aussehen "Workbench 1.3".*

Neu in 27/01/b5:

- Das Tool gibt es jetzt auch auf Englisch und auf Plattdeutsch. Umschalten kannst du oben rechts neben den Tabs, das Tool startet dabei einmal neu. Das AmigaOS auf der Festplatte und die Amiga-Programme bleiben deutsch.

![EasyAmigaHDF auf Platt](bilder/ethdf_40_platt.png)

*Plattdüütsch ist ein Spaß von der Küste, funktioniert aber genauso.*

Neu in 27/01/b4:

- EasyAddGames: ein eigenes Amiga-Programm, das neue Spiele auf eine fertige Platte kopiert und in iGame und AGLaunch einträgt. [So geht es](#neue-spiele-nachlegen-mit-easyaddgames).
- Tab "ADD NEW Games": neue Spiele am PC auswählen, Titel und Genre ändern, in den Spieleordner kopieren oder als Paket für EasyAddGames speichern. Spiele ohne WHDLoad gehen jetzt auch.
- "Gekauft" im Tab "GAMES": merkt sich mit Datum, welche Spiele du gekauft hast, mit Filter und eigener Spalte.
- CF-Karte im PCMCIA-Schacht von Amiga 600 und 1200, zum Übertragen von Dateien. Der Treiber kommt automatisch mit.
- Unter "Wie groß?" steht, wie viel Platz du ungefähr brauchst. "Passend" stellt die kleinste passende Karte ein.
- Haken "Spiele auf Karte": Nimmst du ihn weg, bleiben Spiele und Demos weg. Die Ordner bleiben eingestellt.
- Der Inhalt vom Tools-Ordner liegt jetzt auf Work in der Schublade `Tools`, vorher in `Programs`. Auf der Workbench-Partition gibt es eine leere Schublade `Franky` für eigene Sachen.
- Die Erklärung zu den Programmen steht direkt unter den Haken.
- Auf einem echten Amiga 1200 getestet, am internen IDE-Anschluss und an einer ACA1234.

<details>
<summary>Neu in 26/12/b3</summary>

- AGLaunch zeigt deine eigenen Spiele. Das Programm ist bei ClassicWB dabei, seine Liste war aber fest eingebaut. Jetzt schreibt das Tool sie passend zu deiner Sammlung. Damit hat auch ClassicWB 68K eine Spieleliste, dort läuft iGame nicht.
- Ordner für Demos. Sie landen in `Work:Demos` und haben in AGLaunch eine eigene Seite. Demos ohne WHDLoad gehen auch.
- Favoriten: am PC mit einem Stern markieren, am Amiga in iGame und AGLaunch wiederfinden.

</details>

<details>
<summary>Neu in 26/12/b2</summary>

Seit dieser Version heißen die Ausgaben nach Jahr und Monat.

- Auswahl für Amiga 500, 600, 1200 und NanoMig, mit Prozessor und Kickstart. Was auf dem Gerät nicht geht, ist gesperrt.
- "Auf Karte schreiben" schreibt die HDF direkt auf die CF- oder SD-Karte und vergleicht sie danach.
- Tab "EMU68 Turbokarte": macht die SD-Karte für den PiStorm, wahlweise mit Framethrower.
- Tab "Config": WLAN, Netzlaufwerk (SMB), Picasso96 und Zugriff auf die SD-Karte im Raspberry Pi.
- Tab "GAMES": Spieleordner auswählen, Titel, Genre und Jahr kommen aus der WHDLoad-Database.
- WHDLoadWrapper stellt Emu68 vor jedem Spiel passend ein und ist mit PiStorm von Anfang an eingeschaltet.
- WHDPrefs, ein eigenes Amiga-Programm: QuitKey und Speicherort der Spielstände direkt am Amiga ändern.
- Neue Programme: IBrowse, NoClick, EmuControl, SyncTime.
- Zu jedem Programm steht im Fenster, wofür es gut ist.
- Sicherung deiner Profile und Spiele-Zuordnungen beim Beenden.
- Abgebrochene Downloads machen dort weiter, wo sie stehen geblieben sind.

</details>

<details>
<summary>Neu in 1.5</summary>

- Neuer Name: Aus EasyTang HDF wurde EasyAmigaHDF. Profile von dort gehen weiter.
- ClassicWB LITE und ClassicWB 68K lassen sich als Workbench auswählen.

</details>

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
- einen original Amiga mit IDE-Anschluss, dazu eine CF- oder SD-Karte mit passendem Adapter und einen Kartenleser am PC. Oder den Tang Nano 20K mit NanoMig und einer SD-Karte.
- die ADF-Dateien von AmigaOS 3.2 und vom Update 3.2.3. AmigaOS ist nicht dabei, du brauchst deine eigenen Disketten.
- ein Kickstart im Amiga oder im Tang: am besten 3.2.3, es gehen auch 3.1 und 3.2. Mit Kickstart 1.3 geht es nicht.
- für WHDLoad deine Kickstart-ROMs als Dateien, vor allem 1.3 vom Amiga 500 und 3.1 vom Amiga 1200
- für den PiStorm eine zweite Karte (microSD) für den Raspberry Pi und dein Kickstart als Datei

Kickstarts flashst du zum Beispiel mit [EasyTang Flash](https://github.com/FrankyByte/EasyTangFlash) auf den Tang.

## Windows warnt beim ersten Start

Beim ersten Start melden sich Windows Defender und SmartScreen. Das sieht nach einem Virenfund aus, ist aber keiner. So kommst du durch:

| 1 | 2 | 3 |
|:---:|:---:|:---:|
| ![Sicherheitsüberprüfung erforderlich](bilder/warnung_1_pruefung.jpg) | ![Weitere Informationen](bilder/warnung_2_weitere_informationen.jpg) | ![Trotzdem ausführen](bilder/warnung_3_trotzdem_ausfuehren.jpg) |
| Windows prüft die Datei. Ein paar Sekunden warten. | Auf "Weitere Informationen" klicken. | Auf "Trotzdem ausführen" klicken. |

Du kannst das blaue Fenster meist auch vermeiden: Klick die ZIP vor dem Entpacken mit der rechten Maustaste an, dann auf "Eigenschaften". Setz unten den Haken bei "Zulassen" und klick auf OK. Erst danach entpacken. Mach das nur mit der ZIP aus dem Release hier.

Nicht jeder sieht alle drei Meldungen, das hängt von den Einstellungen in Windows ab.

### Warum kommt die Meldung?

**Die Prüfung (Bild 1)** kommt vom Virenschutz. Defender kennt die Datei noch nicht und fragt deshalb bei Microsoft in der Cloud nach, bevor sie starten darf. Mit "Ihr Administrator" ist nur gemeint, dass diese Prüfung in Windows eingeschaltet ist.

**Das blaue Fenster (Bild 2 und 3)** ist SmartScreen. Es schaut auf zwei Dinge: Ist die EXE von einem bekannten Herausgeber signiert? Und haben schon viele Leute genau diese Datei geladen, ohne dass etwas war? Beides trifft hier nicht zu:

- Die EXE ist nicht signiert, deshalb steht dort "Unbekannter Herausgeber". Ein Zertifikat würde daran etwas ändern, die Warnung wäre aber nicht sofort weg. Microsoft will erst sehen, dass viele Leute das Programm ohne Probleme benutzen. Das kann Wochen dauern.
- Die Datei ist neu und wurde noch selten geladen. Ohne Signatur fängt das bei jeder neuen Version wieder von vorn an, die Warnung kommt also auch bei der nächsten Version.

SmartScreen sagt damit "kenne ich nicht" und nicht "ist gefährlich". Mehr dazu steht bei Microsoft: [SmartScreen](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) und [Cloud-Prüfung](https://support.microsoft.com/en-us/security/what-is-a-cloud-security-scan).

Lade das Tool nur hier aus dem [Release](https://github.com/FrankyByte/EasyAmigaHDF/releases). Dort steht auch die SHA-256-Prüfsumme der ZIP-Datei, damit kannst du sehen, ob dein Download unverändert ist. Wer der EXE nicht traut, lädt sie vorher bei [VirusTotal](https://www.virustotal.com) hoch oder baut sie aus dem [Quellcode](quellcode) selbst. Meldet dein Virenschutz dagegen einen konkreten Virus mit Namen, starte die Datei nicht und schreib mir.

## So geht's

1. Im [Release](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest) die `EasyAmigaHDF_27-01-b11.zip` herunterladen und in einen eigenen Ordner entpacken. Das Tool legt dort seine Dateien an.
2. `EasyAmigaHDF.exe` starten und die Windows-Meldungen [wie oben](#windows-warnt-beim-ersten-start) bestätigen.
3. Oben Modell, Prozessor und Kickstart einstellen. Steckt eine Turbokarte im Amiga, zählt der Prozessor auf der Turbokarte. Für einen PiStorm nimmst du "PiStorm mit Emu68".
4. Bei "ADF-Disketten" den Ordner mit deinen Disketten wählen. Unterordner werden mit durchsucht, die Dateinamen sind egal. Fehlt eine Diskette, steht es rot darunter, und "Liste ..." zeigt alle im Einzelnen.
5. Rechts die Programme anhaken. Fährst du mit der Maus über ein Programm, steht im blauen Kasten darunter eine kurze Erklärung. Für WHDLoad den Ordner mit deinen Kickstarts wählen.
6. Größe wählen. "4 GB" macht eine HDF, die auf eine Karte mit 4 GB passt. DH0 bekommt die Workbench, der Rest wird DH1 mit dem Namen Work. Darunter steht, wie viel Platz Workbench, Spiele, Tools und eigene Dateien ungefähr brauchen. Grün heißt, es passt. Ist es rot, klick auf "Passend", dann stellt das Tool die kleinste passende Karte ein.
7. Mit PiStorm: im Tab "Config" WLAN und Netzlaufwerk eintragen.
8. Mit Spielen oder Demos: im Tab "GAMES" die Ordner wählen und deine Favoriten markieren.
9. Speicherort wählen und auf "HDF erstellen" klicken. Beim ersten Mal dauert es länger, weil das Tool die Programme lädt.
10. Die HDF auf die Karte [schreiben](#auf-karte-schreiben) oder beim NanoMig als Datei [kopieren](#auf-dem-nanomig).

![Fertige HDF](bilder/ethdf_02_fertig.png)

*Fertig. Rechts unten steht, was das Tool gemacht hat.*

### Auf Karte schreiben

Für einen original Amiga wird die HDF Block für Block auf eine CF- oder SD-Karte geschrieben. Als Datei kopiert findet der Amiga sie nicht.

1. Karte in den Kartenleser am PC stecken.
2. Auf "Auf Karte schreiben ..." klicken. Windows fragt nach Administratorrechten, ohne die geht es nicht.
3. Die Karte in der Liste anklicken. Größe, Laufwerksbuchstabe und Name helfen beim Erkennen. In der Liste stehen auch USB-Sticks, zieh also ab, was du nicht brauchst.
4. "Karte schreiben" anklicken und die Rückfrage genau lesen.
5. Das Tool schreibt, vergleicht den Inhalt und wirft die Karte auf Wunsch aus. Will Windows die Karte formatieren, auf "Abbrechen" klicken.
6. Karte mit dem Adapter an den IDE-Anschluss vom Amiga stecken und einschalten.

> Achtung: Das Schreiben löscht alles auf der Karte.

Amiga 600 und 1200 haben einen IDE-Anschluss. Der Amiga 500 braucht dafür eine Erweiterung oder eine Turbokarte, von der er starten kann.

![SD-Adapter am internen IDE-Anschluss](bilder/foto_7_a1200_ide.jpg)

*Mein Amiga 1200: Der SD-Adapter steckt direkt am internen IDE-Anschluss.*

![ACA1234 mit CF-Karte im Amiga 1200](bilder/foto_6_aca1234.jpg)

*Amiga 1200 mit ACA1234 und 68030. Die Turbokarte hat einen eigenen Steckplatz für die CF-Karte, auch davon startet er.*

### Auf dem NanoMig

Als Modell "NanoMig" einstellen und die fertige `dh0.hdf` ins Hauptverzeichnis der SD-Karte kopieren. Mit diesem Namen nimmt der NanoMig sie von selbst. Heißt sie anders, wählst du sie im Menü (F12) bei "Harddisk DH0" aus.

Die SD-Karte formatierst du am besten mit exFAT. Bei FAT32 ist bei 4 GB pro Datei Schluss.

### Ältere Kickstarts

Mit Kickstart 3.1 oder 3.2 lädt der Amiga beim ersten Einschalten neuere Teile von der Festplatte nach und startet einmal neu. Dafür muss die Modul-Diskette zu deinem Modell im ADF-Ordner liegen: `ModulesA500_3.2.3`, `ModulesA600_3.2.3` oder `ModulesA1200_3.2.3`. Ob sie da ist, steht im Fenster oben rechts. Mit Kickstart 3.1 gehen höchstens 8000 MB, und DH0 darf höchstens 4000 MB haben.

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
- Für 68030, 68040 und 68060 kommen die CPU-Bibliotheken von Thomas Richter mit
- Auf Wunsch auch leer, nur eingeteilt und formatiert

## PiStorm: die SD-Karte mit Emu68

![Tab EMU68 Turbokarte](bilder/ethdf_12_emu68.png)

Der PiStorm arbeitet hier als Turbokarte. Die SD-Karte im Raspberry Pi bekommt Emu68 und dein Kickstart, und der Amiga startet von der CF-Karte an seinem eigenen IDE-Anschluss.

1. Im Tab "EMU68 Turbokarte" deinen PiStorm auswählen. Die Karte für den PiStorm32-lite läuft nicht auf dem kleinen PiStorm und umgekehrt.
2. Emu68-Version wählen. Auf meinem Amiga 600 mit Pi Zero 2 W läuft 1.0.7. Mit 26.0 ließen sich dort einige Libraries nicht öffnen.
3. Dein Kickstart als Datei wählen, am besten 3.2.3 für dein Modell.
4. Hast du einen Framethrower, schaltest du ihn hier ein. Er bringt das normale Amiga-Bild über den Raspberry Pi auf HDMI.
5. SD-Karte einstecken, "Neu suchen", Karte anklicken und auf "SD-Karte erstellen" klicken. Dabei wird alles auf der Karte gelöscht.

Die Karte passt für Raspberry Pi Zero 2 W, 3 und 4. Für einen Pi 5 am PiStorm32-lite gibt es oben einen eigenen Eintrag.

### Picasso96 und SD-Karte

Beides hakst du im Tab "Config" an. Mit Picasso96 laufen Programme in hoher Auflösung über den HDMI-Anschluss vom Raspberry Pi. Die Workbench bleibt am Amiga-Monitor, außer du stellst sie auf HDMI um.

Mit "Zugriff auf die SD-Karte (FAT32)" sieht der Amiga die SD-Karte im Raspberry Pi als Laufwerk EMU68. So überträgst du Dateien vom PC. Erscheint sie nicht von selbst, klickst du im Menü Hilfsmittel (mit ToolsDaemon unter Tools) auf SDPI3.

## WLAN und Netzlaufwerk

![Tab Config](bilder/ethdf_10_config.png)

Das geht mit einem PiStorm, an dem ein Raspberry Pi mit WLAN steckt (Zero 2 W, 3, 4).

WLAN anhaken, Name und Passwort eintragen und den TCP/IP-Stack wählen:

| Stack | |
|---|---|
| AmiTCP_NG | frei, verbindet sich beim Start von selbst |
| Roadshow Demo | läuft 15 Minuten, dann ist ein Neustart nötig |
| Roadshow (gekauft) | du wählst den Ordner mit deiner Datei, verbindet sich beim Start von selbst |

Der Router braucht WPA2 mit AES, am besten auf 2,4 GHz. Mit dem Mischbetrieb WPA/WPA2 klappt es nicht. Hilft nichts, probier ein Gastnetz nur mit 2,4 GHz und WPA2.

![Menü Network](bilder/ethdf_13_network.png)

*Verbinden, Trennen und Status stehen im Menü "Network". "Verbinden" und "Status" zeigen die IP-Adresse. Die Fenster schließen nach ein paar Sekunden von selbst.*

![Ping auf dem Amiga 600](bilder/foto_1_ping.jpg)

*Mein Amiga 600 mit PiStorm im Internet.*

Für das Netzlaufwerk gibst du am PC oder NAS einen Ordner frei und trägst Adresse, Freigabe, Nutzer und Passwort ein. Am Amiga wählst du dann Network, Netzlaufwerk, und der Ordner liegt auf der Workbench. Der Nutzer braucht ein Passwort, die PIN von Windows geht nicht.

> Auf der Amiga-Platte stehen nicht deine Passwörter, aber die daraus berechneten Schlüssel. Auch damit kommt man in dein WLAN und an die Freigabe. Gib die Karte oder die HDF also nicht einfach weiter.

"SyncTime" im selben Menü stellt die Uhr übers Internet.

### IBrowse

![IBrowse auf dem Amiga 600](bilder/foto_3_ibrowse.jpg)

*IBrowse 3.1 auf dem Amiga 600.*

IBrowse hakst du im ersten Tab an. MUI, AmiSSL 6 für https-Seiten und OpenURL kommen mit. Ohne Key läuft IBrowse als Demo und beendet sich nach 30 Minuten. Hast du ihn gekauft, wählst du bei "IBrowse-Key" deine Datei `IBrowse3Key` aus.

## Spiele

![Tab GAMES](bilder/ethdf_11_games.png)

*Die Spiele und Demos auf den Bildern sind leere Testordner. Sie sind beim Tool nicht dabei.*

Wähl den Ordner mit deinen WHDLoad-Spielen. Archive (LHA, LZX, ZIP) entpackt das Tool, fertige Spieleordner kopiert es. Alles kommt nach `Work:Games`.

Mit dem Haken "Schubladen 0-9 und A bis Z" liegt jedes Spiel in der Schublade mit seinem Anfangsbuchstaben, Dune zum Beispiel in `Work:Games/D/Dune`. Ordner mit `_` am Anfang (etwa `_Deutsch`) und Ordner mit verschiedenen Spielen bleiben, wie sie sind. Ein Ordner mit mehreren Fassungen vom selben Spiel, zum Beispiel Xenon2 auf einer und auf zwei Disketten, kommt als Ganzes zum Buchstaben. Am PC ändert sich nichts.

Titel, Genre, Jahr und Spielerzahl holt das Tool aus der [WHDLoad-Database von MrV2K](https://github.com/MrV2K/WHDLoad-Database). Rot heißt nicht erkannt, Orange über einen ähnlichen Namen gefunden. Stimmt ein oranges Spiel, markierst du es und klickst auf "Stimmt so". Mit einem Doppelklick suchst du es selbst in der Datenbank oder trägst alles von Hand ein.

Spiele auf Deutsch haben neben dem Stern eine Flagge. Das Tool erkennt sie an der Datenbank, am Namen des Archivs oder daran, dass sie in einem Ordner `_Deutsch` liegen. Mit dem Knopf "Deutsch" markierst du sie selbst.

![iGame](bilder/ethdf_07_igame.png)

*In iGame steht die Liste beim ersten Start fertig da.*

Ohne den Haken "Spiele auf Karte" im ersten Tab bleiben Spiele und Demos weg. Die Ordner bleiben eingestellt.

Kommen später Spiele dazu, nimmst du [EasyAddGames](#neue-spiele-nachlegen-mit-easyaddgames).

### Gekaufte Spiele

![Filter Gekauft](bilder/ethdf_32_gekauft.png)

*Mit dem Filter "Gekauft" siehst du nur deine gekauften Spiele.*

Spiele in der Liste markieren und auf "Gekauft" klicken. Das Tool merkt sich das heutige Datum. Ein Klick auf die Spalte "Gekauft" sortiert danach, das neueste steht oben. Die Angabe steht in `Spiele.ini` und bleibt am PC.

### Demos

Für Demos gibt es im Tab "GAMES" einen zweiten Ordner. Der Inhalt kommt nach `Work:Demos`. Bei nur einer Partition liegen beide Schubladen in `FrankyByte` auf der Workbench-Partition.

Es gehen zwei Arten:

- Demos für WHDLoad. Titel und Jahr holt das Tool aus derselben Datenbank wie bei den Spielen.
- Demos, die einfach als Programm starten. In der Liste steht dann "startet ohne WHDLoad". Liegen in einer Schublade mehrere Programme, nimmt das Tool die mit einem Icon. Hat keines ein Icon, nimmt es das Programm, das wie die Schublade heißt.

Disketten-Images (ADF, DMS) kopiert das Tool mit, starten kann es sie nicht.

In iGame findest du die Demos unter dem Genre "Demo", in AGLaunch auf einer eigenen Seite.

### Favoriten

![Favoriten im Tab GAMES](bilder/ethdf_20_games_favoriten.png)

*Mit dem Haken bei "Favoriten" zeigt die Liste nur diese.*

1. Im Tab "GAMES" ein Spiel oder eine Demo in der Liste anklicken. Mehrere markierst du mit Strg oder der Umschalttaste.
2. Auf "Favorit" klicken oder die Leertaste drücken. Vorn erscheint ein Stern. Noch einmal, und er ist wieder weg.
3. HDF erstellen. Die Favoriten sind dann am Amiga eingetragen.

Das Tool merkt sich die Favoriten in `Spiele.ini` neben der EXE. Sie kommen auch in die Sicherung.

![Favoriten in iGame](bilder/ethdf_18_igame_favoriten.png)

*In iGame links oben auf das kleine Symbol klicken, bis dort "Favoriten" steht.*

### AGLaunch

AGLaunch gehört zu [ClassicWB](#classicwb) und kommt von Zetr0. Es ist eine Seite mit Knöpfen, ein Klick startet das Spiel. Du findest es im Menü "Games" und unter "RUN".

![Menü Games in ClassicWB](bilder/ethdf_19_menu_games.png)

*Bei ClassicWB LITE hast du die Wahl zwischen iGame und AGLaunch. Bei 68K steht hier nur AGLaunch.*

![Die erste Seite von AGLaunch](bilder/ethdf_15_aglaunch.png)

*Die erste Seite. Deine Favoriten stehen gleich unten und starten mit einem Klick.*

Die mitgelieferte Liste passt nur zu einer bestimmten Sammlung mit festen Ordnernamen. Hast du im Tab "GAMES" einen Ordner gewählt, schreibt das Tool sie neu. Es stehen dann nur deine Spiele darin, mit Titel, Genre und Jahr. Buchstaben ohne Spiele haben keinen Knopf.

![Eine Seite mit Spielen](bilder/ethdf_16_aglaunch_buchstabe.png)

*Die Spiele mit A. "Inhalt" bringt dich zurück zur ersten Seite.*

![Die Seite mit den Demos](bilder/ethdf_17_aglaunch_demos.png)

*Die Demos haben eine eigene Seite.*

Hat ein Spiel ein Icon, startet AGLaunch es darüber. So gelten die Einstellungen aus dem Icon. Ohne Icon startet es WHDLoad direkt.

AGLaunch sucht nicht selbst nach neuen Spielen. Kommen welche dazu, trägt [EasyAddGames](#neue-spiele-nachlegen-mit-easyaddgames) sie ein.

Für alle, die in der Shell arbeiten: `A-Games:` zeigt auf `Work:Games` und `A-Demos:` auf `Work:Demos`. Die Schubladen `SYS:Games` und `SYS:Demos` von ClassicWB hängen dahinter, die Beispiele darin gehen weiter.

> AGLaunch, Demos und Favoriten habe ich im Emulator getestet, mit ClassicWB LITE und 68K. EasyAddGames lief auch auf dem echten Amiga.

### Kickstarts für WHDLoad

Viele WHDLoad-Spiele brauchen ein altes Kickstart als Datei. Das Tool erkennt deine ROMs am Inhalt, benennt sie richtig und legt sie nach `DEVS:Kickstarts`. Erkannt werden 1.2, 1.3, 2.04, 3.0 und 3.1. Verschlüsselte ROMs von Amiga Forever gehen auch, wenn die Datei `rom.key` dabei liegt.

### QuitKey und Spielstände

![WHDPrefs am Amiga](bilder/ethdf_14_whdprefs.png)

*WHDPrefs, im Menü "Games" unter "WHDLoad Prefs".*

Mit dem QuitKey beendest du ein laufendes Spiel. Zur Wahl stehen F8, F10, ESC, Help, * und PrtSc. * und PrtSc sind am Amiga dieselbe Taste auf dem Ziffernblock, den der Amiga 600 nicht hat. Nimm dort eine der anderen.

Die Spielstände landen getrennt von den Spielen in `DH1:WHDSaves`. So kannst du Spiele austauschen und die Spielstände behalten.

Beides stellst du am PC im Tab "GAMES" ein und änderst es später am Amiga mit WHDPrefs. Das Programm habe ich dafür neu gemacht, der Quellcode liegt [hier](quellcode/amiga).

### WHDLoadWrapper und EmuControl

Manche Spiele laufen auf dem PiStorm nur, wenn Emu68 anders eingestellt ist. Der WHDLoadWrapper macht das vor jedem Spiel nach einer Liste. Startet ein Spiel mit ihm nicht, schaltest du ihn in der Shell mit `Copy C:WHDLoad.ori C:WHDLoad` ab und mit `Copy C:WHDLoadWrapper C:WHDLoad` wieder an.

EmuControl ist zum Bremsen von Hand, zum Beispiel für Spiele von Diskette. Es bringt drei Stufen ins Menü: Tempo normal, Tempo gebremst und Tempo langsam. Eine Einstellung in MHz gibt es bei Emu68 nicht. Starte die Punkte nur, wenn der Amiga mit Emu68 läuft, sonst stürzt er ab.

![WHDLoad auf dem Amiga 600](bilder/foto_2_whdload.jpg)

*WHDLoad auf dem Amiga 600.*

## Spiele von itch.io laden

Auf itch.io erscheinen laufend neue Amiga-Spiele. Im Tab "itch.io" holst du sie dir ins Tool:

1. Auf "Anmelden ..." klicken. Der Browser geht auf, dort meldest du dich bei itch.io an und klickst auf "Authorize EasyAmigaHDF". Dein Passwort sieht das Tool nicht.
2. Oben die Sammlung wählen. Hat eine "Amiga" im Namen, nimmt das Tool sie von selbst.
3. Spiele ankreuzen. Laden kannst du, was kostenlos ist oder dir gehört. Graue musst du erst bei itch.io kaufen.
4. Auf "Herunterladen ..." klicken. Das Tool zeigt alle Dateien und schlägt die für die Festplatte vor. Es geht dabei nach dem Dateinamen, sieh also kurz drüber.
5. Danach stehen die Spiele im Tab "ADD NEW Games".

![Auswahl der Dateien](bilder/ethdf_47_itch_dateien.png)

*Diskette, CD-Fassung und Anleitung bekommen keinen Haken.*

Grün in der Liste ist, was in den letzten 14 Tagen in die Sammlung kam. "neue Fassung da" heißt, der Entwickler hat seit deinem Download eine Datei ausgetauscht oder dazugelegt.

Der Zugang liegt verschlüsselt auf deinem PC. Mit "Abmelden" wird er auch bei itch.io ungültig. Kaufen oder ändern kann das Tool dort nichts.

Ausführlich mit allen Bildern: [Amiga-Spiele von itch.io laden](https://easyamigahdf.frankybyte.de/itch-io.html)

## Neue Spiele nachlegen mit EasyAddGames

Kommen später Spiele dazu, musst du die Platte nicht neu erstellen. EasyAmigaHDF bereitet die Spiele am PC vor und packt sie in eine LHA-Datei. EasyAddGames ist das Gegenstück am Amiga: Es liest das Paket, kopiert die Spiele nach `Work:Games` und trägt sie in iGame, AGLaunch und bei ClassicWB ins Menü "RUN" ein.

Die Arbeit ist so geteilt, weil der PC das Schwere schnell erledigt. Er erkennt die Spiele, holt Titel, Genre und Jahr aus der Datenbank und entpackt die Archive. Im Paket liegt dann alles fertig, der Amiga muss nur noch kopieren und prüfen.

Alles noch ausführlicher und mit mehr Beispielen steht auf der Seite [Neue Spiele auf die fertige Platte](https://easyamigahdf.frankybyte.de/add-new-games.html): wohin jedes Spiel am Amiga kommt und wozu "Gekauft" da ist.

### Was geht und was nicht

| | |
|---|---|
| WHDLoad-Spiele als LHA, LZX, ZIP oder Ordner | geht |
| Spiele, die einfach als Programm starten, zum Beispiel von itch.io | geht |
| Reine Disketten (ADF) | geht nicht, die starten nicht von der Festplatte |
| Ein Archiv in einem anderen Archiv | erst am PC auspacken |

### Am PC: das Paket machen

![Tab ADD NEW Games](bilder/ethdf_21_add_new_games.png)

*Der Tab "ADD NEW Games". "Mega Jumper" und "Pixel Run" sind erfundene Testspiele.*

1. Im Tab "ADD NEW Games" auf "Ordner ..." oder "Archive ..." klicken, oder die Dateien einfach ins Fenster ziehen. Das geht mehrmals, alles kommt in dieselbe Liste.
2. Haken setzen. Was angehakt ist, kommt mit. Rot sind Einträge, die nicht gehen, der Grund steht unter "Angaben".
3. Angaben prüfen. Mit einem Doppelklick änderst du Titel, Genre, Jahr und Spielerzahl.
4. Auf Wunsch "Favorit" und "Gekauft" anklicken, das gilt für die markierten Zeilen. Favoriten stehen am Amiga gleich als Favorit in der Liste. "Gekauft" merkt sich das heutige Datum und ist nur für dich am PC.
5. Unterordner wählen. Vorgeschlagen ist `_Gekaufte Games`. So heißt dann auch die Schublade am Amiga. Lässt du das Feld leer, kommen die Spiele in `Work:Games` zu ihrem Buchstaben. Auf älteren Platten ohne Buchstaben liegen sie direkt dort.
6. Auf "Als LHA exportieren ..." klicken und das Paket speichern.

![Spiel zuordnen](bilder/ethdf_22_spiel_zuordnen.png)

*Doppelklick auf ein Spiel: oben aus der Datenbank übernehmen oder unten selbst eintragen. Der Link öffnet deine Sammlung bei itch.io.*

![Das Paket ist fertig](bilder/ethdf_23_lha_export.png)

*Das Paket ist fertig. Deine Originale bleiben, wo sie sind.*

Der Knopf "In den Spiele-Ordner kopieren" ist für das nächste Mal: Er legt die Spiele in deinen Ordner aus dem Tab "GAMES". Erstellst du später eine neue HDF, sind sie dabei. Was dort schon liegt, bleibt unverändert.

### Das Paket zum Amiga bringen

Du brauchst einen dieser Wege:

- eine CF-Karte im PCMCIA-Schacht von Amiga 600 oder 1200, siehe [CF-Karte](#cf-karte-im-pcmcia-schacht)
- das Netzlaufwerk, wenn dein Amiga einen PiStorm hat, siehe [WLAN und Netzlaufwerk](#wlan-und-netzlaufwerk)
- die SD-Karte im Raspberry Pi, siehe [Picasso96 und SD-Karte](#picasso96-und-sd-karte)

Entpacken musst du das Paket nicht.

### Am Amiga: einlesen

1. iGame beenden, falls es läuft. Sonst überschreibt es die neue Liste beim Beenden wieder.
2. EasyAddGames starten. Es steht im Menü "Games", das Programm liegt in `Programs/EasyAddGames`.
3. Oben bei "Neue Spiele in" auf "..." klicken. Über "Laufw." kommst du zur CF-Karte oder zum Netzlaufwerk. Das Paket doppelt anklicken.

![Das Paket auf der CF-Karte auswählen](bilder/ethdf_24_eag_datei.png)

4. Die Liste prüfen. "neu" heißt, das Spiel wird kopiert. "schon da" heißt, es liegt schon auf der Platte und steht in der Liste. Bei "nur eintragen" liegt es auf der Platte, fehlt aber in der Liste. Ein Klick auf eine Zeile setzt das Kreuz oder nimmt es weg.

![Die Spiele im Paket](bilder/ethdf_25_eag_liste.png)

5. Auf "Kopieren und eintragen" klicken. Das Programm prüft zuerst, ob der Platz reicht. Dann kopiert es und vergleicht bei jeder Datei die Prüfsumme. Mit Esc brichst du ab.

![Kopieren](bilder/ethdf_26_eag_kopieren.png)

![Fertig](bilder/ethdf_27_eag_fertig.png)

*Fertig. Danach stehen die Spiele auf "schon da".*

Die Spiele sind jetzt in iGame, mit Titel, Genre und Jahr. Bei ClassicWB stehen sie auch in AGLaunch und im Menü "RUN" unter "Games".

![Die neuen Spiele in iGame](bilder/ethdf_28_igame_neue_spiele.png)

*iGame: Bloodwych, Lemmings, Mega Jumper, Pixel Run und Turrican 3 sind dazugekommen.*

![Der neue Favorit in AGLaunch](bilder/ethdf_29_aglaunch_neue_spiele.png)

*AGLaunch: Pixel Run war am PC als Favorit markiert und steht gleich auf der ersten Seite.*

### Gut zu wissen

- Ist eine Datei im Paket beschädigt, löscht EasyAddGames das halbe Spiel wieder und sagt Bescheid. Das gilt auch beim Abbrechen.
- Spiele, die schon da sind, fasst es nicht an.
- Ins Menü "RUN" kommen nur Spiele mit Icon. Neue Favoriten stehen dort unter "FrankyGames", wenn beim Erstellen der Platte schon ein Favorit dabei war.
- Von jeder Liste, die es ändert, bleibt die alte als `.bak` liegen.
- Statt eines Pakets kannst du auch eine Schublade mit entpackten Spielen wählen. Unterschubladen werden mit durchsucht.
- Liegen Spiele schon in `Work:Games` und fehlen nur in der Liste, wählst du oben dieselbe Schublade wie unten.
- EasyAddGames läuft ab 68000 und Kickstart 2.0, getestet ist es mit 3.2.3. Auf einem einfachen 68000 dauert ein Paket mit 3 MB etwa zwei Minuten.
- In der Shell: `EasyAddGames VON paket.lha [NACH schublade] [ALLE]`

### Hast du schon eine Platte?

Bei neuen Platten ist EasyAddGames dabei, wenn WHDLoad und dazu iGame oder ClassicWB angehakt ist. Für eine Platte, die du mit einer älteren Version erstellt hast, gibt es im [Release](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest) die `EasyAddGames_1.3.zip`. Kopier die Schublade `EasyAddGames` mit allen Dateien nach `SYS:Programs`. In `Spiele.db` stehen die Titel und Genres, sie muss neben dem Programm liegen.

Den Quellcode findest du [hier](quellcode/eag).

## CF-Karte im PCMCIA-Schacht

Amiga 600 und 1200 haben links einen Schacht für PCMCIA-Karten. Mit einem Adapter passt dort eine CF-Karte hinein, auch im laufenden Betrieb. So bringst du Dateien vom PC zum Amiga und zurück. Gemeint ist eine zweite Karte, nicht die, von der der Amiga startet.

![Eine CF-Karte auf der Workbench](bilder/ethdf_30_cf_karte.png)

*Die Karte erscheint auf der Workbench, hier mit einem Paket für EasyAddGames.*

1. Im ersten Tab bei den Programmen "CF-Karte PCMCIA" angehakt lassen. Bei Amiga 600 und 1200 ist der Haken schon gesetzt.
2. Die Karte am PC mit FAT32 oder FAT16 formatieren und die Dateien daraufkopieren.
3. Karte mit dem Adapter in den Amiga stecken. Sie erscheint unter ihrem Namen, in der Shell heißt das Laufwerk `CF0:`.

Installiert werden der Treiber `compactflash.device` 3.0 und das Dateisystem fat95. Die Karte kannst du lesen und beschreiben.

Erscheint sie nicht, zieh sie heraus und steck sie noch einmal ein. Danach startest du `Programs/CF-Karte/CF-Info`. Es zeigt, was der Treiber über die Karte weiß, oder meldet, dass er keine findet.

![CF-Info](bilder/ethdf_31_cf_info.png)

- Der Adapter muss 16 Bit können. Reine CardBus-Adapter gehen nicht.
- Hat der Amiga mehr als 4 MB Zorro-II-Speicher, etwa eine Karte mit 8 MB, ist der Schacht blockiert. Der Speicher liegt dann im selben Adressbereich.
- Beim PiStorm ist dieser Speicher ab Werk aus. Hast du in der `cmdline.txt` von Emu68 1.0.7 `z2_ram_size=8` eingetragen, mach daraus 4.

## ClassicWB

Bei "Workbench" kannst du auch [ClassicWB](https://classicwb.abime.net) wählen. Das ist eine fertig eingerichtete Workbench von Bloodwych mit Startleiste, eigenen Icons und vielen Programmen. Darunter liegt weiter dein AmigaOS 3.2.3.

![ClassicWB LITE mit dem Menü Network](bilder/ethdf_08_classicwb.png)

*ClassicWB LITE mit dem Menü "Network". iGame und AGLaunch stehen im Menü "Games".*

| | ClassicWB LITE | ClassicWB 68K |
|---|---|---|
| Prozessor | 68020 | auch 68000 |
| Farben | 16 | 8 |
| schon dabei | AGLaunch, Directory Opus, LhA, SysInfo, ToolsDaemon, MUI | AGLaunch, Directory Opus, LhA, SysInfo, ToolsDaemon |
| Spieleliste | iGame oder AGLaunch | AGLaunch |
| geht nicht | GoVD, NoClick | GoVD, NoClick, iGame |
| wählbar | WHDLoad, CopyIcon, iGame, IBrowse | WHDLoad, CopyIcon, MUI, IBrowse |

Was dabei ist oder nicht geht, zeigt das Tool grau an, dort lässt sich kein Haken setzen. Schaltest du zurück auf "normal", sind deine alten Haken wieder da.

LITE läuft auch auf einem Amiga 1200 ohne Speichererweiterung. 68K braucht auf einem Amiga 600 mit Kickstart 3.1 mindestens 1 MB mehr als die 2 MB Chip-RAM. DH0 muss mindestens 150 MB haben, und beim ersten Mal lädt das Tool etwa 20 MB.

Die Menüs von AmigaOS und die Tastatur bleiben deutsch, die Programme und Menüs von ClassicWB sind englisch. ToolsDaemon bringt das Tool auf Version 2.2, und MagicMenu liegt in `Storage/WBStartup`. Sonst startet unter AmigaOS 3.2 nichts aus den Menüs.

### Ansicht und Menü RUN

Im Tab "Config" wählst du die Ansicht. "Classic" lässt alle Icons so, wie ClassicWB sie mitbringt. Bei "Minimal" liegen nur die Laufwerke und rechts Games und Demos auf dem Bildschirm, der Rest ist in den Schubladen. Das geht auch ohne PiStorm.

Games und Demos auf dem Bildschirm öffnen deine eigenen Spiele auf Work. Im Menü "RUN" stehen sie auch: "Games" und "Demos" zeigen alle, "FrankyGames" zeigt deine Favoriten. Spiele ohne Icon fehlen in diesem Menü, in AGLaunch stehen sie trotzdem.

![Eine Schublade in ClassicWB](bilder/ethdf_09_classicwb_schublade.png)

*Die Leiste unten öffnet die Schubladen für Spiele, Demos und Programme.*

## Die Programme

Haken setzen, den Rest macht das Tool. Was ein Programm noch braucht, kommt automatisch mit. Die Archive liegen danach im Ordner `Pakete` neben der EXE, beim nächsten Mal geht es ohne Internet.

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
| NoClick | das leere Diskettenlaufwerk klickt nicht mehr, nur für original Amigas | `C:` |
| CF-Karte PCMCIA | CF-Karte im PCMCIA-Schacht lesen und beschreiben, nur Amiga 600 und 1200 | `Devs/DOSDrivers`, `Programs/CF-Karte` |
| EasyAddGames 1.3 | kopiert neue Spiele auf die Platte und trägt sie ein, kommt mit WHDLoad und iGame oder ClassicWB | `Programs/EasyAddGames` |
| IBrowse 3.1 | Browser fürs Internet, braucht einen 68020 und ein Netzwerk | `Programs/IBrowse` |

> NoClick: Klickt das Laufwerk danach weiter, erstell die HDF ohne NoClick. Sonst kann die Mechanik Schaden nehmen.

![Workbench mit dem Menü Tools](bilder/ethdf_03_workbench.png)

*Mit ToolsDaemon gibt es die Menüs Tools, Network, Games und Prefs. Es steht nur drin, was du installiert hast. Ohne ToolsDaemon stehen die Einträge unter Hilfsmittel, Network und Games.*

![Workbench mit GlowIcons](bilder/ethdf_04_glowicons.png)

*Mit GlowIcons und 16 Farben, unten sitzt GoVD. Sieht schöner aus, ist aber langsamer.*

![Directory Opus auf der Workbench](bilder/ethdf_05_directory_opus.png)

*Directory Opus. Ist die Seite mit 4.17pre21 nicht erreichbar, nimmt das Tool 4.16 aus dem Aminet.*

AGA-STORM ist im Tool zu sehen, aber abgeschaltet. Auf meinem Amiga 600 fehlten danach Bibliotheken.

## Eigene Dateien

Der Inhalt vom "Ordner für Work" landet am Amiga in `Work:FrankyByte`. Bei nur einer Partition liegt die Schublade direkt auf der Workbench-Partition. LHA-Archive kopiert das Tool mit, entpackt sie aber nicht.

In den Tools-Ordner legst du eigene Programme, die nicht in der Liste stehen, als LHA, LZX oder fertigen Programmordner. Sie kommen auf Work in die Schublade `Tools`. Braucht ein Programm mehr als seine Schublade, startest du am Amiga noch sein Installationsprogramm.

## Sicherung und Profile

Tipp oben bei "Profil" einen Namen ein und klick auf "Speichern". Das Profil merkt sich Gerät, Ordner, Größen und Haken. Zum Laden wählst du es in der Liste aus. Die Profile stehen in `Profile.ini` neben der EXE.

Beim Beenden sichert das Tool deine Profile, Spiele-Zuordnungen und Favoriten, wenn sich etwas geändert hat. Eine Kopie liegt unter `%APPDATA%\EasyAmigaHDF\Sicherung`, eine im Ordner `Sicherung` neben der EXE.

Für ein Update entpackst du die neue Version in einen neuen Ordner. Beim ersten Start bietet sie dir die letzte Sicherung an. Kommst du von 1.5 oder älter, klickst du auf "Sicherung ...", dann auf "Aus altem Ordner ..." und wählst den Ordner mit der alten EXE. Das holt auch die schon geladenen Archive.

### Download-Adressen ändern

Zieht ein Programm im Netz um, öffnest du mit "Adressen ..." die Datei `Downloads.ini`, trägst die neue Adresse ein und klickst auf "Neu laden". Die Adresse muss direkt auf das Archiv zeigen. Löschst du die Datei, legt das Tool sie mit den ursprünglichen Adressen neu an.

## Sprache und Tastatur

![Landes-Voreinsteller auf Deutsch](bilder/ethdf_06_deutsch.png)

*Sprache, Land und Zeitzone sind schon eingestellt.*

Einzelne Meldungen in der Shell bleiben englisch, die stecken so in den Befehlen von AmigaOS.

Die Bildschirmfotos vom Amiga sind aus einem Emulator, die Fotos zeigen meine eigenen Amigas.

## Wenn etwas nicht klappt

- "Es fehlen Disketten": Über "Liste ..." nachsehen, welche. Nach dem Dazukopieren auf "Neu laden" klicken.
- Ein Programm "ließ sich nicht laden": Das Archiv im Browser laden und unter dem angezeigten Namen in den Ordner `Pakete` legen, oder den Haken wegnehmen. Das Aminet ist manchmal langsam, oft hilft auch ein zweiter Versuch.
- Die Karte steht nicht in der Liste: Das Fenster sagt darunter, warum.
- Der Amiga findet die Platte nicht: Die HDF muss mit "Auf Karte schreiben" auf die Karte. Mit PiStorm muss auch das Kickstart auf der SD-Karte zum Modell passen, sonst fehlt der IDE-Treiber.
- "Cannot open mathieeedoubbas.library" beim Start mit PiStorm: Die SD-Karte mit Emu68 1.0.7 neu erstellen.
- Der Amiga meldet "Required V47+ ROM modules not found": Die Modul-Diskette fehlte beim Erstellen. Dazulegen und die HDF neu erstellen.
- Directory Opus meldet "Need a 68020 or higher CPU": Der Amiga hat einen 68000. Im Tang den Amiga-1200-Kern nehmen.
- WLAN verbindet sich nicht: Name und Passwort prüfen, dann den Router (WPA2 mit AES, 2,4 GHz).
- Y und Z sind vertauscht: In der Shell `EasyKeymap` eintippen. Das Programm stellt die Tastatur ein und zeigt, was vorher galt.
- Netzlaufwerk meldet LOGON_FAILURE: Nutzer oder Passwort stimmt nicht. BAD_NETWORK_NAME heißt, die Freigabe gibt es nicht.
- WHDLoad findet ein Kickstart nicht: Im Tool prüfen, ob es bei "Kickstarts" unter "Gefunden" steht.
- Ein Spiel steht nicht in AGLaunch: Neue Spiele mit EasyAddGames eintragen.
- EasyAddGames meldet "Das Paket ist beschädigt": Das Paket noch einmal vom PC kopieren.
- EasyAddGames meldet "Das ist kein Paket von EasyAmigaHDF": Ein normales LHA-Archiv zuerst im Tab "ADD NEW Games" in ein Paket umwandeln.
- Die CF-Karte erscheint nicht: Neu einstecken, dann `Programs/CF-Karte/CF-Info` starten. Die Karte muss mit FAT32 oder FAT16 formatiert sein.
- Eine Demo fehlt in der Liste: In ihrer Schublade liegen mehrere Programme und keines hat ein Icon. Benenn die Schublade wie das Programm, das starten soll.
- ClassicWB meldet "Datenträger RAM Disk ist voll": Der Amiga hat zu wenig Speicher. Die normale Workbench nehmen oder Speicher nachrüsten.

Über 8 GB habe ich noch nicht auf echter Hardware getestet. Im Emulator lief auch eine HDF mit 30 GB.

Eine vorhandene HDF kann das Tool nicht ändern, es erstellt immer eine neue. Vorher also sichern, was du auf der alten gespeichert hast. Mehr Einzelheiten stehen in der Hilfe im Programm.

## Quellcode

Der Quellcode liegt im Ordner [quellcode](quellcode) und steht unter der [MIT-Lizenz](LICENSE). Die Lizenzen der verwendeten Bibliotheken stehen in [LIZENZEN.txt](LIZENZEN.txt). Die Amiga-Programme sind nicht im Download enthalten, das Tool holt sie von ihren eigenen Seiten. Für sie gelten die Bedingungen ihrer Autoren.

## Danke

An Henrik Nørfjand Stengaard für die Hst-Bibliotheken, ohne die es das Tool nicht gäbe. An Michiel Pelt und Toni Wilen für PFS3, an Till Harbaum für den NanoMig, an Bloodwych für ClassicWB, an Zetr0 für AGLaunch, an MrV2K für die WHDLoad-Database, an Michal Schulz für Emu68, an Torsten Jager, Paul Carter und Jaroslav Pulchart für fat95 und den CF-Treiber und an die Autoren der Amiga-Programme. Die Idee kam vom Amiga Imager für den Mac von Thomas Luebker. Von dort und vom Emu68 Hatcher von rootrootde stammen auch die Prüfsummen, die Reihenfolge der Disketten und ein Teil der Paketliste. Programmiert mit Hilfe außerirdischer Intelligenz.

AmigaOS ist Software von Hyperion Entertainment. Dieses Projekt hat mit Hyperion nichts zu tun.
