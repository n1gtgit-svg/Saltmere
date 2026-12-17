"""Last layout pass. All coordinates in metres, local front is -Z."""
from pathlib import Path
import math,json,collections
path=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(path.read_text())
def box(o):return o['X'],o['Z'],o['W'],o['D']
def gap(a,b):
 x,z,w,d=a;u,v,s,t=b
 return math.hypot(max(0,abs(x-u)-(w+s)/2),max(0,abs(z-v)-(d+t)/2))
def build():
 lots=p['Lots']
 shops=[(s['X'],s['Z']+s['Facing']*s['Depth']/2,s['Width'],s['Depth']) for s in p['Stores']]
 blocks=[(o['X'],o['Z'],16,14) for o in p['Blocks']]
 keep=[]
 for o in sorted(lots,key=lambda r:(r['Type']!=29,-r['W']*r['D'])):
  if o['Type']!=29 and (any(gap(box(o),box(b))<(6 if o['Y']==3 else 4) for b in keep) or
                         any(gap(box(o),b)<2.2 for b in shops+blocks)):continue
  keep.append(o)
 removed=[o for o in lots if o not in keep]
 p['Lots']=[o for o in lots if o in keep]
 roads=[box(o) for k in ('Lanes','Greenways','Walks','Forecourts') for o in p[k]]
 reserved=roads+blocks+shops+[box(o) for o in p['Courts']]+[(0,0,168,149),(164,36,37,29),(318,-294,54,22),(-328,-294,35,18)]
 for k,w,d in [('Parks',22,18),('Vans',10,10),('Jumps',40,9),('Groves',2,2)]:
  reserved.extend((o['X'],o['Z'],w,d) for o in p[k])
 for side in (-1,1):
  reserved.extend([(328*side,-328,99,23),(328*side,-348,12,42)])
  reserved.extend((side*(158+94*i/100),-114-204*i/100,14,14) for i in range(101))
 reserved.extend((x,-442+28*(x/328)**2,15,14) for x in range(-328,329,5))
 reserved.extend((e['X'],e['Z']+40,13,84) for e in p['Exits'])
 reserved.extend((e['X'],e['Z']+18,15,40) for e in p['Piers'])
 for s in p['Stores']:reserved.append((s['X'],s['Z']-s['Facing']*3.25,s['Width']+2,7.5))
 fences=p['Fences']=[]; paths=p['GardenPaths']=[]; beds=p['Beds']=[]
 def item(b,t):
  return dict(X=round(b[0],4),Z=round(b[1],4),W=round(b[2],4),D=round(b[3],4),Y=o['Y'],Type=t,Front=o['Front'])
 homes=[]
 for o in sorted(keep,key=lambda b:b['Y']!=3):
  if o['Type']==29:continue
  if o['Y']!=3 and int(abs(o['X']*3+o['Z']*7))%5>=2:continue
  x,z,w,d=box(o);f=o['Front']
  dx,dz=[(0,-1),(-1,0),(0,1),(1,0)][f]
  a,h=(w/2,d/2) if f%2==0 else (d/2,w/2)
  def local(u,v,s,t):
   return (x-dz*u+dx*v,z+dx*u+dz*v,*((s,t) if f%2==0 else (t,s)))
  near=[b for b in reserved+[box(l) for l in keep if l!=o] if gap(box(o),b)<10]
  def free(b):return all(gap(b,r)>.46 for r in near)
  depth=next((v for v in [5,4,3.2,2.6,2.1] if free(local(0,h+v/2,2*a,v))),0)
  if not depth:continue
  n=len(homes);style=(n+int(abs(x)))%4
  o['Type']=36+n%4;homes.append(o)
  v=h+depth-.36
  paths.append(item(local(0,h+depth/2,1.52,depth),style))
  for sign in (-1,1):
   edge=a+next((r for r in [3.6,2.5,1.6] if free(local(sign*(a+r/2),depth/2,r,2*h+depth))),-.16)
   def rail(b):
    fences.append(item(b,style));reserved.append(b)
   rail(local(sign*(edge+1.15)/2,v,edge-1.15,.18))
   if edge>a:
    end=-h+.18
    rail(local(edge*sign,(v+end)/2,.18,v-end))
    if edge>a+2:
     beds.append(item(local(sign*(edge-.98),-h+1.6,1.35,2.45),2 if sign==1 else 3))
   elif depth>=3:rail(local(sign*edge,h+(depth+.2)/2,.18,depth-.92))
   beds.append(item(local(sign*(1.12+edge)/2,v-.85,min(edge-1.46,2.6),.83),(style+(sign==1))%2))
  reserved.append(local(0,h+depth/2,2*a,depth))
 # Retain the full urban catalogue away from the cottages.
 counts=collections.Counter(o['Type'] for o in keep)
 for t in range(36):
  if not counts[t]:
   r=next(o for o in keep if o['Type']<29 and counts[o['Type']]>1 and o['Y']!=3)
   counts[r['Type']]-=1;r['Type']=t;counts[t]+=1
 pockets=p['PocketGardens']=[]
 for i,o in enumerate(removed):
  x,z,w,d=box(o)
  if min(w,d)<6 or any(gap(box(o),b)<.28 for b in reserved) or any(gap(box(o),box(b))<.8 for b in keep):continue
  if i%3==0:continue
  pockets.append(item((x,z,6,6),len(pockets)%3))
  reserved.append(box(o))
 print('remaining',len(keep),'homes',collections.Counter(o['Y'] for o in homes),'pockets',len(pockets),'fences',len(fences))
 path.write_text(json.dumps(p,indent=2)+'\n')
if 'GardenPaths' not in p:build()
