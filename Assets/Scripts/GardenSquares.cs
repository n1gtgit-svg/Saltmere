using UnityEngine;

public partial class HarbourWorld
{
    Material poolWater;
    void PublicSpaces(Transform sea){
        ResidentialGardens(sea);
        DistrictDetails();
        var ripple=Resources.Load<Shader>("PoolRipple");
        if(ripple&&ripple.isSupported){
            poolWater=new Material(ripple);
            poolWater.SetTexture("_BumpMap",TextureAsset("SM_Swell_Normal"));
        }
        Landmarks(sea);
        WardDetails();
        CoastalGardens();
        foreach(var path in plan.Greenways)Ground(sea,path.X,path.Z,path.W,path.D,path.Y+.045f,"E6D8C6","SM_Limestone");
        foreach(var court in plan.Courts)Courtyard(court);
        foreach(var park in plan.Parks){
            var t=Group("Garden square",new Vector3(CityX+park.X,park.Y,park.Z));
            Garden(t,park.Type);
        }
        foreach(var curb in plan.Forecourts)
            if(!roadFields.ContainsKey((int)curb.Y))Ground(sea,curb.X,curb.Z,curb.W,curb.D,curb.Y+.052f,"FFFFFF","SM_Tar");
        for(int i=-3;i<=3;i++)
            Paint(sea,424+i*2.7f,-253.8f,.092f,4.58f,8.084f,"F5E9D1");
        Paint(sea,424,-251.5f,16.3f,.095f,8.084f,"F5E9D1");
        foreach(var jump in plan.Jumps)LoadingCourt(sea,jump);
    }
    void Garden(Transform t,int kind){
        const string metal="33504A";
        for(int s=-1;s<=1;s+=2){
            for(int j=-1;j<=1;j+=2){
                void Fence(Vector3 a,Vector3 b){
                    int n=Mathf.CeilToInt((b-a).magnitude/1.94f);
                    for(int k=0;k<=n;k++){
                        Vector3 p=Vector3.Lerp(a,b,k/(float)n);
                        Box(t,p.x,.44f,p.z,.084f,.94f,.084f,metal);
                        Box(t,p.x,.93f,p.z,.117f,.046f,.117f,"BAA374");
                    }
                    foreach(float y in new[]{.22f,.81f})
                        Beam(t,a+Vector3.up*y,b+Vector3.up*y,.047f,.055f,metal);
                    for(int k=1;k<n*6;k++)if(k%6!=0){
                        var p=Vector3.Lerp(a,b,k/(6f*n));Box(t,p.x,.515f,p.z,.026f,.61f,.026f,metal);
                    }
                }
                if(kind!=4&&kind!=6)Fence(new Vector3(10*s,0,1.65f*j),new Vector3(10*s,0,7.97f*j));
                if(kind!=3&&kind!=5)Fence(new Vector3(1.65f*s,0,8*j),new Vector3(9.92f*s,0,8*j));
                if(kind==4||kind==6)Box(t,s*10,.39f,j*4.81f,.35f,.78f,6.32f,"538052","SM_Canopy");
                if(kind==3||kind==5)Box(t,s*5.79f,.31f,j*8,8.27f,.62f,.34f,"D2C7AE","SM_Ashlar");
                var trunk=t.TransformPoint(new Vector3(7.5f*s,0,5.3f*j));
                if(kind==2&&j==1)Palm(t,7.5f*s,5.3f*j);else avenueTrees.Add(trunk);
                StreetSeat(t,3.8f*s,6.38f*j,j);
                for(int n=0;n<6;n++){
                    float a=2.4f*n;
                    Shape(t,PrimitiveType.Sphere,new Vector3(7.5f*s+Mathf.Cos(a)*.95f,.265f,5.3f*j+Mathf.Sin(a)*.95f),
                        new Vector3(.94f,.55f,.81f),Hex(n%2==0?"678744":"527644"),"SM_Canopy");
                }
            }
            StreetLamp(t,s*6.8f,-s*1.95f,s);
            LitterBin(t,5.42f*s,6.5f*s);
            Ground(t,s*7.5f,0,5.12f,2.4f,.046f,"E6D8C6","SM_Limestone");
            Ground(t,0,s*6.5f,2.4f,3.12f,.046f,"E6D8C6","SM_Limestone");
        }
        // A shaded circular walk, flush at the four entrances.
        void Disc(float x,float y,float z,float w,float h,float d,string tint,string finish=null){
            var disc=Shape(t,PrimitiveType.Cylinder,new Vector3(x,y,z),new Vector3(w,h*.5f,d),Hex(tint),finish);
            if(poolWater&&(tint=="459B98"||tint=="64C4B9")){
                var renderer=disc.GetComponent<Renderer>();
                renderer.sharedMaterial=poolWater;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                if(kind==0&&tint=="459B98"){
                    var props=new MaterialPropertyBlock();props.SetFloat("_Jets",1);renderer.SetPropertyBlock(props);
                }
            }
        }
        if(kind>=3){Landmark(t,kind);return;}
        Disc(0,.011f,0,11.38f,.06f,11.38f,"E6D8C6","SM_Limestone");
        if(kind==2){
            Disc(0,.19f,0,4.2f,.34f,4.2f,"BCB49D","SM_Precast");
            Disc(0,.36f,0,3.94f,.04f,3.94f,"644634");
            for(int i=0;i<42;i++){
                float a=i*2.4f,r=.27f*Mathf.Sqrt(i);
                Blossom(t,Mathf.Cos(a)*r,.38f,Mathf.Sin(a)*r,.36f+.2f*Mathf.Cos(i*2),i);
            }
            return;
        }
        float w=kind==1?6.06f:4.1f,d=kind==1?4.5f:4.1f;
        Disc(0,.078f,0,w,.088f,d,"D6C7AB","SM_Precast");
        Disc(0,.125f,0,w-.35f,.012f,d-.35f,"72B9AF","SM_Limestone");
        for(int i=0;i<64;i++){
            float a=i*Mathf.PI/32;
            float rx=w*.5f-.102f,rz=d*.5f-.102f;
            var edge=Box(t,rx*Mathf.Cos(a),.25f,rz*Mathf.Sin(a),.218f,.34f,.103f*Mathf.Sqrt(rx*rx*Mathf.Sin(a)*Mathf.Sin(a)+rz*rz*Mathf.Cos(a)*Mathf.Cos(a)),"E9DABF","SM_Precast");
            edge.transform.localRotation=Quaternion.Euler(0,-Mathf.Atan2(rx*Mathf.Sin(a),rz*Mathf.Cos(a))*Mathf.Rad2Deg,0);
        }
        Disc(0,.326f,0,w-.42f,.04f,d-.42f,"459B98");
        if(kind==1){
            for(int n=0;n<18;n++){
                float a=n*2.4f;
                Disc(Mathf.Cos(a)*1.87f,.354f,Mathf.Sin(a)*1.17f,.26f,.015f,.22f,n%2==0?"739448":"587834");
            }
        }else{
            Disc(0,.66f,0,.39f,.68f,.39f,"BBAB8A","SM_Precast");
            Disc(0,1,0,1.48f,.15f,1.48f,"E8DDC6","SM_Precast");
            Disc(0,1.088f,0,1.34f,.04f,1.34f,"64C4B9");
            t.gameObject.AddComponent<FountainFlow>();
        }
    }
    void LoadingCourt(Transform sea,Parcel j){
        int sign=j.Front;
        var t=Group("Delivery yard",new Vector3(CityX+j.X,j.Y,j.Z));
        Ground(t,-sign*.5f,0,37,7.6f,.044f,"E6D8C6","SM_Pavement");
        var ramp=new Vector3[50];
        for(int i=0;i<=24;i++){
            float u=i/24f;
            var center=new Vector3(sign*(-12+u*6),.05f+1.4f*u*u,0);
            ramp[i*2]=center-Vector3.forward*2.65f;ramp[i*2+1]=center+Vector3.forward*2.65f;
            if(i==0)continue;
            for(int s=-1;s<=1;s+=2){
                int k=i*2+(s>0?1:0);
                Beam(t,ramp[k-2],ramp[k],.088f,.063f,"D7A343");
                float height=.037f+1.4f*(u-.021f)*(u-.021f);
                Box(t,center.x-sign*.125f,.041f+height*.5f,s*2.58f,.25f,height,.14f,"9F9C91","SM_Precast");
            }
        }
        SurfaceStrip(t,"Warehouse loading dock",ramp,SurfaceMat(Hex("B8B8AD"),"SM_Precast",Vector3.one*3));
        Box(t,-6*sign,.74f,0,.11f,1.4f,5.25f,"A0998B","SM_Precast");
        for(int k=-4;k<=4;k++){
            Box(t,0,.75f,k*.87f,.082f,1.48f,.082f,ShopMetal);
            if(k<4)Box(t,0,.67f,k*.87f+.435f,.048f,1.15f,.84f,"63817F","SM_Limewash");
        }
        Box(t,0,1.46f,0,.13f,.08f,7.2f,ShopMetal);
        ShopObstacle(t,0,.75f,0,.13f,1.5f,7.2f);
        for(int n=-1;n<=1;n++){
            for(int s=-1;s<=1;s+=2){
                var tip=new Vector3(sign*(-13.4f+n*.74f),.061f,0);
                Beam(t,tip,tip+new Vector3(-sign*.35f,0,s*.92f),.12f,.012f,"EFBA5E");
            }
        }
        if(j.Type==0)return;
        ShopObstacle(t,7*sign,1.26f,0,9,2.55f,7.2f);
        Box(t,7*sign,1.23f,0,9,2.38f,7.2f,"C8B795","SM_Limewash");
        Box(t,7*sign,2.49f,0,9.12f,.21f,7.32f,"BBB6A3","SM_Precast");
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k++){
                float x=7*sign+k*2.65f;
                Box(t,x,1.13f,3.61f*s,2.24f,2.16f,.08f,"485B5C");
                for(int n=1;n<10;n++)Box(t,x,n*.216f,3.66f*s,2.19f,.032f,.05f,"7D8B88");
            }
        }
    }
}
