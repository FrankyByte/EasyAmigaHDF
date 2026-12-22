# Eigenes Schubladen-Icon "FB" fuer Work:FrankyByte (4 Farben: 0 grau, 1 schwarz, 2 weiss, 3 blau)
import struct
W,H=60,26
F=["XXXXXX","XX....","XX....","XXXXX.","XX....","XX....","XX....","XX...."]
B=["XXXXX.","XX..XX","XX..XX","XXXXX.","XX..XX","XX..XX","XX..XX","XXXXX."]
def draw(sel):
    p=[[0]*W for _ in range(H)]
    def r(x0,y0,x1,y1,c):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): p[y][x]=c
    r(0,0,W-1,H-1,2); r(2,1,W-1,H-1,1); r(2,1,W-3,H-2,0)          # erhabener Rahmen
    r(6,3,W-7,H-4,1); r(8,4,W-7,H-4,2); r(8,4,W-9,H-5,1 if sel else 3) # Front
    for g,x in ((F,16),(B,32)):
        for y,row in enumerate(g):
            for i,ch in enumerate(row):
                if ch=='X':
                    for dx in (0,1): p[6+y][x+i*2+dx]=2
    r(24,17,35,17,2); r(24,18,35,18,0); r(24,19,35,19,1 if not sel else 3) # Griff
    ww=(W+15)//16; out=b''
    for pl in range(2):
        for row in p:
            v=0
            for x in range(ww*16): v=v<<1|((row[x]>>pl&1) if x<W else 0)
            out+=v.to_bytes(ww*2,'big')
    return struct.pack('>hhhhhIBBI',0,0,W,H,2,1,3,0,0)+out
NOPOS=0x80000000
gad=struct.pack('>IhhhhHHHIIIIIHI',0,0,0,W,H,6,3,1,1,1,0,0,0,0,1)
d=struct.pack('>HH',0xE310,1)+gad+struct.pack('>BBIIIIIII',2,0,0,0,NOPOS,NOPOS,1,0,4096)
nw=struct.pack('>hhhhBBIIIIIIIhhHHH',60,50,460,160,255,255,0,0x0240027F,0,0,0,0,0,90,40,65535,65535,1)
assert len(d)==78 and len(nw)==48
d+=nw+struct.pack('>II',0,0)+draw(0)+draw(1)+struct.pack('>IH',2,1)   # alles anzeigen, als Symbole
open('src/FrankyByte.info','wb').write(d); print(len(d))
