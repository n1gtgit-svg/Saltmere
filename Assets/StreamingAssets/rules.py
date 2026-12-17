"""District, research, module and resource rules for Saltmere."""
import math
import secrets
import time

DISTRICT_COST=(320,850,1800)
RESEARCH_COST=(60,140,300)
MODULE_COST=(40,100,220)
SLOTS=('House','Fence','Gate','Garage','Warehouse','Lamp','Generator','Farm','Decor','Foundation','Facade','Roof','Entrance','Windows')
POLICE_LIMIT=2
CITY_X=3500
MOTEL_X=2000
PRISON_X=2500
CITY_ZONE,MOTEL_ZONE,PRISON_ZONE,HOME_ZONE=15,16,17,18
CITY_SPOTS=((CITY_X-24,0),(CITY_X+60,-35.9))
LOOT=('phone','headphones','laptop','game_weapon','armour','jewels','bag','medicine','camera','radio','perfume','shades','plate')
BASE_PRICE=(80,60,160,140,110,220,70,50,135,55,90,75,42)
RENT_COST=(80,200,420)
LEASE_SECONDS=7*86400
TAX_PERCENT=5
HOME_OFFSETS=((18,18),(-34,18),(-18,18),(0,18),(34,18),(-34,-34),(-18,-34),(0,-34),(18,-34),(34,-34))

def doc_key(kind,grade):
    return f'doc{kind}-{grade}'

def expire_leases(db):
    expired="SELECT Plot FROM leases WHERE Ends>0 AND Ends<=?"
    now=int(time.time())
    for home in db.execute("SELECT h.* FROM houses h JOIN leases USING(Plot) WHERE Ends>0 AND Ends<=?",(now,)).fetchall():
        for k,field in enumerate(SLOTS):
            rank=home[field]-int(k==0)
            if rank>0:add(db,home['ID'],module_key(k,rank),1)
    db.execute("UPDATE players SET Plot=-1 WHERE Plot IN ("+expired+")",(now,))
    db.execute("DELETE FROM houses WHERE Plot IN ("+expired+")",(now,))
    db.execute("DELETE FROM leases WHERE Ends>0 AND Ends<=?",(now,))


class Rule(Exception):
    pass

def need(test, message):
    if not test:
        raise Rule(message)

def tier(n):
    n=n%15
    return 3 if n==7 else 2 if 5<=n<=10 else 1

def centre(n):
    return (n%5-2)*300,(n//5-1)*300

def zone_at(x,z):
    if x>=2900:return CITY_ZONE
    if x>=2250:return PRISON_ZONE
    if x>=1750:return MOTEL_ZONE
    if x>=1250:return CITY_ZONE
    return max(0,min(4,int((x+750)//300)))+5*max(0,min(2,int((z+450)//300)))

def zone_bounds(zone):
    if zone==CITY_ZONE:return CITY_X-500,CITY_X+500,-575,320
    if zone==MOTEL_ZONE:return MOTEL_X-42,MOTEL_X+42,-32,32
    if zone==PRISON_ZONE:return PRISON_X-26,PRISON_X+26,-25,25
    x,z=centre(zone)
    return x-44,x+44,z-44,z+44

def arrival(zone):
    if zone==CITY_ZONE:return CITY_X,0
    if zone==MOTEL_ZONE:return MOTEL_X,0
    if zone==PRISON_ZONE:return PRISON_X,0
    return centre(zone)

def origin(n):
    x,z=centre(n%15)
    dx,dz=HOME_OFFSETS[n//15]
    return x+dx,z+dz

def near(p,x,z,r):
    return math.hypot(p['X']-x,p['Z']-z)<=r

def inside(p,x,z):
    return abs(p['X']-x)<=2.65 and abs(p['Z']-z)<=2.15

def counter_name(p):
    import bay_shops
    if zone_at(p['X'],p['Z']) != CITY_ZONE:
        return ''
    return next((name for name in bay_shops.STORES
                 if bay_shops.at_counter(name,p['X']-CITY_X,p['Z'])), '')

def trade_point(p):
    import bay_shops
    if bay_shops.at_van(p["X"]-CITY_X,p["Z"]):return 0
    if near(p,CITY_X+24,0,4) or counter_name(p)=="BUYER":return 0
    for n in range(15):
        x,z=centre(n)
        if near(p,x,z+9,3):return tier(n)
    return -1

def price(item,grade):
    return BASE_PRICE[item]*(4+grade)//4

def index(r,k,count):
    v=r.get(k)
    need(type(v)==int and 0<=v<count,'invalid')
    return v

def charge(p,value):
    need(p['Cash']>=value,'funds')
    p['Cash']-=value

def allowed_terminal(db,p):
    if inside(p,MOTEL_X,-6):return True
    return any(inside(p,*origin(row[0])) for row in db.execute('SELECT Plot FROM houses WHERE ID=?',(p['ID'],)))

def install_schema(db):
    db.executescript("""
    CREATE TABLE IF NOT EXISTS knowledge(ID TEXT, branch INTEGER, rank INTEGER, PRIMARY KEY(ID,branch));
    CREATE TABLE IF NOT EXISTS bag(ID TEXT, item TEXT, qty INTEGER, PRIMARY KEY(ID,item));
    CREATE TABLE IF NOT EXISTS houses(Plot INTEGER PRIMARY KEY, ID TEXT, House INTEGER DEFAULT 1,Fence INTEGER DEFAULT 0,Paint INTEGER DEFAULT 0);
    CREATE TABLE IF NOT EXISTS upgrades(version INTEGER PRIMARY KEY);
    """)
    for field in SLOTS[2:]:
        if field not in {row[1] for row in db.execute("PRAGMA table_info(houses)")}:
            db.execute("ALTER TABLE houses ADD COLUMN "+field+" INTEGER DEFAULT 0")
    db.executescript("""
    CREATE TEMP TABLE city(ID TEXT PRIMARY KEY, Role INTEGER DEFAULT 0, Seen REAL DEFAULT 0, Spot INTEGER DEFAULT -1, Started REAL DEFAULT 0, Ready REAL DEFAULT 0);
    CREATE TABLE IF NOT EXISTS store_cooldowns(Spot INTEGER PRIMARY KEY, Ready REAL DEFAULT 0);
    """)
    db.executescript("""
    CREATE TABLE IF NOT EXISTS treasury(District INTEGER PRIMARY KEY, Balance INTEGER DEFAULT 0);
    CREATE TABLE IF NOT EXISTS titles(District INTEGER PRIMARY KEY,Owner TEXT NOT NULL);
    CREATE TABLE IF NOT EXISTS leases(Plot INTEGER PRIMARY KEY,Ends INTEGER NOT NULL);
    """)
    with db:
        if not db.execute("SELECT 1 FROM upgrades WHERE version=2").fetchone():
            db.execute("INSERT OR IGNORE INTO houses(Plot,ID) SELECT Plot,ID FROM players WHERE Plot>=0")
            db.execute("UPDATE players SET Cash=Cash+40*(SELECT COUNT(*) FROM pieces WHERE pieces.Plot=players.Plot) WHERE Plot>=0")
            db.execute("INSERT OR IGNORE INTO bag SELECT ID,'r0',Stock FROM players WHERE Stock>0")
            db.execute("UPDATE players SET Stock=0")
            db.execute("INSERT INTO upgrades VALUES(2)")
        if not db.execute("SELECT 1 FROM upgrades WHERE version=3").fetchone():
            for i,old_price in enumerate((24,36,48)):
                key='r'+str(i)
                db.execute("UPDATE players SET Cash=Cash+?*COALESCE((SELECT qty FROM bag WHERE ID=players.ID AND item=?),0)",(old_price,key))
                db.execute("DELETE FROM bag WHERE item=?",(key,))
            db.execute("UPDATE players SET Job=0")
            db.execute("INSERT INTO upgrades VALUES(3)")
        if not db.execute("SELECT 1 FROM upgrades WHERE version=4").fetchone():
            db.execute("INSERT INTO titles SELECT Plot,ID FROM houses")
            db.execute("INSERT INTO upgrades VALUES(4)")

def contents(db,uid):
    return [qty(db,uid,key) for key in LOOT]

def capacity(p):
    return 24 if p['Shop'] else 16

# width, height, max stack. Sorted wide-first so whole rows are always usable.
SIZES=((1,1,4),(1,1,2),(2,2,1),(2,1,1),(2,2,1),(1,1,10),(2,1,1),
       (1,1,5),(2,1,2),(1,1,2),(1,1,3),(1,1,3),(2,1,3))

def cells(items):
    return sum(w*h*((count+limit-1)//limit) for count,(w,h,limit) in zip(items,SIZES))

def fits(items,i,cap):
    w,h,limit=SIZES[i]
    return cells(items)+(0 if items[i]%limit else w*h)<=cap

def grid(items):
    # All rectangles are 2x2, 2x1 or 1x1 on four columns.
    occupied=set()
    entries=[]
    for i in sorted(range(len(items)),key=lambda i:-SIZES[i][0]*SIZES[i][1]):
        w,h,limit=SIZES[i]
        for offset in range(0,items[i],limit):
            at=0
            while at in occupied:at+=1
            occupied.update(at+x+4*y for x in range(w) for y in range(h))
            entries.append(dict(Item=i,At=at,W=w,H=h,Qty=min(limit,items[i]-offset),Limit=limit))
    return entries

def qty(db,uid,item):
    row=db.execute("SELECT qty FROM bag WHERE ID=? AND item=?",(uid,item)).fetchone()
    return row[0] if row else 0

def add(db,uid,item,delta):
    db.execute("INSERT INTO bag VALUES(?,?,?) ON CONFLICT(ID,item) DO UPDATE SET qty=qty+excluded.qty",(uid,item,delta))

def ranks(db,uid):
    result=[0]*5
    for branch,rank in db.execute("SELECT branch,rank FROM knowledge WHERE ID=?",(uid,)):
        result[branch]=rank
    return result

def module_key(kind,rank):
    return f'm{kind}-{rank}'

def taxpayer_district(db,p):
    rows=db.execute("SELECT Plot FROM leases JOIN houses USING(Plot) WHERE ID=? ORDER BY Ends DESC,Plot",(p['ID'],)).fetchall()
    for row in rows:
        if inside(p,*origin(row[0])):return row[0]%15
    for row in rows:
        if p['Plot']==row[0]:return row[0]%15
    return rows[0][0]%15 if rows else None

def book_tax(db,n,gross):
    if n is None:return 0
    cut=gross*TAX_PERCENT//100
    db.execute("INSERT INTO treasury VALUES(?,?) ON CONFLICT(District) DO UPDATE SET Balance=Balance+excluded.Balance",(n,cut))
    return cut

def apply(db,p,r):
    initial_cash=p['Cash']
    n=taxpayer_district(db,p)
    district_for_tax=n if n is not None and db.execute("SELECT 1 FROM titles WHERE District=?",(n,)).fetchone() else None
    op,uid=r['Op'],p['ID']
    if op in ('document','register','grant','renew','select','research','module','shop'):
        need(allowed_terminal(db,p),'terminal')
    if op=='document':
        kind=index(r,'Kind',2)
        grade=index(r,'Rank',4)
        need(grade>=1,'invalid')
        charge(p,(DISTRICT_COST if kind==0 else RENT_COST)[grade-1])
        add(db,uid,doc_key(kind,grade),1)
    elif op=='register':
        kind=index(r,'Kind',2)
        plot=index(r,'Plot',150)
        district=plot%15
        need((plot<15)==(kind==0),'plot')
        need(not db.execute("SELECT 1 FROM houses WHERE Plot=?",(plot,)).fetchone(),'taken')
        key=doc_key(kind,tier(district))
        need(qty(db,uid,key)>0,'document')
        if kind==0:
            need(not db.execute("SELECT 1 FROM titles WHERE District=?",(district,)).fetchone(),'taken')
            db.execute("INSERT INTO titles VALUES(?,?)",(district,uid))
        else:
            db.execute("INSERT INTO leases VALUES(?,?)",(plot,int(time.time())+LEASE_SECONDS))
        add(db,uid,key,-1)
        db.execute("INSERT INTO houses(Plot,ID) VALUES(?,?)",(plot,uid))
        p['Plot']=plot
    elif op=='grant':
        plot=index(r,'Plot',150)
        need(plot>=15,'plot')
        need(db.execute("SELECT 1 FROM titles WHERE District=? AND Owner=?",(plot%15,uid)).fetchone(),'owner')
        target=r.get('Choice','')
        need(target!=uid and db.execute("SELECT 1 FROM players WHERE ID=?",(target,)).fetchone(),'recipient')
        need(not db.execute("SELECT 1 FROM houses WHERE Plot=?",(plot,)).fetchone(),'taken')
        db.execute("INSERT INTO houses(Plot,ID) VALUES(?,?)",(plot,target))
        db.execute("INSERT INTO leases VALUES(?,?)",(plot,0))
        db.execute("UPDATE players SET Plot=? WHERE ID=? AND Plot<0",(plot,target))
    elif op=='renew':
        plot=index(r,'Plot',150)
        need(db.execute("SELECT 1 FROM leases JOIN houses USING(Plot) WHERE Plot=? AND ID=? AND Ends>0",(plot,uid)).fetchone(),'plot')
        key=doc_key(1,tier(plot))
        need(qty(db,uid,key)>0,'document')
        add(db,uid,key,-1)
        db.execute("UPDATE leases SET Ends=Ends+? WHERE Plot=?",(LEASE_SECONDS,plot))
    elif op=='collect':
        district=index(r,'Plot',15)
        x,z=centre(district)
        need(near(p,x+3,z+4,3),'collector')
        need(db.execute("SELECT 1 FROM titles WHERE District=? AND Owner=?",(district,uid)).fetchone(),'owner')
        row=db.execute("SELECT Balance FROM treasury WHERE District=?",(district,)).fetchone()
        need(row and row[0]>0,'empty')
        p['Cash']+=row[0]
        db.execute("UPDATE treasury SET Balance=0 WHERE District=?",(district,))
    elif op=='exchange':
        need(trade_point(p)>=0,'buyer')
        gross=qty(db,uid,'marked_credits')
        need(gross>0,'empty')
        cut=book_tax(db,district_for_tax,gross)
        add(db,uid,'marked_credits',-gross)
        p['Cash']+=gross-cut
    elif op=='select':
        n=index(r,'Plot',150)
        need(db.execute("SELECT 1 FROM houses WHERE Plot=? AND ID=?",(n,uid)).fetchone(),'plot')
        p['Plot']=n
    elif op=='research':
        b=index(r,'Kind',5)
        rank=ranks(db,uid)[b]+1
        need(rank==r.get('Rank') and rank<=(tier(p['Plot']) if p['Plot']>=0 else 1),'tier')
        charge(p,RESEARCH_COST[rank-1])
        db.execute("INSERT OR REPLACE INTO knowledge VALUES(?,?,?)",(uid,b,rank))
    elif op=='module':
        k=index(r,'Kind',len(SLOTS))
        rank=index(r,'Rank',4)
        need(p['Plot']>=0 and 1<=rank<=min(tier(p['Plot']),ranks(db,uid)[2]),'tier')
        h=db.execute("SELECT * FROM houses WHERE Plot=?",(p['Plot'],)).fetchone()
        need(rank>h[SLOTS[k]]-(1 if k==0 else 0),'installed')
        key=module_key(k,rank)
        need(qty(db,uid,key)==0,'bag')
        charge(p,MODULE_COST[rank-1])
        add(db,uid,key,1)
    elif op in ('install','paint'):
        need(p['Plot']>=0,'plot')
        x,z=origin(p['Plot'])
        need(near(p,x+4,z-3,1.9),'table')
        if op=='paint':
            db.execute("UPDATE houses SET Paint=? WHERE Plot=?",(index(r,'Kind',6),p['Plot']))
            return
        k=index(r,'Kind',len(SLOTS))
        rank=index(r,'Rank',4)
        need(1<=rank<=tier(p['Plot']),'tier')
        key=module_key(k,rank)
        need(qty(db,uid,key)>0,'bag')
        field=SLOTS[k]
        level=rank+int(k==0)
        need(db.execute("SELECT "+field+" FROM houses WHERE Plot=?",(p['Plot'],)).fetchone()[0]<level,'installed')
        add(db,uid,key,-1)
        db.execute("UPDATE houses SET "+field+"=? WHERE Plot=?",(level,p['Plot']))
    elif op=='shop':
        need(p['Plot']>=0 and not p['Shop'],'plot')
        charge(p,200)
        p['Shop']=1
    elif op in ('sell','sell_all'):
        grade=trade_point(p)
        need(grade>=0,'buyer')
        items=contents(db,uid)
        if op=='sell':
            i=index(r,'Kind',len(LOOT))
            need(items[i]>0,'bag')
            add(db,uid,LOOT[i],-1)
            p['Cash']+=price(i,grade)
        else:
            need(any(items),'bag')
            for i,count in enumerate(items):
                if count:
                    add(db,uid,LOOT[i],-count)
                    p['Cash']+=count*price(i,grade)
    else:raise Rule('invalid')
    if op in ('document','module','research','shop'):
        book_tax(db,district_for_tax,initial_cash-p['Cash'])

def snapshot(db,p):
    uid=p['ID']
    homes=[dict(h) for h in db.execute("SELECT houses.*,COALESCE(Ends,0) AS Ends FROM houses LEFT JOIN leases USING(Plot) ORDER BY Plot")]
    grade=trade_point(p)
    balances=[0]*15
    for district,balance in db.execute("SELECT District,Balance FROM treasury JOIN titles USING(District) WHERE Owner=?",(uid,)):
        balances[district]=balance
    tax_n=taxpayer_district(db,p)
    taxable=tax_n is not None and db.execute("SELECT 1 FROM titles WHERE District=?",(tax_n,)).fetchone()
    marked=qty(db,uid,'marked_credits')
    return dict(Balances=balances,Marked=marked,Net=marked-(marked*TAX_PERCENT//100 if taxable else 0),Homes=homes,Documents=[qty(db,uid,doc_key(k,t)) for k in range(2) for t in (1,2,3)],Grade=grade,Prices=[price(i,grade) if grade>=0 else 0 for i in range(len(LOOT))],
                Terminal=allowed_terminal(db,p),Ranks=ranks(db,uid),Loot=contents(db,uid),Capacity=capacity(p),
                Modules=[qty(db,uid,module_key(k,v)) for k in range(len(SLOTS)) for v in range(1,4)])

def in_city(p):
    return zone_at(p['X'],p['Z'])==CITY_ZONE

def city_tick(db,p,now):
    uid=p['ID']
    db.execute("DELETE FROM city WHERE Seen<?",(now-15,))
    db.execute("INSERT OR IGNORE INTO city(ID,Seen) VALUES(?,?)",(uid,now))
    if not in_city(p):
        db.execute("UPDATE city SET Role=0,Spot=-1 WHERE ID=?",(uid,))
    row=db.execute("SELECT Spot FROM city WHERE ID=?",(uid,)).fetchone()
    if row[0]>=0:
        db.execute("UPDATE city SET Spot=-1 WHERE ID=?",(uid,))
    db.execute("UPDATE city SET Seen=? WHERE ID=?",(now,uid))

def city_action(db,p,r,now):
    uid=p['ID']
    op=r['Op']
    if op=='leave':
        db.execute("DELETE FROM city WHERE ID=?",(uid,))
        return
    need(in_city(p),'city')
    row=db.execute("SELECT * FROM city WHERE ID=?",(uid,)).fetchone()
    role=row['Role']
    if op in ('robber','police'):
        need(role==0 and now>=row['Ready'],'role')
        if op=='police':
            need(near(p,CITY_X+10,-8,3) or counter_name(p)=='POLICE','station')
            need(db.execute("SELECT COUNT(*) FROM city WHERE Role=2").fetchone()[0]<POLICE_LIMIT,'full')
        db.execute("UPDATE city SET Role=? WHERE ID=?",(1 if op=='robber' else 2,uid))
    elif op=='catch':
        need(role==2,'role')
        target=db.execute("SELECT p.X,p.Z,c.Role,c.ID FROM players p JOIN city c USING(ID) WHERE c.ID=?",(r.get('Choice'),)).fetchone()
        need(target and target['Role']==1 and in_city(target) and near(p,target['X'],target['Z'],3),'distance')
        other=ranks(db,target['ID'])
        db.execute("UPDATE city SET Role=0, Spot=-1,Ready=? WHERE ID=?",(now+15-other[3]*2,target['ID']))
        # City tokens are the only penalty; private property remains with the player.
        db.execute("UPDATE players SET Cash=max(0,Cash-?) WHERE ID=?",(30-other[1]*5,target['ID']))
        p['Cash']+=35

def city_state(db,p,now):
    row=db.execute("SELECT * FROM city WHERE ID=?",(p['ID'],)).fetchone()
    return dict(InCity=in_city(p),Role=row['Role'] if row else 0,Spot=row['Spot'] if row else -1,
        Remaining=max(0,math.ceil(6-ranks(db,p['ID'])[4]-(now-row['Started']))) if row and row['Spot']>=0 else 0,
        Officers=db.execute("SELECT COUNT(*) FROM city WHERE Role=2").fetchone()[0],Seats=POLICE_LIMIT)
