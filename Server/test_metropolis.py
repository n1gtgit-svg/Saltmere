from pathlib import Path
import math,sys,struct,unittest,hashlib
assets=Path(__file__).resolve().parents[1]/'Assets'
sys.path.insert(0,str(assets/'StreamingAssets'))
import bay_shops as b
p=b.PLAN
class Metropolis(unittest.TestCase):
 def walk(self,x,z):
  self.assertTrue(b.land(x,z) and b.clear(x,z) and b.infrastructure(x,z) and not b.swimming(x,z),(x,z))
 def test_links(self):
  self.assertEqual(len(p['Boroughs']),10)
  self.assertEqual({r['Type'] for r in p['Landmarks']},set(range(17)))
  for r in p['Landmarks']:
   for i in (-1,1):
    for j in (-1,1):self.assertEqual(b.shore(r['X']+i*r['W']/2,r['Z']+j*r['D']/2)[1],0)
   a=p['Links'][r['Type']]
   dx,dz=[(0,1),(1,0),(0,-1),(-1,0)][r['Front']]
   n=round(a['W'] if dx else a['D'])
   for i in range(-n*2,n*2+1):
    if a['Type']<2 and abs(i)<18:continue
    self.walk(a['X']+dx*i/4,a['Z']+dz*i/4)
   if a['Type']<2:
    a=p["Circles"][r["Type"]]
    self.assertFalse(b.infrastructure(a['X'],a['Z']))
    for k in range(120):
     theta=k*math.pi/60
     for radius in (2.6,3.55,4.4):self.walk(a['X']+radius*math.cos(theta),a['Z']+radius*math.sin(theta))
   for o in p['Lots']+p['Fences']+p['Lanes']:
    for l in (r,p["Links"][r["Type"]]):
     self.assertTrue(any(abs(l[k]-o[k])*2>=l[q]+o[q]-.001 for k,q in [('X','W'),('Z','D')]),(l,o))
 def test_overpasses(self):
  for r in p['Landmarks'][-2:]:
   for i in range(-50,51):
    z=r['Z']+i*.25
    for u in (-4,0,4):self.walk(r['X']+u,z)
   self.assertAlmostEqual(b.road_height(r['X']-4,r['Z'])-r['Y'],3.515)
   self.assertFalse(b.infrastructure(r['X']+2.12,r['Z']))
 def test_viaduct(self):
  last=None
  for i in range(-736,737):
   x=i*.25;a=abs(x);t=b.smooth((184-a)/36)
   z=b.bypass(x)-(3.1+5.7*t+32*b.smooth(1-a/148))
   self.walk(x,z)
   y=b.road_height(x,z)
   if last is not None:self.assertLess(abs(y-last),.05)
   last=y
  self.assertFalse(b.infrastructure(0,b.bypass(0)-44.3))
 def test_variants(self):
  keys={r.get('Skin',r['Type']) for r in p['Lots']}
  self.assertEqual(keys,set(range(100)))
  seen=set()
  for i in keys:
   for lod in ('','Far'):
    data=(assets/'Resources/Coast'/f'Bay{i:02}{lod}.bytes').read_bytes()
    self.assertEqual(len(data),4+49*struct.unpack_from('<I',data)[0])
    seen.add(hashlib.sha256(data).digest())
  self.assertEqual(len(seen),200)
 def test_courts_and_paths(self):
  self.assertEqual(set(o['Type'] for o in p['Yards']),set(range(6)))
  for yard in p['Yards']:
   self.assertFalse(b.infrastructure(yard['X'],yard['Z']))
   for k in ('GardenPaths','Walks','Lanes','Lots','Links','Landmarks','Fences','Places'):
    for o in p[k]:
     self.assertTrue(any(abs(yard[a]-o[a])*2>=yard[u]+o[u] for a,u in [('X','W'),('Z','D')]),(yard,o))
 def test_links_reachable_from_city(self):
  from server import Game
  from collections import deque
  from rules import CITY_X
  game=Game(':memory:');self.addCleanup(game.db.close)
  goals=set()
  for o in p['Landmarks']:
   dx,dz=[(0,1),(1,0),(0,-1),(-1,0)][o['Front']]
   goals.add((round(o['X']-dx*(o['Length']/2-.4)),round(o['Z']-dz*(o['Length']/2-.4))))
  todo=deque([(0,0)]);seen=set(todo)
  while todo and goals:
   x,z=todo.popleft();goals.discard((x,z))
   for q in [(x-1,z),(x+1,z),(x,z+1),(x,z-1)]:
    if q in seen:continue
    seen.add(q)
    if game.clear(CITY_X+q[0],q[1]):todo.append(q)
  self.assertFalse(goals,goals)
 def test_ambient_audio(self):
  for key in ['CoastWind','TidalWash','RainRoof','CityHum']:
   with (assets/'Resources'/(key+'.ogg')).open('rb') as f:self.assertEqual(f.read(4),b'OggS')
