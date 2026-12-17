using UnityEngine;

public partial class HarbourWorld
{
    // All hatches face local +Z, matching bay_shops.at_van.
    void BuyerVan(Transform sea,Parcel v)
    {
        var t=new GameObject("Mobile buyer "+v.Type).transform;
        t.SetParent(sea,false);
        t.localPosition=new Vector3(v.X,v.Y,v.Z);
        string paint=new[]{"425B54","424754","784A39"}[v.Type];
        string stripe=new[]{"C8B990","B68244","D8CBB0"}[v.Type];
        const string trim="20272B",pane="19323B",rubber="16191C",steel="929C9D",warm="FFCC7D";
        if(v.Type!=1){
            Ground(t,0,.98f,6.6f,4.86f,.018f,"B5A68E","SM_Limestone");
            for(int i=-2;i<=2;i++)Shrub(t,i*1.52f,-1.89f,1.42f);
            if(v.Type==0){
                Palm(t,-3.86f,-1.6f);Palm(t,3.8f,1.15f);
                StreetSeat(t,-2.5f,-3.35f,1);
                ShopObstacle(t,-2.5f,.45f,-3.35f,2,.9f,.66f);
                Shrub(t,-3.66f,.45f,1.6f);Shrub(t,3.7f,-.5f,1.7f);
            }else{
                for(int j=0;j<8;j++)Box(t,3.45f,.85f,-1.8f+j*.32f,.11f,1.7f,.29f,"956D51","SM_Veneer");
                ShopObstacle(t,3.45f,.85f,-.68f,.12f,1.7f,2.54f);
            }
        }
        ShopObstacle(t,0,1.34f,0,5.6f,2.34f,2.2f);
        ShopObstacle(t,0,.43f,1.76f,2.28f,.86f,.8f);
        Box(t,0,.42f,0,5.43f,.27f,1.87f,trim);
        Box(t,0,.85f,0,5.46f,.81f,2.04f,paint);
        Box(t,.36f,2.28f,0,4.64f,.27f,2.06f,paint);
        Box(t,.38f,2.44f,0,4.48f,.09f,1.94f,stripe);
        Box(t,-2.31f,1.275f,0,.84f,.12f,2.01f,paint);
        Box(t,-2.18f,1.74f,0,.055f,1.03f,1.91f,pane).transform.localRotation=Quaternion.Euler(0,0,-28);
        Box(t,-1.54f,1.68f,0,1.23f,1,1.91f,pane);
        Box(t,2.51f,1.69f,0,.36f,1.02f,2.02f,paint);
        Box(t,.77f,1.69f,-.98f,3.32f,1,.08f,paint);
        Box(t,-.91f,1.69f,0,.15f,1,2.02f,trim);
        Box(t,1.96f,1.69f,1,.84f,1,.08f,paint);
        Box(t,-2.75f,.93f,0,.04f,.36f,1.16f,rubber);
        for(int i=0;i<4;i++)Box(t,-2.78f,.81f+i*.079f,0,.02f,.017f,1.13f,steel);
        foreach(int s in new[]{-1,1}){
            Box(t,2.72f*s,.48f,0,.15f,.2f,2.12f,trim);
            Box(t,-2.745f,1.03f,s*.79f,.06f,.23f,.39f,"F5E6BE");
            Box(t,2.71f,1.12f,s*.86f,.06f,.5f,.19f,"AE352B");
            Box(t,0,1.08f,s*1.025f,5.45f,.085f,.025f,stripe);
            Box(t,0,.62f,s*1.026f,5.46f,.082f,.03f,trim);
            Box(t,-1.23f,1.19f,s*1.055f,.23f,.04f,.035f,trim);
            Box(t,-2.06f,1.53f,s*1.118f,.13f,.24f,.2f,trim);
            Beam(t,new Vector3(-2.44f,1.29f,s*.96f),new Vector3(-1.95f,2.18f,s*.96f),.078f,.09f,paint);
            foreach(float axle in new[]{-1.77f,1.78f}){
                void Disc(float radius,float depth,float offset,string col){
                    Shape(t,PrimitiveType.Cylinder,new Vector3(axle,.411f,s*offset),new Vector3(2*radius,depth/2,2*radius),Hex(col)).transform.localRotation=Quaternion.Euler(90,0,0);
                }
                Disc(.409f,.035f,1.045f,trim);Disc(.397f,.24f,1.013f,rubber);
                Disc(.26f,.025f,1.14f,steel);Disc(.196f,.02f,1.16f,trim);Disc(.09f,.026f,1.18f,steel);
            }
        }
        // Open serving hatch, gas struts, shelf and lamp.
        Box(t,.34f,1.275f,1.11f,2.46f,.065f,.42f,stripe,"SM_Veneer");
        Beam(t,new Vector3(.34f,2.16f,1),new Vector3(.34f,2.34f,2.07f),2.5f,.07f,paint);
        foreach(float x in new[]{-.79f,1.47f})
            Beam(t,new Vector3(x,1.52f,1.02f),new Vector3(x,2.31f,1.93f),.035f,.035f,steel);
        Box(t,.36f,2.145f,1.39f,1.42f,.035f,.065f,warm);
        var lamp=new GameObject("Hatch light").AddComponent<Light>();
        lamp.transform.SetParent(t,false);lamp.transform.localPosition=new Vector3(.25f,1.93f,1.48f);
        lamp.range=3.15f;lamp.intensity=1.6f;lamp.color=Hex(warm);lamp.shadows=LightShadows.None;
        Box(t,.64f,1.63f,-.56f,3,.04f,.58f,stripe,"SM_Veneer");
        for(int j=0;j<6;j++)Box(t,-.6f+j*.43f,1.79f,-.54f,.38f,.28f,.4f,"FFFFFF","SM_Pack"+((j+v.Type)%4));
        // Folding X legs, hinged top, open sample case, ledger and payment terminal.
        Box(t,0,.817f,1.76f,2.28f,.074f,.8f,steel);
        for(int s=-1;s<=1;s+=2){
            Box(t,s*.563f,.864f,1.76f,1.105f,.034f,.77f,"C09A72","SM_Veneer");
            for(int j=-1;j<=1;j+=2)Beam(t,new Vector3(s*.97f,.022f,1.76f+j*.29f),new Vector3(s*.275f,.792f,1.76f-j*.29f),.043f,.043f,trim);
        }
        Box(t,-.54f,.95f,1.71f,.82f,.135f,.48f,trim);
        Box(t,-.54f,1.22f,1.47f,.82f,.45f,.065f,trim).transform.localRotation=Quaternion.Euler(-10,0,0);
        for(int j=0;j<3;j++)Box(t,-.79f+.25f*j,1.057f,1.72f,.215f,.085f,.26f,"FFFFFF","SM_Pack"+((j+v.Type)%4));
        Box(t,.225f,.899f,1.96f,.32f,.03f,.29f,"E7DAB9");
        Box(t,.72f,.916f,1.73f,.49f,.07f,.33f,trim);
        Box(t,.72f,1.092f,1.59f,.49f,.31f,.04f,trim);
        Box(t,.72f,1.092f,1.615f,.43f,.25f,.014f,"478D84");
        for(int j=0;j<4;j++)Box(t,.68f,1.17f-.049f*j,1.626f,.29f-.023f*j,.013f,.009f,"A0E9CD");
    }
}
