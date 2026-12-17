from pathlib import Path
import json
f=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/bay_shops.json'
p=json.loads(f.read_text())
p['Parks']=[dict(X=x,Z=z,Y=y,Type=t) for x,z,y,t in [(-2,83,0,0),(-120,161,0,1),(-60,204,0,2),(-425,-248,3,1),(328,-236,8,0)]]
p['Greenways']=[dict(X=x,Z=z,W=w,D=d,Y=y) for x,z,w,d,y in [
(-2,98,2.4,18,0),(-2,74,2.4,4,0),(-107,161,10,2.4,0),(-60,222,2.4,23,0),
(-72.5,204,9,2.4,0),(-75,195,2.4,20,0),(-425,-262,2.4,15,3),(-416,-268,21,2.4,3),
(315,-236,10,2.4,8),(311,-252,2.3,34,8)]]
p['Forecourts']=[dict(X=424,Z=-257,W=20,D=14,Y=8),dict(X=415,Z=-268,W=22,D=5,Y=8),dict(X=424,Z=-264,W=5,D=9,Y=8)]
p['Groves']=[b for b in p['Groves'] if not any(abs(b['X']-a['X'])<a.get('W',22)/2+1.6 and abs(b['Z']-a['Z'])<a.get('D',18)/2+1.6 for a in p['Parks']+p['Greenways']+p['Forecourts'])]
f.write_text(json.dumps(p,indent=2)+'\n')
p['Jumps']=[dict(X=x,Z=z,Y=y,Front=s,Type=t) for x,z,y,s,t in [(-167,53,0,-1,1),(24,-86,0,-1,0),(-273,-282,3,1,1),(326,-280,8,-1,0)]]
p['Groves']=[b for b in p['Groves'] if not any(abs(b['X']-a['X'])<20 and abs(b['Z']-a['Z'])<5 for a in p['Jumps'])]
for i in range(6):
 candidates=[l for l in p['Lots'] if l['Type']==i and l['W']>=5]
 if candidates and not any(l['Type']==30+i for l in p['Lots']):
  for l in candidates[1::3]:l['Type']=30+i
assert len(set(l['Type'] for l in p['Lots']))==36
f.write_text(json.dumps(p,indent=2)+'\n')
