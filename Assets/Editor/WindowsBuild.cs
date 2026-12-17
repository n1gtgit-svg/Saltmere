using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class WindowsBuild
{
    static WindowsBuild(){EditorApplication.delayCall+=Configure;}
    static void Configure()
    {
        PlayerSettings.companyName="Saltmere";
        PlayerSettings.productName="Saltmere";
        PlayerSettings.bundleVersion=HarbourWorld.Release;
        PlayerSettings.enableFrameTimingStats=true;
        var setting=typeof(PlayerSettings).GetProperty("insecureHttpOption");
        if(setting!=null)setting.SetValue(null,System.Enum.Parse(setting.PropertyType,"AlwaysAllowed"),null);
    }
    [MenuItem("Saltmere/Build Windows x64")]
    public static void Build()
    {
        Configure();
        Directory.CreateDirectory("Assets/Resources");
        foreach(var shaderName in new[]{"Standard","Sprites/Default","Skybox/Procedural"}){
            string assetPath="Assets/Resources/Saltmere_"+shaderName.Replace('/','_')+".mat";
            if(!AssetDatabase.LoadAssetAtPath<Material>(assetPath)){
                var shader=Shader.Find(shaderName);
                if(!shader)throw new System.Exception("Missing shader "+shaderName);
                AssetDatabase.CreateAsset(new Material(shader),assetPath);
            }
        }
        // Preserve the textured Standard variant used by runtime-generated surfaces.
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/SaltmereVisuals/Textures/T_Concrete_Normal.png");
        const string texturedMaterial="Assets/Resources/Saltmere_StandardNormal.mat";
        if(normal && !AssetDatabase.LoadAssetAtPath<Material>(texturedMaterial)){
            var mat=new Material(Shader.Find("Standard"));
            mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");
            AssetDatabase.CreateAsset(mat,texturedMaterial);
        }
        const string lawn="Assets/Resources/Saltmere_InstancedTurf.mat";
        if(!AssetDatabase.LoadAssetAtPath<Material>(lawn)){
            var blades=new Material(Resources.Load<Shader>("Meadow")){enableInstancing=true};
            AssetDatabase.CreateAsset(blades,lawn);
        }
        AssetDatabase.SaveAssets();
        const string scene="Assets/Harbour.unity";
        if(!File.Exists(scene)){
            var fresh=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            EditorSceneManager.SaveScene(fresh,scene);EditorSceneManager.CloseScene(fresh,true);
        }
        Directory.CreateDirectory("Build/Windows");
        var result=BuildPipeline.BuildPlayer(new[]{scene},"Build/Windows/Saltmere.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new System.Exception("Windows build failed: "+result.summary.result);
    }
}
