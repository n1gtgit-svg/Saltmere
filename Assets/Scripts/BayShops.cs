using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class HarbourWorld
{
    [System.Serializable] sealed class BayPlan
    {
        public float Door,Wall,Rack,Offset,Radius,EastHalf,WestHalf;
        public StoreSpec[] Stores;
        public CityBlock[] Blocks;
        public Parcel[] Lots,Exits,Lanes,Groves,Vans,Piers,Courts,Walks,Parks,Greenways,Forecourts,Jumps,Fences,Beds,GardenPaths,PocketGardens,Places,Landmarks,Links,Structures,Boroughs,Yards,Circles;
        public Shore[] Shores;
    }
    [System.Serializable] sealed class Parcel
    {
        public float X,Y,Z,W,D,Length,Half;
        public string Name; public int Skin,District,Type,New,Front; public bool Pedestrian;
    }
    [System.Serializable] sealed class CityBlock
    {
        public float X,Y,Z;
        public string Model;
        public bool Open;
    }
    [System.Serializable] sealed class Fixture
    {
        public float X,Y,Z,W,D;
    }
    [System.Serializable] sealed class StoreSpec
    {
        public string Name,Color,Style,Key;
        public Fixture[] Fixtures;
        public int Tier;
        public float X,Y,Z,Facing,Width,Depth,Desk;
    }
    sealed class Shop
    {
        public StoreSpec spec;
        public Transform root,left,right;
        public Transform[] leaves;
        public Light warmLight;
        public float slide;
        public bool NearDoor(Vector3 position)
        {
            var p=root.InverseTransformPoint(position);
            return Mathf.Abs(p.x)<1.70f && Mathf.Abs(p.z)<2.35f;
        }
    }
    const float Ceiling=3.12f;
    const string ShopMetal="222D32", Ivory="F1ECE2", Oak="AE8661";
    BayPlan plan;
    readonly List<Shop> shops=new List<Shop>();
    Material windowGlass,streetGlass;
    void ShopObstacle(Transform root,float x,float y,float z,float w,float h,float d)
    {
        // Stores face due north or south. Their boxes stay axis-aligned.
        buildings.Add(new Bounds(root.TransformPoint(new Vector3(x,y,z)),new Vector3(w,h,d)));
    }
    void ReadCityPlan()
    {
        plan=JsonUtility.FromJson<BayPlan>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"bay_shops.json")));
        PrepareLandmarks();loadingRamps=plan.Jumps;coasts=plan.Shores;pierPlan=plan.Piers;
    }
    public IEnumerable<Vector3> ExitMarkers()
    {
        foreach(var e in plan.Exits)yield return new Vector3(CityX+e.X,0,e.Z+58);
    }
    void DepartureRoads(){
        foreach(var e in plan.Exits){
            float h=e.X>100?8:e.X< -100?3:0;
            var t=Group("Exit / "+e.X,new Vector3(CityX+e.X,h,e.Z));
            // Beyond the transfer gate only scenery continues. Keep every
            // segment short enough for zone batching and camera culling.
            for(int k=0;k<21;k++){
                float center=100+40*k;
                Box(t,0,-.17f,center,8.8f,.46f,40,"636D73");
                Ground(t,0,center,8.8f,40,.078f,"ECECEC","SM_MarinaRoad");
                for(int j=0;j<10;j++)Ground(t,0,center-19+j*4,.12f,2,.084f,"F5DA8A");
                for(int s=-1;s<=1;s+=2){
                    Box(t,s*4.24f,1.1f,center,.11f,.12f,40,ShopMetal);
                    Box(t,s*4.24f,.55f,center,.08f,.07f,40,ShopMetal);
                    for(int j=0;j<10;j++)Box(t,s*4.24f,.56f,center-19+j*4,.09f,1.08f,.1f,ShopMetal);
                    for(int j=-1;j<=1;j+=2)Box(t,s*3.54f,-(h+1)*.5f,center+10*j,.92f,h+1,.92f,"B3AEA1");
                }
            }
            Box(t,0,-.17f,40,8.8f,.46f,80,"636D73");
            Ground(t,0,40,8.8f,80,.078f,"ECECEC","SM_MarinaRoad");
            for(int j=0;j<20;j++)Ground(t,0,j*4+1,.12f,2,.084f,"F5DA8A");
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<20;j++){
                    float z=j*4+1;
                    Box(t,side*4.24f,.56f,z,.09f,1.08f,.1f,ShopMetal);
                    if(j%3==2)Box(t,side*3.54f,-(h+1)*.5f,z,.89f,h+1,.89f,"B3AEA1");
                }
                Box(t,side*4.24f,1.1f,40,.11f,.12f,80,ShopMetal);
                Box(t,side*4.24f,.55f,40,.08f,.07f,80,ShopMetal);
            }
            foreach(int z in new[]{3,58}){
                for(int j=-1;j<=1;j+=2)Box(t,4*j,2.52f,z,.18f,5,.21f,ShopMetal);
                Box(t,0,4.87f,z,8.2f,1.24f,.23f,"246854");
                Sign(z==3?"EXIT   /   58 m":"EXIT",t.TransformPoint(new Vector3(0,4.85f,z-.15f)),.105f);
                Ground(t,0,z,8.3f,.31f,.09f,"D4F584");
            }
        }
    }
    void BuildStores()
    {
        Islands();DepartureRoads();
        var shader=Resources.Load<Shader>("BayGlass");
        windowGlass=new Material(shader);
        streetGlass=new Material(shader);
        streetGlass.SetFloat("_TintStrength",.32f);
        foreach(var s in plan.Stores){
            var t=Group("Bay / "+s.Name,new Vector3(CityX+s.X,s.Y,s.Z));
            t.localRotation=Quaternion.Euler(0,s.Facing<0?180:0,0);
            shops.Add(new Shop{root=t,spec=s});
            float h=Ceiling, w=s.Width, d=s.Depth, wall=plan.Wall;
            Box(t,0,.034f,d/2,w,.068f,d,"F9F3E6",s.Style=="House"?"SM_BayPavers":"SM_Travertine");
            Box(t,0,h+.10f,d/2,w,.20f,d,Ivory);
            if(!string.IsNullOrEmpty(s.Key)){
                Box(t,0,h-.021f,d*.34f,w*.51f,.041f,d*.6f,"F5D6A9","SM_Veneer");
                for(int k=-1;k<=1;k+=2)LightStrip(t,k*w*.255f,h-.047f,d*.34f,.038f,d*.6f);
            }
            ShopObstacle(t,0,h+.18f,d/2,w+.18f,.36f,d+.18f);
            for(int j=1;j<=3;j++)
                Box(t,0,h-.015f,j*d/4,w-2*wall,.03f,.06f,"C5B392");
            Box(t,0,2.98f,s.Desk-.55f,.08f,.22f,.08f,ShopMetal);
            Box(t,0,2.84f,s.Desk-.55f,1.56f,.06f,.24f,ShopMetal);
            Box(t,0,2.79f,s.Desk-.55f,1.48f,.04f,.20f,"FFEDBD");
            ShopObstacle(t,0,2.94f,s.Desk-.55f,1.56f,.36f,.24f);
            Box(t,0,h+.28f,d/2,w+.18f,.16f,d+.18f,s.Color);
            string plaster=s.Style=="House"||s.Style=="Cafe"?"SM_Clay":"SM_HarbourPlaster";
            Box(t,0,h/2,d-wall/2,w,h,wall,Ivory,plaster);
            Box(t,0,.255f,d+.025f,w,.5f,.054f,Ivory,"SM_Ashlar");
            ShopObstacle(t,0,h/2,d-wall/2,w,h,wall);
            Box(t,0,1.56f,d-wall-.05f,w-.4f,1.95f,.1f,s.Color);
            ShopObstacle(t,0,1.56f,d-wall-.08f,w-.4f,1.95f,.16f);
            for(int j=-3;j<=3;j++)
                Box(t,j*.33f,2.24f,d-wall-.125f,.19f,.19f,.05f,"E5C78F").transform.localRotation=Quaternion.Euler(0,0,45);
            for(int side=-1;side<=1;side+=2){
                float x=side*(w-wall)/2;
                Box(t,x,h/2,d/2,wall,h,d-2*wall,Ivory,plaster);
                Box(t,side*(w/2+.028f),.25f,d/2,.058f,.48f,d,"C8BBA3","SM_Ashlar");
                Box(t,side*(w/2+.055f),1.55f,d-.28f,.089f,3.06f,.089f,ShopMetal);
                ShopObstacle(t,x,h/2,d/2,wall,h,d);
                Box(t,side*w*.24f,h-.08f,d/2,.22f,.10f,d-.84f,"FFEDBD");
                ShopObstacle(t,side*w*.24f,h-.065f,d/2,.22f,.13f,d-.84f);
                StoreDisplay(t,s,side);
                float span=(w-plan.Door)*.5f, cx=side*(plan.Door+span)*.5f;
                ShopObstacle(t,cx,1.17f,wall/2,span,2.34f,wall);
                Box(t,cx,.155f,wall/2,span,.31f,wall,ShopMetal);
                Box(t,side*(w/2-.07f),1.325f,wall/2,.14f,2.03f,wall,ShopMetal);
                Box(t,side*(plan.Door/2+.05f),1.325f,wall/2,.10f,2.03f,wall,ShopMetal);
                Box(t,cx,1.325f,wall/2,.044f,2.03f,wall,ShopMetal);
                Pane(t,cx-side*.02f,1.325f,.095f,span-.24f,2.03f);
                Box(t,cx,1.05f,.068f,span-.14f,.038f,.012f,s.Color);
            }
            Box(t,0,2.73f,wall/2,w,.78f,wall,s.Color,"SM_Veneer");
            // Wall-mounted lettering remains on the exterior surface as the camera turns.
            var sign=new GameObject(s.Name).transform;
            sign.SetParent(t,false);
            sign.localPosition=new Vector3(0,2.82f,-.015f);
            var text=sign.gameObject.AddComponent<TextMesh>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.anchor=TextAnchor.MiddleCenter;
            text.fontSize=64;
            text.characterSize=.073f;
            text.text=s.Name+(s.Tier>0?"   T"+s.Tier:"");
            text.color=Color.white;
            var fontRenderer=sign.GetComponent<MeshRenderer>();
            var ink=new Material(Resources.Load<Shader>("BayLettering"));
            ink.mainTexture=text.font.material.mainTexture;
            fontRenderer.sharedMaterial=ink;
            if(string.IsNullOrEmpty(s.Key))Box(t,0,2.39f,-.19f,w,.10f,.38f,ShopMetal);
            else for(int edge=-1;edge<=1;edge+=2)
                Box(t,edge*(w+3.38f)*.25f,2.39f,-.19f,(w-3.38f)*.5f,.10f,.38f,ShopMetal);
            ShopObstacle(t,0,2.73f,-.12f,w,.78f,.52f);

            IslandBuilding(t,s);
            if(s.Style=="House")continue;
            bool stock=!string.IsNullOrEmpty(s.Key);
            float deskWidth=stock?3.2f:w-2*wall;
            if(stock){
                FitRetail(t,s);
                ShopRoofline(t,s);
                Detail(t,"PortalHD",Vector3.zero,Vector3.one);
                ShopObstacle(t,0,2.4f,-.53f,3.38f,.17f,1.11f);
            }
            Box(t,0,.54f,s.Desk+.32f,deskWidth,1.08f,.60f,s.Color);
            Box(t,0,1.12f,s.Desk+.32f,deskWidth,.08f,.64f,"FFF7DF","SM_Veneer");
            for(int j=-5;j<=5;j++)Box(t,j*deskWidth/11,.52f,s.Desk+.012f,deskWidth/11-.012f,.75f,.036f,"EAC699","SM_Veneer");
            Box(t,0,.87f,s.Desk+.01f,deskWidth,.065f,.02f,"E5C78F");
            Box(t,.86f,1.20f,s.Desk+.30f,.44f,.08f,.29f,ShopMetal);
            Box(t,.86f,1.39f,s.Desk+.30f,.38f,.30f,.07f,ShopMetal);
            Box(t,.86f,1.39f,s.Desk+.26f,.32f,.23f,.01f,"D4E1DC");
            for(int row=0;row<3;row++)for(int col=0;col<4;col++)
                Box(t,.767f+col*.063f,1.33f+row*.055f,s.Desk+.251f,.054f,.042f,.009f,row==0?"4BA192":col==3?"E29956":"5E7581");
            ShopObstacle(t,0,.58f,s.Desk+.32f,deskWidth,1.16f,.64f);
            ShopObstacle(t,.86f,1.36f,s.Desk+.3f,.44f,.4f,.3f);
            ShopObstacle(t,0,1.02f,s.Desk+1.16f,.88f,2.04f,.65f);
            Ground(t,0,s.Desk-.82f,2.5f,.92f,.073f,s.Color);
            Ground(t,0,s.Desk-1.24f,2.5f,.04f,.076f,"E5C78F");
        }
    }
    void ShopRoofline(Transform t,StoreSpec s)
    {
        if(s.Style=="Mall")return;
        float w=s.Width-.44f,d=s.Depth-.5f,y=Ceiling+.36f;
        int floors=s.Style=="Books"||s.Name=="ROAST"?2:s.Style=="Music"||s.Name=="GEAR"||s.Name=="LOFT"?1:0;
        if(floors==0){
            for(int side=-1;side<=1;side+=2){
                Box(t,0,y+.21f,s.Depth/2+side*d/2,w,.42f,.17f,Ivory);
                Box(t,side*w/2,y+.21f,s.Depth/2,.17f,.42f,d,Ivory);
            }
            if(s.Style=="Florist"){
                for(int i=-3;i<=3;i++)
                    Box(t,i*1.25f,y+.51f,s.Depth/2,1.17f,.24f,d-.9f,"769889").transform.localRotation=Quaternion.Euler(0,0,18);
            }else{
                Box(t,0,y+.61f,d*.68f,w*.52f,1.22f,2.4f,ShopMetal);
                for(int i=0;i<6;i++)Box(t,0,y+.17f+i*.17f,d*.68f-1.22f,w*.47f,.07f,.06f,Ivory);
            }
            return;
        }
        int bays=Mathf.Max(3,Mathf.FloorToInt(w/2.5f));
        for(int i=0;i<floors;i++){
            float level=y+i*3;
            Box(t,0,level+1.5f,s.Depth/2,w,3,d,i==0?Ivory:"ECD5B4",i%2==0?"SM_Precast":"SM_Clinker");
            for(int side=-1;side<=1;side+=2){
                float front=s.Depth/2+side*d/2;
                for(int k=0;k<bays;k++){
                    float cx=((k+.5f)/bays-.5f)*w;
                    var glazing=Box(t,cx,level+1.5f,front,w/bays-.44f,1.97f,.11f,"446B78");
                    glazing.GetComponent<Renderer>().sharedMaterial=CoastMaterial(2);
                    Box(t,cx,level+2.52f,front+side*.12f,w/bays-.26f,.095f,.32f,ShopMetal);
                    Box(t,cx,level+2.11f,front+side*.07f,w/bays-.44f,.039f,.06f,ShopMetal);
                    Box(t,cx,level+1.5f,front+side*.07f,.055f,1.97f,.09f,Ivory);
                    Box(t,cx,level+.48f,front,w/bays-.23f,.12f,.44f,s.Color);
                    if(side<0&&s.Style=="Books"){
                        Box(t,cx,level+.85f,front-.24f,w/bays-.4f,.058f,.07f,ShopMetal);
                        for(int n=-2;n<=2;n++)Box(t,cx+n*.17f,level+.68f,front-.24f,.04f,.36f,.04f,ShopMetal);
                    }
                }
            }
            Box(t,0,level+2.9f,s.Depth/2,w+.42f,.2f,d+.42f,s.Color);
        }
        ShopObstacle(t,0,y+1.5f*floors,s.Depth/2,w,3*floors,d);
    }
    void FitRetail(Transform t,StoreSpec s)
    {
        float z=s.Desk+1.85f,w=s.Width-.28f;
        const float u=2.4f, gap=1.36f;
        // Two separate returns leave a framed opening for the future moving door.
        for(int side=-1;side<=1;side+=2){
            float len=w/2-side*u-gap/2;
            Box(t,u+side*(gap+len)/2,Ceiling/2,z,len,Ceiling,.14f,Ivory,"SM_Stucco");
            Box(t,u+side*.69f,1.24f,z-.09f,.09f,2.48f,.13f,ShopMetal);
            float rack=side*(w/2-.34f);
            for(int j=0;j<4;j++){
                Box(t,rack,.23f+j*.61f,z+1.25f,.54f,.07f,1.84f,ShopMetal);
                for(int k=-1;k<=1;k++)Box(t,rack,.49f+j*.61f,z+1.25f+k*.57f,.44f,.44f,.47f,k==0?Oak:"D0AE7E");
            }
        }
        Box(t,u,2.79f,z,gap,.66f,.14f,Ivory);
        Box(t,u,1.24f,z,gap,2.46f,.11f,s.Color);
        Box(t,u,2.42f,z-.1f,1.46f,.10f,.12f,ShopMetal);
        Box(t,u+.47f,1.17f,z-.095f,.16f,.41f,.085f,ShopMetal);
        Box(t,u+.47f,1.3f,z-.145f,.09f,.035f,.023f,"FF724C");
        Box(t,u+.39f,1.06f,z-.18f,.24f,.043f,.10f,"E3BE81");
        Box(t,u,1.8f,z-.07f,.54f,.29f,.04f,ShopMetal);
        Box(t,u,1.8f,z-.10f,.14f,.11f,.03f,"EEC380");
        for(int j=-1;j<=1;j+=2)Box(t,u+.045f*j,1.88f,z-.10f,.022f,.07f,.025f,Ivory);
        Box(t,u,1.92f,z-.10f,.11f,.02f,.025f,Ivory);
        ShopObstacle(t,0,Ceiling/2,z,w,Ceiling,.17f);
        if(s.Style=="Cafe"||s.Style=="Florist"||s.Style=="Books"){
            int count=Mathf.CeilToInt(w/.52f);
            for(int i=0;i<count;i++){
                float x=(i+.5f)*w/count-w/2;
                if(Mathf.Abs(x)<1.69f+w/count*.5f)continue;
                string shade=i%2==0?s.Color:Ivory;
                Box(t,x,2.46f,-.79f,w/count,.075f,1.48f,shade).transform.localRotation=Quaternion.Euler(-11,0,0);
                Box(t,x,2.25f,-1.5f,w/count,.18f,.055f,shade);
            }
            ShopObstacle(t,0,2.42f,-.8f,w,.48f,1.54f);
        }else{
            for(int j=-1;j<=1;j+=2)for(int i=0;i<4;i++)
                Box(t,j*(w/2-.12f-i*.17f),1.25f,-.11f,.076f,2.37f,.22f,Oak);
        }
        foreach(var f in s.Fixtures){
            float x=f.X,p=f.Z,h=1.45f;
            Ground(t,x,p,f.W+.52f,f.D+.52f,.074f,s.Color);
            if(s.Tier>0&&s.Name!="BYTE"&&s.Name!="MOBILE"){
                IslandCase(t,s,f);h=1.55f;
            }else if(s.Style=="Cafe"){
                h=1.05f;
                Shape(t,PrimitiveType.Cylinder,new Vector3(x,.46f,p),new Vector3(.13f,.8f/2,.13f),Hex(ShopMetal));
                Shape(t,PrimitiveType.Cylinder,new Vector3(x,.86f,p),new Vector3(.84f,.04f,.84f),Hex(Oak));
                for(int j=-1;j<=1;j+=2){
                    Box(t,x,.28f,p+j*.52f,.66f,.47f,.31f,s.Color);
                    Box(t,x,.69f,p+j*.65f,.66f,.4f,.07f,Oak);
                    Shape(t,PrimitiveType.Cylinder,new Vector3(x,.97f,p+j*.21f),new Vector3(.14f,.07f,.14f),Hex(Ivory));
                }
            }else if(s.Style=="Florist"){
                Box(t,x,.36f,p,f.W,.59f,f.D,Ivory,"SM_Veneer");
                Box(t,x,.66f,p,f.W+.03f,.05f,f.D+.03f,Ivory,"SM_Precast");
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    float cx=x+i*.31f,cz=p+j*.34f;
                    Shape(t,PrimitiveType.Cylinder,new Vector3(cx,.778f,cz),new Vector3(.203f,.093f,.203f),Hex("C77E58"),"SM_Precast");
                    Shape(t,PrimitiveType.Cylinder,new Vector3(cx,.873f,cz),new Vector3(.211f,.019f,.211f),Hex("955E45"));
                    for(int n=0;n<3;n++)Blossom(t,cx+(n-1)*.059f,.89f,cz+.043f*(n%2),.29f+.12f*Mathf.Cos(i*4+j*3+n*2),i*3+j+n);
                }
            }else if(s.Style=="Music"||s.Style=="Books"){
                h=1.46f;
                Box(t,x,.76f,p,.09f,1.4f,f.D,Oak,"SM_Veneer");
                for(int i=0;i<4;i++){
                    float y=.17f+i*.36f;
                    Box(t,x,y,p,.69f,.04f,f.D,Oak,"SM_Veneer");
                    foreach(int edge in new[]{-1,1}){
                        if(s.Style=="Books")Books(t,x+edge*.285f,y+.02f,p,f.D-.13f,edge,120+i*7+edge);
                        else for(int j=-2;j<=2;j++){
                            float recordZ=p+j*.35f;
                            Box(t,x+edge*.145f,y+.18f,recordZ,.022f,.313f,.313f,(i+j)%2==0?"B87754":s.Color);
                            Shape(t,PrimitiveType.Cylinder,new Vector3(x+edge*.16f,y+.18f,recordZ),new Vector3(.256f,.005f,.256f),Hex(ShopMetal)).transform.localRotation=Quaternion.Euler(0,0,90);
                            Box(t,x+edge*.169f,y+.18f,recordZ,.009f,.065f,.065f,Ivory);
                        }
                    }
                }
                for(int end=-1;end<=1;end+=2)Box(t,x,.76f,p+end*(f.D/2-.022f),.69f,1.4f,.044f,Oak,"SM_Veneer");
            }else{
                Box(t,x,.49f,p,f.W-.13f,.88f,f.D-.12f,s.Color);
                Box(t,x,.96f,p,f.W,.09f,f.D,Ivory);
                for(int j=-1;j<=1;j++){
                    float a=p+j*.59f;
                    if(s.Name=="MOBILE"){
                        Box(t,x,1.027f,a,.125f,.044f,.19f,ShopMetal,"SM_Velour");
                        DisplayProp(t,"Phone",new Vector3(x,1.05f,a),.153f);
                    }else if(s.Name=="BYTE"){
                        Box(t,x,1.1f,a,.13f,.23f,.12f,ShopMetal);
                        Box(t,x,1.3f,a,.08f,.42f,.66f,ShopMetal);
                        Box(t,x-Mathf.Sign(x)*.045f,1.3f,a,.01f,.37f,.6f,j==0?"95CBDB":"6889A2");
                    }else{
                        Box(t,x,1.16f,a,.51f,.31f,.44f,j==0?Oak:ShopMetal);
                        Box(t,x,1.32f,a,.09f,.02f,.45f,"F5D284");
                    }
                }
            }
            ShopObstacle(t,x,h/2,p,f.W,h,f.D);
            Box(t,x,2.92f,p,.04f,.39f,.04f,ShopMetal);
            Box(t,x,2.69f,p,.57f,.12f,.57f,s.Color);
            Box(t,x,2.61f,p,.5f,.045f,.50f,"FFF1C7");
        }
    }
    public IEnumerable<Vector3> EntrySamples()
    {
        foreach(var shop in shops)yield return shop.root.TransformPoint(new Vector3(0,1.57f,1));
    }
    public bool AtStockDoor(Vector3 position)
    {
        foreach(var shop in shops){
            if(string.IsNullOrEmpty(shop.spec.Key))continue;
            var p=shop.root.InverseTransformPoint(position);
            float dz=shop.spec.Desk+1.85f-p.z;
            if(Mathf.Abs(p.x-2.4f)<1.05f&&dz>0&&dz<1.65f)return true;
        }
        return false;
    }
    void Pane(Transform root,float x,float y,float z,float w,float h)
    {
        var panel=Box(root,x,y,z,w,h,.018f,"FFFFFF").GetComponent<Renderer>();
        panel.sharedMaterial=h>1.8f?streetGlass:windowGlass;
        panel.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    Material stripLight;
    void LightStrip(Transform t,float x,float y,float z,float w,float d){
        if(!stripLight){
            stripLight=new Material(Mat(Hex("FFF0CD")));
            stripLight.EnableKeyword("_EMISSION");
            stripLight.SetColor("_EmissionColor",Hex("FFDC91")*.96f);
        }
        var lamp=Box(t,x,y,z,w,.032f,d,"FFE3AE").GetComponent<Renderer>();
        lamp.sharedMaterial=stripLight;
        lamp.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void CaseBase(Transform t,float x,float z,float w,float d,string felt){
        Detail(t,"CaseHD",new Vector3(x,0,z),new Vector3(w,1,d));
        Box(t,x,.992f,z,w-.05f,.005f,d-.06f,felt,"SM_Velour");
        for(int edge=-1;edge<=1;edge+=2){
            Box(t,x+edge*(w/2-.035f),1.004f,z,.013f,.02f,d-.06f,"C59D62");
            Box(t,x+edge*(w/2-.032f),1.53f,z,.022f,.011f,d-.056f,"C59D62");
        }
        for(int edge=-1;edge<=1;edge+=2){
            LightStrip(t,x+edge*(w/2-.012f),.89f,z,.034f,d);
            Pane(t,x,1.26f,z+edge*(d/2-.016f),w-.05f,.5f);
        }
    }
    void Carton(Transform t,float x,float y,float z,int k,string accent){
        Box(t,x,y+.027f,z,.158f,.054f,.084f,"F2EDE3");
        Box(t,x,y+.05f,z,.16f,.011f,.085f,accent);
        ProductLabel(t,x,y+.0563f,z,.158f,.084f,k);
    }
    void IslandCase(Transform t,StoreSpec s,Fixture f){
        float x=f.X,p=f.Z;
        CaseBase(t,x,p,f.W,f.D,"A6AE60");
        foreach(int sign in new[]{-1,1})
            Box(t,x+sign*(f.W/2-.012f),1.26f,p,.018f,.51f,f.D,"FFFFFF").GetComponent<Renderer>().sharedMaterial=windowGlass;
        Box(t,x,1.525f,p,f.W,.013f,f.D,"FFFFFF").GetComponent<Renderer>().sharedMaterial=windowGlass;
        for(int j=-3;j<=3;j++)for(int k=-1;k<=1;k++){
            float a=p+j*f.D/8,b=x+k*.31f;
            CounterSample(t,s,b,a,(j+3)*3+k+1,k<0?-1:1);
        }
    }
    void StoreDisplay(Transform t,StoreSpec s,int side)
    {
        float length=s.Desk-.9f, z=.70f+length/2;
        float width=plan.Rack-plan.Wall,x=side*(s.Width/2-plan.Rack+width/2);
        if(s.Tier>0&&s.Style!="House"){
            // Low merchandising cases. The left glazing and lid are spawned with the network state.
            ShopObstacle(t,x,.8f,z,width,1.58f,length);
            CaseBase(t,x,z,width,length,side<0?"9DAB5E":"556F6A");
            Box(t,x-side*width*.51f,.89f,z,.024f,.048f,length,TierColor(s.Tier));
            if(side>0){
                Box(t,x,1.52f,z,width,.014f,length,"FFFFFF").GetComponent<Renderer>().sharedMaterial=windowGlass;
            }
            for(int div=1;div<5;div++)
                Box(t,x,1.001f,.70f+length*div/5,width-.09f,.012f,.008f,"BB9565");
            for(int j=0;j<12;j++){
                float u=(j+.5f)/12;
                if(side<0?(Mathf.Abs(u-.27f)<.12f||Mathf.Abs(u-.73f)<.12f):Mathf.Abs(u-.5f)<.12f)continue;
                CounterSample(t,s,x,.7f+length*u,j+(side>0?4:0),-side);
            }
            return;
        }
        ShopObstacle(t,x,1.07f,z,width,2.14f,length);
        Box(t,x,.22f,z,width,.34f,length,ShopMetal);
        for(int k=0;k<3;k++){
            float y=.43f+k*.60f;
            Box(t,x,y,z,width,.08f,length,Oak);
            if(s.Style=="Books"){
                Books(t,x-side*(width*.5f-.035f),y+.04f,z,length-.1f,-side,78+k+side*9);
                continue;
            }
            if(s.Tier>0&&k==1)continue;
            if(s.Style=="House"){
                for(int j=0;j<4;j++){
                    float pos=.92f+j*(length-.5f)/3;
                    if(k==0){
                        Box(t,x,y+.14f,pos,.30f,.20f,.44f,Oak);
                        Box(t,x-side*.155f,y+.15f,pos,.014f,.04f,.15f,ShopMetal);
                    }else for(int l=0;l<4;l++)
                        Box(t,x,y+.18f,pos+l*.081f,.22f,.28f,.075f,l%2==0?s.Color:"E5C78F");
                }
                continue;
            }
            int count=Mathf.Max(1,Mathf.FloorToInt(length/.58f));
            for(int j=0;j<count;j++){
                float p=.7f+(j+.5f)*length/count;
                if(s.Style=="Optics"){
                    for(int e=-1;e<=1;e+=2){
                        Shape(t,PrimitiveType.Cylinder,new Vector3(x,y+.155f,p+e*.083f),new Vector3(.148f,.017f,.148f),Hex(j%2==0?ShopMetal:"526B81")).transform.localRotation=Quaternion.Euler(0,0,90);
                        Box(t,x,y+.164f,p,.035f,.025f,.054f,Oak);
                    }
                    continue;
                }
                if(s.Style=="Audio"){
                    Box(t,x,y+.25f,p,.29f,.42f,.31f,ShopMetal,"SM_Canvas");
                    for(int k2=0;k2<2;k2++)
                        Shape(t,PrimitiveType.Cylinder,new Vector3(x-side*.15f,y+.16f+k2*.19f,p),new Vector3(.16f,.018f,.16f),Hex(k2==0?"151D24":Oak)).transform.localRotation=Quaternion.Euler(0,0,90);
                    continue;
                }
                if(s.Style=="Bakery"){
                    Box(t,x,y+.072f,p,.39f,.05f,.51f,Oak);
                    for(int b=-1;b<=1;b++)Shape(t,PrimitiveType.Sphere,new Vector3(x,y+.17f,p+b*.147f),new Vector3(.31f,.16f,.14f),Hex(b==0?"CA854B":"F3BE77"));
                    continue;
                }
                if(s.Style=="GalleryPrint"){
                    Box(t,x,y+.27f,p,.08f,.46f,.46f,Oak);
                    Box(t,x-side*.05f,y+.27f,p,.023f,.4f,.4f,Ivory);
                    Box(t,x-side*.07f,y+.27f,p,.028f,.23f,.23f,j%2==0?"428186":"DB9154").transform.localRotation=Quaternion.Euler(15*j,0,0);
                    continue;
                }
                if(s.Style=="Music"){
                    Box(t,x,y+.245f,p,.09f,.41f,.41f,(j+k)%2==0?"CE915F":s.Color);
                    Shape(t,PrimitiveType.Cylinder,new Vector3(x-side*.05f,y+.245f,p),new Vector3(.35f,.012f,.35f),Hex("1A242B")).transform.localRotation=Quaternion.Euler(0,0,90);
                    Box(t,x-side*.067f,y+.245f,p,.01f,.09f,.09f,Ivory);
                    continue;
                }
                if(s.Style=="Cafe"||s.Style=="Florist"){
                    Shape(t,PrimitiveType.Cylinder,new Vector3(x,y+.16f,p),new Vector3(.23f,.12f,.23f),Hex(j%2==0?s.Color:Ivory));
                    if(s.Style=="Florist")for(int n=-1;n<=1;n++)Blossom(t,x,y+.25f,p+n*.062f,n==0?.195f:.147f,j+n+3*k);
                    continue;
                }
                bool first=(j+k)%2==0;
                float size=first?.30f:.23f;
                string shade=first?s.Color:"E5C78F";
                Box(t,x,y+.04f+size/2,p,.32f,size,.38f,"FFFFFF","SM_Pack"+((j+k)%4));
                if(s.Name=="GEAR"&&first){
                    Box(t,x,y+.37f,p,.06f,.06f,.17f,ShopMetal);
                    Box(t,x-side*.18f,y+.13f,p,.04f,.15f,.31f,ShopMetal);
                }
                Box(t,x-side*(s.Name=="GEAR"&&first?.205f:.165f),y+.16f,p,.01f,.07f,.17f,Ivory);
            }
        }
        Box(t,x,2.10f,z,width,.08f,length,s.Color);
        if(s.Tier>0){
            string stripe=TierColor(s.Tier);
            Box(t,side*(s.Width/2-plan.Rack-.008f),1.03f,z,.016f,.065f,length,stripe);
            if(side<0)for(int j=-1;j<=1;j+=2)
                Box(t,x,1.33f,z+j*(length-.03f)/2,width,.52f,.03f,ShopMetal);
        }
    }
    Transform DoorLeaf(Shop shop,int side)
    {
        var leaf=new GameObject("Sliding glass").transform;
        leaf.SetParent(shop.root,false);
        float width=plan.Door/2;
        leaf.localPosition=new Vector3(side*width/2,0,-.045f);
        Pane(leaf,0,1.20f,0,width-.06f,2.24f);
        for(int j=-1;j<=1;j+=2)Box(leaf,j*(width-.03f)/2,1.20f,0,.03f,2.24f,.04f,ShopMetal);
        Box(leaf,0,1.05f,0,width,.06f,.024f,"E5C78F");
        Box(leaf,0,.066f,0,width,.028f,.04f,ShopMetal);
        return leaf;
    }
    // Create animated objects and imported multi-material props only after static batching.
    void StaffStores()
    {
        foreach(var shop in shops){
            var s=shop.spec;
            shop.left=DoorLeaf(shop,-1);
            shop.right=DoorLeaf(shop,1);
            shop.leaves=new[]{shop.left,shop.right};
            var lamp=new GameObject("Counter light").transform;
            lamp.SetParent(shop.root,false);
            lamp.localPosition=new Vector3(0,2.77f,s.Desk-.55f);
            shop.warmLight=lamp.gameObject.AddComponent<Light>();
            shop.warmLight.type=LightType.Point;
            shop.warmLight.range=Mathf.Min(7.5f,s.Width*.74f);
            shop.warmLight.color=Hex("FFECCB");
            shop.warmLight.shadows=LightShadows.None;
            shop.warmLight.intensity=1.55f;
            shop.warmLight.enabled=false;
            if(s.Style=="House"||s.Style=="Art")continue;
            var clerk=Avatar(s.Name+" / Clerk",Hex(s.Color),true);
            clerk.SetParent(shop.root,false);
            clerk.localPosition=new Vector3(0,.068f,s.Desk+1.16f);
            clerk.localRotation=Quaternion.Euler(0,180,0);
            DisplayProp(shop.root,s.Name=="MOBILE"?"Phone":"Laptop",new Vector3(-.84f,1.16f,s.Desk+.32f),s.Name=="MOBILE"?.19f:.40f);
        }
    }
    public void UpdateDoors(Vector3 player,Dictionary<string,Transform> peers)
    {
        foreach(var shop in shops){
            float distance2=(player-shop.root.position).sqrMagnitude;
            if(shop.warmLight.enabled!=(distance2<225f))shop.warmLight.enabled=distance2<225f;
            if(distance2>900f&&shop.slide==0)continue;
            bool open=shop.NearDoor(player);
            if(!open)foreach(var other in peers.Values)
                if(other&&shop.NearDoor(other.position)){open=true;break;}
            var local=shop.root.InverseTransformPoint(player);
            float next=Mathf.MoveTowards(shop.slide,open?1:0,Time.deltaTime*(open?4.5f:2.5f));
            if(Mathf.Abs(local.z)<.56f&&Mathf.Abs(local.x)<plan.Door/2)next=1;
            if(next==shop.slide)continue;
            shop.slide=next;
            float x=plan.Door*(.25f+.5f*Mathf.SmoothStep(0,1,next));
            shop.left.localPosition=new Vector3(-x,0,-.045f);
            shop.right.localPosition=new Vector3(x,0,-.045f);
        }
    }
    public string IndoorShop(Vector3 point)
    {
        foreach(var shop in shops){
            var p=shop.root.InverseTransformPoint(point);
            if(Mathf.Abs(p.x)<shop.spec.Width/2 && p.z>0 && p.z<shop.spec.Depth)return shop.spec.Name;
        }
        return "";
    }
}
