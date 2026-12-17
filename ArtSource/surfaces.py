"""Generate periodic, metre-scaled surface maps for the Bay."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image
out=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals/Textures'
rng=np.random.default_rng(411)
n=2048
y,x=np.indices((n,n),dtype=np.float32)
def grain(r):
 a=rng.standard_normal((n,n),dtype=np.float32)
 if r:a=gaussian_filter(a,r,mode='wrap')
 return a/a.std()
def save(name,c,h,strength):
 dx,dy=[(np.roll(h,1,i)-np.roll(h,-1,i))*strength for i in [1,0]]
 b=np.stack([dx,-dy,np.ones_like(h)],2)
 b/=np.linalg.norm(b,axis=2,keepdims=True)
 for suffix,im in [('BaseColor',c),('Normal',127.5+b*127.5)]:
  Image.fromarray(im.clip(0,255).astype('uint8')).save(out/('SM_'+name+'_'+suffix+'.png'),compress_level=2)
a,b,c,d=grain(0),grain(.9),grain(4),grain(17)
def tint(rgb,v):return np.array(rgb,dtype='f')+v[:,:,None]
save('MarinaRoad',tint((103,108,113),a*9+b*10+c*3+d*4),a*.22+b*.65+c*.25,.24)
xx=x+256*((y//256)%2)
edge=np.minimum(256-abs(xx%512-256),128-abs(y%256-128))
joint=np.clip((edge+b*.46-1.6)/4,0,1)
v=rng.uniform(-7,7,(8,4))[(y//256).astype(int),(xx//512).astype(int)%4]
save('Limestone',tint((218,208,187),a*3+b*4+c*3+d*3+v-65*(1-joint)),joint*6+b*.17+c*.3,.32)
save('Dune',tint((239,214,174),a*8+b*5+c*2+d*3+3*np.sin(x*.06+3*np.sin(y*.009))),a*.21+b*.27+np.sin(x*.06+3*np.sin(y*.009)),.29)
save('Render',tint((243,239,227),a*3+b*3+c*1.5+d*2),a*.12+b*.38+c*.18,.24)
