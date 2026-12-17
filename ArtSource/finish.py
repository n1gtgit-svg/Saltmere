"""Generate periodic architectural materials at final resolution from seeded noise."""
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw
out=Path(__file__).resolve().parents[1]/'Assets/Resources/SaltmereVisuals/Textures'
rng=np.random.default_rng(8151)
def field(nx,ny):
 a=rng.standard_normal((ny,nx),dtype='f')
 im=Image.fromarray(np.pad(a,2,mode='wrap'))
 return np.asarray(im.resize((n,n),Image.Resampling.BICUBIC,box=(2,2,nx+2,ny+2)),dtype='f')
def axis(size):
 global x,y,n
 n=size
 x=np.arange(n,dtype='f')[None,:]
 y=x.T
def output(name,base,lum,relief,k):
 a=np.empty((n,n,3),'uint8')
 for j in range(3):a[:,:,j]=np.clip(lum+base[j],0,255)
 Image.fromarray(a).save(out/('SM_'+name+'_BaseColor.png'),compress_level=4)
 for start in range(0,n,256):
  rows=np.arange(start,start+256)
  dx=k*(np.roll(relief[rows],1,1)-np.roll(relief[rows],-1,1))
  dy=k*(relief[(rows+1)%n]-relief[rows-1])
  mag=127/np.sqrt(1+dx*dx+dy*dy)
  for j,m in enumerate([dx,dy,1]):a[rows,:,j]=127.8+m*mag
 Image.fromarray(a).save(out/('SM_'+name+'_Normal.png'),compress_level=4)
 print(name,n,flush=True)
def marble():
 axis(4096)
 w=field(8,8)+.4*field(21,19)+.13*field(65,49)+.052*field(164,198)
 vein=np.exp(-np.abs(w)*16)
 d=np.minimum(np.abs((x+256)%512-256),np.abs((y+256)%512-256))
 grout=np.exp(-.095*d*d)
 speck=field(1100,1100)
 shade=6*w-14*vein+speck*2+field(7,11)*3+field(70,50)*1.8-52*grout
 shade+=np.repeat(np.repeat(rng.uniform(-6,6,(8,8)).astype('f'),512,axis=0),512,axis=1)
 output('Travertine',(227,214,191),shade,-grout+.012*speck-.12*vein,.47)
def wall():
 axis(2048)
 grain=field(600,680)
 d=np.minimum(np.abs((x+256+256*((y//256)%2))%512-256),np.abs((y+128)%256-128))
 mortar=np.exp(-.059*d*d)
 chip=np.maximum(0,-grain-1.42)
 strata=field(16,123)*3+field(26,378)*2+field(12,9)*4
 lum=grain*3-47*mortar-16*chip+strata
 output('Ashlar',(220,213,196),lum,-mortar-.12*chip+grain*.022+strata*.004,.55)
def timber():
 axis(2048)
 warp=field(10,4)*2+field(35,12)*.39
 ring=np.sin(x*2*np.pi*89/n+warp)
 fibre=field(750,21)*.58+field(355,8)+field(1120,75)*.37
 seam=np.exp(-.18*((x+128)%256-128)**2)
 output('Veneer',(182,125,78),fibre*10+ring*6-53*seam+field(340,700)*2.1,fibre*.08+ring*.08-.76*seam,.32)
 b=field(127,10)+.67*field(392,41)+.31*field(721,95)
 fissure=np.maximum(0,abs(b)-1.12)
 output('Bark',(127,96,66),b*14-28*fissure+field(1200,1200)*5,b*.37-.65*fissure,.27)
 knot=field(4,23)*.9+field(12,52)*.3
 board=np.exp(-.28*((y+64)%128-64)**2)
 cut=np.exp(-.26*((x+512+((y//128)%4)*256)%1024-512)**2)
 pins=((np.abs((x+512+((y//128)%4)*256)%1024-512)-18)**2+(np.abs(y%128-64)-39)**2<18)
 grain=field(13,370)+field(39,1124)*.52+np.sin(y*2*np.pi*243/n+knot)
 values=grain*9+field(1130,1130)*3-88*board-55*cut-90*pins
 values+=np.repeat(rng.uniform(-11,11,(16,1)),128,axis=0)
 output('Deck',(172,132,91),values,grain*.07-.8*board-.5*cut-.72*pins,.44)
def plants():
 axis(2048)
 a=Image.new('L',(n,n),95);brush=ImageDraw.Draw(a)
 for i in range(22000):
  u,v=rng.uniform(-18,n+18,2);l=rng.uniform(11,28);angle=rng.uniform(0,6.28)
  direction=np.array([np.cos(angle),np.sin(angle)])*l
  right=np.array([-direction[1],direction[0]])
  points=[tuple(np.array([u,v])+direction*s+right*t) for s,t in [(1,0),(.25,.37),(-.48,.33),(-1,0),(-.42,-.35),(.34,-.31)]]
  val=int(rng.uniform(65,197))
  brush.polygon(points,val);brush.line((points[0],points[3]),min(val+31,255),1)
 f=np.asarray(a,dtype='f')-128
 output('Canopy',(150,184,114),f*.54+field(37,34)*8,f*.004,.21)
 swell=field(66,221)+field(117,61)*1.28+field(315,695)*.24+field(915,1055)*.045
 output('Swell',(60,146,164),swell*6,swell,.41)
marble();wall();timber();plants()
