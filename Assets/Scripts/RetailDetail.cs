using System.Collections.Generic;
using UnityEngine;
public partial class HarbourWorld
{
    readonly Dictionary<string,Material> printStock=new Dictionary<string,Material>();
    Material PrintInk(string key){
        if(!printStock.TryGetValue(key,out var ink)){
            ink=new Material(Mat(Color.white));
            ink.mainTexture=TextureAsset(key);ink.enableInstancing=true;
            ink.SetFloat("_Glossiness",.23f);
            printStock.Add(key,ink);
        }
        return ink;
    }
    // A row shares one mesh. Local -X is the spine, +Z runs along the shelf.
    void Books(Transform parent,float x,float y,float z,float length,int face,int seed){
        var rng=new System.Random(seed);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
        float at=-length*.5f;
        while(at<length*.5f-.045f){
            int id=rng.Next(12);
            float h=.19f+.076f*(float)rng.NextDouble();
            float d=.125f+.055f*(float)rng.NextDouble();
            float w=.026f+.022f*(float)rng.NextDouble();
            float front=(float)rng.NextDouble()*.016f;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 e,bool spine=false,bool pages=false){
                int k=verts.Count;
                verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(e);
                float left=spine?(id+.024f)/12f:pages?7.53f/12:(id+.12f)/12;
                float right=spine?(id+.976f)/12f:left+.0006f;
                float low=spine?.004f:.926f,high=spine?.996f:.929f;
                uv.Add(new Vector2(left,low));uv.Add(new Vector2(right,low));uv.Add(new Vector2(right,high));uv.Add(new Vector2(left,high));
                ix.Add(k);ix.Add(k+1);ix.Add(k+2);ix.Add(k);ix.Add(k+2);ix.Add(k+3);
            }
            Vector3 a=new Vector3(front,0,at),b=a+Vector3.forward*w,c=b+Vector3.up*h,e=a+Vector3.up*h;
            var depth=Vector3.right*d;
            Quad(a,b,c,e,true);Quad(a,e,e+depth,a+depth);Quad(b,b+depth,c+depth,c);
            Quad(e,c,c+depth,e+depth,false,true);Quad(b+depth,a+depth,e+depth,c+depth,false,true);
            at+=w+.003f+(rng.Next(10)==0?.021f:0);
        }
        var mesh=new Mesh{name="Bound volumes"};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();
        var row=new GameObject("Books").transform;row.SetParent(parent,false);
        row.localPosition=new Vector3(x,y,z);
        if(face>0)row.localRotation=Quaternion.Euler(0,180,0);
        AddMesh(row,"Bookshelf",Vector3.zero,mesh,PrintInk("SM_Spines"));
    }
    void ProductLabel(Transform t,float x,float y,float z,float w,float d,int index){
        var face=Shape(t,PrimitiveType.Quad,new Vector3(x,y,z),new Vector3(w,d,1),Color.white);
        face.transform.localRotation=Quaternion.Euler(90,0,0);
        face.GetComponent<Renderer>().sharedMaterial=PrintInk("SM_Label"+(index%4));
    }
    void Bottle(Transform t,float x,float z,int k){
        string col=k==0?"E7E1CC":"235755";
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.043f,z),new Vector3(.06f,.048f,.06f),Hex(col));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.041f,z),new Vector3(.061f,.027f,.061f),Hex("EFE8D8"));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.053f,z),new Vector3(.062f,.005f,.062f),Hex("C66641"));
        Shape(t,PrimitiveType.Cylinder,new Vector3(x,1.1f,z),new Vector3(.052f,.009f,.052f),Hex(ShopMetal));
    }
    void SamplePhone(Transform t,float x,float z,int index){
        Box(t,x,1.009f,z,.169f,.028f,.09f,ShopMetal,"SM_Velour");
        Box(t,x,1.0275f,z,.151f,.009f,.073f,"BCC2C4");
        Box(t,x,1.0328f,z,.148f,.002f,.071f,"101923");
        Box(t,x,1.0343f,z,.141f,.0013f,.065f,index%2==0?"397686":"52849D");
        Box(t,x-.064f,1.0353f,z,.004f,.001f,.014f,ShopMetal);
    }
}

public partial class HarbourWorld
{
    void Wristwatch(Transform t,float x,float y,float z,string strap){
        Box(t,x,y+.006f,z,.026f,.012f,.177f,strap);
        Box(t,x,y+.017f,z,.049f,.016f,.054f,"C8A56B");
        Box(t,x,y+.026f,z,.043f,.004f,.048f,"12232D");
        Box(t,x,y+.029f,z+.007f,.002f,.002f,.018f,Ivory);
        Box(t,x+.006f,y+.029f,z,.014f,.002f,.002f,Ivory);
        Box(t,x,y+.014f,z-.075f,.031f,.005f,.013f,"C8A56B");
    }
    void CounterSample(Transform t,StoreSpec s,float x,float z,int index,int face){
        int kind=(index+s.Name.Length+(s.Name[0]%7))%9;
        RetailObject(t,x,z,kind,index,face,s.Color,.995f);
    }
    void RetailObject(Transform t,float x,float z,int kind,int index,int face,string color,float y){
        const string brass="C8A56B",dark="12232D";
        string accent=(index%2==0)?color:"98583D";
        void Disc(float dx,float h,float offset,float diameter,float depth,string col){
            Shape(t,PrimitiveType.Cylinder,new Vector3(x+dx*face,y+h,z+offset),
                new Vector3(diameter,depth*.5f,diameter),Hex(col)).transform.localRotation=Quaternion.Euler(0,0,90);
        }
        switch(kind){
            case 0: // Rangefinder
                Box(t,x,y+.045f,z,.05f,.09f,.142f,dark);
                Box(t,x,y+.082f,z,.052f,.018f,.144f,Ivory);
                Box(t,x,y+.096f,z-.04f,.024f,.012f,.027f,ShopMetal);
                Disc(.042f,.041f,0,.068f,.036f,ShopMetal);
                Disc(.062f,.041f,0,.056f,.006f,brass);
                Disc(.066f,.041f,0,.047f,.004f,"214052");break;
            case 1: Wristwatch(t,x,y,z,accent);break;
            case 2: // Pocket radio
                Box(t,x,y+.058f,z,.065f,.116f,.186f,accent);
                Disc(.035f,.055f,-.035f,.09f,.007f,dark);
                for(int n=-2;n<=2;n++)Box(t,x+face*.04f,y+.055f+n*.013f,z-.035f,.004f,.004f,.07f,ShopMetal);
                Disc(.037f,.043f,.051f,.031f,.013f,brass);
                Box(t,x+face*.034f,y+.087f,z+.05f,.006f,.019f,.062f,Ivory);break;
            case 3: // Eau de parfum
                Box(t,x,y+.045f,z,.05f,.09f,.077f,accent);
                Box(t,x+face*.026f,y+.048f,z,.003f,.045f,.052f,Ivory);
                Box(t,x+face*.028f,y+.05f,z,.002f,.007f,.034f,brass);
                Box(t,x,y+.097f,z,.021f,.017f,.021f,brass);
                Box(t,x,y+.118f,z,.039f,.026f,.043f,dark);break;
            case 4: // Sunglasses
                for(int n=-1;n<=1;n+=2){
                    Disc(.046f,.031f,n*.033f,.056f,.008f,brass);
                    Disc(.051f,.031f,n*.033f,.049f,.004f,dark);
                    Box(t,x-face*.013f,y+.032f,z+n*.061f,.12f,.006f,.005f,brass);
                    Box(t,x-face*.071f,y+.017f,z+n*.061f,.009f,.034f,.006f,dark);
                }
                Box(t,x+face*.046f,y+.037f,z,.005f,.005f,.019f,brass);break;
            case 5: // Card holder
                Box(t,x,y+.012f,z,.083f,.024f,.112f,accent);
                Box(t,x,y+.026f,z,.079f,.005f,.106f,dark);
                Box(t,x,y+.031f,z+.012f,.07f,.006f,.065f,accent);
                Box(t,x,y+.035f,z+.025f,.021f,.003f,.011f,brass);break;
            case 6: Bottle(t,x,z,index%2);break;
            case 7: SamplePhone(t,x,z,index);break;
            default: Carton(t,x,y,z,index,color);break;
        }
    }
}
