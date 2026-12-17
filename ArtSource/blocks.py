"""Street buildings. Run with Python 3 to regenerate both Unity mesh levels."""
from pathlib import Path
exec(Path(__file__).with_name('architecture.py').read_text().split('for far in (False,True):')[0])

def windows(x,y,w,d,n,accent):
 for s in (-1,1):
  z=s*(d/2+.03)
  for i in range(n):
   u=x+(w-.86)*((i+.5)/n-.5)
   a=.66*(w-.86)/n
   bar(2 if i%2 else 8,u,y,z,a,1.93,.12)
   if far:continue
   bar(0,u,y-.13,z+s*.08,a+.27,.14,.36)
   bar(1,u,y,z+s*.08,.068,1.94,.08)
   bar(1,u,y+1.31,z+s*.08,a,.065,.09)
   bar(accent,u,y+1.97,z+s*.21,a+.32,.1,.64)
   for e in (-1,1):bar(0,u+e*a/2,y,z+s*.07,.095,1.94,.14)
  if not far:
   for j in range(5):
    u=(j-2)*d/5
    bar(8,x+s*w/2,y,u,.12,1.9,1.27)
    bar(7,x+s*(w/2+.08),y-.07,u,.22,.11,1.48)
    bar(1,x+s*(w/2+.07),y,u,.05,1.9,.05)
    bar(7,x+s*(w/2+.07),y+1.90,u,.20,.09,1.46)
    for edge in (-1,1):bar(7,x+s*(w/2+.06),y,u+edge*.65,.17,1.91,.083)
def podium(accent):
 band(accent,0,0,0,16,4,14,.48)
 band(1,0,0,0,16.1,.42,14.1,.47)
 windows(0,.82,16,14,7,0)
 for s in (-1,):
  bar(1,0,0,s*7.16,2.4,3.12,.18)
  bar(5,0,.1,s*7.26,2.17,2.86,.04)
  bar(1,0,.1,s*7.31,.1,2.86,.08)
  band(0,0,3.1,s*7.42,4,.2,1.6,.37)
  if not far:
   for j in (-1,1):
    for i in range(5):bar(4,j*(1.34+.16*i),.08,s*7.17,.085,3.02,.16)
    bar(4,j*.17,.87,s*7.38,.05,.79,.07)
 band(0,0,3.85,0,16.35,.15,14.35,.59)
def build(name):
 if name=='Terrace':
  tower(0)
  quads[:]=[r for r in quads if min(r[2::3])>=4]
  podium(7)
 elif name=='Rows':
  for i,color in enumerate([3,7,6]):
   x=(i-1)*5.32;h=[7.2,8.5,7.8][i]
   bar(color,x,0,0,5.31,h,14)
   for y in (.78,h-2.55):windows(x,y,5.3,14,2,4)
   for s in (-1,1):
    for j in range(2 if far else 16):
     n=2 if far else 16
     bar(1,x+s*(j+.5)*2.77/n,h+1.68*(1-(j+1)/n),0,2.78/n,.19,14.67)
     bar(color,x+s*(j+.5)*2.65/n,h,0,2.65/n,1.68*(1-(j+.5)/n),14)
    bar(0,x,3.46,s*7,5.32,.24,.34)
    if s<0:bar(1,x,0,s*7.08,.96,2.47,.19)
    if not far:
     for k in (-1,1):
      band(0,x+k*1.35,h-2.72,s*7.38,1.94,.24,.87,.15)
      for j in range(6):post(6,x+k*1.35+(j-2.5)*.24,h-2.5,s*7.49,.18,.17+.14*sin(j)**2)
   bar(3,x+1.46,h,.74,.62,2.14,.79)
 else:
  grand=name=='Grand'
  podium(3 if grand else 7)
  for i in range(4 if grand else 3):
   y=4+i*3.32;w=15.7-i*(1 if grand else 2.85);d=13.7-1.6*i
   band(7 if grand else 8,0,y,0,w,3.22,d,.69 if grand else 2)
   if grand:windows(0,y+.61,w,d,6,3)
   band(0,0,y+3.16,0,w+.72,.16,d+.8,.86 if grand else 2.21)
   for s in (-1,1):
    if grand:
     for k in range(-2,3):bar(0,k*w/6,y,s*(d/2+.16),.23,3.28,.4)
    elif not far:
     for j in range(-9,10):bar(4,j*(w-3)/19,y,s*(d/2+.03),.083,3.16,.22)
     for j in (-1,1):post(6,j*(w/2-1),y+.04,s*(d/2-.23),.47,1.13)
  if grand:
   for s in (-1,1):
    bar(3,0,3.38,s*6.86,3.5,14.63,1.12)
    for k in range(-3,4):bar(0,k*.46,3.55,s*7.49,.2,14.8-abs(k)*.49,.26)
    for k in range(3):bar(4,0,4.36+k*.44,s*7.7,4.6-.61*k,.19,.28)
  else:band(7,0,13.96,0,5,1.05,4,.66)
for far in (False,True):
 for name in ['Terrace','Grand','Steps','Rows']:
  quads=[]
  build(name)
  f=out/(name+('Far' if far else '')+'.bytes')
  with f.open('wb') as h:
   h.write(struct.pack('<i',len(quads)))
   for record in quads:h.write(struct.pack('<B12f',*record))
  print(f,len(quads))
