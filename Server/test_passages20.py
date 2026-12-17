import sys,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
import bay_shops as bay
from server import Game
from rules import CITY_X

class PassageTests(unittest.TestCase):
    def test_pedestrian_links(self):
        g=Game(':memory:')
        self.addCleanup(g.db.close)
        self.assertEqual({b['Y'] for b in bay.PLAN['Walks']},{0,3,8})
        for b in bay.PLAN['Walks']:
            x,z,w,d=(b[k] for k in 'XZWD')
            for i in range(int(max(w,d)*4)+1):
                for j in [-1,0,1]:
                    a=x+(j if w<d else i/4-w/2)
                    c=z+(j if w>d else i/4-d/2)
                    self.assertTrue(g.clear(CITY_X+a,c) and bay.land(a,c),(b,a,c))
    def test_full_pavement_width(self):
        for b in bay.PLAN['Walks']:
            for l in bay.PLAN['Lots']+bay.PLAN['Groves']:
                self.assertTrue(any(2*abs(b[k]-l[k])>=b[q]+l.get(q,1.8) for k,q in [('X','W'),('Z','D')]),(l,b))
    def test_varied_display(self):
        import showcases,json
        for room in showcases.ROOMS:
            for _ in range(25):
                items=json.loads(showcases.stock(room))
                self.assertEqual(len(items),3)
                self.assertEqual(len(set(items)),3,room['Name'])
                self.assertTrue(all(0<=i<len(showcases.LOOT) for i in items))
    def test_surface_tiles(self):
        for h,x,z,extent in [(0,0,0,416),(3,-328,-344,288),(8,328,-344,288)]:
            data=(Path(__file__).resolve().parents[1]/f'Assets/Resources/Streets{h}.bytes').read_bytes()
            self.assertEqual(len(data)%2502,0)
            tiles={}
            for i in range(0,len(data),2502):
                k=tuple(data[i:i+2])
                self.assertNotIn(k,tiles)
                self.assertLess(max(k),extent//8)
                tiles[k]=data[i+2:i+2502]
            for (u,v),tile in tiles.items():
                if (u+1,v) in tiles:
                    self.assertEqual(tile[49::50],tiles[u+1,v][1::50])
                if (u,v+1) in tiles:
                    self.assertEqual(tile[-50:],tiles[u,v+1][50:100])
            for lane in bay.PLAN['Lanes']:
                if lane['Y']!=h or lane.get('Pedestrian'):continue
                a=int((lane['X']-x+extent/2)*6)
                b=int((lane['Z']-z+extent/2)*6)
                self.assertLess(tiles[a//48,b//48][(1+b%48)*50+1+a%48],128)
    def test_repair_and_raised_crossings(self):
        for x,z in [(-144.33,28),(145.67,-44)]:
            self.assertFalse(bay.infrastructure(x,z))
            self.assertTrue(bay.infrastructure(x-1.6,z))
        for x,z in [(93.5,50),(-93.5,-51),(388.25,-346)]:
            self.assertTrue(any(l['X']==x and l['Z']==z for l in bay.PLAN['Walks']))
            for n in range(-48,49):
                self.assertTrue(bay.infrastructure(x+n*.2,z))
