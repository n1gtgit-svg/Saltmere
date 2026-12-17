"""Generate worn blue-grey plaster and terracotta render plus printed retail textures."""
from pathlib import Path
exec(Path(__file__).with_name('finish.py').read_text().split('def marble')[0])
from PIL import ImageFont
axis(2048)
for name,base in [('HarbourPlaster',(143,163,167)),('Clay',(196,133,98))]:
 scars=Image.new('L',(2048,2048));d=ImageDraw.Draw(scars)
 for j in range(330):
  a,b=rng.uniform(80,1968,2)
  angle=rng.uniform(-1,1);length=rng.uniform(4,74)
  path=[(a+t*length*np.cos(angle),b+t*length*np.sin(angle)+rng.uniform(-1,1)) for t in np.arange(0,1.05,.125)]
  d.line(path,fill=int(rng.uniform(45,180)),width=int(rng.integers(1,4)))
 scratches=np.asarray(scars,dtype='f')/255
 chips=np.clip(-field(284,267)-1.75,0,1)*np.clip(field(10,9)+.25,0,1)
 grit=field(1528,1664)
 stains=field(12,11)*5+field(117,9)*2.7+field(79,60)*3.1
 rain=np.maximum(0,field(110,14)-.8)*np.maximum(0,field(5,9))
 output(name,base,stains+grit*6-71*scratches-36*chips-11*rain,.077*grit-.89*scratches-.75*chips-.026*rain,.83)
def font(n):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',n)
colors=['#872e24','#315352','#2f3649','#d9be86','#4e3338','#9f6b2e','#384c37','#d3c7ac','#753f32','#415966','#665137','#262a35']
books=Image.new('RGB',(1536,1024))
for j,title in enumerate(['ISLES','NORD','THE TIDE','CIVIC','PORTICO','DUNES','FLORA','ATLAS','ORBIT','ESTUARY','CEDAR','MIDNIGHT']):
 im=Image.new('RGB',(128,1024),colors[j]);d=ImageDraw.Draw(im)
 ink='#f5dfac' if j not in (3,7) else '#382b29'
 for v in [35,47,820,830,986]:d.line((8,v,120,v),ink,3)
 d.text((64,905),str(1900+7*j),font=font(31),fill=ink,anchor='mm')
 d.regular_polygon((64,124,31),n_sides=3+j%5,outline=ink,width=4)
 label=Image.new('RGB',(580,104),colors[j]);ImageDraw.Draw(label).text((290,52),title,font=font(69),fill=ink,anchor='mm')
 im.paste(label.transpose(Image.Transpose.ROTATE_270),(12,201))
 for a in range(8):d.line((a,0,a,1024),tuple(int(c*(.6+a*.045)) for c in im.getpixel((20,13))))
 books.paste(im,(j*128,0))
books.save(out/'SM_Spines.png')
for j,(brand,kind,ink) in enumerate([('MIRA','Pocket audio','#1e8076'),('SOL','Care kit','#bf5134'),('OAK','Travel set','#84623b'),('ECHO','Studio mini','#40518c')]):
 im=Image.new('RGB',(1024,512),'#f1e9d8');d=ImageDraw.Draw(im)
 d.rectangle((0,0,154,511),ink);d.rectangle((179,321,980,330),ink)
 d.text((202,60),brand,font=font(119),fill=ink);d.text((208,218),kind,font=font(56),fill='#242831')
 d.text((205,395),'SALT MERE    /    0'+str(j+1),font=font(27),fill=ink)
 for k in range(55):d.line((696+5*k,364,696+5*k,466),fill='#262825',width=int(rng.integers(1,5)))
 im.save(out/f'SM_Label{j}.png')
