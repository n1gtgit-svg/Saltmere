"""Bake grass root positions in world metres. Do not scatter on streets or parcels."""
import json,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
src=Path(__file__).parent.parent/'Assets'
plan=json.loads((src/'StreamingAssets/bay_shops.json').read_text())
rng=np.random.default_rng(550)
def pt(x,z):return (int((x+520)*2),int((z+600)*2))
im=Image.new('L',(2080,1840))
d=ImageDraw.Draw(im)
def rect(x,z,w,h):d.rectangle((pt(x-w/2,z-h/2),pt(x+w/2,z+h/2)),fill=0)
for c in plan['Shores']:
 d.polygon([pt(c['X']+(r-(3.7 if c['Height'] else 1.4))*math.cos(i*math.tau/480),c['Z']+(r-(3.7 if c['Height'] else 1.4))*math.sin(i*math.tau/480)) for i,r in enumerate(c['R'])],fill=c['Height']+1)
rect(0,0,168,149)
for pier in plan["Piers"]:rect(pier["X"],pier["Z"]+18,2*pier["Half"]+1,38)
for side in [-1,1]:
 rect(328*side,-328,99,23)
 rect(328*side,-348,12,42)
 d.line([pt(side*158,-114),pt(side*252,-318)],0,width=26)
rect(318,-294,54,22);rect(-328,-294,35,18)
for o in plan['Lots']+plan['GardenPaths']+plan['Beds']+plan['Walks']+plan['Courts']:rect(o['X'],o['Z'],o['W']+1.3,o['D']+1.3)
for o in plan['PocketGardens']:
 if o['Type']==2:rect(o['X'],o['Z'],4.4,4.4)
 if o['Type']==1:rect(o['X'],o['Z']+1.6,3,1.6)
for o in plan['Blocks']:rect(o['X'],o['Z'],18,16)
for e in plan['Exits']:rect(e['X'],e['Z']+40,11,82)
for s in plan['Stores']:rect(s['X'],s['Z']+s['Depth']*.5*s['Facing'],s['Width']+2,s['Depth']+6)
for s in plan["Stores"]:rect(s["X"],s["Z"]-s["Facing"]*3.25,s["Width"]+1.6,7.5)
d.line([pt(x,-442+28*(x/328)**2) for x in range(-328,329)],0,width=24)
for v in plan["Vans"]:rect(v["X"],v["Z"]+1,7,5)
for l in plan['Lanes']:rect(l['X'],l['Z'],l['W']+1,l['D']+1)
for l in plan['Jumps']:rect(l['X'],l['Z'],40,8.5)
for park in plan['Parks']:
 x,z,y=park['X'],park['Z'],park['Y']
 d.rectangle((pt(x-10,z-8),pt(x+10,z+8)),fill=y+1)
 d.ellipse((pt(x-6,z-6),pt(x+6,z+6)),fill=0)
 rect(x,z,21,3);rect(x,z,3,17)
 if park['Type']>=3:rect(x,z,13,11)
for a in plan['Circles']:
 x,z=a['X'],a['Z']
 d.ellipse((pt(x-5.7,z-5.7),pt(x+5.7,z+5.7)),fill=0)
# Park lawns must never overwrite the entrances.
for l in plan['Yards']+plan['Landmarks']+plan['Links']+plan['Greenways']+plan['Forecourts']+plan['Places']:
 rect(l['X'],l['Z'],l['W']+1.1,l['D']+1.1)
# Use the finished curb field to avoid stray grass at rounded junctions.
for h,cx,cz,size in [(0,0,0,416),(3,-328,-344,288),(8,328,-344,288)]:
 data=(src/'Resources'/('Streets%d.bytes'%h)).read_bytes()
 for i in range(0,len(data),2502):
  u,v=data[i:i+2]
  a=np.frombuffer(data,dtype=np.uint8,count=2500,offset=i+2).reshape(50,50)[1:-1,1:-1]
  mask=a.reshape(16,3,16,3).min(axis=(1,3))<209
  im.paste(0,(*pt(cx-size/2+u*8,cz-size/2+v*8),*pt(cx-size/2+u*8+8,cz-size/2+v*8+8)),Image.fromarray(mask))
z,x=np.nonzero(np.asarray(im))
y=np.asarray(im)[z,x]
# Occupancy mask sampled at half-metre centres. The renderer joins adjacent cells.
pts=np.column_stack(((x+.5)*.5-520,y-1,(z+.5)*.5-600))
pts.astype('<f4').tofile(src/'Resources/MeadowRoots.bytes')
print(len(pts))
