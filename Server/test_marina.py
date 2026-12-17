"""Marina geometry and gameplay using real step handling and temporary SQLite saves."""
import pathlib, sys, tempfile, time, unittest, hashlib, math, struct
ROOT=pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Assets/StreamingAssets'))
from server import Game
from rules import CITY_X,CITY_ZONE,MOTEL_ZONE
from bay_shops import road_height,bypass,PILOTIS

class Marina(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.g=Game(self.temp.name+'/world.sqlite')
        self.join()
    def tearDown(self):
        self.g.db.close()
        self.temp.cleanup()
    def join(self):
        self.token=self.g.play({'Op':'join'})['Token']
        self.key=hashlib.sha256(self.token.encode()).hexdigest()
        self.seq=0
        self.op('travel',Kind=CITY_ZONE)
    def op(self,name,**fields):
        if name not in ('move','join'):self.seq+=1
        return self.g.play(dict(Op=name,Token=self.token,Seq=self.seq,**fields))
    def place(self,x,z):
        with self.g.db:self.g.db.execute('UPDATE players SET X=?,Z=? WHERE key=?',(x+CITY_X,z,self.key))
    def free(self,x,z):return self.g.clear(CITY_X+x,z)
    def step(self,x,z):
        self.g.seen[self.key]=time.monotonic()-1
        return self.op('move',X=x,Z=z,Yaw=79)
    def test_prom_rail_movement_and_bypass(self):
        for side in (-1,1):
            self.place(0,side*66.9)
            for _ in range(3):
                result=self.step(0,side)
                self.assertLess(result['Me']['Z']*side,67.55)
            self.place(10,side*66.9)
            for _ in range(2):result=self.step(0,side)
            self.assertGreater(result['Me']['Z']*side,69.5)
    def test_south_route(self):
        for k in range(-1312,1313):
            x=k/4
            for lane in (-3.5,0,3.5):self.assertTrue(self.free(x,bypass(x)+lane),(x,lane))
        for x in (-100,0,100):
            for d in (-6,6):self.assertFalse(self.free(x,bypass(x)+d))
    def test_continuous_trip_between_docks(self):
        # Traverse in 0.25 m samples, including both ramps onto land.
        route=[(-328,-328),(-316.5,-328),(-316.5,-360),(-328,-360),(-328,-414)]
        route.extend((x,bypass(x)) for x in range(-328,329))
        route.extend([(328,-414),(328,-328),(252,-328),(252,-318),(158,-114),(158,-110),(75,-110),(75,-58),(-75,-58),(-75,-110),(-158,-110),(-158,-114),(-252,-318),(-252,-328),(-328,-328)])
        for (x,z),(u,v) in zip(route,route[1:]):
            n=max(1,math.ceil(math.hypot(u-x,v-z)*4))
            for i in range(n+1):
                a=x+(u-x)*i/n;b=z+(v-z)*i/n
                self.assertTrue(self.free(a,b),(a,b))
    def test_parking_slope(self):
        for k in range(1300,1745):
            x=164+k/10
            self.assertTrue(self.free(x,-292),x)
            self.assertLess(abs(road_height(x,-292)-road_height(x+.1,-292)),.021)
        self.assertAlmostEqual(road_height(328,-292),4.8)
        for x,z in [(164,40.5),(164,31.5),(140,32),(143,40),(175,36),(160,29),(153,30)]:
            self.assertFalse(self.free(x+164,z-328),(x,z))
    def test_pilotis(self):
        for x,z in PILOTIS:
            for i in range(-7,8):self.assertTrue(self.free(x,z+i),(x,z+i))
            for dx in (-5.7,5.7):self.assertFalse(self.free(x+dx,z))
    def test_beach(self):
        import bay_shops as b
        for c in b.PLAN['Shores']:
            self.assertGreater(max(c['R'])-min(c['R']),30)
            for i,r in enumerate(c['R']):
                a=math.tau*i/len(c['R'])
                def point(u):
                    length=r+c['Run']*u
                    return c['X']+length*math.cos(a),c['Z']+length*math.sin(a)
                px,pz=point(.92)
                if not any(abs(px-e['X'])<5 and 0<pz-e['Z']<=65 for e in b.PLAN['Exits']):
                    self.assertTrue(b.land(px,pz))
                x,z=point(1.05)
                if b.crossing(x,z)<0 and abs(z-bypass(x))>6 and b.span(x,z)[1]>6 and not b.on_pier(x,z):
                    self.assertFalse(b.land(x,z),(x,z))
    def test_waterfront_access(self):
        import bay_shops as b
        for side in (-1,1):
            c=b.PLAN['Shores'][0]
            r=c['R'][0 if side>0 else 240]
            self.place(165*side,0)
            for _ in range(15):result=self.step(side,0)
            self.assertTrue(result['Me']['Swimming'])
            self.assertGreater((result['Me']['X']-CITY_X)*side,r+.94*c['Run'])
            self.assertFalse(self.free((r+c['Run'])*side,0))
            for z in range(73,84):
                self.assertTrue(self.free(10,z*side))
            heights=[road_height(side*(r+k*.1),0) for k in range(260)]
            self.assertTrue(all(y>=v for y,v in zip(heights,heights[1:])))
            self.assertLess(heights[-1],-.55)
    def test_swim_exit_and_damage(self):
        import bay_shops as b
        c=b.PLAN['Shores'][0]
        self.place(c['R'][0]+c['Run']*.94-.1,0)
        self.assertTrue(self.step(1,0)['Me']['Swimming'])
        self.assertEqual(self.step(0,0)['HP'],95)
        self.assertEqual(self.op('ride')['Msg'],'swimming')
        for _ in range(4):r=self.step(-1,0)
        self.assertFalse(r['Me']['Swimming'])
        self.assertEqual(self.step(0,0)['HP'],r['HP'])
        self.place(0,-442)
        self.assertFalse(self.step(0,0)['Me']['Swimming'])
    def test_water_death(self):
        self.place(230,0)
        with self.g.db as db:
            uid=db.execute("SELECT ID FROM players WHERE key=?",(self.key,)).fetchone()[0]
            db.execute("INSERT INTO bag VALUES(?,?,?)",(uid,'phone',2))
            db.execute("INSERT INTO private_stash VALUES(?,?,?)",(uid,0,1))
        for _ in range(20):r=self.step(0,0)
        self.assertTrue(r['Defeated'])
        self.assertEqual(r['Zone'],MOTEL_ZONE)
        self.assertEqual(sum(r['Loot']),0)
        self.assertFalse(r['Me']['Swimming'])
        self.assertEqual(db.execute("SELECT Qty FROM private_stash WHERE ID=?",(uid,)).fetchone()[0],1)
    def test_swim_no_shortcut(self):
        self.place(60,225)
        for _ in range(6):r=self.step(0,-1)
        self.assertFalse(r['Extracted'])
        self.assertTrue(r['Me']['Swimming'])
        self.place(230,0)
        self.g.riders.add(self.key)
        self.assertFalse(self.g.valid_step(self.key,CITY_X+230,0))
    def test_grade(self):
        for s in (-1,1):
            previous=.097
            for i in range(1,1001):
                u=i/1000
                height=road_height(s*(158+94*u),-114-204*u)
                self.assertLess(abs(height-previous),.015)
                previous=height
            self.assertAlmostEqual(previous,8.097 if s==1 else 3.097)
    def test_city_lots(self):
        import bay_shops as bay
        self.assertEqual(len(bay.PILOTIS),3)
        for x,z in bay.SOLID:self.assertFalse(self.free(x,z))
        for s in bay.STORES.values():
            if not s.get('Key'):continue
            def walk(u,v):return self.free(s['X']+s['Facing']*u,s['Z']+s['Facing']*v)
            for i in range(-10,14):
                self.assertTrue(walk(2.4,s['Desk']+i/10),s['Name'])
            self.assertFalse(walk(2.4,s['Desk']+1.85))
            for f in s['Fixtures']:self.assertFalse(walk(f['X'],f['Z']))
    def test_stockroom_routes(self):
        import bay_shops as bay
        from collections import deque
        for spec in bay.STORES.values():
            if not spec.get('Key'):continue
            def walk(i,j):
                return self.free(spec['X']+spec['Facing']*i/4,spec['Z']+spec['Facing']*j/4)
            end=round((spec['Desk']+1.85)*4)
            todo=deque([(0,0)])
            seen=set()
            while todo:
                i,j=todo.popleft()
                if (i,j) in seen or abs(i)>=spec['Width']*2 or j<0 or j>end:continue
                if not walk(i,j):continue
                seen.add((i,j))
                todo.extend([(i-1,j),(i+1,j),(i,j-1),(i,j+1)])
            self.assertIn((10,end-3),seen,spec['Name'])
            for i in range(-int(spec['Width']*2)+1,int(spec['Width']*2)):
                self.assertFalse(walk(i,end),spec['Name'])
            for side in (-1,1):
                for i in range(4,int(spec['Desk']*4)-1):
                    self.assertIn((side*(int(spec['Width']*2)-4),i),seen,spec['Name'])
    def test_dock_relocation(self):
        for x in (-164,164):
            with self.g.db as db:
                db.execute("UPDATE players SET X=?,Z=-164 WHERE key=?",(1500+x,self.key))
                db.execute("DELETE FROM upgrades WHERE version=7")
            self.g.db.close()
            self.g=Game(self.temp.name+'/world.sqlite')
            r=self.op('join')
            self.assertEqual(r['Me']['Z'],-328)
            self.assertEqual(self.op('join')['Me']['Z'],-328)
            self.assertTrue(self.op('ride')['Me']['Riding'])
            self.op('ride')
    def test_departures(self):
        from bay_shops import PLAN
        for e in PLAN['Exits']:
            x,z=e['X'],e['Z']
            self.place(x,z)
            for i in range(21):
                self.assertFalse(self.step(0,1)['Extracted'])
            self.assertEqual(self.op('travel',Kind=MOTEL_ZONE)['Msg'],'exit_bridge')
            self.assertTrue(self.step(0,1)['Extracted'])
            self.assertTrue(self.step(0,-1)['Extracted'])
            self.assertEqual(self.op('travel',Kind=MOTEL_ZONE)['Zone'],MOTEL_ZONE)
            self.op('travel',Kind=CITY_ZONE)
    def test_loss_before_exit(self):
        self.place(8,-8)
        r=self.op('robber')
        target=r['Me']['ID']
        with self.g.db as db:
            db.execute("INSERT INTO bag VALUES(?,?,?)",(target,'phone',2))
            db.execute("INSERT INTO equipped VALUES(?,?,?)",(target,1,4))
            db.execute("INSERT INTO private_stash VALUES(?,?,?)",(target,2,1))
            db.execute("UPDATE players SET Cash=333 WHERE ID=?",(target,))
        self.join()
        self.place(10,-8)
        self.assertEqual(self.op('police')['Role'],2)
        for i in range(4):
            self.assertEqual(self.op('duel',Choice=target)['Msg'],'ok')
            if i<3:self.assertEqual(self.op('duel',Choice=target)['Msg'],'wait')
            with self.g.db as db:db.execute('UPDATE trips SET Last=0')
        self.assertEqual(db.execute('SELECT Cash FROM players WHERE ID=?',(target,)).fetchone()[0],180)
        for table in ('bag','equipped'):
            self.assertIsNone(db.execute('SELECT * FROM '+table+' WHERE ID=?',(target,)).fetchone())
        self.assertEqual(db.execute("SELECT Qty FROM private_stash WHERE ID=?",(target,)).fetchone()[0],1)
    def test_scooter(self):
        self.assertEqual(self.op('ride')['Msg'],'dock')
        self.place(-8,0)
        self.assertTrue(self.op('ride')['Me']['Riding'])
        r=self.step(1,1)
        self.assertAlmostEqual(math.hypot(r['Me']['X']-CITY_X+8,r['Me']['Z']),5.25)
        self.assertEqual(r['Me']['Yaw'],79)
        self.assertEqual(self.op('pickup',Kind=0)['Msg'],'riding')
        self.assertEqual(self.op('travel',Kind=MOTEL_ZONE)['Msg'],'exit_bridge')
        self.place(60,199)
        self.assertFalse(self.op('travel',Kind=MOTEL_ZONE)['Me']['Riding'])
    def test_peer_vehicle(self):
        self.place(8,0);self.op('ride');self.step(1,0)
        self.join()
        r=self.step(0,0)
        self.assertTrue(r['People'][0]['Riding'])
        self.assertEqual(r['People'][0]['Yaw'],79)
    def test_vehicle_cannot_enter_store(self):
        self.place(8,0);self.op('ride');self.place(-15,4)
        self.assertLessEqual(self.step(0,1)['Me']['Z'],5.3)
        self.op('ride')
        self.assertGreater(self.step(0,1)['Me']['Z'],5.3)
    def test_model_files(self):
        for name in ('Coral','Dune','Azure','Oak','Rows','Grand','Steps','Terrace'):
            for lod in ('','Far'):
                data=(ROOT/'Assets/Resources/Coast'/(name+lod+'.bytes')).read_bytes()
                count=struct.unpack_from('<i',data)[0]
                self.assertEqual(len(data),4+49*count)
                for m,*q in struct.iter_unpack('<B12f',data[4:]):
                    self.assertLess(m,10)
                    self.assertTrue(all(math.isfinite(a) for a in q))
                if not lod:near=count
                else:self.assertLess(count,near*.25)


    def test_move_into_guardrails(self):
        for side in (-1,1):
            half=5 if side>0 else 3
            for sign in (-1,1):
                for u in (.023,.5,.977):
                    x=side*(158+94*u)
                    z=-114-204*u
                    nx=sign*side*102/math.sqrt(12613)
                    nz=sign*47/math.sqrt(12613)
                    for ride in (False,True):
                        self.place(x,z)
                        if ride:self.g.riders.add(self.key)
                        else:self.g.riders.discard(self.key)
                        for _ in range(3):
                            p=self.step(nx,nz)['Me']
                            self.assertLess((p['X']-CITY_X-x)*nx+(p['Z']-z)*nz,half-.55)
    def test_car_dock_and_authority(self):
        self.place(8,0)
        self.assertTrue(self.op('ride',Kind=1)['Me']['Car'])
        self.assertTrue(self.step(0,0)['Me']['Car'])
        self.assertFalse(self.op('ride')['Me']['Car'])
        for r in __import__('bay_shops').PLAN['Jumps']:
            self.place(8,0)
            self.op('ride',Kind=1)
            self.place(r['X']-17*r['Front'],r['Z'])
            peak=0
            for i in range(6):
                msg=self.step(r['Front'],0)
                peak=max(msg['Me']['Lift'],peak)
            self.assertGreater(peak,2.5)
            self.assertGreater((msg['Me']['X']-CITY_X-r['X'])*r['Front'],10)
            for i in range(4):self.step(0,0)
            self.assertFalse(self.op('ride')['Me']['Car'])
    def test_new_collectibles_pickup_and_resale(self):
        import json,showcases,rules
        self.place(8,0)
        self.assertEqual(self.op('robber')['Msg'],'ok')
        for n,item in enumerate(range(8,12)):
            shop=showcases.ROOMS[n]
            with self.g.db:
                self.g.db.execute('UPDATE bay_displays SET Items=?, Taken=0, Cycle=1 WHERE Name=?',(json.dumps([0,1,item]),shop['Name']))
            x,z=showcases.LOCATIONS[n][2]
            self.place(x-shop['Facing']*.85,z)
            r=self.op('take_display',Kind=n,Rank=1,Plot=2)
            self.assertEqual(r['Msg'],'ok')
            self.assertEqual(r['Loot'][item],1)
            self.assertEqual(len(r['Stash']),13)
            self.place(24,0)
            sold=self.op('sell',Kind=item)
            self.assertEqual(sold['Msg'],'ok')
            self.assertEqual(sold['Loot'][item],0)
            self.assertEqual(sold['Me']['Cash']-r['Me']['Cash'],rules.BASE_PRICE[item])
