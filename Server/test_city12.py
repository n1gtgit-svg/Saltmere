"""Regression tests for layout 5 and the three departure lanes."""
from pathlib import Path
import itertools, math, sys, struct, tempfile, time, unittest, hashlib
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'Assets/StreamingAssets'))
import bay_shops as bay
from server import Game
from rules import CITY_X,CITY_ZONE,MOTEL_ZONE,HOME_ZONE,PRISON_ZONE

class Layout(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.g=Game(self.temp.name+'/bay.sqlite')
    def tearDown(self):
        self.g.db.close()
        self.temp.cleanup()
    def test_buildings(self):
        boxes=[(s['Name'],s['X'],s['Z']+s['Facing']*s['Depth']/2,s['Width'],s['Depth']) for s in bay.STORES.values()]
        boxes.extend((str(i),l['X'],l['Z'],l['W'],l['D']) for i,l in enumerate(bay.PLAN['Lots']))
        boxes.extend((r['Model'],r['X'],r['Z'],16,14) for r in bay.PLAN['Blocks'])
        for (n,x,z,w,d),(m,X,Z,W,D) in itertools.combinations(boxes,2):
            self.assertTrue(abs(x-X)>=(w+W)/2 or abs(z-Z)>=(d+D)/2,(n,m))
        self.assertEqual(len([s for s in bay.STORES.values() if s.get('Key')]),15)
        self.assertEqual(len(bay.STORES),24)
    def test_prototypes(self):
        self.assertEqual(set(l['Type'] for l in bay.PLAN['Lots']),set(range(40)))
        hashes=set()
        for i in range(40):
            sizes=[]
            for lod in ('','Far'):
                data=(root/'Assets/Resources/Coast'/('Bay%02d%s.bytes'%(i,lod))).read_bytes()
                self.assertEqual(len(data),4+49*struct.unpack_from('<i',data)[0])
                for mat,*vs in struct.iter_unpack('<B12f',data[4:]):
                    self.assertLess(mat,10)
                    self.assertTrue(all(map(math.isfinite,vs)))
                sizes.append(len(data))
                hashes.add(hashlib.sha256(data).digest())
            self.assertLess(sizes[1],sizes[0])
        self.assertEqual(len(hashes),80)
    def test_routes_from_docks(self):
        routes=[[(8,0),(45,0),(45,58),(75,58),(75,110),(60,110),(60,198)],
                [(-328,-328),(-339,-328),(-339,-303),(-348,-303),(-348,-257),(-368,-257),(-368,-184)],
                [(328,-328),(340.5,-328),(340.5,-302),(348,-302),(348,-257),(368,-257),(368,-184)]]
        for route in routes:
            for (x,z),(u,v) in zip(route,route[1:]):
                n=math.ceil(math.hypot(u-x,v-z)*5)
                for j in range(n+1):
                    a,b=x+(u-x)*j/n,z+(v-z)*j/n
                    self.assertTrue(self.g.clear(CITY_X+a,b),(a,b))
                    self.assertFalse(any(bay.inside_room(s,a,b) for s in bay.STORES.values()),(a,b))
    def test_no_map_shortcut(self):
        token=self.g.play({'Op':'join'})['Token']
        self.g.play(dict(Op='travel',Kind=CITY_ZONE,Seq=1,Token=token))
        for seq,target in enumerate((HOME_ZONE,PRISON_ZONE,MOTEL_ZONE,0,CITY_ZONE),2):
            r=self.g.play(dict(Op='travel',Kind=target,Seq=seq,Token=token,Extracted=True))
            self.assertEqual(r['Msg'],'exit_bridge')
            self.assertEqual(r['Zone'],CITY_ZONE)
        self.g.play(dict(Op='leave',Seq=7,Token=token))
        r=self.g.play(dict(Op='join',Token=token))
        self.assertEqual(r['Zone'],CITY_ZONE)
        self.assertFalse(r['Extracted'])
