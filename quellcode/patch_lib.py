# Passt Hst.Core/Hst.Amiga (MIT, Henrik Nørfjand Stengaard) an .NET Framework 4.8 an
import re,glob
def cut(src,sig):
    i=src.find(sig)
    if i<0: raise SystemExit('nicht gefunden: '+sig)
    j=src.index('{',i);d=0;k=j
    while True:
        if src[k]=='{':d+=1
        elif src[k]=='}':
            d-=1
            if d==0:break
        k+=1
    return src[:i]+src[k+1:]
B='lib/Hst.Amiga/FileSystems/'
for f,sigs in {
 B+'FastFileSystem/EntryStream.cs':['public override async ValueTask DisposeAsync()','public override int Read(Span<byte>','public override async ValueTask<int> ReadAsync(Memory','public override void Write(ReadOnlySpan','public override async ValueTask WriteAsync(ReadOnlyMemory'],
 B+'Pfs3/EntryStream.cs':['public override async ValueTask DisposeAsync()'],
 B+'SmartFileSystem/EntryStream.cs':['public override async ValueTask DisposeAsync()']}.items():
    s=open(f,encoding='utf-8-sig').read()
    for x in sigs:s=cut(s,x)
    open(f,'w',encoding='utf-8').write(s)
for f in glob.glob('lib/**/*.cs',recursive=True):
    s=open(f,encoding='utf-8-sig').read();o=s
    s=s.replace('async ValueTask DisposeAsync','async Task DisposeAsync')
    if s!=o:open(f,'w',encoding='utf-8').write(s)
