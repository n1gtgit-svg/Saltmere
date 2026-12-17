"""Integration regressions, local HTTP server and a disposable SQLite world."""
import http.client
import json
import pathlib
import sys
import tempfile
import threading
import time
import unittest
from unittest.mock import patch
from concurrent.futures import ThreadPoolExecutor
from http.server import ThreadingHTTPServer

sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'))
from server import Game, Handler
import showcases, bay_shops
from economy import SHOP_POINTS, CATALOG, STASH_CAPACITY
from rules import LOOT, BASE_PRICE, price, capacity
from rules import centre, origin, SLOTS, CITY_SPOTS, add, CITY_X, MOTEL_X, PRISON_X, CITY_ZONE, MOTEL_ZONE, PRISON_ZONE, HOME_ZONE, zone_at

class Sessions(unittest.TestCase):
    def test_mobile_buyers(self):
        a=self.player()
        self.call('travel',a,Kind=CITY_ZONE)
        self.assertEqual(len(bay_shops.PLAN['Vans']),3)
        for v in bay_shops.PLAN['Vans']:
            x,z=CITY_X+v['X'],v['Z']
            self.assertFalse(self.game.clear(x,z))
            self.assertFalse(self.game.clear(x,z+1.76))
            for i in range(-4,5):
                self.assertTrue(self.game.clear(x+i,z+3))
            with self.game.db:add(self.game.db,self.ids[a],LOOT[0],2)
            self.fixture(a,x,z-2,100)
            self.assertEqual(self.call('sell_all',a)['Msg'],'buyer')
            self.fixture(a,x,z+3)
            sale=self.call('sell',a,Kind=0)
            self.assertTrue(sale['AtVan'])
            self.assertEqual(sale['Me']['Cash'],100+price(0,0))
            sold=self.call('sell_all',a)
            self.assertEqual(sold['Me']['Cash'],100+2*price(0,0))
            self.assertEqual(self.call('sell_all',a)['Msg'],'bag')
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.path=self.temp.name+'/world.sqlite'
        self.game=Game(self.path)
        self.server=ThreadingHTTPServer(('127.0.0.1',0),Handler)
        self.server.game=self.game
        self.thread=threading.Thread(target=self.server.serve_forever)
        self.thread.start()
        self.seq={}
        self.ids={}
    def tearDown(self):
        self.server.shutdown()
        self.thread.join()
        self.server.server_close()
        self.game.db.close()
        self.temp.cleanup()
    def call(self,op,token='',**fields):
        conn=http.client.HTTPConnection(*self.server.server_address,timeout=3)
        if op not in ('move','join'):
            self.seq[token]+=1
            fields.setdefault('Seq',self.seq[token])
        conn.request('POST','/play',json.dumps(dict(Op=op,Token=token,**fields)))
        r=conn.getresponse()
        self.assertEqual(r.status,200)
        result=json.loads(r.read())
        conn.close()
        return result
    def player(self):
        r=self.call('join')
        token=r['Token']
        self.ids[token]=r['Me']['ID']
        self.seq[token]=0
        return token
    def fixture(self,t,x,z,cash=None):
        with self.game.lock,self.game.db:
            self.game.db.execute("UPDATE players SET X=?,Z=? WHERE ID=?",(x,z,self.ids[t]))
            if cash is not None:self.game.db.execute("UPDATE players SET Cash=? WHERE ID=?",(cash,self.ids[t]))
    def test_purchase_research_modules_and_trade(self):
        a,b=self.player(),self.player()
        self.assertEqual(self.call('register',a,Kind=0,Plot=1)['Msg'],'terminal')
        for t in (a,b):self.fixture(t,MOTEL_X,-6,6000)
        for t in (a,b):self.call('document',t,Kind=0,Rank=1)
        with ThreadPoolExecutor(2) as pool:
            outcomes=list(pool.map(lambda t:self.call('register',t,Kind=0,Plot=1),(a,b)))
        self.assertCountEqual([v['Msg'] for v in outcomes],['ok','taken'])
        if outcomes[0]['Msg']!='ok':a,b=b,a
        self.assertEqual(self.call('join',b)['Me']['Cash'],5680)
        self.assertEqual(self.call('research',a,Kind=2,Rank=1)['Msg'],'ok')
        self.assertEqual(self.call('research',a,Kind=2,Rank=2)['Msg'],'tier')
        self.call('document',a,Kind=0,Rank=3)
        self.assertEqual(self.call('register',a,Kind=0,Plot=7)['Msg'],'ok')
        self.assertEqual(self.call('research',a,Kind=2,Rank=2)['Msg'],'ok')
        x,z=origin(7)
        self.fixture(b,x,z)
        self.assertFalse(self.call('join',b)['Terminal'])
        self.fixture(a,x,z)
        for k in range(len(SLOTS)):
            self.assertEqual(self.call('module',a,Kind=k,Rank=2)['Msg'],'ok')
        self.assertEqual(self.call('install',a,Kind=1,Rank=2)['Msg'],'table')
        self.fixture(a,x+4,z-3)
        for k in range(len(SLOTS)):
            r=self.call('install',a,Kind=k,Rank=2)
            self.assertEqual(r['Msg'],'ok')
            self.assertEqual(r['Homes'][1][SLOTS[k]],2+int(k==0))
        self.assertEqual(self.call('install',a,Kind=1,Rank=2)['Msg'],'bag')
        self.assertEqual(self.call('paint',a,Kind=4)['Homes'][1]['Paint'],4)
        prices=[]
        for n in (-1,1,6,7):
            with self.game.lock,self.game.db:add(self.game.db,self.ids[a],'phone',1)
            self.fixture(a,CITY_X+24,0) if n==-1 else self.fixture(a,centre(n)[0],centre(n)[1]+9)
            before=self.call('join',a)
            after=self.call('sell',a,Kind=0)
            prices.append(after['Me']['Cash']-before['Me']['Cash'])
            self.assertEqual(prices[-1],before['Prices'][0])
        self.assertEqual(prices,[80,100,120,140])
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        saved=self.call('join',a)
        self.assertEqual(saved['Homes'][1]['Paint'],4)
        self.assertEqual(saved['Owners'][1],saved['Owners'][7])
        self.assertEqual(saved['Ranks'][2],2)
    def display(self,t,name,slot,op,cycle=1):
        n=next(i for i,s in enumerate(showcases.ROOMS) if s['Name']==name)
        s=showcases.ROOMS[n]
        x,z=showcases.LOCATIONS[n][slot]
        x+=s['Facing']*(1 if slot<2 else -1)
        self.assertTrue(self.game.clear(CITY_X+x,z))
        self.fixture(t,CITY_X+x,z)
        return self.call(op,t,Kind=n,Plot=slot,Rank=cycle)
    def test_city(self):
        a,b,c,d=[self.player() for _ in range(4)]
        self.assertEqual(self.call('join',a)['Role'],0)
        self.assertEqual(self.call('travel',b,Kind=CITY_ZONE)['Zone'],CITY_ZONE)
        self.assertEqual(self.call('police',b)['Msg'],'station')
        self.call('travel',a,Kind=CITY_ZONE)
        for t in (b,c,d):self.fixture(t,CITY_X+10,-8)
        for t in (b,c):self.assertEqual(self.call('police',t)['Role'],2)
        self.assertEqual(self.call('police',d)['Msg'],'full')
        self.assertEqual(self.call('robber',a)['Role'],1)
        self.fixture(a,*CITY_SPOTS[0])
        self.assertEqual(self.call('raid',a,Kind=0)['Msg'],'invalid')
        self.assertEqual(self.display(a,'MOBILE',0,'take_display')['Msg'],'glass')
        self.assertEqual(self.display(a,'MOBILE',0,'smash')['Msg'],'ok')
        self.assertEqual(self.display(a,'MOBILE',0,'take_display')['Loot'][0],1)
        self.assertEqual(self.display(a,'MOBILE',0,'take_display')['Msg'],'loot_empty')
        self.fixture(a,*CITY_SPOTS[0])
        self.assertEqual(self.call('catch',b,Choice=self.ids[a])['Msg'],'distance')
        self.fixture(b,*CITY_SPOTS[0])
        self.assertEqual(self.call('catch',b,Choice=self.ids[a])['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Role'],0)
        self.fixture(c,CITY_X+41.9,0)
        time.sleep(.12)
        self.assertEqual(self.call('move',c,X=1,Z=0)['Role'],2)
        self.fixture(c,CITY_X+60,199)
        self.assertEqual(self.call('travel',c,Kind=MOTEL_ZONE)['Role'],0)
        self.assertEqual(self.call('police',d)['Role'],2)
        time.sleep(.12)
        self.assertEqual(self.call('move',c,X=-1,Z=0)['Role'],0)
        self.assertEqual(self.call('leave',d)['Officers'],1)
        self.fixture(a,MOTEL_X,0)
        self.assertEqual(self.call('robber',a)['Msg'],'city')
    @patch("rules.secrets.randbelow",return_value=99)
    def test_loot_to_home(self,rng):
        a=self.player()
        self.call('travel',a,Kind=CITY_ZONE)
        self.assertEqual(self.call('robber',a)['Role'],1)
        for name in ('MOBILE','BYTE'):
            self.assertEqual(self.display(a,name,0,'smash')['Msg'],'ok')
            claim=self.display(a,name,0,'take_display')
            if name=='MOBILE':claim=self.display(a,name,1,'take_display')
            self.assertEqual(claim['Me']['Cash'],180)
        self.assertEqual(claim['Loot'][:3],[1,1,1])
        self.assertEqual(self.call('sell_all',a)['Msg'],'buyer')
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        self.assertEqual(self.call('join',a)['Loot'][:3],[1,1,1])
        self.fixture(a,CITY_X+24,0)
        sold=self.call('sell_all',a)
        self.assertEqual(sum(sold['Loot']),0)
        self.assertEqual(sold['Me']['Cash'],480)
        self.assertEqual(self.call('sell_all',a)['Me']['Cash'],480)
        self.fixture(a,MOTEL_X,-6)
        self.call('document',a,Kind=0,Rank=1)
        self.assertEqual(self.call('register',a,Kind=0,Plot=1)['Me']['Cash'],160)
        for op in ('job','load','deliver','gather','buy'):
            self.assertEqual(self.call(op,a,Kind=0)['Msg'],'invalid')

    def test_ten_houses_and_expiration(self):
        a,b=self.player(),self.player()
        for t in (a,b):self.fixture(t,MOTEL_X,-6,5000)
        self.call('document',a,Kind=0,Rank=1)
        self.call('register',a,Kind=0,Plot=0)
        for slot in range(1,10):
            self.assertEqual(self.call('document',b,Kind=1,Rank=1)['Msg'],'ok')
            out=self.call('register',b,Kind=1,Plot=15*slot)
            self.assertEqual(out['Msg'],'ok')
        self.assertEqual(len(out['Homes']),10)
        self.assertEqual(out['Owners'][0],self.ids[a])
        self.assertEqual(self.call('select',b,Plot=0)['Msg'],'plot')
        self.fixture(b,*origin(0))
        self.assertFalse(self.call('join',b)['Terminal'])
        self.fixture(b,*origin(135))
        self.assertTrue(self.call('join',b)['Terminal'])
        with self.game.lock,self.game.db:self.game.db.execute("UPDATE leases SET Ends=1 WHERE Plot=135")
        expired=self.call('join',b)
        self.assertFalse(expired['Terminal'])
        self.assertEqual(expired['Me']['Plot'],-1)
        self.assertEqual(len(expired['Homes']),9)
    def test_rare_documents_and_bonus_loot(self):
        t=self.player()
        self.call('travel',t,Kind=CITY_ZONE)
        self.call('robber',t)
        self.fixture(t,*CITY_SPOTS[0])
        for kind,roll in enumerate((0,5)):
            with self.game.lock,self.game.db:
                self.game.db.execute("UPDATE bay_displays SET Taken=0,Broken=0 WHERE Name='MOBILE'")
            self.display(t,'MOBILE',0,'smash')
            self.display(t,'MOBILE',0,'take_display')
            with patch('rules.secrets.randbelow',side_effect=[0,kind,roll,99]):
                result=self.display(t,'MOBILE',1,'take_display')
            self.assertEqual(result['Documents'][3*kind+2],1)
            self.assertEqual(result['Loot'][3+kind],1)

        self.fixture(t,CITY_X+24,0)
        sold=self.call('sell_all',t)
        self.assertEqual(sold['Documents'],result['Documents'])
        self.fixture(t,MOTEL_X,-6)
        self.assertEqual(self.call('register',t,Kind=0,Plot=0)['Msg'],'document')
        self.assertEqual(self.call('register',t,Kind=0,Plot=7)['Msg'],'ok')
        self.assertEqual(self.call('register',t,Kind=1,Plot=22)['Msg'],'ok')

    def test_grant_tax_and_collection(self):
        owner,tenant,other=self.player(),self.player(),self.player()
        for p in (owner,tenant,other):self.fixture(p,MOTEL_X,-6,2000)
        self.call('document',owner,Kind=0,Rank=1)
        self.call('register',owner,Kind=0,Plot=1)
        for t in (other,tenant):
            self.assertEqual(self.call('grant',t,Plot=16,Choice=self.ids[tenant])['Msg'],'owner')
        free=self.call('grant',owner,Plot=16,Choice=self.ids[tenant])
        self.assertEqual(free['Msg'],'ok')
        self.assertEqual(free['Me']['Cash'],1680)
        self.assertEqual(self.call('join',tenant)['Me']['Cash'],2000)
        self.assertEqual(free['Homes'][1]['Ends'],0)
        self.assertEqual(self.call('grant',owner,Plot=16,Choice=self.ids[other])['Msg'],'taken')
        self.assertEqual(self.call('research',tenant,Kind=2,Rank=1)['Me']['Cash'],1940)
        self.assertEqual(self.call('join',owner)['Balances'][1],3)
        self.call('document',other,Kind=1,Rank=1)
        self.call('register',other,Kind=1,Plot=31)
        self.call('document',other,Kind=1,Rank=1)
        self.assertEqual(self.call('renew',other,Plot=31)['Msg'],'ok')
        self.assertEqual(self.call('join',owner)['Balances'][1],7)
        with self.game.lock,self.game.db:add(self.game.db,self.ids[other],'marked_credits',100)
        self.fixture(other,CITY_X+24,0)
        before=self.call('join',other)
        self.assertEqual(before['Net'],95)
        after=self.call('exchange',other)
        self.assertEqual(after['Me']['Cash']-before['Me']['Cash'],95)
        self.assertEqual(self.call('exchange',other)['Msg'],'empty')
        self.assertEqual(self.call('join',owner)['Balances'][1],12)
        self.assertEqual(self.call('collect',owner,Plot=1)['Msg'],'collector')
        x,z=centre(1)
        for player in (other,owner):self.fixture(player,x+3,z+4)
        self.assertEqual(self.call('collect',other,Plot=1)['Msg'],'owner')
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        self.assertEqual(self.call('collect',owner,Plot=1)['Me']['Cash'],1692)
        self.assertEqual(self.call('collect',owner,Plot=1)['Msg'],'empty')

    def test_motel_entrance(self):
        t=self.player()
        for _ in range(24):
            time.sleep(.07)
            if self.call('move',t,X=0,Z=-1)['Terminal']:break
        self.assertTrue(self.call('join',t)['Terminal'])

    def test_empty_district_plots_and_owned_house(self):
        a=self.player(); n=1; cx,cz=centre(n)
        # The six former decorative buildings must not block unowned district land.
        for dx in (-23,0,23):
            for dz in (-17,32):
                self.assertTrue(self.game.clear(cx+dx,cz+dz))
        px,pz=origin(n)
        self.assertTrue(self.game.clear(px+3,pz))
        self.fixture(a,MOTEL_X,-6,500)
        self.call('document',a,Kind=0,Rank=1)
        self.assertEqual(self.call('register',a,Kind=0,Plot=n)['Msg'],'ok')
        self.assertFalse(self.game.clear(px+3,pz))
        self.assertTrue(self.game.clear(px,pz))
        self.assertTrue(self.game.clear(px,pz+2.5))

    def test_city_avenue_has_clear_roads_and_interaction_points(self):
        for b in bay_shops.PLAN['Lots']:
            self.assertFalse(self.game.clear(CITY_X+b['X'],b['Z']))
        for x in (-75,-45,-15,15,45,75):
            for z in (-10,10):self.assertTrue(self.game.clear(CITY_X+x,z))
        for x in range(-80,81):self.assertTrue(self.game.clear(CITY_X+x,0))
        for x,z in (*CITY_SPOTS,(CITY_X+24,0),(CITY_X+10,-8)):
            self.assertTrue(self.game.clear(x,z))

    def test_bay_service_and_pickup_clearance(self):
        shop=(CITY_X-15,4)
        self.assertIn(shop,SHOP_POINTS)
        for x,z in (shop,*CITY_SPOTS,(CITY_X+24,0),(CITY_X+10,-8)):
            for dx,dz in ((0,0),(.5,0),(-.5,0),(0,.5),(0,-.5)):
                self.assertTrue(self.game.clear(x+dx,z+dz),(x,z,dx,dz))

    def test_bay_promenade_walk(self):
        for side in (-1,1):
            for x in range(-76,77):
                self.assertTrue(self.game.clear(CITY_X+x,side*63))
            for x in (-45,15,45):
                for z in range(64):
                    self.assertTrue(self.game.clear(CITY_X+x,side*z),(x,side*z))

    def test_shop_doors_and_counters(self):
        from bay_shops import STORES
        for name,s in STORES.items():
            x,z,d=CITY_X+s['X'],s['Z'],s['Facing']
            for side in (-1,1):
                self.assertFalse(self.game.clear(x+side*1.35,z),name)
                self.assertFalse(self.game.clear(x+side*(s['Width']/2-.48),z+d),name)
                self.assertFalse(self.game.clear(x+side*s['Width']/2,z+d),name)
            for i in range(-10,int((s['Desk']-.4)*10)+1):
                self.assertTrue(self.game.clear(x,z+d*i/10),name)
            self.assertFalse(self.game.clear(x,z+d*s['Desk']),name)
            self.assertFalse(self.game.clear(x,z+d*s['Depth']),name)

    def test_shops_walk_in_and_out(self):
        from bay_shops import STORES
        token=self.player()
        key=__import__('hashlib').sha256(token.encode()).hexdigest()
        def step(v):
            self.game.seen[key]=time.monotonic()-1
            return self.call('move',token,X=0,Z=v)
        for name,s in STORES.items():
            x,z,d=CITY_X+s['X'],s['Z'],s['Facing']
            self.fixture(token,x+1.6,z-d)
            self.assertLess((step(d)['Me']['Z']-z)*d,0,name)
            self.fixture(token,x,z-d)
            for _ in range(10):r=step(d)
            self.assertEqual(r['Store'],name)
            self.assertLess((r['Me']['Z']-z)*d,s['Desk'])
            self.assertEqual(self.call('join',token)['Store'],name)
            for _ in range(10):
                r=step(-d)
                if (r['Me']['Z']-z)*d<0:break
            self.assertLess((r['Me']['Z']-z)*d,0,name)

    def test_counter_trade_and_no_remote_purchase(self):
        a,b=self.player(),self.player()
        self.fixture(a,CITY_X-15,12,cash=500)
        self.fixture(b,CITY_X-15,13.2,cash=500)
        self.assertEqual(self.call('buy_gear',b,Kind=2,Store='GEAR')['Msg'],'gear_shop')
        self.assertEqual(self.call('buy_gear',a,Kind=2)['Me']['Cash'],370)
        self.fixture(a,CITY_X+24,-11.2)
        r=self.call('sell_all',a)
        self.assertEqual(r['Store'],'BUYER')
        self.assertEqual(r['Me']['Cash'],370+price(CATALOG[2][0],0))
        self.assertEqual(self.call('sell_all',a)['Msg'],'bag')
        self.assertEqual(self.call('join',b)['Me']['Cash'],500)

    def test_counter_city_roles(self):
        for n,(x,z) in enumerate(((-24,-11.2),(60,-41.1))):
            a=self.player()
            self.fixture(a,CITY_X+x,z)
            self.assertEqual(self.call('robber',a)['Msg'],'ok')
            name=('MOBILE','BYTE')[n]
            self.assertEqual(self.call('join',a)['Store'],name)
            self.assertEqual(self.display(a,name,0,'smash')['Msg'],'ok')
            self.fixture(a,CITY_X,0)
            self.assertEqual(self.call('take_display',a,Kind=n+1,Rank=1,Plot=0)['Msg'],'location')

    def test_archipelago(self):
        for side in (-1,1):
            for i in range(501):
                t=i/500
                self.assertTrue(self.game.clear(CITY_X+side*(158+94*t),-114-204*t))
            self.assertFalse(self.game.clear(CITY_X+side*208,0))
            for z in (-7,7,30):self.assertFalse(self.game.clear(CITY_X+side*300,z))
            tiers={s['Tier'] for s in showcases.ROOMS if s['X']*side>230}
            self.assertEqual(tiers,{1,2,3})
        self.assertEqual({s['Tier'] for s in showcases.ROOMS if abs(s['X'])<82},{1,2,3})

    def test_display_reach_and_role(self):
        a=self.player()
        self.assertEqual(self.display(a,'COVE',2,'take_display')['Msg'],'role')
        self.call('robber',a)
        for s in showcases.ROOMS:
            name=s['Name']
            self.assertEqual(self.display(a,name,0,'smash')['Msg'],'ok')
            self.assertEqual(self.display(a,name,1,'smash')['Msg'],'open')
        self.assertEqual(self.display(a,'COVE',2,'take_display')['Msg'],'ok')
        self.assertEqual(self.display(a,'VISTA',0,'take_display',999)['Msg'],'stale')
        self.assertEqual(self.display(a,'REED',1,'take_display')['Msg'],'ok')

    def test_display_taken_once_and_refresh(self):
        a,b=self.player(),self.player()
        for t in (a,b):
            self.call('travel',t,Kind=CITY_ZONE)
            self.call('robber',t)
        self.display(a,'GALLERY',0,'smash')
        with ThreadPoolExecutor(2) as pool:
            result=list(pool.map(lambda t:self.display(t,'GALLERY',0,'take_display'),(a,b)))
        self.assertEqual(sorted(r['Msg'] for r in result),['loot_empty','ok'])
        self.assertEqual(sum(r['Loot'][5] for r in result),1)
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        self.call('robber',a)
        self.assertEqual(self.display(a,'GALLERY',0,'take_display')['Msg'],'loot_empty')
        with self.game.lock,self.game.db:
            self.game.db.execute("UPDATE bay_displays SET Ready=1 WHERE Name='GALLERY'")
        self.assertEqual(self.display(a,'GALLERY',0,'take_display')['Msg'],'stale')
        self.assertEqual(self.display(a,'GALLERY',0,'take_display',2)['Msg'],'glass')

    def test_all_indoor_items_have_access(self):
        for i,s in enumerate(showcases.ROOMS):
            for slot,(x,z) in enumerate(showcases.LOCATIONS[i]):
                stand=x+s['Facing']*(.85 if slot<2 else -.85)
                self.assertTrue(self.game.clear(CITY_X+stand,z),(s['Name'],slot))
                self.assertTrue(bay_shops.inside_room(s,stand,z))
            if s['Style']=='House':
                self.assertTrue(self.game.clear(CITY_X+s['X']-1.55*s['Facing'],s['Z']+(s['Desk']-1.08)*s['Facing']))

    def test_case_capacity_and_early_access(self):
        a=self.player()
        self.call('travel',a,Kind=CITY_ZONE)
        self.call('robber',a)
        n=next(i for i,s in enumerate(showcases.ROOMS) if s['Name']=='BYTE')
        self.fixture(a,CITY_X+24.5,7.75)
        self.assertEqual(self.call('smash',a,Kind=n,Plot=0,Rank=1)['Msg'],'location')
        self.assertEqual(self.display(a,'BYTE',0,'smash')['Msg'],'ok')
        with self.game.lock,self.game.db:add(self.game.db,self.ids[a],LOOT[0],64)
        self.assertEqual(self.display(a,'BYTE',0,'take_display')['Msg'],'full_bag')
        b=self.player()
        self.call('travel',b,Kind=CITY_ZONE)
        self.call('robber',b)
        self.assertEqual(self.display(b,'BYTE',0,'take_display')['Loot'][2],1)

    def test_old_world_backup(self):
        a=self.player()
        with self.game.lock,self.game.db:self.game.db.execute("DROP TABLE bay_displays")
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        self.assertEqual(len(list(pathlib.Path(self.temp.name).glob('*.pre-islands-*.bak'))),1)
        self.assertEqual(self.call('join',a)['Me']['Cash'],180)

    def test_legacy_gear_position(self):
        a=self.player()
        self.fixture(a,CITY_X-15,11.8,cash=391)
        r=self.call("join",a)
        self.assertEqual(r["Me"]["Z"],11.8)
        self.fixture(a,CITY_X-15,13.2,cash=391)
        r=self.call('join',a)
        self.assertEqual((r['Me']['X'],r['Me']['Z'],r['Me']['Cash']),(CITY_X-15,4,391))
        self.assertEqual(self.call('join',a)['Me'],r['Me'])

    def test_walk_and_run_server_speed(self):
        a=self.player(); self.call('travel',a,Kind=0)
        cx,cz=centre(0); key=__import__('hashlib').sha256(a.encode()).hexdigest()
        for magnitude,cap in ((.38,1.03),(1.0,2.7),(10.0,2.7)):
            self.fixture(a,cx,cz)
            self.game.seen[key]=time.monotonic()-1
            r=self.call('move',a,X=magnitude,Z=0)
            self.assertAlmostEqual(r['Me']['X']-cx,cap,places=2)

    def test_world_travel_and_isolation(self):
        a,b=self.player(),self.player()
        first=self.call('join',a)
        self.assertEqual((first['Zone'],first['Me']['X'],first['Me']['Cash']),(MOTEL_ZONE,MOTEL_X,180))
        self.assertTrue(any(x['ID']==self.ids[b] for x in first['People']))
        self.assertEqual(self.call('travel',a,Kind=99)['Msg'],'invalid')
        self.assertEqual(self.call('travel',a,Kind=HOME_ZONE)['Msg'],'plot')
        moved=self.call('travel',a,Kind=0)
        self.assertEqual((moved['Zone'],moved['Me']['X'],moved['Me']['Z']),(0,*centre(0)))
        self.assertEqual(moved['People'],[])
        self.fixture(a,centre(0)[0]+43.99,centre(0)[1]);time.sleep(.12)
        edge=self.call('move',a,X=1,Z=0)
        self.assertEqual(edge['Zone'],0);self.assertLessEqual(edge['Me']['X'],centre(0)[0]+44)
        self.call('travel',a,Kind=MOTEL_ZONE);self.fixture(a,MOTEL_X,-6,500)
        self.call('document',a,Kind=0,Rank=1);self.call('register',a,Kind=0,Plot=0)
        home=self.call('travel',a,Kind=HOME_ZONE)
        self.assertEqual(home['Zone'],0);self.assertEqual(home['Me']['Plot'],0)
        self.assertTrue(self.game.clear(home['Me']['X'],home['Me']['Z']))
        self.assertEqual(self.call('surrender',a)['Msg'],'location')
        self.call('travel',a,Kind=CITY_ZONE);self.call('robber',a);self.fixture(a,*CITY_SPOTS[0]);self.display(a,'MOBILE',0,'smash')
        self.assertEqual(self.call('travel',a,Kind=MOTEL_ZONE)['Msg'],'exit_bridge')
        self.fixture(a,CITY_X+60,199)
        self.assertEqual(self.call('travel',a,Kind=MOTEL_ZONE)['Msg'],'ok')
        prison=self.call('travel',a,Kind=PRISON_ZONE)
        self.assertEqual((prison['Zone'],prison['Role'],prison['Spot']),(PRISON_ZONE,0,-1))
        self.assertEqual(self.call('surrender',a)['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Me']['Plot'],0)

    def test_zone_chat(self):
        a,b=self.player(),self.player()
        first=self.call('chat',a,Choice='hello')
        self.assertEqual(first['Chat'][-1],dict(ID=self.ids[a],Text='hello'))
        self.assertEqual(self.call('chat',a,Choice='again')['Msg'],'wait')
        self.assertEqual(self.call('join',b)['Chat'][-1]['Text'],'hello')
        self.assertEqual(self.call('travel',b,Kind=CITY_ZONE)['Chat'],[])
        self.assertEqual(self.call('chat',b,Choice='x'*121)['Msg'],'invalid')
        self.assertEqual(self.call('chat',b,Choice='city')['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Chat'][-1]['Text'],'hello')

    def test_world_id_and_migration(self):
        a=self.player();b=self.player();self.fixture(a,MOTEL_X,-6,700)
        self.call('document',a,Kind=0,Rank=1);self.call('register',a,Kind=0,Plot=0)
        with self.game.lock,self.game.db:
            self.game.db.execute('DELETE FROM upgrades WHERE version=5')
            self.game.db.execute('UPDATE players SET X=-162,Z=-72 WHERE ID=?',(self.ids[a],))
            self.game.db.execute('UPDATE players SET X=0,Z=-6 WHERE ID=?',(self.ids[b],))
        wid=self.game.world_id;self.game.db.close();self.server.game=self.game=Game(self.path)
        self.assertEqual(self.game.world_id,wid)
        first=self.call('join',a);self.assertEqual(first['Zone'],0);self.assertEqual(first['Me']['Plot'],0);self.assertEqual(first['Me']['Cash'],380)
        self.assertEqual(first['Owners'][0],self.ids[a]);self.assertEqual(self.call('join',b)['Zone'],MOTEL_ZONE)
        self.game.db.close();self.server.game=self.game=Game(self.path)
        again=self.call('join',a);self.assertEqual((again['Me']['X'],again['Me']['Z']),(first['Me']['X'],first['Me']['Z']))
        conn=http.client.HTTPConnection(*self.server.server_address,timeout=3);conn.request('GET','/world');res=conn.getresponse();self.assertEqual(res.status,200);self.assertEqual(json.loads(res.read()),{'WorldID':wid,'Protocol':5});conn.close()
        conn=http.client.HTTPConnection(*self.server.server_address,timeout=3);conn.request('POST','/play',json.dumps({'Op':'join','Token':'invalid'}));res=conn.getresponse();self.assertEqual(res.status,403);res.read();conn.close()

    def test_no_street_rewards(self):
        a=self.player()
        for z in (20,-23):
            for i,x in enumerate((-72,-45,-18,15,45,72)):
                self.fixture(a,CITY_X+x,z)
                result=self.call('pickup',a,Kind=i+(6 if z<0 else 0))
                self.assertEqual(result['Msg'],'invalid')
                self.assertEqual(result['Pickups'],[])
                self.assertEqual(sum(result['Loot']),0)

    def test_old_street_spawns_retired(self):
        a=self.player()
        with self.game.lock,self.game.db:
            add(self.game.db,self.ids[a],LOOT[0],2)
            self.game.db.execute("CREATE TABLE world_pickups (Slot INTEGER PRIMARY KEY, Item INTEGER, Ready REAL)")
            self.game.db.execute("INSERT INTO world_pickups VALUES(0,2,0)")
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        self.fixture(a,CITY_X-72,20)
        result=self.call('join',a)
        self.assertEqual(result['Pickups'],[])
        self.assertEqual(result['Loot'][0],2)
        self.assertIsNone(self.game.db.execute("SELECT name FROM sqlite_master WHERE name='world_pickups'").fetchone())

    def test_stacks_and_extra_slots(self):
        a=self.player()
        with self.game.lock,self.game.db:
            for i,n in ((5,11),(7,6),(12,4)):add(self.game.db,self.ids[a],LOOT[i],n)
        r=self.call('join',a)
        self.assertEqual(r['Used'],8)
        self.assertEqual([x['Qty'] for x in r['Grid']],[3,1,10,1,5,1])
        for slot in (3,4):self.assertEqual(self.call('equip',a,Kind=slot)['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Used'],5)
        for slot in (3,4):self.assertEqual(self.call('unequip',a,Kind=slot)['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Used'],8)

    def test_equipment_persists_and_cannot_duplicate(self):
        a=self.player()
        with self.game.lock,self.game.db:
            add(self.game.db,self.ids[a],'game_weapon',1)
            add(self.game.db,self.ids[a],'armour',1)
            add(self.game.db,self.ids[a],'bag',1)
        before=self.call('join',a)
        self.assertEqual(before['Equipped'],[-1]*5)
        for slot,item in enumerate((3,4,6)):
            response=self.call('equip',a,Kind=slot)
            self.assertEqual(response['Msg'],'ok')
            self.assertEqual(response['Equipped'][slot],item)
            self.assertEqual(response['Loot'][item],0)
            self.assertEqual(self.call('equip',a,Kind=slot)['Msg'],'equipped')
        self.assertEqual(self.call('unequip',a,Kind=1)['Msg'],'ok')
        self.assertEqual(self.call('unequip',a,Kind=1)['Msg'],'not_equipped')
        self.assertEqual(self.call('equip',a,Kind=1)['Msg'],'ok')
        self.game.db.close()
        self.server.game=self.game=Game(self.path)
        saved=self.call('join',a)
        self.assertEqual(saved['Equipped'],[3,4,6,-1,-1])
        self.assertEqual([saved['Loot'][i] for i in (3,4,6)],[0,0,0])
        self.assertEqual(self.call('unequip',a,Kind=0)['Msg'],'ok')
        taken=self.call('join',a)
        self.assertEqual(taken['Loot'][3],1)
        self.assertEqual(taken['Equipped'],[-1,4,6,-1,-1])

    def test_equipment_unequip_respects_capacity_and_peer_state(self):
        a,b=self.player(),self.player()
        with self.game.lock,self.game.db:
            add(self.game.db,self.ids[a],'armour',1)
            add(self.game.db,self.ids[a],'phone',48)
        self.assertEqual(self.call('equip',a,Kind=1)['Msg'],'ok')
        with self.game.lock,self.game.db:
            add(self.game.db,self.ids[a],'headphones',1)
        self.assertEqual(self.call('unequip',a,Kind=1)['Msg'],'full_bag')
        self.assertEqual(self.call('join',a)['Equipped'],[-1,4,-1,-1,-1])
        # Other players see only the server-validated equipment state.
        self.assertEqual(self.call('join',b)['People'][0]['Equipped'],[-1,4,-1,-1,-1])
        self.assertEqual(self.call('unequip',a,Kind=8)['Msg'],'invalid')
        self.assertEqual(self.call('equip',a,Kind='1')['Msg'],'invalid')
        with self.game.lock,self.game.db:
            add(self.game.db,self.ids[a],'headphones',-1)
        self.assertEqual(self.call('unequip',a,Kind=1)['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Loot'][4],1)

    def test_motel_terminal_has_accessible_gear_shop(self):
        a=self.player()
        self.fixture(a,MOTEL_X,-6,cash=1000)
        state=self.call('join',a)
        self.assertTrue(state['Terminal'])
        self.assertTrue(state['MotelShopTerminal'])
        self.assertTrue(state['GearShop'])
        self.assertEqual(state['GearCatalog'][1],dict(Item=4,Cost=205))
        purchase=self.call('buy_gear',a,Kind=1)
        self.assertEqual(purchase['Msg'],'ok')
        self.assertEqual(purchase['Me']['Cash'],795)
        self.assertEqual(purchase['Loot'][4],1)
        self.assertEqual(self.call('equip',a,Kind=1)['Msg'],'ok')
        self.assertEqual(self.call('join',a)['Equipped'][1],4)

    def test_private_house_terminal_cannot_buy_gear_remotely(self):
        a=self.player()
        self.fixture(a,MOTEL_X,-6,cash=2000)
        self.assertEqual(self.call('document',a,Kind=0,Rank=1)['Msg'],'ok')
        self.assertEqual(self.call('register',a,Kind=0,Plot=0)['Msg'],'ok')
        self.fixture(a,*origin(0))
        state=self.call('join',a)
        self.assertTrue(state['Terminal'])
        self.assertFalse(state['MotelShopTerminal'])
        self.assertFalse(state['GearShop'])
        self.assertEqual(self.call('buy_gear',a,Kind=1)['Msg'],'gear_shop')

    def test_motel_shop_range_and_disabled_funds(self):
        a=self.player()
        self.fixture(a,MOTEL_X,-6,cash=180)
        self.assertEqual(self.call('buy_gear',a,Kind=1)['Msg'],'funds')
        self.fixture(a,MOTEL_X+4,-6,cash=500)
        state=self.call('join',a)
        self.assertFalse(state['MotelShopTerminal'])
        self.assertFalse(state['GearShop'])
        self.assertEqual(self.call('buy_gear',a,Kind=1)['Msg'],'gear_shop')
        self.assertEqual(self.call('join',a)['Me']['Cash'],500)

    def test_equipment_store_server_prices_and_limits(self):
        a=self.player();self.assertEqual(self.call('buy_gear',a,Kind=0)['Msg'],'gear_shop')
        self.fixture(a,*SHOP_POINTS[0]);r=self.call('join',a)
        self.assertTrue(r['GearShop']);self.assertTrue(r['HasGearPoint'])
        self.assertEqual(r['GearCatalog'],[dict(Item=i,Cost=c) for i,c in CATALOG])
        self.assertEqual(self.call('buy_gear',a,Kind=0)['Msg'],'funds')
        self.fixture(a,*SHOP_POINTS[1],cash=2000)
        for k,(item,cost) in enumerate(CATALOG):
            prev=self.call('join',a);r=self.call('buy_gear',a,Kind=k,Rank=0,Plot=0)
            self.assertEqual(r['Msg'],'ok');self.assertEqual(r['Me']['Cash'],prev['Me']['Cash']-cost)
            self.assertEqual(r['Loot'][item],prev['Loot'][item]+1)
            self.assertGreater(cost,price(item,3))
        self.assertEqual(self.call('buy_gear',a,Kind=999)['Msg'],'invalid')
        with self.game.lock,self.game.db:add(self.game.db,self.ids[a],LOOT[0],20)
        prev=self.call('join',a);r=self.call('buy_gear',a,Kind=0)
        self.assertEqual(r['Msg'],'full_bag');self.assertEqual(r['Me']['Cash'],prev['Me']['Cash'])

    def test_private_storage_access_and_persistence(self):
        a,b=self.player(),self.player()
        self.fixture(a,MOTEL_X,-6,500)
        self.call('document',a,Kind=0,Rank=1);self.call('register',a,Kind=0,Plot=0)
        with self.game.lock,self.game.db:add(self.game.db,self.ids[a],LOOT[0],2)
        self.assertEqual(self.call('stash_put',a,Kind=0)['Msg'],'stash_home')
        self.fixture(a,*origin(0));self.fixture(b,*origin(0))
        self.assertTrue(self.call('join',a)['StashAccess'])
        self.assertFalse(self.call('join',b)['StashAccess'])
        self.assertEqual(self.call('stash_take',b,Kind=0)['Msg'],'stash_home')
        r=self.call('stash_put',a,Kind=0);self.assertEqual((r['Msg'],r['Loot'][0],r['Stash'][0]),('ok',1,1))
        self.game.db.close();self.server.game=self.game=Game(self.path)
        self.assertEqual(self.call('join',a)['Stash'][0],1)
        self.assertEqual(self.call('join',b)['Stash'][0],0)
        r=self.call('stash_take',a,Kind=0);self.assertEqual((r['Msg'],r['Loot'][0],r['Stash'][0]),('ok',2,0))
        self.assertEqual(self.call('stash_take',a,Kind=0)['Msg'],'empty')
        with self.game.lock,self.game.db:self.game.db.execute('INSERT INTO private_stash VALUES(?,?,?)',(self.ids[a],1,STASH_CAPACITY))
        self.assertEqual(self.call('stash_put',a,Kind=0)['Msg'],'stash_full')
        with self.game.lock,self.game.db:add(self.game.db,self.ids[a],LOOT[0],62)
        self.assertEqual(self.call('stash_take',a,Kind=1)['Msg'],'full_bag')

    def test_gear_purchase_resident_tax(self):
        owner,tenant=self.player(),self.player()
        self.fixture(owner,MOTEL_X,-6,1000);self.fixture(tenant,MOTEL_X,-6,1000)
        self.call('document',owner,Kind=0,Rank=1);self.call('register',owner,Kind=0,Plot=0)
        self.call('grant',owner,Plot=15,Choice=self.ids[tenant])
        self.fixture(tenant,*SHOP_POINTS[0]);r=self.call('buy_gear',tenant,Kind=0)
        self.assertEqual(r['Msg'],'ok')
        self.assertEqual(self.call('join',owner)['Balances'][0],CATALOG[0][1]*5//100)

if __name__=='__main__':unittest.main()
