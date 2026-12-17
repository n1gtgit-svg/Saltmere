import sys,unittest,struct
from pathlib import Path
a=Path(__file__).resolve().parents[1]/'Assets'
sys.path.insert(0,str(a/'StreamingAssets'))
import bay_shops as b
class Shoreline(unittest.TestCase):
 def test_docks(self):
  for dock in b.PLAN['Piers']:
   x,z=dock['X'],dock['Z']
   for step in range(145):
    d=step*.25
    offset=4 if x==0 and 22<d<32 else 0
    self.assertTrue(b.on_pier(x+offset,z+d))
    self.assertFalse(b.swimming(x+offset,z+d))
    self.assertTrue(b.infrastructure(x+offset,z+d))
   self.assertFalse(b.on_pier(x,z+36.2))
   self.assertTrue(b.swimming(x,z+37))
 def test_walks(self):
  cells={(x,z) for x,y,z in struct.iter_unpack('<fff',(a/'Resources/MeadowRoots.bytes').read_bytes())}
  for l in b.PLAN['Greenways']+b.PLAN['Walks']:
   for x in range(int(l['X']*2-l['W']),int(l['X']*2+l['W'])):
    for z in range(int(l['Z']*2-l['D']),int(l['Z']*2+l['D'])):
     self.assertNotIn((x*.5+.25,z*.5+.25),cells)
 def test_footprints(self):
  for bld in b.PLAN['Lots']:
   self.assertGreaterEqual(min(bld['W'],bld['D']),6)
   self.assertGreaterEqual(bld['W']*bld['D'],48)
   if bld['Type']==29:self.assertGreaterEqual(bld['W'],9)
 def test_transfer(self):
  for e in b.PLAN['Exits']:
   self.assertFalse(b.extracted(e['X'],e['Z']+57.99))
   self.assertTrue(b.extracted(e['X'],e['Z']+58))
 def test_walk_to_piers(self):
  from server import Game
  game=Game(':memory:')
  self.addCleanup(game.db.close)
  for route in [[(6,110),(6,132),(0,132),(0,208),(4,208),(4,218),(0,218),(0,222)],[(78.5,110),(78.5,146),(80,146),(80,183)],[(-60,208),(-60,269)]]:
   for (x,z),(u,v) in zip(route,route[1:]):
    n=int(4*(abs(x-u)+abs(z-v)))
    for i in range(n+1):
     px=x+(u-x)*i/n;pz=z+(v-z)*i/n
     self.assertTrue(game.clear(3500+px,pz),(px,pz))
 def test_capped_roofs(self):
  for i in [0,8,9,10,17,25,28,33,34]:
   for suffix in ('','Far'):
    data=(a/'Resources/Coast'/('Bay%02d%s.bytes'%(i,suffix))).read_bytes()
    faces=[v for m,*v in struct.iter_unpack('<B12f',data[4:])]
    self.assertTrue(any(max(v[::3])-min(v[::3])>6.19 and v[:3]==v[9:] for v in faces),i)
