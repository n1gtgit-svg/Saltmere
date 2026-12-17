using UnityEngine;
public partial class HarbourWorld
{
    static float Bypass(float x){return -442+28*x*x/(328f*328f);}
    static float LinkHeight(float x){return Mathf.SmoothStep(3,8,(x+240)/480)+.097f;}
    static float SpanHeight(float x,float u){
        u=Mathf.Clamp01((u-.15f)/.65f);
        float grade=u<.15f?u*u/.255f:u>.85f?1-(1-u)*(1-u)/.255f:(u-.075f)/.85f;
        return .097f+(x>0?8:3)*grade;
    }
    static Parcel[] pierPlan;
    public static float PavementHeight(float x,float z)
    {
        if(UpperDeck(x,z,out float deckHeight))return deckHeight;
        if(Mathf.Abs(x-60)<=3.8f&&z>=140&&z<=204)return .078f;
        if(Mathf.Abs(Mathf.Abs(x)-368)<=3.8f&&z>=-242&&z<=-178)return x>0?8.078f:3.078f;
        if(z>=140){
            if(pierPlan==null)pierPlan=JsonUtility.FromJson<BayPlan>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.streamingAssetsPath,"bay_shops.json"))).Piers;
            foreach(var pier in pierPlan)if(Mathf.Abs(x-pier.X)<(z<pier.Z+16.2f?2.8f:pier.Half)&&z>=pier.Z&&z<=pier.Z+pier.Length)return .115f;
        }
        if(z< -408&&Mathf.Abs(x)<=184){var edge=ViaductEdge(x,false);if(z<=edge.z&&z>=ViaductEdge(x,true).z)return edge.y;}
        if(Mathf.Abs(x)<=328&&Mathf.Abs(z-Bypass(x))<=5.4f)return LinkHeight(x);
        float dx=Mathf.Abs(x)-158,dz=z+114,u=(dx*47-dz*102)/25226;
        if(u>=0&&u<=1&&Mathf.Abs(dx*102+dz*47)<=Mathf.Sqrt(12613)*(x>0?5:3))return SpanHeight(x,u);
        if(x>=298&&x<=317&&z>=-296&&z<=-288)return 8-3.2f*(x-298)/19;
        if(x>317&&x<=339&&z>=-299&&z<=-285)return 4.8f;
        return CoastLevel(x,z);
    }
    void SurfaceStrip(Transform t,string name,Vector3[] points,Material material,float tile=3,bool along=false)
    {
        var uv=new Vector2[points.Length];var indices=new int[(points.Length-2)*3];
        for(int i=0;i<points.Length;i++)uv[i]=along?new Vector2(i%2*2f,i/2*1.756f/tile):new Vector2(points[i].x,points[i].z)/tile;
        int n=0;
        for(int i=0;i<points.Length-2;i+=2){
            int a=i,b=i+1,c=i+2,d=i+3;
            if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).y<0){int tmp=b;b=c;c=tmp;}
            indices[n++]=a;indices[n++]=b;indices[n++]=c;
            indices[n++]=b;indices[n++]=d;indices[n++]=c;
        }
        var mesh=new Mesh{name=name,vertices=points,uv=uv,triangles=indices};
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AddMesh(t,name,Vector3.zero,mesh,material);
    }
    void Beam(Transform t,Vector3 a,Vector3 b,float w,float h,string color)
    {
        var m=(a+b)*.5f;
        Box(t,m.x,m.y,m.z,w,h,(b-a).magnitude,color).transform.localRotation=Quaternion.LookRotation(b-a);
    }
    void OceanLink(Transform t,Transform west,Transform east)
    {
        const int steps=328;
        var road=new Vector3[(steps+1)*2];
        foreach(int s in new[]{-1,1}){
            var foot=new Vector3[road.Length];
            for(int i=0;i<=steps;i++){
                float x=-328+i*2,z=Bypass(x);
                var p=new Vector3(x,LinkHeight(x),z);
                road[i*2]=p-Vector3.forward*3.5f;road[i*2+1]=p+Vector3.forward*3.5f;
                foot[i*2]=p+new Vector3(0,.026f,3.5f*s);foot[i*2+1]=p+new Vector3(0,.026f,5.3f*s);
                if(i==steps)continue;
                var next=new Vector3(x+2,LinkHeight(x+2),Bypass(x+2));
                var edge=new Vector3(0,0,s*5.22f);
                if(s<0&&Mathf.Abs(x+1)<184)continue;
                if(x< -324||x>=324)continue;
                Beam(t,p+edge-Vector3.up*.29f,next+edge-Vector3.up*.29f,.22f,.62f,"D3C4B0");
                Beam(t,p+edge+Vector3.up*1.03f,next+edge+Vector3.up*1.03f,.085f,.08f,"F5E9CE");
                Box(t,x,p.y+.54f,z+s*5.22f,.07f,1.08f,.07f,"537079");
                if(i%8==4){
                    Box(t,x,(p.y-2.15f)*.5f,z+s*3.8f,1.45f,p.y+1.85f,1.25f,"AEBDBE");
                    StreetLamp(t,x,z+s*4.87f,s,p.y);
                }
                if(s==1&&Mathf.Abs(x)<316){
                    var strip=Vector3.forward*3.67f+Vector3.up*.043f;
                    Beam(t,p+strip,next+strip,.105f,.014f,"5BB5AB");
                    if(i%28==0){
                        Vector3 marker=p+Vector3.forward*4.29f+Vector3.up*.056f;
                        for(int k=-1;k<=1;k+=2){
                            Beam(t,marker+new Vector3(k*.34f,0,-.26f),marker+new Vector3(k*.075f,0,0),.062f,.01f,Ivory);
                            Beam(t,marker+new Vector3(k*.34f,0,.26f),marker+new Vector3(k*.075f,0,0),.062f,.01f,Ivory);
                        }
                    }
                }
                if(s==1&&i%3==0&&Mathf.Abs(x)<320)Beam(t,p+Vector3.up*.01f,next+Vector3.up*.01f,.10f,.008f,"F5D880");
            }
            System.Array.Copy(foot,4,foot,0,foot.Length-8);System.Array.Resize(ref foot,foot.Length-8);
            SurfaceStrip(t,"Sea walk",foot,SurfaceMat(Hex("F5E9D1"),"SM_Limestone",new Vector3(3,.01f,3)));
        }
        SurfaceStrip(t,"South link",road,RoadDeck(),5);
        HighRoad(t);
        for(int s=-1;s<=1;s+=2){
            t=s<0?west:east;
            float x=s*164;
            Ground(t,x,-37,11,15,.041f,"C5C6C4","SM_MarinaRoad");
            float line=s<0?-152.5f:164f;
            Ground(t,line,-16,6.2f,32,.043f,"CCCCCC","SM_MarinaRoad");
            if(s<0)Ground(t,-158.25f,-32,17.7f,6,.046f,"CCCCCC","SM_MarinaRoad");
        }
    }
    void Sublevel(Transform t)
    {
        var ramp=new[]{new Vector3(134,0,32),new Vector3(134,0,40),new Vector3(153,-3.2f,32),new Vector3(153,-3.2f,40)};
        SurfaceStrip(t,"P1 ramp",ramp,SurfaceMat(Color.white,"SM_MarinaRoad",new Vector3(3,.01f,3)),4);
        Ground(t,164,36,22,14,-3.2f,"D4D5CF","SM_MarinaRoad");
        Box(t,164,.07f,36,22,.26f,14,"DADACF");
        ShopObstacle(t,164,.07f,36,22,.26f,14);
        foreach(int side in new[]{-1,1}){
            float z=36+side*7;
            Box(t,164,-1.62f,z,22,3.25f,.19f,"CCCEC9");
            ShopObstacle(t,164,-1.62f,z,22,3.25f,.19f);
            Box(t,143.5f,-1.21f,36+side*4,19,4,.21f,"E6D8C2");
            ShopObstacle(t,143.5f,-1.21f,36+side*4,19,4,.21f);
            Box(t,153,-1.62f,36+side*5.5f,.2f,3.25f,3,"D3C4B0");
            ShopObstacle(t,153,-1.62f,36+side*5.5f,.2f,3.25f,3);
            Box(t,164,-1.6f,36+side*4.5f,.6f,3.2f,.6f,"E6A657");
            ShopObstacle(t,164,-1.6f,36+side*4.5f,.6f,3.2f,.6f);
            Beam(t,new Vector3(134,.02f,36+side*3.4f),new Vector3(153,-3.18f,36+side*3.4f),.11f,.02f,"FFD379");
            for(int j=-4;j<=4;j++){
                Ground(t,164+j*2.6f,36+side*4.75f,.08f,4.2f,-3.19f,"F8EBD6");
                if(j%2==0)Box(t,164+j*2.6f,-.15f,36+side*2,.24f,.18f,2,"FCF8CE");
            }
            Box(t,164,-1.83f,z-side*.103f,21.8f,.34f,.017f,"E6A657");
        }
        Box(t,175,-1.6f,36,.2f,3.2f,14,"D9D5C9");
        ShopObstacle(t,175,-1.6f,36,.2f,3.2f,14);
        for(int j=0;j<3;j++){
            var bulb=new GameObject("P1 lighting").AddComponent<Light>();
            bulb.transform.SetParent(t,false);bulb.transform.localPosition=new Vector3(157+j*7,-.45f,36);
            bulb.color=Hex("FFF0DB");bulb.intensity=1.5f;bulb.range=8;bulb.shadows=LightShadows.None;
            bulb.renderMode=LightRenderMode.ForceVertex;
        }

        Ground(t,131,18.75f,5.9f,26.5f,.012f,"CDCFCF","SM_MarinaRoad");
        Ground(t,131,36,6,8,.012f,"CBCFCF","SM_MarinaRoad");
    }
    void ParkAndPaths(Transform sea,Transform west,Transform east)
    {
        var t=west;
        Ground(t,-164,34,32,14,.019f,"E6D8C6","SM_Limestone");
        Ground(t,-152.5f,18,5,36,.041f,"E8DBBC","SM_Limestone");

        foreach(var c in coasts){
            if(c.Height==0)continue;
            t=c.X<0?west:east;
            int n=c.R.Length;
            var board=new Vector3[2*(n+1)];
            for(int j=0;j<=n;j++){
                float a=j*Mathf.PI*2/n;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var origin=new Vector3(c.X*.5f,.014f,0);
                board[j*2]=origin+dir*(c.R[j%n]-3.2f);
                board[j*2+1]=origin+dir*(c.R[j%n]-1);
            }
            var tile=SurfaceMat(Hex("F5DEC7"),"SM_Limestone",new Vector3(3,.01f,3));
            if(c.X<0)SurfaceStrip(t,"Coastal walk",board,tile);
            else{
                // Keep the P1 ramp clear.
                int start=n*3/10,end=n*2/5;
                var arc=new Vector3[(n-end+start+1)*2];
                for(int j=0;j<arc.Length;j++)arc[j]=board[(2*end+j)%(2*n)];
                SurfaceStrip(t,"Civic walk",arc,tile);
            }
        }
        foreach(float x in DockX){
            t=x>110?east:x< -110?west:sea;
            Ground(t,x,0,2.2f,1.75f,.082f,"348686");

        }
    }
}

public partial class HarbourWorld
{
    // Raised maintenance lanes. The mesh and the rider sample the same smooth profile.
    static Parcel[] loadingRamps;
    static readonly Vector3[] humps={new Vector3(93.5f,0,50),new Vector3(-93.5f,0,-51),new Vector3(388.25f,8,-346)};
    public static float SwellHeight(float x,float z){
        if(loadingRamps!=null)foreach(var j in loadingRamps){
            float along=(x-j.X)*j.Front;
            if(along>=-12&&along<=-6&&Mathf.Abs(z-j.Z)<2.65f){
                float a=(along+12)/6;return 1.4f*a*a;
            }
        }
        foreach(var c in humps){
            float dx=x-c.x,dz=Mathf.Abs(z-c.z);
            if(Mathf.Abs(dx)>=3.6f||dz>=1.97f)continue;
            return .31f*(1+Mathf.Cos(dx*Mathf.PI/3.6f))*Mathf.SmoothStep(1,0,(dz-1.28f)/.69f);
        }
        return 0;
    }
    void RoadDetails(Transform t){
        var slab=SurfaceMat(Hex("DBCCB4"),"SM_Pavement",Vector3.one*3);
        foreach(var c in humps){
            for(int j=-8;j<8;j++){
                var strip=new Vector3[98];
                for(int i=0;i<=48;i++)for(int k=0;k<2;k++){
                    float x=c.x+(i-24)*.15f,z=c.z+(j+k)*.248f;
                    strip[i*2+k]=new Vector3(x,c.y+.043f+SwellHeight(x,z),z);
                }
                SurfaceStrip(t,"Raised crossing",strip,Mathf.Abs(j+.5f)>6?Mat(Hex("CE9443")):slab);
            }
            for(int sign=-1;sign<=1;sign+=2){
                for(int n=-1;n<=1;n++){
                    float x=c.x+sign*(4.4f+Mathf.Abs(n)*.21f);
                    Ground(t,x,c.z+n*.41f,.25f,.37f,c.y+.054f,"EAC46F");
                }
            }
        }
        foreach(var c in new[]{new Vector3(-143.2f,0,28),new Vector3(146.8f,0,-44)}){
            Ground(t,c.x,c.z,2.52f,10,.081f,"6C6970","SM_Tar");
            for(int i=-2;i<=2;i++){
                float x=c.x-1.13f,z=c.z+i*2.35f;
                Box(t,x,.116f,z,.36f,.076f,.36f,ShopMetal);
                for(int j=0;j<6;j++){
                    float d=.246f-j*.036f;
                    Shape(t,PrimitiveType.Cylinder,new Vector3(x,.199f+j*.09f,z),new Vector3(d,.046f,d),j==2||j==4?Hex(Ivory):Hex("EB6B26"));
                }
            }
            for(int i=-1;i<=1;i++){
                Box(t,c.x,.104f,c.z+i*2.75f,1.52f,.046f,2.53f,"494F52");
                for(int sign=-1;sign<=1;sign+=2)
                    Box(t,c.x+sign*.69f,.131f,c.z+i*2.75f,.07f,.01f,2.46f,"D4A045");
            }
        }
        foreach(var c in new[]{new Vector3(110.7f,0,34),new Vector3(-113.4f,0,-39),new Vector3(38,0,108.5f),
            new Vector3(-54,0,-108.6f),new Vector3(404.8f,8,-351),new Vector3(-390,3,-269.4f)}){
            // Irregular spalled edge and recessed dark aggregate, clear of the lane centre.
            for(int n=0;n<3;n++){
                var points=new Vector3[42];
                for(int i=0;i<=20;i++){
                    float a=i*Mathf.PI/10;
                    float r=.89f+.09f*Mathf.Sin(5*a+c.x)+.07f*Mathf.Cos(9*a+c.z);
                    for(int j=0;j<2;j++){
                        float f=(n+j)/3f;
                        points[2*i+j]=c+new Vector3(.65f*r*Mathf.Cos(a)*f,.077f+.023f*Mathf.Sin(f*Mathf.PI),.41f*r*Mathf.Sin(a)*f);
                    }
                }
                SurfaceStrip(t,"Asphalt wear",points,Mat(Hex(n==0?"292D32":n==1?"383B3D":"555352")));
            }
        }
    }
}
