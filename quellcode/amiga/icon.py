# Icon fuer WHDPrefs: eine Taste mit ESC und ein Joystick, 4 Farben der Workbench (grau, schwarz, weiss, blau)
import struct,sys
W,H=52,22; p=[[0]*W for _ in range(H)]
def box(x0,y0,x1,y1,c):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): p[y][x]=c
def frame():
    for x in range(W): p[0][x]=2; p[H-1][x]=1
    for y in range(H): p[y][0]=2; p[y][W-1]=1
frame(); box(4,3,30,18,1); box(4,3,29,17,2); box(6,4,27,14,3)
F={'E':['1111','1000','1110','1000','1111'],'S':['0111','1000','0110','0001','1110'],'C':['0111','1000','1000','1000','0111']}
for i,c in enumerate('ESC'):
    for y,r in enumerate(F[c]):
        for x,b in enumerate(r):
            if b=='1': p[7+y][9+i*6+x]=2
box(35,14,47,18,1); box(36,14,46,17,3); box(40,6,42,13,1); box(39,3,43,7,1); box(40,3,42,6,2); box(44,12,46,13,2)
w=(W+15)//16; pl=b''
for b in (0,1):
    for r in p:
        r=r+[0]*(w*16-W); pl+=b''.join(struct.pack('>H',sum(((r[k*16+j]>>b)&1)<<(15-j) for j in range(16))) for k in range(w))
img=struct.pack('>hhhhhIBBI',0,0,W,H,2,1,3,0,0)+pl
gad=struct.pack('>IhhhhHHHIIIiIHI',0,0,0,W,H,4,3,1,1,0,0,0,0,0,1)
open('WHDPrefs.info','wb').write(struct.pack('>HH',0xE310,1)+gad+struct.pack('>BBIIiiIIi',3,0,0,0,-0x80000000,-0x80000000,0,0,8192)+img)
