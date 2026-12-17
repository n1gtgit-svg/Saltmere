"""Rebuild shared coastline and city parcels from the 0.12.1 street plan."""
from pathlib import Path
import math,json
root=Path(__file__).resolve().parents[1]
file=root/'ArtSource/core13.json'
plan=json.loads(file.read_text())
# Profile of buildable terrace, east to north, every 15 degrees.
profiles=[
 [83,97,128,112,85,74,92,122,136,104,97,118,86,83,84,86,94,119,108,76,88,84,87,83],
 [46,47,56,71,86,99,69,55,80,87,62,63,67,68,67,76,88,66,50,48,46,46,46,46],
 [52,49,66,78,59,50,62,48,49,49,46,47,46,46,47,46,46,53,92,101,68,56,71,59]]
def radius(k,i):
 a=i*math.tau/480
 j,t=divmod(i,20)
 u=t/20
 a0,b,c,d=[profiles[k][v%24] for v in range(j-1,j+3)]
 r=b+.5*u*(c-a0+u*(2*a0-5*b+4*c-d+u*(3*b-a0-3*c+d)))
 r+=1.2*math.sin(17*a+k)+.65*math.sin(31*a-2*k)+.31*math.sin(63*a)
 if k==0:
  r=max(r,min(83.3/max(.001,abs(math.cos(a))),73.3/max(.001,abs(math.sin(a)))))
  if math.sin(a)<0:
   base=min(83.3/max(.001,abs(math.cos(a))),73.3/max(.001,abs(math.sin(a))))
   r=max(base,r-30*max(0,min(1,(abs(math.cos(a))-.38)/.18)))
 else:
  r=max(46,r)
  r=min(r,64/max(.01,math.cos(a)*(1 if k==2 else -1)))
 return round(r,3)
plan['Shores']=[dict(X=x,Z=z,Height=h,Run=w,R=[radius(k,i) for i in range(480)]) for k,(x,z,h,w) in enumerate([(0,0,0,14),(-164,-164,3,18),(164,-164,8,25)])]
for c in plan['Shores']:
 r=c['R']
 for j in range(2):
  r=[round(max(v-1.0,sum(r[(i+q)%480] for q in range(-5,6))/11),3) for i,v in enumerate(r)]
 c['R']=r
# Coordinates for side islands are relative to their original north/south datum.
moves={'COVE':(-211,10,1),'VISTA':(-126,43,1),'PEARL':(-208,-27,-1),'OLIVE':(-193,-52,-1),
 'GALLERY':(200,24,1),'HOTEL':(174,-59,-1),
 'LUMEN':(87,31,1),'LOFT':(44,11,1),'MINT':(-8,-79,-1),'VINYL':(-54,81,1),'PAGE':(-93,15,1),'ATLAS':(21,80,1),'BLOOM':(203,-26,-1),'SOUND':(-145,57,1)}
# Keep central avenue intact.
moves.pop('LOFT');moves.pop('ATLAS')
for s in plan['Stores']:
 if s['Name'] in moves:s['X'],s['Z'],s['Facing']=moves[s['Name']]
lots=plan['Lots'][:67]
lots[66]['Z']=14
def row(xs,z,w,d):
 for i,x in enumerate(xs):
  lots.append(dict(X=x,Z=z,W=w,D=d,Type=(len(lots)*13+int(x))%30))
row([-65,-59,-53],-42,5,10)
row([-35,-29,-23],-43,5,9)
row([-6,0,6],-42,5,10)
row([23,30,37],42,5,10)
row([55,61,67],42,5,10)
row([55,61,66],-11,5,10)
row([-188,-181,-146,-139],17,6,9)
row([-189,-175,-141],-17,7,10)
row([163,171,187],15,6,9)
row([-205,-194],34,7,9)
row([-182,-169],-39,7,8)
row([173,188],-43,7,9)
row([162,186],-65,8,10)
row([-39,-29],87,7,9)
row([-31,-21],-84,7,8)
row([88,98],49,7,9)
row([-137,-156],62,6,8)
plan['Lots']=lots
plan['Lanes']=[dict(X=x,Z=z,W=w,D=d) for x,z,w,d in [
 (-203,0,32,5),(-211,-12,5,25),(-201,-24,24,3),(-192,-35,4,26),(-173,-48,42,4),
 (-120,18,4,36),(-134,37,32,4),(-145,46,4,18),
 (207,0,18,5),(207,10,5,23),(202,21.6,14,2.7),(207,-10,5,23),(180,-29,4,52),(174,-54,28,5),
 (-75,66,4,25),(-54,77,46,4),(75,64,4,17),(80,26,15,4),
 (-86,0,12,4),(-91,7,4,14),(-15,-68,4,16),(-20,-76,24,4)]]
file.write_text(json.dumps(plan,indent=2)+'\n')
# Scatter groves only on dry shoulders outside the old urban cores.
import random
rng=random.Random(137)
trees=[]
for i,c in enumerate(plan['Shores']):
 for _ in range(850):
  j=rng.randrange(480);a=j*math.tau/480
  r=c['R'][j]-rng.uniform(6,23)
  x=round(c['X']+r*math.cos(a),2);z=round(r*math.sin(a),2)
  if i and r<48 or not i and abs(x)<86 and abs(z)<77:continue
  if i and abs(abs(x)-184)<7 and z>=36 or not i and (abs(x-30)<7 or min(abs(x-t) for t in (0,-45,45))<5 and z<88 and z>0):continue
  if i and z<0 and abs(z+57-14*(x/164)**2)<9:continue
  if abs((abs(x)-79)*102+(z+c['Z']+57)*47)<930:continue
  if any(abs(x-t['X'])<t['W']/2+3 and abs(z-t['Z'])<t['D']/2+3 for t in lots+plan['Lanes']):continue
  if any(abs(x-s['X'])<s['Width']/2+4 and abs(z-s['Z']-s['Depth']*.5*s['Facing'])<s['Depth']/2+5 for s in plan['Stores']):continue
  if any(math.hypot(x-t['X'],z+c['Z']-t['Z'])<5.7 for t in trees):continue
  trees.append(dict(X=x,Z=z+c['Z'],Type=i))
plan['Groves']=trees
print('Coastal trees',len(trees))
file.write_text(json.dumps(plan,indent=2)+'\n')
