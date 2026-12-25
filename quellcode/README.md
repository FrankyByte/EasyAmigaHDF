# Quellcode von EasyAmigaHDF

C# mit WinForms für .NET Framework 4.8. Heraus kommt eine einzige EXE.

- `src`: das Tool selbst. `Workbench.cs` baut AmigaOS 3.2.3 zusammen, `HdfBuilder.cs` schreibt die HDF, `ClassicWb.cs` setzt ClassicWB darauf, `Opus.cs`, `Extras.cs` und `Pakete.cs` laden und installieren die Programme, `Ini.cs` liest `Profile.ini` und `Downloads.ini`, `MainForm.cs` ist das Fenster.
- `lib.zip`: Hst.Amiga, Hst.Core und Hst.Compression von Henrik Nørfjand Stengaard (MIT), für .NET Framework 4.8 angepasst. Was `patch_lib.py` ändert, steht in dem Skript. Dazu kommen `Polyfill.cs` und ein paar `ToList()` in den PFS3-Dateien: Unter .NET Framework darf man ein Dictionary nicht ändern, während man es durchläuft.
- `pfs3aio`: der PFS3-Treiber für den Amiga, Version 19.2. Er kommt in den RDB der HDF.
- `test`: zwei kleine Helfer. `chk.cs` prüft die Dateisysteme einer HDF, `poke.cs` legt einzelne Dateien hinein.

## Bauen

Ich baue unter Ubuntu 24.04 mit dem .NET-SDK 10 und den Referenzdateien von Mono:

```
sudo apt install dotnet-sdk-10.0 mono-devel unzip
bash build.sh
```

Der Pfad zum Compiler steht in `env.sh`, die Versionsnummer des SDK dort bei Bedarf anpassen. Unter Windows sollte ein WinForms-Projekt für .NET Framework 4.8 mit den Dateien aus `src` und der entpackten `lib.zip` genauso gehen, ausprobiert habe ich das nicht. `pfs3aio`, `src/hilfe.txt` und `src/FrankyByte.info` müssen als Ressourcen mit genau diesen Namen hinein (siehe `build.sh`).

## Kommandozeile

```
EasyAmigaHDF.exe --build ziel.hdf MB DH0-MB adfOrdner|- eigeneDateien|- [glow|lite|68k|-] [toolsOrdner|-] [kickOrdner] [Programme]
```

`-` lässt einen Punkt weg, DH0-MB 0 heißt eine einzige Partition. Wer einen Tools-Ordner oder `-` angibt, bekommt Directory Opus, WHDLoad und LHA dazu. Die übrigen Programme stehen mit Komma getrennt am Ende, zum Beispiel `igame,sysinfo,toolsdaemon,copyicon,govd`.
