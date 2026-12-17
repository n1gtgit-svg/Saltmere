"""Street coordinates relative to CityX. Local depth grows into each store."""
import json, math
from pathlib import Path

PLAN = json.loads(Path(__file__).with_name('bay_shops.json').read_text(encoding='utf-8'))
STORES = {s['Name']: s for s in PLAN['Stores']}
RADIUS = .32
OPENING = PLAN['Door'] / 2 - RADIUS


def local(store, x, z):
    return abs(x - store['X']), (z - store['Z']) * store['Facing']


def blocked(store, x, z):
    u, v = local(store, x, z)
    half = store['Width'] / 2
    if u >= half + RADIUS or v <= -RADIUS or v >= store['Depth'] + RADIUS:
        return False
    if v < PLAN['Wall'] + RADIUS:
        return u > OPENING
    if store.get('Key'):
        # The stockroom is server-locked. No client flag grants access.
        if v >= store['Desk']+1.85-RADIUS:return True
        if v > store['Desk']-RADIUS and u<1.6+RADIUS:return True
        lateral=(x-store['X'])*store['Facing']
        for f in store['Fixtures']:
            if abs(lateral-f['X'])<f['W']/2+RADIUS and abs(v-f['Z'])<f['D']/2+RADIUS:return True
    elif v > store['Desk'] - RADIUS:
        return True
    if u > half - PLAN['Wall'] - RADIUS:
        return True
    return .70 - RADIUS < v < store['Desk'] - .2 + RADIUS and u > half - PLAN['Rack'] - RADIUS


def clear(x, z):
    return not any(blocked(store, x, z) for store in STORES.values())


def at_counter(name, x, z):
    store = STORES[name]
    u, v = local(store, x, z)
    return (u <= 1.65 and max(.5, store['Desk'] - 1.85) <= v <= store['Desk'] - RADIUS
            and not blocked(store, x, z))

def span(x,z):
    dx,dz=abs(x)-158,z+114
    return (dx*47-dz*102)/25226,abs(dx*102+dz*47)/12613**.5

def crossing(x,z):
    return next((z-e['Z'] for e in PLAN['Exits'] if abs(x-e['X'])<=3.8 and 0<=z-e['Z']<=64),-1)

def extracted(x,z):
    return crossing(x,z)>=58

def edge(c,x,z):
    dx,dz=x-c['X'],z-c['Z']
    radii=c['R']
    angle=math.atan2(dz,dx)*len(radii)/math.tau
    i=math.floor(angle)
    return math.hypot(dx,dz)-(radii[i]+(radii[(i+1)%len(radii)]-radii[i])*(angle-i))

def shore(x,z):
    for c in PLAN['Shores']:
        gap=edge(c,x,z)
        if gap<=c['Run']:return c,max(0,gap/c['Run'])
    return None,1

def on_pier(x,z):
    return z>=140 and any(abs(x-p["X"])<(2.8 if z<p["Z"]+16.2 else p["Half"]) and p["Z"]<=z<=p["Z"]+p["Length"] for p in PLAN["Piers"])

def high_route(x,z):
    a=abs(x)
    if a>184:return False,False,0
    q=smooth(1-a/148)
    inner=5.3+32*q
    outer=inner+7*smooth((184-a)/36)
    offset=bypass(x)-z
    wall=abs(offset-outer)<.46 or (a<148 and abs(offset-inner)<.46)
    return inner<=offset<=outer,wall,3.123+5*smooth((x+240)/480)+6*q

def rail(x,z):
    if z<-408 and abs(x)<=184:
        if high_route(x,z)[1]:return True
        if abs(x)>=148 and z<bypass(x):return False
    # The deck can overlap solid shoreline. Check the actual rail before terrain.
    if -322<z<-110 and 151<abs(x)<259:
        u,d=span(x,z)
        if -.0014<=u<=1.0014 and abs(d-(PLAN['EastHalf' if x>0 else 'WestHalf']-.14))<.46:return True
    if -449<z<-407 and abs(x)<=324.31 and abs(abs(z-bypass(x))-5.22)<.48:return True
    return False

def land(x,z):
    if z<-408 and abs(x)<=184:
        if high_route(x,z)[0] or (abs(x)>=148 and 0<bypass(x)-z<=5.31):return True
    if crossing(x,z)>=0:return True
    # Solid railings keep the coast from becoming a shortcut to extraction.
    if any(3.8<abs(x-e['X'])<4.7 and 0<z-e['Z']<=65 for e in PLAN['Exits']):return False
    if abs(x)<=328 and abs(z-bypass(x))<=4.75:return True
    t,lane=span(x,z)
    if 0<=t<=1 and lane<=PLAN['EastHalf' if x>0 else 'WestHalf']-.5:return True
    if on_pier(x,z):return True
    c,u=shore(x,z)
    return c is not None and u<=.94

def inside_room(store,x,z):
    u,v=local(store,x,z)
    return u<store['Width']/2 and 0<v<store['Depth'] and not blocked(store,x,z)

def slots(store):
    # Local -X cabinet and +X open shelf. Positions follow the same rotated frame as Unity.
    a=store['Width']/2-.41
    length=store['Desk']-.9
    for side,fraction in ((-1,.27),(-1,.73),(1,.5)):
        yield (store['X']+store['Facing']*side*a,store['Z']+store['Facing']*(.7+length*fraction))

DOCKS=((-328,-328),(-8,0),(8,0),(328,-328))
PILOTIS=[(b['X'],b['Z']) for b in PLAN['Blocks'] if b['Open']]
SOLID=[(b['X'],b['Z']) for b in PLAN['Blocks'] if not b['Open']]

def bypass(x):
    return -442+28*(x/328)**2

# Only probe footprints overlapping the current 16 m cell.
_cells={}
garden_solids=[]
for garden in PLAN['PocketGardens']:
    for dx,dz,w,d in ([(-1.6,1.3,.52,.52),(1.6,-1.3,.52,.52)] if garden['Type']==0 else
                      [(0,1.6,2,.7),(-1.7,-1.4,.52,.52)] if garden['Type']==1 else
                      [(-1.25,0,1.15,3.8),(1.25,0,1.15,3.8)]):
        garden_solids.append(dict(X=garden['X']+dx,Z=garden['Z']+dz,W=w,D=d))
for lot in PLAN['Yards']+PLAN['Structures']+PLAN['Lots']+[o for o in PLAN['Places'] if o['Type']!=3]+garden_solids+PLAN['Fences']+[dict(c,W=2.3,D=1.6) for c in PLAN['Courts']]:
    for i in range(math.floor((lot['X']-lot['W']/2-RADIUS)/16),math.floor((lot['X']+lot['W']/2+RADIUS)/16)+1):
        for j in range(math.floor((lot['Z']-lot['D']/2-RADIUS)/16),math.floor((lot['Z']+lot['D']/2+RADIUS)/16)+1):
            _cells.setdefault((i,j),[]).append(lot)

def promenade_blocked(x,z):
    if not 67.5<abs(z)<69.5 or abs(x)>72:return False
    i=round(x/32)
    if z>0 and i==1:return False
    u=abs(x-32*i)
    return (u<7.32 and abs(abs(z)-68.02)<.48) or (abs(abs(z)-69)<.46 and min(u,abs(u-3))<.46)

def landscape(x,z):
    if z>=140:
        for pier in PLAN['Piers']:
            u,v=x-pier['X'],z-pier['Z']
            if not 0<=v<=36:continue
            if v<14.56 and abs(abs(u)-2.68)<.45:return True
            if 16.2<v<36 and abs(abs(u)-pier['Half']+.12)<.39:return True
            if pier['X']<0 and any(abs(u-(-1)**i*3.6)<1.6 and abs(v-19-i*4)<1.95 for i in range(4)):return True
            if pier['X']==0 and u*u+(v-27)**2<3.6**2:return True
            if pier['X']>0 and abs(abs(u)-2.4)<.62 and abs(v-32)<.62:return True
    for r in PLAN['Parks']:
        u,v=abs(x-r['X']),abs(z-r['Z'])
        if u>10.5 or v>8.5:continue
        if abs(u-10)<.43 and 1.28<v<8.4 or abs(v-8)<.43 and 1.28<u<10.4:return True
        if (u-7.5)**2+(v-5.3)**2<.68**2 or abs(u-3.8)<1.35 and abs(v-6.38)<.68:return True
        if (u/(3.39 if r['Type']==1 else 2.42))**2+(v/(2.61 if r['Type']==1 else 2.42))**2<1:return True
    for r in PLAN['Jumps']:
        u=(x-r['X'])*r['Front']
        if abs(z-r['Z'])<3.92 and (abs(u)<.45 or (r['Type'] and 2.18<u<11.82)):return True
    return False

def infrastructure(x,z):
    if z< -180:
        for a in PLAN['Circles']:
            if (x-a['X'])**2+(z-a['Z'])**2<1.78**2:return False
    if landscape(x,z):return False
    if rail(x,z) or promenade_blocked(x,z):return False
    for cx,cz in ((-144.33,28),(145.67,-44)):
        if abs(x-cx)<.50 and abs(z-cz)<5.2 and abs(z-cz-round((z-cz)/2.35)*2.35)<.50:return False
    for van in PLAN["Vans"]:
        dx,dz=abs(x-van["X"]),z-van["Z"]
        if van["Type"]==2 and abs(x-van["X"]-3.45)<.38 and abs(dz+.68)<1.59:return False
        if van["Type"]==0:
            if abs(x-van["X"]+2.5)<1.32 and abs(dz+3.35)<.65:return False
            if (x-van["X"]+3.86)**2+(dz+1.6)**2<.35 or (x-van["X"]-3.8)**2+(dz-1.15)**2<.35:return False
        if dx<3.12 and abs(dz)<1.42:return False
        if dx<1.46 and 1.1<dz<2.48:return False
    for b in _cells.get((math.floor(x/16),math.floor(z/16)),()):
        if abs(x-b['X'])<b['W']/2+.32 and abs(z-b['Z'])<b['D']/2+.32:return False
    for cx,cz in SOLID:
        if abs(x-cx)<8.32 and abs(z-cz)<7.32:return False
    for cx,cz in PILOTIS:
        if abs(abs(x-cx)-5.7)<.73 and min(abs(z-cz),abs(abs(z-cz)-5))<.73:return False
    x-=164;z+=328
    # Side walls of the down ramp, garage perimeter and its pillars.
    if 133.65<=x<=175.4 and 28.6<=z<=43.4:
        if 152.6<x<=175.4 and not (32.45<z<39.55 and x<154):
            if x<153.45 or x>174.55 or z<29.45 or z>42.55:return False
        if 133.65<=x<=153.5 and 3.55<=abs(z-36)<=4.45:return False
        if abs(x-164)<.65 and abs(abs(z-36)-4.5)<.65:return False
    return True

def smooth(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)

def grade(t):
    # Constant central grade, easing in and out at each abutment.
    u=max(0,min(1,(t-.15)/.65))
    if u<.15:return u*u/.255
    if u>.85:return 1-(1-u)**2/.255
    return (u-.075)/.85

def road_height(x,z):
    if z<-408 and abs(x)<=184 and high_route(x,z)[0]:return high_route(x,z)[2]
    for r in PLAN.get('Landmarks',()):
        if r['Type']>=15 and 2.12<abs(x-r['X'])<5.87 and abs(z-r['Z'])<=12.5:
            return r['Y']+.065+3.45*smooth((12.5-abs(z-r['Z']))/9.5)
    if crossing(x,z)>=0:return .078+(0 if abs(x)<100 else 8 if x>0 else 3)
    if on_pier(x,z):return .115
    if abs(x)<=328 and abs(z-bypass(x))<=5.4:return 3.097+5*smooth((x+240)/480)
    t,lane=span(x,z)
    if 0<=t<=1 and lane<=(5 if x>0 else 3):return .097+(8 if x>0 else 3)*grade(t)
    if 292<=x<=339 and -323<=z<=-285:
        x0=x-164
        if 134<=x0<=153 and 32<=z+328<=40:return 8-3.2*(x0-134)/19
        if 153<x0<=175 and 29<=z+328<=43:return 4.8
    c,u=shore(x,z)
    if c is None:return 0
    return c['Height']-(c['Height']+.62)*smooth(u)


def swimming(x,z):
    """Off the sand, excluding bridge decks, their railings and all exit spans."""
    if rail(x,z) or (z<-408 and high_route(x,z)[0]):return False
    if abs(x)>500 or not -575<=z<=320 or on_pier(x,z):return False
    if abs(x)<=334 and abs(z-bypass(x))<5.55:return False
    t,lane=span(x,z)
    if -.015<=t<=1.015 and lane<PLAN['EastHalf' if x>0 else 'WestHalf']+.45:return False
    if any(abs(x-e['X'])<5 and 0<=z-e['Z']<=82 for e in PLAN['Exits']):return False
    c,u=shore(x,z)
    return c is None or u>.94

def at_van(x,z):
    # The hatch is on the +Z side. The table occupies z=1.36..2.16.
    return any(abs(x-v["X"])<=1.35 and 2.48<=z-v["Z"]<=3.9 for v in PLAN["Vans"])
