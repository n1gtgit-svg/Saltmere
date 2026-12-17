using UnityEngine;

// A one-third-rate planar reflection on the main camera only, independent of the map camera.
public sealed class MarinaWater : MonoBehaviour
{
    Camera mirror;
    RenderTexture buffer;
    Material water;
    public void Init(Material mat)
    {
        water=mat;
        mirror=new GameObject("Sea reflection").AddComponent<Camera>();
        mirror.transform.SetParent(transform,false);
        mirror.enabled=false;
        buffer=new RenderTexture(640,360,16,RenderTextureFormat.ARGB32);
        buffer.name="Bay reflection";
        water.SetTexture("_Reflection",buffer);
    }
    void LateUpdate()
    {
        var eye=Camera.main;
        if(!eye||!mirror||eye.transform.position.y<-.42f||Time.frameCount%(HarbourWorld.DetailLevel==0?8:HarbourWorld.DetailLevel==1?4:2)!=0)return;
        mirror.CopyFrom(eye);mirror.enabled=false;
        mirror.cullingMask=eye.cullingMask&~(1<<4);mirror.targetTexture=buffer;
        mirror.useOcclusionCulling=false;mirror.allowMSAA=false;mirror.allowHDR=false;
        mirror.farClipPlane=112;
        const float h=-.62f;
        var flip=Matrix4x4.identity;flip.m11=-1;flip.m13=2*h;
        mirror.transform.position=flip.MultiplyPoint(eye.transform.position);
        var view=eye.worldToCameraMatrix*flip;
        mirror.worldToCameraMatrix=view;
        var normal=view.MultiplyVector(Vector3.up).normalized;
        var plane=view.MultiplyPoint(new Vector3(0,h+.075f,0));
        mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,plane)));
        bool saved=GL.invertCulling;
        try{
            GL.invertCulling=!saved;mirror.Render();
            water.SetMatrix("_MirrorVP",GL.GetGPUProjectionMatrix(mirror.projectionMatrix,true)*view);
            water.SetFloat("_Ready",1);
        }finally{GL.invertCulling=saved;}
    }
    void OnDestroy(){
        if(buffer){buffer.Release();Destroy(buffer);}
        if(water)Destroy(water);
    }
}

public partial class HarbourWorld
{
    Material seaMaterial;
    public void SwimWake(Vector3 position,bool wet){
        if(seaMaterial)seaMaterial.SetVector("_Swimmer",new Vector4(position.x-CityX,position.z,wet?1:0,0));
    }
    void AddSea()
    {
        var root=Group("Tidal water",City(0,0));
        zoneRoots[root.gameObject]=CityZone;
        const int nx=300,nz=200;
        var v=new Vector3[(nx+1)*(nz+1)];var tri=new int[nx*nz*6];int t=0;
        for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
            int a=j*(nx+1)+i,b=a+nx+1;
            v[a]=new Vector3((i-nx/2)*8,-.62f,(j-nz/2)*10-120);
            if(i==nx||j==nz)continue;
            tri[t++]=a;tri[t++]=b;tri[t++]=a+1;tri[t++]=a+1;tri[t++]=b;tri[t++]=b+1;
        }
        var mesh=new Mesh{name="Sea",vertices=v,triangles=tri};
        mesh.bounds=new Bounds(new Vector3(0,0,-120),new Vector3(2400,4,2000));
        var mat=new Material(Resources.Load<Shader>("BaySea"));
        seaMaterial=mat;
        mat.SetTexture("_Distance",TextureAsset("SM_Tide"));
        mat.SetTexture("_Ripples",TextureAsset("SM_Swell_Normal"));
        root.gameObject.layer=4;
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        root.gameObject.AddComponent<MarinaWater>().Init(mat);
    }
}
