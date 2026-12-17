using UnityEditor;

public class SaltmereTextureImport : AssetPostprocessor
{
    const string CityTextures = "Assets/CityAssets/Textures/";
    static readonly string[] CityNormals = {
        "RedBrick", "Trim", "MarbleFloor", "MetalConcrete",
        "Concrete", "RoofSlate", "Ornaments", "Dirt"
    };

    [InitializeOnLoadMethod]
    static void ScheduleNormalRepair()
    {
        EditorApplication.delayCall += RepairNormals;
    }

    [MenuItem("Saltmere/Repair city normal maps")]
    static void RepairNormals()
    {
        foreach (var name in CityNormals)
        {
            var path = CityTextures + "T_" + name + "_Normal.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType == TextureImporterType.NormalMap) continue;
            importer.textureType = TextureImporterType.NormalMap;
            importer.convertToNormalmap = false;
            importer.SaveAndReimport();
        }
    }

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith(CityTextures) && assetPath.EndsWith("_Normal.png")) {
            var normal = (TextureImporter)assetImporter;
            normal.textureType = TextureImporterType.NormalMap;
            normal.convertToNormalmap = false;
            return;
        }
        if(assetPath.StartsWith("Assets/Resources/SaltmereVisuals/UI/")){
            var uiImporter=(TextureImporter)assetImporter;uiImporter.wrapMode=UnityEngine.TextureWrapMode.Clamp;
            uiImporter.mipmapEnabled=false;uiImporter.alphaIsTransparency=true;uiImporter.textureCompression=TextureImporterCompression.Uncompressed;return;
        }
        if(!assetPath.StartsWith("Assets/Resources/SaltmereVisuals/Textures/"))return;
        var importer=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("SM_Tide.png")){
            importer.sRGBTexture=false;importer.wrapMode=UnityEngine.TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;return;
        }
        importer.maxTextureSize=assetPath.Contains("SM_Travertine")?4096:2048;
        importer.mipmapEnabled=true;
        importer.anisoLevel=assetPath.Contains("SM_Tar")?16:8;
        importer.filterMode=UnityEngine.FilterMode.Trilinear;
        importer.wrapMode=UnityEngine.TextureWrapMode.Repeat;
        if(assetPath.EndsWith("_Normal.png"))importer.textureType=TextureImporterType.NormalMap;
    }
}
