using UnityEditor;
using UnityEngine;

public static class MarinaCheck
{
    [MenuItem("Saltmere/Check Marina controls and routes")]
    public static void Check()
    {
        int errors=0;
        foreach(string name in new[]{"CoastWind","TidalWash","RainRoof","CityHum"}){
            var clip=Resources.Load<AudioClip>(name);if(!clip||clip.length<17)errors++;
        }
        if(!HarbourWorld.CheckStreetCut())errors++;
        foreach(int h in new[]{0,3,8}){
            var field=Resources.Load<TextAsset>("Streets"+h);
            if(!field||field.bytes.Length%2502!=0)errors++;
        }
        if(Mathf.Abs(HarbourWorld.SwellHeight(93.5f,50)-.62f)>.001f||HarbourWorld.SwellHeight(97.2f,50)!=0)errors++;
        if(!Resources.Load<Texture2D>("SaltmereVisuals/Textures/SM_Cirrus"))errors++;
        var right=Saltmere.MovementAxis(true,false,false,true);
        var left=Saltmere.MovementAxis(true,false,true,false);
        if(Mathf.Abs(right.magnitude-1)>.0001f||Mathf.Abs(right.x-right.z)>.0001f||left.x>=0||right.x<=0)errors++;
        if(Saltmere.MovementAxis(true,true,true,true)!=Vector3.zero)errors++;
        if(Mathf.Abs(HarbourWorld.PavementHeight(328,-292)-4.8f)>.001f)errors++;
        foreach(int side in new[]{-1,1}){
            float previous=.097f;
            for(int j=0;j<=500;j++){
                float u=j/500f;
                float y=HarbourWorld.PavementHeight(side*(158+94*u),-114-204*u);
                if(Mathf.Abs(y-previous)>.08f)errors++;
                previous=y;
            }
            if(Mathf.Abs(previous-(side>0?8:3))>.1f)errors++;
        }
        for(int i=1300;i<1744;i++){
            float x=164+i/10f;
            if(Mathf.Abs(HarbourWorld.PavementHeight(x,-292)-HarbourWorld.PavementHeight(x+.1f,-292))>.021f)errors++;
        }
        for(int index=0;index<100;index++){
            foreach(string lod in new[]{"","Far"}){
                var data=Resources.Load<TextAsset>("Coast/Bay"+index.ToString("00")+lod);
                if(!data||data.bytes.Length<4||data.bytes.Length!=4+49*System.BitConverter.ToInt32(data.bytes,0))errors++;
            }
        }
        foreach(string tex in new[]{"SM_Travertine","SM_Ashlar","SM_Veneer","SM_Bark","SM_Deck","SM_Canopy","SM_Swell","SM_Precast","SM_Tar","SM_Clinker","SM_Meadow","SM_HarbourPlaster","SM_Clay"}){
            int dim=tex=="SM_Travertine"?4096:2048;
            foreach(string suffix in new[]{"_BaseColor","_Normal"}){
                var img=Resources.Load<Texture2D>("SaltmereVisuals/Textures/"+tex+suffix);
                if(!img||img.width!=dim||img.height!=dim)errors++;
            }
        }
        foreach(string asset in new[]{"PalmHD","CaseHD","LanternHD","PortalHD","Azure","Coral","Dune","Oak","Terrace","Steps","Grand","Rows"})foreach(string lod in new[]{"","Far"}){
            var file=Resources.Load<TextAsset>("Coast/"+asset+lod);
            if(!file||file.bytes.Length<4||file.bytes.Length!=4+49*System.BitConverter.ToInt32(file.bytes,0))errors++;
        }
        foreach(string tex in new[]{"SM_MarinaRoad","SM_Limestone","SM_Dune","SM_Render"})foreach(string suffix in new[]{"_BaseColor","_Normal"}){
            var map=Resources.Load<Texture2D>("SaltmereVisuals/Textures/"+tex+suffix);
            if(!map||map.width!=2048||map.height!=2048)errors++;
        }
        foreach(string name in new[]{"CoastalFilm","StreetTar","StreetCurve","BayGlass","PoolRipple","StreamFlow","Afterglow","Meadow","Facade","BaySea","BaySand"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))errors++;
        }
        foreach(string name in new[]{"SM_Spines","SM_Label0","SM_Label1","SM_Label2","SM_Label3"})
            if(!Resources.Load<Texture2D>("SaltmereVisuals/Textures/"+name))errors++;
        foreach(string finish in new[]{"SM_Teak","SM_ParkTurf","SM_Limewash"})
            foreach(string channel in new[]{"_BaseColor","_Normal"})
                if(!Resources.Load<Texture2D>("SaltmereVisuals/Textures/"+finish+channel))errors++;
        foreach(string icon in new[]{"camera","radio","perfume","shades","disc","plate"})
            if(!Resources.Load<Texture2D>("SaltmereVisuals/UI/"+icon))errors++;
        var roots=Resources.Load<TextAsset>("MeadowRoots");
        if(!roots||roots.bytes.Length==0||roots.bytes.Length%12!=0)errors++;
        var chart=Resources.Load<Texture2D>("BayChart");
        if(!chart||chart.width!=2048||chart.height!=2048)errors++;
        if(errors==0)Debug.Log("Marina: axis, ramp, mesh data and texture dimensions passed.");
        else Debug.LogError("Marina: "+errors+" checks failed.");
    }
}
