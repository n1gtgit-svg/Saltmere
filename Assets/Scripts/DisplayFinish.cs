using System.Collections.Generic;
using UnityEngine;

public partial class HarbourWorld
{
    Mesh ringMesh,bandMesh;
    Material gold,stone;
    // A circular cross-section swept along a ring or open headband.
    Mesh DisplayArc(bool closed){
        int steps=closed?48:32,sides=12;
        float radius=closed?.0105f:.085f;
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        var uvs=new List<Vector2>();var faces=new List<int>();
        for(int i=0;i<=steps;i++){
            float u=(float)i/steps;
            float a=u*Mathf.PI*(closed?2:1);
            var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            for(int j=0;j<=sides;j++){
                float b=j*Mathf.PI*2/sides;
                var dir=radial*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b);
                var offset=dir*(closed?.0017f:.009f);
                if(!closed)offset.z*=2.6f;
                vertices.Add(radial*radius+offset);
                normals.Add(dir);
                uvs.Add(new Vector2(u,(float)j/sides));
                if(i==steps||j==sides)continue;
                int k=i*(sides+1)+j;
                faces.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});
            }
        }
        var mesh=new Mesh{name=closed?"Jewellery":"Padded headband"};
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);
        mesh.SetTriangles(faces,0);mesh.RecalculateTangents();mesh.UploadMeshData(true);
        return mesh;
    }
    void DisplayJewellery(Transform t){
        if(!ringMesh){
            ringMesh=DisplayArc(true);
            gold=new Material(Mat(Hex("F5BA53")));
            gold.SetFloat("_Metallic",.82f);gold.SetFloat("_Glossiness",.78f);
            stone=new Material(Mat(Hex("9FDFE4")));stone.SetFloat("_Glossiness",.94f);
        }
        Box(t,0,.018f,0,.072f,.036f,.068f,"B69298","SM_Velour");
        Box(t,0,.036f,0,.053f,.004f,.046f,"454349","SM_Velour");
        Box(t,0,.065f,.032f,.072f,.06f,.009f,"573848","SM_Velour").transform.localRotation=Quaternion.Euler(10,0,0);
        AddMesh(t,"Band",new Vector3(0,.048f,0),ringMesh,gold);
        var gem=Box(t,0,.061f,0,.006f,.006f,.006f,"A1EFFF");
        gem.transform.localRotation=Quaternion.Euler(30,25,45);
        gem.GetComponent<Renderer>().sharedMaterial=stone;
    }
    void DisplayAudio(Transform t){
        if(!bandMesh)bandMesh=DisplayArc(false);
        AddMesh(t,"Band",new Vector3(0,.144f,0),bandMesh,SurfaceMat(Hex("50555D"),"SM_Canvas",Vector3.one*3));
        for(int s=-1;s<=1;s+=2){
            Box(t,.085f*s,.111f,0,.016f,.075f,.036f,"CCAA75");
            Shape(t,PrimitiveType.Sphere,new Vector3(.074f*s,.059f,0),new Vector3(.046f,.115f,.093f),Hex("353335"),"SM_Canvas");
            var cap=Shape(t,PrimitiveType.Cylinder,new Vector3(.096f*s,.059f,0),new Vector3(.084f,.007f,.084f),Hex("273844"));
            cap.transform.localRotation=Quaternion.Euler(0,0,90);
            Shape(t,PrimitiveType.Cylinder,new Vector3(.104f*s,.059f,0),new Vector3(.039f,.002f,.039f),Hex("C99759")).transform.localRotation=cap.transform.localRotation;
        }
    }
}
