using System.Collections.Generic;
using UnityEngine;
public partial class HarbourWorld
{
    // Bend two leaf edges and a central vein independently along each blade.
    readonly Dictionary<bool,Mesh> petals=new Dictionary<bool,Mesh>();
    Mesh Rosette(bool green){
        if(petals.TryGetValue(green,out var saved))return saved;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        int count=green?7:22;
        for(int i=0;i<count;i++){
            float a=i*2.399963f;
            Vector3 axis=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 across=Vector3.Cross(axis,Vector3.up);
            float layer=(float)i/count;
            for(int j=0;j<=6;j++){
                float f=j/6f;
                float length=green?.165f:.104f-.048f*layer;
                float h=green?-.055f-i*.031f+.105f*f-.066f*f*f:.015f*f+.046f*f*f+layer*.072f*f;
                float width=.002f+Mathf.Sin(f*Mathf.PI)*(green?.031f:.038f);
                for(int s=-1;s<=1;s++){
                    vertices.Add(axis*(f*length)+Vector3.up*(h+Mathf.Abs(s)*width*.36f)+across*width*s);
                    uv.Add(new Vector2((s+1)*.5f,f));
                    if(j==0||s==-1)continue;
                    int k=vertices.Count-1;
                    tri.AddRange(new[]{k-4,k-1,k,k-4,k,k-3,k,k-1,k-4,k-3,k,k-4});
                }
            }
        }
        // Split reverse faces to keep the back normals independent.
        int n=vertices.Count;
        vertices.AddRange(vertices.ToArray());uv.AddRange(uv.ToArray());
        for(int i=0;i<tri.Count;i++)if(i%12>=6)tri[i]+=n;
        var mesh=new Mesh{name=green?"Foliage":"Garden rose"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        return petals[green]=mesh;
    }
    void Blossom(Transform t,float x,float y,float z,float height,int index){
        float scale=Mathf.Clamp(height/.48f,.55f,1.28f);
        string col=new[]{"F7998D","F7D686","F4D6CA","DE6185","DFADFF"}[Mathf.Abs(index)%5];
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,y+height/2,z),new Vector3(.012f,height/2,.012f),Hex("45744B"));
        var bud=new GameObject("Bloom").transform;bud.SetParent(t,false);
        bud.localPosition=new Vector3(x,y+height,z);bud.localRotation=Quaternion.Euler(13,index*73,12);bud.localScale=Vector3.one*scale;
        AddMesh(bud,"Petals",Vector3.zero,Rosette(false),SurfaceMat(Hex(col),"SM_Canvas",Vector3.one));
        AddMesh(bud,"Leaves",Vector3.zero,Rosette(true),SurfaceMat(Hex("59844A"),"SM_Canopy",Vector3.one));
        Shape(bud,PrimitiveType.Sphere,Vector3.up*.034f,new Vector3(.048f,.041f,.048f),Hex("E9AD38"));
    }
    bool Junction(Parcel road,float x,float z,float margin){
        foreach(var b in plan.Lanes){
            if(b.Pedestrian||b==road||b.Y!=road.Y)continue;
            if(Mathf.Abs(x-b.X)<b.W/2+margin&&Mathf.Abs(z-b.Z)<b.D/2+margin)return true;
        }
        return false;
    }
    void DressLane(Transform t,Parcel lane,bool rounded){
        bool horizontal=lane.W>lane.D;
        float len=Mathf.Max(lane.W,lane.D),width=Mathf.Min(lane.W,lane.D);
        float y=lane.Y+(horizontal?.052f:.055f);
        if(!rounded)Ground(t,lane.X,lane.Z,lane.W,lane.D,y,"FFFFFF","SM_Tar");
        if(width<4)return;
        Vector2 along=horizontal?Vector2.right:Vector2.up,side=new Vector2(-along.y,along.x);
        Vector2 start=new Vector2(lane.X,lane.Z)-along*(len/2);
        for(int s=-1;s<=1;s+=2){
            Vector2 walk=start+along*(len/2)+side*s*(width*.5f+.91f);
            if(!rounded)Ground(t,walk.x,walk.y,horizontal?len:1.82f,horizontal?1.82f:len,y-.011f,"F5E9D1","SM_Limestone");
            var curb=walk-side*s*.815f;
            if(!rounded)Ground(t,curb.x,curb.y,horizontal?len:.19f,horizontal?.19f:len,y-.006f,"CEBDA4","SM_Pavement");
            for(float q=4;q<len-3.99f;q+=4){
                var edge=start+along*q+side*s*(width*.5f-.25f);
                if(Junction(lane,edge.x,edge.y,2.1f))continue;
                Paint(t,edge.x,edge.y,horizontal?4:.083f,horizontal?.083f:4,y+.014f,"E7E1CC");
                bool entrance=false;
                foreach(var link in plan.Walks)
                    if(Mathf.Abs(edge.x-link.X)<link.W/2+1.6f&&Mathf.Abs(edge.y-link.Z)<link.D/2+1.6f){entrance=true;break;}
                foreach(var link in plan.Links)if(Mathf.Abs(edge.x-link.X)<link.W/2+2&&Mathf.Abs(edge.y-link.Z)<link.D/2+2){entrance=true;break;}
                if(entrance)continue;
                if(q%24==12&&width>=6){
                    var drain=edge+side*s*.12f;
                    Paint(t,drain.x,drain.y,horizontal?.65f:.17f,horizontal?.17f:.65f,y+.016f,"414649");
                    for(int n=-2;n<=2;n++){
                        var bar=drain+along*(n*.115f);
                        Paint(t,bar.x,bar.y,horizontal?.038f:.17f,horizontal?.17f:.038f,y+.018f,"888989");
                    }
                }
                if(q%28==12&&width>=6){
                    var light=edge+side*s*1.72f;
                    if(OnStreet(t,light.x,light.y,.32f,lane.Y))continue;
                    Detail(t,"LanternHD",new Vector3(light.x,y,light.y),Vector3.one,horizontal?(s>0?0:180):(s>0?270:90));
                }
            }
        }
        if(width<5)return;
        for(float q=4;q<len-3;q+=6){
            var p=start+along*q;
            if(!Junction(lane,p.x,p.y,2))
                Paint(t,p.x,p.y,horizontal?2.45f:.12f,horizontal?.12f:2.45f,y+.014f,"FFE2A0");
        }
        if(width<6||len<26)return;
        foreach(var b in plan.Lanes){
            if(b.Pedestrian||b.Y!=lane.Y||(b.W>b.D)==horizontal||Mathf.Min(b.W,b.D)<6)continue;
            var center=new Vector2(b.X,b.Z);
            var delta=center-start;
            float q=Vector2.Dot(delta,along);
            if(q<0||q>len||Mathf.Abs(Vector2.Dot(delta,side))>Mathf.Max(b.W,b.D)*.5f)continue;
            float at=q+Mathf.Min(b.W,b.D)*.5f+2.2f;
            if(at>len-2)continue;
            for(int j=-3;j<=3;j++){
                var stripe=start+along*at+side*j*.74f;
                Paint(t,stripe.x,stripe.y,horizontal?2.2f:.39f,horizontal?.39f:2.2f,y+.021f,"F8F3DE");
            }
        }
    }
}

public partial class HarbourWorld
{
    // One bilinear field shared by a whole island. Each visible 8 m tile costs two triangles.
    bool RoundedStreets(Transform t,int height,int cx,int cz,int extent){
        var asset=Resources.Load<TextAsset>("Streets"+height);
        var shader=Resources.Load<Shader>("StreetCurve");
        int size=extent*6;
        if(!asset||!shader||!shader.isSupported||SystemInfo.maxTextureSize<size||!SystemInfo.SupportsTextureFormat(TextureFormat.R8))return false;
        var bytes=asset.bytes;
        var data=new byte[size*size];
        for(int i=0;i<data.Length;i++)data[i]=255;
        var chunks=new Dictionary<Vector2Int,StreetBuffer>();
        for(int at=0;at<bytes.Length;at+=2502){
            int ix=bytes[at]*48,iz=bytes[at+1]*48;
            int lo=ix==0?0:-1,hi=ix+48==size?48:49;
            for(int j=-1;j<=48;j++){
                if(iz+j<0||iz+j>=size)continue;
                System.Buffer.BlockCopy(bytes,at+2+(j+1)*50+1+lo,data,(iz+j)*size+ix+lo,hi-lo);
            }
            var key=new Vector2Int(ix/288,iz/288);
            if(!chunks.TryGetValue(key,out var b))chunks[key]=b=new StreetBuffer();
            int k=b.verts.Count;
            for(int j=0;j<4;j++){
                int x=ix+(j>=2?48:0),z=iz+(j==1||j==2?48:0);
                b.verts.Add(new Vector3(cx-extent/2+x/6f,height+.071f,cz-extent/2+z/6f));
                b.uv.Add(new Vector2(x,z)/size);
            }
            b.tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        roadFields[height]=(data,size,cx,cz);
        // Keep only a one-bit surface mask after generating the road meshes.
        var mask=new System.Collections.BitArray(data.Length);
        for(int i=0;i<data.Length;i++)mask[i]=data[i]<201;
        driveMasks[height]=(mask,size,cx,cz);
        var field=new Texture2D(size,size,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        field.LoadRawTextureData(data);field.Apply(false,true);
        Resources.UnloadAsset(asset);
        var mat=new Material(shader);
        mat.SetTexture("_Edge",field);mat.SetTexture("_Stone",TextureAsset("SM_Limestone_BaseColor"));
        mat.SetColor("_PavingTint",Color.Lerp(Hex("E6D8C6"),Color.white,.30f));
        mat.mainTexture=TextureAsset("SM_Tar_BaseColor");mat.SetTexture("_BumpMap",TextureAsset("SM_Tar_Normal"));
        foreach(var b in chunks.Values){
            var m=new Mesh{name="Street curves"};
            m.SetVertices(b.verts);m.SetUVs(0,b.uv);m.SetTriangles(b.tri,0);
            m.RecalculateNormals();m.RecalculateTangents();m.UploadMeshData(true);
            AddMesh(t,"Curve",Vector3.zero,m,mat);
            t.GetChild(t.childCount-1).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return true;
    }
}

public partial class HarbourWorld
{
    readonly Dictionary<int,(byte[] data,int size,int x,int z)> roadFields=new Dictionary<int,(byte[],int,int,int)>();
    readonly Dictionary<int,(System.Collections.BitArray bits,int size,int x,int z)> driveMasks=
        new Dictionary<int,(System.Collections.BitArray,int,int,int)>();
    public float TyreHeight(Vector3 wheel){
        float x=wheel.x-CityX,z=wheel.z;
        float floor=PavementHeight(x,z);
        int h=Mathf.RoundToInt(floor);
        // Bridges, garage and pier already return the visible surface height.
        if(Mathf.Abs(floor-h)>.0005f)return floor;
        if(driveMasks.TryGetValue(h,out var f)){
            int u=Mathf.FloorToInt((x-f.x)*6+f.size/2),v=Mathf.FloorToInt((z-f.z)*6+f.size/2);
            if(u>=0&&v>=0&&u<f.size&&v<f.size&&f.bits[v*f.size+u]){
                float rise=0;
                foreach(var c in humps)
                    if(Mathf.Abs(x-c.x)<3.6f&&Mathf.Abs(z-c.z)<1.97f)rise=SwellHeight(x,z);
                return h+Mathf.Max(.071f,.043f+rise);
            }
        }
        if(h==0&&Mathf.Abs(x)<83&&Mathf.Abs(z)<73)return .045f;
        return floor;
    }
    float Curb(float x,float z,int h){
        if(!roadFields.TryGetValue(h,out var f))return 100;
        int i=Mathf.FloorToInt((x-f.x)*6+f.size/2),j=Mathf.FloorToInt((z-f.z)*6+f.size/2);
        return i<0||j<0||i>=f.size||j>=f.size?100:(f.data[j*f.size+i]-128)*.025f;
    }
    bool OnStreet(Transform t,float x,float z,float radius,float y=0){
        var v=t.TransformPoint(new Vector3(x,y,z));
        return Curb(v.x-CityX,v.z,Mathf.RoundToInt(v.y))<radius+.12f;
    }
    // Reject a stripe when any corner would touch the curved kerb.
    struct Stripe { public Transform t; public float x,z,w,d,y; public string color; }
    readonly List<Stripe> stripes=new List<Stripe>();
    void Paint(Transform t,float x,float z,float w,float d,float y,string color){
        stripes.Add(new Stripe{t=t,x=x,z=z,w=w,d=d,y=y,color=color});
    }
    void FinishStripes(){
        pendingPaving.RemoveAll(r=>r.material=="SM_Tar"&&roadFields.ContainsKey(Mathf.RoundToInt(r.level))&&r.level-Mathf.Round(r.level)<.076f);
        foreach(var a in stripes){
            int h=Mathf.RoundToInt(a.y);
            bool ok=true;
            if(roadFields.ContainsKey(h)){
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    if(Curb(a.x+i*a.w*.5f,a.z+j*a.d*.5f,h)>-.09f)ok=false;
            }
            if(ok)Ground(a.t,a.x,a.z,a.w,a.d,h+.079f+Mathf.Max(0,a.y-h-.066f)*.61f,a.color);
        }
        stripes.Clear();
    }
    void CrossingSign(Transform t,float x,float z,int side){
        if(OnStreet(t,x,z,.22f))return;
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.43f,z),new Vector3(.075f,1.4f,.075f),Hex("596869"));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,.124f,z),new Vector3(.19f,.104f,.19f),Hex("475355"));
        Box(t,x,2.52f,z,.084f,.736f,.736f,Ivory);
        for(int s=-1;s<=1;s+=2){
            float a=x+.047f*s;
            Box(t,a,2.52f,z,.015f,.668f,.668f,"266097");
            for(int j=-2;j<=2;j++)Box(t,a+s*.01f,2.30f,z+j*.106f,.009f,.045f,.068f,Ivory);
            float px=a+s*.016f;
            Shape(t,PrimitiveType.Sphere,new Vector3(px,2.703f,z-.033f),new Vector3(.021f,.078f,.078f),Hex(Ivory));
            var hip=new Vector3(px,2.48f,z+.015f);
            Beam(t,hip,new Vector3(px,2.665f,z-.025f),.018f,.061f,Ivory);
            for(int j=-1;j<=1;j+=2){
                Beam(t,hip,new Vector3(px,2.352f,z+j*.097f),.017f,.037f,Ivory);
                Beam(t,new Vector3(px,2.61f,z),new Vector3(px,2.52f,z+j*.14f),.017f,.032f,Ivory);
            }
        }
    }
}
