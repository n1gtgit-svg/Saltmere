"""Generate BayLayout 12 in metres. Keep original city blocks at 1:1 scale."""
import json, math, random
from pathlib import Path
src=Path(__file__).parent
plan=json.loads((src/'core13.json').read_text())
rng=random.Random(741)
coasts=plan['Shores']
for c in coasts:
 for k in ('R',):c[k]=[2*r for r in c[k]]
 for k in ('Run','X','Z'):c[k]*=2
for e in plan['Exits']:
 e['X']*=2;e['Z']*=2
for key in ('Stores','Lots','Blocks','Lanes'):
 for o in plan[key]:
  side=0 if abs(o['X'])<110 else 1 if o['X']>0 else -1
  o.update(X=o['X']+side*164,Z=o['Z']-328*abs(side),Y={0:0,1:8,-1:3}[side])
for t in plan['Groves']:
 t.update(X=t['X']*2,Z=t['Z']*2,Y=coasts[t['Type']]['Height'])
def dry(x,z,y,pad=0):
 c=next(c for c in coasts if c['Height']==y)
 u,v=x-c['X'],z-c['Z']
 a=math.atan2(v,u)*480/math.tau;i=math.floor(a)
 return math.hypot(u,v)+pad<c['R'][i]+(a-i)*(c['R'][(i+1)%480]-c['R'][i])
def road(x,z,X,Z,y=0,w=7):
 assert x==X or z==Z
 plan['Lanes'].append(dict(X=(x+X)/2,Z=(z+Z)/2,Y=y,W=abs(X-x)+w,D=abs(Z-z)+w,New=1))
# Two outer boulevards and waterfront connectors
for s in [-1,1]:
 road(-147,s*110,147,s*110)
 road(s*145,-110,s*145,110)
 road(s*82,0,s*145,0)
 road(s*75,-59,s*75,-110)
 road(s*75,78 if s<0 else 71,s*75,110)
 road(s*145,-110,s*158,-110)
 road(s*158,-110,s*158,-114)
 road(s*112,-110,s*112,110,w=5)
 road(s*112,67,s*145,67,w=5)
 road(s*112,-62,s*145,-62,w=5)
road(60,110,60,140)
road(-19,-110,-19,-174)
road(-75,110,-75,185)
road(-101,161,-42,161,w=5)
road(-58,-145,27,-145,w=5)
road(145,67,182,67,w=5)
for s,y in [(-1,3),(1,8)]:
 road(s*252,-328,s*281,-328,y)
 road(s*252,-328,s*252,-318,y)
 road(s*348,-287,s*348,-257,y)
 road(s*348,-257,s*368,-257,y)
 road(s*368,-257,s*368,-242,y)
 road(s*328,-372,s*328,-414,y)
 road(s*388,-328,s*412,-328,y)
 road(s*406,-393,s*406,-268,y,6)
 road(s*406,-268,s*348,-268,y,6)
 road(s*406,-393,s*328,-393,y,6)
road(-309,-268,-309,-193,3,6)
road(-309,-248,-348,-248,3,6)
road(-385,-393,-385,-450,3,5)
road(328,-414,328,-475,8,7)
road(328,-453,380,-453,8,6)
road(380,-453,380,-393,8,6)
road(348,-268,298,-268,8,5)
# Connect legacy cul-de-sacs to the outer ring, the garage and all bridge heads.
for side,y in ((1,8),(-1,3)):
 road(348*side,-328,348*side,-285,y,5)
 road(372*side,-328,391*side,-328,y,7)
 road(294*side,-328,294*side,-268,y,5)
 road(294*side,-268,348*side,-268,y,5)
 road(328*side,-370,328*side,-383,y,6)
 road(371*side,-328,371*side,-393,y,5)
 road(371*side,-362,406*side,-362,y,5)
 road(344*side,-328,344*side,-393,y,4)
 road(348*side,-301,406*side,-301,y,5)
 road(75*side,57,75*side,82,0,6)
 road(80*side,26,112*side,26,0,6)
 road(80*side,-26,112*side,-26,0,6)
 road(45*side,-59,45*side,-110,0,5)
 road(45*side,59,45*side,110,0,5)
road(-19,-76,-19,-110,0,5)
road(-290,-246,-309,-246,3,5)
road(370,-301,370,-306,8,4)
road(-309,-219,-324,-219,3,4)
road(-385,-418,-371,-418,3,4)
road(-290,-246,-290,-240,3,4)
for x,z,y in [(305,-328,8),(-328,-328,3)]:
 road(x,z,x,z+9,y,3)
road(-328,-328,-328,-337,3,3)
# Relocate selected POIs into the extensions. Keep the same loot budget and IDs.
moves={'ARMS':(-56,119,1),'VISTA':(-324,-213,1),'PEARL':(-371,-424,-1),
 'SOUND':(-290,-236,1),'GALLERY':(390,-260,1),'HOTEL':(348,-462,-1),'MINT':(27,-153,-1),
 'VINYL':(-43,169,1),'LUMEN':(132,75,1),'BLOOM':(394,-385,1),'PAGE':(-131,-71,-1)}
lots=plan['Lots']
for s in plan['Stores']:
 if s['Name'] in moves:
  x,z,f=moves[s['Name']]
  lots.append(dict(X=s['X'],Z=s['Z']+s['Facing']*s['Depth']/2,W=min(10,s['Width']-.5),D=s['Depth']-.6,Y=s['Y'],Type=rng.randrange(30)))
  s.update(X=x,Z=z,Facing=f)
lots[:]=[o for o in lots if not any(abs(o['X']-l['X'])<(o['W']+l['W'])/2+.5 and abs(o['Z']-l['Z'])<(o['D']+l['D'])/2+.5 for l in plan['Lanes'] if l.get('New'))]
def bounds(o):return o['X'],o['Z'],o['W'],o['D']
boxes=[bounds(o) for o in lots+plan['Lanes']]
boxes.extend((o['X'],o['Z']+o['Facing']*o['Depth']/2,o['Width']+3,o['Depth']+8) for o in plan['Stores'])
boxes.extend((e['X'],e['Z']+40,11,80) for e in plan['Exits'])
boxes.extend([(0,0,168,149),(328,-328,112,92),(-328,-328,112,92)])
def free(x,z,w,d,y):
 if not all(dry(x+i*w/2,z+j*d/2,y,4) for i in [-1,0,1] for j in [-1,0,1]):return False
 if abs(x)<=335 and abs(z+442-28*(x/328)**2)<9+d/2:return False
 if -325<z<-105 and abs((abs(x)-158)*102+(z+114)*47)<(9+w*.5+d*.25)*113:return False
 return not any(abs(x-X)<(w+W)*.5+1 for X,Z,W,D in boxes if abs(z-Z)<(d+D)*.5+1)
for l in plan['Lanes']:
 if not l.get('New'):continue
 h=l['W']>l['D']; length=max(l['W'],l['D']); y=l['Y']
 for side in (-1,1):
  for i in range(int(length/12)):
   if rng.random()<.17:continue
   along=(i-(int(length/12)-1)*.5)*12
   cross=side*rng.choice([12,13,14])
   x=l['X']+(along if h else cross);z=l['Z']+(cross if h else along)
   w=rng.choice([7,8,9,10]);d=rng.choice([8,10,11])
   if not free(x,z,w,d,y):continue
   lots.append(dict(X=x,Y=y,Z=z,W=w,D=d,Type=rng.randrange(30)))
   boxes.append((x,z,w,d))
# Fit additional small detached homes on outer streets, with a clear frontage.
for l in plan['Lanes'][::-1]:
 if len(lots)>=344:break
 horizontal=l['W']>l['D']
 for j in range(8):
  along=(rng.random()-.5)*max(l['W'],l['D'])
  side=rng.choice([-1,1])*rng.randint(10,19)
  x=round(l['X']+(along if horizontal else side),1)
  z=round(l['Z']+(side if horizontal else along),1)
  if free(x,z,6,8,l['Y']):
   lots.append(dict(X=x,Y=l['Y'],Z=z,W=6,D=8,Type=rng.randrange(30)))
   boxes.append((x,z,6,8))
trees=[]
for c in coasts:
 for i in range(960):
  a=rng.random()*math.tau;r=rng.uniform(38, c['R'][int(480*a/math.tau)]-5)
  x=round(c['X']+r*math.cos(a),1);z=round(c['Z']+r*math.sin(a),1)
  if free(x,z,3,3,c['Height']):
   trees.append(dict(X=x,Y=c['Height'],Z=z,Type=rng.choice([0,1]) if c['Height']!=3 else 1))
   boxes.append((x,z,6,6))
  if len(trees)>=155*(coasts.index(c)+1):break
plan['Groves']=trees
plan["Vans"]=[dict(X=-162,Y=0,Z=114,Type=0),dict(X=334,Y=4.8,Z=-297,Type=1),dict(X=-417,Y=3,Z=-371,Type=2)]
print(len(lots),len(trees),len(plan['Lanes']))
(src.parent/'Assets/StreamingAssets/bay_shops.json').write_text(json.dumps(plan,indent=2)+'\n')
import runpy
runpy.run_path(str(src/'open_city.py'))
runpy.run_path(str(src/'frontages.py'))
runpy.run_path(str(src/'parks.py'))
runpy.run_path(str(src/'neighborhoods.py'))

runpy.run_path(str(src/'residential.py'))
runpy.run_path(str(src/'cottages.py'))
runpy.run_path(str(src/'districts.py'))

runpy.run_path(str(src/'metropolis.py'),run_name='__main__')
runpy.run_path(str(src/'elevations.py'))

runpy.run_path(str(src/'mobility.py'))
