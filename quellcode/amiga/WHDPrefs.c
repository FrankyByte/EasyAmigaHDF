/* WHDPrefs: stellt QuitKey und SavePath in S:WHDLoad.prefs ein. Teil von EasyAmigaHDF by FrankyByte, MIT-Lizenz.
   Gebaut mit m68k-linux-gnu-gcc, elf2hunk.py macht daraus ein Amiga-Programm. Braucht Kickstart 2.0. */
typedef unsigned long ULONG; typedef long LONG; typedef unsigned short UWORD; typedef short WORD; typedef unsigned char UBYTE; typedef char *STR; typedef void *APTR;

static APTR Sys, Dos, Int, Gad;

__asm__(".text\n.globl _start\n_start: movem.l %d2-%d7/%a2-%a6,-(%sp)\n jsr main_\n movem.l (%sp)+,%d2-%d7/%a2-%a6\n rts\n"
/* ULONG call(APTR base, LONG lvo, ULONG *regs): regs = d0 d1 d2 d3 a0 a1 a2 a3 */
"call: movem.l %d2-%d3/%a2-%a3/%a5-%a6,-(%sp)\n movea.l 28(%sp),%a6\n move.l 32(%sp),%d0\n lea (%a6,%d0.l),%a5\n movea.l 36(%sp),%a3\n movem.l (%a3),%d0-%d3/%a0-%a3\n jsr (%a5)\n movem.l (%sp)+,%d2-%d3/%a2-%a3/%a5-%a6\n rts\n");
extern ULONG call(APTR base, LONG lvo, ULONG *regs);
static ULONG C(APTR b, LONG l, ULONG d0, ULONG d1, ULONG d2, ULONG d3, APTR a0, APTR a1, APTR a2, APTR a3)
{ ULONG r[8]; r[0]=d0; r[1]=d1; r[2]=d2; r[3]=d3; r[4]=(ULONG)a0; r[5]=(ULONG)a1; r[6]=(ULONG)a2; r[7]=(ULONG)a3; return call(b,l,r); }
#define D1(b,l,x) C(b,l,0,(ULONG)(x),0,0,0,0,0,0)
#define D12(b,l,x,y) C(b,l,0,(ULONG)(x),(ULONG)(y),0,0,0,0,0)
#define D123(b,l,x,y,z) C(b,l,0,(ULONG)(x),(ULONG)(y),(ULONG)(z),0,0,0,0)
#define A0(b,l,x) C(b,l,0,0,0,0,(APTR)(x),0,0,0)
#define A1(b,l,x) C(b,l,0,0,0,0,0,(APTR)(x),0,0)
#define A01(b,l,x,y) C(b,l,0,0,0,0,(APTR)(x),(APTR)(y),0,0)
#define OpenLib(n,v) (APTR)C(Sys,-552,v,0,0,0,0,(APTR)(n),0,0)
#define CloseLib(l) A1(Sys,-414,l)
#define Alloc(n) (APTR)C(Sys,-684,n,0x10001,0,0,0,0,0,0)
#define Free(p) A1(Sys,-690,p)

void *memcpy(void *d, const void *s, ULONG n){ UBYTE *a=d; const UBYTE *b=s; while(n--) *a++=*b++; return d; }
void *memset(void *d, int c, ULONG n){ UBYTE *a=d; while(n--) *a++=c; return d; }

struct NewGadget { WORD x,y,w,h; STR text; APTR font; UWORD id; ULONG flags; APTR vi, user; } __attribute__((packed,aligned(2)));
struct TextAttr { STR name; UWORD size; UBYTE style, flags; };
struct Tag { ULONG t; ULONG d; };
struct Easy { ULONG size, flags; STR title, text, gads; };

#define PREFS "S:WHDLoad.prefs"
#define GT 0x80080000
#define WA 0x80000063
enum { G_KEY=1, G_ON, G_PATH, G_DIR, G_SAVE, G_CANCEL };
static const UBYTE codes[6] = { 0, 0x57, 0x59, 0x45, 0x5F, 0x5D };
#define OTHER 6
static char other[24] = "andere Taste ($";
static STR labels[8] = { "wie im Spiel vorgesehen", "F8", "F10", "ESC", "Help", "* oder PrtSc (Ziffernbl.)", 0, 0 };
static LONG key, otherCode; static int on; static char path[200];
static APTR win, gPath, gDir, gOn; static STR buf; static LONG len;

static LONG slen(const char *s){ LONG n=0; while(s[n]) n++; return n; }
static char low(char c){ return c>='A'&&c<='Z' ? c+32 : c; }

static LONG ask(STR text, STR gads, APTR arg)
{ struct Easy e; APTR a[1]; e.size=20; e.flags=0; e.title="WHDLoad"; e.text=text; e.gads=gads; a[0]=arg; return C(Int,-588,0,0,0,0,win,&e,0,a); }

/* Steht in der Zeile die Option? 1: ja, 2: auskommentiert. *val zeigt auf den Wert */
static int is(STR z, STR end, STR opt, STR *val)
{
    int r=1;
    while(z<end && (*z==' '||*z=='\t')) z++;
    if(z<end && *z==';'){ r=2; z++; while(z<end && (*z==' '||*z=='\t')) z++; }
    for(;*opt;opt++,z++) if(z>=end || low(*z)!=low(*opt)) return 0;
    while(z<end && (*z==' '||*z=='\t')) z++;
    if(z>=end || *z!='=') return 0;
    z++; while(z<end && (*z==' '||*z=='\t')) z++;
    *val=z; return r;
}
static STR eol(STR z){ STR e=buf+len; while(z<e && *z!='\n') z++; return z; }

static LONG number(STR z, STR end)
{
    LONG n=0; int hex=0;
    if(z<end && *z=='$'){ hex=1; z++; }
    for(;z<end;z++){ char c=low(*z); int d; if(c>='0'&&c<='9') d=c-'0'; else if(hex&&c>='a'&&c<='f') d=c-'a'+10; else break; n = hex ? (n<<4)+d : (n<<3)+(n<<1)+d; }
    return n;
}

static int load(void)
{
    ULONG f=D12(Dos,-30,PREFS,1005); STR z,e,v; int k=0,p=0;
    len=0; if(f){ len=D123(Dos,-42,f,buf,60000); D1(Dos,-36,f); if(len<0) return 0; }
    for(z=buf; z<buf+len; z=e+1)
    {
        e=eol(z);
        if(!k && is(z,e,"QuitKey",&v)==1){ LONG c=number(v,e); k=1; for(key=1; key<OTHER && codes[key]!=c; key++); if(key==OTHER) otherCode=c; }
        if(!p && is(z,e,"SavePath",&v)==1)
        {
            LONG n=0; while(v<e && *v!=';' && *v!='\r' && n<198) path[n++]=*v++;
            while(n && (path[n-1]==' '||path[n-1]=='\t')) n--;
            path[n]=0; p=1; on = n>0;
        }
    }
    return 1;
}

static LONG hexText(STR o, LONG v){ LONG n=0; int s, z=0; for(s=12;s>=0;s-=4){ int d=(v>>s)&15; if(d||z||s<=4){ o[n++]= d<10?'0'+d:'a'+d-10; z=1; } } o[n]=0; return n; }

static STR put(STR o, const char *s){ while(*s) *o++=*s++; return o; }

/* Eine Zeile der Datei übernehmen oder ersetzen. Alles, was nicht dazugehört, bleibt. */
static STR line(STR o, STR z, STR e, STR opt, STR val, int active, int *done, int *hit)
{
    STR v; int r=is(z,e,opt,&v); *hit=0;
    if(r==1 || (r==2 && !active && val && !*done))
    {
        *hit=1;
        if(val && !*done){ o=put(o,opt); *o++='='; o=put(o,val); *done=1; }
        else { *o++=';'; while(z<e) *o++=*z++; }
    }
    return o;
}

static int save(void)
{
    char hx[12]; STR k=0,p=0,z,e,o,out,v; int ak=0,ap=0,dk=0,dp=0,h; LONG n; ULONG f;
    if(key){ hx[0]='$'; hexText(hx+1, key==OTHER?otherCode:codes[key]); k=hx; }
    if(on) p=path;
    out=Alloc(len+400); if(!out) return 0;
    for(z=buf; z<buf+len; z=e+1){ e=eol(z); if(is(z,e,"QuitKey",&v)==1) ak=1; if(is(z,e,"SavePath",&v)==1) ap=1; }
    for(z=buf,o=out; z<buf+len; z=e+1)
    {
        e=eol(z);
        o=line(o,z,e,"QuitKey",k,ak,&dk,&h); if(!h) o=line(o,z,e,"SavePath",p,ap,&dp,&h);
        if(!h) for(v=z;v<e;) *o++=*v++;
        *o++='\n';
        if(o>out+len+300) break;
    }
    if(k&&!dk){ o=put(o,"QuitKey="); o=put(o,k); *o++='\n'; }
    if(p&&!dp){ o=put(o,"SavePath="); o=put(o,p); *o++='\n'; }
    /* erst daneben schreiben, die alte Datei bleibt als .bak */
    n=o-out; h=0; f=D12(Dos,-30,PREFS ".neu",1006);
    if(f){ h = (LONG)D123(Dos,-48,f,out,n)==n; if(!D1(Dos,-36,f)) h=0; }
    if(h)
    {
        ULONG l=D12(Dos,-84,PREFS,-2);
        if(l){ D1(Dos,-90,l); D1(Dos,-72,PREFS ".bak"); if(!D12(Dos,-78,PREFS,PREFS ".bak")) h=0; }
        if(h && !D12(Dos,-78,PREFS ".neu",PREFS)){ h=0; if(l) D12(Dos,-78,PREFS ".bak",PREFS); }
    }
    if(!h) D1(Dos,-72,PREFS ".neu");
    Free(out); return h;
}

/* Schublade für die Spielstände: da sein muss sie, sonst speichert WHDLoad nichts */
static int drawer(void)
{
    ULONG l=D12(Dos,-84,path,-2); LONG *fib; int r=1;
    if(!l){ l=D1(Dos,-120,path); if(!l){ ask("Die Schublade\n%s\ngibt es nicht und l\344sst sich nicht anlegen.","Ok",path); return 0; } }
    fib=Alloc(260); if(fib){ if(D12(Dos,-102,l,fib) && fib[1]<0) r=0; Free(fib); }
    D1(Dos,-90,l);
    if(!r) ask("%s\nist eine Datei, keine Schublade.","Ok",path);
    return r;
}

static void setPath(void)
{
    struct Tag t[3]; t[0].t=GT+45; t[0].d=(ULONG)path; t[1].t=0x8003000E; t[1].d=!on; t[2].t=0; t[2].d=0;
    C(Gad,-42,0,0,0,0,gPath,win,0,t); t[0].t=0x8003000E; t[0].d=!on; t[1].t=0; C(Gad,-42,0,0,0,0,gDir,win,0,t);
}
static void readPath(void)
{
    STR s=**(STR **)((UBYTE*)gPath+34); LONG n=0; while(*s==' ') s++; while(s[n]&&n<198){ path[n]=s[n]; n++; } while(n&&path[n-1]==' ') n--; path[n]=0;
}

static void pick(void)
{
    APTR asl=OpenLib("asl.library",37), r; struct Tag t[5];
    if(!asl) return;
    readPath();
    t[0].t=GT+1; t[0].d=(ULONG)"Schublade f\374r Spielst\344nde"; t[1].t=GT+2; t[1].d=(ULONG)win; t[2].t=GT+9; t[2].d=(ULONG)path; t[3].t=GT+47; t[3].d=1; t[4].t=0; t[4].d=0;
    r=(APTR)C(asl,-48,0,0,0,0,t,0,0,0);
    if(r){ if(A01(asl,-60,r,0)){ STR d=((STR*)r)[2]; LONG n=slen(d); if(n&&n<198){ memcpy(path,d,n+1); setPath(); } } A0(asl,-54,r); }
    CloseLib(asl);
}

static APTR mk(int kind, APTR prev, int x, int y, int w, int h, STR text, int id, ULONG place, APTR vi, struct Tag *t)
{
    static struct TextAttr topaz={"topaz.font",8,0,0}; struct NewGadget g; g.x=x; g.y=y; g.w=w; g.h=h; g.text=text; g.font=&topaz; g.id=id; g.flags=place; g.vi=vi; g.user=0;
    return (APTR)C(Gad,-30,kind,0,0,0,prev,&g,t,0);
}

static void gui(void)
{
    APTR scr=(APTR)A0(Int,-510,0), vi, list=0, g; int top, quit=0; struct Tag t[14]; UBYTE *m;
    static struct Tag none={0,0};
    if(!scr) return;
    vi=(APTR)A01(Gad,-126,scr,&none);
    if(vi)
    {
        top=((UBYTE*)scr)[35]+*(UWORD*)(*(UBYTE**)((UBYTE*)scr+40)+4)+1+8;
        g=(APTR)A0(Gad,-114,&list);
        t[0].t=GT+14; t[0].d=(ULONG)labels; t[1].t=GT+15; t[1].d=key; t[2].t=0;
        g=mk(7,g,192,top,276,14,"QuitKey WHDload Games",G_KEY,1,vi,t);
        t[0].t=GT+4; t[0].d=on; t[1].t=0;
        gOn=g=mk(2,g,192,top+20,26,11,"Spielst\344nde getrennt speichern",G_ON,2,vi,t);
        t[0].t=GT+45; t[0].d=(ULONG)path; t[1].t=GT+46; t[1].d=198; t[2].t=0x8003000E; t[2].d=!on; t[3].t=0;
        gPath=g=mk(12,g,192,top+37,244,14,"Schublade daf\374r",G_PATH,1,vi,t);
        t[0].t=0x8003000E; t[0].d=!on; t[1].t=0;
        gDir=g=mk(1,g,440,top+37,28,14,"...",G_DIR,16,vi,t);
        t[0].t=GT+11; t[0].d=(ULONG)"Gilt f\374r alle WHDLoad-Spiele, ab dem n\344chsten Start."; t[1].t=0;
        g=mk(13,g,16,top+58,428,10,0,0,1,vi,t);
        g=mk(1,g,16,top+76,130,16,"Speichern",G_SAVE,16,vi,&none);
        g=mk(1,g,338,top+76,130,16,"Abbrechen",G_CANCEL,16,vi,&none);
        if(g)
        {
            int i=0;
            #define T(a,b) t[i].t=(a); t[i++].d=(ULONG)(b)
            T(WA+1,100); T(WA+2,40); T(WA+3,480+((UBYTE*)scr)[36]); T(WA+4,top+76+16+8+((UBYTE*)scr)[38]);
            T(WA+7,0x40|0x20|0x10|4|0x200|0x200000); T(WA+8,2|4|8|0x1000); T(WA+9,list); T(WA+11,"WHDLoad Einstellungen"); T(WA+22,scr); T(0,0);
            win=(APTR)A01(Int,-606,0,t);
        }
        if(win)
        {
            APTR port=*(APTR*)((UBYTE*)win+86);
            A01(Gad,-84,win,0);
            while(!quit)
            {
                A0(Sys,-384,port);
                while(!quit && (m=(UBYTE*)A0(Gad,-72,port)))
                {
                    ULONG cl=*(ULONG*)(m+20); UWORD code=*(UWORD*)(m+24); UBYTE *ia=*(UBYTE**)(m+28);
                    A1(Gad,-78,m);
                    if(cl==4){ A0(Gad,-90,win); C(Gad,-96,1,0,0,0,win,0,0,0); }
                    else if(cl==0x200 || (cl==0x200000 && code==27)) quit=1;
                    else if(cl==0x40) switch(*(UWORD*)(ia+38))
                    {
                        case G_KEY: key=code; break;
                        case G_ON: readPath(); on=(*(UWORD*)(ia+12)&0x80)!=0; setPath(); break;
                        case G_DIR: pick(); break;
                        case G_CANCEL: quit=1; break;
                        case G_SAVE:
                            readPath();
                            if(on && !path[0]) ask("Bitte eine Schublade eintragen.","Ok",0);
                            else if(!on || drawer())
                            { if(save()) quit=1; else ask("S:WHDLoad.prefs l\344sst sich nicht schreiben.","Ok",0); }
                            break;
                    }
                }
            }
            A0(Int,-72,win); win=0;
        }
        A0(Gad,-36,list); A0(Gad,-132,vi);
    }
    A01(Int,-516,0,scr);
}

__attribute__((used)) LONG main_(void)
{
    UBYTE *me; APTR wb=0; LONG rc=20;
    __asm__ volatile("move.l 4.w,%0" : "=r"(Sys));
    me=(UBYTE*)A1(Sys,-294,0);
    if(!*(ULONG*)(me+172)){ A0(Sys,-384,me+92); wb=(APTR)A0(Sys,-372,me+92); }
    Dos=OpenLib("dos.library",37); Int=OpenLib("intuition.library",37); Gad=OpenLib("gadtools.library",37);
    if(Dos && Int && Gad && (buf=Alloc(60004)))
    {
        if(load())
        {
            if(key==OTHER){ hexText(other+15,otherCode); { LONG n=slen(other); other[n]=')'; other[n+1]=0; } labels[OTHER]=other; }
            if(!path[0])
            {
                /* Vorschlag: DH1, wenn es sie gibt. Kein Requester, falls nicht */
                APTR old=*(APTR*)(me+184); ULONG l; *(APTR*)(me+184)=(APTR)-1; l=D12(Dos,-84,"DH1:",-2); *(APTR*)(me+184)=old;
                if(l) D1(Dos,-90,l);
                memcpy(path, l ? "DH1:WHDSaves" : "SYS:WHDSaves", 13);
            }
            gui(); rc=0;
        }
        else ask("S:WHDLoad.prefs l\344sst sich nicht lesen.","Ok",0);
        Free(buf);
    }
    if(Gad) CloseLib(Gad); if(Int) CloseLib(Int); if(Dos) CloseLib(Dos);
    if(wb){ C(Sys,-132,0,0,0,0,0,0,0,0); A1(Sys,-378,wb); }
    return rc;
}
static const char ver[] __attribute__((used)) = "$VER: WHDPrefs 1.1 (30.12.2026) by FrankyByte";
