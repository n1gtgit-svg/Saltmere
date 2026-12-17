import sys,itertools,unittest,math,re
from pathlib import Path
assets=Path(__file__).resolve().parents[1]/'Assets'
sys.path.insert(0,str(assets/'StreamingAssets'))
import bay_shops as b
p=b.PLAN
def gap(a,b):
 return math.hypot(*(max(0,abs(a[x]-b[x])-(a[w]+b[w])/2) for x,w in [('X','W'),('Z','D')]))
class Residential(unittest.TestCase):
 def test_spacing(self):
  self.assertLess(len(p['Lots']),180)
  for a,c in itertools.combinations(p['Lots'],2):
   self.assertGreaterEqual(gap(a,c),6 if a['Y']==c['Y']==3 else 4,(a,c))
 def test_front_access(self):
  homes=[o for o in p['Lots'] if o['Type']>=36]
  self.assertEqual(len(homes),len(p['GardenPaths']))
  self.assertGreater(len(homes),40)
  for o in homes:
   x,z=o['X'],o['Z']
   dx,dz=[(0,-1),(-1,0),(0,1),(1,0)][o['Front']]
   h=(o['W'] if dx else o['D'])/2
   paths=[r for r in p['GardenPaths'] if abs(r['X']-x-dx*(h+r['W']/2))<.01 and abs(r['Z']-z-dz*(h+r['D']/2))<.01]
   self.assertEqual(len(paths),1,o)
   for step in range(4,int(10*max(paths[0]['W'],paths[0]['D']))+1):
    for side in (-.6,0,.6):
     u=x+dx*(h+step/10)-dz*side;v=z+dz*(h+step/10)+dx*side
     self.assertTrue(b.infrastructure(u,v) and b.land(u,v) and b.clear(u,v),(u,v,o))
 def test_fence(self):
  for f in p['Fences']:
   self.assertFalse(b.infrastructure(f['X'],f['Z']))
   for k in ('Walks','Lanes','Greenways','Forecourts'):
    for r in p[k]:self.assertGreater(gap(f,r),0,(f,r))
 def test_streamflow(self):
  s=(assets/'Resources/StreamFlow.shader').read_text()
  self.assertNotRegex(s,r'\bline\b|saturate\(\s*\)')
  self.assertIn('saturate(flowBand',s)
