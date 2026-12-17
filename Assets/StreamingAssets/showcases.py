"""One persistent display per interior. Caller holds the Game lock and SQLite transaction."""
import json
import secrets
import time
import bay_shops
from rules import fits, CITY_X, LOOT, need, add, index, contents, capacity, ranks, doc_key, in_city

ROOMS=[s for s in bay_shops.STORES.values() if s['Tier']]
POOLS={1:(7,7,1,1,6,0,9,11),2:(7,1,0,0,4,2,6,5,8,9,10,11),3:(0,2,2,5,5,5,4,6,8,10,11)}
LOCATIONS=[tuple(bay_shops.slots(s)) for s in ROOMS]

def stock(s):
    pool=POOLS[s['Tier']]
    featured={'MOBILE':(0,1),'BYTE':(2,0),'GALLERY':(5,),'GEAR':(6,7),'HOTEL':(0,7),'ARMS':(4,6)}
    items=list(featured.get(s['Name'],()))
    while len(items)<3:
        items.append(secrets.choice([i for i in pool if i not in items]))
    return json.dumps(items)

def install(db):
    with db:
        db.execute("""CREATE TABLE IF NOT EXISTS bay_displays(
            Name TEXT PRIMARY KEY, Items TEXT NOT NULL, Broken INTEGER DEFAULT 0,
            Taken INTEGER DEFAULT 0, Cycle INTEGER DEFAULT 1, Ready REAL DEFAULT 0)""")
        for s in ROOMS:
            if not db.execute("SELECT 1 FROM bay_displays WHERE Name=?",(s['Name'],)).fetchone():
                db.execute("INSERT INTO bay_displays(Name,Items) VALUES(?,?)",(s['Name'],stock(s)))

def current(db,s):
    name=s['Name']
    row=db.execute("SELECT * FROM bay_displays WHERE Name=?",(name,)).fetchone()
    if row['Ready'] and row['Ready']<=time.time():
        db.execute("UPDATE bay_displays SET Items=?,Broken=0,Taken=0,Cycle=Cycle+1,Ready=0 WHERE Name=?",(stock(s),name))
        return db.execute("SELECT * FROM bay_displays WHERE Name=?",(name,)).fetchone()
    return row

def nearby(db,p):
    if not in_city(p):return []
    result=[]
    for n,s in enumerate(ROOMS):
        if abs(p['X']-CITY_X-s['X'])>32 or abs(p['Z']-s['Z'])>32:continue
        row=current(db,s)
        result.append(dict(Id=n,Name=s['Name'],Items=json.loads(row['Items']),Cycle=row['Cycle'],
                           Broken=bool(row['Broken']),Taken=row['Taken']))
    return result

def interact(db,p,r):
    n=index(r,'Kind',len(ROOMS))
    slot=index(r,'Plot',3)
    s=ROOMS[n]
    uid=p['ID']
    need(in_city(p) and db.execute("SELECT Role FROM city WHERE ID=?",(uid,)).fetchone()[0]==1,'role')
    x,z=p['X']-CITY_X,p['Z']
    tx,tz=LOCATIONS[n][slot]
    levels=ranks(db,uid)
    need(bay_shops.inside_room(s,x,z) and (x-tx)**2+(z-tz)**2<=(2.1+.1*levels[4])**2,'location')
    row=current(db,s)
    need(r.get('Rank')==row['Cycle'],'stale')
    bit=1<<slot
    need(not row['Taken']&bit,'loot_empty')
    name=s['Name']
    if r['Op']=='smash':
        need(slot<2 and not row['Broken'],'open')
        db.execute('UPDATE bay_displays SET Broken=1,Ready=CASE WHEN Ready=0 THEN ? ELSE Ready END WHERE Name=?',(time.time()+180*s['Tier'],name))
        return
    need(slot==2 or row['Broken'],'glass')
    item=json.loads(row['Items'])[slot]
    items=contents(db,uid)
    need(fits(items,item,capacity(p)),'full_bag')
    items[item]+=1
    add(db,uid,LOOT[item],1)
    taken=row['Taken']|bit
    db.execute('UPDATE bay_displays SET Taken=?,Ready=CASE WHEN Ready=0 THEN ? ELSE Ready END WHERE Name=?',(taken,time.time()+180*s['Tier'],name))
    # One completion bonus per cabinet. Open-shelf items never trigger it.
    if slot<2 and taken&3==3:
        add(db,uid,'marked_credits',20)
        for _ in range(levels[0]):
            if not fits(items,1,capacity(p)):break
            add(db,uid,LOOT[1],1)
            items[1]+=1
        if secrets.randbelow(100)<15:
            bonus=3+secrets.randbelow(5)
            if fits(items,bonus,capacity(p)):add(db,uid,LOOT[bonus],1)
        roll=secrets.randbelow(1000)
        if roll<8:
            grade_roll=secrets.randbelow(100)
            grade=1 if grade_roll<70 else 2 if grade_roll<95 else 3
            add(db,uid,doc_key(int(roll>=2),grade),1)
