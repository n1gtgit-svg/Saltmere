using UnityEngine;

public partial class HarbourWorld
{
    // One shop shell per server lot. Local -Z always faces Market Street.
    // The front 75 cm are reserved for the recessed displays and entrance.
    static float MarketHeight(int floors) => 3.4f+(floors-1)*3.2f;

    void MarketHouse(Transform root,int index,int side,int floors)
    {
        root.localRotation=Quaternion.Euler(0,side>0?0:180,0);
        int style=(index+(side>0?0:2))%3;
        string colour=style==0?"266A73":style==1?"B85E42":"516C58";
        const string stone="F1ECE2", metal="304951";
        float h=MarketHeight(floors);
        Box(root,0,1.7f,.375f,11,3.4f,4.75f,stone,style==1?"T_RedBrick":"SM_Stucco");
        Box(root,0,2.95f,-2.375f,11,.90f,.75f,colour);
        Box(root,0,1.25f,-2.045f,1.64f,2.5f,.09f,metal);
        Glazing(root,0,1.12f,-2.11f,1.38f,2.12f,.04f,false,"527D86");
        Box(root,0,1.12f,-2.15f,.05f,2.12f,.04f,stone);
        Box(root,0,.03f,-2.375f,1.64f,.06f,.75f,"C5B392","SM_Pavement");
        for(int s=-1;s<=1;s+=2){
            Box(root,s*.13f,1.08f,-2.17f,.035f,.46f,.08f,"E5C78F");
            Box(root,s*.97f,1.25f,-2.375f,.30f,2.5f,.75f,stone);
            Box(root,s*5.26f,1.25f,-2.375f,.48f,2.5f,.75f,stone);
            float x=s*3.07f;
            Box(root,x,.235f,-2.375f,3.9f,.47f,.75f,metal);
            Box(root,x,1.485f,-2.04f,3.9f,2.03f,.08f,"355660");
            Box(root,x,2.45f,-2.38f,3.9f,.10f,.60f,"FFE2AB");
            Box(root,x,1.435f,-2.66f,.055f,1.93f,.08f,metal);
            for(int j=0;j<2;j++){
                float y=.47f+j*.79f;
                Box(root,x,y+.04f,-2.36f,3.70f,.08f,.48f,"AE8661");
                for(int k=0;k<4;k++){
                    float px=x+(k-1.5f)*.84f;
                    float size=.24f+.065f*((k+j+index)%4);
                    string paint=(j+k)%2==0?colour:"E5C78F";
                    if(style==2)
                        Shape(root,PrimitiveType.Cylinder,new Vector3(px,y+.08f+size/2,-2.35f),new Vector3(.26f,size/2,.26f),Hex(paint));
                    else {
                        Box(root,px,y+.08f+size/2,-2.35f,.48f,size,.30f,paint);
                        Box(root,px,y+.1f+size,-2.35f,.51f,.04f,.32f,stone);
                    }
                }
            }
            if(style==0) CanvasShade(root,x,colour);
            if(style==1)for(int k=0;k<8;k++)
                Box(root,x+(k-3.5f)*.48f,2.72f,-3.15f,.10f,.21f,.80f,"AE8661");
            if(style==2)Box(root,x,2.61f,-3.14f,3.9f,.12f,.78f,stone);
        }
        Box(root,0,2.95f,-2.81f,1.96f,.56f,.12f,metal);
        for(int i=-1;i<=1;i++)
            Box(root,i*.37f,2.95f,-2.89f,.18f,.18f,.04f,"E5C78F").transform.localRotation=Quaternion.Euler(0,0,45);
        if(floors>1){
            Box(root,0,5,0,11,3.2f,5.5f,stone,"SM_Stucco");
            for(int s=-1;s<=1;s+=2)for(int k=-2;k<=2;k++){
                float x=k*2.08f;
                Box(root,x,5,s*2.79f,1.62f,1.94f,.08f,metal);
                Glazing(root,x,5,s*2.85f,1.45f,1.78f,.04f,false,"7597A3");
                Box(root,x,5,s*2.89f,.055f,1.78f,.04f,stone);
                Box(root,x,3.95f,s*2.88f,1.85f,.16f,.26f,colour);
            }
        }
        Box(root,0,h+.09f,0,11.18f,.18f,5.76f,stone);
        Box(root,0,h+.29f,-2.61f,11,.22f,.22f,colour);
    }

    // Quarter barrel with an underside, so the awning reads from street level too.
    static Mesh shadeMesh;
    void CanvasShade(Transform root,float x,string colour)
    {
        if(!shadeMesh){
            const int steps=10, count=2*(steps+1);
            var vertices=new Vector3[2*count];
            var uv=new Vector2[vertices.Length];
            var triangles=new int[steps*12];
            int p=0;
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps,a=t*Mathf.PI*.5f;
                for(int j=0;j<2;j++){
                    int k=2*i+j;
                    vertices[k]=vertices[k+count]=new Vector3((j-.5f)*3.9f,.63f*Mathf.Cos(a),-.91f*Mathf.Sin(a));
                    uv[k]=uv[k+count]=new Vector2(j,t);
                }
                if(i==steps)continue;
                int b=i*2;
                foreach(int v in new[]{0,1,2,2,1,3,2+count,1+count,count,3+count,1+count,2+count})
                    triangles[p++]=b+v;
            }
            shadeMesh=new Mesh{name="Market canopy",vertices=vertices,uv=uv,triangles=triangles};
            shadeMesh.RecalculateNormals();
            shadeMesh.RecalculateTangents();
        }
        AddMesh(root,"Canvas shade",new Vector3(x,2.61f,-2.75f),shadeMesh,Mat(Hex(colour)));
        Box(root,x,2.54f,-3.66f,3.9f,.14f,.035f,"F1ECE2");
    }

    void CoastalBalconies(Transform t,int floors,int side,int index)
    {
        string trim=index%2==0?"304951":"527B83";
        for(int f=1;f<floors;f++){
            float y=f*3.1f;
            for(int k=-1;k<=1;k+=2){
                float x=k*(index%2==0?6.14f:3.07f);
                float z=-side*9.68f;
                Box(t,x,y,z,2.78f,.15f,1.36f,Ivory);
                ShopObstacle(t,x,y,z,2.78f,.15f,1.36f);
                Box(t,x,y+1.12f,-side*10.31f,2.78f,.06f,.08f,trim);
                ShopObstacle(t,x,y+.60f,-side*10.31f,2.78f,1.09f,.08f);
                for(int j=-1;j<=1;j++){
                    Box(t,x+j*1.34f,y+.58f,-side*10.31f,.06f,1.015f,.06f,trim);
                    if(j!=0){
                        Box(t,x+j*1.34f,y+1.12f,z,.06f,.06f,1.18f,trim);
                        ShopObstacle(t,x+j*1.34f,y+.60f,z,.06f,1.09f,1.18f);
                    }
                }
                Box(t,x,y+.55f,-side*10.31f,2.60f,.70f,.035f,"7597A3");
            }
        }
        float roof=floors*3.1f+.16f;
        if(index%2==0){
            for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2)
                Box(t,-3.6f+s*2.35f,roof+1.12f,j*2.6f,.14f,2.24f,.14f,trim);
            for(int j=-1;j<=1;j+=2)Box(t,-3.6f,roof+2.32f,j*2.6f,5.4f,.16f,.16f,trim);
            for(int k=0;k<11;k++)Box(t,-6.10f+k*.5f,roof+2.48f,0,.22f,.16f,5.8f,Oak);
        }else{
            Box(t,-3.6f,roof+1.24f,2,4.6f,2.48f,5.6f,Ivory,"SM_Stucco");
            Box(t,-3.6f,roof+2.58f,2,5.1f,.2f,6.1f,trim);
            for(int k=0;k<5;k++)Box(t,-3.6f,roof+1.3f+k*.16f,-.86f,3.8f,.08f,.12f,trim);
        }
    }

    void PierFinish(Transform t,Parcel pier){
        float x=pier.X,z=pier.Z;
        for(int s=-1;s<=1;s+=2){
            float u=x+s*2.68f;
            for(int j=0;j<4;j++){
                float start=z+j*3.54f;
                Vector3 Rope(float f)=>new Vector3(u,.89f-.21f*4*f*(1-f),start+3.54f*f);
                for(int k=0;k<5;k++)Beam(t,Rope(k*.2f),Rope((k+1)*.2f),.044f,.044f,"C5A576");
            }
            for(int i=0;i<2;i++){
                float at=z+3.54f*(i==0?0:4);
                Box(t,u,2.44f,at,.118f,2.94f,.118f,"73533C","SM_Teak");
                Box(t,u,3.91f,at,.22f,.095f,.22f,"CDA363");
                Box(t,u-s*.19f,3.47f,at,.46f,.075f,.072f,ShopMetal);
                Box(t,u-s*.34f,3.25f,at,.19f,.34f,.19f,"FFE4A0");
                Box(t,u-s*.34f,3.08f,at,.21f,.047f,.21f,ShopMetal);
            }
        }
        // Keep the bunting well above the pedestrian aisle.
        for(int j=0;j<2;j++){
            Vector3 Cable(float f)=>new Vector3(x+5.36f*(f-.5f),3.83f-2*f*(1-f),z+j*14.16f);
            for(int k=0;k<14;k++){
                var a=Cable(k/14f);var b=Cable((k+1)/14f);
                Beam(t,a,b,.023f,.023f,ShopMetal);
                if(k==0||k==13)continue;
                var mid=(a+b)*.5f;
                string fabric=k%3==0?"CE5E42":k%3==1?"E4B458":"348F8C";
                for(int r=0;r<4;r++)
                    Box(t,mid.x,mid.y-.039f-r*.077f,mid.z,.30f-r*.071f,.08f,.019f,fabric,"SM_Canvas");
            }
        }
    }

    void MarketCounter(Transform t,float x,float z,int s,int style,string tint){
        for(int i=-5;i<=5;i++)
            Box(t,x-s*1.22f,.56f,z+i*.266f,.052f,.79f,.25f,i%2==0?tint:"C6A379","SM_Teak");
        Box(t,x-s*1.24f,.2f,z,.08f,.12f,3.01f,"795239","SM_Teak");
        for(int i=0;i<2;i++){
            float y=1.52f+i*.53f,u=x+s*.76f;
            Box(t,u,y,z,.54f,.073f,2.84f,"BD9361","SM_Teak");
            for(int j=-1;j<=1;j+=2){
                Box(t,x+s*1.02f,y-.265f,z+j*1.32f,.064f,.53f,.07f,"674939");
                Beam(t,new Vector3(x+s*1.02f,y-.29f,z+j*1.32f),new Vector3(x+s*.56f,y,z+j*1.32f),.053f,.053f,"71543F");
            }
            for(int j=-4;j<=4;j++){
                float v=z+j*.287f;
                string colour=(j+i)%2==0?tint:"E0B763";
                if(style==3){
                    Box(t,u,y+.149f,v,.27f,.225f,.21f,colour,"SM_Canvas");
                    Box(t,u-s*.14f,y+.154f,v,.015f,.075f,.14f,Ivory);
                }else{
                    float h=style==1?.31f:.22f;
                    Shape(t,PrimitiveType.Cylinder,new Vector3(u,y+.036f+h/2,v),new Vector3(.164f,h/2,.164f),Hex(colour));
                    Shape(t,PrimitiveType.Cylinder,new Vector3(u,y+.054f+h,v),new Vector3(.174f,.021f,.174f),Hex("614E3B"));
                    Box(t,u-s*.083f,y+.14f,v,.014f,.085f,.112f,Ivory);
                }
            }
        }
        FlowerPot(t,x,z+.88f,1.105f);
        Box(t,x,1.18f,z-.87f,.49f,.15f,.4f,"3A464A");
        Box(t,x,1.35f,z-.87f,.34f,.2f,.095f,"29373D");
        Box(t,x-s*.05f,1.35f,z-.87f,.265f,.126f,.015f,"93C5BA");
    }
    void TimberPier(Transform t,Parcel pier){
        float x=pier.X,start=pier.Z;
        PierFinish(t,pier);
        for(int i=0;i<80;i++){
            float half=i<36?2.8f:pier.Half;
            Box(t,x,.045f,start+(i+.5f)*.45f,half*2,.14f,.45f,i%3==0?"EBDBCA":"E2C8AB","SM_Deck");
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<=10;i++){
                float z=start+i*3.54f,px=x+s*((i<5?2.8f:pier.Half)-.12f);
                Shape(t,PrimitiveType.Cylinder,new Vector3(px,-.65f,z),new Vector3(.26f,1.66f,.26f),Hex("685447"));
                Shape(t,PrimitiveType.Cylinder,new Vector3(px,1.05f,z),new Vector3(.28f,.045f,.28f),Hex("EACBAB"));
            }
            Box(t,x+s*2.68f,-.15f,start+18,.24f,.27f,36,"685447");
            Box(t,x+s*(pier.Half-.12f),-.15f,start+26.1f,.24f,.27f,19.8f,"685447");
            for(int i=0;i<2;i++)Box(t,x+s*(pier.Half-.12f),.57f+.38f*i,start+26.1f,.08f,.09f,19.8f,"92613F","SM_Teak");
        }
        if(x<0){
            string[] fabrics={"C04A37","278A89","D9993F","507192"};
            for(int i=0;i<4;i++){
                int s=i%2==0?1:-1;float u=x+3.6f*s,v=start+19+i*4;
                MarketCounter(t,u,v,s,i,fabrics[i]);
                Box(t,u,.57f,v,2.4f,.91f,3.04f,"BE9256","SM_Teak");
                Box(t,u,1.05f,v,2.54f,.11f,3.18f,Ivory);
                for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                    Box(t,u+j*1.12f,1.91f+s*j*.069f,v+k*1.42f,.08f,1.7f+s*j*.138f,.08f,ShopMetal);
                for(int j=-4;j<=4;j++){
                    string col=j%2==0?fabrics[i]:Ivory;
                    Box(t,u,2.78f,v+j*.37f,2.92f,.08f,.37f,col,"SM_Canvas").transform.localRotation=Quaternion.Euler(0,0,s*7);
                    Box(t,u-s*1.43f,2.49f,v+j*.37f,.06f,.28f,.37f,col);
                }
                for(int j=-1;j<=1;j++){
                    Box(t,u-s*.69f,1.16f,v+j*.88f,.69f,.14f,.79f,"936847","SM_Teak");
                    for(int k=0;k<12;k++){
                        var at=new Vector3(u-s*.69f+(k%3-1)*.178f,1.29f,v+j*.88f+(k/3-1.5f)*.174f);
                        if(i==1||i==3)Box(t,at.x,1.34f,at.z,.13f,.24f,.13f,fabrics[(i+j+k+4)%4]);
                        else Shape(t,PrimitiveType.Sphere,at,Vector3.one*.174f,Hex(new[]{"ABCA58","F5AE3D","CA4837"}[(j+1+i)%3]));
                    }
                }
            }
        }else if(x>0){
            foreach(int s in new[]{-1,1}){
                float u=x+2.4f*s;
                Shape(t,PrimitiveType.Cylinder,new Vector3(u,.76f,start+32),new Vector3(.15f,.67f,.15f),Hex(ShopMetal));
                Shape(t,PrimitiveType.Cylinder,new Vector3(u,1.48f,start+32),new Vector3(.22f,.36f,.22f),Hex("A29269")).transform.localRotation=Quaternion.Euler(83,0,0);
                Box(t,u,1.5f,start+32.36f,.19f,.19f,.046f,"294457");
            }
        }
    }
    void PierCarousel(){
        var t=Group("Promenade carousel",City(0,213));
        zoneRoots[t.gameObject]=CityZone;
        t.gameObject.AddComponent<Roundabout>();
        void Drum(float y,float r,float h,string color){
            Shape(t,PrimitiveType.Cylinder,new Vector3(0,y,0),new Vector3(2*r,h*.5f,2*r),Hex(color));
        }
        Drum(.24f,3.17f,.25f,"A55337");Drum(.38f,3.12f,.06f,"ECCE85");
        Drum(1.95f,.48f,3.1f,"BC5637");Drum(3.43f,3.27f,.28f,"EABD68");
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6,x=2.28f*Mathf.Cos(a),z=2.28f*Mathf.Sin(a);
            Drum(3.61f+i*.088f,3.35f-.27f*i,.095f,i%3==0?Ivory:"AE4636");
            Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.83f,z),new Vector3(.067f,1.45f,.067f),Hex("E1BA5D"));
            if(i%2==0){
                Shape(t,PrimitiveType.Sphere,new Vector3(x,.94f,z),new Vector3(1.17f,.61f,1.17f),Hex(i%4==0?"287C86":"C44A37"));
                Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.22f,z),new Vector3(.92f,.044f,.92f),Hex(Ivory));
            }
        }
    }
}
