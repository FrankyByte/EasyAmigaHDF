/* EasyAddGames: kopiert neue WHDLoad-Spiele auf den Amiga und tr\344gt sie in iGame und AGLaunch ein.
   Teil von EasyAmigaHDF by FrankyByte, MIT-Lizenz. Gebaut mit m68k-linux-gnu-gcc, elf2hunk.py macht daraus ein Amiga-Programm.
   L\344uft ab 68000 und Kickstart 2.0. */
typedef unsigned long ULONG; typedef long LONG; typedef unsigned short UWORD; typedef short WORD; typedef unsigned char UBYTE; typedef char *STR; typedef void *APTR;

static APTR Sys, Dos, Int, Gad;

__asm__(".text\n.globl _start\n_start: movem.l %d2-%d7/%a2-%a6,-(%sp)\n jsr main_\n movem.l (%sp)+,%d2-%d7/%a2-%a6\n rts\n"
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
#define Alloc(n) (APTR)C(Sys,-684,n,0x10000,0,0,0,0,0,0)
#define Free(p) A1(Sys,-690,p)
#define Open(n,m) D12(Dos,-30,n,m)
#define Close(f) D1(Dos,-36,f)
#define Read(f,b,n) (LONG)D123(Dos,-42,f,b,n)
#define Write(f,b,n) (LONG)D123(Dos,-48,f,b,n)
#define Delete(n) D1(Dos,-72,n)
#define Rename(a,b) D12(Dos,-78,a,b)
#define Lock(n) D12(Dos,-84,n,-2)
#define UnLock(l) D1(Dos,-90,l)

/* Der 68000 kann keine langen Zahlen malnehmen und teilen, und eine Bibliothek daf\374r ist nicht dabei */
ULONG __mulsi3(ULONG a, ULONG b){ ULONG r=0; while(b){ if(b&1) r+=a; a<<=1; b>>=1; } return r; }
ULONG __udivsi3(ULONG a, ULONG b){ ULONG q=0,r=0; int i; if(!b) return 0; for(i=31;i>=0;i--){ r=(r<<1)|((a>>i)&1); if(r>=b){ r-=b; q|=1UL<<i; } } return q; }
ULONG __umodsi3(ULONG a, ULONG b){ ULONG r=0; int i; if(!b) return 0; for(i=31;i>=0;i--){ r=(r<<1)|((a>>i)&1); if(r>=b) r-=b; } return r; }
LONG __modsi3(LONG a, LONG b){ return a<0 ? -(LONG)__umodsi3(-a,b) : (LONG)__umodsi3(a,b); }
void *memcpy(void *d, const void *s, ULONG n){ UBYTE *a=d; const UBYTE *b=s; while(n--) *a++=*b++; return d; }
void *memset(void *d, int c, ULONG n){ UBYTE *a=d; while(n--) *a++=c; return d; }

struct NewGadget { WORD x,y,w,h; STR text; APTR font; UWORD id; ULONG flags; APTR vi, user; } __attribute__((packed,aligned(2)));
struct TextAttr { STR name; UWORD size; UBYTE style, flags; };
struct Tag { ULONG t; ULONG d; };
struct Easy { ULONG size, flags; STR title, text, gads; };
#define GT 0x80080000
#define WA 0x80000063
enum { G_SRC=1, G_SRCD, G_DST, G_DSTD, G_LIST, G_GO, G_ALL, G_NONE, G_HELP, G_QUIT };

#define IGAME "SYS:Programs/iGame/"
#define AGL "SYS:System/AGLaunch/"
#define GUIDES AGL "Guides/"

/* ---------- Text ---------- */
static LONG slen(const char *s){ LONG n=0; while(s[n]) n++; return n; }
static UBYTE lowt[256], alnum[256];
#define low(c) lowt[(UBYTE)(c)]
static void tables(void)
{
    int i; for(i=0;i<256;i++) lowt[i] = (i>='A'&&i<='Z') || (i>=0xC0&&i<=0xDE&&i!=0xD7) ? i+32 : i;
    for(i=0;i<256;i++) alnum[i] = (lowt[i]>='a'&&lowt[i]<='z')||(i>='0'&&i<='9') ? lowt[i] : 0;
}
static LONG cmpi(const char *a, const char *b){ while(*a && low(*a)==low(*b)) a++,b++; return (LONG)low(*a)-(LONG)low(*b); }
static int pre(const char *s, const char *p){ while(*p) if(low(*s++)!=low(*p++)) return 0; return 1; }
static STR put(STR o, const char *s){ while(*s) *o++=*s++; *o=0; return o; }
static STR num(STR o, ULONG n){ char b[12]; int i=0; do { b[i++]='0'+n%10; n/=10; } while(n); while(i) *o++=b[--i]; *o=0; return o; }
static ULONG val(const char *s){ ULONG n=0; while(*s>='0'&&*s<='9') n=(n<<3)+(n<<1)+(*s++-'0'); return n; }
static void cpy(STR d, const char *s, LONG max){ while(max-->1 && *s) *d++=*s++; *d=0; }
static LONG find(const char *s, const char *w, LONG n){ LONG i,l=slen(w); for(i=0;i+l<=n;i++) if(low(s[i])==low(*w)){ LONG k=1; while(k<l&&low(s[i+k])==low(w[k])) k++; if(k==l) return i; } return -1; }
static ULONG hash(const char *s, const char *e, int kind){ ULONG h=kind; for(;s<e&&*s;s++) h=((h<<5)-h)+low(*s); return h; }
static STR join(STR o, const char *dir, const char *name){ STR s=o; o=put(o,dir); if(o>s && o[-1]!=':' && o[-1]!='/') *o++='/'; return put(o,name); }
static STR leaf(STR p){ STR r=p; for(;*p;p++) if(*p==':'||*p=='/') r=p+1; return r; }

/* ---------- Speicher: viele kleine St\374cke, am Ende alle auf einmal weg ---------- */
struct Chunk { struct Chunk *next; ULONG used, size; };
static struct Chunk *chunks; static int nomem;
static APTR mem(ULONG n)
{
    struct Chunk *c=chunks; APTR p; n=(n+3)&~3UL;
    if(!c || c->used+n>c->size){ ULONG s=n>8000?n:8000; c=Alloc(s+12); if(!c){ nomem=1; return 0; } c->next=chunks; c->size=s; c->used=0; chunks=c; }
    p=(UBYTE*)c+12+c->used; c->used+=n; return p;
}
static STR dup(const char *s){ LONG n=slen(s)+1; STR d=mem(n); if(d) memcpy(d,s,n); return d; }
static void freeAll(void){ while(chunks){ struct Chunk *c=chunks; chunks=c->next; Free(c); } nomem=0; }

/* ---------- Spiele ---------- */
enum { NEU, EINTRAG, DA };
struct Name { struct Name *next; char s[2]; };
struct Game {
    APTR succ, pred; UBYTE type, pri; STR line;     /* struct Node f\374r die Liste im Fenster */
    UBYTE mark, state, match, own, twin, fav; ULONG at, num, kb; STR src, rel, org; struct Name *slaves; WORD year, players;
    char title[102], genre[32], chip[16], by[62], lemon[10], hol[10], pouet[10], text[84];
};
struct Key { struct Key *next; ULONG h; struct Game *g; UBYTE kind; };
static struct Game **games; static LONG count, room; static struct Key *keys[256];
static struct { APTR head, tail, pred; UWORD type; } list;
static char src[256], dst[256], full[260]; static LONG archives, dirs, favLen; static struct Name *favs; static const char *why; static int cancel, shell;
static APTR win, gSrc, gDst, gList, gText; static char status[160];

static void msgs(void);
static ULONG Out;
static void say(const char *s)
{
    struct Tag t[2]; cpy(status,s,sizeof status);
    if(win){ t[0].t=GT+11; t[0].d=(ULONG)status; t[1].t=0; t[1].d=0; C(Gad,-42,0,0,0,0,gText,win,0,t); }
    else if(Out){ Write(Out,status,slen(status)); Write(Out,"\n",1); }
}
static LONG ask(STR text, STR gads, APTR arg)
{
    struct Easy e; APTR a[2];
    if(shell){ say(text); return 1; }
    e.size=20; e.flags=0; e.title="EasyAddGames"; e.text=text; e.gads=gads; a[0]=arg; a[1]=0; return C(Int,-588,0,0,0,0,win,&e,0,a);
}
static int exists(const char *n){ ULONG l=Lock(n); if(l) UnLock(l); return l!=0; }

static void key(struct Game *g, int kind, const char *s, const char *e)
{ struct Key *k=mem(sizeof *k); if(k){ k->h=hash(s,e?e:s+slen(s),kind); k->g=g; k->kind=kind; k->next=keys[k->h&255]; keys[k->h&255]=k; } }

/* Fire&Ice und FireAndIce sollen gleich sein */
static STR plain(STR o, const char *s, const char *e)
{ STR a=o; for(;s<e&&*s&&o<a+60;s++) if(*s=='&') o=put(o,"and"); else if(alnum[(UBYTE)*s]) *o++=alnum[(UBYTE)*s]; *o=0; return o; }

/* AlienBreed2 wird Alien Breed 2, nach denselben Regeln wie in iGame */
static void nice(STR o, const char *s, LONG max)
{
    int i, cap=0, nr=0, sp=0; STR e=o+max-2;
    for(i=1;s[i];i++) if(s[i]==' ') sp=1;
    for(i=0;s[i]&&o<e;i++)
    {
        if(s[i]=='_'&&i){ for(;s[i]&&o<e;i++) *o++ = s[i]=='_'?' ':s[i]; break; }
        if(!sp&&i&&s[i]>='0'&&s[i]<='9'){ if(nr<i-1) *o++=' '; nr=i; }
        else if(!sp&&i&&s[i]>='A'&&s[i]<='Z'){ if(cap<i-1) *o++=' '; cap=i; }
        *o++=s[i];
    }
    *o=0;
}
static void clean(STR s){ for(;*s;s++) if(*s==';') *s=','; else if(*s=='"') *s='\''; }

static STR loadFile(const char *name, LONG *len, LONG extra)
{
    LONG *fib, n=-1; ULONG l=Lock(name), f; STR b=0;
    *len=0; if(!l) return 0;
    fib=Alloc(260); if(fib){ if(D12(Dos,-102,l,fib) && fib[1]<0) n=fib[31]; Free(fib); } UnLock(l);
    if(n<0) return 0;
    b=Alloc(n+extra+4); if(!b){ nomem=1; return 0; }
    f=Open(name,1005); if(!f){ Free(b); return 0; }
    *len=Read(f,b,n); Close(f); if(*len!=n){ Free(b); return 0; }
    b[n]=0; return b;
}

/* Erst daneben schreiben, die alte Datei bleibt als .bak */
static int saveFile(const char *name, const char *b, LONG n)
{
    char neu[200], bak[200]; int ok=0, old; ULONG f;
    put(put(neu,name),".neu"); put(put(bak,name),".bak");
    f=Open(neu,1006); if(f){ ok=Write(f,b,n)==n; if(!Close(f)) ok=0; }
    if(ok){ old=exists(name); if(old){ Delete(bak); ok=Rename(name,bak)!=0; } if(ok && !Rename(neu,name)){ ok=0; if(old) Rename(bak,name); } }
    if(!ok) Delete(neu);
    return ok;
}

/* title=, genre= ... aus einer igame.data */
static void info(struct Game *g, const char *dir)
{
    char p[300]; LONG n; STR b,z,e; join(p,dir,"igame.data"); b=loadFile(p,&n,0); if(!b) return; g->own=1;
    for(z=b;*z;z=e)
    {
        STR v; for(e=z;*e&&*e!='\n';e++); if(*e) *e++=0; for(v=z;*v;v++) if(*v=='\r') *v=0;
        for(v=z;*v&&*v!='=';v++); if(!*v++||!*v) continue;
        if(pre(z,"title=")) cpy(g->title,v,101); else if(pre(z,"genre=")) cpy(g->genre,v,32); else if(pre(z,"chipset=")) cpy(g->chip,v,16);
        else if(pre(z,"year=")) g->year=val(v); else if(pre(z,"players=")) g->players=val(v);
    }
    Free(b); clean(g->title); clean(g->genre); clean(g->chip); if(g->title[0]) g->match=9;
}

static int grow(void)
{ struct Game **a; if(count<room) return 1; a=Alloc((room+500)*4); if(!a){ nomem=1; return 0; } if(games){ memcpy(a,games,count*4); Free(games); } games=a; room+=500; return 1; }

static int letter(const char *t);
/* Gibt es im Ziel schon Schubladen 0_9 oder A bis Z (so legt sie EasyAmigaHDF an), kommen neue Spiele auch dorthin. abc: Name f\374r die Ziffern, leer: nicht sortiert */
static char abc[6];
static void sorted(void)
{
    char p[300]; int i; abc[0]=0; if(!dst[0]) return;
    join(p,dst,"0-9"); if(exists(p)){ put(abc,"0-9"); return; } join(p,dst,"0_9"); if(exists(p)){ put(abc,"0_9"); return; }
    for(i='A';i<='Z'&&!abc[0];i++){ char c[2]; c[0]=i; c[1]=0; join(p,dst,c); if(exists(p)) put(abc,"0_9"); }
}
/* Turrican wird T/Turrican. Xenon2/Xenon21Disk ist eine von mehreren Fassungen desselben Spiels und wird X/Xenon2/Xenon21Disk, wie am PC (Spiele.Group).
   Liegt es schon ohne Buchstaben da oder in einer eigenen Unterschublade, bleibt der Pfad */
static STR place(STR rel)
{
    char p[300]; STR o, l=leaf(rel); int c; if(!dst[0]||slen(rel)>110) return rel; join(p,dst,rel); if(exists(p)) return rel;
    if(l!=rel)
    {
        LONG n=l-rel-1, i; char a[70], b[70]; STR f; for(i=0;i<n;i++) if(rel[i]=='/') return rel;
        plain(a,rel,rel+n); plain(b,l,l+slen(l)); if(slen(a)<2||!pre(b,a)) return rel;
        f=place(l); join(p,dst,f); if(exists(p)) return f;      /* hat EasyAddGames bis 1.2 ohne den gemeinsamen Ordner kopiert */
        cpy(a,rel,n+1<70?n+1:70); join(p,dst,a); if(exists(p)) return rel;
    }
    if(!abc[0]) return rel;
    o=p; c=letter(rel); if(c=='0') o=put(o,abc); else { *o++=c; *o=0; } *o++='/'; put(o,rel); o=dup(p); return o?o:rel;
}
/* Fangen alle Unterschubladen so an wie die Schublade selbst, sind es Fassungen von einem Spiel */
static int family(const char *base, struct Name *sub)
{
    char a[70], b[70]; int n=0; plain(a,base,base+slen(base)); if(slen(a)<2) return 0;
    for(;sub;sub=sub->next,n++){ plain(b,sub->s,sub->s+slen(sub->s)); if(!pre(b,a)) return 0; }
    return n>1;
}

static void add(const char *dir, const char *rel, struct Name *slaves, int inside)
{
    struct Game *g=mem(sizeof *g); struct Name *s; char k[70], *n;
    if(!g) return;
    memset(g,0,sizeof *g); g->src=dup(dir); g->rel=dup(rel); g->slaves=slaves; g->line=g->text; if(nomem) return;
    n=leaf(g->rel); nice(g->title,n,101); clean(g->title); put(g->genre,"Unknown");
    if(inside) g->state=EINTRAG; else { char p[300]; g->rel=place(g->rel); join(p,dst,g->rel); if(exists(p)) g->state=EINTRAG; }
    info(g,dir);
    if(!g->match){ key(g,1,n,0); for(s=slaves;s;s=s->next) key(g,2,s->s,0); plain(k,n,n+slen(n)); if(k[0]) key(g,3,k,0); }
    key(g,5,g->rel,0);
    if(grow()) games[count++]=g;
}

/* Ein Spiel ohne WHDLoad: in igame.data steht hinter exe= das Programm */
static struct Name *program(const char *dir)
{
    char p[300]; LONG n; STR b, z, e; struct Name *x=0; join(p,dir,"igame.data"); b=loadFile(p,&n,0); if(!b) return 0;
    for(z=b;*z&&!x;z=e)
    {
        for(e=z;*e&&*e!='\n';e++); if(*e) *e++=0; for(n=slen(z);n&&(z[n-1]=='\r'||z[n-1]==' ');) z[--n]=0;
        if(pre(z,"exe=")&&n>4&&n<110&&find(z,":",n)<0&&find(z,"/",n)<0){ join(p,dir,z+4); if(exists(p)&&(x=mem(n+6))){ x->next=0; put(x->s,z+4); } }
    }
    Free(b); return x;
}

/* ---------- Pakete vom PC: ein LHA ohne Kompression. Vorn steht EasyAddGames.liste mit allen Angaben ---------- */
static UWORD crct[256];
static UWORD crc(UWORD c, const UBYTE *b, LONG n){ while(n-->0){ c=(c>>8)^crct[(UBYTE)(c^*b++)]; } return c; }
static ULONG le(const UBYTE *b, int n){ ULONG r=0; while(n--) r=(r<<8)|b[n]; return r; }
/* Kopf der Stufe 0 in Ordnung? */
static int head(const UBYTE *h){ int i; UBYTE c=0; for(i=2;i<h[0]+2;i++) c+=h[i]; return h[0]>=22 && c==h[1] && h[20]==0 && h[21]+22==h[0] && pre((STR)h+2,"-lh") && h[6]=='-' && (h[5]=='0'||h[5]=='d') && le(h+7,4)==le(h+11,4); }
static STR field(STR *p);

/* 0: kein Paket von EasyAmigaHDF */
static int addPack(const char *file)
{
    ULONG f, n, base=0; UBYTE h[300]; STR b=0, z, e, path; int i, ok=0; struct Game *last=0; STR pack=0;
    f=Open(file,1005); if(!f) return 0;
    if(Read(f,h,2)==2 && h[0]==40 && Read(f,h+2,40)==40 && head(h) && pre((STR)h+22,"EasyAddGames.liste"))
    {
        why="Das Paket ist besch\344digt. Bitte noch einmal vom PC kopieren."; ok=1; n=le(h+11,4); base=42+n;
        for(i=0;i<256;i++){ UWORD c=i; int k; for(k=0;k<8;k++) c = c&1 ? (c>>1)^0xA001 : c>>1; crct[i]=c; }
        if(n<4000000 && (b=Alloc(n+4)) && Read(f,b,n)==n && crc(0,(UBYTE*)b,n)==le(h+40,2)) { b[n]=0; why=0; if(!pre(b,"EasyAddGames 1\n")) why="Das Paket braucht ein neueres EasyAddGames."; } else if(n<4000000&&!b) nomem=1;
    }
    Close(f); if(!ok||why||nomem){ if(b) Free(b); return ok; }
    path=dup(file);
    for(z=b+15;*z&&!nomem;z=e)
    {
        STR c[11], q=z; struct Name *x; struct Game *g; char p[300]; for(e=z;*e&&*e!='\n';e++); if(*e) *e++=0;
        for(i=0;i<11;i++) c[i]=field(&q);
        if(!c[0][0]||!c[1][0]||slen(c[0])>160||slen(c[1])>108||find(c[0],":",slen(c[0]))>=0||find(c[0],"//",slen(c[0]))>=0||c[0][0]=='/') continue;
        x=mem(slen(c[1])+6); if(!x) break; x->next=0; put(x->s,c[1]);
        if(last&&!cmpi(pack,c[0])){ struct Name *y=last->slaves; while(y->next) y=y->next; y->next=x; continue; }
        g=mem(sizeof *g); if(!g) break; memset(g,0,sizeof *g); g->src=path; g->rel=g->org=dup(c[0]); g->slaves=x; g->line=g->text; if(nomem) break;
        g->at=base+val(c[2]); g->num=val(c[3]); g->kb=val(c[4]); cpy(g->title,c[5],101); cpy(g->genre,c[6][0]?c[6]:"Unknown",32); g->year=val(c[7]); g->players=val(c[8]); cpy(g->chip,c[9],16); g->fav=c[10][0]=='1';
        clean(g->title); clean(g->genre); clean(g->chip); g->match=9; g->own=1; last=g; pack=g->rel;
        join(p,dst,g->rel); if(exists(p)) g->state=EINTRAG; else { join(p,dst,leaf(g->rel)); if(dst[0]&&exists(p)){ g->rel=leaf(g->rel); g->state=EINTRAG; } else { g->rel=place(g->rel); join(p,dst,g->rel); if(exists(p)) g->state=EINTRAG; } }
        key(g,5,g->rel,0); if(!grow()) break; games[count++]=g;
    }
    Free(b); return 1;
}

/* Eine Schublade mit einem Slave ist ein Spiel. Sonst geht es in die Unterschubladen. */
static void scan(const char *dir, const char *rel, int inside, int depth, const char *fam)
{
    LONG *fib; ULONG l; struct Name *sub=0, *sl=0, *x; char *w; int data=0;
    if(cancel||nomem||depth>9) return;
    l=Lock(dir); if(!l) return;
    fib=Alloc(260); w=Alloc(620); if(!fib||!w){ nomem=1; if(fib) Free(fib); if(w) Free(w); UnLock(l); return; }
    if(D12(Dos,-102,l,fib) && fib[1]>0) while(!cancel && D12(Dos,-108,l,fib))
    {
        STR n=(STR)(fib+2); LONG k=slen(n); struct Name **to=0;
        if(fib[1]>0){ if(cmpi(n,"data")) to=&sub; }
        else if(find(n,".slave",k)>=0) to=&sl;
        else if(!cmpi(n,"igame.data")) data=1;
        else if(k>4 && !cmpi(n+k-4,".lha") && slen(dir)+k<230){ join(w,dir,n); if(!addPack(w)) archives++; }
        else if(k>4 && (!cmpi(n+k-4,".lzx")||!cmpi(n+k-4,".lzh"))) archives++;
        if(to && (x=mem(k+6))){ memcpy(x->s,n,k+1); x->next=*to; *to=x; }
    }
    UnLock(l); Free(fib); dirs++;
    if(!(dirs&7)||win==0){ if(win){ STR o=put(w,"Suche ... "); o=num(o,count); put(o," Spiele gefunden (Esc bricht ab)"); say(w); } msgs(); }
    if(!sl && data) sl=program(dir);
    if(sl && !rel[0]){ /* die gew\344hlte Schublade ist selbst das Spiel */
        STR n=leaf((STR)dir); cpy(w,n,100); if(!w[0]){ cpy(w,dir,100); w[slen(w)-1]=0; } add(dir,w,sl,0); }
    else if(sl){ if(fam&&!inside&&slen(fam)<100){ join(w,fam,leaf((STR)rel)); add(dir,w,sl,0); } else add(dir, inside ? rel : leaf((STR)rel), sl, inside); }
    else { const char *base=leaf((STR)(rel[0]?rel:dir)); if(!family(base,sub)) base=0; for(x=sub;x;x=x->next) if(slen(dir)+slen(x->s)<230){ join(w,dir,x->s); if(rel[0]) join(w+300,rel,x->s); else put(w+300,x->s); scan(w,w+300,inside,depth+1,base); } }
    Free(w);
}

/* ---------- Datenbank ---------- */
static STR field(STR *p){ STR s=*p,e=s; while(*e&&*e!='\t') e++; if(*e) *e++=0; *p=e; return s; }
static void database(void)
{
    /* Zeile: Schublade, Slave, Vergleichsname, Titel, Genre, Autor, Jahr, Spieler, Chipsatz, Lemon, HOL, Pouet. Getrennt durch Tabulator */
    ULONG f; LONG have=0,n; STR b,z,e; int i;
    if(!count) return;
    f=Open("PROGDIR:Spiele.db",1005); if(!f) return;
    b=Alloc(16404);
    if(b){ while(!cancel && (n=Read(f,b+have,16400-have))>0)
    {
        have+=n; b[have]=0;
        for(z=b;;z=e+1)
        {
            STR c[3]; for(e=z;*e&&*e!='\n';e++); if(!*e) break; *e=0;
            { STR q=z; for(i=0;i<3;i++){ c[i]=q; while(*q&&*q!='\t') q++; if(*q) q++; } }
            for(i=0;i<3;i++)
            {
                static const UBYTE kind[3]={1,2,3}, score[3]={2,3,1}; STR s=c[i],t=s; ULONG h; struct Key *k; while(*t&&*t!='\t') t++;
                if(t==s) continue; h=hash(s,t,kind[i]);
                for(k=keys[h&255];k;k=k->next) if(k->h==h && k->kind==kind[i])
                {
                    struct Game *g=k->g; int m=score[i]; LONG d=c[1]-c[0]-1; STR r=leaf(g->rel);
                    if(i==1 && slen(r)==d && hash(r,r+d,1)==hash(c[0],c[0]+d,1)) m=4;
                    if(m>g->match){ char line[600]; STR p=line; cpy(line,z,600); g->match=m; field(&p); field(&p); field(&p);
                        cpy(g->title,field(&p),101); cpy(g->genre,field(&p),32); cpy(g->by,field(&p),62); g->year=val(field(&p)); g->players=val(field(&p)); cpy(g->chip,field(&p),16);
                        cpy(g->lemon,field(&p),10); cpy(g->hol,field(&p),10); cpy(g->pouet,field(&p),10); clean(g->title); if(i==2){ LONG q=find(g->title," (",slen(g->title)); if(q>0) g->title[q]=0; } }
                }
            }
        }
        have=b+have-z; { LONG q; for(q=0;q<have;q++) b[q]=z[q]; } if(have>=16400) have=0;
        msgs();
    } Free(b); }
    Close(f);
}

/* ---------- iGame ---------- */
static char csv[200];
static void igame(void)
{
    /* collections.prefs: [Spiele], darunter der Pfad */
    LONG n; STR b=loadFile(IGAME "collections.prefs",&n,0), z, e; csv[0]=0; if(!b) return;
    for(z=b;*z=='\n'||*z=='\r'||*z==' ';z++);
    if(*z=='['){ for(e=++z;*e&&*e!=']'&&*e!='\n';e++); if(*e==']' && e-z<60){ *e++=0; put(put(put(csv,IGAME),z),".csv"); while(*e=='\r'||*e=='\n'||*e==' ') e++; z=e; while(*e&&*e!='\n'&&*e!='\r') e++; *e=0; if(!dst[0]&&*z&&*z!='['){ cpy(dst,z,190); if(z[slen(z)-1]==':'||!cmpi(leaf(z),"FrankyByte")) join(dst,z,"Games"); } } }
    Free(b);
}
/* Pfad in der Zeile steht zwischen dem f\374nften und sechsten Anf\374hrungszeichen */
static STR quote(STR z, STR end, int n){ while(z<end) if(*z++=='"' && !--n) return z; return 0; }

/* Pfad hinter dem Ziel, zum Beispiel Turrican in Work:Games/Turrican/Turrican.slave. L\344uft der Pfad \374ber ein anderes Laufwerk (DH1:), z\344hlt das Ende */
static void listed(void)
{
    LONG n, dl; STR b, z, e, d; if(!csv[0]) return; b=loadFile(csv,&n,0); if(!b) return;
    for(d=dst;*d&&*d!=':';d++); if(*d) d++; else d=dst; dl=slen(d); if(dl&&d[dl-1]=='/') dl--;
    for(z=b;*z;z=e)
    {
        STR p,q; for(e=z;*e&&*e!='\n';e++); p=quote(z,e,5); q=p?quote(p,e,1):0;
        if(q){ STR t=p, r=q-1; while(r>p&&*r!='/'&&*r!=':') r--; while(t<r&&*t!=':') t++; t++;
            if(r-t>dl){ LONG i=0; while(i<dl&&low(t[i])==low(d[i])) i++; if(i==dl && (!dl||t[dl]=='/')){ ULONG h; struct Key *k; t+=dl+(dl?1:0); h=hash(t,r,5); for(k=keys[h&255];k;k=k->next) if(k->h==h&&k->kind==5&&k->g->state==EINTRAG) k->g->state=DA; } } }
        if(*e) e++;
    }
    Free(b);
}

static int running(void){ int r; C(Sys,-132,0,0,0,0,0,0,0,0); r = A1(Sys,-390,"IGAME.1")!=0 || A1(Sys,-294,"iGame")!=0; C(Sys,-138,0,0,0,0,0,0,0,0); return r; }

static STR target(STR o, struct Game *g){ return join(o,dst,g->rel); }

static int toIgame(struct Game *g)
{
    LONG n, extra=0; STR b, out, o, z, e, at; struct Name *s; int ok=1, new=0; char p[300], path[420];
    for(s=g->slaves;s;s=s->next) extra+=900;
    b=loadFile(csv,&n,0); if(!b){ if(nomem||exists(csv)) return 0; b=Alloc(4); if(!b) return 0; b[0]=0; n=0; }
    out=Alloc(n+extra+4); if(!out){ Free(b); return 0; }
    target(p,g); at=0;
    memcpy(out,b,n); out[n]=0;
    for(s=g->slaves;s;s=s->next)
    {
        LONG inst=0, len=slen(out), ll; STR same=0, after=0; char line[800]; join(path,p,s->s);
        if(slen(path)>250||find(path,";",slen(path))>=0||find(path,"\"",slen(path))>=0){ ok=0; continue; }
        if(len && out[len-1]!='\n'){ out[len++]='\n'; out[len]=0; }
        o=put(line,"\""); o=put(o,path); put(o,"\""); if(find(out,line,len)>=0) continue;   /* steht schon drin */
        for(z=out;*z;z=e)
        {
            char t[104]; STR a,q; int i=0; LONG c; for(e=z;*e&&*e!='\n';e++); a=quote(z,e,1); q=a?quote(a,e,1):0;
            if(q){ while(a<q-1&&i<102) t[i++]=*a++; t[i]=0; c=cmpi(t,g->title); if(!c){ LONG v=val(z)+1; if(v>inst) inst=v; same=*e?e+1:e; } else if(c>0&&!after) after=z; }
            if(*e) e++;
        }
        at = same ? same : after ? after : out+len;
        o=num(line,inst); o=put(o,";\""); o=put(o,g->title); o=put(o,"\";\""); o=put(o,g->genre); o=put(o,"\";\""); o=put(o,path); o=put(o,g->fav?"\";1;0;0;0;0;\"\";":"\";0;0;0;0;0;\"\";"); o=num(o,g->year); *o++=';'; o=num(o,g->players); o=put(o,";\""); o=put(o,g->chip); o=put(o,"\";\n");
        ll=o-line; { STR q=out+len; while(q>=at){ q[ll]=*q; q--; } } memcpy(at,line,ll); new=1;
    }
    if(new) ok=saveFile(csv,out,slen(out))&&ok;
    Free(out); Free(b); return ok;
}

/* ---------- AGLaunch ---------- */
static int agl;   /* 0: gibt es nicht, 1: unsere Seiten, 2: noch die alte Liste von ClassicWB */
static void aglaunch(void){ LONG n; STR b=loadFile(GUIDES "AG-Launch.guide",&n,0); agl=0; if(b){ agl = find(b,"\n  AGLaunch: ",n)>=0 ? 1 : 2; Free(b); } }

static int letter(const char *t)
{
    static const char abc[]="AAAAAAACEEEEIIIIDNOOOOO\0OUUUUYTs";
    for(;*t;t++){ UBYTE c=low(*t); if(c>=0xE0) c=low(abc[c-0xE0]); if(c>='a'&&c<='z') return c-32; if(c>='0'&&c<='9') return '0'; }
    return '0';
}
static STR page(STR o, int c){ o=put(o,GUIDES "agl-"); if(c=='0') o=put(o,"0_9"); else { *o++=c; *o=0; } return put(o,".guide"); }

static int plainPath(const char *s){ if(slen(s)>150) return 0; for(;*s;s++) if(!alnum[(UBYTE)*s] && find("_.&+!:/,-",(char[]){*s,0},9)<0) return 0; return 1; }

/* Das Icon zu diesem Slave, ohne .info */
static int icon(const char *dir, const char *slave, STR best)
{
    LONG *fib=Alloc(260), pts=0, sl=find(slave,".slave",slen(slave)); ULONG l=Lock(dir); char *p=Alloc(600);
    best[0]=0;
    if(fib&&l&&p&&D12(Dos,-102,l,fib)) while(D12(Dos,-108,l,fib))
    {
        STR n=(STR)(fib+2), b; LONG k=slen(n), z, i; int same, is=-1, whd;
        if(fib[1]>0||k<6||cmpi(n+k-5,".info")||fib[31]<79||fib[31]>300000) continue;
        if(sl<0){ if(k-5==slen(slave)&&pre(n,slave)){ n[k-5]=0; cpy(best,n,108); break; } continue; }   /* Programm ohne WHDLoad */
        join(p,dir,n); b=loadFile(p,&z,0); if(!b) continue;
        same = k-5==sl; for(i=0;same&&i<sl;i++) if(low(n[i])!=low(slave[i])) same=0;
        whd=(UBYTE)b[0]==0xE3&&b[1]==0x10&&(b[48]==3||b[48]==4)&&find(b,"whdload",z)>=0;
        /* Vor jedem Merkmal steht seine L\344nge, so z\344hlen auskommentierte nicht mit */
        for(i=4;whd&&i+6<z;i++) if(low(b[i])=='s'&&pre(b+i,"slave=")&&!b[i-4]&&!b[i-3]){ LONG m=((UBYTE)b[i-2]<<8)|(UBYTE)b[i-1]; if(m==slen(b+i)+1){ is=!cmpi(b+i+6,slave); break; } }
        Free(b); if(!whd) continue;
        i = is==1 ? (same?4:3) : is<0&&same ? 2 : 0; if(i>pts){ pts=i; n[k-5]=0; cpy(best,n,108); }
    }
    if(l) UnLock(l); if(fib) Free(fib); if(p) Free(p); return best[0]!=0;
}

static STR esc(STR o, const char *s){ *o++='"'; for(;*s;s++){ if(*s=='*') *o++='*'; *o++=*s; } *o++='"'; *o=0; return o; }

static int writeNew(const char *name, const char *b){ LONG n=slen(b); ULONG f=Open(name,1006); int ok=0; if(f){ ok=Write(f,b,n)==n; if(!Close(f)) ok=0; } return ok; }

static int fresh(void)
{
    ULONG l; char n[80]; int i=1; STR o;
    put(n,AGL "Guides.alt"); while(exists(n)) { o=put(n,AGL "Guides.alt"); num(o,++i); }
    if(!Rename(AGL "Guides",n)) return 0;
    l=D1(Dos,-120,AGL "Guides"); if(!l) { Rename(n,AGL "Guides"); return 0; } UnLock(l);
    if(!writeNew(GUIDES "AG-Launch.guide","@database AG-Launch.guide\n@node Main \"AGLaunch\"\n\n  AGLaunch: 0 Spiele\n\n  Spiele nach Buchstaben\n\n\n\n  Favoriten\n\n    Noch keine. Du markierst sie am PC in EasyAmigaHDF, Tab GAMES.\n\n@endnode\n")) return 0;
    agl=1; return 1;
}

/* Startseite: Anzahl und die Buchstaben, zu denen es Seiten gibt */
static int mainPage(LONG plus)
{
    LONG n, i; STR b=loadFile(GUIDES "AG-Launch.guide",&n,0), out, o, z, r; int ok=0; char p[80];
    if(!b) return 0; out=Alloc(n+3000+favLen); if(!out){ Free(b); return 0; }
    i=find(b,"\n  AGLaunch: ",n);
    if(i>=0)
    {
        i+=13; memcpy(out,b,i); o=out+i; z=b+i; { ULONG c=val(z); r=z; while(*r>='0'&&*r<='9') r++; if(pre(r," spiel")){ r++; while(alnum[(UBYTE)*r]) r++; } else { c=0; r=z; } c+=plus; o=num(o,c); o=put(o,c==1?" Spiel":" Spiele"); if(r==z&&*z!='\n') o=put(o," und "); }
        z=r; i=find(z,"Spiele nach Buchstaben\n\n",slen(z));
        if(i>=0)
        {
            int k; i+=24; memcpy(o,z,i); o+=i; z+=i;
            if(*z=='\n') z++; else while(*z && !(*z=='\n'&&z[1]=='\n')) z++; if(*z=='\n'&&z[-1]!='\n') z++;
            for(k=0;k<27;k++)
            {
                int c=k?'A'+k-1:'0', first=k%9==0; page(p,c); if(first) o=put(o,"    "); else o=put(o,"  ");
                if(exists(p)) o=put(o,"@{\"");
                if(!k) o=put(o," 0-9 "); else { if(first) *o++=' '; *o++=' '; *o++=c; *o++=' '; if(first) *o++=' '; *o=0; }
                if(exists(p)){ o=put(o,"\" LINK agl:guides/agl-"); if(!k) o=put(o,"0_9"); else { *o++=c; *o=0; } o=put(o,".guide/main}"); }
                if(k%9==8){ while(o[-1]==' ') o--; *o++='\n'; *o=0; }
            }
        }
        i=favs?find(z,"  Favoriten\n\n",slen(z)):-1;
        if(i>=0)
        {
            struct Name *y=favs; i+=13; memcpy(o,z,i); o+=i; z+=i; if(pre(z,"    Noch keine")){ while(*z&&*z!='\n') z++; if(*z) z++; }
            while(y){ if(pre(z,"    @{\"")&&cmpi(z,y->s)<=0){ while(*z&&*z!='\n') *o++=*z++; if(*z) *o++=*z++; } else { o=put(o,y->s); y=y->next; } }
        }
        o=put(o,z); ok=saveFile(GUIDES "AG-Launch.guide",out,o-out);
    }
    Free(out); Free(b); return ok;
}

/* Geh\366rt der Befehl (oder das Skript) zu diesem Spiel? */
static int mine(const char *c, const char *rel, const char *slave, const char *ic)
{
    LONG i, n=slen(rel); const char *z=c;
    while((i=find(z,rel,slen(z)))>=0)
    {
        const char *q=z+i+n; z+=i+1;
        if(z-1==c||(z[-2]!=':'&&z[-2]!='/'&&z[-2]!='"')) continue;
        if(*q=='"'&&(find(q,"WHDLoad",slen(q))>=0||find(slave,".slave",slen(slave))<0)) return find(q,slave,slen(q))>=0;
        if(*q=='/'&&ic[0]&&pre(q+1,ic)){ q+=1+slen(ic); if(!*q||*q=='"'||*q=='\n') return 1; }
    }
    return 0;
}

/* Steht dieser Slave schon auf der Seite? Der Pfad kann \374ber A-Games: oder das Ziel laufen oder in einem Skript stehen. t: Platz f\374r 400 Zeichen */
static int onPage(const char *b, struct Game *g, const char *slave, const char *ic, STR t)
{
    LONG i, q; const char *z=b; int r=0;
    while(!r&&(i=find(z,"\" SYSTEM \"",slen(z)))>=0)
    {
        z+=i+10; for(i=0;z[i]&&z[i]!='"'&&i<290;i++) t[i]=z[i]; t[i]=0;
        if(pre(t,"Execute agl:Start/")){ STR c, o; o=put(t+300,AGL); cpy(o,t+12,40); c=loadFile(t+300,&q,0); if(c){ r=mine(c,g->rel,slave,ic); Free(c); } }
        else if(ic[0]) r=mine(t,g->rel,slave,ic);
    }
    return r;
}

static LONG aglNew;
static int toAgl(struct Game *g)
{
    struct Name *s; int ok=1, many=g->slaves&&g->slaves->next; char *w=Alloc(2600);
    STR dir, cmd, pg, path, ic, lab, line; if(!w) return 0; dir=w; cmd=w+300; pg=w+900; path=w+1000; ic=w+1400; lab=w+1520; line=w+1700;
    target(dir,g); page(pg,letter(g->title));
    for(s=g->slaves;s;s=s->next)
    {
        LONG n,i; STR b,out,o,z,e,at=0; int dbl=0, exists_; int has=icon(dir,s->s,ic);
        b=loadFile(pg,&n,0); exists_=b!=0;
        if(!b){ if(nomem||exists(pg)){ ok=0; break; } b=Alloc(300); if(!b){ ok=0; break; } o=put(b,"@database "); o=put(o,leaf(pg)); o=put(o,"\n@node Main \"AGLaunch: "); { int c=letter(g->title); if(c=='0') o=put(o,"0-9"); else { *o++=c; *o=0; } } o=put(o,"\"\n@toc agl:guides/ag-launch.guide/main\n\n\n@endnode\n"); n=o-b; }
        dbl=onPage(b,g,s->s,has?ic:"",path);
        if(dbl){ Free(b); continue; }
        /* Name f\374r die Seite, h\366chstens 48 Zeichen. Gibt es den Titel schon, kommt die Schublade oder der Slave dazu */
        for(dbl=many?0:-1;dbl<3;dbl++)
        {
            char x[120]; STR r=leaf(g->rel); cpy(lab,g->title,49); for(z=lab;*z;z++) if(*z=='\\') *z='/';
            if(dbl>=0)
            {
                x[0]=0; o=x; if(dbl==2||dbl==1){ cpy(x,r,60); o=x+slen(x); } if(dbl==0||dbl==2){ if(dbl==2) *o++='/'; cpy(o,s->s,50); i=find(o,".slave",slen(o)); if(i>=0) o[i]=0; }
                if(dbl==1&&many) continue;
                x[30]=0; i=slen(x)+3; if(slen(lab)+i>48) lab[48-i]=0; o=put(lab+slen(lab)," ("); o=put(o,x); put(o,")");
            }
            o=put(line,"@{\""); o=put(o,lab); put(o,"\""); if(find(b,line,n)<0) break;
        }
        join(path,dir,ic);
        if(has&&plainPath(path)) put(put(cmd,"agl:c/wbrun "),path);
        else
        {
            /* Leerzeichen und fehlende Icons gehen nur \374ber ein kleines Skript */
            int k=1; ULONG l; if(!exists(AGL "Start")){ l=D1(Dos,-120,AGL "Start"); if(l) UnLock(l); }
            do { o=put(line,AGL "Start/"); num(o,k++); } while(exists(line)&&k<9999);
            if(has){ o=put(cmd,"AGL:C/wbrun "); o=esc(o,path); put(o,"\n"); } else { o=put(cmd,"CD "); o=esc(o,dir); if(find(s->s,".slave",slen(s->s))>=0){ o=put(o,"\nC:WHDLoad "); o=esc(o,s->s); put(o," PRELOAD\n"); } else { o=put(o,"\nStack 20000\nRun >NIL: <NIL: "); o=esc(o,s->s); put(o,"\n"); } }
            if(!writeNew(line,cmd)){ ok=0; Free(b); break; }
            o=put(cmd,"Execute agl:Start/"); num(o,k-1);
        }
        o=put(line,"    @{\""); o=put(o,lab); o=put(o,"\" SYSTEM \""); o=put(o,cmd); o=put(o,"\"}"); for(i=slen(lab);i<50;i++) *o++=' '; i=0; if(cmpi(g->genre,"Unknown")){ o=put(o,g->genre); i=slen(g->genre); } for(;i<15;i++) *o++=' '; if(g->year>0) o=num(o,g->year); while(o[-1]==' ') o--; put(o,"\n");
        for(z=b;*z;z=e){ for(e=z;*e&&*e!='\n';e++); if(*e) e++; if(pre(z,"    @{\"")){ char t[60]; int k=0; STR q=z+7; while(*q&&*q!='"'&&k<58) t[k++]=*q++; t[k]=0; at=e; if(cmpi(t,lab)>0){ at=z; break; } } }
        if(!at){ i=find(b,"/main\n\n",n); at = i>=0 ? b+i+7 : b+n; }
        i=slen(line); out=Alloc(n+i+4);
        if(!out) ok=0; else { memcpy(out,b,at-b); memcpy(out+(at-b),line,i); memcpy(out+(at-b)+i,at,n-(at-b)); if(exists_ ? saveFile(pg,out,n+i) : (out[n+i]=0, writeNew(pg,out))) { aglNew++; if(g->fav){ struct Name *y, **v=&favs; i=slen(line); y=mem(i+6); if(y){ y->next=0; put(y->s,line); while(*v) v=&(*v)->next; *v=y; favLen+=i; } } } else ok=0; Free(out); }
        Free(b);
    }
    Free(w); return ok;
}

/* ---------- Men\374 RUN von ClassicWB: je Zeile ein Icon ohne .info ---------- */
#define BMENU "SYS:System/BMenu/Files/"
static int menu(const char *file, const char *path)
{
    LONG n, k=slen(path); STR b=loadFile(file,&n,0), z, e, at=0, out, o, l=leaf((STR)path); int ok=1; if(!b) return 0;
    for(z=b;*z;z=e)
    {
        STR q; LONG m; char t[110]; for(e=z;*e&&*e!='\n';e++); m=e-z; if(m&&z[m-1]=='\r') m--;
        if(m==k&&pre(z,path)){ Free(b); return 1; }      /* steht schon drin */
        for(q=z+m;q>z&&q[-1]!='/'&&q[-1]!=':';) q--; { LONG i=0; while(q<z+m&&i<108) t[i++]=*q++; t[i]=0; } if(m&&!at&&cmpi(t,l)>0) at=z;
        if(*e) e++;
    }
    out=Alloc(n+k+6); if(!out){ Free(b); return 0; }
    if(!at) at=b+n; memcpy(out,b,at-b); o=out+(at-b); if(o>out&&o[-1]!='\n') *o++='\n'; o=put(o,path); *o++='\n'; o=put(o,at);
    ok=saveFile(file,out,o-out); Free(out); Free(b); return ok;
}
/* 0: Fehler, 1: steht drin, 2: kein solches Men\374 oder kein Icon */
static int toRun(struct Game *g)
{
    struct Name *s; int ok=2, demo=!cmpi(leaf(dst),"Demos"); const char *file=demo?BMENU "DemosMenu/DemosMenu.menu":BMENU "GamesMenu/GamesMenu.menu";
    char *w; UBYTE *me=(UBYTE*)A1(Sys,-294,0); APTR old; int ass;
    if(!exists(file)) return 2; w=Alloc(1000); if(!w) return 0;
    target(w,g); old=*(APTR*)(me+184); *(APTR*)(me+184)=(APTR)-1; put(put(w+300,demo?"A-Demos:":"A-Games:"),g->rel); ass=exists(w+300); *(APTR*)(me+184)=old;
    for(s=g->slaves;s;s=s->next) if(icon(w,s->s,w+600))
    {
        join(w+720,ass?w+300:w,w+600); if(ok==2) ok=1; if(!menu(file,w+720)) ok=0;
        if(g->fav&&exists(BMENU "FrankyFav/FrankyFav.menu")){ if(!menu(BMENU "FrankyFav/FrankyFav.menu",w+720)) ok=0; if(exists(BMENU "OtherMenu/OtherMenu.menu")&&!menu(BMENU "OtherMenu/OtherMenu.menu",w+720)) ok=0; }
    }
    Free(w); return ok;
}

/* ---------- Kopieren ---------- */
static ULONG doneK, allK, files; static char what[80]; static APTR cbuf; static LONG cbufLen; static LONG err;
static void progress(void)
{
    char t[160]; STR o=put(t,what); ULONG a=allK, d=doneK; if(win==0) { msgs(); return; } while(a>40000){ a>>=1; d>>=1; } o=put(o,"  "); o=num(o,a? d*100/a : 100); put(o," %  (Esc bricht ab)"); say(t); msgs();
}
static ULONG sizeK(const char *dir)
{
    LONG *fib=Alloc(260); char *p=Alloc(400); ULONG l=Lock(dir), k=1;
    if(fib&&p&&l&&D12(Dos,-102,l,fib)) while(!cancel&&D12(Dos,-108,l,fib)){ if(slen(dir)+slen((STR)(fib+2))>250) continue; if(fib[1]>0){ join(p,dir,(STR)(fib+2)); k+=sizeK(p); } else { k+=((ULONG)fib[31]+1023)/1024; files++; } }
    if(l) UnLock(l); if(fib) Free(fib); if(p) Free(p); msgs(); return k;
}
static int copyFile(const char *a, const char *b, LONG *fib)
{
    ULONG f=Open(a,1005), t; LONG n, w=0; int ok=1, tick=0;
    if(!f){ err=C(Dos,-132,0,0,0,0,0,0,0,0); return 0; }
    t=Open(b,1006); if(!t){ err=C(Dos,-132,0,0,0,0,0,0,0,0); Close(f); return 0; }
    while((n=Read(f,cbuf,cbufLen))>0){ if(Write(t,cbuf,n)!=n){ ok=0; break; } w+=n; doneK+=(ULONG)n>>10; if(n>=8192||!(++tick&15)) progress(); if(cancel){ ok=0; break; } }
    if(!ok||n<0){ if(!cancel) err=C(Dos,-132,0,0,0,0,0,0,0,0); ok=0; }
    if(ok && w!=fib[31]){ ok=0; err=0; }
    Close(f); if(!Close(t)) ok=0;
    if(ok){ D12(Dos,-396,b,fib+33); if(fib[29]&~0x10) D12(Dos,-186,b,fib[29]&~0x10); if(((STR)fib)[144]) D12(Dos,-180,b,(STR)fib+144); } else Delete(b);
    return ok;
}
static int copyDir(const char *a, const char *b, int depth)
{
    LONG *fib; char *p; ULONG l; int ok=0;
    l=D1(Dos,-120,b); if(!l){ err=C(Dos,-132,0,0,0,0,0,0,0,0); return 0; } UnLock(l);
    fib=Alloc(260); p=Alloc(700); l=Lock(a);
    if(fib&&p&&l&&depth<12&&D12(Dos,-102,l,fib))
    {
        ok=1;
        while(ok&&D12(Dos,-108,l,fib))
        {
            STR n=(STR)(fib+2); if(slen(a)+slen(n)>250||slen(b)+slen(n)>250){ ok=0; err=0; break; }
            join(p,a,n); join(p+350,b,n); ok = fib[1]>0 ? copyDir(p,p+350,depth+1) : copyFile(p,p+350,fib); if(cancel) ok=0;
        }
        if(ok && C(Dos,-132,0,0,0,0,0,0,0,0)!=232){ ok=0; err=C(Dos,-132,0,0,0,0,0,0,0,0); }   /* 232: keine weiteren Eintr\344ge */
    }
    if(l) UnLock(l); if(fib) Free(fib); if(p) Free(p); return ok;
}
/* Fehlende Schubladen bis zum Spiel anlegen, mit dem Icon vom Ziel, damit sie auf der Workbench zu sehen sind */
static void parents(STR w)
{
    STR z=w+slen(dst)+1; LONG n; char p[260];
    for(;*z;z++) if(*z=='/')
    {
        *z=0;
        if(!exists(w))
        {
            ULONG l=D1(Dos,-120,w); if(l) UnLock(l); put(put(p,dst),".info");
            if(l&&p[slen(dst)-1]!=':'){ STR b=loadFile(p,&n,0); if(b){ put(put(p,w),".info"); if(n>78&&b[1]==0x10&&!exists(p)){ ULONG f=Open(p,1006); memcpy(b+58,"\200\0\0\0\200\0\0\0",8); if(f){ Write(f,b,n); Close(f); } } Free(b); } }
        }
        *z='/';
    }
}

static ULONG pf; static LONG ppos, pend;
/* n Bytes am St\374ck im Puffer? */
static int need(LONG n)
{
    UBYTE *c=cbuf; LONG r; if(pend-ppos>=n) return 1; memcpy(c,c+ppos,pend-ppos); pend-=ppos; ppos=0;
    while(pend<n){ r=Read(pf,c+pend,cbufLen-pend); if(r<=0) return 0; pend+=r; } return 1;
}
/* Ein Spiel aus dem Paket. Jede Datei hat eine Pr\374fsumme, err=-1 hei\337t: Paket besch\344digt */
static int copyPack(struct Game *g, STR w)
{
    ULONG i; int ok=1, icon=0; char nm[270], p[520]; STR rel=g->org; LONG rl=slen(rel), wl=slen(w);
    pf=Open(g->src,1005); if(!pf){ err=C(Dos,-132,0,0,0,0,0,0,0,0); return 0; }
    ppos=pend=0; D123(Dos,-66,pf,g->at,-1); parents(w); err=-1;
    for(i=0;ok&&i<g->num;i++)
    {
        UBYTE *h; LONG size, n, dir; UWORD sum, c=0; ULONG f=0; STR x;
        if(!need(24)||!need(((UBYTE*)cbuf)[ppos]+2)){ ok=0; break; } h=(UBYTE*)cbuf+ppos; if(!head(h)){ ok=0; break; }
        size=le(h+11,4); n=h[21]; memcpy(nm,h+22,n); nm[n]=0; sum=le(h+22+n,2); dir=h[5]=='d'; ppos+=h[0]+2; if(n&&nm[n-1]=='/') nm[--n]=0;
        x=nm+rl; if(size<0||!pre(nm,rel)||(*x&&*x!='/'&&cmpi(x,".info"))||find(x,":",slen(x))>=0||find(x,"//",slen(x))>=0){ ok=0; break; }
        if(wl+slen(x)>250){ ok=0; err=0; break; } put(put(p,w),x);
        if(dir){ f=D1(Dos,-120,p); if(f) UnLock(f); else if(!*x||!exists(p)){ err=C(Dos,-132,0,0,0,0,0,0,0,0); ok=0; } continue; }
        if(*x!='.'||!exists(p)){ f=Open(p,1006); if(!f){ err=C(Dos,-132,0,0,0,0,0,0,0,0); ok=0; break; } if(*x=='.') icon=1; }
        doneK+=(ULONG)(size+1023)>>10;
        while(size>0)
        {
            LONG k; if(ppos==pend){ ppos=0; pend=Read(pf,cbuf,cbufLen); if(pend<=0){ pend=0; ok=0; break; } }
            k=pend-ppos; if(k>size) k=size; c=crc(c,(UBYTE*)cbuf+ppos,k); if(f&&Write(f,(UBYTE*)cbuf+ppos,k)!=k){ err=C(Dos,-132,0,0,0,0,0,0,0,0); ok=0; break; }
            ppos+=k; size-=k; if(size>0||!(i&7)){ doneK-=(ULONG)size>>10; progress(); doneK+=(ULONG)size>>10; } if(cancel){ ok=0; break; }
        }
        if(f&&!Close(f)&&ok){ err=C(Dos,-132,0,0,0,0,0,0,0,0); ok=0; } if(ok&&c!=sum) ok=0;
    }
    Close(pf); if(!ok&&icon){ put(put(p,w),".info"); Delete(p); } return ok;
}

/* Nur f\374r Schubladen, die dieses Programm gerade selbst angelegt hat */
static void removeDir(const char *d, int depth)
{
    int again=1; char *p=Alloc(400); LONG *fib=Alloc(260);
    while(p&&fib&&again&&depth<12)
    {
        ULONG l=Lock(d); again=0; if(!l) break;
        if(D12(Dos,-102,l,fib)&&D12(Dos,-108,l,fib)){ join(p,d,(STR)(fib+2)); UnLock(l); if(fib[1]>0) removeDir(p,depth+1); D12(Dos,-186,p,0); again=Delete(p)!=0 || !exists(p); } else UnLock(l);
    }
    if(p) Free(p); if(fib) Free(fib); Delete(d);
}

/* Ohne iGame sagen die Seiten von AGLaunch, was schon eingetragen ist. Die Spiele sind nach Titel sortiert, jede Seite wird nur einmal geladen */
static void aglListed(void)
{
    LONG i, n=0; int last=0; STR b=0; char *w;
    if(csv[0]) return; aglaunch(); if(agl!=1) return; w=Alloc(900); if(!w) return;
    for(i=0;i<count&&!cancel;i++)
    {
        struct Game *g=games[i]; struct Name *s; int c=letter(g->title), all=1; if(g->state!=EINTRAG) continue;
        if(c!=last){ if(b) Free(b); page(w,c); b=loadFile(w,&n,0); last=c; } if(!b) continue;
        target(w,g);
        for(s=g->slaves;s&&all;s=s->next) all=onPage(b,g,s->s,icon(w,s->s,w+300)?w+300:"",w+420);
        if(all) g->state=DA; msgs();
    }
    if(b) Free(b); Free(w);
}

static void row(struct Game *g)
{
    static const STR st[3]={"neu","nur eintragen","schon da"}; STR o=g->text; LONG i;
    o=put(o,g->mark?"[x] ":"[ ] "); cpy(o,g->title,37); if(g->twin){ i=slen(o); if(i<30) put(put(o+i," ("),""), cpy(o+i+2,leaf(g->rel),34-i), put(o+slen(o),")"); } i=slen(o); o+=i; for(;i<37;i++) *o++=' ';
    cpy(o,cmpi(g->genre,"Unknown")?g->genre:"",13); i=slen(o); o+=i; for(;i<13;i++) *o++=' '; put(o,st[g->state]);
}

static void show(int on)
{
    struct Tag t[2]; LONG i; t[1].t=0; t[1].d=0; t[0].t=GT+6;
    if(!win) return;
    t[0].d=(ULONG)~0UL; C(Gad,-42,0,0,0,0,gList,win,0,t); if(!on) return;
    { APTR prev=&list; list.head=&list.tail; list.tail=0; list.pred=&list; for(i=0;i<count;i++){ struct Game *g=games[i]; g->pred=prev; *(APTR*)prev=g; g->succ=&list.tail; list.pred=g; prev=g; } }
    t[0].d=(ULONG)&list; C(Gad,-42,0,0,0,0,gList,win,0,t);
}

static void sort(void)
{ LONG h=1,i,j; while(h<count) h=(h<<1)+h+1; for(;h>0;h=(ULONG)h/3) for(i=h;i<count;i++){ struct Game *g=games[i]; for(j=i;j>=h&&cmpi(games[j-h]->title,g->title)>0;j-=h) games[j]=games[j-h]; games[j]=g; } }

static int name(const char *p, STR o){ ULONG l=Lock(p); int ok=0; if(l){ ok=D123(Dos,-402,l,o,250)!=0; UnLock(l); } return ok; }

static void busy(int on)
{ struct Tag t[2]; if(!win||*(UWORD*)((UBYTE*)Int+20)<39) return; t[0].t=WA+0x35; t[0].d=on; t[1].t=0; t[1].d=0; C(Int,-816,0,0,0,0,win,t,0,0); }

static int isFile(const char *p){ LONG *f=Alloc(260); ULONG l=Lock(p); int r=0; if(l&&f&&D12(Dos,-102,l,f)) r=f[1]<0; if(l) UnLock(l); if(f) Free(f); return r; }

static void search(void)
{
    char a[260], b[260], t[160]; STR o; LONG i,n[3]={0,0,0}; int inside=0; const char *rel="";
    show(0); count=0; archives=dirs=0; cancel=0; memset(keys,0,sizeof keys); freeAll();
    if(!name(src,a)){ show(1); say("Die Schublade oder das Paket gibt es nicht."); return; }
    busy(1); say("Suche ..."); sorted();
    if(dst[0]&&name(dst,b)){ LONG l=slen(b); if(pre(a,b)&&(!a[l]||a[l]=='/'||b[l-1]==':')){ inside=1; rel=a+l; if(*rel=='/') rel++; } cpy(full,b,256); }
    /* Liegt das Ziel in der Quelle (zum Beispiel ganz Work:), werden vorhandene Spiele an ihrem Platz erkannt */
    why=0; if(isFile(src)){ if(!addPack(src)) why="Das ist kein Paket von EasyAmigaHDF. Andere Archive bitte vorher entpacken."; } else scan(src,rel,inside,0,0);
    if(!inside&&dst[0]){ char *q=Alloc(260); LONG l=slen(b); if(q){ for(i=0;i<count;i++) if(!games[i]->num&&name(games[i]->src,q)&&pre(q,b)&&q[l]=='/'){ games[i]->rel=dup(q+l+1); games[i]->state=EINTRAG; if(nomem) break; key(games[i],5,games[i]->rel,0); } Free(q); } }
    if(count&&!cancel&&!nomem){ say("Suche Titel und Genre ..."); database(); listed(); }
    if(nomem){ count=0; show(1); busy(0); say("Zu wenig Speicher. W\344hle eine Schublade mit weniger Spielen."); return; }
    sort(); for(i=1;i<count;i++) if(!cmpi(games[i]->title,games[i-1]->title)) games[i]->twin=games[i-1]->twin=1; aglListed(); for(i=0;i<count;i++){ struct Game *g=games[i]; g->mark=g->state!=DA; n[g->state]++; row(g); }
    show(1); busy(0);
    if(cancel){ cancel=0; say("Abgebrochen. Die Liste ist nicht vollst\344ndig."); return; }
    if(why){ say(why); return; }
    if(!count){ say(archives?"Nur gepackte Spiele gefunden. Bitte vorher entpacken.":"Hier sind keine WHDLoad-Spiele."); return; }
    o=num(t,n[NEU]); o=put(o,n[NEU]==1?" neues Spiel":" neue Spiele"); if(n[EINTRAG]){ o=put(o,", "); o=num(o,n[EINTRAG]); o=put(o," nur eintragen"); } if(n[DA]){ o=put(o,", "); o=num(o,n[DA]); o=put(o," schon da"); } if(archives){ o=put(o,", "); o=num(o,archives); o=put(o," gepackt (\374bersprungen)"); } say(t);
}

static ULONG freeK(const char *p)
{ LONG *d=Alloc(40); ULONG l=Lock(p), k=0; if(d&&l&&D12(Dos,-114,l,d)){ ULONG b=d[3]-d[4], s=(ULONG)d[5]>>9; k = s>1 ? b*(s>>1) : b>>1; } if(l) UnLock(l); if(d) Free(d); return k; }

/* igame.data ins Spiel legen, damit auch iGame selbst beim Einlesen den Titel kennt */
static STR line(STR o, const char *k, const char *v){ STR s=o; o=put(o,k); o=put(o,v); if(o-s>60) o=s+60; *o++='\n'; *o=0; return o; }
static void describe(struct Game *g)
{
    char p[300], y[12], pl[12]; STR b,o; if(g->own||!g->match) return; target(p,g); o=p+slen(p); put(o,"/igame.data"); if(exists(p)) return;
    b=Alloc(700); if(!b) return; y[0]=pl[0]=0; if(g->year>0) num(y,g->year); if(g->players>0) num(pl,g->players);
    o=line(b,"title=",g->title); o=line(o,"year=",y); o=line(o,"by=",g->by); o=line(o,"chipset=",g->chip); o=line(o,"genre=",g->genre); o=line(o,"players=",pl); o=put(o,"exe=\narguments=\n"); o=line(o,"lemon=",g->lemon); o=line(o,"hol=",g->hol); line(o,"pouet=",g->pouet);
    writeNew(p,b); Free(b);
}

static void go(void)
{
    LONG i, todo=0, copied=0, entered=0, failed=0, ig=0, ag=0, ru=0, nr=0; ULONG fr; char *w; STR o; static char bad[110]; int listErr=0;
    for(i=0;i<count;i++) if(games[i]->mark) todo++;
    if(!todo){ ask("Es ist kein Spiel angekreuzt.","Ok",0); return; }
    if(!dst[0]){ ask("Bitte eine Schublade zum Kopieren eintragen.","Ok",0); return; }
    if(!exists(dst)){ ULONG l=D1(Dos,-120,dst); if(!l){ ask("Die Schublade\n%s\ngibt es nicht und l\344\337t sich nicht anlegen.","Ok",dst); return; } UnLock(l); }
    igame(); aglaunch();
    while(csv[0]&&running()){ if(shell) break; if(!ask("iGame l\344uft noch und w\374rde die neue Liste\nbeim Beenden \374berschreiben.\nBitte erst iGame beenden.","Weiter|Abbrechen",0)) return; }
    if(agl==2 && ask("AGLaunch zeigt noch die Liste, die bei ClassicWB dabei ist.\nSoll es ab jetzt deine eigenen Spiele zeigen?\nDie alte Liste bleibt als Guides.alt erhalten.","Ja|Nein",0)) { if(!fresh()) agl=0; }
    w=Alloc(900); cbufLen=65536; cbuf=Alloc(cbufLen); if(!cbuf){ cbufLen=8192; cbuf=Alloc(cbufLen); }
    if(!w||!cbuf){ if(w) Free(w); ask("Zu wenig Speicher.","Ok",0); return; }
    cancel=0; busy(1); doneK=allK=files=0; aglNew=0; bad[0]=0; favs=0; favLen=0; say("Rechne aus, wie viel Platz n\366tig ist ...");
    for(i=0;i<count&&!cancel;i++) if(games[i]->mark&&games[i]->state==NEU) { if(games[i]->num){ allK+=games[i]->kb+2; files+=games[i]->num; } else allK+=sizeK(games[i]->src)+2; }
    fr=freeK(dst);
    if(!cancel && allK+files/2>fr){ char a[20], b[20]; APTR v[2]; num(a,allK/1024+1); num(b,fr/1024); v[0]=a; v[1]=b; busy(0); { struct Easy e; e.size=20; e.flags=0; e.title="EasyAddGames"; e.text="Der Platz reicht wohl nicht.\nGebraucht werden %s MB, frei sind %s MB."; e.gads="Trotzdem versuchen|Abbrechen"; if(shell) say("Der Platz reicht nicht."); if(shell || !C(Int,-588,0,0,0,0,win,&e,0,v)){ Free(w); Free(cbuf); say("Nichts kopiert."); return; } } busy(1); }
    for(i=0;i<count&&!cancel;i++)
    {
        struct Game *g=games[i]; int ok=1; if(!g->mark) continue; nr++;
        o=num(what,nr); *o++='/'; o=num(o,todo); *o++=' '; cpy(o,g->title,40);
        if(g->state==NEU)
        {
            LONG n; progress(); target(w,g);
            if(exists(w)){ ok=0; err=203; } else
            {
                if(!g->num) parents(w); ok = g->num ? copyPack(g,w) : copyDir(g->src,w,0);
                if(ok&&g->num) copied++;
                else if(ok)
                {
                    /* Das Icon der Schublade liegt daneben */
                    n=slen(g->src); if(g->src[n-1]!=':'){ memcpy(w+300,g->src,n); put(w+300+n,".info"); put(w+slen(w),".info"); if(exists(w+300)&&!exists(w)){ LONG *fib=Alloc(260); ULONG l=Lock(w+300); if(fib&&l&&D12(Dos,-102,l,fib)){ UnLock(l); l=0; copyFile(w+300,w,fib); } if(l) UnLock(l); if(fib) Free(fib); } }
                    copied++;
                }
                else removeDir(w,0);
            }
            if(cancel) break;
        }
        if(!ok){ if(!failed++) cpy(bad,g->title,100); if(err==221) break; continue; }
        describe(g);
        if(csv[0]){ if(toIgame(g)) ig++; else listErr=1; }
        if(agl==1){ if(toAgl(g)) ag++; else listErr=1; }
        { int k=toRun(g); if(k==1) ru++; else if(!k) listErr=1; }
        if(g->state!=NEU) entered++;
        g->state=DA; g->mark=0; row(g);
    }
    if(aglNew) if(!mainPage(aglNew)) listErr=1;
    Free(cbuf); Free(w); show(1); busy(0);
    { char t[200]; o=t; if(cancel) o=put(o,"Abgebrochen. "); o=num(o,copied); o=put(o,copied==1?" Spiel kopiert":" Spiele kopiert"); if(entered){ o=put(o,", "); o=num(o,entered); o=put(o," nur eingetragen"); } if(failed){ o=put(o,", "); o=num(o,failed); o=put(o," nicht"); }
      if(copied+entered) { STR nm[3]; int k=0, x; if(ig) nm[k++]="iGame"; if(ag) nm[k++]="AGLaunch"; if(ru) nm[k++]="RUN"; if(!k) o=put(o,". Keine Spieleliste gefunden."); else { o=put(o,". Jetzt in "); for(x=0;x<k;x++){ if(x) o=put(o,x==k-1?" und ":", "); o=put(o,nm[x]); } *o++='.'; *o=0; } } say(t); }
    cancel=0;
    if(failed) ask(err==221?"Der Datentr\344ger ist voll.\nNicht kopiert ab: %s":err==-1?"Nicht alles lie\337 sich kopieren.\nZuerst: %s\nDas Paket ist besch\344digt. Bitte noch einmal vom PC kopieren.":err==203?"Nicht alles lie\337 sich kopieren.\nZuerst: %s\nEine Schublade mit dem Namen gibt es schon.":"Nicht alles lie\337 sich kopieren.\nZuerst: %s\nHalbe Spiele hat EasyAddGames wieder gel\366scht.","Ok",bad);
    if(listErr) ask("Eine Spieleliste lie\337 sich nicht \344ndern.\nDie Spiele sind trotzdem da. In iGame hilft:\nrechte Amiga-Taste und R, dann liest es neu ein.","Ok",0);
}

/* ---------- Fenster ---------- */
static STR text(APTR g){ return **(STR **)((UBYTE*)g+34); }
static void readPaths(void)
{ STR s; LONG n; s=text(gSrc); while(*s==' ') s++; cpy(src,s,250); for(n=slen(src);n&&src[n-1]==' ';) src[--n]=0; s=text(gDst); while(*s==' ') s++; cpy(dst,s,200); for(n=slen(dst);n&&(dst[n-1]==' '||dst[n-1]=='/');) dst[--n]=0; }
static void setString(APTR g, STR s){ struct Tag t[2]; t[0].t=GT+45; t[0].d=(ULONG)s; t[1].t=0; t[1].d=0; C(Gad,-42,0,0,0,0,g,win,0,t); }

static int pick(STR title, STR path, LONG max, int files)
{
    char start[260];
    APTR asl=OpenLib("asl.library",37), r; struct Tag t[6]; int ok=0; if(!asl) return 0;
    t[0].t=GT+1; t[0].d=(ULONG)title; t[1].t=GT+2; t[1].d=(ULONG)win; t[2].t=GT+9; t[2].d=(ULONG)start; cpy(start,path,260); if(files&&isFile(path)){ STR q=leaf(start); if(q>start&&q[-1]=='/') q--; *q=0; } t[3].t=files?GT+1:GT+47; t[3].d=files?(ULONG)title:1; t[4].t=0; t[4].d=0;
    r=(APTR)C(asl,-48,0,0,0,0,t,0,0,0);
    if(r){ if(A01(asl,-60,r,0)){ STR d=((STR*)r)[2]; LONG n=slen(d); if(n&&n<max){ memcpy(path,d,n+1); if(files){ STR q=((STR*)r)[1]; if(q[0]&&n+slen(q)+2<max){ join(start,d,q); cpy(path,start,max); } } n=slen(path); if(path[n-1]=='/') path[n-1]=0; ok=1; } } A0(asl,-54,r); }
    CloseLib(asl); return ok;
}

static APTR mk(int kind, APTR prev, int x, int y, int w, int h, STR txt, int id, ULONG place, APTR vi, struct Tag *t)
{
    static struct TextAttr topaz={"topaz.font",8,0,0}; struct NewGadget g; g.x=x; g.y=y; g.w=w; g.h=h; g.text=txt; g.font=&topaz; g.id=id; g.flags=place; g.vi=vi; g.user=0;
    return (APTR)C(Gad,-30,kind,0,0,0,prev,&g,t,0);
}

/* W\344hrend der Arbeit: Esc, Schlie\337en und Beenden brechen ab */
static void msgs(void)
{
    UBYTE *m; APTR port;
    if(!win){ if(C(Sys,-306,0,0x1000,0,0,0,0,0,0)&0x1000) cancel=1; return; }
    port=*(APTR*)((UBYTE*)win+86);
    while((m=(UBYTE*)A0(Gad,-72,port)))
    {
        ULONG cl=*(ULONG*)(m+20); UWORD code=*(UWORD*)(m+24); UBYTE *ia=*(UBYTE**)(m+28); A1(Gad,-78,m);
        if(cl==4){ A0(Gad,-90,win); C(Gad,-96,1,0,0,0,win,0,0,0); }
        else if(cl==0x200||(cl==0x200000&&code==27)||(cl==0x40&&*(UWORD*)(ia+38)==G_QUIT)) cancel=1;
    }
}

static void gui(void)
{
    APTR scr=(APTR)A0(Int,-510,0), vi, gl=0, g; int top, quit=0, i, X, todo; struct Tag t[14]; UBYTE *m; static struct Tag none={0,0};
    if(!scr) return;
    vi=(APTR)A01(Gad,-126,scr,&none);
    if(vi)
    {
        top=((UBYTE*)scr)[35]+*(UWORD*)(*(UBYTE**)((UBYTE*)scr+40)+4)+1+5; X=((UBYTE*)scr)[36]+8;
        list.head=&list.tail; list.tail=0; list.pred=&list;
        g=(APTR)A0(Gad,-114,&gl);
        t[0].t=GT+45; t[0].d=(ULONG)src; t[1].t=GT+46; t[1].d=240; t[2].t=0;
        gSrc=g=mk(12,g,X+128,top,440,14,"Neue Spiele in",G_SRC,1,vi,t); g=mk(1,g,X+572,top,28,14,"...",G_SRCD,16,vi,&none);
        t[0].d=(ULONG)dst; t[1].d=200;
        gDst=g=mk(12,g,X+128,top+17,440,14,"Kopieren nach",G_DST,1,vi,t); g=mk(1,g,X+572,top+17,28,14,"...",G_DSTD,16,vi,&none);
        t[0].t=GT+6; t[0].d=(ULONG)&list; t[1].t=0;
        gList=g=mk(4,g,X,top+36,600,100,0,G_LIST,0,vi,t);
        t[0].t=GT+11; t[0].d=(ULONG)status; t[1].t=GT+57; t[1].d=1; t[2].t=0;
        gText=g=mk(13,g,X,top+138,600,13,0,0,0,vi,t);
        g=mk(1,g,X,top+155,200,15,"Kopieren und eintragen",G_GO,16,vi,&none);
        g=mk(1,g,X+208,top+155,72,15,"Alle",G_ALL,16,vi,&none); g=mk(1,g,X+288,top+155,72,15,"Keine",G_NONE,16,vi,&none);
        g=mk(1,g,X+368,top+155,72,15,"Hilfe",G_HELP,16,vi,&none); g=mk(1,g,X+500,top+155,100,15,"Beenden",G_QUIT,16,vi,&none);
        if(g)
        {
            i=0;
            #define T(a,b) t[i].t=(a); t[i++].d=(ULONG)(b)
            T(WA+1,0); T(WA+2,20); T(WA+3,X+600+8+((UBYTE*)scr)[37]); T(WA+4,top+155+15+5+((UBYTE*)scr)[38]);
            T(WA+7,0x40|0x20|0x10|8|4|0x200|0x200000|0x400000); T(WA+8,2|4|8|0x1000); T(WA+9,gl); T(WA+11,"EasyAddGames 1.3 by FrankyByte"); T(WA+22,scr); T(0,0);
            win=(APTR)A01(Int,-606,0,t);
        }
        if(!win) { shell=0; ask("Das Fenster geht nicht auf. Der Bildschirm mu\337\nmindestens 640 Punkte breit sein.","Ok",0); }
        else
        {
            APTR port=*(APTR*)((UBYTE*)win+86);
            A01(Gad,-84,win,0); if(src[0]) search(); else say("W\344hle oben das Paket vom PC oder eine Schublade mit Spielen.");
            while(!quit)
            {
                A0(Sys,-384,port); todo=0;
                while(!quit && !todo && (m=(UBYTE*)A0(Gad,-72,port)))
                {
                    ULONG cl=*(ULONG*)(m+20); UWORD code=*(UWORD*)(m+24); UBYTE *ia=*(UBYTE**)(m+28);
                    A1(Gad,-78,m);
                    if(cl==4){ A0(Gad,-90,win); C(Gad,-96,1,0,0,0,win,0,0,0); }
                    else if(cl==0x200 || (cl==0x200000 && code==27)) quit=1;
                    else if(cl==0x40) { todo=*(UWORD*)(ia+38); if(todo==G_LIST && code<count){ struct Game *q=games[code]; q->mark=!q->mark; row(q); { struct Tag z[3]; ULONG tp=0; z[0].t=GT+5; z[0].d=(ULONG)&tp; z[1].t=0; z[1].d=0; if(*(UWORD*)((UBYTE*)Gad+20)>=39) C(Gad,-174,0,0,0,0,gList,win,0,z); else tp = code>5?code-5:0; z[0].t=GT+6; z[0].d=(ULONG)~0UL; z[1].t=0; C(Gad,-42,0,0,0,0,gList,win,0,z); z[0].d=(ULONG)&list; z[1].t=GT+5; z[1].d=tp; z[2].t=0; z[2].d=0; C(Gad,-42,0,0,0,0,gList,win,0,z); } todo=0; } }
                }
                switch(todo)
                {
                    case G_SRC: readPaths(); if(src[0]) search(); break;
                    case G_DST: readPaths(); if(src[0]) search(); break;
                    case G_SRCD: readPaths(); if(pick("Schublade oder Paket (.lha)",src,240,1)){ setString(gSrc,src); search(); } break;
                    case G_DSTD: readPaths(); if(pick("Wohin kopieren?",dst,200,0)){ setString(gDst,dst); if(src[0]) search(); } break;
                    case G_GO: { char a[256], b[256]; cpy(a,src,256); cpy(b,dst,256); readPaths(); if(cmpi(a,src)||cmpi(b,dst)) search(); else go(); } break;
                    case G_ALL: case G_NONE: show(0); for(i=0;i<count;i++){ games[i]->mark = todo==G_ALL && games[i]->state!=DA; row(games[i]); } show(1); break;
                    case G_HELP: ask("Oben ein Paket vom PC (.lha aus EasyAmigaHDF) w\344hlen oder eine\nSchublade mit neuen Spielen: Netzlaufwerk, SD-Karte, CF-Karte\noder Festplatte. Unterschubladen werden mit durchsucht.\n\nEin Klick auf ein Spiel setzt das Kreuz oder nimmt es weg.\n\"Kopieren und eintragen\" kopiert die angekreuzten Spiele und\nschreibt sie in die Listen von iGame, AGLaunch und RUN.\n\nLiegen Spiele schon auf der Festplatte und fehlen nur in der\nListe, w\344hle oben dieselbe Schublade wie unten.\n\nVon jeder ge\344nderten Liste bleibt die alte als .bak.","Ok",0); break;
                    case G_QUIT: quit=1; break;
                }
            }
            show(0); A0(Int,-72,win); win=0;
        }
        A0(Gad,-36,gl); A0(Gad,-132,vi);
    }
    A01(Int,-516,0,scr);
}

__attribute__((used)) LONG main_(void)
{
    UBYTE *me; APTR wb=0; LONG rc=20; ULONG rd=0; LONG arg[3]={0,0,0};
    __asm__ volatile("move.l 4.w,%0" : "=r"(Sys));
    me=(UBYTE*)A1(Sys,-294,0);
    if(!*(ULONG*)(me+172)){ A0(Sys,-384,me+92); wb=(APTR)A0(Sys,-372,me+92); }
    Dos=OpenLib("dos.library",37); Int=OpenLib("intuition.library",37); Gad=OpenLib("gadtools.library",37);
    if(Dos && Int && Gad)
    {
        tables();
        if(!wb){ Out=C(Dos,-60,0,0,0,0,0,0,0,0); rd=D123(Dos,-798,"VON,NACH,ALLE/S",arg,0); if(rd){ if(arg[0]) cpy(src,(STR)arg[0],240); if(arg[1]) cpy(dst,(STR)arg[1],200); shell=arg[2]!=0; } }
        igame();
        if(!dst[0])
        {
            /* Vorschlag ohne Nachfrage nach einer fehlenden Diskette */
            APTR old=*(APTR*)(me+184); *(APTR*)(me+184)=(APTR)-1; put(dst, exists("Work:") ? "Work:Games" : exists("SYS:FrankyByte/Games") ? "SYS:FrankyByte/Games" : "SYS:Games"); *(APTR*)(me+184)=old;
        }
        if(wb||rd)
        {
            if(shell){ if(!src[0]) say("Aufruf: EasyAddGames VON schublade [NACH schublade] ALLE"); else { search(); if(count){ for(rc=0;rc<count;rc++) if(Out){ Write(Out,games[rc]->text,slen(games[rc]->text)); Write(Out,"\n",1); } go(); } rc=0; } }
            else { gui(); rc=0; }
        }
        else say("Aufruf: EasyAddGames VON schublade NACH schublade ALLE");
        freeAll(); if(games) Free(games); if(rd) D1(Dos,-858,rd);
    }
    if(Gad) CloseLib(Gad); if(Int) CloseLib(Int); if(Dos) CloseLib(Dos);
    if(wb){ C(Sys,-132,0,0,0,0,0,0,0,0); A1(Sys,-378,wb); }
    return rc;
}
static const char ver[] __attribute__((used)) = "$VER: EasyAddGames 1.3 (1.1.2027) by FrankyByte";
