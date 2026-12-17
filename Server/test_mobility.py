import json,sys,math,unittest
from pathlib import Path
assets=Path(__file__).resolve().parents[1]/'Assets'
sys.path.insert(0,str(assets/'StreamingAssets'))
import bay_shops as b
class Mobility(unittest.TestCase):
 def test_baked_tracks(self):
  routes=json.loads((assets/'Resources/CityRoutes.json').read_text())['Routes']
  self.assertEqual(sum(r['Car'] for r in routes),2)
  self.assertGreaterEqual(sum(not r['Car'] for r in routes),40)
  for r in routes:
   pts=r['Samples']
   self.assertEqual(pts[0]['y'],0)
   for i,p in enumerate(pts):
    q=pts[(i+1)%len(pts)]
    x,z=p['x'],p['z']
    dx,dz=q['x']-x,q['z']-z
    step=math.hypot(dx,dz)
    self.assertTrue(.001<step<.401)
    self.assertAlmostEqual((q['y'] or r['Length'])-p['y'],step,delta=.001)
    for w in (-.90,0,.90) if r['Car'] else (0,):
     u=x-w*dz/step;v=z+w*dx/step
     self.assertTrue(b.land(u,v) and b.clear(u,v) and b.infrastructure(u,v) and not b.swimming(u,v),(u,v))
 def test_tour(self):
  for o in b.PLAN['Landmarks']:
   dx,dz=[(0,1),(1,0),(0,-1),(-1,0)][o['Front']]
   x=o['X']-dx*(o['Length']/2+.45);z=o['Z']-dz*(o['Length']/2+.45)
   self.assertTrue(b.land(x,z) and b.clear(x,z) and b.infrastructure(x,z),o)
