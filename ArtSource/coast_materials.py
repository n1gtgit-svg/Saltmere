"""Periodic grain, bark, foliage and capillary wave normals. Offline only."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image,ImageDraw
out=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals/Textures'
rng=np.random.default_rng(42)
n=1024
y,x=np.indices((n,n),dtype='f')
def noise(s):
 a=gaussian_filter(rng.standard_normal(x.shape,dtype='f'),s,mode='wrap')
 return a/a.std()
def texture(name,rgb,h,k):
 if rgb is not None:Image.fromarray(np.clip(rgb,0,255).astype('uint8')).save(out/('SM_'+name+'_BaseColor.png'))
 dx,dy=[(np.roll(h,1,i)-np.roll(h,-1,i))*k for i in [1,0]]
 b=np.stack((dx,-dy,np.ones_like(h)),2)
 b/=np.linalg.norm(b,axis=2,keepdims=True)
 Image.fromarray((127.5+b*127.5).astype('uint8')).save(out/('SM_'+name+'_Normal.png'))
def tone(c,a):return np.array(c)+a[:,:,None]
t=y+noise((6,34))*1.6
board=np.minimum(y%64,64-y%64)
fiber=noise((.65,13))*.55+noise((3,45))*.45+.32*np.sin(t*1.74)
gaps=np.exp(-board**2/3)
pins=np.minimum(x%256,256-x%256)**2+(np.abs(y%64-32)-20)**2<6
grain=fiber*13+noise(0)*4+np.repeat(rng.uniform(-12,12,16),64)[:,None]-gaps*81-pins*73
texture('Deck',tone((177,134,92),grain),fiber*.11-gaps*.8-pins*.2,.36)
b=noise((42,3))+.6*noise((13,1))+.45*noise((3,.6))
texture('Bark',tone((117,87,63),b*14+noise(0)*4),b,.16)
leaf=Image.new('L',(n,n),92);d=ImageDraw.Draw(leaf)
for j in range(11800):
 a=rng.uniform(0,6.28);r=rng.uniform(5,19)
 u,v=rng.uniform(0,n,2)
 col=int(rng.uniform(65,200))
 for i in ([0,n] if u<20 else [0,-n] if u>n-20 else [0]):
  for k in ([0,n] if v<20 else [0,-n] if v>n-20 else [0]):
   d.polygon([(u+i+r*(l*np.cos(a)-m*np.sin(a)),v+k+r*(l*np.sin(a)+m*np.cos(a))) for l,m in [(1,0),(.1,.45),(-.6,.33),(-1,0),(-.1,-.46)]],col)
f=gaussian_filter(np.array(leaf,dtype='f'),.85,mode='wrap')
texture('Canopy',tone((150,183,101),(f-125)*.44+noise(23)*11),f,.003)
w=noise((4,14))*.6+noise((12,8))+noise((2,4))*.16+noise((1,1.3))*.055
texture('Swell',None,w,.52)
# Honed stone and vertical oak veneer for shop walls.
tile=np.minimum(np.minimum(x%256,256-x%256),np.minimum(y%256,256-y%256))
line=np.exp(-tile*tile/1.5)
variation=noise(19)*2.8+noise(4)*1.8+noise(1)*1.5+noise(0)*1.1
chips=np.repeat(np.repeat(rng.uniform(-5,5,(4,4)),256,axis=0),256,axis=1)
texture('Travertine',tone((222,206,182),variation-line*53+chips),variation*.012-.51*line,.31)
veneer=noise((55,2))*.7+noise((14,.85))*.3+.26*np.sin(x*.88+noise((48,9))*2)
seam=np.minimum(x%128,128-x%128)
vline=np.exp(-seam**2/1.45)
texture('Veneer',tone((167,113,70),veneer*14-43*vline),veneer*.12-.42*vline,.3)
