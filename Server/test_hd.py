import math, struct, unittest
from pathlib import Path

root = Path(__file__).resolve().parents[1] / 'Assets/Resources'

class ArtChecks(unittest.TestCase):
    def triangles(self, key):
        data = (root / 'Coast' / (key+'.bytes')).read_bytes()
        count, = struct.unpack_from('<I',data)
        self.assertEqual(len(data),4+49*count,key)
        total = 0
        for face in struct.iter_unpack('<B12f',data[4:]):
            self.assertLess(face[0],10,key)
            self.assertTrue(all(map(math.isfinite,face[1:])),key)
            total += 1 if face[1:4]==face[10:] else 2
        return total

    def test_distance_models(self):
        for key in ['Bay%02d'%i for i in range(40)]+['Oak','PalmHD','CaseHD','PortalHD','LanternHD']:
            with self.subTest(key=key):
                near,far=self.triangles(key),self.triangles(key+'Far')
                self.assertGreater(far,0)
                self.assertGreater(near,far)

    def test_finish_resolution(self):
        for name in ['Bark','Deck','Canopy','Swell','Veneer','Ashlar','Travertine']:
            size=4096 if name=='Travertine' else 2048
            for kind in ['BaseColor','Normal']:
                p=root/'SaltmereVisuals/Textures'/('SM_%s_%s.png'%(name,kind))
                with p.open('rb') as f:
                    header=f.read(24)
                self.assertEqual(header[:8],b'\x89PNG\r\n\x1a\n')
                self.assertEqual(struct.unpack_from('>II',header,16),(size,size),p)
