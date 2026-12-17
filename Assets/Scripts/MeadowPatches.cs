using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Each instance is a half-metre swatch. Only nearby occupied cells are submitted.
public sealed class MeadowPatches:MonoBehaviour
{
    readonly Dictionary<Vector2Int,uint[]> tiles=new Dictionary<Vector2Int,uint[]>();
    readonly Plane[] planes=new Plane[6];
    readonly Matrix4x4[] batch=new Matrix4x4[1023];
    readonly Quaternion[] turns=new Quaternion[4];
    Camera eye;
    Mesh foliage;
    Material turf;
    static Mesh Patch(){
        var rng=new System.Random(2261);
        float Random01(){return (float)rng.NextDouble();}
        var points=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        for(int i=0;i<80;i++){
            Vector3 foot=new Vector3(((i%10)+Random01())*.05f-.25f,0,((i/10)+Random01())*.0625f-.25f);
            float a=6.283185f*Random01(),height=.047f+.074f*Random01(),shade=Random01();
            Vector3 axis=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 edge=axis*(.004f+Random01()*.0045f);
            Vector3 lean=Vector3.Cross(axis,Vector3.up)*(.016f+.058f*Random01());
            Vector3 mid=foot+Vector3.up*(height*.58f)+lean*.23f;
            int k=points.Count;
            points.Add(foot-edge);points.Add(foot+edge);
            points.Add(mid-edge*.62f);points.Add(mid+edge*.62f);
            points.Add(foot+Vector3.up*height+lean);
            for(int j=0;j<5;j++)uv.Add(new Vector2(j<2?0:j<4?.58f:1,shade));
            indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3,k+2,k+4,k+3});
        }
        var result=new Mesh{name="Curved turf"};
        result.SetVertices(points);result.SetUVs(0,uv);result.SetTriangles(indices,0);
        result.bounds=new Bounds(Vector3.zero,new Vector3(.74f,.38f,.74f));
        result.UploadMeshData(true);return result;
    }
    void Start(){
        var shader=Resources.Load<Shader>("Meadow");
        var asset=Resources.Load<TextAsset>("MeadowRoots");
        if(!SystemInfo.supportsInstancing||!asset||!shader||!shader.isSupported)return;
        turf=new Material(shader){enableInstancing=true};
        turf.mainTexture=Resources.Load<Texture2D>("SaltmereVisuals/Textures/SM_ParkTurf_BaseColor");
        foliage=Patch();
        for(int i=0;i<4;i++)turns[i]=Quaternion.Euler(0,90*i,0);
        var data=asset.bytes;
        for(int i=0;i+11<data.Length;i+=12){
            int x=Mathf.FloorToInt(System.BitConverter.ToSingle(data,i)*2);
            int z=Mathf.FloorToInt(System.BitConverter.ToSingle(data,i+8)*2);
            var key=new Vector2Int(x>>3,z>>3);
            if(!tiles.TryGetValue(key,out var rows)){
                rows=new uint[9];tiles.Add(key,rows);
                rows[8]=(uint)System.BitConverter.ToSingle(data,i+4);
            }
            rows[z&7]|=1u<<(x&7);
        }
        Resources.UnloadAsset(asset);
    }
    void Draw(int n){
        Graphics.DrawMeshInstanced(foliage,0,turf,batch,n,null,ShadowCastingMode.Off,true,0,eye,LightProbeUsage.Off);
    }
    void LateUpdate(){
        if(!turf)return;
        if(!eye)eye=Camera.main;
        if(!eye)return;
        Vector3 p=eye.transform.position,origin=transform.position;
        int x=Mathf.FloorToInt((p.x-origin.x)/4),z=Mathf.FloorToInt((p.z-origin.z)/4),n=0;
        GeometryUtility.CalculateFrustumPlanes(eye,planes);
        for(int i=x-4;i<=x+4;i++)for(int j=z-4;j<=z+4;j++){
            if(!tiles.TryGetValue(new Vector2Int(i,j),out var rows))continue;
            var centre=origin+new Vector3(i*4+2,rows[8],j*4+2);
            var bounds=new Bounds(centre,new Vector3(4.3f,.4f,4.3f));
            if(bounds.SqrDistance(p)>169||!GeometryUtility.TestPlanesAABB(planes,bounds))continue;
            for(int b=0;b<8;b++)for(int a=0;a<8;a++){
                if((rows[b]&(1u<<a))==0)continue;
                Vector3 root=centre+new Vector3(a*.5f-1.75f,-.031f,b*.5f-1.75f);
                if((root-p).sqrMagnitude>169)continue;
                int turn=unchecked((i*73+j*51+a*37+b*17+a*b*19)>>2)&3;
                float growth=.72f+.56f*Mathf.PerlinNoise(root.x*.37f,root.z*.37f);
                batch[n++]=Matrix4x4.TRS(root,turns[turn],new Vector3(1,growth,1));
                if(n==batch.Length){Draw(n);n=0;}
            }
        }
        if(n>0)Draw(n);
    }
    void OnDestroy(){if(foliage)Destroy(foliage);if(turf)Destroy(turf);}
}
