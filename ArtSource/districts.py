"""Street-facing residential rows and public places. Dimensions in world metres."""
import json
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(src.read_text())
def build():
 p['Places']=[]
 def put(group,x,z,w,d,y=0,t=0,f=0):
  p[group].append(dict(X=x,Z=z,W=w,D=d,Y=y,Type=t,Front=f))
 def walk(x,z,w,d):put('Greenways',x,z,w,d)
 # The beach lane meets the carousel, the rose garden and the east park entrance.
 walk(-10,132,22.8,2.8)
 walk(-20,166,3.8,70)
 walk(-34,201,30,3)
 walk(-48.7,202.5,2.6,5.4)
 walk(-10,171.5,23,3)
 walk(-28,165.8,18,2.4)
 walk(-36,161.4,2.4,10.8)
 walk(-40.5,156.8,11,2.4)
 walk(-20,171.5,13,9)
 walk(-60,223,17,9)
 walk(0,175,15,7)
 # Relocate the tallest residential outliers to the centre, preserving prototypes.
 tall={2,4,7,11,13,16,18,22,27,31,35}
 low={0,5,8,9,15,20,21,23,25,32,34}
 targets=[o for o in p['Lots'] if o['Type'] in low and (o['Y']==8 or (abs(o['X'])<86 and abs(o['Z'])<82))]
 for o in p['Lots']:
  if o['Type'] in tall and (o['Y']==3 or o['Z']>116) and targets:
   r=targets.pop();o['Type'],r['Type']=r['Type'],o['Type']
 def home(x,z,f,y,kind,depth):
  # Local +v faces the shared path. Leave a 2.4 m gate and open rear.
  dx,dz=[(0,-1),(-1,0),(0,1),(1,0)][f]
  def add(group,u,v,w,d,t):
   put(group,x-dz*u+dx*v,z+dx*u+dz*v,*((d,w) if dx else (w,d)),y,t,f)
  add('Lots',0,0,8,7,kind)
  add('GardenPaths',0,3.5+depth/2,1.58,depth,kind%4)
  end=3.5+depth-.34
  for s in (-1,1):
   add('Fences',s*3.6,end,4.8,.18,0 if y else 1)
   add('Fences',s*6,(end-3.5)/2,.18,end+3.5,0 if y else 1)
   add('Beds',s*3.72,end-.83,3.54,.9,(kind+s//2)%2)
  add('Beds',-5,-1,1.28,3.4,3)
  add('Places',4.98,1.5,1.24,2.25,4)
 for i,z in enumerate([142,157,186]):
  home(-30,z,3,0,[38,36,39][i],4.6)
  home(-10,z,1,0,[36,39,38][i],4.6)
 for i,z in enumerate([-292,-354,-369.5]):
  for j,x in enumerate([-396,-382]):
   if i==1 and j==1:continue
   home(x,z,2 if i!=2 else 0,3,[37,39,36,37,39,38][i*2+j],4.5-2.25 if i!=2 else 4-2.25)
 # Kinds: cafe, shady seat, boards, dune planting, garden workbench, lamp, pier seat.
 for x,z,t in [(-65,223,0),(-55,223,0),(-5,175,2),(5,175,1),(-24,171.5,1),(-16,174,0),
               (-42,198,1),(-36,204,2),(9,155,1),
               ]:

  put('Places',x,z,3.7,3.45 if t==0 else 1.65,0,t)
 for x,z in [(-28,198),(-38,194),(-46,207),(-67,217),(-55,216),(-49,220),(-72,224),
              (-50,222),(-5,169),(10,171),(7,163),(5,144),(-26,178),(-13,179),(-16,194),
              (-33,132),(-16,134.5),(-40,188),(-49,191),(-39,215)]:
  put('Places',x,z,2.65,1.52,0,3)
 for x,z in [(-22.45,134),(-17.55,150),(-22.45,164),(-17.55,178),(-22.45,194),(-33,199),(-47,199),(-63,228),(-57,228),(-2.6,177),(2.6,177)]:
  put('Places',x,z,.28,.28,0,5)
 for pier in p['Piers']:
  for sign in (-1,1):
   # Seats sit alongside the rail, never in the boarding aisle.
   if pier['X']<0:z=pier['Z']+(23 if sign==1 else 19)
   else:z=pier['Z']+19
   put('Places',pier['X']+sign*(pier['Half']-1.08),z,.82,2.15,0,6,1 if sign<0 else 3)
 shapes=p['Places']+p['Greenways']+p['Lots'][-11:]+p['Beds'][-33:]+p['Fences'][-44:]+p['GardenPaths'][-11:]
 p['Groves']=[o for o in p['Groves'] if not any(abs(o['X']-a['X'])<a['W']/2+1.4 and abs(o['Z']-a['Z'])<a['D']/2+1.4 for a in shapes)]
 # Replace displaced trees in rows along the rear gardens and at plaza edges.
 blockers=[r for key in ('Lots','Beds','Fences','GardenPaths','Greenways','Lanes','Walks','Places') for r in p[key]]
 for x,z in [(-4,137),(-4,145),(-4,153),(-4,161),(-4,184),(-4,189),
             (-28,134),(-29,150),(-29,164.4),(-32,183),(-36,189),(-32,195),
             (-24,196),(-14,196),(-17,197),(-26,205),(-32,205),(-41,205),(-45,198),
             (-38,187),(-42,184),(-46,186),(-53,215),(-65,215),(-70,219),(-70,226),
             (-51,217),(-55,230),(-65,230),(4,137),(4,147),(5,157),(6,168)]:
  if any(abs(x-r['X'])<r['W']/2+1.15 and abs(z-r['Z'])<r['D']/2+1.15 for r in blockers):continue
  if any((x-g['X'])**2+(z-g['Z'])**2<12 for g in p['Groves']):continue
  p['Groves'].append(dict(X=x,Y=0,Z=z,Type=int(z<195 and x<0)))
 src.write_text(json.dumps(p,indent=2)+'\n')
if 'Places' not in p:build()
