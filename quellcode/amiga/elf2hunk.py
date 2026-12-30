# macht aus der gelinkten ELF-Datei (alles in .text ab Adresse 0, Relokationen erhalten) ein Amiga-Programm
import sys,struct
d=open(sys.argv[1],'rb').read(); u=struct.unpack_from
off,=u('>I',d,32); n,sx=u('>HH',d,48); S=[u('>10I',d,off+40*i) for i in range(n)]
nm=lambda s:d[S[sx][4]+s[0]:].split(b'\0')[0].decode()
t=next(s for s in S if nm(s)=='.text'); code=d[t[4]:t[4]+t[5]] if t[1]!=8 else b'\0'*t[5]; code+=b'\0'*(-len(code)%4)
rel=[]
for s in S:
    if s[1]==4 and nm(s)=='.rela.text':
        for o in range(s[4],s[4]+s[5],12):
            a,i,_=u('>IIi',d,o); k=i&255
            if k==1: assert a%2==0; rel.append(a)
            elif k not in (0,4,5,6): sys.exit('Relokation %d'%k)
w=lambda *x:struct.pack('>%dI'%len(x),*x); L=len(code)//4
o=w(0x3F3,0,1,0,0,L,0x3E9,L)+code
if rel: o+=w(0x3EC,len(rel),0,*rel,0)
open(sys.argv[2],'wb').write(o+w(0x3F2)); print(len(o)+4,'Byte,',len(rel),'Relokationen')
