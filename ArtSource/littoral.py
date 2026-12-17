"""Generate tileable surface maps and package graphics for the built-in renderer."""
from pathlib import Path
exec(Path(__file__).with_name('finish.py').read_text().split('def marble')[0])
from PIL import ImageFont
axis(2048)
fine=field(1640,1640)
grain=field(750,890)
pits=np.maximum(0,-grain-1.42)
luma=field(9,8)*4+field(54,41)*2+grain*6+fine*6-15*pits
output('Tar',(96,100,103),luma,grain*.17+fine*.1-pits*.43,.36)
dx=np.abs((x+128*(y//128%2)+128)%256-128)
dy=np.abs((y+64)%128-64)
joint=np.exp(-np.minimum(dx,dy)**2*.18)
tile=rng.uniform(-18,20,(16,8)).astype('f')[(y//128).astype(int),((x+128*(y//128%2))//256).astype(int)%8]
output('Clinker',(220,174,144),tile+grain*5+fine*4+joint*26,-joint+grain*.035+fine*.02,.65)
line=np.minimum(np.abs((x+256)%512-256),np.abs((y+256)%512-256))
groove=np.exp(-.12*line*line)
output('Precast',(224,220,210),field(17,21)*5+field(155,19)*2+fine*4-46*groove-pits*14,-groove+grain*.04-pits*.1,.5)
output('Meadow',(118,147,72),field(6,5)*9+field(93,92)*7+grain*12+fine*6,grain*.24+fine*.08,.42)
axis(1024)
weave=np.sin(x*1.57)*np.cos(y*1.57)
output('Canvas',(205,199,192),weave*22+field(700,650)*8,weave*.24,.65)
for i,(brand,sub,bg,fg) in enumerate([('MIRA','STUDIO   /   08','#133d46','#9dffcf'),('SOL','HOME    •    24','#ad462b','#ffdb95'),('BLOOM','GARDEN  /  04','#214738','#ffc599'),('ECHO','LIVE AUDIO','#253047','#a8e8ff')]):
 im=Image.new('RGB',(512,512),bg);d=ImageDraw.Draw(im)
 def label(x,y,t,k):
  d.text((x,y),t,font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',k),fill=fg,anchor='lm')
 label(36,68,brand,68);label(39,132,sub,22)
 for j in range(10):d.ellipse((64+j*11,173+j*4,333+j*11,423-j*4),outline=fg,width=4)
 d.line((38,448,470,448),fill=fg,width=3)
 label(40,479,'SALTMERE',17)
 for j in range(56):
  x=302+j*3;d.line((x,463,x,492),fill=fg,width=int(rng.integers(1,4)))
 im.save(out/f'SM_Pack{i}_BaseColor.png')
# Radial distance to each generated shore for water shading (linear scalar data).
import json
s=json.loads((out.parents[2]/'StreamingAssets/bay_shops.json').read_text())
xx=np.linspace(-600,600,1536)[None,:];zz=np.linspace(400,-640,1536)[:,None]
dist=np.full((1536,1536),999.)
for c in s['Shores']:
 dx=xx-c['X'];dz=zz-c['Z']
 a=np.arctan2(dz,dx)*480/(2*np.pi)%480
 edge=np.interp(a,np.arange(481),c['R']+[c['R'][0]])
 dist=np.minimum(dist,np.hypot(dx,dz)-edge-c['Run'])
from scipy.ndimage import distance_transform_edt
m=dist>=0
sdf=(distance_transform_edt(m,sampling=(1040/1535,1200/1535))-distance_transform_edt(~m,sampling=(1040/1535,1200/1535)))
Image.fromarray(np.uint8(np.clip(128+sdf*3,0,255))).resize((2048,2048)).save(out/'SM_Tide.png')
