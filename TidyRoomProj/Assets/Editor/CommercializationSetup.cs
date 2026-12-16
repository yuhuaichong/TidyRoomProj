using System;
using System.Collections.Generic;
using System.IO;
using TidyCommercial;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CommercializationSetup
{
    const string Catalog="Assets/Resources/Commercial/Catalog.asset";
    const string Request="Temp/CommercializationSetup.request";
    static CommercializationSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
        if(File.Exists(Request)){File.Delete(Request);Build();}
    }
    [MenuItem("Tidy Room/Commercialization/Build Catalog")]
    public static void Build()
    {
        var catalog=AssetDatabase.LoadAssetAtPath<CommercialCatalog>(Catalog);
        if(!catalog){catalog=ScriptableObject.CreateInstance<CommercialCatalog>();AssetDatabase.CreateAsset(catalog,Catalog);}
        var keys=new List<string>();var values=new List<UnityEngine.Object>();
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/ArrowCommercialKit/Views"}))
        {string path=AssetDatabase.GUIDToAssetPath(guid);keys.Add("Views/"+Path.GetFileNameWithoutExtension(path));values.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));}
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/ArrowCommercialKit/Art"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite)continue;
            const string prefix="Assets/ArrowCommercialKit/Art/AssetBundleLocal/";
            keys.Add(path.StartsWith(prefix,StringComparison.Ordinal)?path.Substring(prefix.Length):path.Substring("Assets/ArrowCommercialKit/Art/".Length));values.Add(sprite);
        }
        string fontPath="Assets/ArrowCommercialKit/Art/AssetBundleLocal/Font/NationalPark-Heavy-2.otf";
        keys.Add("Font");values.Add(AssetDatabase.LoadAssetAtPath<Font>(fontPath));
        catalog.keys=keys.ToArray();catalog.assets=values.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
        Debug.Log("[Commercialization] Runtime catalog built: "+keys.Count+" assets.");
    }
}
