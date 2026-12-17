"""Asset contracts shared by the client camera, streaming and the world plan."""
import json
import math
import struct
import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
COAST = ASSETS / "Resources" / "Coast"
PLAN = json.loads((ASSETS / "StreamingAssets/bay_shops.json").read_text(encoding="utf-8-sig"))
FACE = struct.Struct("<B12f")


def models():
    for lot in PLAN["Lots"]:
        skin = lot.get("Skin", 0)
        yield "Bay%02d" % (skin if skin > 0 else lot["Type"])


def faces(key):
    data = (COAST / (key + ".bytes")).read_bytes()
    count, = struct.unpack_from("<i", data)
    if count < 1 or len(data) != 4 + FACE.size * count:
        raise ValueError(f"Invalid record count in {key}")
    return FACE.iter_unpack(memoryview(data)[4:])


def y_range(key):
    ys = [y for f in faces(key) for y in f[2::3]]
    return min(ys), max(ys)


class Foundation(unittest.TestCase):
    def test_camera_heights_before_streaming(self):
        for key in sorted(set(models())):
            with self.subTest(key=key):
                lo, hi = y_range(key)
                low, high = y_range(key + "Far")
                self.assertGreater(high, low)
                self.assertAlmostEqual(hi - lo, high - low, places=5)

    def test_coast_decoder_contract(self):
        for path in COAST.glob("*.bytes"):
            with self.subTest(key=path.stem):
                for f in faces(path.stem):
                    self.assertLess(f[0], 10)
                    self.assertTrue(all(map(math.isfinite, f[1:])))

    def test_residential_cells(self):
        cells = {}
        for lot, key in zip(PLAN["Lots"], models()):
            x, z = lot["X"], lot["Z"]
            if lot["Type"] == 29:
                x, z = x + 1.7, z + .35
            cell = math.floor(x / 64), math.floor(z / 64)
            cells.setdefault(cell, []).append(key)
            self.assertTrue((COAST / (key + "Far.bytes")).is_file())
            self.assertGreater(lot["W"], 4 if lot["Type"] == 29 else 0)
            self.assertGreater(lot["D"], 1.6 if lot["Type"] == 29 else 0)
        self.assertTrue(any(len(c) < 3 for c in cells.values()))
        self.assertTrue(any(len(c) >= 3 for c in cells.values()))
        self.assertGreater(len(PLAN["Lots"]), len(set(models())))

