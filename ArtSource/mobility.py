"""Bake measured walking paths and paired lanes. Every sample is checked against server geometry."""
import sys,json,math
from pathlib import Path
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'Assets/StreamingAssets'))
import bay_shops as b
def clear(x,z):
 return b.land(x,z) and b.infrastructure(x,z) and b.clear(x,z) and not b.swimming(x,z)
routes=[]
def bake(points,car,count):
 samples=[];length=0
 for a,c in zip(points,points[1:]+points[:1]):
  size=math.dist(a,c)
  if size<.001:continue
  dx,dz=(c[0]-a[0])/size,(c[1]-a[1])/size
  steps=math.ceil(size/.4)
  for j in range(steps):
   x=a[0]+j*dx*size/steps;z=a[1]+j*dz*size/steps
   for w in ([-.92,0,.92] if car else [0]):
    if not clear(x-dz*w,z+dx*w):
     if car:print('blocked',round(x,2),round(z,2))
     return False
   samples.append(dict(x=round(x,4),y=round(length,4),z=round(z,4)))
   length+=size/steps
 routes.append(dict(Car=car,Count=count,Length=round(length,4),Samples=samples))
 return True
for h,v,r,forward in [(43.55,24,3.8,True),(46.45,28,6.7,False)]:
 points=[]
 for j,(sx,sz) in enumerate([(1,1),(1,-1),(-1,-1),(-1,1)]):
  for i in range(17):
   a=math.pi/2*(1-j-i/16)
   points.append((sx*(h-r)+r*math.cos(a),sz*(v-r)+r*math.sin(a)))
 assert bake(points if forward else points[::-1],True,6)
for a in b.PLAN['Walks']+b.PLAN['Greenways']:
 w,d=a['W'],a['D'];h=max(w,d)/2-2
 if h<5 or min(w,d)<2.35:continue
 points=[]
 for sign in [1,-1]:
  for i in range(10):
   phi=i*math.pi/9
   u=sign*(h+.51*math.sin(phi));v=sign*.51*math.cos(phi)
   points.append((a['X']+(u if w>d else v),a['Z']+(v if w>d else u)))
 bake(points,False,2 if h>9 else 1)
print(len(routes),sum(a['Count'] for a in routes))
(root/'Assets/Resources/CityRoutes.json').write_text(json.dumps(dict(Routes=routes),separators=(',',':')))
