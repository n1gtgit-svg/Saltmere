using UnityEngine;

// Built-in renderer. Only the player's camera has this component. IMGUI is drawn afterwards.
[RequireComponent(typeof(Camera))]
public sealed class CoastalLight:MonoBehaviour
{
    Material film;
    Camera eye;
    bool originalHDR,active;
    void Awake(){
        eye=GetComponent<Camera>();
        originalHDR=eye.allowHDR;
        var shader=Resources.Load<Shader>("CoastalFilm");
        if(!shader||!shader.isSupported){enabled=false;return;}
        film=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        Apply(PlayerPrefs.GetInt("coastalFilm",1)!=0);
    }
    void Apply(bool on){
        active=on;
        eye.allowHDR=on?SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf):originalHDR;
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.F8)){
            Apply(!active);
            PlayerPrefs.SetInt("coastalFilm",active?1:0);
        }
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination){
        if(!active||!film){Graphics.Blit(source,destination);return;}
        Graphics.Blit(source,destination,film,0);
    }
    void OnDestroy(){if(eye)eye.allowHDR=originalHDR;if(film)Destroy(film);}
}
