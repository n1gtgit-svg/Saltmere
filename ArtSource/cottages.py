"""Small coastal houses. Local front -Z. Closed hip roofs, shared near/far silhouette."""
from pathlib import Path
exec(Path(__file__).with_name('architecture.py').read_text().split('def tower')[0])
def cottage(i):
 floors=[1,2,1,2][i]
 height=3.14*floors
 bar(9,0,0,0,6,height,8)
 bar(7,0,0,0,6.08,.32,8.08)
 for floor in range(floors):
  y=floor*3.14
  if floor:bar(0,0,y-.08,0,6.14,.16,8.14)
  for side in (-1,1):
   for j in (-1,1):
    x=j*1.86;z=4.05*side
    bar(1,x,y+.82,z,1.52,1.68,.105)
    bar([2,8,5,2][i],x,y+.91,z+.06*side,1.36,1.5,.04)
    if not far:
     bar(0,x,y+.78,z,1.75,.105,.32)
     bar(1,x,y+.91,z+.092*side,.052,1.5,.05)
     bar(1,x,y+1.98,z+.092*side,1.38,.05,.05)
     if i in (0,3):
      for s in (-1,1):bar(4,x+s*.92,y+.88,z,.29,1.57,.09)
   for z in (-2.43,.12,2.52):
    bar(1,side*3.03,y+.93,z,.09,1.48,1.26)
    bar(8,side*3.09,y+1,z,.05,1.34,1.13)
    if not far:
     bar(0,side*3.09,y+.87,z,.25,.1,1.44)
     bar(1,side*3.13,y+1,z,.05,1.34,.05)
 bar(1,0,.1,-4.05,1.36,2.46,.14)
 bar(4,0,.14,-4.14,1.16,2.32,.08)
 bar(8,0,1.51,-4.19,.82,.72,.03)
 bar(7,0,0,-4.31,1.86,.14,.62)
 width=[2.5,5.75,3.8,2.9][i]
 bar(4,0,2.65,-4.41,width,.13,1.1)
 bar(1,0,2.78,-4.41,width+.14,.075,1.17)
 for sign in (-1,1):
  bar(0,sign*(width/2-.12),0,-4.8,.14,2.67,.14)
  if not far:
   bar(7,sign*(width/2-.12),0,-4.8,.23,.42,.23)
   bar(1,sign*2.88,.18,4.09,.085,height-.18,.09)
 if not far:
  bar(1,.4,.96,-4.22,.13,.06,.09)
  for j in range(6):bar(4,0,2.57,-4.04-.16*j,width,.08,.065)
  # Divided porch lights, skirting, gutters and planted window boxes.
  for sign in (-1,1):
   bar(1,.83*sign,1.79,-4.13,.14,.42,.18)
   bar(0,.83*sign,1.85,-4.235,.108,.27,.055)
   bar(1,3.21*sign,height+.11,0,.118,.12,8.52)
   bar(7,3.03*sign,.28,0,.12,.1,8.1)
   if i in (0,2):
    x=1.86*sign
    bar(4,x,.57,-4.21,1.38,.22,.35)
    bar(1,x,.76,-4.22,1.46,.05,.41)
    for k in range(-3,4):
     bar(6,x+k*.18,.81,-4.26,.19,.12+.07*cos(k*3),.2)
     bar(3 if i==0 else 0,x+k*.18,.89+.07*cos(k*3),-4.33,.092,.075,.09)
   else:
    # Shallow Juliet rails below the two upstairs windows.
    x=1.86*sign
    bar(0,x,3.84,-4.17,1.85,.1,.4)
    bar(1,x,4.52,-4.34,1.84,.065,.062)
    for k in range(-5,6):bar(1,x+k*.172,3.92,-4.34,.034,.62,.034)
    for k in (-1,1):bar(1,x+k*.86,4.52,-4.18,.055,.06,.36)
 # Eaves and two continuous roof slopes meeting at a narrow ridge.
 bar(0,0,height,0,6.54,.18,8.54)
 def ring(x,y,z):return [(x,y,z),(-x,y,z),(-x,y,-z),(x,y,-z)]
 peak=height+[1.62,1.24,2.02,1.55][i]
 a=ring(3.28,height+.18,4.28)
 rw,rd=[(.08,2.6),(1.54,.08),(.09,3.98),(.1,1.4)][i]
 b=ring(rw,peak,rd)
 for j in range(4):q(3 if i%2==0 else 1,a[j-1],b[j-1],b[j],a[j])
 bar(1,0,peak-.015,0,rw*2+.06,.095,rd*2+.06)
 if i!=1:
  bar(7,1.62,height,1.9,.54,peak-height+.18,.62)
  bar(1,1.62,peak+.18,1.9,.69,.1,.76)
for far in (False,True):
 for i in range(4):
  quads.clear();cottage(i)
  (out/('Bay%d%s.bytes'%(36+i,'Far' if far else ''))).write_bytes(struct.pack('<i',len(quads))+b''.join(struct.pack('<B12f',*r) for r in quads))
