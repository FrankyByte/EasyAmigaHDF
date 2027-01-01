/* EasyKeymap: stellt die Tastaturbelegung ein, die in den Voreinstellungen steht.
   Liest ENV:Sys/input.prefs, sonst ENVARC:, l\344dt KEYMAPS:<Name> und macht sie zur Vorgabe f\374r alle Programme.
   Steht dort nichts Brauchbares, gilt "d". In der Shell zeigt es, was vorher galt und was jetzt gilt.
   Aufruf: EasyKeymap [Sekunden], wartet vorher so lange.
   Teil von EasyAmigaHDF by FrankyByte, MIT-Lizenz. L\344uft ab 68000 und Kickstart 2.0. */
typedef unsigned long ULONG; typedef long LONG; typedef unsigned short UWORD; typedef unsigned char UBYTE; typedef char *STR; typedef void *APTR;
static APTR Sys, Dos, Key;
__asm__(".text\n.globl _start\n_start: movem.l %d2-%d7/%a2-%a6,-(%sp)\n jsr main_\n movem.l (%sp)+,%d2-%d7/%a2-%a6\n rts\n"
"call: movem.l %d2-%d3/%a2-%a3/%a5-%a6,-(%sp)\n movea.l 28(%sp),%a6\n move.l 32(%sp),%d0\n lea (%a6,%d0.l),%a5\n movea.l 36(%sp),%a3\n movem.l (%a3),%d0-%d3/%a0-%a3\n jsr (%a5)\n movem.l (%sp)+,%d2-%d3/%a2-%a3/%a5-%a6\n rts\n");
extern ULONG call(APTR base, LONG lvo, ULONG *regs);
static ULONG C(APTR b, LONG l, ULONG d0, ULONG d1, ULONG d2, ULONG d3, APTR a0, APTR a1, APTR a2, APTR a3)
{ ULONG r[8]; r[0]=d0; r[1]=d1; r[2]=d2; r[3]=d3; r[4]=(ULONG)a0; r[5]=(ULONG)a1; r[6]=(ULONG)a2; r[7]=(ULONG)a3; return call(b,l,r); }

void *memcpy(void *d, const void *s, ULONG n){ UBYTE *a=d; const UBYTE *b=s; while(n--) *a++=*b++; return d; }
void *memset(void *d, int c, ULONG n){ UBYTE *a=d; while(n--) *a++=c; return d; }
struct Node { struct Node *succ, *pred; UBYTE type, pri; STR name; } __attribute__((packed,aligned(2)));   /* 14 Byte, dahinter kommt die KeyMap */
struct Res { struct Node n; struct Node *head, *tail, *tailpred; UWORD type; } __attribute__((packed,aligned(2)));
#define MAP(n) ((APTR)((UBYTE *)(n) + 14))
#define Forbid() C(Sys,-132,0,0,0,0,0,0,0,0)
#define Permit() C(Sys,-138,0,0,0,0,0,0,0,0)

static void Put(STR s){ C(Dos,-948,0,(ULONG)s,0,0,0,0,0,0); }
static int Same(const char *a, const char *b){ while(*a && *a==*b){ a++; b++; } return *a==*b; }

/* Name der Belegung aus der Datei. IFF PREF, Teil INPT: kurzer Name ab 0, langer ab 48 */
static int Prefs(STR file, STR name)
{
    static UBYTE b[256]; LONG n, p, k, len; UBYTE *q; APTR f = (APTR)C(Dos,-30,0,(ULONG)file,1005,0,0,0,0,0);
    if(!f) return 0;
    n = (LONG)C(Dos,-42,0,(ULONG)f,(ULONG)b,256,0,0,0,0); C(Dos,-36,0,(ULONG)f,0,0,0,0,0,0);
    for(p=12; p+8<=n; p+=8+len+(len&1))
    {
        len = ((LONG)b[p+4]<<24)|((LONG)b[p+5]<<16)|((LONG)b[p+6]<<8)|b[p+7]; if(len<0 || len>n) return 0;
        if(b[p]!='I'||b[p+1]!='N'||b[p+2]!='P'||b[p+3]!='T') continue;
        q = b+p+8; if(len<16 || p+8+len>n) return 0;
        if(len>=112 && q[48]>' ') q += 48;
        for(k=0;k<15 && q[k]>' ' && q[k]!=':' && q[k]!='/';k++) name[k]=q[k];
        name[k]=0; return k>0;
    }
    return 0;
}

static struct Node *Find(struct Res *r, STR name){ struct Node *n; for(n=r->head;n->succ;n=n->succ) if(n->name && Same(n->name,name)) return n; return 0; }

LONG main_(void)
{
    static char name[16], path[32], old[32]; struct Res *r; struct Node *n; APTR now; STR a; LONG s=0, i, from=1, rc=0; ULONG seg, win; UBYTE *me;
    Sys = *(APTR volatile *)4;
    if(!(Dos=(APTR)C(Sys,-552,37,0,0,0,0,(APTR)"dos.library",0,0))) return 20;
    me=(UBYTE *)C(Sys,-294,0,0,0,0,0,0,0,0); win=*(ULONG *)(me+184); *(ULONG *)(me+184)=(ULONG)-1;   /* keine Fragen nach fehlenden Laufwerken */
    a = (STR)C(Dos,-534,0,0,0,0,0,0,0,0); if(a) while(*a>='0'&&*a<='9') s = (s<<3)+(s<<1)+*a++-'0';
    if(s>60) s=60;
    for(i=0;i<s;i++) C(Dos,-198,0,50,0,0,0,0,0,0);
    Key=(APTR)C(Sys,-552,37,0,0,0,0,(APTR)"keymap.library",0,0); r=(struct Res *)C(Sys,-498,0,0,0,0,0,(APTR)"keymap.resource",0,0);
    if(!Key||!r){ Put("EasyKeymap: keymap.library fehlt\n"); rc=20; goto end; }
    if(!Prefs("ENV:Sys/input.prefs",name)){ from=2; if(!Prefs("ENVARC:Sys/input.prefs",name)){ from=0; name[0]='d'; name[1]=0; } }

    now=(APTR)C(Key,-36,0,0,0,0,0,0,0,0);
    Forbid(); for(n=r->head;n->succ;n=n->succ) if(MAP(n)==now && n->name){ for(i=0;i<31&&n->name[i];i++) old[i]=n->name[i]; old[i]=0; }
    n=Find(r,name); Permit();
    if(!n)
    {
        for(i=0;i<8;i++) path[i]="KEYMAPS:"[i]; for(i=0;i<16;i++) path[8+i]=name[i];
        seg=C(Dos,-150,0,(ULONG)path,0,0,0,0,0,0);
        if(!seg){ memcpy(path,"DEVS:Keymaps/",13); for(i=0;i<16;i++) path[13+i]=name[i]; seg=C(Dos,-150,0,(ULONG)path,0,0,0,0,0,0); }
        if(!seg){ Put("EasyKeymap: nicht gefunden: "); Put(path); Put("\n"); rc=10; goto end; }
        Forbid(); n=(struct Node *)((seg<<2)+4); C(Sys,-246,0,0,0,0,&r->head,n,0,0); Permit();   /* bleibt im Speicher, wie bei IPrefs */
    }
    if(MAP(n)!=now) C(Key,-30,0,0,0,0,MAP(n),0,0,0);
    Put("Tastatur jetzt: "); Put(name); Put(", vorher: "); Put(old[0]?old:(STR)"unbekannt");
    Put(from==1?(STR)" (aus ENV:)\n":from==2?(STR)" (aus ENVARC:)\n":(STR)" (keine Voreinstellung gefunden)\n");
end:
    *(ULONG *)(me+184)=win;
    if(Key) C(Sys,-414,0,0,0,0,0,Key,0,0);
    C(Sys,-414,0,0,0,0,0,Dos,0,0); return rc;
}
