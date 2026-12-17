using UnityEngine;
public sealed class BayRental : MonoBehaviour
{
    public readonly Transform[] wheels=new Transform[4];
    public Transform body;
    public float pitch,bank;
    public float FollowRoad(HarbourWorld world,Citizen car,Vector3 centre){
        if(car.Lift>.001f||Mathf.Abs(car.Pitch)>.1f){
            pitch=car.Pitch;bank=0;
            float target=HarbourWorld.PavementHeight(centre.x-HarbourWorld.CityX,centre.z)+.047f+car.Lift;
            return Mathf.Abs(target-centre.y)>4?target:Mathf.Lerp(centre.y,target,1-Mathf.Exp(-19*Time.deltaTime));
        }
        Vector3 along=transform.forward*1.148f,side=transform.right*.766f;
        float fl=world.TyreHeight(centre+along-side),fr=world.TyreHeight(centre+along+side);
        float rl=world.TyreHeight(centre-along-side),rr=world.TyreHeight(centre-along+side);
        pitch=Mathf.Clamp(Mathf.Atan2((fl+fr-rl-rr)*.5f,2.296f)*Mathf.Rad2Deg,-18,18);
        bank=Mathf.Clamp(Mathf.Atan2((fr+rr-fl-rl)*.5f,1.532f)*Mathf.Rad2Deg,-10,10);
        return (fl+fr+rl+rr)*.25f;
    }
    void OnDestroy(){
        if(shellMesh)Destroy(shellMesh);
    }
    public Mesh shellMesh;
    Vector3 previous;
    void OnEnable(){previous=transform.position;}
    void LateUpdate(){
        float delta=Vector3.Dot(transform.position-previous,transform.forward);
        previous=transform.position;
        body.localRotation=Quaternion.Slerp(body.localRotation,Quaternion.Euler(-pitch,0,bank),1-Mathf.Exp(-16*Time.deltaTime));
        foreach(var wheel in wheels)wheel.Rotate(Vector3.right,delta*Mathf.Rad2Deg/.32f,Space.Self);
    }
}
public partial class HarbourWorld
{
    public BayRental Hatchback(Transform actor,string paint="247389"){
        var car=new GameObject("Bay rental").transform;
        car.SetParent(actor,false);
        var shell=new GameObject("Chassis").transform;shell.SetParent(car,false);
        const string trim="243038";
        Box(shell,0,.535f,0,1.66f,.42f,3.54f,paint);
        Box(shell,0,.785f,.13f,1.62f,.22f,3.17f,paint);
        Box(shell,0,.885f,1.16f,1.56f,.117f,.94f,paint).transform.localRotation=Quaternion.Euler(6,0,0);
        // A single closed greenhouse. All four window faces meet at the same corners.
        var lower=new[]{new Vector3(-.78f,.866f,1.087f),new Vector3(.78f,.866f,1.087f),
            new Vector3(.78f,.866f,-1.428f),new Vector3(-.78f,.866f,-1.428f)};
        var upper=new[]{new Vector3(-.688f,1.411f,.615f),new Vector3(.688f,1.411f,.615f),
            new Vector3(.688f,1.411f,-1.125f),new Vector3(-.688f,1.411f,-1.125f)};
        var vertices=new Vector3[24];var faces=new int[36];
        void Quad(int i,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int k=i*4,t=i*6;
            vertices[k]=a;vertices[k+1]=b;vertices[k+2]=c;vertices[k+3]=d;
            faces[t]=k;faces[t+1]=k+1;faces[t+2]=k+2;
            faces[t+3]=k;faces[t+4]=k+2;faces[t+5]=k+3;
        }
        for(int i=0;i<4;i++){
            int next=(i+1)%4;
            Quad(i,lower[i],lower[next],upper[next],upper[i]);
            Beam(shell,lower[i],upper[i],.078f,.087f,paint);
            Beam(shell,lower[i],lower[next],.063f,.082f,trim);
        }
        Quad(4,upper[0],upper[1],upper[2],upper[3]);
        Quad(5,lower[3],lower[2],lower[1],lower[0]);
        var glassMesh=new Mesh{name="Hatchback glazing",vertices=vertices,triangles=faces};
        glassMesh.RecalculateNormals();glassMesh.RecalculateBounds();
        var glass=Mat(Hex("233F4C"));
        glass.SetFloat("_Glossiness",.78f);glass.SetFloat("_Metallic",.23f);
        AddMesh(shell,"Smoked windows",Vector3.zero,glassMesh,glass);
        Box(shell,0,1.433f,-.255f,1.465f,.094f,1.855f,paint);
        Box(shell,0,1.421f,-1.2f,1.46f,.052f,.21f,trim);
        for(int side=-1;side<=1;side+=2){
            Beam(shell,new Vector3(.79f*side,.874f,-.243f),new Vector3(.697f*side,1.408f,-.243f),.078f,.081f,trim);
            Box(shell,.832f*side,.427f,0,.039f,.077f,1.66f,trim);
            Box(shell,.833f*side,.622f,-.246f,.012f,.387f,.014f,trim);
            Box(shell,.834f*side,.649f,0,.016f,.038f,2.99f,paint);
        }
        Box(shell,0,.58f,1.785f,.82f,.209f,.037f,trim);
        Box(shell,0,.604f,-1.79f,.445f,.139f,.037f,"E7DCCA");
        var rental=car.gameObject.AddComponent<BayRental>();rental.body=shell;rental.shellMesh=glassMesh;
        int n=0;
        for(int s=-1;s<=1;s+=2){
            Box(shell,0,.407f,1.775f*s,1.67f,.14f,.085f,trim);
            Box(shell,.626f*s,.68f,1.78f,.36f,.118f,.042f,"EBF6F2");
            Box(shell,.606f*s,.72f,-1.781f,.401f,.115f,.043f,"CB4632");
            Box(shell,.874f*s,1.02f,.616f,.24f,.105f,.165f,paint);
            Box(shell,.786f*s,.968f,.616f,.186f,.18f,.084f,trim);
            for(int j=-1;j<=1;j+=2){
                Box(shell,s*.823f,.807f,j*.47f,.029f,.034f,.17f,trim);
                var hub=new GameObject("Wheel").transform;hub.SetParent(shell,false);
                hub.localPosition=new Vector3(.766f*s,.32f,1.148f*j);
                rental.wheels[n++]=hub;
                void Disc(float x,float diameter,float width,string color){
                    Shape(hub,PrimitiveType.Cylinder,new Vector3(x*s,0,0),new Vector3(diameter,width/2,diameter),Hex(color)).transform.localRotation=Quaternion.Euler(0,0,90);
                }
                Disc(0,.64f,.226f,"161B20");Disc(.118f,.426f,.022f,"9AA7AD");Disc(.134f,.334f,.018f,trim);
                for(int m=0;m<3;m++)Box(hub,.151f*s,0,0,.026f,.042f,.381f,"CCD1CA").transform.localRotation=Quaternion.Euler(m*60,0,0);
            }
        }
        return rental;
    }
}
