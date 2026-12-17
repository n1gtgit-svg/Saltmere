import sys,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
from server import Game
import bay_shops as b,drive,rules

class Gardens(unittest.TestCase):
 def setUp(self):
  self.g=Game(':memory:')
  self.addCleanup(self.g.db.close)
 def test_entries(self):
  for r in b.PLAN['Parks']:
   x,z=r['X'],r['Z']
   for s in (-1,1):
    for i in range(16,43):
     for u,v in [(s*i/4,0),(0,s*i/4)]:
      self.assertTrue(self.g.clear(rules.CITY_X+x+u,z+v),(r,u,v))
    self.assertFalse(self.g.clear(rules.CITY_X+x+s*10,z+4))
    self.assertFalse(self.g.clear(rules.CITY_X+x+3,z+s*8))
  for r in b.PLAN['Greenways']+b.PLAN['Forecourts']:
   for l in b.PLAN['Lots']:
    self.assertTrue(any(abs(l[k]-r[k])*2>=l[q]+r[q] for k,q in [('X','W'),('Z','D')]),(l,r))
 def test_jump(self):
  self.g.riders.add('test')
  for j in b.PLAN['Jumps']:
   for dt in [.025,.12,.3]:
    c=drive.Car()
    p={'X':rules.CITY_X+j['X']-17*j['Front'],'Z':j['Z']}
    high=0;roof=False
    for _ in range(round(2.85/dt)):
     c.move(self.g,'test',p,j['Front'],0,dt)
     high=max(high,c.h);roof|=c.roof and not c.air
    self.assertGreater(high,2.55,(j,c.h,p))
    self.assertEqual(roof,bool(j['Type']),(j,p,dt,high,c.h))
    self.assertGreater((p['X']-rules.CITY_X-j['X'])*j['Front'],9,(j,p))
    self.assertFalse(b.infrastructure(j['X'],j['Z']))
 def test_loot(self):
  self.assertEqual(len(rules.LOOT),13)
  self.assertEqual(len(set(rules.LOOT)),len(rules.BASE_PRICE))
  for i in range(8,12):self.assertGreater(rules.price(i,0),0)
