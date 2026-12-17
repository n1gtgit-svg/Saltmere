"""Generate seamless material maps and original UI symbols."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
root=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals'
for key in ('camera','radio','perfume','shades','plate','disc'):
 im=Image.new('RGBA',(192,192));d=ImageDraw.Draw(im);white='white'
 def frame(box,r=10):d.rounded_rectangle(box,r,outline=white,width=10)
 def ring(x,y,r):d.ellipse((x-r,y-r,x+r,y+r),outline=white,width=10)
 if key=='disc':d.ellipse((1,1,190,190),fill=white)
 if key=='plate':
  for off in (27,0):d.line([(34+off,45+off),(59+off,18+off),(106+off,18+off),(131+off,45+off),(131+off,140+off),(34+off,140+off),(34+off,45+off)],fill=white,width=10,joint='curve')
 if key=='camera':
  frame((12,49,180,158));ring(96,103,39);frame((62,29,129,57));d.ellipse((146,64,160,78),fill=white)
 if key=='radio':
  frame((14,63,178,160));ring(67,112,30);d.line((32,59,141,18),white,9)
  for y in (90,110,130):d.line((118,y,154,y),white,8)
 if key=='perfume':
  frame((47,71,145,167),18);frame((73,34,119,70));d.line((96,39,96,23,147,23),white,10);frame((67,104,126,133))
 if key=='shades':
  for x in (51,140):ring(x,107,38);d.line((x-35,85,x-18,42,x+6,42),white,9)
  d.line((85,97,107,97),white,9)
 im.resize((96,96),Image.Resampling.LANCZOS).save(root/'UI'/(key+'.png'))
rng=np.random.default_rng(1160)
n=1024
v,u=np.mgrid[:n,:n].astype('f')/n
def noise(s):
 a=gaussian_filter(rng.standard_normal((n,n),dtype='f'),s,mode='wrap')
 return a/a.std()
def mat(key,color,h):
 dx,dz=[(np.roll(h,1,i)-np.roll(h,-1,i)) for i in [1,0]]
 normal=np.dstack((dx,dz,np.ones_like(dx)))
 normal/=np.linalg.norm(normal,axis=2,keepdims=True)
 for suffix,arr in [('BaseColor',color),('Normal',(normal+1)*127.5)]:
  Image.fromarray(arr.clip(0,255).astype('uint8')).save(root/'Textures'/('SM_'+key+'_'+suffix+'.png'))
fine=noise(.65)
grain=noise((.9,22))
g=np.sin(6.283*(v*62+1.6*np.cos(6.283*u)+.1*grain))
tone=grain*9+g*6+noise((4,42))*6+fine*3
mat('Teak',np.dstack((204+tone,169+tone,123+tone)),tone*.004)
h=noise(1)*.025+fine*.05
tone=noise(16)*7+fine*9-35*(fine< -2)
mat('Limewash',np.dstack((232+tone,224+tone,208+tone)),h)
# Three directional fibres and broad variations of moisture.
f=noise((3,.59));cross=noise((.52,2.4))
dry=noise(52)
t=6*dry+5*noise(7)+f*11+cross*8+fine*6
mat('ParkTurf',np.dstack((88+t+dry*5,121+t,64+t*.7)),.06*f+.035*cross+.022*fine)
n=2048;fine=noise(.65)
pores=noise(1.3);stain=noise((49,12))
vessel=gaussian_filter((pores<-1.95).astype('f'),.7,mode='wrap')
tone=stain*4+noise(38)*6+fine*7-34*vessel
mat('HarbourPlaster',np.dstack((207+tone,191+tone,161+tone)),.035*pores-.26*vessel+.024*fine)
