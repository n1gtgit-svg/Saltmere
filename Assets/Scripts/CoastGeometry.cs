using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The worker only touches a private byte array, managed lists and vector arithmetic.
// Resource APIs, material creation and mesh uploads stay on Unity's main thread.
internal sealed class CoastGeometry
{
    internal List<Vector3> vertices;
    internal List<Vector2> uv;
    internal List<Vector4> panes;
    internal List<int>[] triangles;
    static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);

    internal static CoastGeometry Decode(byte[] bytes,int paletteSize)
    {
        if(bytes==null||bytes.Length<4)throw new InvalidDataException("Missing Coast header");
        int count=System.BitConverter.ToInt32(bytes,0);
        if(count<1||4L+49L*count!=bytes.Length)throw new InvalidDataException("Invalid Coast length");
        var verts=new List<Vector3>(count*4);var uv=new List<Vector2>(count*4);
        var panes=new List<Vector4>(count*4);
        var triangles=new List<int>[paletteSize];
        using(var reader=new BinaryReader(new MemoryStream(bytes,false))){
            reader.ReadInt32();
            var quad=new Vector3[4];
            for(int i=0;i<count;i++){
                int m=reader.ReadByte();
                if(m>=paletteSize)throw new InvalidDataException("Invalid Coast material");
                if(triangles[m]==null)triangles[m]=new List<int>();
                for(int j=0;j<4;j++)quad[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                for(int j=0;j<4;j++){
                    var v=quad[j];
                    if(!Finite(v.x)||!Finite(v.y)||!Finite(v.z))throw new InvalidDataException("Invalid Coast vertex");
                }
                var normal=Vector3.Cross(quad[1]-quad[0],quad[2]-quad[0]).normalized;
                bool flat=Mathf.Abs(normal.y)>.75f;
                bool lateral=Mathf.Abs(normal.x)>Mathf.Abs(normal.z);
                int start=verts.Count;
                int size=quad[3]==quad[0]?3:4;
                bool pane=(m==2||m==5||m==8)&&!flat&&size==4&&
                    Mathf.Abs(quad[1].y-quad[0].y)>.6f&&(quad[3]-quad[0]).sqrMagnitude>.16f;
                float paneSeed=Mathf.Repeat(quad[0].x*.283f+quad[0].y*.433f+quad[0].z*.183f,1f);
                for(int j=0;j<size;j++){
                    panes.Add(pane?new Vector4(j<2?0:1,j==1||j==2?1:0,1,paneSeed):Vector4.zero);
                    var v=quad[j];verts.Add(v);
                    uv.Add(new Vector2(!flat&&lateral?v.z:v.x,flat?v.z:v.y)/3f);
                }
                var list=triangles[m];
                list.Add(start);list.Add(start+1);list.Add(start+2);
                if(size==4){list.Add(start);list.Add(start+2);list.Add(start+3);}
            }
        }
        return new CoastGeometry{vertices=verts,uv=uv,panes=panes,triangles=triangles};
    }
}
