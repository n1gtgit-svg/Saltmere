using UnityEngine;

public partial class HarbourWorld
{
    string[][] translatedWards;
    public string DistrictAt(Vector3 pos,int language){
        if(translatedWards==null){
            translatedWards=new string[wards.Length][];
            foreach(var d in plan.Boroughs)translatedWards[d.Type]=(d.Name+"|"+wards[d.Type]).Split('|');
        }
        float nearest=float.MaxValue;int index=0;
        foreach(var d in plan.Boroughs){
            float x=pos.x-CityX-d.X,z=pos.z-d.Z,s=x*x+z*z;
            if(s<nearest){nearest=s;index=d.Type;}
        }
        return translatedWards[index][language];
    }
    void WardDetails(){
        string[] paint={"334C60","47755A","A04B37","31837E","946641","BD753C","B63036","31748D","D7CBB2","706457"};
        foreach(var o in plan.Lots){
            if(o.Type==29)continue;
            var t=Group("Local trim",new Vector3(CityX+o.X,o.Y,o.Z));
            t.rotation=Quaternion.Euler(0,90*o.Front,0);
            float w=o.Front%2==0?o.W:o.D,d=o.Front%2==0?o.D:o.W;
            string hue=paint[o.District];
            if(o.Type>=36){
                // Fascia on the already supported entry canopy.
                float length=new[]{2.5f,5.75f,3.8f,2.9f}[o.Type-36]*w/6;
                Box(t,0,2.72f,-5.015f*d/8,length,.16f,.06f,hue,"SM_Teak");
            }else{
                float z=-d*.5f;
                if(o.District==6){
                    for(int s=-1;s<=1;s+=2){
                        float x=s*w*.29f;
                        Box(t,x,3.04f,z-.38f,.072f,.084f,.89f,ShopMetal);
                        Shape(t,PrimitiveType.Sphere,new Vector3(x,2.68f,z-.71f),new Vector3(.43f,.61f,.43f),Hex(hue),"SM_Canvas");
                        Box(t,x,2.365f,z-.71f,.15f,.084f,.15f,"D5A352");
                    }
                }else if(o.District==3||o.District==7||o.District==2){
                    for(int j=-4;j<=4;j++){
                        string colour=j%2==0?hue:Ivory;
                        Box(t,j*.35f,3.01f,z-.57f,.35f,.078f,1.26f,colour,"SM_Canvas").transform.localRotation=Quaternion.Euler(-12,0,0);
                        Box(t,j*.35f,2.79f,z-1.17f,.35f,.215f,.048f,colour,"SM_Canvas");
                    }
                }else if(o.District==0||o.District==8){
                    for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++)
                        Box(t,s*(1.22f+j*.14f),2.71f,z-.16f,.065f,5.31f,.29f,hue);
                }else{
                    Box(t,0,2.95f,z-.24f,2.45f,.13f,.61f,hue);
                }
            }
        }
        foreach(var a in plan.Yards){
            var t=Group("Rear courtyard",new Vector3(CityX+a.X,a.Y,a.Z));
            ShopObstacle(t,0,.53f,0,a.W,1.06f,a.D);
            t.rotation=Quaternion.Euler(0,a.Front*90,0);
            float width=a.Half*2;
            Box(t,0,.042f,0,width,.08f,a.Length,"C9A97D","SM_Deck");
            switch(a.Type){
                case 0:
                    Box(t,0,.29f,0,5.1f,.42f,3.74f,Ivory,"SM_Precast");
                    Box(t,0,.51f,0,4.59f,.04f,3.27f,"2B96A6");
                    if(poolWater)Box(t,0,.54f,0,4.6f,.02f,3.28f,"48A9B7").GetComponent<Renderer>().sharedMaterial=poolWater;
                    for(int i=0;i<2;i++){
                        float x=1.1f+i*.53f;
                        Beam(t,new Vector3(x,.26f,-2),new Vector3(x,.93f,-2),.056f,.056f,Ivory);
                        Beam(t,new Vector3(x,.93f,-2),new Vector3(x,.93f,-1.45f),.056f,.056f,Ivory);
                    }
                    break;
                case 1:
                    Box(t,0,1.24f,0,5.32f,2.34f,3.92f,"B9B2A2","SM_HarbourPlaster");
                    Box(t,0,2.5f,0,5.58f,.24f,4.14f,"384C54","SM_Sheet");
                    Box(t,0,1.21f,-1.98f,4.51f,2.16f,.09f,"546D6E","SM_Sheet");
                    for(int i=0;i<7;i++)Box(t,0,.32f+i*.29f,-2.04f,4.46f,.024f,.03f,ShopMetal);
                    break;
                case 2:
                    for(int s=-1;s<=1;s+=2){
                        for(int k=-1;k<=1;k+=2)Box(t,2.32f*s,1.36f,1.66f*k,.137f,2.61f,.137f,"946744","SM_Teak");
                        Box(t,2.32f*s,2.68f,0,.15f,.2f,3.88f,"8F6545","SM_Teak");
                        StreetSeat(t,0,s*1.08f,s);
                    }
                    for(int j=-5;j<=5;j++)Box(t,0,2.82f,j*.35f,5.19f,.11f,.195f,"BD9661","SM_Teak");
                    Box(t,0,.81f,0,2.18f,.09f,.83f,"AF845A","SM_Teak");
                    for(int s=-1;s<=1;s+=2)Box(t,s*.75f,.41f,0,.14f,.76f,.66f,ShopMetal);
                    break;
                case 3:
                    for(int s=-1;s<=1;s+=2){
                        for(int k=-1;k<=1;k+=2)Beam(t,new Vector3(1.34f*s,.07f,.88f*k),new Vector3(1.34f*s,2.37f,0),.087f,.087f,"916947");
                        Beam(t,new Vector3(s*.47f,.6f,0),new Vector3(s*.47f,2.37f,0),.03f,.03f,ShopMetal);
                    }
                    Box(t,0,2.37f,0,2.96f,.12f,.134f,"A98257");
                    Box(t,0,.61f,0,1.08f,.1f,.51f,"227D81");
                    break;
                case 4:
                    for(int s=-1;s<=1;s+=2){
                        for(int k=-1;k<=1;k+=2)Box(t,s*1.29f,.86f,k*.83f,.07f,1.7f,.07f,ShopMetal);
                        Box(t,s*1.29f,.86f,0,.041f,1.63f,1.69f,"689889");
                        Box(t,s*.65f,1.94f,0,1.44f,.055f,1.86f,"A3C5BD").transform.localRotation=Quaternion.Euler(0,0,-s*22);
                        for(int k=-1;k<=1;k++)GardenBush(t,s*.55f,k*.58f,.74f,1.1f,k);
                    }
                    break;
                default:
                    Box(t,0,.44f,0,2.05f,.76f,1.21f,"765B44","SM_Teak");
                    Box(t,0,.85f,0,2.16f,.09f,1.31f,Ivory,"SM_Ashlar");
                    FlowerPot(t,-.69f,0,.9f);
                    for(int j=-2;j<=2;j++)Box(t,.31f,.92f,j*.156f,1.14f,.048f,.061f,ShopMetal);
                    break;
            }
        }
    }
}
