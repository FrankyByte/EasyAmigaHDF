# Quellcode von EasyAmigaHDF

C# mit WinForms für .NET Framework 4.8. Heraus kommt eine einzige EXE.

- `src`: das Tool selbst. `Workbench.cs` baut AmigaOS 3.2.3 zusammen, `HdfBuilder.cs` schreibt die HDF, `ClassicWb.cs` setzt ClassicWB darauf, `Opus.cs`, `Extras.cs` und `Pakete.cs` laden und installieren die Programme, `Ini.cs` liest `Profile.ini` und `Downloads.ini`, `MainForm.cs` ist das Fenster. Dazu kommen `Karte.cs` (Karte schreiben), `Emu68.cs` und `Fat32.cs` (SD-Karte für den PiStorm), `Netz.cs` (WLAN), `Freigabe.cs` (Netzlaufwerk), `Picasso.cs`, `IBrowse.cs`, `Spiele.cs`, `SpieleDb.cs` und `SpieleWahl.cs` (Tab GAMES), `AgLaunch.cs` (Liste für AGLaunch und das Menü RUN von ClassicWB) und `Sicherung.cs`. `Itch.cs` ist der Tab itch.io (Anmeldung über den Browser, Schnittstelle api.itch.io), `NeueSpiele.cs` ist der Tab ADD NEW Games, `LhaSchreiber.cs` schreibt das Paket für EasyAddGames und `Platz.cs` rechnet aus, wie viel Platz gebraucht wird. `Sprache.cs` holt die Übersetzungen aus `sprachen.txt`, eine Zeile je Text: Deutsch, Englisch, Plattdeutsch, mit Tabulator getrennt. Fehlt eine Zeile, bleibt der Text deutsch. `Look.cs` hat alle Farben vom Fenster und zeichnet das Aussehen der Workbench 1.3.
- `amiga`: WHDPrefs, das Amiga-Programm für QuitKey und SavePath in `S:WHDLoad.prefs`. C ohne Amiga-SDK, übersetzt mit `m68k-linux-gnu-gcc`. `elf2hunk.py` macht daraus ein Programm für den Amiga. Das fertige Programm liegt dabei, du musst es nicht selbst bauen.
- `eag`: EasyAddGames, das Amiga-Programm für neue Spiele, genauso gebaut.
- `keymap`: EasyKeymap, stellt beim Start am Amiga die Tastaturbelegung aus den Voreinstellungen ein, genauso gebaut.
- `lib.zip`: Hst.Amiga, Hst.Core und Hst.Compression von Henrik Nørfjand Stengaard (MIT), für .NET Framework 4.8 angepasst. Was `patch_lib.py` ändert, steht in dem Skript. Dazu kommen `Polyfill.cs` und ein paar `ToList()` in den PFS3-Dateien: Unter .NET Framework darf man ein Dictionary nicht ändern, während man es durchläuft.
- `pfs3aio`: der PFS3-Treiber für den Amiga, Version 19.2. Er kommt in den RDB der HDF.
- `test`: zwei kleine Helfer. `chk.cs` prüft die Dateisysteme einer HDF, `poke.cs` legt einzelne Dateien hinein.

## Bauen

Ich baue unter Ubuntu 24.04 mit dem .NET-SDK 10 und den Referenzdateien von Mono:

```
sudo apt install dotnet-sdk-10.0 mono-devel unzip
bash build.sh
```

Der Pfad zum Compiler steht in `env.sh`, die Versionsnummer des SDK dort bei Bedarf anpassen. Unter Windows sollte ein WinForms-Projekt für .NET Framework 4.8 mit den Dateien aus `src` und der entpackten `lib.zip` genauso gehen, ausprobiert habe ich das nicht. `pfs3aio`, `hilfe.txt`, `hilfe_en.txt`, `hilfe_nds.txt`, `sprachen.txt`, WHDPrefs, EasyAddGames, EasyKeymap und die Icons müssen als Ressourcen mit genau diesen Namen hinein (siehe `build.sh`).

Für WHDPrefs brauchst du zusätzlich `sudo apt install gcc-m68k-linux-gnu python3`, dann `bash amiga/build.sh`. EasyAddGames baust du genauso mit `bash eag/build.sh`, EasyKeymap mit `bash keymap/build.sh`. Der Schalter `-fno-store-merging` muss dabei bleiben, sonst stürzt es auf dem 68000 ab.

## Kommandozeile

```
EasyAmigaHDF.exe --build ziel.hdf MB DH0-MB adfOrdner|- eigeneDateien|- [glow|lite|68k|-] [toolsOrdner|-] [kickOrdner] [Programme] [Gerät]
```

`-` lässt einen Punkt weg, DH0-MB 0 heißt eine einzige Partition. Wer einen Tools-Ordner oder `-` angibt, bekommt Directory Opus, WHDLoad und LHA dazu. Die übrigen Programme stehen mit Komma getrennt dahinter, zum Beispiel `igame,sysinfo,toolsdaemon,copyicon,govd,cfcard`, danach das Gerät, zum Beispiel `a1200,68020,3.1`. Spiele und Demos gibst du über die Umgebungsvariablen `EASY_SPIELE` und `EASY_DEMOS` an.

Ein Paket für EasyAddGames geht auch ohne Fenster:

```
EasyAmigaHDF.exe --paket ziel.lha Unterordner|- Ordner oder Archive ...
```
