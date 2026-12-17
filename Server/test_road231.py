from pathlib import Path
import math,unittest,json
root=Path(__file__).resolve().parents[1]/'Assets'
class RoadJoins(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.maps={}
  for y,x,z,size in [(0,0,0,416),(3,-328,-344,288),(8,328,-344,288)]:
   data=(root/f'Resources/Streets{y}.bytes').read_bytes()
   cls.maps[y]=(x-size/2,z-size/2,{tuple(data[k:k+2]):data[k+2:k+2502] for k in range(0,len(data),2502)})
 def value(self,x,z,y):
  ox,oz,tiles=self.maps[y]
  i=math.floor((x-ox)*6);j=math.floor((z-oz)*6)
  tile=tiles.get((i//48,j//48))
  return tile[50*(1+j%48)+1+i%48] if tile else 255
 def test_bridge_throats(self):
  for s in (-1,1):
   h=3 if s<0 else 8
   for x,z,y,dx,dz,r in [(158*s,-114,0,94*s,-204,2.4 if s<0 else 4.25),(252*s,-318,h,-94*s,204,2.4 if s<0 else 4.25),(328*s,-414,h,-1*s,-56/328,2.85)]:
    length=math.hypot(dx,dz);dx/=length;dz/=length
    for i in range(-32,5):
     for j in range(-10,11):
      u=x+dx*i/8-dz*r*j/10;v=z+dz*i/8+dx*r*j/10
      self.assertLess(self.value(u,v,y),128,(x,z,i,j,u,v))
 def test_doors(self):
  plan=json.loads((root/'StreamingAssets/bay_shops.json').read_text())
  for s in plan['Stores']:
   if s['Name'] in ['SOUND','POLICE','CEDAR','REED']:
    for i in range(1,13):
     self.assertGreater(self.value(s['X'],s['Z']-s['Facing']*i/4,s['Y']),128,s['Name'])
 def test_exit_lanes(self):
  for x,z,y in [(60,140,0),(-368,-242,3),(368,-242,8)]:
   for j in range(-8,1):
    for i in range(-2,3):self.assertLess(self.value(x+i,z+j,y),128)
