"""Deterministic, seamless original surface maps for the 0.11.4 art pass."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image

OUT=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals/Textures'
N=1024
rng=np.random.default_rng(114)
y,x=np.indices((N,N),dtype=np.float32)
def noise(sig):
    z=rng.standard_normal((N,N),dtype=np.float32)
    if sig!=0:z=gaussian_filter(z,sig,mode='wrap')
    return z/(z.std()+1e-8)
def save(name,rgb,height,strength):
    dx=(np.roll(height,-1,1)-np.roll(height,1,1))*strength
    dy=(np.roll(height,-1,0)-np.roll(height,1,0))*strength
    normal=np.stack([-dx,dy,np.ones_like(dx)],axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    for suffix,data in [('BaseColor',rgb),('Normal',normal*127.5+127.5)]:
        Image.fromarray(np.uint8(np.clip(data,0,255))).save(OUT/f'SM_{name}_{suffix}.png')
def tint(rgb,v):return np.array(rgb,dtype=np.float32)+v[...,None]
a,b,c,d=noise(0),noise(.9),noise(4),noise(18)
# Teak: anisotropic grain, curved fibres and fine pores; no baked lighting.
warp=4*np.sin(2*np.pi*x/N)+2*np.sin(6*np.pi*x/N)+c*.16
fibres=np.sin((y+warp)*2*np.pi*38/N)+.45*np.sin((y+warp*1.6)*2*np.pi*77/N)
streak=gaussian_filter(rng.standard_normal((N,N),dtype=np.float32),(1.2,28),mode='wrap');streak/=streak.std()
v=fibres*5+streak*7+b*1.8+d*3
save('Wood',tint((183,139,92),v),fibres*.2+streak*.24+b*.04,.35)
# Palm bark: ring scars, fine vertical fibrous texture and irregular ridges.
rings=np.sin(2*np.pi*(y*19/N+.15*np.sin(2*np.pi*x/N)+.04*c))
scar=np.exp(-((rings-.92)/.17)**2)
vertical=gaussian_filter(rng.standard_normal((N,N),dtype=np.float32),(24,1.3),mode='wrap');vertical/=vertical.std()
save('PalmBark',tint((143,121,96),vertical*8+b*5+d*8-scar*19),vertical*.14+b*.12+scar*.75,.45)
# Leaves: subtle linear cellular structure, with broad natural variation.
veins=np.exp(-((np.sin(2*np.pi*x*22/N+.35*np.sin(2*np.pi*y*3/N)))/.22)**2)
save('LeafDetail',tint((127,157,86),b*3+d*7+veins*6),b*.05+veins*.18,.22)

# Directional, periodic wave normal map, separate from the dune material.
wave=np.zeros_like(x)
for kx,ky,amp,phase in [(9,3,.6,.4),(4,-11,.38,1.3),(19,7,.16,2.1),(8,17,.14,.8),(31,-9,.06,2.4),(43,23,.035,3.8)]:
    wave+=amp*np.sin(2*np.pi*(kx*x+ky*y)/N+phase)
save('SeaRipple',tint((75,140,159),wave*3),wave,3.2)
