SECTIONS { .text 0 : { *start*(.text) *(.text .text.* .rodata .rodata.* .data .data.* .bss .bss.* COMMON) . = ALIGN(4); } /DISCARD/ : { *(.comment .note* .eh_frame*) } }
