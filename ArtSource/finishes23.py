from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
out=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals/Textures'
rng=np.random.default_rng(23)
z,x=np.mgrid[:1024,:1024]
def field(scale):
 v=gaussian_filter(rng.normal(size=x.shape),scale,mode='wrap')
 return v/v.std()
for i,(key,tint) in enumerate([('Russet',[182,101,70]),('Peach',[222,164,119]),('Sage',[155,177,150]),('Shell',[221,212,190]),('Sheet',[104,139,145])]):
 dust=field(.8);patch=field(18);tone=dust*6+patch*4+field((45,5))*3
 relief=dust*.048
 if i in (0,3):
  w,h=(128,32) if not i else (256,128)
  seam=((x+z//h*(w//2))%w<3)|(z%h<3)
  grout=gaussian_filter(seam.astype(float),.8,mode='wrap')
  tone+=grout*(32 if not i else -19)+rng.normal(0,7,(1024//h,1024//w))[z//h,((x+z//h*(w//2))%1024)//w]
  relief-=grout*.54
 if i==4:
  folds=np.clip(np.sin(x*np.pi/32)*2,-1,1)
  relief=folds*3+dust*.01;tone+=14*folds
 n=np.dstack([np.roll(relief,1,1)-np.roll(relief,-1,1),np.roll(relief,1,0)-np.roll(relief,-1,0),np.ones_like(relief)])
 n/=np.linalg.norm(n,axis=2,keepdims=True)
 for suffix,arr in [('Normal',127.5*(n+1)),('BaseColor',tone[:,:,None]+tint)]:
  Image.fromarray(arr.clip(0,255).astype('uint8')).save(out/('SM_'+key+'_'+suffix+'.png'))
