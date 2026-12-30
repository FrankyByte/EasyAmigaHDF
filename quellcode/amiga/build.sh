cd "$(dirname "$0")"
m68k-linux-gnu-gcc -m68000 -Os -Wall -Wno-misleading-indentation -fomit-frame-pointer -ffreestanding -fno-pic -fno-pie -fno-stack-protector -fno-toplevel-reorder -finput-charset=UTF-8 -c WHDPrefs.c -o /tmp/w.o &&
m68k-linux-gnu-ld -q -T link.ld --no-warn-rwx-segments -e _start /tmp/w.o -o /tmp/w.elf && python3 elf2hunk.py /tmp/w.elf WHDPrefs
