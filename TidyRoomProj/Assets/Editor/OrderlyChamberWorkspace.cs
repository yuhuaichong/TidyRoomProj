using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LxHdCode.EditorTools
{
public static class OrderlyChamberWorkspace
{
    public const string SceneRoute="Assets/Scenes/TidyRoom.unity";
    [MenuItem("Tidy Room/Open Game Scene")]
    public static void EnterScene() { EditorSceneManager.OpenScene(SceneRoute); }

    public static void ConfigureEntry()
    {
        PlayerSettings.companyName="Circle Games";
        PlayerSettings.productName="Tidy Room";
        var symbolEntry=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon.png");
        if(symbolEntry)PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{symbolEntry},IconKind.Application);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.defaultScreenWidth=540;
        PlayerSettings.defaultScreenHeight=1170;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=true;
        if(!File.Exists(SceneRoute))
        {
            var sceneEntry=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var lensEntity=new GameObject("Room Camera");
            lensEntity.tag="MainCamera";
            lensEntity.transform.position=new Vector3(0,0,-10);
            var lens=lensEntity.AddComponent<Camera>();
            lens.orthographic=true;lens.orthographicSize=5;lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(.94f,.87f,.8f);
            lensEntity.AddComponent<AudioListener>();
            var originEntryEntry=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Views/LevelScenePrefab.prefab");
            if(!originEntryEntry)throw new InvalidOperationException("LevelScenePrefab failed to import");
            var panelEntry=(GameObject)PrefabUtility.InstantiatePrefab(originEntryEntry);
            var director=new GameObject("Tidy Room").AddComponent<ChamberSession>();
            director.levelView=panelEntry.transform;director.roomCamera=lens;
            EditorSceneManager.SaveScene(sceneEntry,SceneRoute);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneRoute,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("Tidy Room scene configured in Unity "+Application.unityVersion);
    }

    [MenuItem("Tidy Room/Validate Project Assets")]
    public static void Inspection()
    {
        var issuesEntryEntry=new List<string>();
        var objectFiles=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/RoomItems"});
        var namesEntry=new HashSet<string>(objectFiles.Select(gEntry=>Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(gEntry))));
        int objectTotal=0;
        for(int iEntry=1;iEntry<=200;iEntry++)
        {
            var recordEntry=ChamberDirectory.StageEntry(iEntry);
            if(recordEntry==null||recordEntry.LevelNumber!=iEntry){issuesEntryEntry.Add("Level "+iEntry);continue;}
            foreach(var objectEntry in recordEntry.Items) if(!namesEntry.Contains(objectEntry.Id)) issuesEntryEntry.Add("Item "+iEntry+"/"+objectEntry.Id);
            if(!AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/RoomBackgrounds/"+recordEntry.Background+".png"))
                issuesEntryEntry.Add("Background "+iEntry+"/"+recordEntry.Background);
            objectTotal+=recordEntry.Items.Length;
            if(iEntry%16==0) EditorUtility.UnloadUnusedAssetsImmediate();
        }
        int spritesEntry=0,panels=0,renderersEntry=0;
        int texturesCheckedEntry=0;
        foreach(var gEntry in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Interface","Assets/Resources/RoomItems","Assets/Resources/RoomBackgrounds"}))
        {
            var routeEntry=AssetDatabase.GUIDToAssetPath(gEntry);
            if(AssetImporter.GetAtPath(routeEntry) is TextureImporter tiEntry && tiEntry.textureType==TextureImporterType.Sprite) spritesEntry++;
            else issuesEntryEntry.Add("Texture import mode "+routeEntry);
            if(++texturesCheckedEntry%512==0) EditorUtility.UnloadUnusedAssetsImmediate();
        }
        foreach (var gEntry in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/Views"}))
        {
            var routeEntry=AssetDatabase.GUIDToAssetPath(gEntry);var panelEntry=AssetDatabase.LoadAssetAtPath<GameObject>(routeEntry);
            if(!panelEntry){issuesEntryEntry.Add("Prefab "+routeEntry);continue;}
            panels++;
            foreach(var tEntry in panelEntry.GetComponentsInChildren<Transform>(true))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tEntry.gameObject)>0)issuesEntryEntry.Add("Missing script "+routeEntry+"/"+tEntry.name);
            foreach(var rEntry in panelEntry.GetComponentsInChildren<SpriteRenderer>(true)) {if(rEntry.sprite)renderersEntry++;}
        }
        var summaryEntryEntryEntry=$"Unity {Application.unityVersion}, levels 200, item placements {objectTotal}, sprites {spritesEntry}, views {panels}, bound sprite renderers {renderersEntry}, issues {issuesEntryEntry.Count}";
        File.WriteAllLines(Path.GetFullPath("../Analysis/Validation/asset-audit.txt"),new[]{summaryEntryEntryEntry}.Concat(issuesEntryEntry.Distinct()));
        if(issuesEntryEntry.Count>0)throw new InvalidOperationException(summaryEntryEntryEntry);
        Debug.Log(summaryEntryEntryEntry);
    }
}

}
