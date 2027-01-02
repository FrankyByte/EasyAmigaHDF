# EasyAmigaHDF by FrankyByte

Version 27/01/b11 · Windows program for original Amigas, PiStorm and NanoMig on the Tang Nano 20K · [Download from Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest) · YouTube: FrankyByte · [www.franky-net.de](https://franky-net.de)

*[Deutsche Version](README.md)*

EasyAmigaHDF creates a ready-to-use Amiga hard disk as an HDF file. Point it to your ADFs of AmigaOS 3.2 and 3.2.3, tick the programs you want and click "Create HDF". The Amiga then boots straight from it.

The tool can also write the disk to the CF card and make the SD card with Emu68 for a PiStorm. Your WHDLoad games and demos are copied too and are already listed in iGame on the first start, with ClassicWB also in AGLaunch. If the Amiga has a PiStorm, the tool also sets up WLAN, a network drive to your PC and the browser IBrowse.

The program is in English, choose the language at the top right next to the tabs. The installed AmigaOS is in German. You can switch Workbench to English in Prefs/Locale and pick another keymap from Storage/Keymaps.

![The EasyAmigaHDF window](bilder/ethdf_33_en_window.png)

*Disks, size and target on the left, programs and your own files on the right.*

> I use it on an Amiga 600 with PiStorm600, Pi Zero 2 W and a CF card, on an Amiga 1200, and on the Tang Nano 20K with NanoMig. In the Amiga 1200 it worked on the internal IDE port with an SD adapter and with a CF card on the ACA1234. The rest was tested in an emulator. Use at your own risk. If you find a problem, tell me in the comments on my channel FrankyByte or open an issue here.

**Contents:** [What's new](#whats-new) · [Requirements](#what-you-need) · [Windows warning](#windows-warns-on-first-start) · [How to](#how-to-use-it) · [Writing the card](#writing-the-card) · [NanoMig](#on-nanomig) · [PiStorm](#pistorm-the-sd-card-with-emu68) · [WLAN and network drive](#wlan-and-network-drive) · [Games](#games) · [Demos](#demos) · [Favourites](#favourites) · [itch.io](#downloading-games-from-itchio) · [New games: EasyAddGames](#adding-games-later-with-easyaddgames) · [CF card](#cf-card-in-the-pcmcia-slot) · [AGLaunch](#aglaunch) · [Programs](#the-programs) · [ClassicWB](#classicwb) · [Backup and profiles](#backup-and-profiles) · [Problems](#if-something-goes-wrong)

## What's new

New in 27/01/b11:

- Tab "itch.io": log in with your itch.io account, see your Amiga collection and download free and purchased games directly. They then appear in the tab "ADD NEW Games". When it starts, the tool shows new games in the collection and new versions. See [Downloading games from itch.io](#downloading-games-from-itchio).

![The tab itch.io](bilder/ethdf_46_en_itch.png)

*Your own collection in the tool. The games in the picture are made up.*

New in 27/01/b10:

- On the Amiga, games and demos are in drawers 0-9 and A to Z. The check box is in the tab "GAMES". Folders starting with `_` and your own collection folders stay next to them.
- EasyAddGames 1.3 sorts new games the same way and, with ClassicWB, also adds them to the "RUN" menu.
- ClassicWB shows your own games and demos on the screen. The "RUN" menu lists all of them under "Games" and "Demos", your favourites are under "FrankyGames".
- ClassicWB view in the tab "Config": "Classic" with all icons or "Minimal" with just the drives, Games and Demos.
- Games in German get a flag in the list, with a filter and a button.
- "Workbench 1.3" look in blue and orange, switch at the top right.
- Directory Opus in ClassicWB has the drives DF0, DH0, DH1, SMB0 and EMU68 at the top.
- The windows for WLAN and the network drive are small and close by themselves.
- The German keymap is set once more at startup. On my Amiga with ClassicWB, Y and Z were swapped.

![EasyAmigaHDF with the Workbench 1.3 look](bilder/ethdf_42_en_workbench13.png)

*The same window with the "Workbench 1.3" look.*

New in 27/01/b5:

- The tool is now available in English, and in Low German just for fun. Switch at the top right next to the tabs, the tool restarts once. If your Windows is not in German, it starts in English. AmigaOS on the hard disk and the Amiga programs stay in German.

New in 27/01/b4:

- EasyAddGames: a new Amiga program that copies new games to an existing disk and adds them to iGame and AGLaunch. [How it works](#adding-games-later-with-easyaddgames).
- Tab "ADD NEW Games": choose new games on the PC, change title and genre, copy them to your games folder or save them as a package for EasyAddGames. Games without WHDLoad work now too.
- "Bought" in the tab "GAMES": remembers which games you bought and when, with a filter and its own column.
- CF card in the PCMCIA slot of the Amiga 600 and 1200 for moving files. The driver is added automatically.
- "How big?" shows roughly how much space you need. "Best fit" picks the smallest card that fits.
- Untick "Games on card" to leave out games and demos without removing the folders.
- The contents of the tools folder now go to the drawer `Tools` on Work instead of `Programs`. The Workbench partition has an empty drawer `Franky` for your own things.
- The explanation of each program is right below the check boxes.
- Tested on a real Amiga 1200, on the internal IDE port and on an ACA1234.

<details>
<summary>New in 26/12/b3</summary>

- AGLaunch shows your own games. The program comes with ClassicWB, but its list was fixed. The tool now writes it to match your collection. This gives ClassicWB 68K a games list too, where iGame does not run.
- A folder for demos. They go to `Work:Demos` and have their own page in AGLaunch. Demos without WHDLoad work too.
- Favourites: mark them with a star on the PC and find them in iGame and AGLaunch on the Amiga.

</details>

<details>
<summary>New in 26/12/b2</summary>

From this version on, releases are named after year and month.

- Choose between Amiga 500, 600, 1200 and NanoMig, with processor and Kickstart. Anything that does not work on that machine is locked.
- "Write to card" writes the HDF straight to the CF or SD card and compares it afterwards.
- Tab "EMU68 accelerator": makes the SD card for the PiStorm, with Framethrower if you have one.
- Tab "Config": WLAN, network drive (SMB), Picasso96 and access to the SD card in the Raspberry Pi.
- Tab "GAMES": choose your games folder, title, genre and year come from the WHDLoad database.
- WHDLoadWrapper sets up Emu68 for each game and is switched on from the start when you use a PiStorm.
- WHDPrefs, a new Amiga program: change the quit key and the save path on the Amiga.
- New programs: IBrowse, NoClick, EmuControl, SyncTime.
- The window tells you what each program is for.
- Your profiles and game assignments are backed up when you close the tool.
- Interrupted downloads continue where they stopped.

</details>

<details>
<summary>New in 1.5</summary>

- New name: EasyTang HDF became EasyAmigaHDF. Profiles from there still work.
- ClassicWB LITE and ClassicWB 68K can be chosen as your Workbench.

</details>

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
- an original Amiga with an IDE port, plus a CF or SD card with a matching adapter and a card reader for the PC. Or the Tang Nano 20K with NanoMig and an SD card.
- the ADF files of AmigaOS 3.2 and the 3.2.3 update. AmigaOS is not included, you need your own disks.
- a Kickstart in the Amiga or the Tang: 3.2.3 is best, 3.1 and 3.2 work too. Kickstart 1.3 does not work.
- for WHDLoad your Kickstart ROMs as files, mainly 1.3 from the Amiga 500 and 3.1 from the Amiga 1200
- for the PiStorm a second card (microSD) for the Raspberry Pi and your Kickstart as a file

You can flash Kickstarts to the Tang with [EasyTang Flash](https://github.com/FrankyByte/EasyTangFlash), for example.

## Windows warns on first start

On the first start you will see messages from Windows Defender and SmartScreen. They look like a virus alert, but they are not. This is how you get past them:

| 1 | 2 | 3 |
|:---:|:---:|:---:|
| ![Security scan required](bilder/warnung_1_pruefung.jpg) | ![More info](bilder/warnung_2_weitere_informationen.jpg) | ![Run anyway](bilder/warnung_3_trotzdem_ausfuehren.jpg) |
| Windows checks the file. Wait a few seconds. | Click "More info" ("Weitere Informationen"). | Click "Run anyway" ("Trotzdem ausführen"). |

You can usually avoid the blue window: before unpacking, right-click the ZIP and choose "Properties". Tick "Unblock" at the bottom and click OK. Unpack it after that. Only do this with the ZIP from the release here.

Not everyone sees all three messages. It depends on your Windows settings.

### Why does this happen?

**The scan (picture 1)** comes from the virus protection. Defender does not know the file yet and asks Microsoft's cloud before it lets it start. "Your administrator" only means that this check is switched on in Windows.

**The blue window (pictures 2 and 3)** is SmartScreen. It looks at two things: Is the EXE signed by a known publisher? And have many people already downloaded exactly this file without trouble? Neither is the case here:

- The EXE is not signed, which is why it says "Unknown publisher". A certificate would change that, but the warning would not go away at once. Microsoft first wants to see many people using the program without trouble. That can take weeks.
- The file is new and has not been downloaded often. Without a signature this starts from zero with every new version, so you will see the warning again next time.

SmartScreen is saying "I don't know this", not "this is dangerous". Microsoft explains it here: [SmartScreen](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) and [cloud security scan](https://support.microsoft.com/en-us/security/what-is-a-cloud-security-scan).

Only download the tool from the [Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases) here. You will also find the SHA-256 checksum of the ZIP file there, so you can check that your download is unchanged. If you don't trust the EXE, upload it to [VirusTotal](https://www.virustotal.com) first or build it from the [source code](quellcode). If your virus scanner reports a specific virus by name, do not start the file and let me know.

## How to use it

1. Download `EasyAmigaHDF_27-01-b11.zip` from the [Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest) and unpack it into its own folder. The tool puts its files there.
2. Start `EasyAmigaHDF.exe` and confirm the Windows messages [as shown above](#windows-warns-on-first-start).
3. Set model, processor and Kickstart at the top. If the Amiga has an accelerator, its processor counts. For a PiStorm choose "PiStorm with Emu68".
4. At "ADF disks" choose the folder with your disks. Subfolders are searched too, file names don't matter. Missing disks are shown in red, "List ..." shows all of them.
5. Tick the programs on the right. Move the mouse over a program to read what it is for. For WHDLoad choose the folder with your Kickstarts.
6. Choose the size. "4 GB" makes an HDF that fits on a 4 GB card. DH0 gets Workbench, the rest becomes DH1 with the name Work. Below that you see roughly how much space Workbench, games, tools and your own files need. Green means it fits. If it is red, click "Best fit" and the tool picks the smallest card that fits.
7. With a PiStorm: enter WLAN and network drive in the tab "Config".
8. With games or demos: choose the folders in the tab "GAMES" and mark your favourites.
9. Choose where to save it and click "Create HDF". The first time takes longer because the tool downloads the programs.
10. [Write](#writing-the-card) the HDF to the card, or [copy](#on-nanomig) it as a file for NanoMig.

![Finished HDF](bilder/ethdf_02_fertig.png)

*Done. The text window at the bottom right shows what the tool did.*

### Writing the card

For an original Amiga the HDF is written block by block to a CF or SD card. If you copy it as a file, the Amiga will not find it.

1. Put the card into the card reader.
2. Click "Write to card ...". Windows asks for administrator rights, it does not work without them.
3. Select the card in the list. Size, drive letter and name help you to recognise it. USB sticks are listed too, so unplug what you don't need.
4. Click "Write card" and read the question carefully.
5. The tool writes the card, compares it and can eject it. If Windows asks to format the card, click "Cancel".
6. Connect the card to the IDE port of the Amiga with the adapter and switch it on.

> Warning: Writing erases everything on the card.

The Amiga 600 and 1200 have an IDE port. The Amiga 500 needs an expansion or an accelerator it can boot from.

![SD adapter on the internal IDE port](bilder/foto_7_a1200_ide.jpg)

*My Amiga 1200: the SD adapter is plugged straight into the internal IDE port.*

![ACA1234 with CF card in the Amiga 1200](bilder/foto_6_aca1234.jpg)

*Amiga 1200 with an ACA1234 and a 68030. The accelerator has its own slot for the CF card, and the Amiga boots from that too.*

### On NanoMig

Set the model to "NanoMig" and copy the finished `dh0.hdf` to the root of the SD card. NanoMig picks up this name by itself. If you use another name, select it in the menu (F12) at "Harddisk DH0".

Format the SD card with exFAT. FAT32 cannot hold files of 4 GB or more.

### Older Kickstarts

With Kickstart 3.1 or 3.2 the Amiga loads newer parts from the hard disk when you switch it on and reboots once. The module disk for your model must be in the ADF folder for this: `ModulesA500_3.2.3`, `ModulesA600_3.2.3` or `ModulesA1200_3.2.3`. The top right of the window shows if it is there. With Kickstart 3.1 the limit is 8000 MB, and 4000 MB for DH0.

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
- CPU libraries by Thomas Richter for 68030, 68040 and 68060
- can also be created empty, just partitioned and formatted

## PiStorm: the SD card with Emu68

![Tab EMU68 accelerator](bilder/ethdf_39_en_emu68.png)

The PiStorm works as an accelerator here. The SD card in the Raspberry Pi gets Emu68 and your Kickstart, and the Amiga boots from the CF card on its own IDE port.

1. Choose your PiStorm in the tab "EMU68 accelerator". A card for the PiStorm32-lite does not work in the small PiStorm and vice versa.
2. Choose the Emu68 version. My Amiga 600 with Pi Zero 2 W runs with 1.0.7. With 26.0 some libraries could not be opened there.
3. Choose your Kickstart file, 3.2.3 for your model is best.
4. If you have a Framethrower, switch it on here. It sends the normal Amiga picture to HDMI through the Raspberry Pi.
5. Insert the SD card, click "Search again", select the card and click "Create SD card". This erases everything on the card.

The card works in Raspberry Pi Zero 2 W, 3 and 4. There is a separate entry for a Pi 5 on the PiStorm32-lite.

### Picasso96 and SD card

Both are in the tab "Config". With Picasso96, programs can run in high resolution on the HDMI port of the Raspberry Pi. Workbench stays on the Amiga monitor unless you switch it to HDMI.

With "Access to the SD card (FAT32)" the Amiga sees the SD card in the Raspberry Pi as the drive EMU68, so you can move files from the PC. If it does not appear, choose SDPI3 in the menu Hilfsmittel (Tools if you use ToolsDaemon).

## WLAN and network drive

![Tab Config](bilder/ethdf_34_en_config.png)

This needs a PiStorm and a Raspberry Pi with WLAN (Zero 2 W, 3, 4).

Tick WLAN, enter name and password and choose the TCP/IP stack:

| Stack | |
|---|---|
| AmiTCP_NG | free, connects by itself at startup |
| Roadshow Demo | runs for 15 minutes, then you have to reboot |
| Roadshow (bought) | choose the folder with your file, connects by itself at startup |

The router needs WPA2 with AES, preferably on 2.4 GHz. Mixed WPA/WPA2 mode does not work. If nothing helps, try a guest network with 2.4 GHz and WPA2 only.

![Network menu](bilder/ethdf_13_network.png)

*Verbinden (connect), Trennen (disconnect) and Status are in the "Network" menu. "Verbinden" and "Status" show the IP address. The windows close by themselves after a few seconds.*

![Ping on the Amiga 600](bilder/foto_1_ping.jpg)

*My Amiga 600 with PiStorm on the internet.*

For the network drive, share a folder on your PC or NAS and enter address, share, user and password. On the Amiga choose Network, Netzlaufwerk, and the folder appears on Workbench. The user needs a password, the Windows PIN does not work.

> The Amiga disk does not contain your passwords, but it does contain the keys made from them. They are enough to get into your WLAN and the share, so don't pass the card or the HDF on.

"SyncTime" in the same menu sets the clock over the internet (German time zone).

### IBrowse

![IBrowse on the Amiga 600](bilder/foto_3_ibrowse.jpg)

*IBrowse 3.1 on the Amiga 600.*

Tick IBrowse in the first tab. MUI, AmiSSL 6 for https pages and OpenURL are added. Without a key IBrowse runs as a demo and quits after 30 minutes. If you bought it, choose your file `IBrowse3Key` at "IBrowse-Key".

## Games

![Tab GAMES](bilder/ethdf_35_en_games.png)

*The games and demos in the pictures are empty test folders. The tool does not come with any.*

Choose the folder with your WHDLoad games. The tool unpacks archives (LHA, LZX, ZIP) and copies ready game folders. Everything goes to `Work:Games`.

With "Drawers 0-9 and A to Z" ticked, every game is in the drawer with its first letter, Dune for example in `Work:Games/D/Dune`. Folders starting with `_` and folders with different games stay as they are. A folder with several versions of the same game, for example Xenon2 on one and on two disks, goes to its letter as a whole. Nothing changes on the PC.

Games in German have a flag next to the star. The tool finds them by the database, by the archive name or because they are in a folder `_Deutsch`. You can also mark them yourself with the button "German".

Title, genre, year and number of players come from the [WHDLoad database by MrV2K](https://github.com/MrV2K/WHDLoad-Database). Red means not recognised, orange means found by a similar name. If an orange game is right, select it and click "Correct". Double-click a game to search the database yourself or to enter everything by hand.

![iGame](bilder/ethdf_07_igame.png)

*The list is ready when you start iGame for the first time.*

Untick "Games on card" in the first tab to leave out games and demos. The folders stay set.

To add games later, use [EasyAddGames](#adding-games-later-with-easyaddgames).

### Games you bought

![Filter Gekauft](bilder/ethdf_32_gekauft.png)

*The filter "Bought" shows only the games you bought.*

Select games in the list and click "Bought". The tool stores today's date. Click the column "Bought" to sort by it, newest first. This is kept in `Spiele.ini` and stays on the PC.

### Demos

The tab "GAMES" has a second folder for demos ("Folder with demos"). Its contents go to `Work:Demos`. With a single partition, both drawers are in `FrankyByte` on the Workbench partition.

Two kinds work:

- Demos for WHDLoad. Title and year come from the same database as the games.
- Demos that simply start as a program. The list then says "starts without WHDLoad". If a drawer holds several programs, the tool takes those with an icon. If none has an icon, it takes the program with the same name as the drawer.

Disk images (ADF, DMS) are copied too, but the tool cannot start them.

In iGame you find demos under the genre "Demo", in AGLaunch on their own page.

### Favourites

![Favourites in the tab GAMES](bilder/ethdf_20_games_favoriten.png)

*Tick "Favourites" to show only these.*

1. In the tab "GAMES", click a game or demo in the list. Use Ctrl or Shift to select several.
2. Click "Favourite" or press the space bar. A star appears in front. Do it again to remove it.
3. Create the HDF. The favourites are then set on the Amiga.

The tool stores favourites in `Spiele.ini` next to the EXE. They are part of the backup too.

![Favourites in iGame](bilder/ethdf_18_igame_favoriten.png)

*In iGame, click the small symbol at the top left until it says "Favoriten".*

### AGLaunch

AGLaunch is part of [ClassicWB](#classicwb) and was made by Zetr0. It is a page with buttons, one click starts the game. You find it in the "Games" menu and under "RUN".

![The Games menu in ClassicWB](bilder/ethdf_19_menu_games.png)

*With ClassicWB LITE you can choose between iGame and AGLaunch. With 68K there is only AGLaunch.*

![The first page of AGLaunch](bilder/ethdf_15_aglaunch.png)

*The first page. Your favourites are at the bottom and start with one click.*

The original list only fits one particular collection with fixed folder names. If you choose a folder in the tab "GAMES", the tool writes the list again. It then holds only your games, with title, genre and year. Letters without games have no button.

![A page with games](bilder/ethdf_16_aglaunch_buchstabe.png)

*Games starting with A. "Inhalt" (contents) takes you back to the first page.*

![The page with the demos](bilder/ethdf_17_aglaunch_demos.png)

*Demos have their own page.*

If a game has an icon, AGLaunch starts it from there, so the settings in the icon apply. Without an icon it starts WHDLoad directly.

AGLaunch does not look for new games. [EasyAddGames](#adding-games-later-with-easyaddgames) adds them for you.

If you work in the Shell: `A-Games:` points to `Work:Games` and `A-Demos:` to `Work:Demos`. The ClassicWB drawers `SYS:Games` and `SYS:Demos` are added behind them, so the examples in there still work.

> I tested AGLaunch, demos and favourites in an emulator, with ClassicWB LITE and 68K. EasyAddGames also ran on the real Amiga.

### Kickstarts for WHDLoad

Many WHDLoad games need an old Kickstart as a file. The tool recognises your ROMs by their content, gives them the right name and puts them into `DEVS:Kickstarts`. It knows 1.2, 1.3, 2.04, 3.0 and 3.1. Encrypted ROMs from Amiga Forever work too if the file `rom.key` is next to them.

### Quit key and saved games

![WHDPrefs on the Amiga](bilder/ethdf_14_whdprefs.png)

*WHDPrefs, called "WHDLoad Prefs" in the "Games" menu.*

The quit key ends a running game. You can choose F8, F10, ESC, Help, * and PrtSc. On the Amiga, * and PrtSc are the same key on the numeric keypad, which the Amiga 600 does not have. Use one of the others there.

Saved games go to `DH1:WHDSaves`, separate from the games. You can replace games and keep your saves.

Set both on the PC in the tab "GAMES" and change them later on the Amiga with WHDPrefs. I made this program for the tool, the source code is [here](quellcode/amiga).

### WHDLoadWrapper and EmuControl

Some games only run on the PiStorm if Emu68 is set up differently. WHDLoadWrapper does this before each game, using a list. If a game does not start with it, switch it off in the Shell with `Copy C:WHDLoad.ori C:WHDLoad` and on again with `Copy C:WHDLoadWrapper C:WHDLoad`.

EmuControl is for slowing down by hand, for games from floppy disk for example. It adds three steps to the menu: Tempo normal, Tempo gebremst (slower) and Tempo langsam (slowest). Emu68 has no setting in MHz. Only use these when the Amiga runs with Emu68, otherwise it crashes.

![WHDLoad on the Amiga 600](bilder/foto_2_whdload.jpg)

*WHDLoad on the Amiga 600.*

## Downloading games from itch.io

New Amiga games keep coming out on itch.io. The tab "itch.io" brings them into the tool:

1. Click "Log in ...". Your browser opens, where you log in to itch.io and click "Authorize EasyAmigaHDF". The tool never sees your password.
2. Choose the collection at the top. If one has "Amiga" in its name, the tool takes it by itself.
3. Tick the games. You can download what is free or what you own. Grey ones have to be bought on itch.io first.
4. Click "Download ...". The tool shows all files and suggests the ones for hard disk. It goes by the file name, so have a quick look.
5. The games are then in the tab "ADD NEW Games".

![Choosing the files](bilder/ethdf_48_en_itch_files.png)

*Floppy image, CD version and manual are not ticked.*

Green entries were added to the collection in the last 14 days. "New version available" means the developer has replaced or added a file since your download.

The access key is stored encrypted on your PC. "Log out" also makes it invalid on itch.io. The tool cannot buy or change anything there.

In detail with all pictures: [Getting Amiga games from itch.io](https://easyamigahdf.frankybyte.de/itch-io.html)

## Adding games later with EasyAddGames

If you get new games, you do not have to create the disk again. EasyAmigaHDF prepares the games on the PC and puts them into an LHA file. EasyAddGames is the other half on the Amiga: it reads the package, copies the games to `Work:Games` and adds them to iGame, AGLaunch and, with ClassicWB, the "RUN" menu.

The work is split because the PC does the heavy part quickly. It recognises the games, gets title, genre and year from the database and unpacks the archives. Everything in the package is ready, so the Amiga only has to copy and check.

The page [New games on a finished disk](https://easyamigahdf.frankybyte.de/add-new-games.html) explains everything in more detail: where each game goes on the Amiga and what "Bought" is for.

### What works and what does not

| | |
|---|---|
| WHDLoad games as LHA, LZX, ZIP or folder | works |
| Games that simply start as a program, from itch.io for example | works |
| Floppy images only (ADF) | does not work, they do not start from hard disk |
| An archive inside another archive | unpack it on the PC first |

### On the PC: making the package

![Tab ADD NEW Games](bilder/ethdf_36_en_add_new_games.png)

*The tab "ADD NEW Games". "Mega Jumper" and "Pixel Run" are made-up test games.*

1. In the tab "ADD NEW Games" click "Folder ..." or "Archives ...", or drag the files into the window. You can do this several times, everything goes into the same list.
2. Set the check marks. Ticked games are included. Red entries do not work, the reason is in the column "Details".
3. Check the details. Double-click a game to change title, genre, year and number of players.
4. If you like, click "Favourite" and "Bought" for the selected rows. Favourites are marked as favourites on the Amiga straight away. "Bought" stores today's date and is only for you on the PC.
5. Choose the subfolder. `_Gekaufte Games` (bought games) is suggested. The drawer on the Amiga gets the same name. Leave the field empty and the games go to their letter in `Work:Games`. On older disks without letters they are put directly there.
6. Click "Export as LHA ..." and save the package.

![Assigning a game](bilder/ethdf_37_en_assign.png)

*Double-click a game: take the details from the database at the top or enter them below. The link opens your itch.io collection.*

![The package is ready](bilder/ethdf_38_en_export.png)

*The package is ready. Your original files stay where they are.*

The button "Copy to the games folder" is for next time: it puts the games into your folder from the tab "GAMES". When you create a new HDF later, they are included. Anything already there is left alone.

### Getting the package to the Amiga

You need one of these:

- a CF card in the PCMCIA slot of an Amiga 600 or 1200, see [CF card](#cf-card-in-the-pcmcia-slot)
- the network drive if your Amiga has a PiStorm, see [WLAN and network drive](#wlan-and-network-drive)
- the SD card in the Raspberry Pi, see [Picasso96 and SD card](#picasso96-and-sd-card)

You do not have to unpack the package.

### On the Amiga: reading it in

1. Quit iGame if it is running. Otherwise it overwrites the new list when it closes.
2. Start EasyAddGames. It is in the "Games" menu, the program is in `Programs/EasyAddGames`.
3. Click "..." next to "Neue Spiele in" (new games in). "Laufw." (drives) takes you to the CF card or the network drive. Double-click the package.

![Choosing the package on the CF card](bilder/ethdf_24_eag_datei.png)

4. Check the list. "neu" means the game will be copied. "schon da" means it is already on the disk and in the list. "nur eintragen" means it is on the disk but missing from the list. Click a row to set or remove the cross.

![The games in the package](bilder/ethdf_25_eag_liste.png)

5. Click "Kopieren und eintragen" (copy and add). The program first checks whether there is enough space. Then it copies and compares the checksum of every file. Esc cancels.

![Copying](bilder/ethdf_26_eag_kopieren.png)

![Done](bilder/ethdf_27_eag_fertig.png)

*Done. The games now say "schon da".*

The games are now in iGame with title, genre and year. With ClassicWB they are in AGLaunch and in the "RUN" menu under "Games" too.

![The new games in iGame](bilder/ethdf_28_igame_neue_spiele.png)

*iGame: Bloodwych, Lemmings, Mega Jumper, Pixel Run and Turrican 3 are new.*

![The new favourite in AGLaunch](bilder/ethdf_29_aglaunch_neue_spiele.png)

*AGLaunch: Pixel Run was marked as a favourite on the PC and is on the first page right away.*

### Good to know

- If a file in the package is damaged, EasyAddGames deletes the incomplete game and tells you. The same happens when you cancel.
- It does not touch games that are already there.
- Only games with an icon are added to the "RUN" menu. New favourites appear there under "FrankyGames" if there was already a favourite when the disk was created.
- It keeps the old version of every list it changes as `.bak`.
- You can also choose a drawer with unpacked games. Drawers inside it are searched too.
- If games are already in `Work:Games` and only missing from the list, choose the same drawer at the top and at the bottom.
- EasyAddGames runs on a 68000 and Kickstart 2.0 or newer, tested with 3.2.3. On a plain 68000 a 3 MB package takes about two minutes.
- In the Shell: `EasyAddGames VON package.lha [NACH drawer] [ALLE]`

### Do you already have a disk?

New disks include EasyAddGames if you tick WHDLoad and either iGame or ClassicWB. For a disk made with an older version there is `EasyAddGames_1.3.zip` in the [Releases](https://github.com/FrankyByte/EasyAmigaHDF/releases/latest). Copy the drawer `EasyAddGames` with all its files to `SYS:Programs`. `Spiele.db` holds the titles and genres and has to stay next to the program.

The source code is [here](quellcode/eag).

## CF card in the PCMCIA slot

The Amiga 600 and 1200 have a slot for PCMCIA cards on the left. With an adapter it takes a CF card, even while the Amiga is running. This lets you move files between PC and Amiga. This is a second card, not the one the Amiga boots from.

![A CF card on Workbench](bilder/ethdf_30_cf_karte.png)

*The card appears on Workbench, here with a package for EasyAddGames.*

1. Leave "CF card PCMCIA" ticked in the first tab. It is already ticked for the Amiga 600 and 1200.
2. Format the card on the PC with FAT32 or FAT16 and copy your files to it.
3. Put the card with its adapter into the Amiga. It appears under its name, in the Shell the drive is `CF0:`.

The tool installs the driver `compactflash.device` 3.0 and the file system fat95. You can read and write the card.

If it does not appear, take it out and put it in again. Then start `Programs/CF-Karte/CF-Info`. It shows what the driver knows about the card or tells you that it finds none.

![CF-Info](bilder/ethdf_31_cf_info.png)

- The adapter must support 16 bit. CardBus-only adapters do not work.
- If the Amiga has more than 4 MB of Zorro II memory, an 8 MB card for example, the slot is blocked. The memory then uses the same addresses.
- On a PiStorm this memory is off by default. If you have `z2_ram_size=8` in the `cmdline.txt` of Emu68 1.0.7, change it to 4.

## ClassicWB

At "Workbench" you can also choose [ClassicWB](https://classicwb.abime.net). It is a ready-made Workbench setup by Bloodwych with a dock, its own icons and many programs. Your AmigaOS 3.2.3 is still underneath.

![ClassicWB LITE with the Network menu](bilder/ethdf_08_classicwb.png)

*ClassicWB LITE with the "Network" menu. iGame and AGLaunch are in the "Games" menu.*

| | ClassicWB LITE | ClassicWB 68K |
|---|---|---|
| Processor | 68020 | 68000 is enough |
| Colours | 16 | 8 |
| already included | AGLaunch, Directory Opus, LhA, SysInfo, ToolsDaemon, MUI | AGLaunch, Directory Opus, LhA, SysInfo, ToolsDaemon |
| games list | iGame or AGLaunch | AGLaunch |
| does not work | GoVD, NoClick | GoVD, NoClick, iGame |
| optional | WHDLoad, CopyIcon, iGame, IBrowse | WHDLoad, CopyIcon, MUI, IBrowse |

Included programs ("included") and those that do not work ("not possible") are greyed out and cannot be ticked. Switch back to "normal" and your old check marks return.

LITE also runs on an Amiga 1200 without extra memory. On an Amiga 600 with Kickstart 3.1, 68K needs at least 1 MB on top of the 2 MB chip RAM. DH0 must be at least 150 MB, and the tool downloads about 20 MB the first time.

The AmigaOS menus and the keyboard stay German, the programs and menus of ClassicWB are in English. The tool updates ToolsDaemon to version 2.2 and moves MagicMenu to `Storage/WBStartup`. Otherwise nothing starts from the menus under AmigaOS 3.2.

### View and RUN menu

Choose the view in the tab "Config". "Classic" keeps all icons as ClassicWB brings them. With "Minimal" only the drives are on the screen, with Games and Demos on the right, and the rest is in the drawers. This works without a PiStorm too.

Games and Demos on the screen open your own games on Work. They are in the "RUN" menu as well: "Games" and "Demos" list all of them, "FrankyGames" lists your favourites. Games without an icon are missing in this menu, but they are in AGLaunch.

![A drawer in ClassicWB](bilder/ethdf_09_classicwb_schublade.png)

*The dock at the bottom opens the drawers for games, demos and programs.*

## The programs

Tick what you want, the tool does the rest. Anything a program needs is added automatically. The archives are kept in the folder `Pakete` next to the EXE, so the next time it works without internet.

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
| NoClick | stops the empty floppy drive from clicking, original Amigas only | `C:` |
| CF-Karte PCMCIA | reads and writes a CF card in the PCMCIA slot, Amiga 600 and 1200 only | `Devs/DOSDrivers`, `Programs/CF-Karte` |
| EasyAddGames 1.3 | copies new games to the disk and adds them to the lists, comes with WHDLoad and iGame or ClassicWB | `Programs/EasyAddGames` |
| IBrowse 3.1 | web browser, needs a 68020 and a network | `Programs/IBrowse` |

> NoClick: If the drive still clicks, create the HDF without NoClick. Otherwise the drive can be damaged.

![Workbench with the Tools menu](bilder/ethdf_03_workbench.png)

*With ToolsDaemon you get the menus Tools, Network, Games and Prefs. They only show what you installed. Without ToolsDaemon the entries are in Hilfsmittel, Network and Games.*

![Workbench with GlowIcons](bilder/ethdf_04_glowicons.png)

*With GlowIcons and 16 colours, GoVD is at the bottom. Looks nicer, but is slower.*

![Directory Opus on Workbench](bilder/ethdf_05_directory_opus.png)

*Directory Opus. If the site with 4.17pre21 cannot be reached, you get 4.16 from Aminet.*

AGA-STORM is visible in the tool but switched off. On my Amiga 600 libraries were missing after installing it.

## Your own files

The content of the "Folder for Work" goes to `Work:FrankyByte` on the Amiga. With a single partition the drawer is on the Workbench partition. LHA archives are copied but not unpacked.

The tools folder is for your own programs that are not in the list, as LHA, LZX or a ready program folder. They go to the drawer `Tools` on Work. If a program needs more than its drawer, run its installer on the Amiga.

## Backup and profiles

Type a name at "Profile" and click "Save". The profile remembers machine, folders, sizes and check marks. Select it from the list to load it. Profiles are stored in `Profile.ini` next to the EXE.

When you close the tool, it backs up your profiles, game assignments and favourites if something has changed. One copy goes to `%APPDATA%\EasyAmigaHDF\Sicherung`, one to the folder `Sicherung` next to the EXE.

To update, unpack the new version into a new folder. On the first start it offers you the latest backup. If you come from 1.5 or older, click "Backup ...", then "From old folder ..." and choose the folder with the old EXE. This also copies the archives you already downloaded.

### Changing download addresses

If a program moves to another address, "Addresses ..." opens the file `Downloads.ini`. Enter the new address and click "Reload". The address must point directly to the archive. If you delete the file, the tool creates it again with the original addresses.

## Language and keyboard

![Locale preferences in German](bilder/ethdf_06_deutsch.png)

*Language, country and time zone are set to German.*

The Amiga screenshots are from an emulator, the photos show my own Amigas.

## If something goes wrong

- "Missing disks": "List ..." shows which ones. Copy them into the folder and click "Reload".
- A program "could not be downloaded": Download the archive in your browser and put it into the folder `Pakete` under the name shown, or remove the check mark. Aminet is slow at times, so a second try often helps.
- The card is not in the list: The window below it tells you why.
- The Amiga does not find the disk: The HDF has to be written with "Write to card". With a PiStorm the Kickstart on the SD card must match the model too, otherwise the IDE driver is missing.
- "Cannot open mathieeedoubbas.library" at startup with a PiStorm: Create the SD card again with Emu68 1.0.7.
- The Amiga says "Required V47+ ROM modules not found": The module disk was missing. Add it and create the HDF again.
- Directory Opus says "Need a 68020 or higher CPU": The Amiga has a 68000. On the Tang, use the Amiga 1200 core.
- WLAN does not connect: Check name and password, then the router (WPA2 with AES, 2.4 GHz).
- Y and Z are swapped: type `EasyKeymap` in the Shell. The program sets the keymap and shows what was active before.
- Network drive says LOGON_FAILURE: User or password is wrong. BAD_NETWORK_NAME means the share does not exist.
- WHDLoad does not find a Kickstart: Check that it is listed below "Kickstarts" in the tool.
- A game is missing in AGLaunch: Add new games with EasyAddGames.
- EasyAddGames says "Das Paket ist beschädigt" (package damaged): Copy the package from the PC again.
- EasyAddGames says "Das ist kein Paket von EasyAmigaHDF" (not a package): Turn the ordinary LHA archive into a package in the tab "ADD NEW Games" first.
- The CF card does not appear: Insert it again, then start `Programs/CF-Karte/CF-Info`. The card must be formatted with FAT32 or FAT16.
- A demo is missing in the list: Its drawer holds several programs and none has an icon. Give the drawer the name of the program that should start.
- ClassicWB says "Datenträger RAM Disk ist voll" (RAM disk full): The Amiga does not have enough memory. Use the normal Workbench or add memory.

I have not tested more than 8 GB on real hardware yet. A 30 GB HDF worked in the emulator.

The tool cannot change an existing HDF, it always creates a new one. Back up what you saved on the old one first.

## Source code

The source code is in the folder [quellcode](quellcode) under the [MIT license](LICENSE). The licenses of the libraries are in [LIZENZEN.txt](LIZENZEN.txt). The Amiga programs are not part of the download, the tool gets them from their own sites. The terms of their authors apply.

## Thanks

To Henrik Nørfjand Stengaard for the Hst libraries, without them this tool would not exist. To Michiel Pelt and Toni Wilen for PFS3, to Till Harbaum for NanoMig, to Bloodwych for ClassicWB, to Zetr0 for AGLaunch, to MrV2K for the WHDLoad database, to Michal Schulz for Emu68, to Torsten Jager, Paul Carter and Jaroslav Pulchart for fat95 and the CF driver, and to the authors of the Amiga programs. The idea came from the Amiga Imager for the Mac by Thomas Luebker. The checksums, the order of the disks and part of the package list come from there and from Emu68 Hatcher by rootrootde. Programmed with the help of alien intelligence.

AmigaOS is software by Hyperion Entertainment. This project is not connected to Hyperion.
