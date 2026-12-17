using UnityEngine;

public partial class HarbourWorld
{
    void Worksite(Parcel b){
        var t=Group("Quayside construction",new Vector3(CityX+b.X,b.Y,b.Z));
        float w=b.W/2,d=b.D/2,x=1.65f-w;
        Ground(t,0,0,b.W,b.D,.063f,"D6BD98","SM_Sand");
        for(int s=-1;s<=1;s+=2){
            Box(t,s*(w-.08f),.88f,0,.08f,1.72f,b.D,"FFFFFF","SM_Sheet");
            Box(t,0,.88f,s*(d-.08f),b.W,1.72f,.08f,"FFFFFF","SM_Sheet");
            for(int i=-2;i<=2;i++)Box(t,i*(w-.08f)*.5f,.91f,s*(d-.08f),.13f,1.8f,.14f,ShopMetal);
        }
        // Grounded lattice mast, separate from the building and inside the yard.
        Box(t,x,.28f,0,2.4f,.55f,2.4f,"DEDBC9","SM_Precast");
        const string gold="ECAA39";
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2)Box(t,x+s*.61f,11.5f,k*.61f,.14f,22,.14f,gold);
            for(int j=0;j<20;j++){
                float h=.55f+j*1.09f,q=j%2==0?.61f:-.61f;
                Beam(t,new Vector3(x-q,h,s*.61f),new Vector3(x+q,h+1.09f,s*.61f),.087f,.087f,gold);
                Beam(t,new Vector3(x+s*.61f,h,-q),new Vector3(x+s*.61f,h+1.09f,q),.087f,.087f,gold);
            }
        }
        Box(t,x,21.5f,0,2.6f,.24f,2.5f,ShopMetal);
        Box(t,x+.92f,22.26f,0,1.06f,1.42f,1.34f,"3B5D65");
        Box(t,x-3,22.45f,0,1.8f,1.3f,1.24f,"B9B7A7","SM_Precast");
        for(int i=0;i<2;i++)Box(t,x+4,23.12f+i*.88f,0,16,.14f,.8f,gold);
        for(int i=-4;i<12;i++)
            Beam(t,new Vector3(x+i,23.12f,0),new Vector3(x+i+1,24,0),.12f,.14f,gold);
        Box(t,x+8,19.5f,0,.05f,7.2f,.05f,ShopMetal);
        Box(t,x+8,15.87f,0,.45f,.48f,.38f,gold);
        for(int j=0;j<4;j++)Shape(t,PrimitiveType.Sphere,new Vector3(x+.38f*Mathf.Sin(j*3),.19f,2.3f+j*.14f),new Vector3(1.86f,1.35f-j*.16f,1.7f),Hex("E6C390"),"SM_Sand");
        // Mixer on its axle, and wheelbarrow.
        Box(t,x,.54f,-2,.1f,1,.13f,ShopMetal);
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,.99f,-2),new Vector3(.84f,.43f,.84f),Hex("E48632")).transform.localRotation=Quaternion.Euler(53,0,0);
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.26f,-1.64f),new Vector3(.59f,.024f,.59f),Hex("423E34")).transform.localRotation=Quaternion.Euler(53,0,0);
        for(int s=-1;s<=1;s+=2){
            Box(t,x+s*.21f,.54f,-3.22f,.054f,.062f,1.19f,ShopMetal);
            Box(t,x+s*.16f,.31f,-3.51f,.044f,.53f,.044f,ShopMetal);
            Shape(t,PrimitiveType.Cylinder,new Vector3(x+s*.35f,.23f,-2),new Vector3(.35f,.06f,.35f),Hex("252F30")).transform.localRotation=Quaternion.Euler(0,0,90);
        }
        Box(t,x,.71f,-3.17f,.61f,.27f,.76f,"B65232");
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,.26f,-2.74f),new Vector3(.41f,.065f,.41f),Hex("343434")).transform.localRotation=Quaternion.Euler(0,0,90);
    }
    void Courtyard(Parcel c){
        var t=Group("Street courtyard",new Vector3(CityX+c.X,c.Y,c.Z));
        Ground(t,0,0,c.W,c.D,.049f,"E6D8C6","SM_Limestone");
        if(c.Type==0){
            StreetSeat(t,0,0,1);
            for(int s=-1;s<=1;s+=2)Box(t,s*.96f,1.22f,.58f,.11f,2.44f,.11f,ShopMetal);
            for(int i=-4;i<=4;i++)Box(t,i*.278f,2.46f,0,.17f,.12f,1.73f,"CF9A61","SM_Teak");
        }else if(c.Type==1){
            for(int s=-1;s<=1;s+=2){
                Box(t,s*.46f,.5f,0,.63f,.83f,.71f,s==1?"256873":"B46749");
                Box(t,s*.46f,.98f,0,.68f,.13f,.76f,ShopMetal);
                Box(t,s*.46f,.8f,-.36f,.42f,.08f,.036f,"172A34");
            }
        }else if(c.Type==2){
            for(int i=-2;i<=2;i++){
                for(int s=-1;s<=1;s+=2)Box(t,i*.45f,.42f,s*.46f,.06f,.76f,.06f,ShopMetal);
                Box(t,i*.45f,.8f,0,.06f,.06f,.98f,ShopMetal);
            }
        }else if(c.Type==3){
            Box(t,0,.29f,0,2.21f,.49f,1.23f,"E9D1A8","SM_Ashlar");
            Box(t,0,.55f,0,2.07f,.04f,1.12f,"5A4131");
            for(int i=0;i<11;i++)Blossom(t,Mathf.Sin(i*2.4f)*.88f,.56f,Mathf.Cos(i*2.4f)*.36f,.38f+.11f*Mathf.Sin(i),i);
        }else{
            for(int i=-1;i<=1;i++){
                float h=1.22f+.36f*i;
                Box(t,i*.62f,h/2,0,.58f,h,.74f,"AEBDB7","SM_Sheet");
                Box(t,i*.62f,h+.035f,0,.61f,.09f,.78f,ShopMetal);
                for(int k=0;k<4;k++)Box(t,i*.62f,h-.12f-.07f*k,-.38f,.43f,.026f,.04f,ShopMetal);
            }
        }
    }
    void Landmark(Transform t,int kind){
        Ground(t,0,0,12,10,.048f,"E6D8C6","SM_Limestone");
        if(kind==3){
            Shape(t,PrimitiveType.Cylinder,new Vector3(0,.17f,0),new Vector3(4.2f,.14f,4.2f),Hex("C09972"),"SM_Deck");
            for(int i=0;i<8;i++){
                var a=Quaternion.Euler(0,45*i,0)*Vector3.forward*1.86f;
                Box(t,a.x,1.55f,a.z,.12f,2.7f,.12f,Ivory);
                Beam(t,a+Vector3.up*2.87f,Vector3.up*3.86f,.14f,.14f,ShopMetal);
            }
            for(int k=0;k<12;k++)Shape(t,PrimitiveType.Cylinder,new Vector3(0,2.88f+k*.085f,0),new Vector3(4.68f-k*.38f,.05f,4.68f-k*.38f),Hex("40827F"));
        }else if(kind==4){
            for(int s=-1;s<=1;s+=2){
                for(int j=-1;j<=1;j+=2)Box(t,s*1.36f,1.32f,j*1.25f,.16f,2.64f,.16f,"DAA16E","SM_Teak");
                Box(t,s*1.36f,2.66f,0,.16f,.24f,3.55f,"BB825C","SM_Teak");
                Box(t,s*.81f,.32f,0,1.46f,.58f,2.21f,"E6C4A5","SM_Ashlar");
                for(int j=0;j<19;j++)Blossom(t,s*(.79f+.46f*Mathf.Cos(j*2.4f)),.61f,Mathf.Sin(j*2.4f)*.88f,.51f,j);
            }
            for(int j=-5;j<=5;j++)Box(t,0,2.84f,j*.32f,3.62f,.14f,.164f,"D39C63","SM_Teak");
        }else if(kind==5){
            Shape(t,PrimitiveType.Cylinder,new Vector3(0,.26f,0),new Vector3(4,.22f,4),Hex("E7DCCA"),"SM_Precast");
            for(int j=0;j<30;j++)Box(t,0,.54f+j*.105f,0,2.83f,.095f,.46f,j%2==0?"B3653D":"DE9D65").transform.localRotation=Quaternion.Euler(0,j*6,0);
        }else{
            Box(t,0,.43f,0,.42f,.8f,.42f,ShopMetal);
            Box(t,0,.87f,0,1.62f,.12f,1.62f,"BA926C","SM_Teak");
            for(int i=0;i<8;i++)for(int j=0;j<8;j++){
                float x=(i-3.5f)*.16f,z=(j-3.5f)*.16f;
                Box(t,x,.94f,z,.16f,.022f,.16f,(i+j)%2==0?Ivory:ShopMetal);
                if((j<2||j>5)&&(i+j)%2==0)Shape(t,PrimitiveType.Cylinder,new Vector3(x,.982f,z),new Vector3(.113f,.031f,.113f),Hex(j<2?"913F31":"EFD9AB"));
            }
            for(int s=-1;s<=1;s+=2)StreetSeat(t,0,s*1.55f,s);
        }
    }
}
