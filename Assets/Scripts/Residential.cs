using UnityEngine;

public partial class HarbourWorld
{
    void ResidentialGardens(Transform sea)
    {
        foreach(var p in plan.GardenPaths)
            Ground(sea,p.X,p.Z,p.W,p.D,p.Y+.045f,"E6D8C6","SM_Limestone");
        foreach(var f in plan.Fences){
            var t=Group("Garden boundary",new Vector3(CityX+f.X,f.Y,f.Z));
            ShopObstacle(t,0,.45f,0,f.W,.90f,f.D);
            if(f.W<f.D)t.rotation=Quaternion.Euler(0,90,0);
            float length=Mathf.Max(f.W,f.D);
            int bays=Mathf.CeilToInt(length/2.5f);
            string timber=f.Type==0?"A57754":f.Type==1?"E4DCC3":f.Type==2?"526360":"875636";
            for(int i=0;i<=bays;i++){
                float x=(length-.15f)*(i/(float)bays-.5f);
                Box(t,x,.49f,0,.146f,.98f,.15f,timber,"SM_Teak");
                Box(t,x,1,0,.17f,.045f,.17f,"495658");
            }
            if(f.Type==2 || f.Type==3){
                Box(t,0,.19f,0,length,.38f,.17f,"CFBD9F","SM_Ashlar");
                Box(t,0,.41f,0,length,.065f,.2f,"E3D8C1","SM_Precast");
            }
            for(int i=0;i<2;i++)
                Box(t,0,i==1?.83f:(f.Type>=2?.58f:.36f),.048f,length,.105f,.068f,timber,"SM_Teak");
            if(f.Type==1 && length<5)
                for(float x=.25f;x<length-.18f;x+=.24f)
                    Box(t,x-length/2,.50f,-.025f,.118f,.82f,.052f,timber,"SM_Teak");
        }
        int seed=0;
        foreach(var b in plan.Beds){
            var t=Group("Front garden",new Vector3(CityX+b.X,b.Y,b.Z));
            if(b.W<b.D)t.rotation=Quaternion.Euler(0,90,0);
            float span=Mathf.Max(b.W,b.D);
            int count=Mathf.CeilToInt(span/.87f);
            for(int j=0;j<count;j++){
                float x=span*((j+.5f)/count-.5f);
                GardenBush(t,x,Mathf.Sin(++seed)*.10f,span/count*1.14f,b.Type==0?.58f:b.Type==1?.39f:.81f,seed);
            }
            if(b.Type==1 || b.Type==3)
                for(int j=-1;j<=1;j++)Blossom(t,j*span*.31f,.08f,.18f,b.Type==1?.41f:.61f,seed);
        }
        foreach(var g in plan.PocketGardens){
            var t=Group("Neighbourhood garden",new Vector3(CityX+g.X,g.Y,g.Z));
            if(g.Type==0){
                avenueTrees.Add(t.TransformPoint(new Vector3(-1.6f,0,1.3f)));
                avenueTrees.Add(t.TransformPoint(new Vector3(1.6f,0,-1.3f)));
                for(int j=-1;j<=1;j++)GardenBush(t,1.4f+j*.72f,2.1f,.96f,.71f,++seed);
            }else if(g.Type==1){
                avenueTrees.Add(t.TransformPoint(new Vector3(-1.7f,0,-1.4f)));
                StreetSeat(t,0,1.6f,1);
                ShopObstacle(t,0,.5f,1.6f,2,1,.7f);
                for(int s=-1;s<=1;s+=2)GardenBush(t,s*1.85f,1.7f,1.42f,1.03f,++seed);
            }else{
                for(int s=-1;s<=1;s+=2){
                    float x=s*1.25f;
                    Box(t,x,.18f,0,1.15f,.36f,3.8f,"AA7850","SM_Teak");
                    ShopObstacle(t,x,.18f,0,1.15f,.36f,3.8f);
                    Box(t,x,.36f,0,1.01f,.045f,3.65f,"624331");
                    for(int i=-2;i<=2;i++){
                        GardenBush(t,x,i*.69f,.83f,.49f,++seed,.36f);
                        Blossom(t,x+.17f,.38f,i*.69f,.51f,seed/3);
                    }
                }
            }
        }
    }

    void GardenBush(Transform t,float x,float z,float width,float height,int seed,float baseY=0)
    {
        float h=height*(.91f+.10f*Mathf.Sin(seed*2.7f));
        Shape(t,PrimitiveType.Sphere,new Vector3(x,baseY+h*.41f,z),
            new Vector3(width,h,.73f),Hex(seed%3==0?"739451":seed%3==1?"537642":"426A48"),"SM_Canopy");
    }
}
