import sqlite3,random,sys,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
import economy,rules

class PackTests(unittest.TestCase):
    def test_old_gear(self):
        with sqlite3.connect(':memory:') as db:
            db.execute('CREATE TABLE equipped (ID TEXT NOT NULL, Slot INTEGER NOT NULL CHECK(Slot BETWEEN 0 AND 2), Item INTEGER NOT NULL, PRIMARY KEY(ID,Slot))')
            db.execute("INSERT INTO equipped VALUES('a',1,4)")
            economy.install_economy(db)
            db.execute("INSERT INTO equipped VALUES('a',4,12)")
            economy.install_economy(db)
            self.assertEqual(economy.equipped(db,'a'),[-1,4,-1,-1,12])
    def test_pack(self):
        randomizer=random.Random(222)
        for _ in range(400):
            items=[randomizer.randrange(7) for _ in rules.LOOT]
            used=set()
            counts=[0]*len(items)
            for s in rules.grid(items):
                self.assertLessEqual(s['At']%4+s['W'],4)
                self.assertTrue(1<=s['Qty']<=s['Limit']<=10)
                counts[s['Item']]+=s['Qty']
                for x in range(s['W']):
                    for y in range(s['H']):
                        pos=s['At']+x+y*4
                        self.assertNotIn(pos,used)
                        used.add(pos)
            self.assertEqual(items,counts)
            self.assertEqual(used,set(range(rules.cells(items))))
    def test_full_with_space_in_stack(self):
        items=[0]*len(rules.LOOT)
        items[5]=151
        self.assertTrue(rules.fits(items,5,16))
        self.assertFalse(rules.fits(items,7,16))
        items[5]=160
        self.assertFalse(rules.fits(items,5,16))
