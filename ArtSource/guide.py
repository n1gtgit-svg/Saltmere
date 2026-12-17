"""Generate numbered district guide in the same coordinate system as the chart."""
import json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]
p=json.loads((root/'Assets/StreamingAssets/bay_shops.json').read_text())
im=Image.new("RGB",(2280,1840),"#0d2935")
base=Image.open(root/'Assets/Resources/BayChart.png').convert("RGB")
im.paste(base.resize((1740,1740),Image.Resampling.LANCZOS),(30,70))
d=ImageDraw.Draw(im)
def text(x,y,txt,size,color='#fff4d9',anchor='lm',bold=True):
 f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if bold else '')+'.ttf',size)
 d.text((x,y),txt,font=f,fill=color,anchor=anchor)
def xy(x,z):return (30+(520+x)*1740/1040,70+(400-z)*1740/1040)
ink='#0d2935';mint='#84e9ca';gold='#ffc068'
text(44,40,'S A L T M E R E   /   2.0',35)
text(1735,40,'КАРТА ГОРОДА      •      СЕВЕР ↑',25,mint,'rm')
text(1810,120,'КУДА ПОЕХАТЬ',34)
def badge(x,y,i):
 col=mint if i<15 else gold
 d.ellipse((x-20,y-20,x+20,y+20),fill=ink,outline=col,width=3)
 text(x,y-1,str(i+1),22,col,'mm')
for r in p['Landmarks']:
 i=r['Type'];x,y=xy(r['X'],r['Z'])
 a,b={2:(-16,15),13:(14,-15),5:(-16,-9),16:(15,3),8:(8,3),1:(18,-12),11:(-5,4)}.get(i,(0,0))
 d.line((x,y,x+a,y+b),mint,4)
 badge(x+a,y+b,i);badge(1835,192+64*i,i)
 name=r['Name'] if i!=15 else 'Гараж с выходом на крышу'
 text(1870,192+64*i,name,24,'#eef5ef',bold=False)
for r in p['Exits']:
 x,y=xy(r['X'],r['Z']+58)
 d.rounded_rectangle((x-36,y-17,x+36,y+17),7,'#dbfe85')
 text(x,y,'EXIT',21,ink,'mm')
for x,z,name in [(-292,-88,'CEDAR KEYS'),(296,-90,'CIVIC ISLE'),(0,320,'MARKET ISLE')]:
 text(*xy(x,z),name,27,'#fdf4d7','mm')
text(*xy(0,-525),'ЮЖНАЯ ЭСТАКАДА',24,gold,'mm')
d.line((1814,1283,2240,1283),'#41626c',2)
text(1810,1346,'УПРАВЛЕНИЕ',29,mint)
for i,(k,v) in enumerate([('M','Карта и масштаб'),('F6','Время суток'),('F7','Погода'),('F8','Постобработка'),('F9','Качество графики'),('F10','Звуки окружения')]):
 text(1810,1410+i*58,k,24,gold);text(1894,1410+i*58,v,24,bold=False)
im.save(root/'Saltmere_2_Map.png')
