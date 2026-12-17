import unittest,sys,struct,json
from pathlib import Path
assets=Path(__file__).resolve().parents[1]/'Assets'
sys.path.insert(0,str(assets/'StreamingAssets'))
import bay_shops as bay
class Waterfront(unittest.TestCase):
    def test_prom_rails(self):
        for side in (-1,1):
            for x in (-64,-32,0,32,64):
                if side==1 and x==32:continue
                for off in (-6.89,-3,0,4,6.88):
                    self.assertFalse(bay.infrastructure(x+off,side*68.02))
                self.assertTrue(bay.infrastructure(x+8,side*68.02))
        self.assertTrue(bay.infrastructure(32,68))
    def test_pier_ground(self):
        roots=set((x,z) for x,y,z in struct.iter_unpack('<fff',(assets/'Resources/MeadowRoots.bytes').read_bytes()))
        for pier in bay.PLAN['Piers']:
            k,z=pier['X'],pier['Z']
            for j in range(44):
                self.assertTrue(bay.on_pier(k,z+j*.5))
                self.assertTrue(bay.land(k,z+j*.5))
                self.assertFalse(bay.swimming(k,z+j*.5))
                self.assertEqual(bay.road_height(k,z+j*.5),.115)
                for i in range(-6,6):self.assertNotIn((k+i*.5+.25,z+j*.5+.25),roots)
            for l in bay.PLAN['Lanes']+bay.PLAN['Lots']:
                self.assertTrue(abs(k-l['X'])>=l['W']/2+2.8 or abs(l['Z']-z-10.8)>=l['D']/2+10.8)
    def test_one_front(self):
        self.assertEqual({b['Front'] for b in bay.PLAN['Lots']},set(range(4)))
        for i in range(36):
            data=(assets/'Resources/Coast'/f'Bay{i:02}.bytes').read_bytes()
            # Identify the 1.38 x 2.39 m glass entrance leaf.
            front=back=0
            for m,*v in struct.iter_unpack('<B12f',data[4:]):
                if m!=5:continue
                if abs(max(v[::3])-min(v[::3])-1.38)<.001 and abs(max(v[1::3])-min(v[1::3])-2.39)<.001:
                    if v[2]>0:back+=1
                    else:front+=1
            self.assertEqual((front,back),(2,0),i)
    def test_material_files(self):
        base=assets/'Resources/SaltmereVisuals/Textures'
        for key in ('SM_Clay','SM_HarbourPlaster'):
            for channel in ('BaseColor','Normal'):
                with (base/(key+'_'+channel+'.png')).open('rb') as f:
                    self.assertEqual(struct.unpack('>II',f.read(24)[16:]),(2048,2048))
        for key in ['SM_Spines']+['SM_Label'+str(i) for i in range(4)]:
            self.assertTrue((base/(key+'.png')).is_file())
