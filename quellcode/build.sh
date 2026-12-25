cd "$(dirname "$0")"; . ./env.sh
[ -d lib ] || unzip -q lib.zip
csc -target:winexe -platform:anycpu -out:EasyAmigaHDF.exe -win32icon:src/icon.ico -win32manifest:src/app.manifest -main:EasyAmigaHdf.Program \
 -res:pfs3aio,pfs3aio -res:src/hilfe.txt,hilfe.txt -res:src/FrankyByte.info,FrankyByte.info src/*.cs $(find lib -name "*.cs") | grep -v "CS0649\|CS9236"
