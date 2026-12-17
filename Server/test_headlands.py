import math,sys,unittest,tempfile
from pathlib import Path
from collections import deque
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
import bay_shops as bay, showcases
from server import Game
from rules import CITY_X, zone_bounds, CITY_ZONE

class Headlands(unittest.TestCase):
    def test_size_and_fences(self):
        import json
        old=json.loads((Path(__file__).resolve().parents[1]/'ArtSource/core13.json').read_text())
        def area(c):
            r=[x+c['Run']*.94 for x in c['R']]
            return sum(a*b for a,b in zip(r,r[1:]+r[:1]))*.5*math.sin(math.tau/len(r))
        for a,b in zip(old['Shores'],bay.PLAN['Shores']):
            self.assertAlmostEqual(area(b)/area(a),4)
        for e in bay.PLAN['Exits']:
            for side in (-1,1):
                for i in range(1,65):self.assertFalse(bay.land(e['X']+side*4.2,e['Z']+i))

    def test_loot_footprints(self):
        self.assertEqual(len(showcases.ROOMS),14)
        self.assertEqual({s['Name'] for s in showcases.ROOMS},{s['Name'] for s in bay.STORES.values() if s['Tier']>0})
        for s,slots in zip(showcases.ROOMS,showcases.LOCATIONS):
            self.assertEqual(len(slots),3)
            for x,z in slots:
                u,v=bay.local(s,x,z)
                self.assertLess(u,s['Width']/2)
                self.assertTrue(0<v<s['Desk'])
                self.assertTrue(bay.land(x,z))
    def test_dry_foundations(self):
        items=[(s['Name'],s['X'],s['Z']+s['Depth']*.5*s['Facing'],s['Width'],s['Depth']) for s in bay.STORES.values()]
        items.extend((i,l['X'],l['Z'],l['W'],l['D']) for i,l in enumerate(bay.PLAN['Lots']))
        for name,x,z,w,d in items:
            for a in range(-2,3):
                for b in range(-2,3):
                    c,u=bay.shore(x+a*w/4,z+b*d/4)
                    self.assertIsNotNone(c,name)
                    self.assertEqual(u,0,name)
            for l in bay.PLAN['Lanes']:
                self.assertTrue(abs(l['X']-x)>=(w+l['W'])/2 or abs(l['Z']-z)>=(d+l['D'])/2,(name,l))
    def test_connected_city(self):
        with tempfile.TemporaryDirectory() as folder:
            g=Game(folder+'/city.sqlite')
            try:
                todo=deque([(0,0)])
                seen={(0,0)}
                reached=set()
                targets={(round(s['X']),round(s['Z']+s['Facing'])):s['Name'] for s in bay.STORES.values()}
                targets.update({(e['X'],e['Z']+58):str(e) for e in bay.PLAN['Exits']})
                targets.update({(v["X"],v["Z"]+3):"van "+str(v["Type"]) for v in bay.PLAN["Vans"]})
                left,right,bottom,top=zone_bounds(CITY_ZONE)
                while todo and targets:
                    x,z=todo.popleft()
                    targets.pop((x,z),None)
                    for a,b in [(x+1,z),(x-1,z),(x,z+1),(x,z-1)]:
                        if (a,b) in seen:continue
                        seen.add((a,b))
                        if left<=CITY_X+a<=right and bottom<=b<=top and g.clear(CITY_X+a,b):
                            todo.append((a,b))
                self.assertFalse(targets,targets)
            finally:g.db.close()
