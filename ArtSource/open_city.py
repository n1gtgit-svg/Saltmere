"""Pedestrian links. Coordinates end at the edges of existing carriageways."""
import json
from pathlib import Path
path=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(path.read_text())
walks=p['Walks']=[]
def link(x,z,w,d,y=0):
 def hits(a,b,u,v):return abs(x-a)<(w+u)/2+.24 and abs(z-b)<(d+v)/2+.24
 if (any(hits(s['X'],s['Z']+s['Depth']*s['Facing']/2,s['Width'],s['Depth']) for s in p['Stores'])
     or any(hits(b['X'],b['Z'],16,14) for b in p["Blocks"]) or any(hits(v['X'],v['Z'],9,9) for v in p['Vans'])):
  print('reserved',x,z);return
 for key in ['Lots','Groves']:
  p[key]=[b for b in p[key] if not hits(b['X'],b['Z'],b.get('W',1.8),b.get('D',1.8))]
 walks.append(dict(X=x,Y=y,Z=z,W=w,D=d))
for x in [-30,1,30]:link(x,12,5,18)
for x in [0,60]:link(x,-12,6,18)
for x in [-60,30,61]:link(x,44.5,5,27)
for x in [-59,-30,0]:link(x,-44.5,5,27)
for side in [-1,1]:
 for z in [36,-38,88,-84]:link(side*128.25,z,27.5,4)
 for z in [50,-51,91,-93]:link(side*93.5,z,32,4)
 for z in [83,-86]:link(side*60,z,24,4)
 y=8 if side>0 else 3
 for z in [-284,-311]:link(side*377.25,z,51.5,4.5,y)
 for z in [-346,-377]:link(side*388.25,z,29.5,4.5,y)
 link(side*357.25,-368,22.5,4,y)
p['Lots']=[b for b in p['Lots'] if b['W']>=2.4 or abs(b['Z'])>12]
assert len({b['Type'] for b in p['Lots']})==30
path.write_text(json.dumps(p,indent=2)+'\n')
print(len(walks),len(p['Lots']))
