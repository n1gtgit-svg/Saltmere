"""Generate metre-scale Y-up meshes. Each record is a strip quad and material ID."""
import math,struct,random
from pathlib import Path
from math import sin,cos,pi
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Coast'
palette=['F7F1DC','2D444C','477782','B7694D','C29664','ABCEC9','799761','EAD3AC','315968','B8C6AE']
quads=[]
def q(m,a,b,c,d):quads.append((m,*a,*b,*c,*d))
def band(m,x,y,z,w,h,d,r=.02,cap=True,steps=None):
 r=min(r,w*.49,d*.49)
 n=steps or (12 if r>.6 else 3) if not far else 2
 path=[]
 for j,(sx,sz) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
  for i in range(n+1):
   a=pi*.5*(j+i/n)
   path.append((x+sx*(w/2-r)+cos(a)*r,z+sz*(d/2-r)+sin(a)*r))
 for (a,b),(c,e) in zip(path,path[1:]+path[:1]):
  q(m,(a,y,b),(a,y+h,b),(c,y+h,e),(c,y,e))
  if cap:
   q(m,(x,y+h,z),(c,y+h,e),(a,y+h,b),(x,y+h,z))
   q(m,(x,y,z),(a,y,b),(c,y,e),(x,y,z))
def post(m,x,y,z,r,h):
 band(m,x,y,z,r*2,h,r*2,r,True,5)
def bar(m,x,y,z,w,h,d):
 p=[(x+a*w/2,z+b*d/2) for a,b in [(1,1),(-1,1),(-1,-1),(1,-1)]]
 for (a,b),(c,e) in zip(p,p[1:]+p[:1]):q(m,(a,y,b),(a,y+h,b),(c,y+h,e),(c,y,e))
 q(m,*[(a,y,b) for a,b in p]);q(m,*[(a,y+h,b) for a,b in p[::-1]])
def tower(style):
 floors=[4,6,3][style]
 accent=[3,8,4][style]
 r=[2.6,1.3,3.8][style]
 for s in (-1,1):
  for j in [-5,0,5]:
   post(0,s*5.7,0,j,.38,4)
   if not far:
    post(1,s*5.7,0,j,.43,.27)
    for k in range(4):post(7,s*5.7,3.55+k*.11,j,.44+k*.1,.11)
 band(0,0,4,0,16,.48,14,r)
 for f in range(floors):
  y=4.48+f*3.25
  inset=(f==floors-1)*1.5 if style!=2 else f*1.3
  w,d=13.7-inset,11.8-inset
  band(2 if f%2 else 8,0,y,0,w,3.04,d,r-.6,False)
  band(7 if style==0 else 0,0,y+3.04,0,w+2.25,.21,d+2.15,r)
  band(accent,0,y+2.88,0,w+.36,.16,d+.36,r-.49,False)
  band([3,5,7][style],0,y+.12,0,w+2.02,.72,d+1.92,r,False)
  band(1,0,y+.91,0,w+2.06,.065,d+1.96,r,False)
  if style==0:
   for s in (-1,1):
    for k in range(10):
     bar(3,(k-4.5)*.24,y,d*s/2+s*1.1,.13,3.04,.28)
  if far:continue
  for s in (-1,1):
   for j in range(-4,5):
    u=j*(w-2*r)/8
    bar(1,u,y,d*s/2,.055,2.88,.12)
    bar(1,u,y,s*(d/2+.96),.045,.92,.05)
    if (j+f+style)%4==0:
     for k in range(6):bar(4,u-.35+k*.14,y,s*(d/2+.67),.067,3.04,.36)
    u=j*(d-2*r)/8
    bar(1,w*s/2,y,u,.12,2.88,.055)
    bar(1,s*(w/2+1.01),y,u,.05,.92,.045)
   for j in [-1,1]:
    post(0,s*(w/2-r+.1),y,j*(d/2+.52),.125,3.04)
    if style==2 or (f+j)%3==0:
     x=s*(w/2-r-.98);z=j*(d/2+.53)
     band(7,x,y+.94,z,1.57,.28,.54,.11)
     for a in range(7):
      post(6,x-.65+a*.21,y+1.21,z,.145,.12+.18*sin(a*3+f)**2)
 y=4.48+3.25*floors
 band(7,0,y,0,7,2.35,5,1.2)
 band(0,0,y+2.35,0,7.85,.19,5.75,1.42)
 for s in (-1,1):
  for j in (-1,1):post(1,s*5,y,j*4,.10,2.6)
  bar(1,5*s,y+2.6,0,.2,.17,9.3)
 for i in range(-9,10):bar(4,0,y+2.77,i*.48,11,.16,.18)
 if style==0:
  for i in range(-9,10):bar(3,0,y+2.96,i*.48,11,.22,.46)
 if style==1:
  post(1,0,y+2.95,0,.16,3.6)
  for i in range(5):post(4,0,y+3.2+i*.45,0,.78-i*.11,.14)
def tree():
 def limb(a,b,r,tip):
  dx,dy,dz=[v-u for u,v in zip(a,b)]
  mag=math.hypot(dx,dz)
  ux,uz=(dz/mag,-dx/mag) if mag else (1,0)
  l=math.hypot(dy,mag)
  vx,vy,vz=dy*uz/l,(dz*ux-dx*uz)/l,-dy*ux/l
  n=5 if far else 10
  def ring(p,w,j):
   t=2*pi*(j%n)/n
   return tuple(v+w*(u*cos(t)+k*sin(t)) for v,u,k in zip(p,(ux,0,uz),(vx,vy,vz)))
  for j in range(n):q(4,ring(a,r,j),ring(a,r,j+1),ring(b,tip,j+1),ring(b,tip,j))
 limb((0,0,0),(.09,1.8,0),.235,.154)
 limb((.09,1.76,0),(-.05,4.8,.1),.16,.06)
 for j in range(14 if not far else 8):
  a=j*2.399;r=1.39 if j<9 else .72
  x,z=r*cos(a),r*sin(a);y=3.82+.45*sin(3.9*j)+(j>=9)*1.17
  elbow=(x*.62,2.98+.15*sin(j),z*.62)
  limb((.07,2.12+.4*(j%3),0),elbow,.103,.069)
  limb(elbow,(x,y,z),.075,.029)
  N,K=(14,10) if not far else (7,5)
  def pt(i,k):
   t=2*pi*(i%N)/N;b=pi*(k/K-.5);v=1.18+.115*sin((i%N)*3+k*7+j)
   return (x+v*cos(b)*cos(t),y+v*sin(b)*.97,z+v*cos(b)*sin(t))
  for k in range(K):
   for i in range(N):q(6 if k<K*.6 else 9,pt(i,k),pt(i,k+1),pt(i+1,k+1),pt(i+1,k))
for far in (False,True):
 for i,name in enumerate(['Coral','Azure','Dune','Oak']):
  quads=[]
  if i==3:tree()
  else:tower(i)
  f=out/(name+('Far' if far else '')+'.bytes')
  with f.open('wb') as h:
   h.write(struct.pack('<i',len(quads)))
   for record in quads:h.write(struct.pack('<B12f',*record))
  print(f.name,len(quads))
