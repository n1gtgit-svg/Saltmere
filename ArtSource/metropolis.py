"""Plan public buildings on dry plots with an unobstructed route to an existing street."""
import json,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parents[1]
src=root/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(src.read_text())
def pt(x,z):return round((x+530)*2),round((z+610)*2)
im=Image.new('L',(2120,1840),1)
draw=ImageDraw.Draw(im)
def rect(x,z,w,d):
 draw.rectangle([pt(x-w/2,z-d/2),pt(x+w/2,z+d/2)],1)
for c in p['Shores']:
 draw.polygon([pt(c['X']+(r-4)*math.cos(i*math.tau/480),c['Z']+(r-4)*math.sin(i*math.tau/480)) for i,r in enumerate(c['R'])],0)
for k in ('Lots','Places','Lanes','Forecourts','Fences','GardenPaths','Walks','Greenways','Courts','Beds','PocketGardens'):
 for b in p[k]:rect(b['X'],b['Z'],b['W'],b['D'])
for k,w,d in [('Blocks',18,16),('Jumps',44,11),('Vans',12,10),('Parks',24,20)]:
 for b in p[k]:rect(b['X'],b['Z'],w,d)
for b in p['Stores']:rect(b['X'],b['Z']+b['Facing']*(b['Depth']/2-3),b['Width']+2,b['Depth']+8)
for e in p['Exits']:rect(e['X'],e['Z']+40,16,85)
for e in p['Piers']:rect(e['X'],e['Z']+18,18,40)
rect(0,0,171,153)
for s in (-1,1):
 rect(328*s,-340,103,71)
 draw.line([pt(158*s,-114),pt(252*s,-318)],1,34)
rect(318,-295,62,27);rect(-328,-294,42,19)
draw.line([pt(x,-442+28*(x/328)**2) for x in range(-328,329)],1,34)
def vacant(x,z,w,d,margin=0):
 a,b=pt(x-w/2-margin,z-d/2-margin);u,v=pt(x+w/2+margin,z+d/2+margin)
 return not im.crop((a,b,u+1,v+1)).getbbox()
def sites(w,d,y):
 for l in p['Lanes']+p['Walks']+p['Greenways'][:19]:
  if l['Y']!=y:continue
  sideways=l['D']>l['W']
  for s in [-1,1]:
   for i in range(-int(max(l['W'],l['D'])/2)+2,int(max(l['W'],l['D'])/2)-1,3):
    u=l['X']+(s*l['W']/2 if sideways else i)
    v=l['Z']+(i if sideways else s*l['D']/2)
    dx,dz=(s,0) if sideways else (0,s)
    for run in (4,8,14,22,32,44):
     x,z=u+dx*(run+d/2),v+dz*(run+d/2)
     if not vacant(u+dx*(run+.75)/2,v+dz*(run+.75)/2,run-.75 if sideways else 3,3 if sideways else run-.75):break
     if vacant(x,z,d if sideways else w,w if sideways else d,1.5):
      yield x,z,(1 if s==1 else 3) if sideways else (0 if s==1 else 2),run
      break
# Width and depth in the local street frame; local -Z faces the street.
spec=[
 ('Аэродром',8,360,-494,42,26),('Стадион',3,-280,-206,38,25),
 ('Колесо обозрения',0,-110,200,23,17),('Аквапарк',0,135,140,21,15),
 ('Контейнерный терминал',3,-254,-250,21,16),('Университет',0,-65,-180,23,15),
 ('Обсерватория',3,-416,-467,17,14),('Ботанический сад',0,-135,146,16,12),
 ('Больница',8,425,-388,16,12),('Пожарная часть',8,296,-400,14,11),
 ('Кинотеатр',0,-170,35,15,12),('Скейт-парк',3,-380,-220,15,12),
 ('Баскетбол',0,160,40,15,11),('Маяк',0,-82,222,10,10),
 ('Пассаж',0,155,122,16,12),('Гараж с выходом на крышу',3,-270,-307,12,25),
 ('Верхняя галерея',0,-43,-200,12,25)]
def layout():
 p['Landmarks']=[];p['Links']=[];p['Structures']=[]
 for i,(name,y,tx,tz,w,d) in enumerate(spec):
  opts=list(sites(w,d,y))
  if not opts:print('NO',i);continue
  x,z,f,run=min(opts,key=lambda r:math.hypot(tx-r[0],tz-r[1])+r[3]*.35)
  def local(u,v,a,b):
   dx,dz=[(0,1),(1,0),(0,-1),(-1,0)][f]
   return dict(X=x+dz*u+dx*v,Z=z-dx*u+dz*v,W=b if dx else a,D=a if dx else b,Y=y,Front=f,Type=i)
  def reserve(r):rect(r['X'],r['Z'],r['W'],r['D'])
  site=local(0,0,w,d);site.update(Name=name,Length=d,Half=w/2)
  p['Landmarks'].append(site);reserve(site)
  path=local(0,-(d+run)/2,7 if i in (0,1,15,16) else 2.8,run)
  p['Links'].append(path);reserve(path)
  print(i,x,z,f,run)
  def solid(u,v,a,b,h):
   p['Structures'].append(dict(local(u,v,a,b),Length=h))
  if i>=15:
   for s in (-1,1):solid(2.12*s,0,.24,d,3.8)
  elif i==0:
   solid(-13,6,12,9,5);solid(-3,7,4,4,10)
  elif i==1:
   for s in (-1,1):solid(0,10*s,34,4,3.2)
  elif i==2:
   solid(0,1,6,9,3)
  elif i==3:solid(0,1,16,9,1.3)
  elif i==4:
   for s in (-1,1):solid(6*s,1,5,12,4.6)
  elif i in (5,8,9,10,14):solid(0,1.1,w-2,d-3.2,{5:10,8:14,9:6,10:8,14:10}[i])
  elif i==6 or i==13:solid(0,1,6.6,6.6,11 if i==6 else 19)
  elif i==7:
   for s in (-1,1):solid(4.6*s,.6,4.5,8,4)
  elif i==11:
   for s in (-1,1):solid(s*5,0,3.6,6,1.6)
  elif i==12:
   for s in (-1,1):solid(s*6.4,0,.19,.19,3.5)
 p['Groves']=[o for o in p['Groves'] if not any(abs(o['X']-a['X'])<a['W']/2+1.35 and abs(o['Z']-a['Z'])<a['D']/2+1.35 for a in p['Landmarks']+p['Links'])]
def finish():
 for r in p['Landmarks']:
  if r['Type']>=15:
   for s in (-1,1):
    p['Structures'].append(dict(r,X=r['X']+s*5.87,W=.22,D=24.9,Length=3.8))
 # Locate neighbourhoods by characteristic geography. All labels use the same local datum.
 p['Boroughs']=[dict(X=x,Z=z,Name=name,Type=i) for i,(name,x,z) in enumerate([
 ('Деловой центр',0,0),('Сады Кедра',-390,-327),('Старый порт',-127,27),('Солнечный берег',-32,153),
 ('Тихие дворы',-375,-400),('Верфи',-267,-272),('Фонарный квартал',122,22),('Марина',143,109),
 ('Высоты',383,-359),('Южный выезд',-45,-142)])]
 # Preserve at least one of every original silhouette. Give repeats individual facades.
 used=set();extra=[]
 for o in p['Lots']:
  o['District']=min(p['Boroughs'],key=lambda a:(a['X']-o['X'])**2+(a['Z']-o['Z'])**2)['Type']
  if o['Type'] in used and o['Type']!=29:extra.append(o)
  used.add(o['Type'])
 extra.sort(key=lambda r:(sum(q['Type']==r['Type'] for q in p['Lots']),r['Type']))
 selected=[];seen=set()
 for r in extra:
  key=(r['District'],r['Type'])
  if key not in seen:selected.append(r);seen.add(key)
 selected.extend(o for o in extra if o not in selected)
 for i,o in enumerate(selected[:60]):o['Skin']=40+i
 # Fit garden features only behind homes on free ground, leaving a metre to walk.
 p['Circles']=[{'X': 361.5, 'Z': -467, 'Y': 8, 'Half': 5.1, 'Type': 0}, {'X': -295, 'Z': -192, 'Y': 3, 'Half': 5.1, 'Type': 1}]
 p['Yards']=[]
 for r in p['Landmarks']+p['Links']:rect(r['X'],r['Z'],r['W'],r['D'])
 for r in p['Groves']:rect(r['X'],r['Z'],2.4,2.4)
 for r in p['Lots']:
  if r['Type']<36:continue
  f=r['Front'];dx,dz=[(0,1),(1,0),(0,-1),(-1,0)][f]
  distance=(r['W'] if dx else r['D'])/2
  for u,v in [(5.6,4.2),(3.1,2.4),(2.2,1.35)]:
   x,z=r['X']+dx*(distance+v/2+1.6),r['Z']+dz*(distance+v/2+1.6)
   w,d=(v,u) if dx else (u,v)
   if not vacant(x,z,w,d,.9):continue
   index=len(p['Yards'])
   t=(index%3 if u>5 else 3+index%2 if u>3 else 5)
   yard=dict(X=x,Z=z,W=w,D=d,Y=r['Y'],Type=t,Front=f,Half=u/2,Length=v)
   p['Yards'].append(yard);rect(x,z,w,d)
   break
 assert len(p['Landmarks'])==17 and len(selected)>=60
 src.write_text(json.dumps(p,indent=2,ensure_ascii=False)+'\n')
if __name__=='__main__' and 'Landmarks' not in p:layout();finish()
