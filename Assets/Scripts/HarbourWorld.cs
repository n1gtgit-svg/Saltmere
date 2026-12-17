using System.Collections.Generic;
using UnityEngine;

public partial class HarbourWorld : MonoBehaviour
{
    readonly Dictionary<Color,Material> materials = new Dictionary<Color,Material>();
    readonly Dictionary<string,Material> texturedMaterials = new Dictionary<string,Material>();
    readonly Dictionary<string,Texture2D> textures = new Dictionary<string,Texture2D>();
    GameObject characterPrefab;
    bool checkedCharacterPrefab;
    public static readonly string[] Names = {"Bracken","Alder","Reedbank","Silo Vale","Eastmere","Quarry","Foundry","Civic Quay","Shipyard","Airfield","Pine Reach","Orchard","Longwater","Ochre Mesa","Cape Sol"};
    public static int Tier(int n) { n%=15;return n==7?3:n>=5&&n<=10?2:1; }
    public const float CityX=3500, MotelX=2000, PrisonX=2500;
    public const int CityZone=15,MotelZone=16,PrisonZone=17,HomeZone=18;
    public static Vector3 City(float x,float z){return Mathf.Abs(x)>=110?new Vector3(CityX+x+Mathf.Sign(x)*164,x>0?8:3,z-328):new Vector3(CityX+x,0,z);}
    public static Vector3 Motel(float x,float z){return new Vector3(MotelX+x,0,z);}
    public static Vector3 ZoneCentre(int n){return n==CityZone?City(0,0):n==MotelZone?Motel(0,0):n==PrisonZone?new Vector3(PrisonX,0,0):Centre(n);}
    public static string ZoneName(int n){return n==CityZone?"Saltmere Bay":n==MotelZone?"Wayfarer Motel":n==PrisonZone?"Greywatch":Names[Mathf.Clamp(n,0,14)];}
    public static Vector3 Centre(int n) { return new Vector3((n%5-2)*300,0,(n/5-1)*300); }
    static readonly int[] HomeX={18,-34,-18,0,34,-34,-18,0,18,34};
    public static Vector3 Plot(int n) {int slot=n/15;return Centre(n%15)+new Vector3(HomeX[slot],0,slot<5?18:-34);}
    public static Vector3 Cell(int n,int i,int j) { return Plot(n)+new Vector3((i-1.5f)*3,0,(j-1.5f)*3); }
    public static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString("#"+hex,out c); return c; }
    readonly List<Bounds> buildings=new List<Bounds>();
    readonly Dictionary<int,List<Bounds>> homeCameraWalls=new Dictionary<int,List<Bounds>>();
    readonly Dictionary<GameObject,int> zoneRoots=new Dictionary<GameObject,int>();
    int visibleZone=-1;
    static void ClipCamera(Bounds obstacle,Ray ray,ref float distance)
    {
        // Pad by the camera near plane including screen corners, without a minimum
        // boom length that would push the camera through a nearby wall.
        obstacle.Expand(.32f);
        if(obstacle.Contains(ray.origin)){
            distance=0;
            return;
        }
        float hit;
        if(obstacle.IntersectRay(ray,out hit)&&hit>=0)
            distance=Mathf.Min(distance,Mathf.Max(0,hit-.012f));
    }
    readonly Dictionary<Vector2Int,List<Bounds>> cameraGrid=new Dictionary<Vector2Int,List<Bounds>>();
    static int CameraCell(float u){return Mathf.FloorToInt(u/16);}
    void IndexCameraWalls(){
        cameraGrid.Clear();
        foreach(var b in buildings){
            for(int x=CameraCell(b.min.x-.17f);x<=CameraCell(b.max.x+.17f);x++)
            for(int z=CameraCell(b.min.z-.17f);z<=CameraCell(b.max.z+.17f);z++){
                var k=new Vector2Int(x,z);
                if(!cameraGrid.TryGetValue(k,out var group))cameraGrid[k]=group=new List<Bounds>();
                group.Add(b);
            }
        }
    }
    public Vector3 CameraPosition(Vector3 focus,Vector3 desired)
    {
        Vector3 delta=desired-focus;
        float distance=delta.magnitude;
        if(distance<.0001f)return focus;
        var ray=new Ray(focus,delta/distance);
        float ground=focus.x>=2900?PavementHeight(focus.x-CityX,focus.z):0;
        if(focus.y<0&&focus.x>=2900&&ground<=0)ground=-.62f;
        if(focus.x>CityX+297&&focus.x<CityX+340&&focus.z>-300&&focus.z< -284){
            for(float at=.08f;at<distance;at+=.08f){
                Vector3 v=ray.GetPoint(at);
                if(v.y<PavementHeight(v.x-CityX,v.z)+.18f){distance=Mathf.Max(0,at-.08f);break;}
            }
        }else if(ray.direction.y<-.0001f)distance=Mathf.Min(distance,Mathf.Max(0,(focus.y-ground-.23f)/-ray.direction.y));
        for(int x=CameraCell(Mathf.Min(focus.x,desired.x));x<=CameraCell(Mathf.Max(focus.x,desired.x));x++)
        for(int z=CameraCell(Mathf.Min(focus.z,desired.z));z<=CameraCell(Mathf.Max(focus.z,desired.z));z++)
            if(cameraGrid.TryGetValue(new Vector2Int(x,z),out var localWalls))
                foreach(var wall in localWalls)ClipCamera(wall,ray,ref distance);
        foreach(var walls in homeCameraWalls.Values)foreach(var bounds in walls)ClipCamera(bounds,ray,ref distance);
        foreach(var shop in shops){
            // Closed or partly open glass doors also stop the camera.
            // Keep the eye on the inside of the entrance once the player is in the room.
            // A door can close behind the player without sweeping over the camera.
            if((focus-shop.root.position).sqrMagnitude>900)continue;
            var local=shop.root.InverseTransformPoint(focus);
            if(local.z>.22f&&local.z<shop.spec.Depth&&Mathf.Abs(local.x)<shop.spec.Width/2){
                ClipCamera(new Bounds(shop.root.position+Vector3.up*1.17f,new Vector3(plan.Door,2.34f,.04f)),ray,ref distance);
            }
            if(shop.slide>=1)continue;
            foreach(var leaf in shop.leaves)
                ClipCamera(new Bounds(leaf.position+Vector3.up*1.2f,new Vector3(plan.Door/2,2.34f,.04f)),ray,ref distance);
        }
        return ray.GetPoint(distance);
    }
    Material Mat(Color c)
    {
        if(!materials.ContainsKey(c)) { var m=new Material(Shader.Find("Standard")); m.color=c; m.SetFloat("_Glossiness",.16f); materials[c]=m; }
        return materials[c];
    }
    Texture2D TextureAsset(string name)
    {
        if(!textures.ContainsKey(name))
            textures[name]=Resources.Load<Texture2D>("SaltmereVisuals/Textures/"+name);
        return textures[name];
    }
    Material SurfaceMat(Color c,string surface,Vector3 size)
    {
        if(string.IsNullOrEmpty(surface))return Mat(c);
        // Keep the original material colours when an optional texture is unavailable.
        var albedo=TextureAsset(surface+"_BaseColor");
        if(!albedo)return Mat(c);
        if(surface=="SM_HarbourPlaster"||surface=="SM_Clay")size=new Vector3(Mathf.Max(size.x,size.z),size.y,3);
        if(surface.StartsWith("SM_Pack"))size=new Vector3(3,3,3);
        bool flat=size.y<.5f;
        float u=Mathf.Max(.5f,Mathf.Abs(size.x)/3f);
        float v=Mathf.Max(.5f,(flat?Mathf.Abs(size.z):Mathf.Abs(size.y))/3f);
        string key=surface+":"+ColorUtility.ToHtmlStringRGBA(c)+":"+u+":"+v;
        Material m;
        if(!texturedMaterials.TryGetValue(key,out m)){
            m=new Material(Mat(c));m.color=Color.Lerp(c,Color.white,.30f); m.SetFloat("_Glossiness",surface=="SM_Travertine"?.37f:surface=="SM_Veneer"?.26f:surface=="SM_MarinaRoad"?.13f:.07f); m.SetFloat("_Metallic",0f);
            m.mainTexture=albedo;m.mainTextureScale=new Vector2(u,v);
            var normal=TextureAsset(surface+"_Normal");
            if(!normal&&surface=="SM_Sand")normal=TextureAsset("New_T_Dirt_Normal");
            if(normal){m.SetTexture("_BumpMap",normal);m.SetTextureScale("_BumpMap",new Vector2(u,v));m.EnableKeyword("_NORMALMAP");}
            texturedMaterials[key]=m;
        }
        return m;
    }
    readonly Dictionary<PrimitiveType,Mesh> primitiveMeshes=new Dictionary<PrimitiveType,Mesh>();
    GameObject Shape(Transform root,PrimitiveType type,Vector3 position,Vector3 size,Color c,string surface=null)
    {
        GameObject o;
        if(!primitiveMeshes.TryGetValue(type,out var shared)){
            o=GameObject.CreatePrimitive(type);
            primitiveMeshes[type]=o.GetComponent<MeshFilter>().sharedMesh;
            Destroy(o.GetComponent<Collider>());
        }else{
            o=new GameObject("Detail");
            o.AddComponent<MeshFilter>().sharedMesh=shared;
            o.AddComponent<MeshRenderer>();
        }
        o.transform.SetParent(root,false); o.transform.localPosition=position;
        o.transform.localScale=size; o.GetComponent<Renderer>().sharedMaterial=SurfaceMat(c,surface,size); return o;
    }
    GameObject Box(Transform root,float x,float y,float z,float w,float h,float d,string col,string surface=null)
    {return Shape(root,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),Hex(col),surface);}
    Transform Group(string title,Vector3 pos)
    {var t=new GameObject(title).transform;t.SetParent(transform,false);t.position=pos;return t;}
    public void Sign(string title,Vector3 pos,float scale)
    {
        var t=Group(title,pos);var label=t.gameObject.AddComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.text=title;label.characterSize=scale;label.fontSize=44;
        label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;
        label.GetComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("BayLettering")){mainTexture=label.font.material.mainTexture};
    }
    Light sun; Camera viewer;
    public void Generate()
    {
        // A consistent, sunny art direction instead of the rapidly shifting grey prototype lighting.
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=Hex("E5D4C7");RenderSettings.fogDensity=.0068f;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=Hex("A2B6D4");RenderSettings.ambientEquatorColor=Hex("AF9D92");RenderSettings.ambientGroundColor=Hex("756F61");
        RenderSettings.ambientIntensity=.78f;RenderSettings.reflectionIntensity=.74f;
        QualitySettings.shadowDistance=82;QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowCascades=2;
        QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.antiAliasing=2;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        foreach(var light in FindObjectsOfType<Light>())if(light.type==LightType.Directional)light.enabled=false;
        sun=Group("Sun",Vector3.zero).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=Hex("FFD1A0");sun.intensity=1.16f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.73f;sun.shadowBias=.06f;sun.shadowNormalBias=.27f;sun.transform.rotation=Quaternion.Euler(17,-48,0);RenderSettings.sun=sun;
        var skyShader=Resources.Load<Shader>("Afterglow");
        if(skyShader && skyShader.isSupported){
            var sky=new Material(skyShader);
            sky.SetTexture("_Clouds",TextureAsset("SM_Cirrus"));
            sky.SetVector("_SunDir",-sun.transform.forward);
            RenderSettings.skybox=sky;DynamicGI.UpdateEnvironment();
        }

        for(int n=0;n<15;n++)
        {
            var t=Group(Names[n],Centre(n));
            TerrainRelief(t,210,46,46,n+19);
            Ground(t,0,0,90,90,-.025f,Tier(n)==1?"B99B70":Tier(n)==2?"B0A284":"A49A79",Tier(n)==1?"SM_Sand":"New_T_Dirt");
            DistrictLandscape(t,n);
            for(int slot=0;slot<10;slot++){
                var plot=Plot(n+15*slot)-t.position;
                Ground(t,plot.x,plot.z,12,12,.008f,"C2AA83","SM_Sand");
                for(int corner=-1;corner<=1;corner+=2)for(int other=-1;other<=1;other+=2)Box(t,plot.x+corner*5.8f,.18f,plot.z+other*5.8f,.16f,.36f,.16f,"76634D");
                
                for(int side=-1;side<=1;side+=2){Ground(t,plot.x+side*6,plot.z,.10f,12,.019f,"E6D6AD");Ground(t,plot.x,plot.z+side*6,11.9f,.10f,.019f,"E6D6AD");}
            }Ground(t,0,0,90,6,.035f,"AAA59B","SM_Asphalt");
            Ground(t,-9,-18,3,30,.035f,"AAA59B","SM_Asphalt");Ground(t,-9,18,3,30,.035f,"AAA59B","SM_Asphalt");
            for(int j=-4;j<=4;j++)Box(t,j*10,.07f,0,4,.02f,.13f,"E5D9AC");
            Ground(t,18,18,11.8f,11.8f,.016f,"BBA88B","SM_Sand");
            for(int a=-1;a<=1;a+=2){Box(t,18+a*6,.12f,18,.14f,.12f,12,"FFE0A1");Box(t,18,.12f,18+a*6,12,.12f,.14f,"FFE0A1");}
            // Low, sparse scrub at the edges; no decorative trees in the roadway.
            for(int k=0;k<8;k++){
                float x=-40+(k%4)*19,z=k<4?-42:42;
                Shrub(t,x,z,.7f+(k%3)*.2f);
            }
            
        }
        ReadCityPlan();
        BuildCityGround();BuildMotelGround();BuildPrison();
        var lobby=Group("Motel lobby",Motel(0,-6));
        Shell(lobby,1,"ED996E");
        for(int i=0;i<15;i++){var booth=Group("Depot",Centre(i)+new Vector3(0,0,9));Box(booth,0,.7f,0,2.4f,1.4f,1.2f,"547B80");Box(booth,0,2.4f,0,3,.18f,2,"DFA660");}
        BuildStores();
        Ground(transform,CityX-24,0,3,2,.056f,"B85E42");
        Ground(transform,CityX+24,0,3,2,.056f,"377663");
        for(int n=0;n<15;n++){
            var desk=Group("Tax collector",Centre(n)+new Vector3(3,0,4));
            Box(desk,0,.7f,0,1.8f,1.4f,1.0f,"526A67");
            Box(desk,0,1.47f,0,2.05f,.12f,1.18f,"A99878","SM_Pavement");
            Box(desk,0,2.4f,0,2.2f,.16f,1.5f,"526A67");
            
        }
        var station=Group("Police",City(10,-10));if(!FitArchitecture(station,"Police",Vector3.zero,4,2.6f,2)){Box(station,0,1.3f,0,4,2.6f,2,"DFE4DD","SM_Stucco");
        Box(station,0,2.75f,0,4.4f,.3f,2.3f,"477F9B");Glazing(station,0,1.4f,1.03f,2.9f,1.8f,.065f,false,"668E9E");}
        buildings.Add(new Bounds(station.position+Vector3.up*1.3f,new Vector3(4,2.6f,2)));
        for(int i=0;i<2;i++){
            var pt=i==0?City(-24,0):City(60,-35.9f);
            for(int side=-1;side<=1;side+=2){Ground(transform,pt.x+side*1.3f,pt.z,.08f,2.6f,.065f,"E4BF67");Ground(transform,pt.x,pt.z+side*1.3f,2.52f,.08f,.065f,"E4BF67");}
        }
        CityBuildings();
        DressSaltmereBay();
        EquipmentKiosk(Motel(8,4));
        DoorPaths();
        FinishStripes();FinishPaving();roadFields.Clear();
        using(batchMarker.Auto())BatchStaticGeometry();
        PierCarousel();
        FerrisWheel();
        using(modelMarker.Auto())MarinaModels();
        AddSea();
        StaffStores();
        IndexCameraWalls();
        // Props are spawned after batching: their imported meshes can have multiple submeshes.
        DisplayProp(lobby,"Laptop",new Vector3(-1.85f,1.10f,-1.3f),.42f);
        DisplayProp(lobby,"Phone",new Vector3(-1.32f,1.10f,-1.12f),.16f);
        // Static zone roots and batches are isolated. Dynamic players and homes are managed by the client.
        SealScenery();
        foreach(Transform child in transform)if(child!=sun.transform&&!zoneRoots.ContainsKey(child.gameObject))zoneRoots[child.gameObject]=ZoneOf(child.position);
        ShowZone(CityZone);
    }
    void EquipmentKiosk(Vector3 point){
        // Service counter is scenery; the interaction point is on the adjacent path.
        var root=Group("Equipment shop",point+new Vector3(0,0,1.3f));
        Box(root,0,.57f,0,2.1f,1.14f,.7f,"536D74");
        Box(root,0,1.17f,0,2.35f,.13f,.85f,"D6C6A2");
        for(int side=-1;side<=1;side+=2)Box(root,side*.95f,1.9f,0,.09f,1.5f,.09f,"6B7E80");
        Box(root,0,2.65f,0,2.6f,.15f,1.25f,"527B83");
        
    }
    public void ShowZone(int zone)
    {
        if(visibleZone==zone)return;
        visibleZone=zone;
        visibilityDirty=true;
        foreach(var pair in zoneRoots)if(pair.Key)pair.Key.SetActive(pair.Value==zone);
    }
    int ZoneOf(Vector3 p)
    {
        if(p.x>=2900)return CityZone;if(p.x>=2250)return PrisonZone;if(p.x>=1750)return MotelZone;if(p.x>=1250)return CityZone;
        return Mathf.Clamp(Mathf.FloorToInt((p.x+750)/300),0,4)+5*Mathf.Clamp(Mathf.FloorToInt((p.z+450)/300),0,2);
    }
    void BatchStaticGeometry()
    {
        var zones=new Dictionary<Vector3Int,Dictionary<Material,List<CombineInstance>>>();
        var sources=new List<GameObject>();
        foreach(var f in GetComponentsInChildren<MeshFilter>()){
            if(!f.sharedMesh||!f.sharedMesh.isReadable||f.sharedMesh.subMeshCount!=1||f.GetComponent<TextMesh>()||f.GetComponentInParent<ImportedBuildingMarker>())continue;
            var renderer=f.GetComponent<MeshRenderer>();if(!renderer||!renderer.sharedMaterial)continue;
            int zone=ZoneOf(f.transform.position);var mat=renderer.sharedMaterial;
            if(mat==windowGlass||mat==streetGlass||mat==poolWater)continue;
            var loc=f.transform.position;
            var cell=zone==CityZone?new Vector3Int(Mathf.FloorToInt((loc.x-CityX)/CellSize),zone,Mathf.FloorToInt(loc.z/CellSize)):new Vector3Int(0,zone,0);
            if(!zones.ContainsKey(cell))zones[cell]=new Dictionary<Material,List<CombineInstance>>();
            var batches=zones[cell];
            if(!batches.ContainsKey(mat))batches[mat]=new List<CombineInstance>();
            batches[mat].Add(new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix});
            renderer.enabled=false;
            if(f.transform.childCount==0)sources.Add(f.gameObject);
        }
        foreach(var zone in zones)foreach(var pair in zone.Value){
            var obj=Group("Landscape / "+ZoneName(zone.Key.y),Vector3.zero).gameObject;
            var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(pair.Value.ToArray());mesh.UploadMeshData(true);obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=pair.Key;
            // Flat ground doesn't need to cast a shadow, but still receives building/palm shadows.
            if(mesh.bounds.size.y<.03f)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            zoneRoots[obj]=zone.Key.y;
            if(zone.Key.y==CityZone)TrackScenery(obj,mesh.bounds);
        }
        foreach(var source in sources)Destroy(source);
    }
    void TerrainRelief(Transform root,float width,float flatX,float flatZ,int seed)
    {
        const int steps=48,stride=steps+1;
        var vertices=new Vector3[stride*stride];var uv=new Vector2[vertices.Length];var indices=new int[steps*steps*6];int cursor=0;
        for(int z=0;z<=steps;z++)for(int x=0;x<=steps;x++){
            float px=(x/(float)steps-.5f)*width,pz=(z/(float)steps-.5f)*width;
            float edge=Mathf.Max(Mathf.Abs(px)-flatX,Mathf.Abs(pz)-flatZ);
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/34f));
            float relief=(Mathf.PerlinNoise(px*.018f+seed,pz*.018f+seed*3)-.2f)*18f;
            relief+=Mathf.PerlinNoise(px*.05f+seed*2,pz*.05f+7)*2.5f;
            int id=x+z*stride;vertices[id]=new Vector3(px,-.19f+Mathf.Max(0,relief)*fade,pz);uv[id]=new Vector2(x/(float)steps,z/(float)steps);
            if(x<steps&&z<steps){indices[cursor++]=id;indices[cursor++]=id+stride;indices[cursor++]=id+1;indices[cursor++]=id+1;indices[cursor++]=id+stride;indices[cursor++]=id+stride+1;}
        }
        var mesh=new Mesh{name="Procedural terrain"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var land=new GameObject("Desert relief");land.transform.SetParent(root,false);
        land.AddComponent<MeshFilter>().sharedMesh=mesh;land.AddComponent<MeshRenderer>().sharedMaterial=SurfaceMat(Hex("E1C28E"),"SM_Sand",new Vector3(width,.1f,width));
    }
    // Horizontal quads have explicit world-aligned UVs. No stretched cube-face textures or overlapping road faces.
    void Ground(Transform t,float x,float z,float w,float d,float height,string color,string surface=null)
    {
        var point=t.TransformPoint(new Vector3(x,height,z));
        if(Mathf.Abs(point.x-CityX)<550 && Quaternion.Angle(t.rotation,Quaternion.identity)<.01f &&
           (surface==null||surface=="SM_Sand"||surface=="SM_Tar"||surface=="SM_MarinaRoad"||surface=="SM_Limestone"||surface=="SM_Pavement")){
            if(surface=="SM_Pavement"||surface=="SM_Limestone"){
                surface="SM_Limestone";color="E6D8C6";
            }
            bool tar=surface=="SM_MarinaRoad"||surface=="SM_Tar";
            pendingPaving.Add(new Paving{rect=new Rect(point.x-CityX-w*.5f,point.z-d*.5f,w,d),
                level=point.y,material=tar?"SM_Tar":surface,tint=tar?"FFFFFF":color,order=pendingPaving.Count});
            return;
        }
        var mesh=new Mesh{name="Ground tile"};mesh.vertices=new[]{new Vector3(-w/2,0,-d/2),new Vector3(-w/2,0,d/2),new Vector3(w/2,0,d/2),new Vector3(w/2,0,-d/2)};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var tile=new GameObject("Surface / "+(surface??color));tile.transform.SetParent(t,false);tile.transform.localPosition=new Vector3(x,height,z);
        if(surface=="SM_MarinaRoad"){surface="SM_Tar";color="FFFFFF";}
        if(surface!=null){
            float u=w/4f,v=d/4f;
            mesh.uv=new[]{Vector2.zero,Vector2.up*v,new Vector2(u,v),Vector2.right*u};
        }
        tile.AddComponent<MeshFilter>().sharedMesh=mesh;
        tile.AddComponent<MeshRenderer>().sharedMaterial=SurfaceMat(Hex(color),surface,new Vector3(3,.01f,3));
    }
    void DistrictLandscape(Transform t,int n)
    {
        int tier=Tier(n);float elevation=tier==1?1.15f:tier==2?.82f:.6f;
        for(int i=0;i<5;i++)Rock(t,-76+i*37,-70,18+(n+i)%6,(10+(i*3+n)%9)*elevation,12,n*17+i);
        for(int i=0;i<5;i++)Rock(t,-74+i*36,70,12+(i+n)%8,(6+(i*3)%7)*elevation,11,n*23+i);
        for(int i=0;i<12;i++){float x=-62+i*11;Shrub(t,x,48+(i%3)*4,.65f+(i%4)*.18f);}
        // Zone-specific landmarks at the edge, never occupying a buildable address.
        if(tier==1){FitKit(t,"PowerPole",new Vector3(-42,0,-12),1.2f,7,1.2f);FitKit(t,"WaterTank",new Vector3(40,0,-12),2.4f,3,2.4f);}
        else if(tier==2){for(int i=0;i<4;i++)FitKit(t,"Grass",new Vector3(-30+i*20,0,-11),3,.35f,1.5f);FitKit(t,"Bench",new Vector3(-4,0,6),2,.9f,.7f);}
        else {for(int i=0;i<4;i++){Palm(t,-38+i*24,-12);FitKit(t,"Hedge",new Vector3(-38+i*24,0,-9),4,.65f,.7f);}Ground(t,0,6,8,4,.02f,"B0A48D","SM_Pavement");}

    }
    void Rock(Transform t,float x,float z,float wx,float h,float wz,int seed)
    {
        const int sides=9;var v=new Vector3[sides*3+1];var tris=new List<int>();var uv=new Vector2[v.Length];
        for(int j=0;j<3;j++)for(int i=0;i<sides;i++){
            float a=2*Mathf.PI*i/sides;float jitter=.8f+.2f*Mathf.PerlinNoise(seed+i*.43f,j*.55f);
            float taper=j==0?1:j==1?.88f:.45f;v[j*sides+i]=new Vector3(Mathf.Cos(a)*wx*taper*jitter,j*h*.42f+Mathf.Sin(i*2.7f+seed)*.6f,Mathf.Sin(a)*wz*taper*jitter);
            uv[j*sides+i]=new Vector2(i/(float)sides,j*.4f);
            if(j<2){int cur=j*sides+i,nxt=j*sides+(i+1)%sides;tris.AddRange(new[]{cur,cur+sides,nxt,nxt,cur+sides,nxt+sides});}
        }
        v[v.Length-1]=Vector3.up*h;for(int i=0;i<sides;i++)tris.AddRange(new[]{2*sides+i,v.Length-1,2*sides+(i+1)%sides});
        var mesh=new Mesh{name="Eroded sandstone"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        var rock=new GameObject("Sandstone formation");rock.transform.SetParent(t,false);rock.transform.localPosition=new Vector3(x,-2,z);rock.AddComponent<MeshFilter>().sharedMesh=mesh;rock.AddComponent<MeshRenderer>().sharedMaterial=SurfaceMat(Hex("C48C58"),"SM_Sand",new Vector3(wx,h,wz));
    }
    void Shrub(Transform t,float x,float z,float scale)
    {
        // Rounded, low desert plants; intentionally cosmetic, not solid barriers.
        for(int i=0;i<3;i++){float offset=(i-1)*scale*.38f;Shape(t,PrimitiveType.Sphere,new Vector3(x+offset,.23f*scale,z+(i%2)*.24f),new Vector3(.9f,.55f,.85f)*scale,Hex(i%2==0?"808C4D":"9DA05B"),"SM_Leaves");}
    }
    void Palm(Transform t,float x,float z)
    {
        if(OnStreet(t,x,z,.55f))return;
        float height=7.8f+1.26f*Mathf.Sin(x*.42f+z);
        float spread=.94f+.09f*Mathf.Cos(z+3*x);
        Detail(t,"PalmHD",new Vector3(x,0,z),new Vector3(spread,height/8f,spread),x*19+z*13);
    }
    void AddMesh(Transform t,string name,Vector3 position,Mesh mesh,Material mat){var o=new GameObject(name);o.transform.SetParent(t,false);o.transform.localPosition=position;o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;}
    void StreetLamp(Transform t,float x,float z,int side,float baseY=0)
    {
        if(OnStreet(t,x,z,.26f,baseY))return;
        Detail(t,"LanternHD",new Vector3(x,baseY,z),Vector3.one,side<0?180:0);
    }
    void BuildCityGround()
    {
        var t=Group("Saltmere Bay",City(0,0));

        Ground(t,0,0,166,146,.023f,"D7D1C4","SM_Limestone");
        for(int side=-1;side<=1;side+=2){
            Ground(t,0,side*26,165,10,.028f,"E7EAE7","SM_MarinaRoad");
            Ground(t,0,side*70,166,3,.04f,"D9CEB9","SM_Pavement");
            
            for(int i=-5;i<=5;i++){
                if(i%2==0)StreetLamp(t,i*14+3,side*20.8f,side);
            }

            for(int i=-2;i<=2;i++){Ground(t,i*32,side*67.5f,16,2,.028f,"DDC5A4","SM_Pavement");}
        }
        Boulevard(t);
        // Central shopping lane. Width respects shop and police footprints from the server.
        for(int side=-1;side<=1;side+=2)for(int block=-2;block<=2;block++){Ground(t,block*30,side*4.15f,24,1.75f,.036f,"C6B9A5","SM_Pavement");Ground(t,block*30,side*3.2f,24,.16f,.045f,"D6CCB8");}
        Ground(t,0,0,165,6,.028f,"E7EAE7","SM_MarinaRoad");

        for(int i=-3;i<=2;i++){
            // Road corridors run between buildings, not through their centres.
            float x=i*30+15;
            for(int side=-1;side<=1;side+=2){
                // Pedestrian forecourt at GEAR. Keep vehicle lanes away from the counter.
                if(x==-15&&side==1){
                    Ground(t,x,4.15f,8,2.3f,.041f,"E4D7C6","SM_Limestone");
                    Ground(t,x,19.15f,8,3.7f,.042f,"E4D7C6","SM_Limestone");
                }else Ground(t,x,side*12,6,18,.028f,"A5A8A3","SM_MarinaRoad");
                Ground(t,x,side*45.5f,6,29,.028f,"A5A8A3","SM_MarinaRoad");}

        }
        for(int side=-1;side<=1;side+=2){
            Box(t,side*82.75f,-.33f,0,.5f,.64f,146,"D2BE9B","SM_Stucco");
            Box(t,0,-.33f,side*72.75f,166,.64f,.5f,"D2BE9B","SM_Stucco");
        }
        for(int i=-2;i<=2;i++)for(int side=-1;side<=1;side+=2){
            float x=i*30;StreetSeat(t,x+7,side*33,side);LitterBin(t,x+9,side*33);
            FitKit(t,"Hydrant",new Vector3(x+9,0,side*19),.38f,.65f,.38f);
        }
        // Imported bus stop panels can arrive with detached glass parts.
        // Keep this corridor unobstructed until a validated replacement kit ships.
        // Decks start on the sand at the expanded island boundary.
        foreach(var pier in plan.Piers)TimberPier(t,pier);
        
    }
    void Dune(Transform root,float x,float z,float width,float height)
    {
        // Flattened rounded mound: more natural than sharp primitive cubes.
        Shape(root,PrimitiveType.Sphere,new Vector3(x,-.34f,z),new Vector3(width,height*2f,width*.75f),Hex("CBB48C"),"SM_Sand");

    }
    void BuildMotelGround()
    {
        var t=Group("Wayfarer Motel grounds",Motel(0,0));
        TerrainRelief(t,230,44,34,81);
        Ground(t,0,0,86,66,-.02f,"DFBD85","SM_Sand");
        Ground(t,0,8,86,9,.035f,"A5A8A3","SM_MarinaRoad");for(int i=-4;i<=4;i++)Ground(t,i*9,8,4,.13f,.047f,"F3DB99");
        Ground(t,0,-.5f,25,8,.025f,"E1CDB0","SM_Pavement");
        for(int i=-3;i<=3;i++)if(i!=0){
            var room=Group("Motel room "+i,Motel(i*10,-18));if(!FitArchitecture(room,"Motel",Vector3.zero,8,3,6)){BuildingFacade(room,8,6,3,1,i+5,true);
            Box(room,0,2.5f,3.05f,7.8f,.18f,.75f,"5A9B99");
            Box(room,0,1.1f,3.03f,1.25f,2.2f,.08f,"557D80");}
            buildings.Add(new Bounds(room.position+Vector3.up*1.5f,new Vector3(8,3,6)));
        }
        for(int i=0;i<6;i++)Palm(t,-36+i*14,22);
        FitKit(t,"WaterTank",new Vector3(37,0,-24),3,4,3);FitKit(t,"Bench",new Vector3(-8,0,4),2,.9f,.7f);
        
    }
    void BuildPrison()
    {
        var t=Group("Greywatch",new Vector3(PrisonX,0,0));
        TerrainRelief(t,180,28,27,42);
        Ground(t,0,0,54,52,-.02f,"DEC095","SM_Sand");
        Ground(t,0,0,20,21,.03f,"B2ADA2","SM_Pavement");
        // Service location: buildings sit outside the central walking area.
        var gatehouse=Group("Transfer building",t.position+new Vector3(0,0,-18));BuildingFacade(gatehouse,24,6,6,2,6,false);buildings.Add(new Bounds(gatehouse.position+Vector3.up*3,new Vector3(24,6,6)));
        for(int side=-1;side<=1;side+=2){
            Box(t,side*24,1.5f,0,.4f,3,48,"878A86","T_Concrete");
            Box(t,side*18,2.2f,-20,4.5f,4.4f,4.5f,"B1ABA0","T_Concrete");
        }
        
    }
    Material ImportedMaterial(string name)
    {
        string key=(name??"").ToLowerInvariant();string surface="T_Concrete";
        if(key.Contains("brick"))surface="T_RedBrick";
        else if(key.Contains("roof"))surface="T_RoofSlate";
        else if(key.Contains("trim"))surface="T_Trim";
        else if(key.Contains("ornament"))surface="T_Ornaments";
        else if(key.Contains("metal"))surface="T_MetalConcrete";
        else if(key.Contains("glass")||key.Contains("interior")||key.Contains("window"))return Glass("719CA9");
        return SurfaceMat(Color.white,surface,new Vector3(3,3,3));
    }
    Material Glass(string color){return CoastMaterial(2);}
    void Glazing(Transform t,float x,float y,float z,float w,float h,float depth,bool side,string color)
    {
        var obj=Box(t,x,y,z,w,h,depth,"5C8193");obj.GetComponent<Renderer>().sharedMaterial=Glass(color);
    }
    // Architectural solid with inset-looking window panels, raised frames, cornices and roof structures.
    // All details stay inside the server collision footprint, except small overhead trim.
    void BuildingFacade(Transform root,float w,float d,float h,int floors,int seed,bool desert)
    {
        string[] palette=desert?new[]{"EAD1AA","DDB990","E6C7A0","E3D7C1","D1A984"}:new[]{"EAE6D8","DCE4E0","E1D2BF","C9DCDD","EEE3D2"};
        string plaster=palette[Mathf.Abs(seed)%palette.Length];string trim=desert?"F4E2C2":"F1ECE2";string accent=desert?"A57B50":"65A0A3";
        Box(root,0,h/2,0,w-.24f,h,d-.24f,plaster,"SM_Stucco");
        float floorHeight=h/floors;
        // A plinth, full-height columns and a strong parapet define the silhouette.
        Box(root,0,.14f,0,w,.28f,d,"B7AE9B","SM_Pavement");
        for(int side=-1;side<=1;side+=2){
            Box(root,side*(w/2-.23f),h/2,0,.3f,h,d-.08f,trim,"SM_Stucco");
            Box(root,0,h/2,side*(d/2-.2f),w-.2f,.09f,.16f,accent);
            Box(root,0,h+.14f,side*(d/2-.25f),w,.28f,.23f,trim);
            Box(root,side*(w/2-.25f),h+.14f,0,.23f,.28f,d,trim);
        }
        for(int f=0;f<floors;f++){
            float y=f*floorHeight+floorHeight*.56f;float winH=Mathf.Min(floorHeight*.66f,2.4f);int cols=Mathf.Max(2,Mathf.FloorToInt(w/3));int rows=Mathf.Max(2,Mathf.FloorToInt(d/3));
            float step=(w-.65f)/cols,sd=(d-.65f)/rows;
            for(int side=-1;side<=1;side+=2){
                float z=side*(d/2-.06f);float x=side*(w/2-.06f);
                for(int c=0;c<cols;c++){
                    float wx=-w/2+.325f+step*(c+.5f);float ww=step*(desert?.52f:.79f);
                    // On the ground floor leave space for the actual entrance; do not
                    // place a glazing panel directly over the door.
                    if(f==0 && (c==cols/2 || (cols%2==0 && c==cols/2-1)))continue;
                    Box(root,wx,y,z,ww+.19f,winH+.19f,.11f,trim);
                    Glazing(root,wx,y,z+side*.067f,ww,winH,.055f,false,(c+f+seed)%3==0?"8DB4BB":"5C8496");
                    Box(root,wx,y,z+side*.105f,.055f,winH,.035f,"D7E1DC");
                    if(!desert&&f>0&&(c+seed)%2==0){Box(root,wx,y-winH/2-.15f,z+side*.12f,ww+.25f,.12f,.25f,accent);}
                }
                for(int c=0;c<rows;c++){
                    float wz=-d/2+.325f+sd*(c+.5f);float ww=sd*(desert?.48f:.72f);
                    Box(root,x,y,wz,.11f,winH+.19f,ww+.19f,trim);Glazing(root,x+side*.067f,y,wz,.055f,winH,ww,true,"7597A3");Box(root,x+side*.105f,y,wz,.035f,winH,.055f,"D7E1DC");
                }
                Box(root,0,(f+1)*floorHeight-.09f,z,w,.16f,.2f,trim);
                Box(root,x,(f+1)*floorHeight-.09f,0,.2f,.16f,d,trim);
            }
        }
        // The doorway is integrated into the first floor instead of laid over a
        // second glass facade. Purely visual until usable interiors are added.
        for(int side=-1;side<=1;side+=2){
            float z=side*(d/2+.035f);
            Box(root,0,1.14f,z,1.58f,2.28f,.09f,"E6E0D3","SM_Stucco");
            Glazing(root,0,1.12f,z+side*.063f,1.36f,2.12f,.045f,false,"4C7380");
            Box(root,0,1.12f,z+side*.097f,.045f,2.10f,.025f,"D6DDD2");
            Box(root,.43f,1.08f,z+side*.11f,.045f,.17f,.045f,"E5C78F");
            // Single restrained over-door lintel (no overlapping awning meshes).
            Box(root,0,2.38f,z+side*.12f,2.2f,.17f,.28f,accent);
        }
        Box(root,0,h+.08f,0,w,.16f,d,"D0CBC0","SM_Pavement");
        Box(root,w*.22f,h+.55f,-d*.22f,w*.21f,.9f,d*.18f,"B4B8AC","SM_Stucco");
        for(int i=0;i<3;i++)Box(root,w*.22f,h+1.02f,-d*.22f+(i-1)*d*.045f,w*.17f,.04f,.05f,"646F6E");
    }
    bool ImportedBuilding(Transform root,string name,float w,float h,float d)
    {
        var prefab=Resources.Load<GameObject>("SaltmereVisuals/City/"+name);if(!prefab)return false;
        var wrapper=new GameObject("Imported architecture");wrapper.transform.SetParent(root,false);wrapper.AddComponent<ImportedBuildingMarker>();
        var instance=Instantiate(prefab,wrapper.transform,false);Bounds b=new Bounds();bool found=false;
        foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>()){
            if(!found){b=renderer.bounds;found=true;}else b.Encapsulate(renderer.bounds);
            var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=ImportedMaterial(mats[i]?mats[i].name:"");renderer.sharedMaterials=mats;
        }
        foreach(var c in instance.GetComponentsInChildren<Collider>())c.enabled=false;
        if(!found||Mathf.Min(b.size.x,Mathf.Min(b.size.y,b.size.z))<.01f){Destroy(wrapper);return false;}
        Vector3 ratio=new Vector3(w/b.size.x,h/b.size.y,d/b.size.z);Vector3 bottom=root.InverseTransformPoint(new Vector3(b.center.x,b.min.y,b.center.z));
        wrapper.transform.localScale=ratio;wrapper.transform.localPosition=-Vector3.Scale(bottom,ratio);return true;
    }
    bool FitKit(Transform parent,string name,Vector3 foot,float w,float h,float d)
    {
        var prefab=Resources.Load<GameObject>("SaltmereVisuals/CityKit/"+name);if(!prefab)return false;
        var wrapper=new GameObject("Kit / "+name);wrapper.transform.SetParent(parent,false);wrapper.AddComponent<ImportedBuildingMarker>();
        var instance=Instantiate(prefab,wrapper.transform,false);Bounds b=new Bounds();bool found=false;
        foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>()){
            var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh||!renderer.enabled)continue;
            if(!found){b=renderer.bounds;found=true;}else b.Encapsulate(renderer.bounds);
            var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)if(!mats[i]||!mats[i].shader||!mats[i].shader.isSupported)mats[i]=Mat(Hex("A9A39A"));renderer.sharedMaterials=mats;
        }
        foreach(var c in instance.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var rb in instance.GetComponentsInChildren<Rigidbody>(true)){rb.isKinematic=true;rb.detectCollisions=false;}
        if(!found||Mathf.Min(b.size.x,Mathf.Min(b.size.y,b.size.z))<.001f){wrapper.SetActive(false);Destroy(wrapper);return false;}
        Vector3 ratio=new Vector3(w/b.size.x,h/b.size.y,d/b.size.z);Vector3 bottom=wrapper.transform.InverseTransformPoint(new Vector3(b.center.x,b.min.y,b.center.z));
        wrapper.transform.localScale=ratio;wrapper.transform.localPosition=foot-Vector3.Scale(bottom,ratio);return true;
    }
    // Architectural assets must retain their authored aspect ratios. The older FitKit used
    // independent X/Y/Z scaling, which made entrances, windows and stairs enormous.
    // Reject incompatible kits and use the meter-based procedural facade instead.
    bool FitArchitecture(Transform parent,string name,Vector3 foot,float width,float height,float depth)
    {
        var prefab=Resources.Load<GameObject>("SaltmereVisuals/CityKit/"+name);
        if(!prefab)return false;
        var wrapper=new GameObject("Architecture / "+name);
        wrapper.transform.SetParent(parent,false);
        var instance=Instantiate(prefab,wrapper.transform,false);
        Bounds bounds=new Bounds();bool found=false;
        foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true)){
            var filter=renderer.GetComponent<MeshFilter>();
            if(!renderer.enabled||!filter||!filter.sharedMesh)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        if(!found||bounds.size.y<.01f||bounds.size.x<.01f||bounds.size.z<.01f){Destroy(wrapper);return false;}
        float scale=height/bounds.size.y;
        float scaledWidth=bounds.size.x*scale,scaledDepth=bounds.size.z*scale;
        // Architecture must fill most of the plot but may not protrude outside it.
        if(scaledWidth>width*.98f||scaledDepth>depth*.98f||scaledWidth<width*.68f||scaledDepth<depth*.65f){
            Destroy(wrapper);return false;
        }
        wrapper.AddComponent<ImportedBuildingMarker>();
        foreach(var collider in instance.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var rb in instance.GetComponentsInChildren<Rigidbody>(true)){rb.isKinematic=true;rb.detectCollisions=false;}
        foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true)){
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)if(!mats[i]||!mats[i].shader||!mats[i].shader.isSupported)mats[i]=Mat(Hex("D8D2C6"));
            renderer.sharedMaterials=mats;
        }
        Vector3 bottom=wrapper.transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
        wrapper.transform.localScale=Vector3.one*scale;
        wrapper.transform.localPosition=foot-bottom*scale;
        return true;
    }
    // Clear doors, window rhythm and ground-floor commerce at human scale.
    // Art only: original footprint bounds and gameplay colliders are unchanged.
    void CityArchitecturalDetails(Transform root,float width,float depth,float height,int floors,int seed,bool commercial)
    {
        float face=(root.position.z>0)?-1f:1f;
        float z=face*(depth*.5f+.09f);
        string stone=seed%2==0?"E5D6BC":"D5C9B7";
        string metal=seed%2==0?"426C77":"4D655E";
        string bright=seed%2==0?"D0A16B":"8EB7B1";
        // A 1.24 m wide, 2.15 m tall entrance and 2.8 m wide shop glazing.
        Box(root,0,1.20f,z,1.55f,2.4f,.13f,stone,"SM_Stucco");
        Glazing(root,0,1.17f,z+face*.09f,1.24f,2.15f,.065f,false,"476F7B");
        Box(root,0,1.20f,z+face*.15f,.065f,2.12f,.035f,"D6DDD2");
        Box(root,.45f,1.10f,z+face*.20f,.065f,.19f,.065f,"E6C58A");
        Box(root,0,2.68f,z+face*.36f,2.85f,.14f,.78f,metal);
        Box(root,0,2.85f,z+face*.34f,2.9f,.22f,.80f,bright);
        if(commercial){
            for(int side=-1;side<=1;side+=2){
                float x=side*width*.27f;
                Box(root,x,1.36f,z,Mathf.Min(width*.27f,3.8f),2.52f,.14f,stone,"SM_Stucco");
                Glazing(root,x,1.38f,z+face*.09f,Mathf.Min(width*.27f-.20f,3.5f),2.25f,.065f,false,"7199A5");
                Box(root,x,2.75f,z+face*.23f,Mathf.Min(width*.3f,3.9f),.18f,.34f,metal);
            }
        }else{
            // Horizontal balcony slabs and slim guardrails, sized for people, not floors.
            for(int level=1;level<floors;level++){
                float y=level*(height/floors)+.05f;
                for(int side=-1;side<=1;side+=2){
                    float x=side*width*.27f;
                    Box(root,x,y,z+face*.39f,width*.30f,.16f,.85f,stone,"SM_Pavement");
                    Box(root,x,y+.55f,z+face*.78f,width*.30f,.06f,.06f,metal);
                    for(int rail=0;rail<4;rail++){
                        float rx=x+width*.30f*(rail/3f-.5f);
                        Box(root,rx,y+.30f,z+face*.78f,.045f,.55f,.045f,metal);
                    }
                }
            }
        }
        // Roof edge gives the skyline a deliberate silhouette.
        Box(root,0,height+.37f,z-face*.32f,width*.90f,.62f,.22f,stone,"SM_Stucco");
    }
    void CityBuildings()
    {
        foreach(var parcel in plan.Lots){
            if(parcel.Type==29)Worksite(parcel);
            var foot=new Vector3(CityX+parcel.X,parcel.Y,parcel.Z);
            // Paired meshes share the same vertical extent (checked by test_foundation).
            // Camera obstacles must exist before a detailed facade is requested.
            var mesh=Model(FacadeKey(parcel)+"Far").mesh;
            float height=mesh.bounds.size.y;
            buildings.Add(new Bounds(foot+Vector3.up*height*.5f,new Vector3(parcel.W,height,parcel.D)));
        }
        foreach(var b in plan.Blocks){
            var root=Group(b.Model,new Vector3(CityX+b.X,b.Y,b.Z));
            if(b.Open)Arcade(root,0,0);
            else{
                float h=b.Model=="Rows"?11:b.Model=="Grand"?18:b.Model=="Steps"?15:24;
                ShopObstacle(root,0,h/2,0,16,h,14);
            }
        }
    }
    void PromenadeDeck(Transform t,float x,float z,int seaSide)
    {
        Ground(t,x,z,14,4.4f,.06f,"E8DCC8","SM_Limestone");
        float edge=z+seaSide*2.02f;
        ShopObstacle(t,x,.62f,edge,14,1.24f,.32f);
        Box(t,x,.15f,edge,14,.18f,.32f,"C9B89F","SM_Stucco");
        for(int i=-3;i<=3;i++)
            Box(t,x+i*2.28f,.68f,edge,.10f,.88f,.10f,"7B9295");
        Box(t,x,1.16f,edge,13.8f,.08f,.12f,"D6DFDA");
        Box(t,x,.69f,edge,13.8f,.045f,.055f,"7B9295");
        StreetSeat(t,x-2.8f,z-seaSide*1.1f,-seaSide);
        StreetSeat(t,x+2.8f,z-seaSide*1.1f,-seaSide);
    }
    void LandmarkBeacon(Transform t,float x,float z)
    {
        Ground(t,x,z,7.5f,7.5f,.062f,"E4D7C6","SM_Limestone");
        Box(t,x,.28f,z,3.4f,.56f,3.4f,"C9B9A4","SM_Stucco");
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,2.01f,z),new Vector3(.55f,1.45f,.55f),Hex("DCE5E1"),"SM_Stucco");
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,3.62f,z),new Vector3(.22f,.16f,.22f),Hex("7DA9B6"));
        Shape(t,PrimitiveType.Sphere,new Vector3(x,4.04f,z),new Vector3(.52f,.52f,.52f),Hex("A6D1D8"));
        for(int i=0;i<4;i++){
            float a=i*Mathf.PI*.5f;
            Box(t,x+Mathf.Cos(a)*1.5f,.38f,z+Mathf.Sin(a)*1.5f,.65f,.22f,.65f,"9BB07A","SM_Sand");
            Shape(t,PrimitiveType.Sphere,new Vector3(x+Mathf.Cos(a)*1.5f,.72f,z+Mathf.Sin(a)*1.5f),new Vector3(.45f,.36f,.45f),Hex("7EA070"));
        }
    }
    // Visual-only street dressing. No gameplay objects, colliders, or server coordinates are changed.
    // All details are batched alongside static geometry and hidden outside Saltmere Bay.
    void DressSaltmereBay()
    {
        var t=Group("Saltmere Bay / street life",City(0,0));
        // Clear sidewalk strips and sheltered seating along the waterfront; never occupy road lanes.
        for(int side=-1;side<=1;side+=2){
            // Continuous warm-stone esplanade with contrasting paving rhythm.
            Ground(t,0,side*66.4f,165,12.8f,.052f,"E4D7C6","SM_Limestone");

            // The promenade opens directly onto the walkable sand.
            for(int i=-5;i<=5;i++)if(i!=0&&(i!=2||side<0))Palm(t,i*13.8f,side*67);
            for(int i=-2;i<=2;i++){
                float x=i*32;
                if(side>0&&i==1){
                    Ground(t,30,64,8.8f,12,.075f,"D4D5CF","SM_MarinaRoad");
                    Ground(t,37.5f,58.4f,15,7,.074f,"D4D5CF","SM_MarinaRoad");
                    continue;
                }
                PromenadeDeck(t,x,side*66,side);
                for(int j=-1;j<=1;j++){
                    float bx=x+j*3;
                    Box(t,bx,.32f,side*69,.28f,.64f,.28f,"D6C9B4","SM_Stucco");
                    Box(t,bx,.68f,side*69,.36f,.09f,.36f,"7A9B9D");
                }
            }
        }
        // Trading street: alternating paving bands, storefront planters and visual rhythm.
        foreach(var s in plan.Stores){
            if(s.Y>0||Mathf.Abs(s.X)>110||Mathf.Abs(s.Z)<5)continue;
            Ground(t,s.X,s.Z-s.Facing*.72f,s.Width,1.42f,.051f,"D6C7B1","SM_Pavement");
            if(s.Width>=12)for(int side=-1;side<=1;side+=2)
                Planter(t,s.X+side*(s.Width/2-1),s.Z-s.Facing*.76f,.58f);
        }
        // Match the service pads to the existing action markers.
        Ground(t,-15,4,2.85f,1.5f,.054f,"527B83");
        Ground(t,60,-35.9f,2.46f,1.86f,.054f,"437C91");
        for(int s=-1;s<=1;s+=2){
            Ground(t,-15+s*1.36f,4,.065f,1.5f,.058f,"E5C78F");
            Ground(t,s*24,-2.14f,3,.18f,.05f,"F1ECE2");
        }
    }
    void StreetSeat(Transform t,float x,float z,int side)
    {
        for(int i=-2;i<=2;i++)
            Box(t,x,.493f,z+i*.123f,1.96f,.054f,.109f,"BF895A","SM_Teak");
        for(int j=0;j<3;j++)
            Box(t,x,.659f+j*.124f,z+side*(.29f+j*.026f),1.96f,.105f,.052f,"AC754C","SM_Teak").transform.localRotation=Quaternion.Euler(side*11,0,0);
        foreach(int sign in new[]{-1,1}){
            float a=x+.79f*sign;
            Box(t,a,.435f,z,.081f,.066f,.68f,ShopMetal);
            for(int j=-1;j<=1;j+=2){
                Box(t,a,.236f,z+j*.22f,.068f,.42f,.068f,ShopMetal);
                Box(t,a,.063f,z+j*.22f,.154f,.054f,.15f,ShopMetal);
            }
            Beam(t,new Vector3(a,.43f,z+side*.26f),new Vector3(a,.94f,z+side*.395f),.055f,.05f,ShopMetal);
            Box(t,a,.688f,z,.062f,.044f,.53f,ShopMetal);
            Box(t,a,.59f,z-side*.23f,.044f,.195f,.044f,ShopMetal);
        }
    }
    void LitterBin(Transform t,float x,float z){
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,.46f,z),new Vector3(.48f,.415f,.48f),Hex("253137"));
        for(int i=0;i<16;i++){
            float a=i*Mathf.PI/8;
            Box(t,x+.243f*Mathf.Sin(a),.47f,z+.243f*Mathf.Cos(a),.076f,.67f,.024f,"936441","SM_Teak").transform.localRotation=Quaternion.Euler(0,22.5f*i,0);
        }
        foreach(float y in new[]{.1f,.835f})
            Shape(t,PrimitiveType.Cylinder,new Vector3(x,y,z),new Vector3(.552f,.04f,.552f),Hex("49595A"));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,.88f,z),new Vector3(.38f,.008f,.38f),Hex("101B1D"));
    }
    void Planter(Transform t,float x,float z,float scale)
    {
        if(OnStreet(t,x,z,scale))return;
        Box(t,x,.235f*scale,z,1.56f*scale,.47f*scale,1.04f*scale,"333D3F","SM_Render");
        Box(t,x,.5f*scale,z,1.60f*scale,.16f*scale,1.08f*scale,"EFE4CF","SM_Stucco");
        Box(t,x,.58f*scale,z,1.42f*scale,.035f*scale,.95f*scale,"534437");
        var points=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
        for(int i=0;i<32;i++){
            int first=points.Count;
            float a=i*2.4f+x,h=.38f+.33f*Mathf.Sin(3.71f*i)*Mathf.Sin(3.71f*i);
            Vector3 foot=new Vector3(i%4*.32f-.48f,.57f,((i/4)%2)*.34f-.17f);
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var right=new Vector3(dir.z,0,-dir.x)*.085f;
            for(int j=0;j<=4;j++){
                float u=j*.25f;
                Vector3 v=foot+Vector3.up*(h*(1.55f*u-.65f*u*u))+dir*(u*u*.35f);
                for(int s=-1;s<=1;s+=2){
                    points.Add((v+right*s*(.02f+Mathf.Sin(u*Mathf.PI)))*scale);
                    uv.Add(new Vector2((s+1)*.5f,u));
                }
                if(j==4)continue;
                int k=first+j*2;
                faces.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
            }
        }
        int count=points.Count;
        points.AddRange(points.ToArray());uv.AddRange(uv.ToArray());
        for(int i=faces.Count-1;i>=0;i--)faces.Add(faces[i]+count);
        var mesh=new Mesh{name="Agave planter",vertices=points.ToArray(),triangles=faces.ToArray(),uv=uv.ToArray()};
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AddMesh(t,"Agave",new Vector3(x,0,z),mesh,SurfaceMat(Hex("9DC976"),"SM_Leaves",new Vector3(3,3,3)));
    }
    // Fit only the visual child; gameplay coordinates and the actor root remain unchanged.
    bool AttachVisual(Transform parent,GameObject prefab,Vector3 foot,float target,bool fitHeight)
    {
        if(!prefab)return false;
        var visual=new GameObject("Imported visual").transform;visual.SetParent(parent,false);
        var instance=Instantiate(prefab,visual,false);
        foreach(var collider in instance.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var body in instance.GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.detectCollisions=false;}
        foreach(var animator in instance.GetComponentsInChildren<Animator>(true))animator.applyRootMotion=false;
        var renderers=instance.GetComponentsInChildren<Renderer>();
        Bounds bounds=new Bounds();bool found=false;
        foreach(var renderer in renderers){
            if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        float extent=fitHeight?bounds.size.y:Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        Vector3 groundPoint=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        if(fitHeight){
            var rig=instance.GetComponentInChildren<Animator>(true);
            if(rig&&rig.avatar&&rig.avatar.isValid&&rig.isHuman){
                var head=rig.GetBoneTransform(HumanBodyBones.Head);var left=rig.GetBoneTransform(HumanBodyBones.LeftFoot);var right=rig.GetBoneTransform(HumanBodyBones.RightFoot);
                if(head&&left&&right){
                    var ankle=(left.position+right.position)*.5f;float torsoHeight=head.position.y-ankle.y;
                    if(torsoHeight>.01f){extent=torsoHeight*1.14f;groundPoint=new Vector3(ankle.x,ankle.y-torsoHeight*.055f,ankle.z);}
                }
            }
        }
        if(!found||extent<.0001f){Destroy(visual.gameObject);return false;}
        float scale=target/extent;
        Vector3 bottom=visual.InverseTransformPoint(groundPoint);
        visual.localScale=Vector3.one*scale;visual.localPosition=foot-bottom*scale;
        if(fitHeight)parent.gameObject.AddComponent<SaltmereAvatarMotion>().Initialize(parent,instance);
        return true;
    }
    void DisplayProp(Transform parent,string name,Vector3 foot,float size)
    {
        AttachVisual(parent,Resources.Load<GameObject>("SaltmereVisuals/Props/"+name),foot,size,false);
    }
    public Transform Avatar(string id,Color coat,bool useImportedCharacter=false)
    {
        var t=Group(id,Vector3.zero);
        if(useImportedCharacter){
            if(!checkedCharacterPrefab){
                checkedCharacterPrefab=true;
                characterPrefab=Resources.Load<GameObject>("SaltmereVisuals/PlayerAvatar");
                if(!characterPrefab)Debug.LogWarning("Saltmere: optional PlayerAvatar prefab not installed; using original avatar.");
            }
            if(AttachVisual(t,characterPrefab,Vector3.zero,1.86f,true))return t;
        }
        Shape(t,PrimitiveType.Capsule,new Vector3(0,1.02f,0),new Vector3(.7f,.63f,.55f),coat);
        Shape(t,PrimitiveType.Sphere,new Vector3(0,1.88f,0),Vector3.one*.52f,Hex("CB9B79"));
        for(int i=-1;i<=1;i+=2){Box(t,i*.19f,.32f,0,.25f,.64f,.34f,"344754");Box(t,i*.42f,1.12f,0,.17f,.6f,.21f,"C99774");}
        Box(t,0,2.1f,.035f,.55f,.13f,.61f,"364F58");return t;
    }
    public static readonly string[] Paints={"D3B68E","AF6257","6597A5","7C9C74","D7AA59","8993A9"};
    void Shell(Transform t,int level,string colour)
    {
        float h=2.3f+.35f*level;
        Box(t,0,.045f,0,6,.09f,5,"D7C2A3","SM_Pavement");
        Box(t,0,h/2,-2.5f,6,h,.22f,colour,"SM_Stucco");
        for(int side=-1;side<=1;side+=2){
            Box(t,3*side,h/2,0,.22f,h,5,colour,"SM_Stucco");
            Box(t,2.1f*side,h/2,2.5f,1.8f,h,.22f,colour,"SM_Stucco");
            Box(t,2.1f*side,h*.64f,2.64f,1.22f,.95f,.085f,"EEE4D0");Glazing(t,2.1f*side,h*.64f,2.70f,1.05f,.78f,.06f,false,"759BA8");
            Box(t,3.02f*side,h*.65f,-.65f,.10f,.98f,1.6f,"EDE3D1");Glazing(t,3.09f*side,h*.65f,-.65f,.055f,.80f,1.42f,true,"7198A8");
            Box(t,side*2.97f,h+.06f,0,.34f,.23f,5.25f,"F3E7CF");
        }
        // The camera is constrained below the continuous ceiling.
        Box(t,0,h+.08f,0,6.4f,.22f,5.35f,"E2C9A6","SM_Stucco");
        Box(t,0,h+.23f,-2.52f,6.45f,.20f,.22f,"F7ECD9");
        Box(t,0,h-.05f,2.52f,6.1f,.23f,.3f,"F2E5CE");
        Box(t,0,h-.05f,2.85f,2.2f,.13f,.72f,"D8BE94");
        Box(t,-1.85f,.55f,-1.3f,1.6f,1.1f,.8f,"A87954");
        Box(t,-1.85f,1.12f,-1.3f,1.72f,.08f,.88f,"E8D6B6");
        for(int i=1;i<level;i++)Box(t,0,h+.24f+i*.17f,-1.8f,6.25f-i*.4f,.19f,1.7f-i*.19f,colour);
    }
    List<Bounds> ShellCameraBounds(Vector3 p,float h)
    {
        var list=new List<Bounds>();list.Add(new Bounds(p+new Vector3(0,h/2,-2.5f),new Vector3(6,h,.22f)));
        for(int s=-1;s<=1;s+=2){list.Add(new Bounds(p+new Vector3(s*3,h/2,0),new Vector3(.22f,h,5)));list.Add(new Bounds(p+new Vector3(s*2.1f,h/2,2.5f),new Vector3(1.8f,h,.22f)));}
        list.Add(new Bounds(p+new Vector3(0,h+.08f,0),new Vector3(6.4f,.22f,5.35f)));
        list.Add(new Bounds(p+new Vector3(0,h-.05f,2.52f),new Vector3(6.1f,.23f,.3f)));
        list.Add(new Bounds(p+new Vector3(-1.85f,.58f,-1.3f),new Vector3(1.72f,1.16f,.88f)));
        return list;
    }
    public void SyncHomeCameraBounds(Home[] homes)
    {
        homeCameraWalls.Clear();homeCameraWalls[-1]=ShellCameraBounds(Motel(0,-6),2.65f);
        foreach(var home in homes??new Home[0])homeCameraWalls[home.Plot]=ShellCameraBounds(Plot(home.Plot),2.3f+.35f*home.House);
    }
    public void RoleBadge(Transform actor,int role)
    {
        Transform tag=actor.Find("City badge");
        if(role==0){if(tag)tag.gameObject.SetActive(false);return;}
        if(!tag){tag=Box(actor,0,2.55f,0,.4f,.22f,.4f,"FFFFFF").transform;tag.name="City badge";}
        tag.gameObject.SetActive(true);
        tag.GetComponent<MeshRenderer>().sharedMaterial=Mat(Hex(role==2?"558EE1":"D07848"));
    }
    public GameObject Estate(Home h)
    {
        var t=Group("Residence",Plot(h.Plot));string paint=Paints[h.Paint];
        Shell(t,h.House,paint);
        Box(t,4,.85f,-3,1.65f,.2f,1.1f,"A27850");
        for(int side=-1;side<=1;side+=2)Box(t,4+.62f*side,.42f,-3,.18f,.85f,.8f,"5D6768");
        if(h.Fence>0){
            float height=.7f+h.Fence*.4f;
            for(int side=-1;side<=1;side+=2){
                Box(t,side*6,height/2,0,.22f,height,12,paint);
                Box(t,side*3.8f,height/2,-6,4.4f,height,.22f,paint);
            }
            Box(t,0,height/2,6,12,height,.22f,paint);
            for(int i=-6;i<=6;i+=3)for(int side=-1;side<=1;side+=2)
                Box(t,side*6,height/2,i,.37f,height+.22f,.37f,"54676A");
        }
        if(h.Gate>0){
            for(int side=-1;side<=1;side+=2)Box(t,side*1.6f,1.3f,-6,.36f,2.6f,.4f,paint);
            Box(t,0,2.5f+.15f*h.Gate,-6,3.55f,.15f*h.Gate,.38f,paint);
        }
        if(h.Garage>0){float y=1.5f+.32f*h.Garage;Box(t,-4.55f,y,1,2.2f,.25f,3.1f,paint);for(int i=-1;i<=1;i+=2)Box(t,-4.55f+i,y/2,1,.18f,y,3.1f,"617177");}
        if(h.Warehouse>0){for(int i=0;i<h.Warehouse;i++)Box(t,-4.5f,.45f+i*.75f,-3,1.8f,.78f,1.2f,paint);}
        if(h.Lamp>0){for(int i=0;i<h.Lamp;i++){float x=-4+4*i;Box(t,x,1.15f,4.5f,.15f,2.3f,.15f,"59676A");Box(t,x,2.35f,4.5f,.55f,.25f,.55f,"FFDD8D");}}
        if(h.Generator>0){Box(t,4.6f,.5f,1,1.4f,1,1.15f,paint);for(int i=0;i<h.Generator;i++)Box(t,4.2f+i*.37f,1.12f,1,.14f,.38f,.76f,"586774");}
        if(h.Farm>0){Box(t,-2,.12f,-4.4f,2,.22f,1.15f,"825E4C");for(int i=0;i<h.Farm;i++)Box(t,-2.65f+i*.6f,.4f,-4.4f,.32f,.58f,.8f,"83A569");}
        if(h.Decor>0){for(int i=0;i<h.Decor;i++){Box(t,2+i*.6f,.3f,4.5f,.45f,.6f,.45f,paint);Box(t,2+i*.6f,.78f,4.5f,.55f,.45f,.55f,"74926D");}}
        float top=2.3f+.35f*h.House;
        if(h.Foundation>0)Box(t,0,.14f,0,6.45f,.12f*h.Foundation,5.45f,"897B69");
        if(h.Facade>0)for(int j=0;j<h.Facade;j++)for(int side=-1;side<=1;side+=2)
            Box(t,side*3.13f,.65f+j*.52f,0,.12f,.18f,4.85f,paint);
        if(h.Roof>0)for(int j=0;j<h.Roof;j++)Box(t,0,top+.75f+j*.18f,-1.7f,6.6f-j*.25f,.2f,2-j*.15f,paint);
        if(h.Entrance>0){Box(t,0,top,2.9f,2.8f,.22f,.55f+.32f*h.Entrance,paint);
            for(int side=-1;side<=1;side+=2)Box(t,1.35f*side,top/2,2.85f,.14f,top,.14f,paint);}
        if(h.Windows>0)for(int side=-1;side<=1;side+=2){Box(t,2.1f*side,top*.64f,2.73f,1.38f,1.06f,.1f,paint);
            Box(t,2.1f*side,top*.64f,2.8f,1.19f,.85f,.08f,"83ADB4");
            for(int j=0;j<h.Windows;j++)Box(t,2.1f*side-.42f+j*.38f,top*.64f,2.86f,.055f,.85f,.06f,paint);}
        return t.gameObject;
    }
    void Update(){
        if(!sun)return;
        if(!viewer)viewer=Camera.main;if(viewer){viewer.backgroundColor=Hex("9FCEE7");viewer.clearFlags=RenderSettings.skybox?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;}
        Climate();

    }

}
public sealed class ImportedBuildingMarker:MonoBehaviour {}
