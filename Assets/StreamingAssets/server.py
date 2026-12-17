"""Saltmere LAN server. Python 3.9+, no external packages."""
import argparse
import drive
import bay_shops
import showcases
from pathlib import Path
import hashlib
import json
import math
import secrets
import sqlite3
import threading
import time
from collections import deque
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from rules import counter_name, expire_leases, Rule, need, centre, origin, apply, snapshot, install_schema, city_tick, city_action, city_state, zone_at, zone_bounds, arrival, CITY_X, MOTEL_X, PRISON_X, CITY_ZONE, MOTEL_ZONE, PRISON_ZONE, HOME_ZONE, in_city

from economy import install_economy, economy_action, economy_state, equipped, OPS

import expedition
class Game:
    def __init__(self, path):
        self.db = sqlite3.connect(path, check_same_thread=False)
        self.db.row_factory = sqlite3.Row
        if self.db.execute("SELECT 1 FROM sqlite_master WHERE name='players'").fetchone() and not self.db.execute("SELECT 1 FROM sqlite_master WHERE name='bay_displays'").fetchone():
            if str(path)!=':memory:':
                backup=Path(str(path)+'.pre-islands-'+secrets.token_hex(4)+'.bak')
                target=sqlite3.connect(str(backup))
                try:self.db.backup(target)
                finally:target.close()
        self.lock = threading.Lock()
        self.seen = {}
        self.riders=set()
        self.cars={}
        expedition.install(self.db)
        self.headings={}
        self.chat={n:deque(maxlen=12) for n in range(18)}
        self.chat_last={}
        self.db.executescript("""
        PRAGMA journal_mode=WAL;
        CREATE TABLE IF NOT EXISTS players (key TEXT PRIMARY KEY, ID TEXT UNIQUE, X REAL, Z REAL, Cash INTEGER, Job INTEGER, Completed INTEGER, Plot INTEGER, Stock INTEGER, Shop INTEGER, Seq INTEGER);
        CREATE UNIQUE INDEX IF NOT EXISTS land ON players(Plot) WHERE Plot>=0;
        CREATE TABLE IF NOT EXISTS pieces (Plot INTEGER,I INTEGER,J INTEGER,Kind INTEGER,Rot INTEGER, PRIMARY KEY(Plot,I,J));
        CREATE TABLE IF NOT EXISTS market (supply INTEGER);
        INSERT INTO market SELECT 0 WHERE NOT EXISTS(SELECT 1 FROM market);
        CREATE TABLE IF NOT EXISTS districts (N INTEGER PRIMARY KEY, Manager TEXT DEFAULT '', Tax INTEGER DEFAULT 5, Treasury INTEGER DEFAULT 0, Level INTEGER DEFAULT 1, Mandate INTEGER DEFAULT 0);
        CREATE TABLE IF NOT EXISTS candidates (N INTEGER, ID TEXT, PRIMARY KEY(N,ID));
        CREATE TABLE IF NOT EXISTS ballots (N INTEGER, Voter TEXT, Choice TEXT, PRIMARY KEY(N,Voter));
        """)
        with self.db:
            self.db.executemany("INSERT OR IGNORE INTO districts(N) VALUES(?)",[(i,) for i in range(15)])

        install_schema(self.db)
        install_economy(self.db)
        showcases.install(self.db)
        with self.db:
            self.db.execute("CREATE TABLE IF NOT EXISTS world_meta (name TEXT PRIMARY KEY, value TEXT NOT NULL)")
            self.db.execute("INSERT OR IGNORE INTO world_meta VALUES('id',?)",(secrets.token_hex(16),))
            self.world_id=self.db.execute("SELECT value FROM world_meta WHERE name='id'").fetchone()[0]
            if not self.db.execute("SELECT 1 FROM upgrades WHERE version=5").fetchone():
                # Preserve all ownership, document and plot IDs. Translate only position.
                for row in self.db.execute("SELECT ID,X,Z FROM players").fetchall():
                    x,z=row['X'],row['Z']
                    n=max(0,min(4,int((x+225)//90)))+5*max(0,min(2,int((z+135)//90)))
                    old_x,old_z=(n%5-2)*90,(n//5-1)*90
                    # The old central district overlapped with the city; keep a resident at their plot.
                    local_home=False
                    for (plot,) in self.db.execute("SELECT Plot FROM houses WHERE ID=?",(row['ID'],)):
                        if plot%15==n:
                            px,pz=origin(plot);cx,cz=centre(n)
                            if abs(x-old_x-(px-cx))<=7 and abs(z-old_z-(pz-cz))<=7:local_home=True
                    if not local_home and abs(x)<=3.3 and -9<=z<=3:
                        nx,nz=x+MOTEL_X,z
                    elif not local_home and abs(x)<=42 and abs(z)<=32:
                        nx,nz=x+CITY_X,z
                    else:
                        cx,cz=centre(n);nx=cx+max(-44,min(44,x-old_x));nz=cz+max(-44,min(44,z-old_z))
                    if not self.clear(nx,nz):nx,nz=arrival(zone_at(nx,nz))
                    self.db.execute("UPDATE players SET X=?,Z=? WHERE ID=?",(nx,nz,row['ID']))
                self.db.execute("INSERT INTO upgrades VALUES(5)")

            if not self.db.execute("SELECT 1 FROM upgrades WHERE version=7").fetchone():
                # Move only old city positions. No item or property data changes.
                for row in self.db.execute("SELECT ID,X,Z FROM players WHERE X>=1250 AND X<1750").fetchall():
                    x,z=row['X']-1500,row['Z']
                    if z<-105 and abs(x)>110:
                        x+=164 if x>0 else -164
                        z-=164
                    if not self.clear(CITY_X+x,z) or bay_shops.extracted(x,z):
                        x,z=0,0
                    self.db.execute("UPDATE players SET X=?,Z=? WHERE ID=?",(CITY_X+x,z,row['ID']))
                self.db.execute("INSERT INTO upgrades VALUES(7)")
            if not self.db.execute("SELECT 1 FROM upgrades WHERE version=10").fetchone():
                for row in self.db.execute("SELECT ID,X,Z FROM players WHERE X BETWEEN ? AND ?",(CITY_X-72,CITY_X+72)).fetchall():
                    if bay_shops.promenade_blocked(row["X"]-CITY_X,row["Z"]):
                        self.db.execute("UPDATE players SET Z=? WHERE ID=?",(67 if row["Z"]>0 else -67,row["ID"]))
                self.db.execute("INSERT INTO upgrades VALUES(10)")
            if not self.db.execute('SELECT 1 FROM upgrades WHERE version=200').fetchone():
                for row in self.db.execute('SELECT ID,X,Z FROM players WHERE X BETWEEN ? AND ?',(CITY_X-500,CITY_X+500)).fetchall():
                    if not self.clear(row['X'],row['Z']):
                        self.db.execute('UPDATE players SET X=?,Z=0 WHERE ID=?',(CITY_X,row['ID']))
                self.db.execute('INSERT INTO upgrades VALUES(200)')

    def clear(self,x,z):
        n=zone_at(x,z)
        def walls(dx,dz):
            return ((abs(abs(dx)-3)<.33 and abs(dz)<2.8) or
                    (abs(dz+2.5)<.33 and abs(dx)<3.3) or
                    (abs(dz-2.5)<.33 and .99<abs(dx)<3.3))
        if n==MOTEL_ZONE:
            dx=x-MOTEL_X
            if walls(dx,z+6):return False
            return not any(abs(dx-i*10)<4.32 and abs(z+18)<3.32 for i in (-3,-2,-1,1,2,3))
        if n==PRISON_ZONE:
            dx=x-PRISON_X
            return not ((abs(dx)<12.32 and abs(z+18)<3.32) or abs(abs(dx)-24)<.52 or (abs(abs(dx)-18)<2.57 and abs(z+20)<2.57))
        if n==CITY_ZONE:
            dx=x-CITY_X
            if not bay_shops.land(dx,z) or not bay_shops.infrastructure(dx,z) or not bay_shops.clear(dx,z):return False
            if abs(dx-10)<2.32 and abs(z+10)<1.32:return False
            return True
        cx,cz=centre(n)
        for slot in range(10):
            home_id=n+15*slot
            px,pz=origin(home_id)
            if abs(x-px)>=7 or abs(z-pz)>=7:continue
            home=self.db.execute("SELECT Fence FROM houses WHERE Plot=?",(home_id,)).fetchone()
            if home and walls(x-px,z-pz):return False
            if home and home[0]:
                dx,dz=x-px,z-pz
                if abs(abs(dx)-6)<.32 and abs(dz)<6.32:return False
                if abs(abs(dz)-6)<.32 and abs(dx)<6.32 and (dz>0 or abs(dx)>1.3):return False
        return True

    def valid_step(self,key,x,z):
        if zone_at(x,z)==CITY_ZONE and bay_shops.swimming(x-CITY_X,z):
            return key not in self.riders
        if not self.clear(x,z):return False
        if key in self.riders:
            return not any(bay_shops.inside_room(s,x-CITY_X,z) for s in bay_shops.STORES.values())
        return True

    def play(self, req):
        with self.lock, self.db:
            return self.step(req)

    def step(self, r):
        expire_leases(self.db)
        op = r.get('Op')
        token = r.get('Token','')
        new = op == 'join' and not token
        if new:
            token = secrets.token_hex(32)
        key = hashlib.sha256(token.encode()).hexdigest()
        if new:
            self.db.execute("INSERT INTO players VALUES(?,?,?,0,180,0,0,-1,0,0,0)", (key,key[:12],MOTEL_X))
        row = self.db.execute("SELECT * FROM players WHERE key=?", (key,)).fetchone()
        need(row, 'identity')
        p = dict(row)
        del p['key']
        now = time.monotonic()
        city_tick(self.db,p,now)
        msg = 'ok'
        if in_city(p):expedition.enter(self.db,p)
        elapsed=min(2.,max(0.,now-self.seen.get(key,now)))
        if expedition.exposure(self,key,p,elapsed):
            msg='defeated'
            if op not in ('move','join') and r.get('Seq')==p['Seq']+1:p['Seq']+=1
            op='join'
        escaped=expedition.safe(p)
        # Old saves may be in the former open road now occupied by GEAR.
        if op == 'join' and in_city(p):
            gear = bay_shops.STORES['GEAR']
            if bay_shops.blocked(gear, p['X']-CITY_X, p['Z']):
                p['X'], p['Z'] = CITY_X + gear['X'], gear['Z'] - 1.3
            if not expedition.wet(p) and not self.clear(p['X'],p['Z']):
                p['X'],p['Z']=CITY_X,0
        if op=='join' or not in_city(p):self.riders.discard(key)
        if escaped:
            self.riders.discard(key)
            self.db.execute("UPDATE city SET Role=0 WHERE ID=?",(p['ID'],))
        if op == 'move' and not escaped:
            x,z = float(r.get('X',0)),float(r.get('Z',0))
            need(math.isfinite(x) and math.isfinite(z),'invalid')
            yaw=r.get('Yaw',0)
            if type(yaw) in (float,int) and -3600<=yaw<=3600:self.headings[key]=yaw%360
            if key in self.cars and key in self.riders:
                self.cars[key].move(self,key,p,x,z,min(.5,elapsed))
            else:
                speed=2.65 if expedition.wet(p) else 10.5 if key in self.riders else 5.4
                scale = min(.5,max(0,now-self.seen.get(key,now)))*speed/max(1,math.hypot(x,z))
                steps=max(1,math.ceil(scale*math.hypot(x,z)/.28))
                lo,hi,bottom,top=zone_bounds(zone_at(p['X'],p['Z']))
                for _ in range(steps):
                    nx=max(lo,min(hi,p['X']+x*scale/steps))
                    nz=max(bottom,min(top,p['Z']+z*scale/steps))
                    if self.valid_step(key,nx,p['Z']):
                        p['X']=nx
                    if self.valid_step(key,p['X'],nz):
                        p['Z']=nz
            city_tick(self.db,p,now)
        elif op not in ('move','join'):
            if r.get('Seq') == p['Seq']+1:
                try:
                    if expedition.wet(p):need(op in ('leave','chat'),'swimming')
                    if escaped:need(op in ('travel','leave'),'extracted')
                    if key in self.riders:need(op in ('ride','chat','travel','leave'),'riding')
                    if op=='ride':
                        if key in self.riders:
                            need(key not in self.cars or self.cars[key].h<.1,'riding')
                            self.riders.discard(key)
                        else:
                            need(in_city(p) and any((p['X']-CITY_X-x)**2+(p['Z']-z)**2<=9 for x,z in bay_shops.DOCKS),'dock')
                            self.riders.add(key)
                            if r.get("Kind")==1:self.cars[key]=drive.Car()
                    elif op=='chat':
                        text=r.get('Choice')
                        need(isinstance(text,str),'invalid')
                        text=''.join(c for c in text.strip() if c.isprintable())
                        need(0<len(text)<=120,'invalid')
                        need(now-self.chat_last.get(key,-1000)>=1.0,'wait')
                        self.chat_last[key]=now
                        self.chat[zone_at(p['X'],p['Z'])].append(dict(ID=p['ID'],Text=text))
                    elif op=='duel':
                        expedition.contest(self,p,r.get('Choice'),now)
                    elif op=='travel':
                        target=r.get('Kind')
                        need(type(target)==int and 0<=target<=HOME_ZONE,'invalid')
                        need(not in_city(p) or escaped,'exit_bridge')
                        role=self.db.execute("SELECT Role,Spot FROM city WHERE ID=?",(p['ID'],)).fetchone()
                        need(not role or role[1]<0 or target==PRISON_ZONE,'busy')
                        self.riders.discard(key)
                        if target==HOME_ZONE:
                            need(p['Plot']>=0 and self.db.execute("SELECT 1 FROM houses WHERE Plot=? AND ID=?",(p['Plot'],p['ID'])).fetchone(),'plot')
                            px,pz=origin(p['Plot'])
                            p['X'],p['Z']=px,pz-7
                        else:p['X'],p['Z']=arrival(target)
                        self.db.execute("UPDATE city SET Role=0,Spot=-1 WHERE ID=?",(p['ID'],))
                        self.db.execute('DELETE FROM exposure WHERE ID=?',(p['ID'],))
                        self.db.execute('DELETE FROM trips WHERE ID=?',(p['ID'],))
                        if in_city(p):expedition.enter(self.db,p)
                        city_tick(self.db,p,now)
                    elif op=='surrender':
                        need(zone_at(p['X'],p['Z'])==PRISON_ZONE,'location')
                        self.db.execute("UPDATE city SET Role=0,Spot=-1 WHERE ID=?",(p['ID'],))
                    elif op in ('smash','take_display'):
                        showcases.interact(self.db,p,r)
                    elif op in ('robber','police','catch','leave'):
                        city_action(self.db,p,r,now)
                    elif op in OPS:
                        economy_action(self.db,p,r)
                    else:
                        apply(self.db,p,r)
                except Rule as error:
                    msg = str(error)
                p['Seq'] += 1
            else:
                msg = 'sequence'
        if expedition.safe(p):
            self.riders.discard(key)
            self.db.execute('UPDATE city SET Role=0 WHERE ID=?',(p['ID'],))
        if op=='leave':self.riders.discard(key)
        self.seen[key] = now
        p['Swimming']=expedition.wet(p)
        p['Riding']=key in self.riders
        if not p['Riding']:self.cars.pop(key,None)
        for_car=lambda ident:dict(Car=ident in self.cars,Lift=self.cars[ident].h if ident in self.cars else 0,Pitch=self.cars[ident].pitch if ident in self.cars else 0)
        p.update(for_car(key))
        p['Yaw']=self.headings.get(key,0)
        self.db.execute("UPDATE players SET X=:X,Z=:Z,Cash=:Cash,Job=:Job,Completed=:Completed,Plot=:Plot,Stock=:Stock,Shop=:Shop,Seq=:Seq WHERE ID=:ID",p)
        others,owners = [],['']*15
        for n,owner in self.db.execute("SELECT District,Owner FROM titles"):
            owners[n]=owner
        for a in self.db.execute("SELECT p.key,p.ID,p.X,p.Z,coalesce(c.Role,0) AS Role FROM players p LEFT JOIN city c USING(ID)"):
            if a['key']!=key and zone_at(a['X'],a['Z'])==zone_at(p['X'],p['Z']) and now-self.seen.get(a['key'],-100000)<5:
                others.append(dict({k:a[k] for k in ('ID','X','Z','Role')},Swimming=expedition.wet(a),**for_car(a['key']),Riding=a['key'] in self.riders,Yaw=self.headings.get(a['key'],0),Equipped=equipped(self.db,a['ID'])))
        return dict(Protocol=5,BayLayout=200,**expedition.status(self.db,p),Displays=showcases.nearby(self.db,p),Store=counter_name(p),Zone=zone_at(p['X'],p['Z']),Chat=list(self.chat[zone_at(p['X'],p['Z'])]),Me=p,Msg=msg,People=others,Owners=owners,Token=token if new else '',**snapshot(self.db,p),**city_state(self.db,p,now),**economy_state(self.db,p))

class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        if self.path!='/world':self.send_error(404);return
        body=json.dumps(dict(WorldID=self.server.game.world_id,Protocol=5)).encode()
        self.send_response(200)
        self.send_header('Content-Type','application/json')
        self.send_header('Content-Length',str(len(body)))
        self.end_headers();self.wfile.write(body)

    def do_POST(self):
        try:
            need(self.path=='/play','invalid')
            length=int(self.headers.get('Content-Length',0))
            need(0<length<=2048,'invalid')
            data=json.loads(self.rfile.read(length))
            body=json.dumps(self.server.game.play(data),allow_nan=False).encode()
        except (ValueError,TypeError,KeyError,AttributeError,Rule) as err:
            self.send_error(403 if str(err)=='identity' else 400)
            return
        self.send_response(200)
        self.send_header('Content-Type','application/json')
        self.send_header('Content-Length',str(len(body)))
        self.end_headers()
        self.wfile.write(body)
    def log_message(self,*args):
        pass

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--host',default='127.0.0.1')
    parser.add_argument('--port',type=int,default=7790)
    parser.add_argument('--save',default='saltmere.sqlite')
    args=parser.parse_args()
    server=ThreadingHTTPServer((args.host,args.port),Handler)
    server.game=Game(args.save)
    print(f'Saltmere | {args.host}:{args.port}',flush=True)
    server.serve_forever()
