"""North-up atlas shared by the game and printable lossless preview."""
import sys,math
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'Assets/StreamingAssets'))
import bay_shops as b
N=3072
im=Image.new('RGB',(N,N),'#123444')
d=ImageDraw.Draw(im)
for i in range(0,N,96):
 d.line((i,0,i,N),'#193f50',2);d.line((0,i,N,i),'#193f50',2)
def pt(x,z):return (round((x+520)*N/1040),round((400-z)*N/1040))
def line(points,color,width):
 d.line([pt(*p) for p in points],fill=color,width=round(width*N/1040),joint='curve')
def rect(x,z,w,h,color):
 d.rectangle((pt(x-w/2,z+h/2),pt(x+w/2,z-h/2)),fill=color)
def road(points,w):
 for color,width in [('#b6a990',w+1.3),('#fff2d6',w+.85),('#4c6471',w)]:line(points,color,width)
for c in b.PLAN['Shores']:
 def ring(extra):
  return [(c['X']+(r+extra)*math.cos(i*math.tau/480),c['Z']+(r+extra)*math.sin(i*math.tau/480)) for i,r in enumerate(c['R'])]
 for offset,col in [(10,'#186777'),(6,'#20808b'),(3,'#40a6a4'),(1,'#93d3be'),(0,'#ffefc0'),(-3,'#efd7a7'),(-7,'#f3e5c4'),(-c['Run'],'#91b5a2')]:
  d.polygon([pt(*p) for p in ring(offset+c['Run'])],fill=col)
 if c['X']:
  arc=ring(-2)
  line(arc[192:]+arc[:145] if c['X']>0 else arc+arc[:1],'#fff4d7',2.2)
for t in b.PLAN['Groves']:
 x,y=pt(t['X'],t['Z'])
 d.ellipse((x-6,y-6,x+6,y+6),fill='#80a67c',outline='#719578',width=2)
rect(0,0,166,146,'#ccd2bf')
for x in (-328,328):
 rect(x,-328,95,21,'#e8dcbd')
 road([(x-48,-328),(x+48,-328)],6)
 for i in [-23,0,23]:line([(x+i,-338),(x+i,-316)],'#fff4dc',3)
for z in [-26,0,26]:road([(-82,z),(82,z)],6 if z==0 else 9)
for x in [-75,-45,-15,15,45,75]:
 road([(x,-60),(x,-26)],6);road([(x,26),(x,60)],6)
 road([(x,-26),(x,0 if x==-15 else 26)],5)
for pier in b.PLAN['Piers']:
 x,z=pier['X'],pier['Z']
 rect(x,z+18,5.6,36,'#aa7853')
 rect(x,z+26,2*pier['Half'],20,'#dbad7b')
 if x<0:
  for i in range(4):rect(x+(-1)**i*3.6,z+19+i*4,2.5,3,'#b65542')
 elif x==0:d.ellipse((*pt(x-4,z+31),*pt(x+4,z+23)),fill='#b65746')
for l in b.PLAN['Walks']:rect(l['X'],l['Z'],l['W'],l['D'],'#fbf2da')
for g in b.PLAN['Greenways']:rect(g['X'],g['Z'],g['W'],g['D'],'#fbf2da')
for l in b.PLAN['Places']:
 if l['Type']!=5:rect(l['X'],l['Z'],l['W'],l['D'],['#dc8b54','#956f56','#398f92','#568660','#977057','#524737','#946d50'][l['Type']])
for c in b.PLAN['Courts']:
 rect(c['X'],c['Z'],c['W'],c['D'],'#b4cdaa')
 rect(c['X'],c['Z'],2,1.5,'#887650')
for g in b.PLAN['Parks']:
 x,z=g['X'],g['Z'];rect(x,z,20,16,'#7dac66')
 rect(x,z,20,2,'#fbedd1');rect(x,z,2,16,'#fbedd1')
 if g['Type']>=3:
  rect(x,z,11,9,'#f3dec2')
  rect(x,z,4,4,['#b87752','#659875','#638994','#a58259'][g['Type']-3])
  continue
 d.ellipse((*pt(x-5,z+5),*pt(x+5,z-5)),fill='#66aeba' if g['Type']!=2 else '#eeae65',outline='#fbedd1',width=5)
for g in b.PLAN['Jumps']:
 x,z,s=g['X'],g['Z'],g['Front']
 rect(x,z,37,7,'#ad9c84')
 line([(x-7*s,z-2),(x-3*s,z),(x-7*s,z+2)],'#ffe078',1.25)
 if g['Type']:rect(x+7*s,z,9,7,'#586e7b')
for l in b.PLAN['Lanes']+b.PLAN['Forecourts']:
 x,z,w,h=l['X'],l['Z'],l['W'],l['D']
 rect(x,z,w+.7,h+.7,'#fbedd1')
 if not l.get('Pedestrian'):rect(x,z,w,h,'#526874')
road([(-328,-371),(-328,-360),(-316.5,-360),(-316.5,-328)],5)
road([(328,-371),(328,-328)],6)
road([(295,-323),(295,-292),(318,-292)],5)
rect(328,-292,22,14,'#738e90')
for side in [-1,1]:
 road([(158*side,-114),(252*side,-318)],6 if side<0 else 10)
 if side<0:line([(-158,-114),(-252,-318)],'#c89e72',5.7)
road([(x,b.bypass(x)) for x in range(-328,329)],9)
road([(x,b.bypass(x)-5.3-32*b.smooth(1-abs(x)/148)-3.5*b.smooth((184-abs(x))/36)) for x in range(-184,185)],6)
for e in b.PLAN['Exits']:
 x,z=e['X'],e['Z']
 road([(x,z),(x,z+80)],8)
 for i in range(20):rect(x,z+4*i,.45,2,'#ffec9c')
for key,color in [('PocketGardens','#679776'),('Beds','#507e5d'),('GardenPaths','#ede2c9'),('Fences','#736e54')]:
 for l in b.PLAN[key]:rect(l['X'],l['Z'],max(.45,l['W']),max(.45,l['D']),color)
def house(x,z,w,h,roof="#9eacac"):
 rect(x+.7,z-.85,w,h,'#877f70')
 rect(x,z,w,h,'#686d6e')
 rect(x,z,w-.65,h-.65,'#fbf8e9')
 if min(w,h)>2:
  rect(x,z,w-1.6,h-1.6,roof)
  rect(x-w*.18,z+h*.15,w*.28,h*.23,'#dfe4dd')
  rect(x+w*.23,z-h*.2,w*.11,h*.16,'#63747e')
for k,col in [('Links','#ebdcbb'),('Landmarks','#cfbc98'),('Structures','#546777'),('Yards','#638a7c')]:
 for r in b.PLAN[k]:rect(r['X'],r['Z'],r['W'],r['D'],col)
for a in b.PLAN['Circles']:
 x,z=a['X'],a['Z']
 for r,col in [(5.1,'#546777'),(1.46,'#52865e')]:d.ellipse((pt(x-r,z+r),pt(x+r,z-r)),col)
for l in b.PLAN['Lots']:house(l['X'],l['Z'],l['W'],l['D'],['#9aaab0','#8c9eac','#bfa697','#93a09c'][l['Type']%4])
for l in b.PLAN['Blocks']:
 house(l['X'],l['Z'],16,14)
 if l['Open']:rect(l['X'],l['Z'],5,15,'#949991')
for s in b.STORES.values():house(s['X'],s['Z']+s['Depth']*.5*s['Facing'],s['Width'],s['Depth'],'#d49056' if s['Tier'] else '#92a0a4')
house(10,-10,4,2)
im.resize((2048,2048),Image.Resampling.LANCZOS).save(root/'Assets/Resources/BayChart.png')
# Export the same chart with the tier overlay.
def text(x,y,t,size,color='#fffaeb',anchor='mm'):
 font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',size)
 d.text((x,y),t,font=font,anchor=anchor,fill=color)
dark='#092f38'
palette=['','#81efa9','#86d2ff','#ffbf62']
for s in b.STORES.values():
 if not s['Tier']:continue
 x,y=pt(s['X'],s['Z']+s['Facing']*s['Depth']*.6)
 col=palette[s['Tier']]
 d.ellipse((x-34,y-34,x+34,y+34),fill=dark,outline=col,width=6)
 text(x,y-2,str(s['Tier']),42,col)
for e in b.PLAN['Exits']:
 x,y=pt(e['X'],e['Z']+58)
 d.rounded_rectangle((x-71,y-33,x+71,y+33),12,'#dcff86')
 text(x,y,'EXIT',39,dark)
for x,z,name in [(-286,-84,'CEDAR KEYS'),(286,-84,'CIVIC ISLE'),(0,320,'MARKET ISLE')]:
 text(*pt(x,z),name,44)
im=im.crop((0,60,N,2870)).resize((1800,1647),Image.Resampling.LANCZOS)
out=Image.new('RGB',(1800,1860),dark);out.paste(im,(0,112));im=out;d=ImageDraw.Draw(im)
text(48,55,'SALTMERE   /   ПРИБРЕЖНЫЕ ДОРОГИ',43,anchor='lm')
text(1750,55,'2.0.0    •    СЕВЕР ↑',28,'#96cdc8','rm')
for x,n,t in [(50,1,'Хороший'),(330,2,'Отличный'),(640,3,'Редкий')]:text(x,1806,str(n)+'   '+t,30,palette[n],'lm')
text(1748,1806,'Здания без цифры  —  без добычи',29,anchor='rm')
im.save(root/'Saltmere_Islands.png')
