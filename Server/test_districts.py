import sys,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
import bay_shops as bay
p=bay.PLAN
class Districts(unittest.TestCase):
 def test_continuous_paths(self):
  for route in [[(0,132),(-20,132),(-20,201),(-48.7,201),(-48.7,204),(-55,204)],
                [(-20,165.8),(-36,165.8),(-36,156.8),(-45,156.8),(-45,153)],
                [(-20,171.5),(0,171.5),(0,186)], [(-60,212),(-60,269)],
                [(-402,-284),(-375,-284)],[(-402,-346),(-375,-346)],[(-402,-377),(-375,-377)]]:
   for (x,z),(u,v) in zip(route,route[1:]):
    n=round((abs(u-x)+abs(v-z))*5)
    for i in range(n+1):
     a=x+(u-x)*i/n;c=z+(v-z)*i/n
     self.assertTrue(bay.land(a,c) and bay.infrastructure(a,c) and bay.clear(a,c),(a,c))
 def test_places(self):
  for a in p['Places']:
   if a['Type']!=3:self.assertFalse(bay.infrastructure(a['X'],a['Z']))
   for k in ['Lanes','Lots','Fences','Places','Walks']:
    for b in p[k]:
     if a!=b:self.assertTrue(any(abs(a[x]-b[x])*2>=a[w]+b[w] for x,w in [('X','W'),('Z','D')]),(a,b))
 def test_rope_rails(self):
  for pier in p["Piers"]:
   for s in (-1,1):
    for i in range(1,14):
     self.assertFalse(bay.infrastructure(pier["X"]+2.68*s,pier["Z"]+i))
     self.assertTrue(bay.infrastructure(pier["X"]+1.9*s,pier["Z"]+i))
 def test_low_skyline(self):
  for o in p['Lots']:
   if o['Y']==3 or o['Z']>116:self.assertNotIn(o['Type'],{2,4,7,11,13,16,18,22,27,31,35})
