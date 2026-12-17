"""Render the Saltmere title background from project meshes with Blender 4.3."""
from pathlib import Path
import bpy,struct,math
from math import sin,cos,pi
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=32;sc.cycles.use_denoising=False
sc.render.resolution_x=1920;sc.render.resolution_y=1080
world=bpy.data.worlds.new("Sky");sc.world=world;world.use_nodes=True
nodes=world.node_tree.nodes;links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[1].default_value=.94
tc=nodes.new("ShaderNodeTexCoord")
split=nodes.new("ShaderNodeSeparateXYZ");links.new(tc.outputs['Normal'],split.inputs[0])
absval=nodes.new("ShaderNodeMath");absval.operation='ABSOLUTE';links.new(split.outputs[2],absval.inputs[0])
ramp=nodes.new('ShaderNodeValToRGB');links.new(absval.outputs[0],ramp.inputs[0])
ramp.color_ramp.elements[0].color=(1,.84,.63,1)
ramp.color_ramp.elements[1].position=.39;ramp.color_ramp.elements[1].color=(.086,.44,.77,1)
links.new(ramp.outputs[0],bg.inputs[0])
def mat(col,i=0):
 m=bpy.data.materials.new(col);m.use_nodes=True;b=m.node_tree.nodes.get('Principled BSDF')
 b.inputs['Base Color'].default_value=tuple((a/255)**2.2 for a in bytes.fromhex(col))+(1,)
 if i in (2,5,8):b.inputs['Metallic'].default_value=.51;b.inputs['Roughness'].default_value=.21
 return m
mats=[mat(a,i) for i,a in enumerate(['F7F1DC','2D444C','477782','B7694D','C29664','ABCEC9','467446','EAD3AC','315968','81AD59'])]
bark=mat('74543A');leaves=[mat(k) for k in ['517B35','406B33','849942','2E5838']]
def make(name,V,F,M,pal):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(V,[],F);mesh.update()
 for m in pal:mesh.materials.append(m)
 mesh.polygons.foreach_set('material_index',M)
 obj=bpy.data.objects.new(name,mesh);sc.collection.objects.link(obj)
 return obj
def model(name,x,y,scale=1):
 raw=(root/'Assets/Resources/Coast'/(name+'.bytes')).read_bytes()
 V=[];F=[];M=[]
 for m,*q in struct.iter_unpack('<B12f',raw[4:]):
  points=[(a,-c,b) for a,b,c in zip(q[::3],q[1::3],q[2::3])]
  if points[-1]==points[0]:points.pop()
  F.append(list(range(len(V),len(V)+len(points))));V+=points;M.append(m)
 obj=make(name,V,F,M,([*mats[:4],bark,mats[5],leaves[1],mats[7],mats[8],leaves[2]] if name in ('Oak','PalmHD') else mats));obj.location=(x,y,.17);obj.scale=(scale,)*3
def slab(x,y,z,w,d,h,m):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.scale=(w,d,h);o.data.materials.append(m)
def palm(x,y,H):
 model("PalmHD",x,y,H/8.2)
paving=mat('D6B897');road=mat('626975');cream=mat('F8E9CC');yellow=mat('ECB253')
slab(0,0,-.12,600,600,.22,road)
for side in [-1,1]:
 slab(0,side*27,.075,310,40,.16,paving)
 slab(0,side*7.07,.116,310,.27,.11,cream)
 slab(0,side*6.48,.004,310,.112,.018,cream)
 for i in range(-19,20):
  slab(i*6,side*3.4,.004,2.4,.094,.018,cream)
  slab(i*6,side*.12,.004,5.95,.10,.018,yellow)
 for j in range(-4,10):palm(j*10+side*2,side*8.46,7.9+1.2*sin(j*5+side))
for i,n in enumerate(['Bay01','Bay20','Bay00','Bay23','Bay14','Bay05','Bay22','Bay19','Bay10','Bay08','Bay17','Bay16','Bay26','Bay25']):
 model(n,-27+6.6*i,17)
model('Terrace',-40,20);model('Grand',71,20);model('Azure',88,20)
for i,n in enumerate(['Coral','Grand','Terrace','Dune','Azure','Rows','Steps']):model(n,12+i*19,42,1.52)
for i,n in enumerate(['Dune','Bay22','Grand','Azure','Steps','Rows','Coral']):model(n,-4+19*i,-21)
for j in range(-3,9):model('Oak',j*10+5,11,.58)
for i in range(-2,8):model("LanternHD",i*12+4,7.77,1.05)
for i in range(12):slab(7,1.04*(i-5.5),.01,2.46,.46,.014,cream)
bpy.ops.object.light_add(type='SUN',location=(0,0,50));light=bpy.context.object;light.data.energy=4;light.rotation_euler=(.83,-.53,.1);light.data.angle=.14;light.data.color=(1,.84,.60)
bpy.ops.object.camera_add(location=(-19,-3.5,2.12));cam=bpy.context.object;cam.rotation_euler=(Vector((2,6.7,6.4))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=25;sc.camera=cam
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.filepath=str(root/'Assets/Resources/SaltmereTitle.png');bpy.ops.render.render(write_still=True)
