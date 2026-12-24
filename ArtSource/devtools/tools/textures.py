# Tileable detail maps: RG = tangent normal, B = height/occlusion, A = albedo variation
import numpy as np
from PIL import Image
N=512; OUT='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Textures/'
rng=np.random.default_rng(7)
y,x=np.mgrid[0:N,0:N]/N
def blurf(a,s):
    f=np.fft.fftfreq(N)*N; k=np.exp(-2*(np.pi*s/N)**2*(f[:,None]**2+f[None,:]**2)); return np.real(np.fft.ifft2(np.fft.fft2(a)*k))
def noise(s): n=blurf(rng.standard_normal((N,N)),s); return n/np.abs(n).max()
def warp(a,dx,dy):
    yi=(np.mgrid[0:N,0:N][0]+dy).astype(int)%N; xi=(np.mgrid[0:N,0:N][1]+dx).astype(int)%N; return a[yi,xi]
def fibres(n,length,ang=None,amp=1):
    a=np.zeros((N,N))
    for _ in range(n):
        px,py=rng.random(2)*N; t=rng.random()*np.pi*2 if ang is None else ang+rng.normal()*.25; c=rng.normal()*.03
        for _ in range(length): a[int(py)%N,int(px)%N]+=amp; px+=np.cos(t); py+=np.sin(t); t+=c
    return blurf(a,.7)
def save(name,h,alb,strength):
    h=(h-h.min())/(h.max()-h.min())
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*strength; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*strength
    l=np.sqrt(gx**2+gy**2+1); alb=(alb-alb.min())/(alb.max()-alb.min())
    im=np.stack([-gx/l*.5+.5, gy/l*.5+.5, h, alb],-1); Image.fromarray((np.clip(im,0,1)*255).astype(np.uint8)).save(OUT+name+'.png')
# woven canvas
n=32; u=x*n; v=y*n; cu,cv=np.floor(u).astype(int),np.floor(v).astype(int); fu,fv=u%1-.5,v%1-.5
over=(cu+cv)%2==0
warpT=np.sqrt(np.clip(1-(fu*2.1)**2,0,1))*(.65+.35*np.cos(fv*np.pi)); weft=np.sqrt(np.clip(1-(fv*2.1)**2,0,1))*(.65+.35*np.cos(fu*np.pi))
h=np.where(over,warpT,weft); jit=rng.random((n,n))
f=fibres(5000,14); h=warp(h,noise(24)*3,noise(24)*3)+f*.25/f.max()*3*.2
save('weave',h,jit[cv%n,cu%n]*.5+noise(3)*.35+noise(40)*.5,5)
# felt: matted fibres
f=fibres(26000,26); f=f/np.percentile(f,99.5); save('felt',np.clip(f,0,1.3)*.6+noise(5)*.35+noise(1.4)*.2,noise(30)*.6+noise(4)*.3+f*.12,4)
# yarn: u along strand, v around: twisted plies plus fine strands
p=3; ph=(x*4*1.0+y*p)%1; ply=np.sqrt(np.clip(1-((ph-.5)*2.02)**2,0,1)); fine=.5+.5*np.sin(2*np.pi*(x*12+y*24)+noise(12)*2)
save('yarn',ply+fine*.16+noise(1.2)*.14,ply*.55+fine*.2+noise(8)*.25,7)
# wood grain
g=np.sin(2*np.pi*(y*14+noise(60)*1.6))*.5+.5; s=blurf(rng.standard_normal((N,N)),1); s=blurf(np.repeat(rng.standard_normal((N,1)),N,1),1.2)
save('wood',g*.4+s/np.abs(s).max()*.35+noise(1)*.08,g*.6+s/np.abs(s).max()*.5+noise(20)*.3,3)
