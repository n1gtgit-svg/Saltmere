import json
import struct
import unittest
from pathlib import Path

assets = Path(__file__).resolve().parents[1] / "Assets"

class LittoralTests(unittest.TestCase):
    def test_island_roads(self):
        plan = json.loads((assets / "StreamingAssets/bay_shops.json").read_text(encoding="utf-8"))
        roads = [(l["X"],l["Z"],l["W"],l["D"]) for l in plan["Lanes"]]
        # Fixed boulevards from HarbourWorld, excluding inter-island bridges
        roads += [(0,0,164,6),(0,26,164,10),(0,-26,164,10),(328,-328,96,7),(-328,-328,96,7)]
        roads += [(x,0,6,120) for x in [-75,-45,15,45,75]]
        pending = set(roads)
        for anchor in [(0,0,164,6),(328,-328,96,7),(-328,-328,96,7)]:
            pending.remove(anchor)
            stack = [anchor]
            while stack:
                x,z,w,d = stack.pop()
                hits = {(X,Z,W,D) for X,Z,W,D in pending if abs(X-x)*2<w+W and abs(Z-z)*2<d+D}
                pending -= hits
                stack.extend(hits)
        self.assertFalse(pending)
        for store in plan["Stores"]:
            x,z = store["X"],store["Z"]-store["Facing"]
            self.assertLessEqual(min(max(0,abs(X-x)-W/2)**2+max(0,abs(Z-z)-D/2)**2 for X,Z,W,D in roads),36)

    def test_resources(self):
        root = assets / "Resources"
        for name in ("Tar","Meadow","Clinker","Precast"):
            for kind in ("BaseColor","Normal"):
                with (root / f"SaltmereVisuals/Textures/SM_{name}_{kind}.png").open("rb") as f:
                    self.assertEqual(struct.unpack(">II",f.read(24)[16:]),(2048,2048))
        data = (root / "MeadowRoots.bytes").read_bytes()
        self.assertGreater(len(data),1200000)
        for x,y,z in struct.iter_unpack("<fff",data):
            self.assertTrue(abs(x)<=500 and -575<=z<=320 and -1<y<20)

    def test_continuous_lawn(self):
        roots = (assets / "Resources/MeadowRoots.bytes").read_bytes()
        cells = set()
        counts = {}
        for x,y,z in struct.iter_unpack("<fff",roots):
            self.assertEqual((x%0.5,z%0.5),(.25,.25))
            cells.add((x,z))
            k = (x//8,z//8)
            counts[k] = counts.get(k,0)+1
        self.assertEqual(len(cells)*12,len(roots))
        self.assertGreater(len(cells),350000)
        self.assertLessEqual(max(counts.values())*36*5,65535)
        self.assertGreater(sum(n==256 for n in counts.values()),100)
        plan = json.loads((assets / "StreamingAssets/bay_shops.json").read_text(encoding="utf-8"))
        for l in plan["Lanes"]:
            for x in range(int(l["X"]*2-l["W"]),int(l["X"]*2+l["W"])):
                for z in range(int(l["Z"]*2-l["D"]),int(l["Z"]*2+l["D"])):
                    self.assertNotIn((x*.5+.25,z*.5+.25),cells)

    def test_entrance_walks(self):
        plan = json.loads((assets / "StreamingAssets/bay_shops.json").read_text(encoding="utf-8"))
        roads = [(l["X"],l["Z"],l["W"],l["D"],l["Y"]) for l in plan["Lanes"]]
        roads.extend([(0,0,165,6,0),(0,26,165,10,0),(0,-26,165,10,0),
                      (328,-328,96,7,8),(-328,-328,96,7,3)])
        cells = {(x,z) for x,y,z in struct.iter_unpack("<fff",(assets/"Resources/MeadowRoots.bytes").read_bytes())}
        for shop in plan["Stores"]:
            x,z,f=shop["X"],shop["Z"],shop["Facing"]
            gaps=[(Z-z)*-f-D/2 for X,Z,W,D,Y in roads if abs(X-x)<=W/2 and Y==shop["Y"] and (Z-z)*-f>=D/2]
            self.assertTrue(gaps,shop["Name"])
            self.assertLessEqual(min(gaps),6.5,shop["Name"])
            for i in range(int(min(gaps)*2)):
                for j in range(-2,3):
                    self.assertNotIn((x+j*.5+.25,z-f*(i*.5+.25)),cells,shop["Name"])
