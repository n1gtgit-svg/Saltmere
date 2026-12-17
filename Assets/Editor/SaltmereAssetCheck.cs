using UnityEditor;
using UnityEngine;

// A check to run inside Unity after import, before Play. Does not modify save files.
public static class SaltmereAssetCheck
{
    const string root="Assets/Resources/SaltmereVisuals/";
    [MenuItem("Saltmere/Validate 2.1.0 assets")]
    public static void Validate()
    {
        int errors=0;
        foreach(string name in new[]{"BayGlass","BayLettering","BaySea","BaySand",
            "Afterglow","CoastalFilm","CoastalGrade","CoastalSky","Facade","Meadow",
            "PoolRipple","StreamFlow","StreetCurve","StreetTar"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader)){
                errors++;Debug.LogError("Saltmere: missing or invalid shader "+name);
            }
        }
        if(!System.IO.File.Exists(System.IO.Path.Combine(Application.streamingAssetsPath,"bay_shops.json"))){
            Debug.LogError("Saltmere: missing store layout");errors++;
        }
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(root+"PlayerAvatar.prefab");
        var animator=model?model.GetComponentInChildren<Animator>(true):null;
        if(!animator||!animator.avatar||!animator.avatar.isValid||!animator.avatar.isHuman){Debug.LogError("Saltmere: missing valid humanoid avatar");errors++;}
        foreach(string name in new[]{"HumanM@Idle01","HumanM@Walk01_Forward","HumanM@Run01_Forward","HumanM@Turn01_Left","HumanM@Turn01_Right"}){
            bool valid=false;
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(root+"Motion/"+name+".fbx")){
                var clip=asset as AnimationClip;
                if(clip&&clip.humanMotion&&!clip.name.StartsWith("__preview__")){valid=true;Debug.Log("Saltmere: imported humanoid clip "+clip.name+" ("+clip.length+" s)");break;}
            }
            if(!valid){Debug.LogError("Saltmere: invalid humanoid clip: "+name);errors++;}
        }
        foreach(string surface in new[]{"SM_MarinaRoad","SM_Limestone","SM_Dune","SM_Render","SM_BayPavers","SM_BayRoad","SM_Stucco","SM_Sand","SM_Water","SM_Pavement","T_RedBrick"}){
            string texturePath=root+"Textures/"+surface+"_BaseColor.png";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if(!texture||texture.wrapMode!=TextureWrapMode.Repeat){
                errors++;
                Debug.LogError("Saltmere: missing or non-repeating Bay texture "+texturePath);
            }
        }
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{root+"CityKit"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            bool valid=false;
            if(prefab)foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh){valid=true;break;}
            if(!valid){Debug.LogError("Saltmere: missing city prefab mesh: "+path);errors++;}
            if(prefab)foreach(var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))foreach(var mat in renderer.sharedMaterials)
                if(!mat||!mat.shader||!mat.shader.isSupported){Debug.LogError("Saltmere: material missing/unsupported: "+path);errors++;}
        }
        if(errors==0)Debug.Log("Saltmere 2.1.0: imported avatar, clips and city prefab checks passed. Continue with Play Mode.");
        else Debug.LogError("Saltmere 2.1.0: "+errors+" asset checks failed. See preceding messages.");
    }
}

public sealed class SaltmereCharacterImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(assetPath=="Assets/ThirdParty/CharacterPackMale/Male.fbx"){
            var importer=(ModelImporter)assetImporter;
            // Avoid normals warnings for facial hair blend shapes lacking smoothing groups.
            importer.importBlendShapeNormals=ModelImporterNormals.None;
        }
    }
}
