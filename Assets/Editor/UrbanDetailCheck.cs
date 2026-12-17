using UnityEditor;
using UnityEngine;

public static class UrbanDetailCheck
{
    [MenuItem("Saltmere/Validate 0.11.4 visual assets")]
    public static void Validate()
    {
        int errors=0;
        foreach(string name in new[]{"CoastalSky","CoastalGrade","BaySea","BaySand","BayGlass"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader||!shader.isSupported){Debug.LogError("Missing or unsupported shader: "+name);errors++;}
        }
        foreach(string surface in new[]{"Wood","PalmBark","LeafDetail","SeaRipple"}){
            foreach(string suffix in new[]{"BaseColor","Normal"}){
                string path="Assets/Resources/SaltmereVisuals/Textures/SM_"+surface+"_"+suffix+".png";
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!texture||texture.width!=1024||texture.height!=1024||!importer){Debug.LogError("Missing/incorrect texture: "+path);errors++;continue;}
                if(suffix=="Normal"&&importer.textureType!=TextureImporterType.NormalMap){Debug.LogError("Normal map import: "+path);errors++;}
            }
        }
        if(errors==0)Debug.Log("Saltmere 0.11.4 visual resources validated. Play Mode and FPS still require manual checks.");
        else Debug.LogError("Saltmere visual asset validation: "+errors+" errors.");
    }
}
