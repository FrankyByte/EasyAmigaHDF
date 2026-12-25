# EasyAmigaHDF by FrankyByte

**v1.5 BETA** · Windows program for original Amigas and NanoMig on the Tang Nano 20K · [Download from Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases) · YouTube: FrankyByte · [www.franky-net.de](https://franky-net.de)

*[Deutsche Version](README.md)*

**The HDF runs on original Amiga hardware and on NanoMig (Tang Nano 20K).**

EasyAmigaHDF creates an Amiga hard disk as an HDF file. Point it to your ADFs of AmigaOS 3.2 and 3.2.3, tick the programs you want, and you get a `dh0.hdf` that the Amiga boots from. Workbench is already installed. The tool downloads Directory Opus, WHDLoad, iGame and the other programs by itself and sets them up.

The program and the installed system are in German. You can switch Workbench to English in Prefs/Locale and pick another keymap from Storage/Keymaps.

![The EasyAmigaHDF window](bilder/ethdf_01_fenster.png)

*Disks, size and target on the left, programs and your own files on the right.*

Up to version 1.4 the tool was called EasyTang HDF. Your profiles from there still work.

> BETA: On my Tang the HDF boots, iGame starts a WHDLoad game, and Directory Opus, ToolsDaemon and GoVD work. If you find a problem, tell me in the comments on my channel FrankyByte or open an issue here. Use at your own risk.

**Contents:** [What's new](#whats-new-in-15) · [Requirements](#what-you-need) · [Windows warning](#windows-warns-on-first-start) · [How to](#how-to-use-it) · [Original Amiga](#on-an-original-amiga) · [ClassicWB](#classicwb) · [Programs](#the-programs) · [Your own files](#your-own-files) · [Profiles](#profiles) · [Download addresses](#changing-download-addresses) · [Problems](#if-something-goes-wrong)

## What's new in 1.5

- New name: EasyTang HDF is now EasyAmigaHDF, because the HDF also runs on original Amigas.
- You can choose ClassicWB LITE or ClassicWB 68K as your Workbench.
- Programs that ClassicWB already contains or does not get along with are locked then.
- The help explains how to get the HDF onto the card for an original Amiga.

<details>
<summary>New in 1.4</summary>

- All programs are downloaded automatically, including Directory Opus, WHDLoad and LhA. Before, you had to collect the archives yourself.
- New: iGame, MUI 3.8, SysInfo, ToolsDaemon, CopyIcon 44 and GoVD.
- Profiles: save all folders, sizes and check marks under a name.
- The download addresses are in an INI file and can be changed.
- The tools folder is now for your own programs that are not in the list.
- HDFs up to 512 MB now also work in WinUAE and FS-UAE with Kickstart 3.1.

</details>

<details>
<summary>Older versions</summary>

- 1.3: one tools folder for all extras, all folders can be chosen freely, more Kickstarts recognised
- 1.2: WHDLoad with Kickstarts, LhA
- 1.1: Directory Opus, a folder from the PC goes to Work, reload button
- 1.0: AmigaOS 3.2.3 installed in German, or an empty HDF

</details>

## What you need

- a PC with Windows 10 or 11, with internet for the first run. The tool does not need to be installed.
- an original Amiga with an IDE port, plus a CF or SD card with a matching adapter and a card reader for the PC
- or the Tang Nano 20K with NanoMig and an SD card
- the ADF files of AmigaOS 3.2 and the 3.2.3 update. AmigaOS is not included, you need your own disks.
- a Kickstart in the Amiga or the Tang: 3.2.3 is best, 3.1 and 3.2 work too. Kickstart 1.3 does not work.
- for WHDLoad your Kickstart ROMs as files, mainly 1.3 from the Amiga 500 and 3.1 from the Amiga 1200

You can flash Kickstarts to the Tang with [EasyTang Flash](https://github.com/FrankyByte/EasyTangFlash), for example.

## Windows warns on first start

On the first start you will see messages from Windows Defender and SmartScreen. They look like a virus alert, but they are not. This is how you get past them:

| 1 | 2 | 3 |
|:---:|:---:|:---:|
| ![Security scan required](bilder/warnung_1_pruefung.jpg) | ![More info](bilder/warnung_2_weitere_informationen.jpg) | ![Run anyway](bilder/warnung_3_trotzdem_ausfuehren.jpg) |
| Windows checks the file. Wait a few seconds. | Click "More info" ("Weitere Informationen"). | Click "Run anyway" ("Trotzdem ausführen"). |

Not everyone sees all three messages. It depends on your Windows settings.

### Why does this happen?

**The scan (picture 1)** comes from the virus protection. Defender does not know the file yet and asks Microsoft's cloud before it lets it start. "Your administrator" only means that this check is switched on in Windows.

**The blue window (pictures 2 and 3)** is SmartScreen. It looks at two things: Is the EXE signed by a known publisher? And have many people already downloaded exactly this file without trouble? Neither is the case here:

- The EXE is not signed. A certificate costs money every year, and this tool is a free hobby project. That is why it says "Unknown publisher".
- The file is new and has not been downloaded often. Without a signature this starts from zero with every new version, so you will see the warning again next time.

SmartScreen is saying "I don't know this", not "this is dangerous". Microsoft explains it here: [SmartScreen](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) and [cloud security scan](https://support.microsoft.com/en-us/security/what-is-a-cloud-security-scan).

Only download the tool from the [Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases) here. You will also find the SHA-256 checksum of the ZIP file there, so you can check that your download is unchanged. If you don't trust the EXE, upload it to [VirusTotal](https://www.virustotal.com) first or build it from the [source code](quellcode). If your virus scanner reports a specific virus by name, do not start the file and let me know.

## How to use it

1. Download `EasyAmigaHDF_1.5_BETA.zip` from the [Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases) and unpack it into its own folder. The tool puts its two INI files there.
2. Start `EasyAmigaHDF.exe` and confirm the Windows messages [as shown above](#windows-warns-on-first-start).
3. At "ADF-Disketten" choose the folder with your disks. Subfolders are searched too. File names don't matter, the tool recognises the disks by their content. Missing disks are shown in red, "Liste ..." shows all of them.
4. Tick the programs on the right. For WHDLoad choose the folder with your Kickstarts.
5. Choose the size. DH0 gets Workbench, the rest becomes DH1 with the name Work. With "alles in einer Partition" there is only DH0.
6. Choose where to save it and click "HDF erstellen". The first time takes longer because the tool downloads the programs.
7. Put the HDF on the card: [copy](#on-nanomig) it as a file for NanoMig, or [write](#on-an-original-amiga) it to the card for an original Amiga.

![Finished HDF](bilder/ethdf_02_fertig.png)

*Done. The text window at the bottom right shows what the tool did.*

### On NanoMig

Copy `dh0.hdf` to the root of the SD card. NanoMig picks up this name by itself. If you use another name, select it in the menu (F12) at "Harddisk DH0".

Format the SD card with exFAT. FAT32 cannot hold files of 4 GB or more.

### On an original Amiga

Here you do not copy the HDF as a file, you write it block by block to a CF or SD card. [Win32 Disk Imager](https://sourceforge.net/projects/win32diskimager/) can do this, for example:

1. Put the card into the card reader and start Win32 Disk Imager.
2. In the file dialog switch to `*.*` at the bottom right, otherwise you won't see the HDF. Then select the HDF.
3. At "Device" choose the drive letter of the card and click "Write".
4. If Windows then asks to format the card, click "Cancel". Windows cannot read the Amiga file system.
5. Connect the card to the IDE port of the Amiga with the adapter and switch it on.

> Warning: Writing erases everything on the card. Check carefully that it is the right drive.

The card must be at least as big as the HDF. A 4 GB card often holds only about 3.7 GB, so make the HDF a bit smaller, 3600 MB for example.

### Older Kickstarts

With Kickstart 3.1 or 3.2 the Amiga loads newer parts from the hard disk when you switch it on and reboots once. This is normal for AmigaOS 3.2. The disks `ModulesA500_3.2.3`, `ModulesA600_3.2.3` and `ModulesA1200_3.2.3` must be in the ADF folder for this. The tool does not know the other module disks, so an Amiga 3000 or 4000 should have Kickstart 3.2.3.

<details>
<summary>Which disks does the tool need?</summary>

From AmigaOS 3.2: Install3.2, Workbench3.2, DiskDoctor, Locale, Locale-DE, Locale-EN, Extras3.2, Classes3.2, Fonts and Storage3.2.

From the 3.2.3 update: Update3.2.3, Classes3.2.3, DiskDoctor3.2.3, Extras3.2.3, Locale3.2.3-DE and Locale3.2.3-EN.

Optional: Backdrops3.2, GlowIcons3.2 (for the colourful icons) and the three 3.2.3 module disks.

</details>

### The HDF

- 64 MB to about 32 GB, with one or two partitions
- PFS3 file system (pfs3aio 19.2 in the RDB)
- 16 heads and 63 sectors, which NanoMig reads from the RDB
- transfer settings that suit the IDE port of the Amiga (MaxTransfer 0x1FE00)
- can also be created empty, just partitioned and formatted

## ClassicWB

At "Workbench" you can also choose [ClassicWB](https://classicwb.abime.net). It is a ready-made Workbench setup by Bloodwych with a dock, its own icons and many programs. Your AmigaOS 3.2.3 is still underneath.

![ClassicWB LITE with the RUN menu](bilder/ethdf_08_classicwb.png)

*ClassicWB LITE. iGame is in the "RUN" menu.*

| | ClassicWB LITE | ClassicWB 68K |
|---|---|---|
| Processor | 68020 | 68000 is enough |
| Colours | 16 | 8 |
| already included | Directory Opus, LhA, SysInfo, ToolsDaemon, MUI | Directory Opus, LhA, SysInfo, ToolsDaemon |
| does not work | GoVD | GoVD, iGame |
| optional | WHDLoad, CopyIcon, iGame | WHDLoad, CopyIcon, MUI |

Included programs ("dabei") and those that do not work ("geht nicht") are greyed out and cannot be ticked. Switch back to "normal" and your old check marks return.

LITE also runs on an Amiga 1200 without extra memory. On an Amiga 600 with Kickstart 3.1, 68K needs at least 1 MB on top of the 2 MB chip RAM. DH0 must be at least 150 MB, and the tool downloads about 20 MB the first time.

The AmigaOS menus and the keyboard stay German, the programs and menus of ClassicWB are in English. The tool updates ToolsDaemon to version 2.2 and moves MagicMenu to `Storage/WBStartup`. Otherwise nothing starts from the menus under AmigaOS 3.2.

![A drawer in ClassicWB](bilder/ethdf_09_classicwb_schublade.png)

*The dock at the bottom opens the drawers for games, demos and programs.*

## The programs

Tick what you want, the tool does the rest. Anything a program needs is added automatically. The tool keeps the archives, so the next time it works without internet.

| Program | What it does | Where it is on the Amiga |
|---|---|---|
| Directory Opus 4 | file manager, needs a 68020 | `Tools/DOpus` |
| WHDLoad | runs games from the hard disk | `C:` and `S:` |
| LhA | unpacks LHA archives in the Shell | `C:` |
| iGame 3.0 | lists and starts your WHDLoad games, needs a 68020 | `Programs/iGame` |
| MUI 3.8 | user interface that many programs need. Free version, some settings cannot be saved. | `Programs/MUI` |
| SysInfo 4.4 | shows processor, memory and speed | `Programs/SysInfo` |
| ToolsDaemon 2.2 | your own menus in Workbench | `WBStartup`, `Prefs/ToolsPrefs` |
| CopyIcon 44 | copies the image of an icon to other icons, for the Shell | `C:` |
| GoVD | four virtual Workbench desktops | `WBStartup`, `Prefs/GoVD-conf` |

The Amiga 1200 has a 68020, on the Tang it is the Amiga 1200 core. On an Amiga 500 or 600 with a 68000 and with the Amiga 500 core, Directory Opus and iGame do not start.

![Workbench with the menu Starten](bilder/ethdf_03_workbench.png)

*ToolsDaemon adds the menus "Starten" (start) and "Einstellungen" (settings). GoVD with its four desktops is at the bottom.*

![Workbench with GlowIcons](bilder/ethdf_04_glowicons.png)

*The same with GlowIcons and 16 colours. Looks nicer, but is slower.*

### iGame and WHDLoad

Many WHDLoad games need an old Kickstart as a file. The tool recognises your ROMs by their content, gives them the right name (for example `kick34005.A500`) and puts them into `DEVS:Kickstarts` with the matching RTB files. It knows 1.2, 1.3, 2.04, 3.0 and 3.1. Encrypted ROMs from Amiga Forever work too if the file `rom.key` is next to them. WHDLoad cannot use Kickstart 3.2 for this.

Put your games on Work, already unpacked, for example into `Work:Spiele`. iGame already has a list that looks at Work. The first time, press right Amiga and R in iGame to scan for games.

![iGame](bilder/ethdf_07_igame.png)

*iGame after scanning. "Testspiel" is just an empty file for this picture.*

Games are not included.

### LhA

LhA works in every Shell. Create a drawer first, then unpack:

```
makedir Work:Spiele
lha x Work:FrankyByte/game.lha Work:Spiele/
```

### Directory Opus

The tool uses version 4.17pre21 from dopus.free.fr. If that site cannot be reached, you get 4.16 from Aminet. The text window tells you which one it is.

![Directory Opus on Workbench](bilder/ethdf_05_directory_opus.png)

## Your own files

**Folder for Work ("Ordner für Work"):** The content of this folder goes to `Work:FrankyByte` on the Amiga. The drawer has its own icon and also shows files without icons. With a single partition it is on the Workbench partition. LHA archives are copied but not unpacked.

**Tools folder ("Tools-Ordner"):** For your own programs that are not in the list, as LHA, LZX or a ready program folder. The tool unpacks them and puts them into the drawer `Programs` on Workbench. Below the field you can see what it found. If a program needs more than its drawer, files in `Libs` for example, run its installer on the Amiga. The folder can stay empty.

## Profiles

Type a name at "Profil" at the top and click "Speichern" (save). The profile remembers all folders, sizes, the target and the check marks. Select it from the list to load it. "Löschen" deletes it.

Profiles are stored in `Profile.ini` next to the EXE. You can edit the file or take it to another PC. Switches are `ja` (yes) or `nein` (no):

```ini
[Spiele 4 GB]
amigaos_installieren=ja
adf_ordner=E:\Amiga\ADF
workbench=classicwb-lite
groesse_mb=4096
workbench_mb=1024
programme=igame,copyicon
```

`workbench` can be `normal`, `glowicons`, `classicwb-lite` or `classicwb-68k`.

## Changing download addresses

If a program moves to another address, you don't have to wait for a new version of the tool. "Adressen ..." opens the file `Downloads.ini`. Enter the new address, save, and click "Neu laden" (reload) in the tool. The address must point directly to the archive (`.lha`, `.lzx` or `.zip`), not to a web page. If you delete the file, the tool creates it again with the original addresses.

When you update, just copy `Profile.ini` and `Downloads.ini` to the new folder. If the EXE is in a place where Windows does not allow writing (`C:\Program Files` for example), you will find both in `%APPDATA%\EasyAmigaHDF`.

## Language and keyboard

![Locale preferences in German](bilder/ethdf_06_deutsch.png)

*Language, country and time zone are set to German.*

The Amiga pictures are from an emulator.

## If something goes wrong

- "Es fehlen Disketten" (disks missing): "Liste ..." shows which ones. Copy them into the folder and click "Neu laden".
- A program "ließ sich nicht laden" (could not be downloaded): The message shows the address and the name of the entry in `Downloads.ini`. Change the address or remove the check mark. You can also download the archive yourself and put it into the tools folder.
- "Dort passt keine Datei mit 4 GB oder mehr": The SD card is formatted with FAT32. Use exFAT or a smaller HDF.
- The Amiga says "Required V47+ ROM modules not found": There is an older Kickstart in the Amiga or the Tang, and the module disks were missing. Add them and create the HDF again.
- Directory Opus says "Need a 68020 or higher CPU": The Amiga has a 68000. On the Tang, use the Amiga 1200 core.
- WHDLoad does not find a Kickstart: Check that it is listed below "Kickstarts" in the tool.
- ClassicWB says "Datenträger RAM Disk ist voll" (RAM disk full): The Amiga does not have enough memory. Use the normal Workbench or add memory.
- The original Amiga does not find the disk: The HDF has to be written to the card, copying it as a file does not work. Also check that the card is at least as big as the HDF.
- iGame shows no games: Press right Amiga and R. The games must be unpacked on Work.

I have not tested more than 8 GB on real hardware yet. A 30 GB HDF worked in the emulator.

The tool cannot change an existing HDF, it always creates a new one. Back up what you saved on the old one first.

## Source code

The source code is in the folder [quellcode](quellcode) under the [MIT license](LICENSE). The licenses of the libraries are in [LIZENZEN.txt](LIZENZEN.txt). The Amiga programs are not part of the download, the tool gets them from their own sites. The terms of their authors apply.

## Thanks

To Henrik Nørfjand Stengaard for the Hst libraries, without them this tool would not exist. To Michiel Pelt and Toni Wilen for PFS3, to Till Harbaum for NanoMig, to Bloodwych for ClassicWB, and to the authors of the Amiga programs. The idea came from the Amiga Imager for the Mac by Thomas Luebker. The checksums, the order of the disks and part of the package list come from there and from Emu68 Hatcher by rootrootde. Programmed with the help of alien intelligence.

AmigaOS is software by Hyperion Entertainment. This project is not connected to Hyperion.
