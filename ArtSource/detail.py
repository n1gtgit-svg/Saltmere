"""Near-field architecture and props. Regenerate after avenue.py and architecture.py."""
from pathlib import Path
exec(Path(__file__).with_name('avenue.py').read_text().split('for far in (False,True):\n for i,rec')[0])
def lathe(m,x,z,profile,N=32,flute=0):
 def ring(point,i):
  y,r=point;a=i*2*pi/N
  radius=r*(1+flute*cos(12*a))
  return x+radius*cos(a),y,z+radius*sin(a)
 for low,high in zip(profile,profile[1:]):
  for i in range(N):q(m,ring(low,i),ring(high,i),ring(high,i+1),ring(low,i+1))
def write(name):
 f=out/(name+('Far' if far else '')+'.bytes')
 with f.open('wb') as h:
  h.write(struct.pack('<i',len(quads)))
  for record in quads:h.write(struct.pack('<B12f',*record))
 print(f.name,len(quads))
def facades(id):
 name,n,color,style=types[id]
 if style=='crane':return
 for side in (-1,1):
  z=side*4
  if style not in ('round','loft'):
   for j in [-1,1]:
    u=j*2.7
    lathe(0,u,z,[(0,.19),(.17,.19),(.2,.15),(.24,.13),(.36,.119),(.4,.094),(2.55,.094),(2.63,.127),(2.68,.145),(2.73,.19),(2.9,.19)],24,.052)
    for y in (.22,.42,2.52,2.75):lathe(4,u,z,[(y,.075),(y,.154),(y+.035,.154),(y+.035,.075)],24)
  for s in ([-1,1] if side==-1 else []):
   x=1.28*s
   bar(1,x,1.64,z+.16*side,.17,.82,.22)
   lathe(0,x,z+.29*side,[(1.62,.038),(1.72,.071),(2.16,.071),(2.22,.038)],20)
   for y in (1.69,2.13):post(4,x,y,z+.29*side,.091,.065)
  if side==-1 and style not in ('awning','round'):
   band(1,0,2.67,z+side*.64,3.8,.086,1.12,.21)
   for k in range(-11,12):bar(4,k*.15,2.626,z+side*.67,.061,.042,1)
  for level in range(1,n):
   y=3.1*level
   d=4-(level*.28 if style=='steps' else 0)
   if style in ('cornice','gable','spire','loft'):
    for j in [-1,1]:
     x=j*1.52
     band(7,x,y+.31,d*side,1.79,.19,.64,.144)
     band(6,x,y+.49,(d+.12)*side,1.53,.2,.34,.12)
     for b in range(10):post(9,x-.69+b*.154,y+.61,(d+.15)*side,.102,.127+.079*cos(b+level)**2)
   if style in ('round','garden'):
    for j in range(11):bar(4,(j-5)*.11+.87,y+.12,(d+.06)*side,.052,2.74,.19)
  for k in range(3):bar(0,0,n*3.1-.24+.08*k,(4-(.28*(n-1) if style=='steps' else 0))*side,5-(.45*(n-1) if style=='steps' else 0),.052,.22+k*.074)
def lamppost():
 lathe(1,0,0,[(0,.215),(.09,.215),(.12,.19),(.29,.176),(.48,.131),(.52,.105),(.62,.094),(.75,.072),(4.5,.047),(4.72,.073),(4.87,.074),(4.95,0)],8 if far else 48,.04)
 band(1,0,4.66,-.46,.39,.17,1.32,.19)
 band(0,0,4.61,-.7,.32,.058,.77,.15)
 if far:return
 for y,r in [(.14,.201),(.46,.157),(.67,.094),(3.8,.073),(4.4,.065),(4.52,.092)]:
  lathe(4,0,0,[(y,r*.8),(y+.017,r),(y+.052,r),(y+.07,r*.8)],40)
 for i in range(8):
  a=i*pi/4
  post(4,.175*cos(a),.105,.175*sin(a),.022,.052)
 for i in range(7):bar(1,0,4.807,-.96+i*.117,.32,.053,.055)
def joinery():
 # Standardised x=1,z=1 module. Local depth follows the display case.
 band(1,0,.065,0,.93,.12,.968,.032)
 band(4,0,.185,0,.985,.74,.98,.025)
 band(1,0,.901,0,1,.031,1,.035)
 band(7,0,.932,0,.99,.049,.99,.027)
 band(6,0,.981,0,.93,.012,.96,.012)
 if far:return
 for s in (-1,1):
  for i in range(5):
   z=(i-2)*.189
   band(1,s*.491,.223,z,.017,.644,.178,.006)
   band(4,s*.5,.252,z,.007,.582,.15,.003)
   bar(1,s*.504,.282,z,.005,.524,.132)
   for j in [-1,1]:
    bar(7,s*.511,.694,z+j*.034,.022,.026,.008)
   band(4,s*.523,.695,z,.013,.024,.079,.006)
  for j in (-1,1):
   x,z=s*.46,j*.48
   lathe(4,x,z,[(.98,.023),(1.025,.023),(1.04,.012),(1.475,.012),(1.49,.02),(1.53,.02)],28)
   for y in (1,1.48):post(1,x,y,z,.025,.013)
  band(7,s*.46,1.506,0,.032,.02,.97,.009)
  band(7,0,1.506,s*.48,.912,.02,.021,.009)
def entry():
 # Brass and walnut portal, clear opening 2.24m.
 for s in (-1,1):
  x=1.22*s
  band(1,x,0,-.17,.2,2.41,.29,.04)
  if far:continue
  for i in range(6):bar(4,x+(i-2.5)*.029,.11,-.325,.015,2.16,.053)
  for y in (0,2.21):band(4,x,y,-.18,.207,.16,.38,.026)
  lathe(7,x,-.36,[(.51,.01),(.65,.023),(1.96,.023),(2.02,.01)],24)
 band(1,0,2.371,-.53,3.38,.127,1.11,.14)
 if not far:
  band(4,0,2.429,-.535,3.39,.031,1.12,.14)
  for j in range(-14,15):bar(4,j*.106,2.338,-.56,.057,.032,.89)
  for s in (-1,1):
   for j in [-1,0,1]:lathe(0,s*(.42+.4*j),-.828,[(2.312,.001),(2.312,.065),(2.349,.072)],24)
def palm():
 N=9 if far else 32
 profile=[]
 for k in range(49):
  y=k/6
  r=.25-k*.0029+.047*math.exp(-k*.6)
  profile.extend([(y,r),(y+.115,r*.97),(y+.14,r*1.088)])
 lathe(4,0,0,profile if not far else profile[::12]+[(8,.11)],N)
 for i in range(len(quads)):
  data=list(quads[i])
  for k in (1,4,7,10):data[k]+=.44*(data[k+1]/8)**2
  quads[i]=tuple(data)
 count=13 if far else 26
 for j in range(count):
  a=j*2.39996;u=j/count
  length=2.8+.51*sin(j*3.74)+.33*u
  def P(v,w=0,h=0):
   r=length*v
   return (.44+cos(a)*r-sin(a)*w,8+(.9+2.6*(1-u))*v-(1.14+2.1*u)*v*v+h,sin(a)*r+cos(a)*w)
  M=8 if far else 36
  for k in range(M):
   v=k/M;r=(k+1)/M
   for sign in (-1,1):
    w=sign*(.031+.56*sin(pi*(v+r)/2)**.77)
    shade=9 if (j*17+k)%7<2 else 6
    end=.12*abs(w)*(.91+.1*sin(k*2))
    if far:uv=[P(v),P(r),P(r,w,-.22),P(v,w,-.22)]
    else:
     q(6,P(v),P(r),P(r,sign*.044,-.018),P(v,sign*.044,-.018))
     uv=[P(v),P(r),P(r+end*.79,w*.94,-abs(w)*.71),P(v+end,w,-abs(w)*.64)]
    q(shade,*uv);q(shade,*reversed(uv))
 if not far:
  for j in range(35):
   x=.44+.24*cos(j*2.4);z=.24*sin(j*2.4)
   y=7.21+j*.024
   lathe(4,x,z,[(y,.05),(y+.11,.108),(y+.32,.085),(y+.46,.015)],12)
def rich_tree():
 tree()
 if far:return
 rng=random.Random(310)
 for j in range(14):
  a=j*2.399;r=1.39 if j<9 else .72
  x,z=r*cos(a),r*sin(a);y=3.82+.45*sin(3.9*j)+(j>=9)*1.17
  for i in range(150):
   az=rng.random()*pi*2;v=rng.uniform(-1,1);u=math.sqrt(1-v*v)
   cx,cy,cz=x+1.17*u*cos(az),y+1.17*v,z+1.17*u*sin(az)
   b=az+rng.uniform(-1.3,1.3)
   def L(l,w,h):return cx+cos(b)*l-sin(b)*w,cy+h,cz+sin(b)*l+cos(b)*w
   m=6 if v<.4 else 9
   shape=[L(-.12,0,0),L(.021,.08,.065),L(.16,0,.035),L(0,-.08,.06)]
   q(m,*shape);q(m,*reversed(shape))
for far in (False,True):
 for name,creator in [('Oak',rich_tree),('PalmHD',palm),('CaseHD',joinery),('PortalHD',entry),('LanternHD',lamppost)]:
  quads=[];creator();write(name)
 if not far:
  for i in range(len(types)):
   quads=[]
   building(i);facades(i);write('Bay%02d'%i)
