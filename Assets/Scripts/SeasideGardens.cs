using UnityEngine;
public partial class HarbourWorld
{
    void CoastalGardens(){
        // Sample only grass cells with a full 3 x 3 m lawn clearance.
        var raw=Resources.Load<TextAsset>("MeadowRoots");
        if(!raw)return;
        byte[] bytes=raw.bytes;
        var cells=new System.Collections.Generic.HashSet<Vector2Int>();
        for(int i=0;i+11<bytes.Length;i+=12){
            float x=System.BitConverter.ToSingle(bytes,i),z=System.BitConverter.ToSingle(bytes,i+8);
            cells.Add(new Vector2Int(Mathf.FloorToInt(x*2),Mathf.FloorToInt(z*2)));
        }
        int index=0;
        foreach(var g in plan.Groves){
            int id=index++;
            if(id%3!=1)continue;
            int x=Mathf.FloorToInt(g.X*2),z=Mathf.FloorToInt(g.Z*2);
            bool clear=true;
            for(int i=-3;i<=3&&clear;i++)for(int j=-3;j<=3;j++)
                if(!cells.Contains(new Vector2Int(x+i,z+j))){clear=false;break;}
            if(!clear)continue;
            var t=Group("Understorey",new Vector3(CityX+g.X,g.Y,g.Z));
            for(int k=0;k<4;k++){
                float angle=k*1.61f+id*2.39f,dx=.82f*Mathf.Cos(angle),dz=.82f*Mathf.Sin(angle);
                if(k==3&&g.Type==0){
                    Shape(t,PrimitiveType.Sphere,new Vector3(dx,.055f,dz),new Vector3(.69f,.38f,.46f),Hex("B7AB95"),"SM_Ashlar");
                }else GardenBush(t,dx,dz,.85f,.37f+.14f*k,id+k);
                if(k==0||k==2)Blossom(t,dx*1.39f,0,dz*1.39f,.48f,id);
            }
        }
    }
}
