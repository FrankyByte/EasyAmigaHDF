from PIL import Image, ImageDraw
def f(n):
    s=n*4; im=Image.new('RGBA',(s,s),(0,0,0,0)); d=ImageDraw.Draw(im); u=s/32
    d.rounded_rectangle([2*u,7*u,30*u,25*u],3*u,fill=(68,105,145)); d.rounded_rectangle([4*u,9*u,28*u,18*u],2*u,fill=(232,232,232))
    d.rectangle([6*u,12*u,17*u,14*u],fill=(163,32,26)); d.ellipse([23*u,20*u,26*u,23*u],fill=(80,220,120)); d.rectangle([5*u,21*u,15*u,22.4*u],fill=(212,160,23))
    return im.resize((n,n),Image.LANCZOS)
f(256).save('src/icon.ico',append_images=[f(k) for k in (16,24,32,48,64)],sizes=[(k,k) for k in (16,24,32,48,64,256)])
