cd "$(dirname "$0")"
m68k-linux-gnu-gcc -m68000 -mstrict-align -fno-store-merging -Os -Wall -Wno-misleading-indentation -fomit-frame-pointer -ffreestanding -fno-pic -fno-pie -fno-stack-protector -fno-toplevel-reorder -finput-charset=UTF-8 -c EasyAddGames.c -o /tmp/eag.o &&
m68k-linux-gnu-ld -q -T link.ld --no-warn-rwx-segments -e _start /tmp/eag.o -o /tmp/eag.elf && python3 elf2hunk.py /tmp/eag.elf EasyAddGames
