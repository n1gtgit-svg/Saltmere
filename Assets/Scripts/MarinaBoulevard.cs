using UnityEngine;

public partial class HarbourWorld
{
    const string RoadWhite="FAF1D8";
    void Boulevard(Transform t)
    {
        foreach(int s in new[]{-1,1}){
            for(int j=-2;j<=2;j++){
                float x=j*30;
                // Continuous boulevard walkways, cut back at crossings and parking entries.
                Ground(t,x,s*19.28f,23.75f,3.35f,.059f,"F5E9D1","SM_Limestone");
                for(int d=-1;d<=1;d+=2){
                    Ground(t,x+d*7.5f,s*32.85f,8.75f,3.62f,.063f,"F5E9D1","SM_Limestone");
                    Ground(t,x+d*7.5f,s*31.12f,8.75f,.15f,.069f,"E7D7BF");
                    
                    if(s>0)Paint(t,x+d*7.5f,0,3.35f,.105f,.042f,"F5E5B0");
                    Ground(t,x+d*10.1f,s*44,3.65f,18,.052f,"E6D8C6","SM_Limestone");
                }
                Ground(t,x,s*20.85f,23.75f,.17f,.067f,"E7D7BF");
                bool opening=System.Array.Exists(plan.Blocks,b=>b.X==x&&b.Z==s*44&&b.Open);
                if(opening){
                    Ground(t,x,s*33.9f,6,6.2f,.048f,"D4D5CF","SM_MarinaRoad");
                    Ground(t,x,s*55.5f,6,9,.047f,"D4D5CF","SM_MarinaRoad");
                }else{
                    Ground(t,x,s*34,6.3f,6,.062f,"ECD9BE","SM_Limestone");
                    Ground(t,x,s*53.95f,17,5.7f,.042f,"A0B58C","SM_Sand");
                    for(int k=-1;k<=1;k+=2)if(!(s>0&&x==30&&k==1))avenueTrees.Add(City(x+k*8,s*56.1f));
                }
                Ground(t,x,s*58.2f,24,3.4f,.053f,"D4D5CF","SM_MarinaRoad");
                for(int k=-1;k<=1;k++){
                    Paint(t,x+k*5.7f,s*26,2.4f,.10f,.048f,"EBC676");
                    if(k==0&&s==1)Paint(t,x,0,2.8f,.10f,.046f,"FBEDCB");
                }
                Palm(t,x-8,s*18.8f);
                Palm(t,x+7,s*32.1f);
            }
            for(int j=-3;j<=2;j++){
                float x=15+j*30;
                // Zebra crossings span both lanes with a setback from the turning radius.
                for(int edge=-1;edge<=1;edge+=2){
                    for(int i=-4;i<=4;i++)
                        Paint(t,x+edge*4.55f,s*26+i*1.04f,1.92f,.51f,.049f,RoadWhite);
                    Paint(t,x+edge*6.05f,s*26+edge*2.35f,.19f,4.1f,.052f,RoadWhite);
                    if(s==1)for(int k=-2;k<=2;k++)
                        Paint(t,x+edge*4.2f,k*1.09f,1.55f,.5f,.048f,RoadWhite);
                }
                for(int i=-2;i<=2;i++)
                    Paint(t,x+i*1.07f,s*32.55f,.54f,1.86f,.052f,RoadWhite);
                Paint(t,x,s*34.05f,5.55f,.16f,.053f,RoadWhite);
                for(int i=0;i<5;i++)Paint(t,x,s*(36.5f+i*4.8f),.10f,2.25f,.047f,"F5D880");
                if(x==-15&&s==1)continue;
                Paint(t,x,s*19.8f,5.45f,.13f,.046f,RoadWhite);
                for(int i=0;i<3;i++)Paint(t,x,s*(6.55f+4.4f*i),.10f,2.05f,.046f,"F5D880");
                float px=x+s*6.4f;
                CrossingSign(t,px,s*32.1f,s);


            }
        }
        // Curved planting beds, shade and a continuous shaded walk behind the promenade.
        for(int s=-1;s<=1;s+=2){
            for(int i=-5;i<=5;i++){
                if(i==0||Mathf.Abs(i)==1)continue;
                float x=i*13.4f;
                if(s>0&&x>25&&x<46)continue;
                if(Mathf.Abs(x)>65)continue;
                avenueTrees.Add(City(x,62.1f*s));
                Shape(t,PrimitiveType.Cylinder,new Vector3(x,.13f,62.1f*s),new Vector3(2.4f,.125f,2.4f),Hex("B7AB95"));
                Shape(t,PrimitiveType.Cylinder,new Vector3(x,.268f,62.1f*s),new Vector3(2.16f,.014f,2.16f),Hex("7D9256"));
            }
            foreach(int i in new[]{-1,1}){
                float x=i*15;
                Ground(t,x,s*70.5f,5,4.85f,.064f,"FFE8CA","SM_Limestone");
                for(int j=-1;j<=1;j+=2)StreetLamp(t,x+j*3,s*72.4f,s);
            }
        }
    }
}
