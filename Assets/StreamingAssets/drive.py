"""Small rental car. The server owns run-up, velocity, jumps and roof support."""
import math
from bay_shops import PLAN
from rules import CITY_X

def ramp(u,lateral):
    if -12<u<=-6 and abs(lateral)<=2.65:
        return 1.4*((u+12)/6)**2
    return 0.

def zone(x,z):
    for j in PLAN['Jumps']:
        u=(x-j['X'])*j['Front']
        if -19<u<18 and abs(z-j['Z'])<5:return j,u,z-j['Z']
    return None,0,0

class Car:
    def __init__(self):
        self.h=self.vy=self.vx=self.vz=self.pitch=0.
        self.air=False
        self.roof=False
    def move(self,game,key,p,x,z,elapsed):
        length=max(1.,math.hypot(x,z))
        steps=max(1,math.ceil(elapsed*80))
        dt=elapsed/steps
        for _ in range(steps):
            a=p['X']-CITY_X;b=p['Z']
            j,u,v=zone(a,b)
            if not self.air:
                dx=12*x/length-self.vx;dz=12*z/length-self.vz
                f=min(1.,dt*19/max(.001,math.hypot(dx,dz)))
                self.vx+=dx*f;self.vz+=dz*f
            nx=a+self.vx*dt;nz=b+self.vz*dt
            k,w,q=zone(nx,nz)
            if j and j==k and u<=-6<w and abs(q)<1.65 and self.vx*j['Front']>10 and abs(self.vz)<1.5:
                self.air=True;self.vy=6.25;self.h=1.4
            if self.air:
                self.vy-=9.81*dt
                self.h+=self.vy*dt
                self.pitch=math.degrees(math.atan2(self.vy,12))
            else:
                self.pitch=0
            roof=bool(k and k['Type'] and 2.5<=w<=11.5 and abs(q)<=3.6)
            support=2.55 if roof else ramp(w,q)
            if roof and not self.roof and self.h<2.54:
                self.vx=self.vz=0
                continue
            if self.roof and not roof:
                self.air=True;self.vy=0
            self.roof=roof
            if self.air and self.h<=support:
                self.air=False;self.vy=self.pitch=0
            if not self.air:
                self.h=support
                if 0<support<1.5:self.pitch=math.degrees(math.atan((w+12)*2.8/36))*self.vx*k['Front']/12
            elevated=roof or (self.air and k and k["Type"] and 11.5<w<12.5) or (k and k["Type"] and 1.5<w<2.5 and abs(q)<3.5 and self.h>2.55) or (k and abs(w)<1.2 and abs(q)<3.6 and self.h>1.55)
            if elevated or (game.valid_step(key,CITY_X+nx,nz) and all(game.valid_step(key,CITY_X+nx+i,nz+l) for i,l in ((.52,0),(-.52,0),(0,.52),(0,-.52)))):
                p['X']=CITY_X+nx;p['Z']=nz
            else:
                self.vx=self.vz=0
            if self.vx**2+self.vz**2>.04:game.headings[key]=math.degrees(math.atan2(self.vx,self.vz))%360
