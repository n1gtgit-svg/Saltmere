using UnityEngine;

public partial class HarbourWorld
{
    void DistrictDetails()
    {
        foreach(var p in plan.Places){
            float ground=p.Type==6?.115f:p.Type==3||p.Type==4||p.Type==5?0:.045f;
            var t=Group("Neighbourhood furniture",new Vector3(CityX+p.X,p.Y+ground,p.Z));
            if(p.Type!=3)ShopObstacle(t,0,.5f,0,p.W,1,p.D);
            t.localRotation=Quaternion.Euler(0,90*p.Front,0);
            switch(p.Type){
                case 0: TerraceTable(t,p.X<-60?"AC463D":"277C80");break;
                case 1:
                    StreetSeat(t,0,0,1);
                    for(int s=-1;s<=1;s+=2){
                        Box(t,s*1.35f,1.28f,.47f,.12f,2.56f,.12f,"856044","SM_Teak");
                        Beam(t,new Vector3(s*1.35f,1.94f,.48f),new Vector3(s*1.35f,2.5f,-.41f),.08f,.08f,"A88055");
                        Box(t,s*1.35f,2.53f,0,.12f,.15f,1.6f,"987652","SM_Teak");
                    }
                    for(int j=-4;j<=4;j++)Box(t,0,2.65f,j*.18f,3.32f,.095f,.125f,"BF9567","SM_Teak");
                    LitterBin(t,-1.47f,-.29f);FlowerPot(t,1.51f,-.18f);break;
                case 2: SurfRack(t);break;
                case 3:
                    for(int j=0;j<4;j++)GardenBush(t,j*.58f-.87f,.27f*Mathf.Cos(j*4),1.1f,.42f+.13f*j,j+(int)p.X);
                    for(int k=-1;k<=1;k++)Blossom(t,.66f*k,0,-.48f,.48f,k+(int)p.Z);
                    break;
                case 4:
                    for(int s=-1;s<=1;s+=2){
                        Box(t,s*.44f,.42f,0,.09f,.84f,1.62f,"795136","SM_Teak");
                        Box(t,0,.45f,s*.76f,.9f,.8f,.08f,"986846","SM_Teak");
                    }
                    Box(t,0,.87f,0,1.04f,.09f,1.76f,"D3AB74","SM_Teak");
                    FlowerPot(t,0,.39f,.91f);
                    for(int i=0;i<3;i++)Box(t,0,.94f+.055f*i,-.37f,.49f,.05f,.52f,"BB825C","SM_Teak");
                    break;
                case 5: Detail(t,"LanternHD",Vector3.zero,Vector3.one*.81f);break;
                case 6: StreetSeat(t,0,0,1);break;
            }
        }
        foreach(var g in plan.GardenPaths){
            float depth=Mathf.Max(g.W,g.D);
            var t=Group("Gate and porch",new Vector3(CityX+g.X,g.Y,g.Z));
            t.rotation=Quaternion.Euler(0,90*g.Front,0);
            float z=.36f-depth*.5f;
            string enamel=g.Y==3?"405E54":g.Type%2==0?"974433":"326674";
            Box(t,1.22f,1.105f,z,.39f,.225f,.285f,enamel);
            Box(t,1.22f,1.24f,z,.425f,.048f,.34f,"364648");
            Box(t,1.22f,1.15f,z-.146f,.265f,.031f,.015f,"182931");
            Box(t,1.22f,1.064f,z-.15f,.119f,.043f,.014f,"FFF4DC");
            if(depth>3.1f){
                FlowerPot(t,-1.52f,depth*.5f-.68f);
                Box(t,0,.062f,depth*.5f-1.11f,1.03f,.027f,.54f,"875F42","SM_Canvas");
            }
        }
    }

    void FlowerPot(Transform t,float x,float z,float y=0){
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,y+.168f,z),new Vector3(.38f,.168f,.38f),Hex("B96140"));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,y+.32f,z),new Vector3(.44f,.04f,.44f),Hex("D3895F"));
        GardenBush(t,x,z,.49f,.34f,1,y+.31f);
        for(int i=-1;i<=1;i++)Blossom(t,x+.112f*i,y+.35f,z,.31f-.04f*i*i,i+1);
    }

    void SurfRack(Transform t){
        for(int s=-1;s<=1;s+=2){
            Box(t,s*1.43f,.74f,.25f,.095f,1.48f,.11f,"765336","SM_Teak");
            Box(t,s*1.43f,.083f,0,.16f,.16f,1.34f,"765336","SM_Teak");
        }
        for(int j=0;j<2;j++)Box(t,0,.23f+1.06f*j,.19f,3,.125f,.115f,"C59667","SM_Teak");
        string[] paint={"247C89","F0B54E","D36849","4A9683","F6E6BC"};
        for(int i=0;i<5;i++){
            float x=(i-2)*.55f,h=2.18f+.3f*Mathf.Sin(2*i);
            var board=Shape(t,PrimitiveType.Sphere,new Vector3(x,h*.5f,-.12f),new Vector3(.51f,h,.13f),Hex(paint[i]));
            board.transform.localRotation=Quaternion.Euler(12,0,0);
            Beam(t,new Vector3(x,.23f,-.19f-(h*.5f-.23f)*.213f),new Vector3(x,h-.23f,-.19f+(h*.5f-.23f)*.213f),.044f,.017f,Ivory);
        }
    }

    void TerraceTable(Transform t,string tint){
        void Disc(float h,float radius,float thickness,string colour){
            Shape(t,PrimitiveType.Cylinder,new Vector3(0,h,0),new Vector3(radius*2,thickness/2,radius*2),Hex(colour));
        }
        Disc(.06f,.34f,.12f,ShopMetal);Disc(1.43f,.047f,2.86f,ShopMetal);Disc(.79f,.69f,.09f,"B48254");
        for(int j=0;j<4;j++){
            float a=j*Mathf.PI/2,x=1.09f*Mathf.Sin(a),z=1.09f*Mathf.Cos(a);
            var chair=new GameObject("Bistro chair").transform;
            chair.SetParent(t,false);chair.localPosition=new Vector3(x,0,z);chair.localRotation=Quaternion.Euler(0,j*90,0);
            Box(chair,0,.46f,0,.48f,.065f,.47f,tint,"SM_Teak");
            Box(chair,0,.79f,.23f,.48f,.19f,.048f,tint,"SM_Teak");
            for(int s=-1;s<=1;s+=2){
                Box(chair,.19f*s,.438f,.21f,.04f,.876f,.04f,ShopMetal);
                Box(chair,.19f*s,.23f,-.18f,.04f,.46f,.04f,ShopMetal);
            }
            Shape(t,PrimitiveType.Cylinder,new Vector3(x*.41f,.913f,z*.41f),new Vector3(.107f,.079f,.107f),Hex(Ivory));
        }
        Vector3 Rim(int i){
            float a=i*Mathf.PI/8;
            return new Vector3(Mathf.Sin(a)*1.71f,2.35f,Mathf.Cos(a)*1.71f);
        }
        for(int i=0;i<16;i++){
            var a=Rim(i);var b=Rim(i+1);var top=Vector3.up*2.9f;
            var m=new Mesh{name="Parasol panel"};
            m.vertices=new[]{top,a,b,a-Vector3.up*.116f,b-Vector3.up*.116f};
            m.uv=new[]{Vector2.up,Vector2.zero,Vector2.right,new Vector2(0,-.1f),new Vector2(1,-.1f)};
            m.triangles=new[]{0,1,2,1,3,2,2,3,4};
            m.RecalculateNormals();m.RecalculateTangents();
            var mat=SurfaceMat(Hex(i%2==0?tint:Ivory),"SM_Canvas",Vector3.one);
            AddMesh(t,"Striped parasol",Vector3.zero,m,mat);
            var back=new Mesh{name="Parasol lining",vertices=m.vertices,uv=m.uv,triangles=new[]{0,2,1,1,2,3,2,4,3}};
            back.RecalculateNormals();back.RecalculateTangents();
            AddMesh(t,"Lining",Vector3.zero,back,mat);
            if(i%2==0)Beam(t,top-Vector3.up*.04f,a,.029f,.029f,"9A7045");
        }
    }
}
