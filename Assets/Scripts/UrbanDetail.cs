using System.Collections.Generic;
using UnityEngine;

public partial class HarbourWorld
{
    // Shared meshes; the existing static batcher groups these by material and zone.
    readonly Dictionary<string,Mesh> streetMeshes=new Dictionary<string,Mesh>();
    readonly Dictionary<string,Material> streetMaterials=new Dictionary<string,Material>();
    Material StreetMaterial(string name,string color,float metal,float smooth,string texture=null)
    {
        Material m;
        if(!streetMaterials.TryGetValue(name,out m)){
            m=new Material(SurfaceMat(Hex(color),texture,new Vector3(3,3,3)));
            m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",smooth);
            m.enableInstancing=true;streetMaterials[name]=m;
        }
        return m;
    }
    Mesh StreetMesh(string name,System.Func<Mesh> factory)
    {
        Mesh m;if(!streetMeshes.TryGetValue(name,out m)){m=factory();m.name=name;streetMeshes.Add(name,m);}return m;
    }
    static Mesh DetailMesh(List<Vector3> v,List<Vector2> uv,List<int> tri)
    {
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
    }
    // Revolve a profile in (radius, height) space. Include inner surfaces for hollow pots.
    static Mesh Revolve(Vector2[] profile,int sides=32)
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int j=0;j<profile.Length;j++)for(int i=0;i<=sides;i++){
            float a=2*Mathf.PI*i/sides;v.Add(new Vector3(profile[j].x*Mathf.Cos(a),profile[j].y,profile[j].x*Mathf.Sin(a)));uv.Add(new Vector2(i/(float)sides,profile[j].y));
            if(j==profile.Length-1||i==sides)continue;
            int k=j*(sides+1)+i,l=k+sides+1;tr.AddRange(new[]{k,l,k+1,k+1,l,l+1});
        }
        return DetailMesh(v,uv,tr);
    }
    // Rounded cross section and a continuous path: no intersecting cylinders at elbows.
    static Mesh Pipe(Vector3[] path,float radius,int sides=16)
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();float dist=0;
        for(int j=0;j<path.Length;j++){
            if(j>0)dist+=Vector3.Distance(path[j-1],path[j]);
            Vector3 tangent=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
            Vector3 u=Vector3.Cross(tangent,Vector3.right).normalized;if(u.sqrMagnitude<.1f)u=Vector3.Cross(tangent,Vector3.forward).normalized;
            Vector3 w=Vector3.Cross(u,tangent);
            for(int i=0;i<=sides;i++){
                float a=2*Mathf.PI*i/sides;v.Add(path[j]+radius*(u*Mathf.Cos(a)+w*Mathf.Sin(a)));uv.Add(new Vector2(i/(float)sides,dist));
                if(j==path.Length-1||i==sides)continue;
                int k=j*(sides+1)+i,l=k+sides+1;tr.AddRange(new[]{k,l,k+1,k+1,l,l+1});
            }
        }
        return DetailMesh(v,uv,tr);
    }
    // Bevelled slats, modelled in metres (rounded in the seat's cross section).
    static Mesh Slat(float length,float height,float depth,float radius)
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        const int steps=4;int ring=4*(steps+1);
        for(int end=0;end<2;end++)for(int c=0;c<4;c++)for(int k=0;k<=steps;k++){
            float a=(c+k/(float)steps)*Mathf.PI*.5f;
            float cy=(c==0||c==3?1:-1)*(height*.5f-radius),cz=(c<2?1:-1)*(depth*.5f-radius);
            v.Add(new Vector3((end-.5f)*length,cy+Mathf.Cos(a)*radius,cz+Mathf.Sin(a)*radius));uv.Add(new Vector2(end*length,(c*(steps+1)+k)/(float)ring));
        }
        for(int i=0;i<ring;i++){int j=(i+1)%ring;tr.AddRange(new[]{i,j,i+ring,j,j+ring,i+ring});}
        int a0=v.Count;v.Add(new Vector3(-length*.5f,0,0));uv.Add(Vector2.zero);
        int a1=v.Count;v.Add(new Vector3(length*.5f,0,0));uv.Add(Vector2.one);
        for(int i=0;i<ring;i++){int j=(i+1)%ring;tr.AddRange(new[]{a0,j,i,a1,i+ring,j+ring});}
        return DetailMesh(v,uv,tr);
    }
    void DetailPart(Transform root,string name,Vector3 at,Mesh mesh,Material mat,Quaternion rotation,Vector3 scale)
    {
        var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.localPosition=at;g.transform.localRotation=rotation;g.transform.localScale=scale;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    Transform DetailRoot(Transform parent,string name,float x,float y,float z,int side,float scale=1)
    {
        var root=new GameObject(name).transform;root.SetParent(parent,false);root.localPosition=new Vector3(x,y,z);root.localRotation=Quaternion.Euler(0,side<0?180:0,0);root.localScale=Vector3.one*scale;return root;
    }
    void UrbanLamp(Transform parent,float x,float z,int side,float baseY)
    {
        var t=DetailRoot(parent,"Coastal street lamp",x,baseY,z,side);
        var metal=StreetMaterial("lamp","596970",.72f,.42f);
        var pole=StreetMesh("Tapered lamp post",()=>Revolve(new[]{new Vector2(0,0),new Vector2(.16f,0),new Vector2(.16f,.12f),new Vector2(.105f,.18f),new Vector2(.085f,.8f),new Vector2(.054f,4.35f),new Vector2(0,4.35f)}));
        DetailPart(t,"Cast metal base and pole",Vector3.zero,pole,metal,Quaternion.identity,Vector3.one);
        var arm=StreetMesh("Curved lamp arm",()=>Pipe(new[]{new Vector3(0,4.25f,0),new Vector3(0,4.43f,-.04f),new Vector3(0,4.58f,-.15f),new Vector3(0,4.68f,-.30f),new Vector3(0,4.72f,-.50f),new Vector3(0,4.72f,-.83f)},.055f));
        DetailPart(t,"Gooseneck",Vector3.zero,arm,metal,Quaternion.identity,Vector3.one);
        var hood=StreetMesh("Lamp hood",()=>Slat(.32f,.14f,.48f,.05f));
        DetailPart(t,"Rounded housing",new Vector3(0,4.69f,-.87f),hood,metal,Quaternion.identity,Vector3.one);
        var lens=StreetMaterial("lamp lens","FFF5DA",0,.64f);lens.EnableKeyword("_EMISSION");lens.SetColor("_EmissionColor",Hex("FFF2D7")*.18f);
        DetailPart(t,"Inset frosted lens",new Vector3(0,4.625f,-.87f),hood,lens,Quaternion.identity,new Vector3(.82f,.16f,.83f));
    }
    void UrbanBench(Transform parent,float x,float z,int side)
    {
        var t=DetailRoot(parent,"Teak promenade bench",x,0,z,side);
        var metal=StreetMaterial("bench frame","414C50",.65f,.34f);
        var wood=StreetMaterial("bench teak","BF9567",0,.32f,"SM_Wood");
        var slat=StreetMesh("Rounded teak slat",()=>Slat(1.95f,.065f,.092f,.02f));
        for(int j=0;j<6;j++)DetailPart(t,"Seat slat",new Vector3(0,.45f,-.25f+j*.10f),slat,wood,Quaternion.identity,Vector3.one);
        for(int j=0;j<4;j++)DetailPart(t,"Back slat",new Vector3(0,.56f+j*.112f,.25f+j*.016f),slat,wood,Quaternion.Euler(85,0,0),Vector3.one);
        var foot=StreetMesh("Bench frame",()=>Pipe(new[]{new Vector3(0,.04f,-.22f),new Vector3(0,.39f,-.22f),new Vector3(0,.405f,.20f),new Vector3(0,.16f,.27f),new Vector3(0,.04f,.27f)},.037f));
        var back=StreetMesh("Bench back support",()=>Pipe(new[]{new Vector3(0,.4f,.20f),new Vector3(0,.58f,.26f),new Vector3(0,.91f,.31f)},.032f));
        for(int k=-1;k<=1;k+=2){DetailPart(t,"Cast frame",new Vector3(k*.78f,0,0),foot,metal,Quaternion.identity,Vector3.one);DetailPart(t,"Backrest bracket",new Vector3(k*.78f,0,0),back,metal,Quaternion.identity,Vector3.one);}
    }
    static Mesh Foliage()
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int i=0;i<34;i++){
            float a=i*2.399963f,len=.32f+.25f*Mathf.Abs(Mathf.Sin(i*3.13f));Vector3 d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),across=new Vector3(-d.z,0,d.x);
            Vector3 origin=d*(.04f+.10f*(i%3));float height=.30f+.27f*Mathf.Abs(Mathf.Cos(i*2.1f));int first=v.Count;
            for(int j=0;j<=5;j++){
                float u=j/5f,w=.078f*Mathf.Sin(Mathf.PI*u);Vector3 mid=origin+d*(len*u)+Vector3.up*(Mathf.Sin(u*1.9f)*height);
                v.Add(mid-across*w);v.Add(mid+Vector3.up*(w*.36f));v.Add(mid+across*w);uv.Add(new Vector2(0,u));uv.Add(new Vector2(.5f,u));uv.Add(new Vector2(1,u));
                if(j<5)for(int k=0;k<2;k++){int p=first+j*3+k;tr.AddRange(new[]{p,p+3,p+1,p+1,p+3,p+4});}
            }
        }
        int n=v.Count,m=tr.Count;v.AddRange(v.ToArray());uv.AddRange(uv.ToArray());for(int i=0;i<m;i+=3)tr.AddRange(new[]{tr[i]+n,tr[i+2]+n,tr[i+1]+n});
        return DetailMesh(v,uv,tr);
    }
    void UrbanPlanter(Transform parent,float x,float z,float scale)
    {
        var t=DetailRoot(parent,"Stone planter with foliage",x,0,z,1,scale);
        var stone=StreetMaterial("pot","C4B5A0",0,.24f,"SM_Render");
        var pot=StreetMesh("Hollow stone planter",()=>Revolve(new[]{new Vector2(0,.03f),new Vector2(.48f,.03f),new Vector2(.51f,.08f),new Vector2(.63f,.50f),new Vector2(.67f,.54f),new Vector2(.67f,.59f),new Vector2(.57f,.59f),new Vector2(.55f,.49f),new Vector2(.42f,.13f),new Vector2(0,.13f)}));
        DetailPart(t,"Stone vessel",Vector3.zero,pot,stone,Quaternion.identity,new Vector3(1.08f,1,.90f));
        var soil=StreetMesh("Soil disk",()=>Revolve(new[]{new Vector2(0,.48f),new Vector2(.54f,.48f),new Vector2(.54f,.50f),new Vector2(0,.50f)}));
        DetailPart(t,"Soil",Vector3.zero,soil,StreetMaterial("soil","66503B",0,.04f,"New_T_Dirt"),Quaternion.identity,new Vector3(1.08f,1,.90f));
        var leaves=StreetMesh("Individual curved leaves",Foliage);
        DetailPart(t,"Foliage",new Vector3(0,.50f,0),leaves,StreetMaterial("plant","739858",0,.28f,"SM_LeafDetail"),Quaternion.Euler(0,x*31,0),Vector3.one);
    }
}
