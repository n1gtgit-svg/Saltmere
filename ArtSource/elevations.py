"""Generate 60 additional facades from their source shell, with matched distant silhouettes."""
from pathlib import Path
import json
exec(Path(__file__).with_name('architecture.py').read_text().split('def tower')[0])
p=json.loads((out.parents[1]/'StreamingAssets/bay_shops.json').read_text())
for o in p['Lots']:
 if 'Skin' not in o:continue
 k=o['Skin'];district=o['District'];typ=o['Type']
 for far in [False,True]:
  suffix='Far.bytes' if far else '.bytes'
  raw=(out/('Bay%02d'%typ+suffix)).read_bytes()
  quads=list(struct.iter_unpack('<B12f',raw[4:]))
  panels=[f for f in quads if f[0] in (2,5,8) and min(f[3::3])<=-4 and max(f[3::3])< -3.95 and max(f[2::3])-min(f[2::3])>1.3 and max(f[1::3])-min(f[1::3])>.65]
  col=[7,4,3,0,9,1,3,4,0,7][district]
  # Paired sun shades, inset shutters, vertical fins or window boxes.
  for face in panels:
   x=(max(face[1::3])+min(face[1::3]))*.5
   y=max(face[2::3]);w=max(face[1::3])-min(face[1::3])
   if abs(x)<.72 or y<2.8 and typ>=36:continue
   mode=(district+k)%4
   if mode in (0,1):
    bar(col,x,y+.015,-4.18,w+.21,.093,.48)
    if not far:
     for j in [-1,1]:bar(1,x+j*w*.42,y-.17,-4.18,.047,.19,.28)
     if mode==1:
      for j in range(5):bar(4,x,y-.16*j,-4.29,w,.062,.105)
   elif mode==2:
    for s in [-1,1]:bar(col,x+s*w*.45,y-1.6,-4.18,.09,1.69,.36)
   elif not far:
    bar(4,x,min(face[2::3])-.18,-4.23,w,.19,.33)
    for j in range(5):bar(6,x+(j-2)*w*.17,min(face[2::3]),-4.24,w*.19,.12+.04*cos(j+k),.21)
  if not far:
   # Rear condenser, grille, service line and side-wall courses.
   x=(-1 if k%2 else 1)*(1.36+(k%7)*.135)
   bar(1,x,.28,4.23,1.08,.67,.44)
   for j in range(7):bar(0,x,.34+.081*j,4.46,.98,.024,.04)
   bar(1,x+.48,.43,4.15,.056,1.77,.075)
   for s in (-1,1):
    for j in range(3):bar(col,s*3.03,.15+j*.12,0,.08,.063,5.1)
  if typ>=36:
   for s in [-1,1]:
    bar(col,s*2.83,.12,-4.07,.14,2.77,.18)
    bar(0,s*2.83,2.88,-4.08,.24,.14,.23)
  else:
   length=1.84+.23*(k%5)
   bar(col,0,2.72,-4.29,length,.09,.74)
   if not far:
    for j in range(7):bar(4 if j%2 else col,(j-3)*length/7,2.52,-4.64,length/7,.2,.052)
  (out/('Bay%d'%k+suffix)).write_bytes(struct.pack('<i',len(quads))+b''.join(struct.pack('<B12f',*r) for r in quads))
