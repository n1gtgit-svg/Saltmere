"""Periodic brick, cast concrete and woven display lining. Run after littoral.py."""
from pathlib import Path
exec(Path(__file__).with_name('finish.py').read_text().split('def marble')[0])
axis(2048)
aggregate=field(1000,900)
fine=field(1800,1890)
pores=np.maximum(-aggregate-1.42,0)
worn=field(160,131)
xj=x+1.35*worn+.65*aggregate
yj=y+1.1*worn+.55*fine
row=(np.floor(y/128).astype(int))
xx=xj+(row%2)*128
dx=np.abs((xx+128)%256-128)
dy=np.abs((yj+64)%128-64)
joint=np.clip((8-np.minimum(dx,dy))*.21,0,1)
t=rng.uniform(-25,22,(16,8)).astype('f')[row,((x+(row%2)*128)//256).astype(int)%8]
shade=(t+field(49,62)*5+aggregate*7+worn*6+fine*4-12*pores)*(1-joint)+joint*(31+fine*7)
output("Clinker",(199,154,124),shade,-joint*2.35+aggregate*.055+worn*.19-pores*.27,.66)
# Black tie holes, sand streaks, chips in the formwork seams
px=np.abs((x+256)%512-256)
py=np.abs((y+256)%512-256)
r=np.sqrt((px-53)**2+(py-53)**2)
holes=np.clip((10-r)*.4,0,1)
grooves=np.clip((4-np.minimum(px,py)+worn*.46)*.38,0,1)
v=field(190,8)*2.1+field(19,31)*4.4+fine*4-21*pores-35*grooves-69*holes+10*np.exp(-((r-10)*.75)**2)
output("Precast",(216,210,196),v,-holes*1.35-grooves*.74+aggregate*.04-pores*.35,.49)
axis(1024)
w=np.sin((x+y)*np.pi/4)*np.cos((x-y)*np.pi/4)
output("Velour",(68,86,80),w*9+field(350,590)*9+field(8,9)*3,w*.23+field(350,590)*.16,.5)
