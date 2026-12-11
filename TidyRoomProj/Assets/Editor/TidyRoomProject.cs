using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TidyRoomProject
{
    public const string ScenePath="Assets/Scenes/TidyRoom.unity";
    [MenuItem("Tidy Room/Open Game Scene")]
    public static void OpenScene() { EditorSceneManager.OpenScene(ScenePath); }

    public static void Configure()
    {
        PlayerSettings.companyName="Circle Games";
        PlayerSettings.productName="Tidy Room";
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon.png");
        if(icon)PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.defaultScreenWidth=540;
        PlayerSettings.defaultScreenHeight=1170;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=true;
        if(!File.Exists(ScenePath))
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var cameraObject=new GameObject("Room Camera");
            cameraObject.tag="MainCamera";
            cameraObject.transform.position=new Vector3(0,0,-10);
            var camera=cameraObject.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=5;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.94f,.87f,.8f);
            cameraObject.AddComponent<AudioListener>();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Views/LevelScenePrefab.prefab");
            if(!source)throw new InvalidOperationException("LevelScenePrefab failed to import");
            var view=(GameObject)PrefabUtility.InstantiatePrefab(source);
            var controller=new GameObject("Tidy Room").AddComponent<RoomGame>();
            controller.levelView=view.transform;controller.roomCamera=camera;
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("Tidy Room scene configured in Unity "+Application.unityVersion);
    }

    [MenuItem("Tidy Room/Validate Project Assets")]
    public static void Audit()
    {
        var issues=new List<string>();
        var itemFiles=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/RoomItems"});
        var names=new HashSet<string>(itemFiles.Select(g=>Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g))));
        int itemCount=0;
        for(int i=1;i<=200;i++)
        {
            var data=RoomCatalog.Level(i);
            if(data==null||data.LevelNumber!=i){issues.Add("Level "+i);continue;}
            foreach(var item in data.Items) if(!names.Contains(item.Id)) issues.Add("Item "+i+"/"+item.Id);
            if(!AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/RoomBackgrounds/"+data.Background+".png"))
                issues.Add("Background "+i+"/"+data.Background);
            itemCount+=data.Items.Length;
            if(i%16==0) EditorUtility.UnloadUnusedAssetsImmediate();
        }
        int sprites=0,views=0,renderers=0;
        int texturesChecked=0;
        foreach(var g in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Interface","Assets/Resources/RoomItems","Assets/Resources/RoomBackgrounds"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(g);
            if(AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType==TextureImporterType.Sprite) sprites++;
            else issues.Add("Texture import mode "+path);
            if(++texturesChecked%512==0) EditorUtility.UnloadUnusedAssetsImmediate();
        }
        foreach (var g in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/Views"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(g);var view=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!view){issues.Add("Prefab "+path);continue;}
            views++;
            foreach(var t in view.GetComponentsInChildren<Transform>(true))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)issues.Add("Missing script "+path+"/"+t.name);
            foreach(var r in view.GetComponentsInChildren<SpriteRenderer>(true)) {if(r.sprite)renderers++;}
        }
        var summary=$"Unity {Application.unityVersion}, levels 200, item placements {itemCount}, sprites {sprites}, views {views}, bound sprite renderers {renderers}, issues {issues.Count}";
        File.WriteAllLines(Path.GetFullPath("../Analysis/Validation/asset-audit.txt"),new[]{summary}.Concat(issues.Distinct()));
        if(issues.Count>0)throw new InvalidOperationException(summary);
        Debug.Log(summary);
    }
}
