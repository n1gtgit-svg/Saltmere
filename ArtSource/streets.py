"""Smooth the union of street footprints in metres. Bake a linear distance field per island."""
from pathlib import Path
import numpy as np,json
from scipy.ndimage import gaussian_filter,distance_transform_edt
a=Path(__file__).resolve().parents[1]/'Assets'
p=json.loads((a/'StreamingAssets/bay_shops.json').read_text())
for h,cx,cz,size in [(0,0,0,416),(3,-328,-344,288),(8,328,-344,288)]:
 n=size*6
 mask=np.zeros((n,n),np.uint8)
 def fill(x,z,w,d):
  x=round((x-cx+size/2)*6);z=round((z-cz+size/2)*6)
  mask[z-round(d*3):z+round(d*3),x-round(w*3):x+round(w*3)]=1
 for b in p['Lanes']+p['Forecourts']:
  if b['Y']==h and not b.get('Pedestrian'):fill(b['X'],b['Z'],b['W'],b['D'])

 if not h:
  for z in [-26,0,26]:fill(0,z,165,10 if z else 6)
  for x in [-75,-45,-15,15,45,75]:
   fill(x,-30,6,60)
   if x!=-15:fill(x,30,6,60)
   else:fill(x,45.5,6,29)
  for z in [-58.2,58.2]:fill(0,z,149,3.4)
  for b in p['Blocks']:
   if b['Open'] and not b['Y']:fill(b['X'],b['Z'],6,30)
  fill(30,64,8.8,12);fill(37.5,58.4,15,7)
 else:
  fill(cx,-328,96,7)
  fill(cx,-365,11,15)
  fill(-316.5 if h==3 else 328,-344,6.2,32)
  if h==3:fill(-322.25,-360,17.7,6)
  else:fill(295,-308,5.9,37)

 # Bake the abutments into the same mask as the streets before rounding.
 # Coordinates are local to the city, with +Z pointing north.
 def throat(x,z,dx,dz,half):
  scale=np.hypot(dx,dz);dx/=scale;dz/=scale
  u=round((x-cx+size/2)*6);v=round((z-cz+size/2)*6)
  rows,cols=np.ogrid[-84:84,-84:84]
  xx=(cols+.5)/6;zz=(rows+.5)/6
  along=xx*dx+zz*dz
  width=np.abs(zz*dx-xx*dz)
  mask[v-84:v+84,u-84:u+84][(along>=-5)&(along<=2)&(width<=half)]=1
 for side in (-1,1):
  half=5 if side>0 else 3
  if not h:throat(158*side,-114,94*side,-204,half)
  elif cx*side>0:
   throat(252*side,-318,-94*side,204,half)
   # Turn onto the bypass using its actual tangent, with a continuous radius.
   throat(cx,-414,-side,-56/328,3.55)
   fill(cx,-414,7.2,8)
 if h==8:fill(295,-292,6,8)
 # 1.05 metre convolution rounds inside and outside corners and tapered mergers.
 soft=gaussian_filter(mask.astype('f'),6.3)
 inner=soft>.465
 dist=(distance_transform_edt(~inner)-distance_transform_edt(inner))/6
 dist=gaussian_filter(dist,2.4)
 # Keep the parking bays rectangular without sharpening through junctions.
 def parking(x,z,w,d):
  col=round((x-cx+size/2)*6);row=round((z-cz+size/2)*6)
  xx=round(w*3)+21;zz=round(d*3)+21
  region=dist[row-zz:row+zz,col-xx:col+xx]
  a,b=np.ogrid[-zz:zz,-xx:xx]
  u=np.abs(a+.5)/6-d/2;v=np.abs(b+.5)/6-w/2
  box=np.hypot(np.maximum(u,0),np.maximum(v,0))+np.minimum(np.maximum(u,v),0)
  np.minimum(region,box,out=region)
 for block in p['Blocks']:
  if block['Y']==h and block['Open']:parking(block['X'],block['Z'],15.8,13.8)
 if h:parking(cx,-365,11,15)
 else:parking(30,64,8.8,12)
 for yard in p['Forecourts']:
  if yard['Y']==h and min(yard['W'],yard['D'])>=10:parking(yard['X'],yard['Z'],yard['W'],yard['D'])
 if h==8:
  # The garage ramp descends beneath the terrain east of x = 298.
  dist[round((-297-cz+size/2)*6):round((-287-cz+size/2)*6),round((298-cx+size/2)*6):round((340-cx+size/2)*6)]=4
 field=np.clip(128+dist*40,0,255).astype('uint8')
 # Store only active 8 m tiles, with 1 texel of guard band. Rows grow north.
 out=a/'Resources'/('Streets%d.bytes'%h)
 field=np.pad(field,1,constant_values=255)
 with out.open('wb') as f:
  for j in range(0,n,48):
   for i in range(0,n,48):
    tile=field[j:j+50,i:i+50]
    if tile.min()<207:f.write(bytes([i//48,j//48])+tile.tobytes())
 print(h,out.stat().st_size//2502)
