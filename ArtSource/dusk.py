"""Periodic ground materials. Run after littoral.py."""
from pathlib import Path
exec(Path(__file__).with_name('finish.py').read_text().split('def marble')[0])
axis(2048)
# Aggregate, weathered bitumen, fine branching seams and flecks
fine=field(1900,1900)
stones=field(840,880)
w=field(4,4)+.27*field(12,12)+.053*field(68,68)+.016*field(256,256)
seam=np.exp(-np.abs(w)*88)*np.clip(field(6,7)+.35,0,1)
pits=np.maximum(-stones-1.6,0)
wear=field(6,5)*2.1+field(45,53)*2.3
output('Tar',(89,90,93),wear+stones*9+fine*7-18*pits-32*seam,stones*.19+fine*.12-pits*.35-seam*.66,.32)
# A separate bed of fine overlapping, curved leaves remains after geometry fades.
im=Image.new('L',(n,n),120)
d=ImageDraw.Draw(im)
for i in range(165000):
 a,b=rng.integers(n,size=2).tolist()
 angle=rng.random()*6.283
 length=rng.uniform(9,45)
 dx,dy=length*np.cos(angle),length*np.sin(angle)
 col=int(rng.integers(48,202))
 for u in ([a,a+n] if a<55 else [a,a-n] if a>n-55 else [a]):
  for v in ([b,b+n] if b<55 else [b,b-n] if b>n-55 else [b]):
   d.polygon([(u,v),(u+dx*.5-dy*.18,v+dy*.5+dx*.18),(u+dx,v+dy),(u+dx*.5-dy*.05,v+dy*.5+dx*.05)],fill=col)
leaf=(np.asarray(im,dtype='f')-120)/60
output('Meadow',(107,126,69),field(6,5)*6+field(27,30)*5+leaf*26+fine*4,leaf*.42+fine*.06,.53)
axis(1024)
cloud=sum(field(5*2**i,6*2**i)*.56**i for i in range(7))
Image.fromarray(np.clip(124+cloud*46,0,255).astype('uint8')).save(out/'SM_Cirrus.png')
