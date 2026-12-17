using UnityEngine;
using System.Collections.Generic;

public partial class Saltmere
{
    void CityOptions(){
        if(chatOpen||!state.InCity)return;
        string label=world.CycleOptions(cam);
        if(label==null)return;
        notice=T(label);noticeUntil=Time.unscaledTime+3;
    }
}

public partial class HarbourWorld
{
    public static int DetailLevel {get;private set;}=1;
    public bool OutsideCityMenu;
    int weatherMode,timeMode;
    float rain,night,wetness,clockSeconds,cloudSeconds;
    public void InitClimate(Camera camera){
        if(!FindObjectOfType<AudioListener>())camera.gameObject.AddComponent<AudioListener>();
        SetDetail(camera,PlayerPrefs.GetInt("bayDetail",1));
    }
    void SetDetail(Camera c,int level){
        DetailLevel=Mathf.Clamp(level,0,2);
        QualitySettings.shadowDistance=new[]{45f,77f,110f}[DetailLevel];
        QualitySettings.shadowCascades=level==0?0:2;
        QualitySettings.shadowResolution=level==0?ShadowResolution.Medium:ShadowResolution.High;
        QualitySettings.lodBias=new[]{.68f,1f,1.27f}[DetailLevel];
        c.farClipPlane=new[]{152f,235f,310f}[DetailLevel];
        c.useOcclusionCulling=true;
        c.depthTextureMode|=DepthTextureMode.Depth;
        Shader.SetGlobalFloat("_BayDetail",DetailLevel);
        visibilityDirty=true;
        PlayerPrefs.SetInt("bayDetail",DetailLevel);
    }
    public string CycleOptions(Camera c){
        if(Input.GetKeyDown(KeyCode.F6)){
            timeMode=(timeMode+1)%4;
            return new[]{"Время · авто|Час · авто|Time · auto|Czas · auto","День|День|Day|Dzień","Закат|Захід сонця|Sunset|Zachód","Ночь|Ніч|Night|Noc"}[timeMode];
        }
        if(Input.GetKeyDown(KeyCode.F7)){
            weatherMode=(weatherMode+1)%3;
            return new[]{"Погода · авто|Погода · авто|Weather · auto|Pogoda · auto","Ясно|Ясно|Clear|Pogodnie","Дождь|Дощ|Rain|Deszcz"}[weatherMode];
        }
        if(Input.GetKeyDown(KeyCode.F9)){
            SetDetail(c,(DetailLevel+1)%3);
            return new[]{"Графика · экономная|Графіка · економна|Graphics · low|Grafika · niska","Графика · средняя|Графіка · середня|Graphics · medium|Grafika · średnia","Графика · высокая|Графіка · висока|Graphics · high|Grafika · wysoka"}[DetailLevel];
        }
        return null;
    }
    readonly List<Vector3> lanterns=new List<Vector3>();
    readonly Light[] pools=new Light[6];
    readonly float[] distances=new float[6];
    float nextPoolUpdate;
    void NightLanterns(Vector3 at,bool city){
        if(Time.unscaledTime<nextPoolUpdate)return;
        nextPoolUpdate=Time.unscaledTime+.36f;
        int count=city&&night>.08f?2+DetailLevel*2:0;
        for(int i=0;i<pools.Length;i++){
            if(!pools[i]&&i<count){
                var item=new GameObject("Local street light");
                item.transform.SetParent(transform,false);
                var light=pools[i]=item.AddComponent<Light>();
                light.type=LightType.Point;light.color=new Color(1,.74f,.43f);
                light.shadows=LightShadows.None;light.range=10;light.renderMode=LightRenderMode.Auto;
            }
            distances[i]=44*44;
            if(pools[i])pools[i].enabled=false;
        }
        if(count==0)return;
        foreach(var point in lanterns){
            float d=(at-point).sqrMagnitude;
            if(d>=distances[count-1])continue;
            int k=count-1;
            while(k>0&&d<distances[k-1]){
                distances[k]=distances[k-1];
                pools[k].transform.position=pools[k-1].transform.position;
                k--;
            }
            distances[k]=d;pools[k].transform.position=point;
        }
        for(int i=0;i<count;i++){
            pools[i].intensity=night*1.35f*Mathf.Clamp01((44-Mathf.Sqrt(distances[i]))*.1f);
            pools[i].enabled=pools[i].intensity>.01f;
        }
    }
    void Climate(){
        if(!viewer)return;
        bool city=visibleZone==CityZone&&OutsideCityMenu;
        var pos=viewer.transform.position;
        if(city){
            clockSeconds+=Time.deltaTime;cloudSeconds+=Time.deltaTime;
        }
        float hour=!city?15:timeMode==0?(14+clockSeconds/60)%24:timeMode==1?12:timeMode==2?17.77f:0;
        float phase=(hour-6)*Mathf.PI/12;
        float altitude=Mathf.Sin(phase);
        float dusk=1-Mathf.Clamp01(Mathf.Abs(altitude)*3.2f);
        night=1-Mathf.SmoothStep(0,1,(altitude+.18f)/.38f);
        NightLanterns(pos,city);
        float storm=weatherMode==0?Mathf.SmoothStep(0,1,(-Mathf.Cos(cloudSeconds*.019f)-.54f)*3):weatherMode==2?1:0;
        rain=Mathf.MoveTowards(rain,city?storm:0,Time.deltaTime*.42f);
        wetness=Mathf.MoveTowards(wetness,rain,Time.deltaTime*(rain>wetness?.2f:.035f));
        float outside=city?1:0;
        float x=pos.x-CityX;
        if(city){
            foreach(var s in plan.Stores)if(Mathf.Abs(x-s.X)<s.Width*.5f&&(pos.z-s.Z)*s.Facing>0&&(pos.z-s.Z)*s.Facing<s.Depth)outside=0;
            foreach(var a in elevatedRoutes)if(Mathf.Abs(x-a.X)<2.12f&&Mathf.Abs(pos.z-a.Z)<3)outside=0;
            if(x>317&&x<339&&pos.z>-299&&pos.z< -285)outside=0;
        }
        Shader.SetGlobalFloat("_BayNight",night);Shader.SetGlobalFloat("_BayRain",rain);
        Shader.SetGlobalFloat("_BayDrops",rain*outside);Shader.SetGlobalFloat("_BayWet",wetness);
        sun.transform.rotation=Quaternion.Euler(9+Mathf.Abs(altitude)*52,-90+hour*6,0);
        sun.color=Color.Lerp(Color.Lerp(new Color(1,.95f,.84f),new Color(1,.58f,.33f),dusk),new Color(.5f,.66f,1),night);
        sun.intensity=Mathf.Lerp(1.16f,.24f,night)*(1-.57f*rain);
        var sky=RenderSettings.skybox;
        if(sky&&sky.HasProperty("_SunDir"))sky.SetVector("_SunDir",-sun.transform.forward);
        RenderSettings.fogDensity=.0052f+rain*.0046f+night*.0013f+(DetailLevel==0?.002f:0);
        var day=Color.Lerp(new Color(.74f,.85f,.9f),new Color(.99f,.72f,.51f),dusk);
        RenderSettings.fogColor=Color.Lerp(Color.Lerp(day,new Color(.57f,.65f,.7f),rain),new Color(.092f,.135f,.207f),night);
        RenderSettings.ambientSkyColor=Color.Lerp(new Color(.64f,.72f,.84f),new Color(.18f,.24f,.39f),night)*(1-rain*.22f);
        RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.68f,.62f,.57f),new Color(.15f,.18f,.25f),night);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.46f,.43f,.38f),new Color(.086f,.11f,.165f),night);
    }
}
