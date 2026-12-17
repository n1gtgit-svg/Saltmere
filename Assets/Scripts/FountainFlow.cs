using UnityEngine;
using UnityEngine.Rendering;

// Eight continuous jets and ballistic spray in a single dynamic mesh.
public sealed class FountainFlow:MonoBehaviour
{
    const int Jets=8,Steps=32,Sides=6,Drops=20;
    const int Tube=(Steps+1)*Sides,Stride=Tube+Drops*4;
    readonly Vector3[] points=new Vector3[Stride*Jets];
    readonly Vector2[] uv=new Vector2[Stride*Jets];
    Mesh mesh;
    Material water;
    MeshRenderer surface;
    void Start(){
        water=new Material(Resources.Load<Shader>("StreamFlow"));
        mesh=new Mesh{name="Fountain streams"};mesh.MarkDynamic();
        var faces=new int[Jets*(Steps*Sides*6+Drops*12)];
        int f=0;
        for(int i=0;i<Jets;i++){
            int first=i*Stride;
            for(int j=0;j<=Steps;j++)for(int k=0;k<Sides;k++){
                int a=first+j*Sides+k,b=first+j*Sides+(k+1)%Sides;
                uv[a]=new Vector2(j/(float)Steps,k/(float)Sides);
                if(j==Steps)continue;
                faces[f++]=a;faces[f++]=b;faces[f++]=a+Sides;
                faces[f++]=b;faces[f++]=b+Sides;faces[f++]=a+Sides;
            }
            for(int k=0;k<Drops;k++){
                int a=first+Tube+k*4;
                for(int j=0;j<4;j++)uv[a+j]=new Vector2(2,1);
                foreach(int offset in new[]{0,1,2,0,2,3,0,3,1,1,3,2})faces[f++]=a+offset;
            }
        }
        mesh.vertices=points;mesh.uv=uv;mesh.triangles=faces;
        mesh.bounds=new Bounds(Vector3.up,new Vector3(4.5f,4,4.5f));
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        surface=gameObject.AddComponent<MeshRenderer>();surface.sharedMaterial=water;
        surface.shadowCastingMode=ShadowCastingMode.Off;
        Animate(0);
    }
    void Update(){
        if(surface.isVisible)Animate(Time.time);
    }
    void Animate(float time){
        for(int i=0;i<Jets;i++){
            var dir=Quaternion.Euler(0,i*45,0)*Vector3.forward;
            var side=Vector3.Cross(Vector3.up,dir);
            float lift=3.08f+.32f*Mathf.Sin(time*1.72f+i*.78f);
            for(int j=0;j<=Steps;j++){
                float u=j/(float)Steps;
                Vector3 center=dir*(.12f+1.43f*u)+Vector3.up*(1.105f+u*(lift-(lift+.77f)*u));
                Vector3 across=Vector3.Cross(side,dir*1.43f+Vector3.up*(lift-2*u*(lift+.77f))).normalized;
                float r=.029f-.013f*u+.003f*Mathf.Sin(51*u-time*20+i);
                for(int k=0;k<Sides;k++){
                    float a=k*Mathf.PI*2/Sides;
                    points[i*Stride+j*Sides+k]=center+r*(Mathf.Sin(a)*across+Mathf.Cos(a)*side);
                }
            }
            for(int k=0;k<Drops;k++){
                int m=i*Stride+Tube+k*4;
                float t=Mathf.Repeat(time*(2.2f+.17f*(k%6))+k*.618f+i*.24f,1);
                Vector3 p=dir*1.55f+Vector3.up*(.345f+(.33f+.07f*(k%7))*t*(1-t))
                    +t*(side*Mathf.Cos(k*2.4f)+dir*Mathf.Sin(k*2.4f))*.23f;
                points[m]=p+Vector3.up*.03f;points[m+1]=p+dir*.014f;
                points[m+2]=p+side*.013f;points[m+3]=p-(side+dir)*.012f;
            }
        }
        mesh.vertices=points;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(water)Destroy(water);}
}
