using UnityEngine;
public partial class HarbourWorld
{
    static Vector3 ViaductEdge(float x,bool outer){
        float a=Mathf.Abs(x),q=Mathf.SmoothStep(0,1,1-a/148);
        return new Vector3(x,LinkHeight(x)+.026f+6*q,Bypass(x)-5.3f-32*q-(outer?Mathf.SmoothStep(0,7,(184-a)/36):0));
    }
    void HighRoad(Transform t){
        var points=new Vector3[370];
        for(int i=0;i<=184;i++){
            int x=i*2-184;
            var inner=points[2*i]=ViaductEdge(x,false);
            var outer=points[2*i+1]=ViaductEdge(x,true);
            if(i==184)break;
            Vector3 next=ViaductEdge(x+2,true),nextIn=ViaductEdge(x+2,false);
            void Rail(Vector3 a,Vector3 b){
                Beam(t,a-Vector3.up*.26f,b-Vector3.up*.26f,.29f,.62f,"899397");
                Beam(t,a+Vector3.up*.79f,b+Vector3.up*.79f,.14f,.22f,"F5E9CE");
                Box(t,a.x,a.y+.4f,a.z,.12f,.85f,.12f,"415870");
            }
            Rail(outer,next);
            if(Mathf.Abs(x+1)<148){
                Rail(inner,nextIn);
                var c=(inner+outer)/2;
                if(i%3==0)Beam(t,c+Vector3.up*.016f,(next+nextIn)/2+Vector3.up*.016f,.119f,.012f,"ECBD59");
                if(i%8==0){
                    Box(t,c.x,(c.y-4)*.5f,c.z,1.8f,c.y+3.6f,2,"A1AAAD","SM_Precast");
                    Box(t,c.x,c.y-.53f,c.z,2,.73f,6.9f,"C5C6C4","SM_Precast");
                    StreetLamp(t,outer.x,outer.z+.19f,1,outer.y);
                }
            }
        }
        SurfaceStrip(t,"Skyway",points,RoadDeck(),5);
    }
}
