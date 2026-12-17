using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class HarbourWorld
{
    struct DetailPlacement {
        public string asset;
        public Vector3 point,scale;
        public Quaternion rotation;
    }
    readonly List<DetailPlacement> details=new List<DetailPlacement>();
    void Detail(Transform parent,string asset,Vector3 position,Vector3 scale,float yaw=0){
        // Keep LOD meshes out of the flat, zone-wide static batches.
        details.Add(new DetailPlacement{asset=asset,point=parent.TransformPoint(position),
            scale=scale,rotation=parent.rotation*Quaternion.Euler(0,yaw,0)});
    }
    // Geometry built by ArtSource/architecture.py. Each asset has a shared pair of LOD meshes.
    sealed class CoastModel {public Mesh mesh; public Material[] mats;}
    readonly Dictionary<string,CoastModel> models=new Dictionary<string,CoastModel>();
    readonly List<Vector3> avenueTrees=new List<Vector3>();
    readonly Dictionary<int,Material> coastPalette=new Dictionary<int,Material>();
    static readonly string[] tones={"F7F1DC","2D444C","477782","B7694D","C29664","ABCEC9","467446","EAD3AC","315968","81AD59"};
    Material CoastMaterial(int id)
    {
        if(coastPalette.ContainsKey(id))return coastPalette[id];
        bool glass=id==2||id==5||id==8;
        var m=new Material(SurfaceMat(Hex(tones[id]),id==4?"SM_Veneer":id==7?"SM_Ashlar":id==0?"SM_Precast":id==3?"SM_Clinker":id==6?"SM_Render":null,new Vector3(3,3,3)));
        if(glass){
            m.shader=Resources.Load<Shader>("Facade");
            m.color=Hex(tones[id]);m.enableInstancing=true;
            return coastPalette[id]=m;
        }
        m.enableInstancing=true;
        m.SetFloat("_Glossiness",glass?.9f:id==4?.37f:.21f);
        m.SetFloat("_Metallic",glass?.26f:id==1?.35f:0);
        coastPalette[id]=m;
        return m;
    }
    readonly Dictionary<string,Material> finishCache=new Dictionary<string,Material>();
    Material DetailMaterial(string key,int id){
        if(key.StartsWith("Bay") && (id==3||id==9)){
            int variant=int.Parse(key.Substring(3,2))%4;
            string finish=id==3?(variant==0?"SM_Russet":variant==1?"SM_Peach":"SM_Clay"):
                (variant==0?"SM_Sage":variant==1?"SM_Shell":variant==2?"SM_Limewash":"SM_HarbourPlaster");
            if(!finishCache.TryGetValue(finish,out var plaster)){
                plaster=SurfaceMat(Color.white,finish,new Vector3(3,3,3));
                plaster.enableInstancing=true;
                finishCache.Add(finish,plaster);
            }
            return plaster;
        }
        string family=key.StartsWith("CaseHD")?"case":key.StartsWith("PortalHD")?"portal":key.StartsWith("LanternHD")?"lamp":"";
        if(family=="")return CoastMaterial(id);
        string tag=family+id;
        Material m;
        if(finishCache.TryGetValue(tag,out m))return m;
        bool bronze=(id==4&&family!="case")||id==7&&family=="case";
        bool light=id==0||id==7&&family=="portal";
        string color=bronze?"D3A059":light?"FFE5AE":id==4?"D1AE88":id==6?"94A35B":"302F30";
        m=new Material(SurfaceMat(Hex(color),id==4&&!bronze?"SM_Veneer":null,new Vector3(3,3,3)));
        m.SetFloat("_Metallic",bronze?.68f:id==1?.24f:0);
        m.SetFloat("_Glossiness",bronze?.7f:id==6?.12f:.36f);
        if(light){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Hex("FFDC91")*.89f);}
        m.enableInstancing=true;
        finishCache[tag]=m;
        return m;
    }
    CoastModel Model(string key)
    {
        if(models.ContainsKey(key))return models[key];
        var asset=Resources.Load<TextAsset>("Coast/"+key);
        if(!asset)throw new InvalidDataException("Missing Coast/"+key);
        try{return models[key]=UploadCoast(key,CoastGeometry.Decode(asset.bytes,tones.Length));}
        finally{Resources.UnloadAsset(asset);}
    }
    CoastModel UploadCoast(string key,CoastGeometry data)
    {
        bool tree=key.StartsWith("Oak")||key.StartsWith("PalmHD");
        var verts=data.vertices;var uv=data.uv;var panes=data.panes;var triangles=data.triangles;
        var mesh=new Mesh{name=key,indexFormat=verts.Count<65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetUVs(3,panes);
        var mats=new List<Material>();
        for(int i=0;i<triangles.Length;i++)if(triangles[i]!=null)mats.Add(tree?SurfaceMat(Hex(i==4?"EBC69E":i==6?"74A262":"B2CE80"),i==4?"SM_Bark":"SM_Canopy",new Vector3(4,4,4)):DetailMaterial(key,i));
        mesh.subMeshCount=mats.Count;
        int sub=0;
        foreach(var list in triangles)if(list!=null)mesh.SetTriangles(list,sub++,false);
        mesh.RecalculateNormals();
        if(key.StartsWith("Oak")){
            var sums=new Dictionary<Vector3,Vector3>();
            var normals=mesh.normals;
            for(int i=0;i<verts.Count;i++){
                Vector3 n;sums.TryGetValue(verts[i],out n);
                sums[verts[i]]=n+normals[i];
            }
            for(int i=0;i<verts.Count;i++){
                var sum=sums[verts[i]];
                if(sum.sqrMagnitude>.0001f && Vector3.Dot(normals[i],sum)>0)
                    normals[i]=sum.normalized;
            }
            mesh.normals=normals;
        }
        mesh.RecalculateTangents();mesh.RecalculateBounds();if(!key.StartsWith("Bay")||!key.EndsWith("Far"))mesh.UploadMeshData(true);
        return new CoastModel{mesh=mesh,mats=mats.ToArray()};
    }
    Transform CoastInstance(string name,Vector3 centre,float size=1)
    {
        var t=Group(name,centre);t.localScale=Vector3.one*size;
        var group=t.gameObject.AddComponent<LODGroup>();
        var lods=new LOD[2];
        for(int i=0;i<2;i++){
            var model=Model(name+(i==0?"":"Far"));
            var part=new GameObject(model.mesh.name);part.transform.SetParent(t,false);
            part.AddComponent<MeshFilter>().sharedMesh=model.mesh;
            var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterials=model.mats;
            float cutoff=name=="Oak"||name=="PalmHD"?.17f:.14f;
            lods[i]=new LOD(i==0?cutoff:.012f,new Renderer[]{renderer});
        }
        group.SetLODs(lods);group.RecalculateBounds();return t;
    }
    void MarinaModels()
    {
        foreach(var prop in details){
            Transform item=CoastInstance(prop.asset,prop.point);
            item.rotation=prop.rotation;
            item.localScale=prop.scale;
            TrackProp(item);
            if(prop.asset=="LanternHD")lanterns.Add(item.TransformPoint(new Vector3(0,4.35f,-.7f)));
        }
        details.Clear();
        var houses=new List<FacadeSite>();
        foreach(var parcel in plan.Lots){
            var key=FacadeKey(parcel);
            var root=Group(key,new Vector3(CityX+parcel.X,parcel.Y,parcel.Z));
            houses.Add(new FacadeSite{root=root,key=key});
            if(parcel.Type==29){
                root.position+=new Vector3(1.7f,0,.35f);
                root.localScale=new Vector3((parcel.W-4)/6,1,(parcel.D-1.6f)/8);
                continue;
            }
            root.localRotation=Quaternion.Euler(0,90*parcel.Front,0);
            root.localScale=parcel.Front%2==0?new Vector3(parcel.W/6,1,parcel.D/8):new Vector3(parcel.D/6,1,parcel.W/8);
        }
        PackSkyline(houses);
        foreach(var b in plan.Blocks)CoastInstance(b.Model,new Vector3(CityX+b.X,b.Y,b.Z));
        CoastInstance("Terrace",City(164,36)+Vector3.up*.20f);
        for(int i=0;i<avenueTrees.Count;i++)TrackProp(CoastInstance("Oak",avenueTrees[i],.8f+.1f*(i%4)));
    }
    void Arcade(Transform t,float x,float z)
    {
        Ground(t,x,z,15.8f,13.8f,.054f,"FFFFFF","SM_Tar");
        for(int side=-1;side<=1;side+=2){
            for(int i=-1;i<=1;i++)ShopObstacle(t,x+side*5.7f,2,z+i*5,.8f,4,.8f);
            // Keep the pillars clear of the parking bays.
            foreach(float offset in new[]{-4.45f,-.58f,.58f,4.45f})
                Ground(t,x+side*5.32f,z+offset,4.72f,.09f,.084f,"F7E5BC");
            for(int j=-1;j<=1;j+=2)Ground(t,x+side*7.68f,z+j*2.515f,.09f,3.8f,.084f,"F7E5BC");
            Box(t,x+side*3.1f,3.91f,z,.18f,.18f,11,"FFEDBD");
        }
        ShopObstacle(t,x,15,z,16,22,14);
    }
    public static readonly float[] DockX={-164,-8,8,164};
    public Transform Scooter(Transform rider)
    {
        var t=new GameObject("Marina scooter").transform;t.SetParent(rider,false);
        Box(t,0,-.04f,0,.32f,.08f,.96f,"256370");
        Box(t,0,.46f,.43f,.065f,1.08f,.065f,"E6AC4D");
        Box(t,0,1,.43f,.59f,.065f,.07f,"334450");
        foreach(int s in new[]{-1,1}){
            var wheel=Shape(t,PrimitiveType.Cylinder,new Vector3(0,-.012f,s*.51f),new Vector3(.218f,.037f,.218f),Hex("20333D"));
            wheel.transform.localRotation=Quaternion.Euler(0,0,90);
        }
        return t;
    }
}
