"""Generate thirty 6x8 metre prototypes. Unity scales the footprint to each parcel."""
from pathlib import Path
import math,random,struct
exec(Path(__file__).with_name('architecture.py').read_text().split('for far in (False,True):')[0])
# Front elevations, floor counts and roof treatments vary independently.
types=[
 ('Citrus',2,3,'gable'),('Arc',3,7,'round'),('Breakwater',5,0,'steps'),('Ivy',3,6,'garden'),('Lantern',4,3,'spire'),
 ('Lido',2,0,'awning'),('Portico',3,7,'cornice'),('Pacific',6,8,'round'),('Orchard',2,6,'gable'),('Studio',1,3,'loft'),
 ('Foundry',3,3,'loft'),('Embassy',5,7,'cornice'),('Breeze',4,0,'garden'),('Crown',6,8,'spire'),('Atrium',3,2,'steps'),
 ('Tide',2,8,'round'),('Canyon',4,3,'steps'),('Pine',4,6,'gable'),('Ocean',5,2,'awning'),('Beacon',3,0,'spire'),
 ('Courtyard',2,7,'garden'),('Piazza',2,3,'cornice'),('Glass',4,2,'round'),('Wharf',2,4,'loft'),('Grove',3,6,'awning'),
 ('Jetty',1,8,'gable'),('Terracotta',3,3,'garden'),('Alto',5,0,'spire'),('Quay',4,7,'loft'),('Works',4,7,'crane')]
types += [('Canal',3,4,'steps'),('Maris',4,7,'round'),('Palm Court',2,0,'garden'),
          ('Gables',3,7,'gable'),('Atelier',2,6,'loft'),('Sol',5,3,'awning')]
def building(id):
 name,n,color,style=types[id]
 radius=1.44 if style=='round' else (.18+.05*(id%4))
 for i in range(n):
  y=i*3.1
  w=6-(i*.48 if style=='steps' else 0)
  d=8-(i*.56 if style=='steps' else 0)
  if style=='crane' and i:
   bar(7,0,y,0,2.4,3.1,3.8)
   for side in (-1,1):
    for j in (-1,0,1):bar(0,side*2.7,y,j*3.65,.4,3.2,.4)
   bar(0,0,y+2.86,0,6,.24,8)
   continue
  wall=9 if color in (8,2) else color
  if not far or style=='round':band(wall,0,y,0,w,3.1,d,radius,steps=10 if style=='round' else 5)
  else:bar(wall,0,y,0,w,3.1,d)
  if i==0:
   band(7,0,0,0,w+.07,.39,d+.07,radius)
   # Rear service vents and downpipe rather than a second entrance.
   if not far:
    # Keep the rear vent. The former drain pierced a pane and the sill.
    bar(1,0,.12,4.08,1.04,.36,.076)
    for k in range(5):bar(7,0,.146+k*.064,4.13,.97,.019,.042)
    for j in [-1,1]:
     bar(4,j*.12,.97,-4.389,.035,.43,.045)
   else:bar(1,0,0,-4.08,1.55,2.67,.17)
  band(0 if color!=0 else 7,0,y+2.9,0,w+.12,.2,d+.18,radius)
  for s in (-1,1):
   face=d*s/2
   bays=2+id%3
   if style=='round':bays=2
   gap=(w-2*radius if style=="round" else w-(1.14 if not i else .46))/bays
   for k in range(bays):
    u=gap*(k-(bays-1)/2)
    if not i and s==-1 and abs(u)<.78+gap*.395:continue
    bar(8 if (id+i)%2 else 2,u,y+.59,face,.79*gap,1.98,.09)
    if far:continue
    for j in (-1,1):
     bar(1,u+gap*.395*j,y+.5,face+.08*s,.07,2.15,.095)
    bar(1,u,y+1.97,face+.056*s,.76*gap,.047,.048)
    band(0,u,y+.50,face,.86*gap,.10,.41,.048,steps=3)
    bar(1,u,y+2.55,face+s*.08,.8*gap,.06,.105)
    if gap>1.68:bar(1,u,y+.59,face+s*.074,.042,1.38,.068)
    if style in ('cornice','spire'):bar(7,u,y+2.62,face,.97*gap,.15,.46)
   if not far:
    for j in (-1,0,1):
     bar(8,s*w/2,y+.68,j*d*.26,.08,1.8,1.06)
     band(0,s*w/2,y+.54,j*d*.26,.29,.12,1.21,.055,steps=3)
     for edge in (-1,1):bar(1,s*(w/2+.065),y+.66,j*d*.26+edge*.54,.094,1.86,.066)
     bar(1,s*(w/2+.065),y+2.48,j*d*.26,.11,.065,1.15)
    if i and style in ('garden','steps','round','awning'):
     bw=w-(2.95 if style=='round' else .58)
     band(0,0,y+.04,face+s*.35,bw,.18,.96,.095)
     bar(1,0,y+1.17,face+s*.74,bw-.18,.065,.065)
     for j in range(-5,6):bar(1,j*(bw-.22)/10,y+.21,face+s*.74,.041,.98,.041)
     for end in (-1,1):
      bar(1,end*(bw-.22)/2,y+1.17,face+s*.37,.065,.065,.77)
      for k in range(3):bar(1,end*(bw-.22)/2,y+.21,face+s*(.08+k*.22),.04,.98,.04)
      bar(7,end*(bw-.48)/2,y-.12,face+s*.18,.12,.17,.43)
     if style=='garden':
      for j in (-1,1):band(6,j*1.53,y+.22,face+s*.47,1.38,.55,.44,.2)
    if i==0 and s==-1:
     bar(1,0,0,face+s*.16,1.55,2.67,.2)
     bar(5,0,.1,face+s*.28,1.38,2.39,.06)
     bar(7,0,.022,face+s*.34,1.74,.073,.45)
     bar(1,0,0,face+s*.33,.068,2.56,.07)
     if style=='awning':
      for j in range(-6,7):bar(3 if j%2 else 0,j*.43,2.61,face+.39*s,.43,.23,.96)
     elif style=="round":bar(4,0,2.72,face+.32*s,2.15,.12,.92)
 y=n*3.1
 if style in ('gable','loft'):
  peak=0 if style=='gable' else 1.65
  for s in (-1,1):
   q(3 if color!=3 else 1,(peak,y+1.86,-4.12*s),(peak,y+1.86,4.12*s),(3.1*s,y,4.12*s),(3.1*s,y,-4.12*s))
   q(color,(-3.1*s,y,s*4),(3.1*s,y,s*4),(peak,y+1.86,s*4),(-3.1*s,y,s*4))
   # Soffit and fascia share the exact ridge and eave points of the top face.
   q(1,(3.1*s,y-.11,-4.12*s),(3.1*s,y-.11,4.12*s),(peak,y+1.75,4.12*s),(peak,y+1.75,-4.12*s))
   bar(1,3.1*s,y-.115,0,.065,.13,8.26)
   for end in (-1,1):
    strip=[(peak,y+1.86,4.12*end),(3.1*s,y,4.12*end),(3.1*s,y-.11,4.12*end),(peak,y+1.75,4.12*end)]
    q(1,*(strip if s*end<0 else strip[::-1]))
  bar(1,peak,y+1.80,0,.14,.12,8.26)
  bar(7,0,y-.12,0,6.12,.12,8.1)
  bar(1,1.67,y,1.9,.61,2.1,.64)
 elif style=='spire':
  for j in range(3):bar(0 if j%2 else 8,0,y+j*.72,0,4-j,.73,5-j)
  post(4,0,y+2,0,.1,2.7)
 elif style=='crane':
  bar(7,0,y-.06,0,6,.12,8)
 elif style=='cornice':
  for j in range(3):bar(7,0,y+j*.23,0,6+.11*j,.18,8+.24*j)
 else:
  band(7,0,y,0,2.9,1.24,3.6,.6)
  band(0,0,y+1.24,0,3.19,.13,3.84,.6)
  if style=='garden':
   for j in range(-4,5):bar(4,j*.59,y+1.69,0,.22,.21,5)
   for j in (-1,1):
    for s in (-1,1):bar(4,j*2.3,y,s*2.28,.13,1.69,.13)
for far in (False,True):
 for i,rec in enumerate(types):
  quads=[]
  building(i)
  with (out/('Bay%02d'%i+('Far' if far else '')+'.bytes')).open('wb') as h:
   h.write(struct.pack('<i',len(quads)))
   for record in quads:h.write(struct.pack('<B12f',*record))
