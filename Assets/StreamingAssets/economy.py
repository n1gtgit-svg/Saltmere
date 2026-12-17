"""Server-authoritative virtual equipment store and private storage."""
from rules import (counter_name, CITY_X, MOTEL_X, CITY_ZONE, MOTEL_ZONE, LOOT, Rule, need, near, zone_at,
                   grid, fits, cells, index, contents, capacity, add, qty, charge, taxpayer_district,
                   book_tax, origin, inside)

SHOP_POINTS=((MOTEL_X+8,4),(CITY_X-15,4))
# Existing virtual inventory types; purchase prices exceed all resale prices.
CATALOG=((3,260),(4,205),(6,130),(7,95),(12,85))
STASH_CAPACITY=40
# Equipment is independent of bag capacity. Values are existing LOOT indices.
# Slots: 0 = virtual gear, 1 = armour, 2 = carried accessory.
EQUIPMENT_ITEMS=(3,4,6,7,12)
OPS={'pickup','buy_gear','stash_put','stash_take','equip','unequip'}


def install_economy(db):
    with db:
        db.execute('DROP TABLE IF EXISTS world_pickups')
        db.execute('CREATE TABLE IF NOT EXISTS private_stash (ID TEXT NOT NULL, Item INTEGER NOT NULL, Qty INTEGER NOT NULL CHECK(Qty>=0), PRIMARY KEY(ID,Item))')
        legacy=db.execute("SELECT sql FROM sqlite_master WHERE type='table' AND name='equipped'").fetchone()
        migrate=legacy and 'BETWEEN 0 AND 2' in legacy[0]
        if migrate:db.execute('ALTER TABLE equipped RENAME TO old_slots')
        db.execute('CREATE TABLE IF NOT EXISTS equipped (ID TEXT NOT NULL, Slot INTEGER NOT NULL CHECK(Slot BETWEEN 0 AND 4), Item INTEGER NOT NULL, PRIMARY KEY(ID,Slot))')
        if migrate:
            db.execute('INSERT INTO equipped SELECT ID,Slot,Item FROM old_slots')
            db.execute('DROP TABLE old_slots')


def motel_shop_terminal(p):
    """The motel terminal also serves as a starter equipment shop.

    This is deliberately limited to the public motel lobby: private-home
    research terminals do not become remote shops.
    """
    return zone_at(p['X'], p['Z']) == MOTEL_ZONE and inside(p, MOTEL_X, -6)


def gear_near(p):
    return motel_shop_terminal(p) or counter_name(p) in ("GEAR","ARMS","BAY MALL") or any(near(p,x,z,3) for x,z in SHOP_POINTS)


def stash_near(db,p):
    # Private storage is per character, accessible from any of their current homes.
    return any(inside(p,*origin(row[0])) for row in db.execute('SELECT Plot FROM houses WHERE ID=?',(p['ID'],)))


def stash_contents(db,uid):
    result=[0]*len(LOOT)
    for item,count in db.execute('SELECT Item,Qty FROM private_stash WHERE ID=?',(uid,)):
        if 0<=item<len(result):result[item]=count
    return result


def change_stash(db,uid,item,delta):
    # Avoid negative proposed INSERT rows even when an existing row would be updated.
    if delta<0:
        db.execute('UPDATE private_stash SET Qty=Qty+? WHERE ID=? AND Item=?',(delta,uid,item))
    else:
        db.execute('INSERT INTO private_stash VALUES(?,?,?) ON CONFLICT(ID,Item) DO UPDATE SET Qty=Qty+excluded.Qty',(uid,item,delta))


def equipped(db,uid):
    slots=[-1]*len(EQUIPMENT_ITEMS)
    for slot,item in db.execute('SELECT Slot,Item FROM equipped WHERE ID=?',(uid,)):
        if 0<=slot<len(slots) and item==EQUIPMENT_ITEMS[slot]:
            slots[slot]=item
    return slots


def equipped_for(db,ids):
    # Used only for characters in the same zone as the caller.
    return {uid:equipped(db,uid) for uid in ids}


def economy_action(db,p,r):
    op,uid=r['Op'],p['ID']
    if op=='pickup':
        raise Rule('invalid')  # Legacy street pickup command.
    elif op=='buy_gear':
        need(gear_near(p),'gear_shop')
        item,cost=CATALOG[index(r,'Kind',len(CATALOG))]
        need(fits(contents(db,uid),item,capacity(p)),'full_bag')
        charge(p,cost)
        add(db,uid,LOOT[item],1)
        district=taxpayer_district(db,p)
        if district is not None and db.execute('SELECT 1 FROM titles WHERE District=?',(district,)).fetchone():book_tax(db,district,cost)
    elif op in ('equip','unequip'):
        slot=index(r,'Kind',len(EQUIPMENT_ITEMS))
        item=EQUIPMENT_ITEMS[slot]
        current=equipped(db,uid)[slot]
        if op=='equip':
            need(current==-1,'equipped')
            need(qty(db,uid,LOOT[item])>0,'bag')
            add(db,uid,LOOT[item],-1)
            db.execute('INSERT INTO equipped(ID,Slot,Item) VALUES(?,?,?)',(uid,slot,item))
        else:
            need(current==item,'not_equipped')
            need(fits(contents(db,uid),item,capacity(p)),'full_bag')
            db.execute('DELETE FROM equipped WHERE ID=? AND Slot=?',(uid,slot))
            add(db,uid,LOOT[item],1)
    elif op in ('stash_put','stash_take'):
        need(stash_near(db,p),'stash_home')
        item=index(r,'Kind',len(LOOT));stored=stash_contents(db,uid)
        if op=='stash_put':
            need(qty(db,uid,LOOT[item])>0,'bag')
            need(sum(stored)<STASH_CAPACITY,'stash_full')
            add(db,uid,LOOT[item],-1);change_stash(db,uid,item,1)
        else:
            need(stored[item]>0,'empty')
            need(fits(contents(db,uid),item,capacity(p)),'full_bag')
            change_stash(db,uid,item,-1);add(db,uid,LOOT[item],1)
    else:raise Rule('invalid')


def economy_state(db,p):
    gear=next(((x,z) for x,z in SHOP_POINTS if zone_at(x,z)==zone_at(p['X'],p['Z'])),None)
    items=contents(db,p['ID'])
    return dict(Grid=grid(items),Used=cells(items),CanFit=[fits(items,i,capacity(p)) for i in range(len(items))],Pickups=[],GearShop=gear_near(p),MotelShopTerminal=motel_shop_terminal(p),HasGearPoint=gear is not None,GearX=gear[0] if gear else 0,GearZ=gear[1] if gear else 0,GearCatalog=[dict(Item=i,Cost=c) for i,c in CATALOG],
                StashAccess=stash_near(db,p),Stash=stash_contents(db,p['ID']),StashCapacity=STASH_CAPACITY,Equipped=equipped(db,p['ID']))
