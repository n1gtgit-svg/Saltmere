using UnityEngine;

public partial class HarbourWorld
{
    void Islands()
    {
        var sea=Group("Bay / crossings",City(0,0));
        zoneRoots[sea.gameObject]=CityZone;
        var west=Group("Cedar / plateau",new Vector3(CityX-164,3,-328));
        var east=Group("Civic / plateau",new Vector3(CityX+164,8,-328));
        bool core=RoundedStreets(sea,0,0,0,416),cedar=RoundedStreets(sea,3,-328,-344,288),civic=RoundedStreets(sea,8,328,-344,288);
        foreach(var c in coasts)Beach(sea,c);
        sea.gameObject.AddComponent<MeadowPatches>();
        foreach(var van in plan.Vans)BuyerVan(sea,van);
        foreach(var tree in plan.Groves){
            if(OnStreet(sea,tree.X,tree.Z,1,tree.Y))continue;
            var point=new Vector3(CityX+tree.X,tree.Y,tree.Z);
            if(tree.Type==1)avenueTrees.Add(point);
            else Detail(sea,"PalmHD",new Vector3(tree.X,tree.Y,tree.Z),Vector3.one,tree.X*13);
        }
        foreach(var link in plan.Walks){
            float floor=link.Y+(Mathf.Abs(link.X)<80?.049f:.039f);
            Ground(sea,link.X,link.Z,link.W,link.D,floor,"EDDCC2","SM_Limestone");
        }
        foreach(var lane in plan.Lanes){
            if(lane.Pedestrian)Ground(sea,lane.X,lane.Z,lane.W,lane.D,lane.Y+.045f,"E6D8C6","SM_Limestone");
            else DressLane(sea,lane,lane.Y==0?core:lane.Y==3?cedar:civic);
        }
        RoadDetails(sea);
        PublicSpaces(sea);
        Transform t;
        foreach(int side in new[]{-1,1}){
            float cx=side*plan.Offset,half=side>0?plan.EastHalf:plan.WestHalf;
            t=side<0?west:east;

            Ground(t,cx,0,96,7,.025f,"FFFFFF","SM_Tar");
            for(int j=-1;j<=1;j++){
                float x=cx+j*23;
                Ground(t,x,8,4,8,.046f,"E4D7C6","SM_Limestone");
                if(side<0)Ground(t,x,-7,3,10,.046f,"D4C1A5","SM_Limestone");
                StreetLamp(t,x+3.3f,7,1);
                for(int k=-1;k<=1;k+=2){
                    if(Mathf.Abs(x+k*8-131)>3)Palm(t,x+k*8,8);
                    if(Mathf.Abs(x+k*8+152.5f)>3.5f)Shrub(t,x+k*8,-8,1.3f);
                    if(Mathf.Abs(x+k*6+152.5f)>4&&side<0)Palm(t,x+k*6,-27);
                    if(side<0&&Mathf.Abs(x+k*6+164)>9)Shrub(t,x+k*6,28,1.6f);
                }
            }
            Ground(t,cx,10,68,3,.038f,"E4D7C6","SM_Limestone");
            if(side<0){
                Ground(t,cx,-10,68,2,.037f,"D8CBB2","SM_Limestone");
                for(int i=-2;i<=2;i++)if(i!=1)StreetSeat(t,cx+i*12,-6,-1);
            }
            Bridge(sea,side,half);
            Ground(t,side*125,3,7,9,.035f,"D5CAB4","SM_Limestone");
            Ground(sea,side*77,-56,9,10,.055f,"C5C6C4","SM_MarinaRoad");
        }
        OceanLink(sea,west,east);Sublevel(east);ParkAndPaths(sea,west,east);
        ShopObstacle(east,164,12,36,16,24,14);
    }

    [System.Serializable] sealed class Shore{
        public float X,Z,Height,Run;
        public float[] R;
    }
    static Shore[] coasts;
    static float CoastLevel(float x,float z){
        if(coasts==null){
            string path=System.IO.Path.Combine(Application.streamingAssetsPath,"bay_shops.json");
            coasts=JsonUtility.FromJson<BayPlan>(System.IO.File.ReadAllText(path)).Shores;
        }
        foreach(var c in coasts){
            float dx=x-c.X,dz=z-c.Z;
            int n=c.R.Length;
            float a=Mathf.Atan2(dz,dx)*n/(2*Mathf.PI);
            int i=Mathf.FloorToInt(a);
            float gap=Mathf.Sqrt(dx*dx+dz*dz)-Mathf.Lerp(c.R[(i+n)%n],c.R[(i+1+n)%n],a-i);
            if(gap<=c.Run)return Mathf.SmoothStep(c.Height,-.62f,Mathf.Clamp01(gap/c.Run));
        }
        return 0;
    }
    void Beach(Transform t,Shore c){
        const int rows=34;
        int n=c.R.Length;
        var v=new Vector3[n*rows+1];var uv=new Vector2[v.Length];
        var tri=new int[n*(rows*2-1)*3];int k=0;
        v[0]=new Vector3(c.X,c.Height-.028f,c.Z);
        uv[0]=new Vector2(c.X,c.Z)/5;
        for(int i=0;i<n;i++){
            float a=i*2*Mathf.PI/n;
            for(int j=0;j<rows;j++){
                float u=(j-1)/22f;
                float r=j==0?c.R[i]-7:c.R[i]+Mathf.Min(u,1)*c.Run+Mathf.Max(0,j-23)*2.1f;
                float y=j>23?-.648f-(j-23)*.43f:Mathf.SmoothStep(c.Height,-.62f,Mathf.Clamp01(u))-.028f;
                int b=1+j*n+i,e=1+j*n+(i+1)%n;
                v[b]=new Vector3(c.X+r*Mathf.Cos(a),y,c.Z+r*Mathf.Sin(a));
                uv[b]=new Vector2(v[b].x,v[b].z)/5;
                tri[k++]=j==0?0:b-n;tri[k++]=e;tri[k++]=b;
                if(j>0){tri[k++]=b-n;tri[k++]=e-n;tri[k++]=e;}
            }
        }
        var mesh=new Mesh{name="Headlands",vertices=v,triangles=tri,uv=uv};
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var sand=new Material(Resources.Load<Shader>("BaySand"));
        sand.SetFloat("_Terrace",c.Height);
        sand.mainTexture=TextureAsset("SM_Dune_BaseColor");
        sand.SetTexture("_BumpMap",TextureAsset("SM_Dune_Normal"));
        sand.SetTexture("_Grass",TextureAsset("SM_ParkTurf_BaseColor"));
        sand.SetTexture("_TurfNormal",TextureAsset("SM_ParkTurf_Normal"));
        AddMesh(t,"Coast",Vector3.zero,mesh,sand);
    }
    void Bridge(Transform t,int side,float half)
    {
        bool east=side>0;
        var normal=new Vector3(102,0,47*side).normalized;
        string rail=east?"385462":"704D37";
        Vector3 Point(float u){
            return new Vector3(side*(158+94*u),SpanHeight(side,u),-114-204*u);
        }
        void Tube(Vector3 a,Vector3 b,float diameter,string tint){
            var v=b-a;
            var rod=Shape(t,PrimitiveType.Cylinder,(a+b)*.5f,
                new Vector3(diameter,v.magnitude*.5f,diameter),Hex(tint));
            rod.transform.localRotation=Quaternion.FromToRotation(Vector3.up,v);
        }
        Vector3[] deck=new Vector3[258];
        for(int i=0;i<=128;i++){
            Vector3 p=Point(i/128f);
            deck[2*i]=p-normal*half;deck[2*i+1]=p+normal*half;
        }
        SurfaceStrip(t,"Continuous bridge deck",deck,east?RoadDeck():SurfaceMat(Color.white,"SM_Deck",new Vector3(3,.1f,3)),east?4:5,true);
        foreach(int s in new[]{-1,1}){
            var foot=Point(1)+normal*s*(half-.14f);
            Beam(t,foot-Vector3.up*.07f,foot+Vector3.up*1.065f,.16f,.16f,rail);
        }
        for(int i=0;i<128;i++){
            Vector3 a=Point(i/128f),b=Point((i+1)/128f);
            Beam(t,a-Vector3.up*.235f,b-Vector3.up*.235f,half*2-.06f,.39f,east?"67747C":"795439");
            if(east&&i%3==0&&i>=3&&i<125)Beam(t,a+Vector3.up*.014f,b+Vector3.up*.014f,.14f,.02f,"F5DA8A");
            for(int s=-1;s<=1;s+=2){
                var edge=normal*s*(half-.14f);
                Tube(a+edge+Vector3.up,b+edge+Vector3.up,.112f,rail);
                if(i%2==0){
                    Tube(a+edge,a+edge+Vector3.up*.085f,.247f,rail);
                    Tube(a+edge+Vector3.up*.88f,a+edge+Vector3.up*.94f,.182f,east?"CCD6DC":"CE9B60");
                }
                Beam(t,a+edge+Vector3.up*.5f,b+edge+Vector3.up*.5f,.06f,.06f,rail);
                if(i%2==0)Beam(t,a+edge-Vector3.up*.07f,a+edge+Vector3.up,.12f,.12f,rail);
                if(i%8==0){
                    var basePt=a+edge*.85f-Vector3.up*.32f;
                    Beam(t,basePt,basePt-Vector3.up*(basePt.y+2),.9f,.92f,"ADACA0");
                }
                if(east&&(i==16||i==48||i==80||i==112)){
                    var top=a+edge+Vector3.up*16;
                    Beam(t,a+edge-Vector3.up*.27f,top,.64f,.65f,Ivory);
                    for(int k=-12;k<=12;k+=3)if(k!=0)
                        {
                            var socket=Point((i+k)/128f)+edge;
                            var cable=(top-socket).normalized;
                            Tube(socket,top,.078f,"F1DBA4");
                            Tube(socket,socket+cable*.63f,.162f,rail);
                            Tube(socket+cable*.63f,socket+cable*.73f,.184f,"C6CFD4");
                        }
                }
            }
        }
    }
    void IslandBuilding(Transform t,StoreSpec s)
    {
        float w=s.Width,d=s.Depth,y=Ceiling+.36f;
        if(s.Style=="House"){
            for(int dir=-1;dir<=1;dir+=2){
                float span=w*.5f+.54f;
                Box(t,dir*span/2,y+span*.18f,d/2,span*1.07f,.18f,d+1, s.Tier==1?"98533F":s.Tier==2?"4A666A":"45495B").transform.localRotation=Quaternion.Euler(0,0,-dir*20);
                float peak=span*Mathf.Tan(20*Mathf.Deg2Rad);
                var gable=new Mesh{name="Villa gable"};
                gable.vertices=new[]{new Vector3(-w/2,y,0),new Vector3(w/2,y,0),new Vector3(0,y+peak,0)};
                gable.uv=new[]{Vector2.zero,Vector2.right,new Vector2(.5f,1)};
                gable.triangles=dir<0?new[]{0,2,1}:new[]{0,1,2};
                gable.RecalculateNormals();gable.RecalculateTangents();gable.RecalculateBounds();
                AddMesh(t,"Gable",new Vector3(0,0,dir<0?0:d),gable,SurfaceMat(Hex(Ivory),"SM_Stucco",new Vector3(w,peak,1)));
                Planter(t,dir*(w/2-.6f),-1.2f,.9f);
            }
            Ground(t,0,s.Desk*.55f,w*.52f,s.Desk*.58f,.075f,s.Color,"SM_Pavement");
            for(int edge=-1;edge<=1;edge+=2)
                Ground(t,0,s.Desk*(.55f+edge*.26f),w*.48f,.05f,.078f,"EDCC98");
            if(s.Tier>1){
                Box(t,0,2.67f,-1.07f,w-.6f,.17f,2.14f,Oak);
                ShopObstacle(t,0,2.67f,-1.07f,w-.6f,.17f,2.14f);
                for(int sign=-1;sign<=1;sign+=2)
                    Box(t,sign*(w/2-.62f),2.28f,-.68f,.13f,.13f,1.52f,Oak).transform.localRotation=Quaternion.Euler(-25,0,0);
            }
            if(s.Tier==3){
                for(int j=0;j<7;j++)Box(t,w/2-.70f-j*.25f,1.47f,-.32f,.11f,2.36f,.17f,"FFF4DC","SM_Veneer");
                Box(t,w/2-1.45f,.27f,-.32f,1.78f,.18f,.41f,ShopMetal);
            }
            Box(t,w*.23f,y+1.12f,d*.72f,.7f,2.24f,.75f,"9F6954","T_RedBrick");
            // Built-in media wall. Its recessed face follows the server boundary.
            float back=s.Desk;
            Box(t,0,1.56f,back+1,w-.3f,3.1f,1.55f,"FFE3C1","SM_Veneer");
            Box(t,0,.37f,back+.12f,w-.4f,.6f,.24f,"B29573");
            for(int j=-2;j<=2;j++){
                Box(t,j*.8f,.39f,back-.008f,.78f,.48f,.02f,"E7D8BF");
                Box(t,j*.8f,.49f,back-.04f,.22f,.03f,.06f,ShopMetal);
            }
            Box(t,0,1.72f,back+.13f,2.7f,1.54f,.14f,"14262E");
            Box(t,0,1.72f,back+.05f,2.58f,1.42f,.03f,"344859");
            for(int side=-1;side<=1;side+=2)
                for(int j=0;j<7;j++)Box(t,side*(1.68f+j*.19f),1.85f,back+.12f,.09f,2.24f,.2f,Oak);
            ShopObstacle(t,0,1.56f,back+1,w,3.12f,2);
            return;
        }
        if(s.Style=="Hotel"||s.Style=="Mall"||s.Style=="Police"){
            int count=s.Style=="Hotel"?5:2;
            Box(t,0,y+count*1.55f,d/2,w-.4f,count*3.1f,d-.4f,Ivory,"SM_HarbourPlaster");
            ShopObstacle(t,0,y+count*1.55f,d/2,w,count*3.1f,d);
            for(int i=0;i<count;i++){
                for(int dir=-1;dir<=1;dir+=2){
                    float face=dir<0?.15f:d-.15f;
                    for(int k=-2;k<=2;k++)
                        Glazing(t,k*(w-.6f)/5,y+i*3.1f+1.52f,face,(w-.6f)/5-.26f,1.97f,.1f,false,"59889A");
                    Box(t,0,y+i*3.1f+.23f,face,w,.28f,.42f,s.Color,"SM_Precast");
                }
            }
            Box(t,0,y+count*3.1f+.14f,d/2,w+.4f,.28f,d+.42f,ShopMetal);
        }
        if(s.Style=="Art"){
            for(int i=-3;i<=3;i++){
                Box(t,i*1.76f,1.62f,d-.32f,1.46f,1.74f,.10f,Oak);
                Box(t,i*1.76f,1.62f,d-.39f,1.32f,1.6f,.04f,i%2==0?"5B88A5":"BF704B");
                Box(t,i*1.76f,1.62f,d-.43f,.78f,.78f,.04f,"E5C78F").transform.localRotation=Quaternion.Euler(0,0,i*12);
            }
            for(int j=-6;j<=6;j++)
                Box(t,j,y+.65f,d/2,.27f,1.3f,d,"D9D2BD").transform.localRotation=Quaternion.Euler(0,0,15);
        }
    }
}

public partial class HarbourWorld
{
    static int ChartIsland(Vector3 p){
        if(coasts==null)return -1;
        for(int i=0;i<coasts.Length;i++){
            var c=coasts[i];
            float dx=p.x-CityX-c.X,dz=p.z-c.Z;
            int n=c.R.Length;
            float a=Mathf.Atan2(dz,dx)*n/(2*Mathf.PI);
            int k=Mathf.FloorToInt(a);
            float edge=Mathf.Lerp(c.R[(k+n)%n],c.R[(k+n+1)%n],a-k);
            if(Mathf.Sqrt(dx*dx+dz*dz)<=edge+.94f*c.Run)return i;
        }
        return -1;
    }
    public static bool OnChart(Vector3 p){return ChartIsland(p)>=0;}
    public string IslandName(Vector3 p){
        switch(ChartIsland(p)){
            case 0:return "Market Isle";
            case 1:return "Cedar Keys";
            case 2:return "Civic Isle";
            default:return "";
        }
    }
}
