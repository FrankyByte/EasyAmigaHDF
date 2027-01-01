cd "$(dirname "$0")"; . ./env.sh
[ -d lib ] || unzip -q lib.zip
csc -target:winexe -platform:anycpu -out:EasyAmigaHDF.exe -win32icon:src/icon.ico -win32manifest:src/app.manifest -main:EasyAmigaHdf.Program \
 -res:pfs3aio,pfs3aio -res:amiga/WHDPrefs,WHDPrefs -res:amiga/WHDPrefs.info,WHDPrefs.info -res:eag/EasyAddGames,EasyAddGames -res:keymap/EasyKeymap,EasyKeymap -res:eag/EasyAddGames.info,EasyAddGames.info -res:src/hilfe.txt,hilfe.txt -res:src/hilfe_en.txt,hilfe_en.txt -res:src/hilfe_nds.txt,hilfe_nds.txt -res:src/sprachen.txt,sprachen.txt -res:src/FrankyByte.info,FrankyByte.info -res:src/Netz.info,Netz.info -res:src/Uhr.info,Uhr.info -res:src/NetzAus.info,NetzAus.info src/*.cs $(find lib -name "*.cs") | grep -v "CS0649\|CS9236"
