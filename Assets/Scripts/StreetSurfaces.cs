using System.Collections.Generic;
using UnityEngine;

public partial class HarbourWorld
{
    struct Paving {
        public Rect rect;
        public float level;
        public string material, tint;
        public int order;
    }
    readonly List<Paving> pendingPaving=new List<Paving>();
    // Partition horizontal street surfaces once, before static batching.
    // Keep the original height and UV phase even if a strip is cut repeatedly.
    static void Remainder(Rect a, Rect b,List<Rect> output){
        if(!a.Overlaps(b)){output.Add(a);return;}
        float l=Mathf.Max(a.xMin,b.xMin),r=Mathf.Min(a.xMax,b.xMax);
        float lo=Mathf.Max(a.yMin,b.yMin),hi=Mathf.Min(a.yMax,b.yMax);
        if(l>a.xMin)output.Add(Rect.MinMaxRect(a.xMin,a.yMin,l,a.yMax));
        if(r<a.xMax)output.Add(Rect.MinMaxRect(r,a.yMin,a.xMax,a.yMax));
        if(lo>a.yMin)output.Add(Rect.MinMaxRect(l,a.yMin,r,lo));
        if(hi<a.yMax)output.Add(Rect.MinMaxRect(l,hi,r,a.yMax));
    }
    public static bool CheckStreetCut(){
        // Promenade driveway, in city metres. Expected overlap is 4.4 by 3.9.
        var lower=new Rect(30,54.9f,15,7);
        var upper=new Rect(25.6f,58,8.8f,12);
        var rest=new List<Rect>();
        Remainder(lower,upper,rest);
        float area=0;
        for(int i=0;i<rest.Count;i++){
            if(rest[i].Overlaps(upper))return false;
            for(int j=0;j<i;j++)if(rest[i].Overlaps(rest[j]))return false;
            area+=rest[i].width*rest[i].height;
        }
        return Mathf.Abs(area-(105-4.4f*3.9f))<.001f;
    }
    void DoorPaths(){
        var root=Group("Entrance walks",City(0,0));
        foreach(var store in plan.Stores){
            float gap=9;
            foreach(var lane in plan.Lanes){
                if(lane.Pedestrian||Mathf.Abs(lane.Y-store.Y)>.15f||Mathf.Abs(lane.X-store.X)>lane.W*.5f)continue;
                float dist=(store.Z-lane.Z)*store.Facing-lane.D*.5f;
                if(dist>=0)gap=Mathf.Min(gap,dist);
            }
            foreach(var road in pendingPaving){
                if(road.material!="SM_Tar"||Mathf.Abs(road.level-store.Y)>.15f||
                    store.X<road.rect.xMin||store.X>road.rect.xMax)continue;
                float d=store.Facing>0?store.Z-road.rect.yMax:road.rect.yMin-store.Z;
                if(d>=0)gap=Mathf.Min(gap,d);
            }
            // Cover the entire frontage, including the edge under the window sill.
            if(gap<.1f)continue;
            gap=Mathf.Min(8.7f,gap+.22f);
            float z=store.Z-store.Facing*gap*.5f;
            Ground(root,store.X,z+store.Facing*.12f,store.Width+.32f,gap+.24f,store.Y+.045f,"E6D8C6","SM_Limestone");
        }
    }
    sealed class StreetBuffer {
        public readonly List<Vector3> verts=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<int> tri=new List<int>();
        public void Add(float x,float y,float z){
            verts.Add(new Vector3(x,y,z));uv.Add(new Vector2(x,z)*.25f);
        }
    }
    Material deckAsphalt;
    Material RoadDeck(){
        if(deckAsphalt)return deckAsphalt;
        Material asphalt=null;
        var shader=Resources.Load<Shader>("StreetTar");
        if(shader&&shader.isSupported){
            asphalt=new Material(shader);
            asphalt.mainTexture=TextureAsset("SM_Tar_BaseColor");
            asphalt.SetTexture("_BumpMap",TextureAsset("SM_Tar_Normal"));
        }
        deckAsphalt=asphalt?asphalt:SurfaceMat(Color.white,"SM_Tar",Vector3.one*3);
        return deckAsphalt;
    }
    void FinishPaving(){
        Material asphalt=RoadDeck();
        // One continuous subfloor. Clipped upper tiles at different elevations
        // otherwise expose the grass below at grazing camera angles.
        var baseMesh=new Mesh{name="Continuous downtown subfloor"};
        baseMesh.vertices=new[]{new Vector3(-83,.002f,-73),new Vector3(-83,.002f,73),new Vector3(83,.002f,73),new Vector3(83,.002f,-73)};
        baseMesh.uv=new[]{new Vector2(-83,-73)*.25f,new Vector2(-83,73)*.25f,new Vector2(83,73)*.25f,new Vector2(83,-73)*.25f};
        baseMesh.triangles=new[]{0,1,2,0,2,3};baseMesh.RecalculateNormals();baseMesh.RecalculateTangents();
        AddMesh(transform,"Stone bedding",City(0,0),baseMesh,SurfaceMat(Hex("E6D8C6"),"SM_Limestone",new Vector3(3,.01f,3)));
        for(int i=0;i<pendingPaving.Count;i++){
            var slab=pendingPaving[i];
            if(slab.material!="SM_Limestone")continue;
            slab.level=Mathf.Round(slab.level)+.045f;
            pendingPaving[i]=slab;
        }
        pendingPaving.Sort((a,b)=>a.level==b.level?b.order.CompareTo(a.order):b.level.CompareTo(a.level));
        var pieces=new List<Rect>();var scratch=new List<Rect>();
        var root=Group("Street surfaces",City(0,0));
        var grid=new Dictionary<Vector2Int,List<int>>();
        var seen=new int[pendingPaving.Count];
        var nearby=new List<int>();
        var tiles=new Dictionary<(Vector2Int,Material),StreetBuffer>();
        for(int i=0;i<pendingPaving.Count;i++){
            var entry=pendingPaving[i];
            pieces.Clear();pieces.Add(entry.rect);
            nearby.Clear();
            // Retain original clipping order for overlapping strips, including multi-cell roads.
            for(int x=Mathf.FloorToInt(entry.rect.xMin/12);x<=Mathf.FloorToInt(entry.rect.xMax/12);x++)
            for(int z=Mathf.FloorToInt(entry.rect.yMin/12);z<=Mathf.FloorToInt(entry.rect.yMax/12);z++){
                var cell=new Vector2Int(x,z);
                if(!grid.TryGetValue(cell,out var ids))grid[cell]=ids=new List<int>();
                foreach(int id in ids)if(seen[id]!=i+1){
                    seen[id]=i+1;
                    if(entry.rect.Overlaps(pendingPaving[id].rect))nearby.Add(id);
                }
                ids.Add(i);
            }
            nearby.Sort();
            for(int index=nearby.Count-1;index>=0&&pieces.Count>0;index--){
                int j=nearby[index];
                var other=pendingPaving[j];
                if(other.level-entry.level>.13f)break;
                if(!entry.rect.Overlaps(other.rect))continue;
                scratch.Clear();
                foreach(var piece in pieces)Remainder(piece,other.rect,scratch);
                var swap=pieces;pieces=scratch;scratch=swap;
            }
            if(pieces.Count==0)continue;
            var mat=entry.material=="SM_Tar"&&asphalt!=null?asphalt:SurfaceMat(Hex(entry.tint),entry.material,new Vector3(3,.01f,3));
            foreach(var p in pieces){
                var key=(new Vector2Int(Mathf.FloorToInt(p.center.x/48),Mathf.FloorToInt(p.center.y/48)),mat);
                if(!tiles.TryGetValue(key,out var buf))tiles[key]=buf=new StreetBuffer();
                int k=buf.verts.Count;
                buf.Add(p.xMin,entry.level,p.yMin);buf.Add(p.xMin,entry.level,p.yMax);
                buf.Add(p.xMax,entry.level,p.yMax);buf.Add(p.xMax,entry.level,p.yMin);
                buf.tri.Add(k);buf.tri.Add(k+1);buf.tri.Add(k+2);
                buf.tri.Add(k);buf.tri.Add(k+2);buf.tri.Add(k+3);
            }
        }
        foreach(var tile in tiles){
            var buf=tile.Value;
            var m=new Mesh{name="Street sector"};
            if(buf.verts.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(buf.verts);m.SetUVs(0,buf.uv);m.SetTriangles(buf.tri,0);
            m.RecalculateNormals();m.RecalculateTangents();m.UploadMeshData(true);
            AddMesh(root,"Paving",Vector3.zero,m,tile.Key.Item2);
            root.GetChild(root.childCount-1).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        pendingPaving.Clear();
    }
}
