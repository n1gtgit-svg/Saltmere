using UnityEngine;

// Built-in render pipeline only. Attached exclusively to the gameplay camera.
[RequireComponent(typeof(Camera))]
public sealed class CoastalGrade : MonoBehaviour
{
    Material effect;
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if(!effect){
            var shader=Resources.Load<Shader>("CoastalGrade");
            if(!shader||!shader.isSupported){Graphics.Blit(source,destination);return;}
            effect=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        if(!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)){
            effect.SetTexture("_Glow",Texture2D.blackTexture);
            Graphics.Blit(source,destination,effect,2);return;
        }
        int w=Mathf.Max(1,source.width/4),h=Mathf.Max(1,source.height/4);
        var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
        var b=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
        try{
            a.filterMode=b.filterMode=FilterMode.Bilinear;
            Graphics.Blit(source,a,effect,0);
            Graphics.Blit(a,b,effect,1);
            Graphics.Blit(b,a,effect,1);
            effect.SetTexture("_Glow",a);
            Graphics.Blit(source,destination,effect,2);
        }finally{effect.SetTexture("_Glow",Texture2D.blackTexture);RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);}
    }
    void OnDestroy(){if(effect)Destroy(effect);}
}
