using UnityEngine;

public partial class HarbourWorld
{
    static Parcel[] elevatedRoutes;
    void PrepareLandmarks(){
        elevatedRoutes=System.Array.FindAll(plan.Landmarks,r=>r.Type>=15);
    }
    static bool UpperDeck(float x,float z,out float h){
        h=0;
        if(elevatedRoutes==null)return false;
        foreach(var r in elevatedRoutes){
            float u=Mathf.Abs(x-r.X),v=Mathf.Abs(z-r.Z);
            if(u<=2.12f||u>=5.87f||v>12.5f)continue;
            h=r.Y+.065f+Mathf.SmoothStep(0,3.45f,(12.5f-v)/9.5f);return true;
        }
        return false;
    }
    static readonly string[] destinations={
        "Аеродром|Airfield|Lotnisko","Стадіон|Stadium|Stadion","Оглядове колесо|Ferris wheel|Diabelski młyn",
        "Аквапарк|Water park|Aquapark","Термінал|Cargo port|Terminal","Університет|University|Uniwersytet",
        "Обсерваторія|Observatory|Obserwatorium","Ботанічний сад|Conservatory|Ogród botaniczny",
        "Лікарня|Hospital|Szpital","Пожежна частина|Fire station|Straż pożarna","Кінотеатр|Cinema|Kino",
        "Скейт-парк|Skate park|Skatepark","Баскетбол|Basketball|Koszykówka","Маяк|Lighthouse|Latarnia",
        "Пасаж|Arcade|Pasaż","Гараж|Roof garage|Garaż","Верхня галерея|Upper gallery|Górna galeria"};
    static readonly string[] wards={
        "Діловий центр|Downtown|Centrum","Кедрові сади|Cedar Gardens|Ogrody","Старий порт|Old Port|Stary Port",
        "Сонячний берег|Sunset Beach|Słoneczny Brzeg","Тихі двори|Quiet Courts|Zacisze","Верфі|Shipyards|Stocznie",
        "Ліхтарний квартал|Lantern Row|Latarnie","Марина|Marina|Marina","Висоти|Heights|Wzgórza","Південний виїзд|South End|Południe"};
    public void AtlasPlaces(System.Action<float,float,string> place,float zoom){
        bool wide=zoom<2;
        foreach(var r in wide?plan.Boroughs:plan.Landmarks)
            place(r.X,r.Z,r.Name+"|"+(wide?wards:destinations)[r.Type]);
    }
    void ArrivalCircle(Transform t){
        void DiscAt(float diameter,float bottom,float top,string color,string finish){
            Shape(t,PrimitiveType.Cylinder,new Vector3(0,(top+bottom)*.5f,0),new Vector3(diameter,(top-bottom)*.5f,diameter),Hex(color),finish);
        }
        DiscAt(10.2f,-.015f,.088f,"62686C","SM_Tar");
        DiscAt(2.92f,.088f,.32f,"E7D7BF","SM_Precast");
        DiscAt(2.72f,.32f,.36f,"639858","SM_Meadow");
        avenueTrees.Add(t.TransformPoint(Vector3.up*.34f));
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI/16;
            if(i%4==0)GardenBush(t,1.04f*Mathf.Cos(a),1.04f*Mathf.Sin(a),1.21f,.54f,i,.33f);
            if(i%2==0){
                Vector3 A(float theta)=>new Vector3(2.1f*Mathf.Cos(theta),.104f,2.1f*Mathf.Sin(theta));
                Beam(t,A(a),A(a+.19f),.091f,.012f,Ivory);
            }
        }
        
    }
    void Landmarks(Transform sea){
        foreach(var b in plan.Structures)ShopObstacle(sea,b.X,b.Y+b.Length/2,b.Z,b.W,b.Length,b.D);
        foreach(var a in plan.Links){
            bool road=Mathf.Min(a.W,a.D)>=4;
            Ground(sea,a.X,a.Z,a.W,a.D,a.Y+.042f,"FFFFFF",road?"SM_Tar":"SM_Limestone");
            var link=Group("Approach",new Vector3(CityX+a.X,a.Y,a.Z));
            link.rotation=Quaternion.Euler(0,90*a.Front,0);
            float len=a.Front%2==0?a.D:a.W;
            if(a.Type==0||a.Type==1){
                var r=plan.Circles[a.Type];
                for(int sign=-1;sign<=1;sign+=2)for(int j=-3;j<=3;j++)Box(link,j*.88f,.079f,8.48f*sign,.48f,.012f,1.49f,Ivory);
                ArrivalCircle(Group("Roundabout",new Vector3(CityX+r.X,r.Y,r.Z)));
            }
            else if(road){
                for(float z=-len/2+2;z<len/2-1;z+=4)Box(link,0,.079f,z,.105f,.009f,1.8f,"E8C882");
                foreach(int s in new[]{-1,1})Box(link,s*3.13f,.079f,0,.08f,.009f,len,Ivory);
            }
        }
        foreach(var a in plan.Landmarks){
            var t=Group(a.Name,new Vector3(CityX+a.X,a.Y,a.Z));
            t.rotation=Quaternion.Euler(0,90*a.Front,0);
            int i=a.Type;
            float w=a.Half*2,d=a.Length;
            bool asphalt=i==0||i==4||i==9||i>=15;
            Box(t,0,.006f,0,w,.091f,d,asphalt?"59636C":"CCBDA6",asphalt?"SM_Tar":"SM_Limestone");
            if(i>=15){RoofPass(t);continue;}
            if(i==2)continue;
            if(i==0){
                Box(t,-13,2.52f,6,12,5,9,"AAB9BC","SM_Sheet");
                Box(t,-13,2.26f,1.45f,10,4.4f,.12f,"586872","SM_Sheet");
                Box(t,-3,4,7,3,8,3,Ivory,"SM_Precast");
                Box(t,-3,8.9f,7,4,1.82f,4,"386373");
                Box(t,-3,9.95f,7,4.5f,.28f,4.5f,Ivory);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<6;j++)Box(t,s*17,.071f,-8+j*1.03f,3.8f,.02f,.63f,Ivory);
                    Box(t,.01f,.071f,-5.5f+4*s,40,.017f,.13f,Ivory);
                }
                for(int j=-3;j<=3;j++)Box(t,j*4,.071f,-5.5f,2,.016f,.12f,Ivory);
            }else if(i==1||i==12){
                float half=i==1?15:6,deep=i==1?7.4f:4;
                Box(t,0,.059f,0,half*2+.4f,.014f,2*deep+.4f,i==1?"538459":"A45C3C",i==1?"SM_Meadow":"SM_Clay");
                Box(t,0,.074f,0,.09f,.012f,2*deep,Ivory);
                for(int j=0;j<32;j++){
                    float startAngle=j*Mathf.PI/16,b=(j+1)*Mathf.PI/16,r=deep*.29f;
                    Beam(t,new Vector3(r*Mathf.Cos(startAngle),.082f,r*Mathf.Sin(startAngle)),new Vector3(r*Mathf.Cos(b),.082f,r*Mathf.Sin(b)),.088f,.01f,Ivory);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(t,0,.074f,deep*s,half*2,.011f,.09f,Ivory);
                    Box(t,s*half,.074f,0,.09f,.011f,2*deep,Ivory);
                    if(i==1){
                        for(int j=0;j<6;j++){
                            Box(t,0,.24f+j*.225f,s*(8.4f+.62f*j),34,.45f+j*.45f,.68f,"B3AEA1","SM_Precast");
                            for(int k=-3;k<=3;k++)Box(t,4.7f*k,.53f+j*.45f,s*(8.4f+.62f*j),4.3f,.14f,.46f,k%2==0?"346580":"B7453C");
                        }
                        Box(t,0,5.6f,10*s,35,.23f,4.5f,Ivory);
                        for(int j=-2;j<=2;j++)Box(t,j*8,2.8f,s*11.83f,.16f,5.6f,.16f,ShopMetal);
                    }else{
                        Box(t,s*6.4f,1.78f,0,.18f,3.54f,.18f,ShopMetal);
                        Box(t,s*6.28f,3.38f,0,.1f,1.1f,1.84f,Ivory);
                        for(int j=0;j<12;j++){
                            Vector3 Rim(int n)=>new Vector3(s*5.96f+.25f*Mathf.Cos(n*Mathf.PI/6),3.05f,.25f*Mathf.Sin(n*Mathf.PI/6));
                            Beam(t,Rim(j),Rim(j+1),.04f,.04f,"D74A22");
                        }
                    }
                }
            }else if(i==3){
                Box(t,0,.26f,1,16,.47f,9,Ivory);
                Box(t,0,.502f,1,15.4f,.04f,8.4f,"39A9AE");
                if(poolWater)Box(t,0,.536f,1,15.36f,.02f,8.36f,"37A9AE").GetComponent<Renderer>().sharedMaterial=poolWater;
                for(int s=-1;s<=1;s+=2){
                    Box(t,5*s,2.3f,1,.28f,4.6f,.28f,ShopMetal);
                    Vector3 Bend(int j)=>new Vector3(s*(5+1.92f*Mathf.Cos(j*.21f)),4.6f-.123f*j,1+1.92f*Mathf.Sin(j*.21f));
                    for(int j=0;j<32;j++)Beam(t,Bend(j),Bend(j+1),.93f,.31f,s==1?"E6AE39":"2684B8");
                    Box(t,6*s,4.63f,1,2.3f,.19f,1.6f,Ivory);
                }
            }else if(i==4){
                for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++)for(int k=0;k<2;k++){
                    float z=k*6-2;
                    Box(t,s*6,1.19f+j*2.31f,z,4.93f,2.27f,5.9f,(j+k+s+1)%3==0?"B45334":j==1?"CEA146":"467786","SM_Sheet");
                    for(int n=-1;n<=1;n+=2)Box(t,s*6+n*1.48f,1.18f+j*2.31f,z-2.99f,.056f,2.1f,.06f,ShopMetal);
                }
            }else if(i==6||i==13){
                bool tower=i==13;
                int floors=tower?7:3;
                for(int j=0;j<floors;j++){
                    float diameter=6.5f-j*(tower?.49f:0);
                    Shape(t,PrimitiveType.Cylinder,new Vector3(0,j*2.3f+1.18f,1),new Vector3(diameter,1.15f,diameter),tower&&j%2==1?Hex("BD4438"):Hex(Ivory),"SM_Render");
                }
                if(tower){
                    Box(t,0,17,1,2.4f,1.8f,2.4f,"FFE199");
                    Shape(t,PrimitiveType.Cylinder,new Vector3(0,18,1),new Vector3(3.9f,.19f,3.9f),Hex("B74838"));
                }else{
                    Shape(t,PrimitiveType.Sphere,new Vector3(0,6.91f,1),Vector3.one*6.62f,Hex("8FA8AD"));
                    Beam(t,new Vector3(0,7,1),new Vector3(0,10.8f,-2.5f),.88f,.88f,ShopMetal);
                }
            }else if(i==7){
                for(int s=-1;s<=1;s+=2){
                    float x=4.6f*s;
                    Box(t,x,1.42f,.6f,4.5f,2.8f,8,"528C80");
                    for(int k=-1;k<=1;k+=2)Box(t,x+k*1.12f,3.41f,.6f,2.57f,.14f,8,"82B9B0").transform.localRotation=Quaternion.Euler(0,0,-k*29);
                    for(int j=-3;j<=3;j++)Box(t,x-s*2.28f,1.42f,.6f+j*1.28f,.075f,2.84f,.07f,Ivory);
                    for(int j=-2;j<=2;j++)GardenBush(t,x-s*2.8f,j*1.56f,.91f,.82f,j);
                }
            }else if(i==11){
                for(int s=-1;s<=1;s+=2)for(int j=0;j<18;j++){
                    float h=.075f+1.7f*j*j/324;
                    Box(t,s*(3.28f+.2f*j),h/2,0,.204f,h,6,"AC8861","SM_Teak");
                }
            }else CivicFront(t,i,w-2,d-3.2f);
        }
    }
    void CivicFront(Transform t,int i,float w,float d){
        float h=i==8?14:i==9?6:i==10?8:10,front=1.1f-d/2;
        Box(t,0,h/2,1.1f,w,h,d,Ivory,i==5?"SM_Ashlar":i==9?"SM_Clinker":"SM_Precast");
        Box(t,0,h+.1f,1.1f,w+.45f,.22f,d+.42f,ShopMetal);
        int bays=i==9?3:Mathf.FloorToInt(w/2.42f);
        for(int j=0;j<bays;j++){
            float x=w*((j+.5f)/bays-.5f);
            if(i==9){
                Box(t,x,2.18f,front-.09f,w/bays-.52f,4.24f,.18f,"AD3B30","SM_Sheet");
                Box(t,x,2.89f,front-.2f,w/bays-.79f,.69f,.07f,"344D56");
            }else{
                for(float y=1.5f;y<h-1;y+=3.21f){
                    float depth=i==5?.13f:.07f;
                    var pane=Box(t,x,y,front-.11f,w/bays-.32f,2.38f,depth,"355563");
                    pane.GetComponent<Renderer>().sharedMaterial=CoastMaterial(8);
                }
                if(i==5)Shape(t,PrimitiveType.Cylinder,new Vector3(x,3.8f,front-1.09f),new Vector3(.42f,3.8f,.42f),Hex(Ivory),"SM_Ashlar");
            }
        }
        for(int s=-1;s<=1;s+=2){
            for(float y=1.72f;y<h-1;y+=3.18f)
                for(int j=-1;j<=1;j++){
                    var a=Box(t,s*(w/2+.03f),y,1.1f+j*d*.29f,.08f,1.91f,d*.22f,"345965");
                    a.GetComponent<Renderer>().sharedMaterial=CoastMaterial(2);
                }
            Box(t,2.3f*s,h+.54f,1.1f,2,.8f,1.6f,"7D9291","SM_Sheet");
        }
        if(i==5)Box(t,0,7.77f,front-.97f,w,.42f,2.15f,Ivory,"SM_Ashlar");
        if(i==8){
            Box(t,0,h-2,front-.39f,3.5f,3.5f,.28f,Ivory);
            Box(t,0,h-2,front-.6f,2.7f,.78f,.16f,"BB3236");
            Box(t,0,h-2,front-.6f,.78f,2.7f,.17f,"BB3236");
        }
        if(i!=9){
            Box(t,0,3.18f,front-.83f,w*.72f,.24f,1.85f,i==10?"AB4136":"346867","SM_Render");
            Box(t,0,1.45f,front-.27f,2.65f,2.85f,.15f,ShopMetal);
            foreach(int s in new[]{-1,1})Box(t,.645f*s,1.41f,front-.37f,1.19f,2.62f,.06f,"4C7381");
        }
        if(i==10){
            Box(t,0,4.19f,front-.27f,w*.8f,1.66f,.28f,"8B3234");
            for(int j=-9;j<=9;j++)Box(t,.48f*j,3.61f,front-.45f,.11f,.11f,.08f,"FFE8A3");
            for(int j=-2;j<=2;j++)Box(t,j*1.41f,4.38f,front-.45f,.68f,.65f,.06f,"EFB35D").transform.localRotation=Quaternion.Euler(0,0,45);
        }
    }
    void RoofPass(Transform t){
        Box(t,0,3.25f,0,4.3f,.42f,6,"9C9D95","SM_Precast");
        ShopObstacle(t,0,3.25f,0,4.3f,.42f,6);
        for(int s=-1;s<=1;s+=2){
            Vector3 Point(float x,float z)=>new Vector3(s*x,.065f+Mathf.SmoothStep(0,3.45f,(12.5f-Mathf.Abs(z))/9.5f),z);
            var deck=new Vector3[102];
            for(int k=0;k<=50;k++){
                float z=k*.5f-12.5f;
                deck[k*2]=Point(2.12f,z);deck[k*2+1]=Point(5.87f,z);
                if(k==50)break;
                foreach(float x in new[]{2.12f,5.87f}){
                    var a=Point(x,z);var b=Point(x,z+.5f);float h=.5f*(a.y+b.y);
                    Box(t,s*x,h*.5f,z+.25f,.2f,h,.506f,"AAA89E","SM_Precast");
                    Beam(t,a+Vector3.up*.89f,b+Vector3.up*.89f,.095f,.095f,"E0A73C");
                    if(k%3==0)Box(t,a.x,a.y+.45f,z,.095f,.91f,.095f,ShopMetal);
                }
                if(k%4<2)Beam(t,Point(4,z)+Vector3.up*.016f,Point(4,z+.5f)+Vector3.up*.016f,.085f,.016f,Ivory);
            }
            SurfaceStrip(t,"Roof ramp",deck,SurfaceMat(Color.white,"SM_Tar",Vector3.one*3));
            for(int k=-1;k<=1;k++)Box(t,0,3.025f,k*2,.18f,.035f,.09f,Ivory);
        }
    }
    void FerrisWheel(){
        var site=System.Array.Find(plan.Landmarks,r=>r.Type==2);
        if(site==null)return;
        var t=Group("Seafront wheel",new Vector3(CityX+site.X,site.Y,site.Z));
        t.rotation=Quaternion.Euler(0,site.Front*90,0);
        zoneRoots[t.gameObject]=CityZone;
        for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)
            Beam(t,new Vector3(k*2.7f,0,1+s*3.82f),new Vector3(0,11,1+s*1.25f),.36f,.42f,"F3D499");
        var rotor=new GameObject("Rim").transform;rotor.SetParent(t,false);rotor.localPosition=new Vector3(0,11,1);
        Vector3 Radius(int j,float r,float side)=>new Vector3(r*Mathf.Cos(j*Mathf.PI/24),r*Mathf.Sin(j*Mathf.PI/24),side);
        for(int j=0;j<48;j++){
            for(int s=-1;s<=1;s+=2){
                Beam(rotor,Radius(j,8.8f,s),Radius(j+1,8.8f,s),.15f,.15f,Ivory);
                if(j%3==0)Beam(rotor,new Vector3(0,0,s),Radius(j,8.8f,s),.056f,.062f,"C6DBD8");
            }
            if(j%3!=0)continue;
            Beam(rotor,Radius(j,8.8f,-1),Radius(j,8.8f,1),.1f,.1f,ShopMetal);
            var pod=new GameObject("Cabin").transform;pod.SetParent(rotor,false);pod.localPosition=Radius(j,8.8f,0);
            Box(pod,0,-1.35f,0,1.42f,.66f,1.58f,j%2==0?"CE5240":"288287");
            Box(pod,0,-.64f,0,1.32f,.83f,1.48f,"415F6C");
            Box(pod,0,-.16f,0,1.47f,.18f,1.61f,Ivory);
        }
        rotor.gameObject.AddComponent<HarbourWheel>();
    }
}
