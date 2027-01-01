# Icon fuer EasyAddGames: ein Joystick und ein Pluszeichen, 4 Farben der Workbench (grau, schwarz, weiss, blau)
import struct
W,H=52,22; p=[[0]*W for _ in range(H)]
def box(x0,y0,x1,y1,c):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): p[y][x]=c
for x in range(W): p[0][x]=2; p[H-1][x]=1
for y in range(H): p[y][0]=2; p[y][W-1]=1
box(6,14,26,18,1); box(7,14,25,17,3); box(14,6,17,13,1); box(12,3,19,7,1); box(13,3,18,6,2); box(21,12,23,13,2)
box(36,5,41,17,1); box(32,9,46,14,1); box(36,5,40,16,3); box(32,9,45,13,3); box(37,5,37,16,2); box(32,9,45,9,2)
w=(W+15)//16; pl=b''
for b in (0,1):
    for r in p:
        r=r+[0]*(w*16-W); pl+=b''.join(struct.pack('>H',sum(((r[k*16+j]>>b)&1)<<(15-j) for j in range(16))) for k in range(w))
img=struct.pack('>hhhhhIBBI',0,0,W,H,2,1,3,0,0)+pl
gad=struct.pack('>IhhhhHHHIIIiIHI',0,0,0,W,H,4,3,1,1,0,0,0,0,0,1)
open('EasyAddGames.info','wb').write(struct.pack('>HH',0xE310,1)+gad+struct.pack('>BBIIiiIIi',3,0,0,0,-0x80000000,-0x80000000,0,0,16384)+img)
