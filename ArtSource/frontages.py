"""Orient one entrance per decorative building. Keep footprints and server bounds unchanged."""
import json,math
from pathlib import Path
path=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
plan=json.loads(path.read_text())
plan["Piers"]=[dict(X=-60,Z=233),dict(X=0,Z=186),dict(X=80,Z=147)]
for r in plan["Lanes"]:
 if r["X"]==-64 and r["Z"]==77:r.update(X=-54,W=46)
roads=[(l['X'],l['Z'],l['W'],l['D']) for l in plan['Lanes']+plan['Walks']]
roads.extend([(0,z,165,6 if z==0 else 10) for z in (-26,0,26)])
roads.extend([(x,0,6,120) for x in (-75,-45,15,45,75)])
roads.extend([(0,z,144,3.4) for z in (-58,58)])
roads.extend([(x,-328,96,7) for x in (-328,328)])
solids=[(l['X'],l['Z'],l['W'],l['D']) for l in plan['Lots']]
solids.extend((s['X'],s['Z']+s['Facing']*s['Depth']/2,s['Width'],s['Depth']) for s in plan['Stores'])
solids.extend((b['X'],b['Z'],16,14) for b in plan['Blocks'])
for i,b in enumerate(plan['Lots']):
 x,z,w,d=solids[i]
 def score(face):
  dx,dz=[(0,-1),(-1,0),(0,1),(1,0)][face]
  X=x+dx*w/2;Z=z+dz*d/2
  gap=60
  for j,(u,v,a,h) in enumerate(solids):
   if j==i:continue
   cross=abs(u-X)-a/2 if dz else abs(v-Z)-h/2
   ahead=(u-X)*dx+(v-Z)*dz-(a if dx else h)/2
   if cross<.92 and ahead>=-.01:gap=min(gap,ahead)
  def distance(r):
   u,v,a,h=r
   away=(u-X)*dx+(v-Z)*dz
   return math.hypot(max(0,abs(X-u)-a/2),max(0,abs(Z-v)-h/2))+(18 if away<0 else 0)
  return (gap<2.1, max(0,2.1-gap),min(map(distance,roads))+.22*face)
 b['Front']=min(range(4),key=score)
path.write_text(json.dumps(plan,indent=2)+'\n')
print([sum(b['Front']==i for b in plan['Lots']) for i in range(4)])
