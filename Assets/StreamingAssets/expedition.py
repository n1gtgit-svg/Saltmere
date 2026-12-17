"""Authenticated city sessions. Progress is derived from server positions."""
import bay_shops as bay
from rules import CITY_X, MOTEL_X, in_city, need, near, LOOT, doc_key

def install(db):
    db.execute('CREATE TABLE IF NOT EXISTS trips(ID TEXT PRIMARY KEY,Funds INTEGER,HP INTEGER DEFAULT 100,Last REAL DEFAULT 0,Lost INTEGER DEFAULT 0)')
    db.execute('UPDATE trips SET Last=0')
    db.execute('CREATE TABLE IF NOT EXISTS exposure(ID TEXT PRIMARY KEY, Carry REAL NOT NULL)')

def enter(db,p):
    db.execute('INSERT OR IGNORE INTO trips(ID,Funds) VALUES(?,?)',(p['ID'],p['Cash']))

def safe(p):
    return in_city(p) and bay.extracted(p['X']-CITY_X,p['Z'])

def status(db,p):
    row=db.execute('SELECT HP,Lost FROM trips WHERE ID=?',(p['ID'],)).fetchone()
    return dict(AtVan=bay.at_van(p["X"]-CITY_X,p["Z"]),HP=row[0] if row else 100,Defeated=bool(row and row[1]),Extracted=safe(p),
                Crossing=bay.crossing(p['X']-CITY_X,p['Z']) if in_city(p) else -1)

def contest(game,p,target,now):
    db=game.db
    need(in_city(p) and not safe(p) and type(target)==str,'location')
    row=db.execute('SELECT c.Role,t.Last FROM trips t JOIN city c USING(ID) WHERE ID=?',(p['ID'],)).fetchone()
    other=db.execute('SELECT p.*,c.Role,t.HP,t.Funds FROM players p JOIN city c USING(ID) JOIN trips t USING(ID) WHERE ID=?',(target,)).fetchone()
    need(row and other and row[0] in (1,2) and other['Role']==3-row[0],'role')
    need(now-row[1]>=1,'wait')
    need(in_city(other) and not safe(other) and now-game.seen.get(other['key'],-100)<5 and near(p,other['X'],other['Z'],2.4),'distance')
    for k in range(1,16):
        x=p['X']+(other['X']-p['X'])*k/16
        z=p['Z']+(other['Z']-p['Z'])*k/16
        need(game.clear(x,z),'distance')
    db.execute('UPDATE trips SET Last=? WHERE ID=?',(now,p['ID']))
    if other['HP']>25:
        db.execute('UPDATE trips SET HP=HP-25 WHERE ID=?',(target,))
        return
    defeat(game,target,other['key'],other['Funds'])

def defeat(game,target,key,funds):
    db=game.db
    db.execute('DELETE FROM exposure WHERE ID=?',(target,))
    items=[*LOOT,'marked_credits',*(doc_key(k,t) for k in range(2) for t in (1,2,3))]
    db.executemany('DELETE FROM bag WHERE ID=? AND item=?',[(target,i) for i in items])
    db.execute('DELETE FROM equipped WHERE ID=?',(target,))
    db.execute('UPDATE players SET X=?,Z=0,Cash=min(Cash,?) WHERE ID=?',(MOTEL_X,funds,target))
    db.execute('UPDATE city SET Role=0,Spot=-1 WHERE ID=?',(target,))
    db.execute('UPDATE trips SET HP=100,Lost=1 WHERE ID=?',(target,))
    game.riders.discard(key)

WATER_DPS=5

def wet(p):
    return in_city(p) and bay.swimming(p['X']-CITY_X,p['Z'])

def exposure(game,key,p,elapsed):
    # Fractional HP survives stepping out, reconnects and server restarts.
    if elapsed<=0 or not wet(p):return False
    db=game.db
    uid=p['ID']
    hp,funds,carry=db.execute("SELECT HP,Funds,coalesce(Carry,0) FROM trips LEFT JOIN exposure USING(ID) WHERE ID=?",(uid,)).fetchone()
    total=carry+elapsed*WATER_DPS
    damage=int(total+1e-8)
    if damage>=hp:
        defeat(game,uid,key,funds)
        p.update(X=MOTEL_X,Z=0,Cash=min(funds,p['Cash']))
        return True
    db.execute("INSERT OR REPLACE INTO exposure VALUES(?,?)",(uid,max(0,total-damage)))
    if damage:db.execute("UPDATE trips SET HP=HP-? WHERE ID=?",(damage,uid))
    return False
