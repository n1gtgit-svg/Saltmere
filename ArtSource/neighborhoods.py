"""Run after parks.py. Allocate courtyards only inside existing parcels."""
from pathlib import Path
import json
f=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(f.read_text())
if 'Courts' not in p:
 p['Courts']=[]
 lots=p['Lots']
 for l in list(lots):
  if min(l['W'],l['D'])>=6:continue
  if l['D']>=8:
   obstacles=[(o['X'],o['Z'],o['W'],o['D']) for k in ('Lots','Walks','Lanes','Greenways','Forecourts') for o in p[k] if o is not l]
   obstacles.extend((r['X'],r['Z'],16,14) for r in p['Blocks'])
   obstacles.extend((s['X'],s['Z']+s['Facing']*s['Depth']/2,s['Width'],s['Depth']) for s in p['Stores'])
   obstacles.extend((x,0,6,120) for x in [-75,-45,-15,15,45,75])
   obstacles.append((10,-10,4,2))
   if all(abs(x-l['X'])>=(w+6)/2+.36 or abs(z-l['Z'])>=(d+l['D'])/2+.1 for x,z,w,d in obstacles):
    l['W']=6
    continue
  lots.remove(l)
  p['Courts'].append(dict(l,Type=len(p['Courts'])%5))
 for x,z,y,t,dx,dz in [(-21,-188.5,0,3,0,1),(-45,147.5,0,4,0,1),(-428.5,-330,3,5,1,0),(278.5,-293,8,6,1,0)]:
  p['Parks'].append(dict(X=x,Z=z,Y=y,Type=t))
  p['Greenways'].append(dict(X=x+dx*11.5,Z=z+dz*9.5,Y=y,W=3.6 if dx else 2.4,D=3.6 if dz else 2.4))
 p['Groves']=[b for b in p['Groves'] if not any(abs(b['X']-a['X'])<a.get('W',22)/2+1.35 and abs(b['Z']-a['Z'])<a.get('D',18)/2+1.35 for a in p['Parks']+p['Greenways']+p['Lots']+p['Courts'])]
 assert len(set(b['Type'] for b in lots))==36
 f.write_text(json.dumps(p,indent=2)+'\n')
print(len(p['Lots']),len(p['Courts']))
if 'Length' not in p['Piers'][0]:
 for i,l in enumerate(p['Lots']):
  if l['Type']==29:
   if l['W']<9:l['Type']=[12,15,20,24,34][i%5]
   else:l['Front']=0
 for pier in p['Piers']:
  pier.update(Length=36,Half=6 if pier['X']<=0 else 4)
 for x,z,w,d in [(6,123,2.4,19),(3,132,8.4,2.4),(0,159,2.4,55),(78.5,130.5,1.8,34),(79.5,146,4,2)]:
  p['Greenways'].append(dict(X=x,Z=z,W=w,D=d,Y=0))
 p['Groves']=[b for b in p['Groves'] if not any(abs(b['X']-a['X'])<a['W']/2+1.6 and abs(b['Z']-a['Z'])<a['D']/2+1.6 for a in p['Greenways'])]
 f.write_text(json.dumps(p,indent=2)+'\n')

# These short connectors lead to storefronts, not the vehicle network.
for lane in p['Lanes']:
 if (lane['X'],lane['Z']) in [(305,-323.5),(-328,-323.5),(-328,-332.5),(-290,-243)]:
  lane['Pedestrian']=True
f.write_text(json.dumps(p,indent=2)+'\n')
