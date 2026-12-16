#if UNITY_EDITOR
namespace ArrowCommercialProbe {
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

[InitializeOnLoad] public static class ProbeUiVerification {
    static readonly string Out=@"E:\_商业化\进度商业化版本-箭头Codex\验证";
    static readonly string Request=Path.GetFullPath("Temp/ArrowCommercialUI.request");
    static ProbeUiVerification(){EditorApplication.update+=Poll;}
    static void Poll(){if(!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists(Request)){
        File.Delete(Request);Run();}}
    [MenuItem("Tidy Room/Commercialization/Verify Imported Arrow UI")]
    public static void Run(){
        var lines=new List<string>();
        try{
            var languages=JObject.Parse(File.ReadAllText("Assets/Editor/ArrowCommercialProbe/Language.json"))["rows"].ToDictionary(x=>(string)x["Id"],x=>(string)x["English"]);
            FacadeLanguage.GetText=id=>languages.TryGetValue(id,out var value)?value:"";
            var paths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/ArrowCommercialKit/Views"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x=>x).ToArray();
            if(paths.Length!=20)throw new Exception("Expected 20 prefabs, got "+paths.Length);
            int images=0,texts=0;
            foreach(var path in paths){
                var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!go)throw new Exception("Cannot load "+path);
                foreach(var tr in go.GetComponentsInChildren<Transform>(true))
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject)>0)throw new Exception("Missing script "+path+" / "+tr.name);
                foreach(var image in go.GetComponentsInChildren<Image>(true)){
                    images++;
                    var so=new SerializedObject(image);var prop=so.FindProperty("m_Sprite");
                    if(prop.objectReferenceValue==null&&prop.objectReferenceInstanceIDValue!=0)throw new Exception("Missing sprite "+path+" / "+image.name);
                }
                foreach(var text in go.GetComponentsInChildren<Text>(true)){texts++;if(!text.font)throw new Exception("Missing font "+path+" / "+text.name);}
                lines.Add("- PASS "+Path.GetFileNameWithoutExtension(path)+" imports without missing scripts, broken sprite references or missing Text fonts.");
            }
            Directory.CreateDirectory(Path.Combine(Out,"UI截图"));
            foreach(var name in new[]{"UIWithdrawableMultiple","UIEnterInfo","UIWithdrawStatus","UILuckyUser","UILevelSuccess","UILuckyReward","UILuckySpin","UIEarningTipsPanel"})
                Capture(name,540,960,false);
            Capture("UIWithdrawableMultiple",540,1170,false);Capture("UIWithdrawableMultiple",540,1260,true);
            lines.Add("- PASS 20 prefabs, "+images+" Image components and "+texts+" Text components inspected in Unity "+Application.unityVersion+".");
            lines.Add("- PASS 10 layout captures rendered from imported UGUI prefabs: eight 9:16 pages plus 9:19.5 and 9:21 safe-area goal layouts.");
            File.WriteAllText(Path.Combine(Out,"UI导入与画面验证.md"),"# UI导入与画面验证\n\n环境：TidyRoomProj，Unity "+Application.unityVersion+"；"+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"\n\n"+string.Join("\n",lines)+"\n\n范围：在独立临时附加场景导入/实例化、检查序列化引用和渲染布局，填入示例文本，完成后关闭临时场景。不是TidyRoom实际玩法融合截图，也没有验证全部语种、按钮路由、手机触控或生产广告。玩家原场景和存档不被改动。\n");
            Debug.Log("[ArrowCommercialUI] PASS");
        }catch(Exception e){File.WriteAllText(Path.Combine(Out,"UI导入与画面验证.md"),"# UI导入与画面验证\n\nFAIL\n\n"+string.Join("\n",lines)+"\n\n```\n"+e+"\n```\n");Debug.LogException(e);}
    }
    static void Capture(string name,int width,int height,bool safe){
        Scene previousScene=SceneManager.GetActiveScene();Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);RenderTexture rt=null;Texture2D tex=null;
        try{
            var cameraGo=new GameObject("Preview Camera");SceneManager.MoveGameObjectToScene(cameraGo,scene);
            var camera=cameraGo.AddComponent<Camera>();camera.scene=scene;camera.cameraType=CameraType.Game;camera.orthographic=true;camera.orthographicSize=height*.005f;
            camera.transform.position=new Vector3(0,0,-20);camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.08f,.12f,.19f);camera.cullingMask=1<<30;
            rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);rt.Create();camera.targetTexture=rt;
            var canvasGo=new GameObject("Preview Canvas",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasGo,scene);
            var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
            var rect=(RectTransform)canvasGo.transform;rect.sizeDelta=new Vector2(width,height);rect.localScale=Vector3.one*.01f;
            var area=new GameObject("Safe Area",typeof(RectTransform));area.transform.SetParent(rect,false);
            var safeRect=(RectTransform)area.transform;safeRect.anchorMin=Vector2.zero;safeRect.anchorMax=Vector2.one;
            safeRect.offsetMin=new Vector2(0,safe?32:0);safeRect.offsetMax=new Vector2(0,safe?-64:0);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ArrowCommercialKit/Views/"+name+".prefab");
            var view=UnityEngine.Object.Instantiate(source,safeRect,false);view.name=name;
            view.SetActive(true);
            var root=(RectTransform)view.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=Vector2.zero;root.offsetMax=Vector2.zero;root.localScale=Vector3.one;
            // Original assets use a 1080-wide design; constrain with an intermediate design canvas.
            float scale=width/1080f;
            var design=new GameObject("1080 Design",typeof(RectTransform));design.transform.SetParent(safeRect,false);
            var dr=(RectTransform)design.transform;dr.anchorMin=dr.anchorMax=new Vector2(.5f,.5f);dr.sizeDelta=new Vector2(1080,(height-(safe?96:0))/scale);dr.localScale=Vector3.one*scale;
            root.SetParent(dr,false);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=Vector2.zero;root.offsetMax=Vector2.zero;root.localScale=Vector3.one;
            foreach(var tr in canvasGo.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=30;
            canvas.enabled=false;canvas.enabled=true;
            foreach(var graphic in view.GetComponentsInChildren<Graphic>(true)){graphic.SetAllDirty();graphic.Rebuild(CanvasUpdate.PreRender);}
            Populate(view,name);
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(root);camera.Render();
            var prev=RenderTexture.active;RenderTexture.active=rt;tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();RenderTexture.active=prev;
            var pixels=tex.GetPixels32();var first=pixels[0];int varied=0;
            for(int i=0;i<pixels.Length;i+=37)if(!pixels[i].Equals(first))varied++;
            if(varied<100)throw new Exception("Blank capture: "+name);
            string file=name+"-"+width+"x"+height+(safe?"-safe":"")+".png";File.WriteAllBytes(Path.Combine(Out,"UI截图",file),tex.EncodeToPNG());
        } finally {if(tex)UnityEngine.Object.DestroyImmediate(tex);if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}EditorSceneManager.CloseScene(scene,true);if(previousScene.IsValid())SceneManager.SetActiveScene(previousScene);}
    }
    static void Set(GameObject root,string path,string value){var tr=root.transform.Find(path);if(tr&&tr.TryGetComponent<Text>(out var text)){text.text=value;text.supportRichText=true;}}
    static void Active(GameObject root,string path,bool active){var tr=root.transform.Find(path);if(tr)tr.gameObject.SetActive(active);}
    static void SliderValue(GameObject root,string path,float value){var tr=root.transform.Find(path);if(tr&&tr.TryGetComponent<Slider>(out var slider))slider.value=value;}
    static void SpriteAt(GameObject root,string path,string asset){var tr=root.transform.Find(path);if(tr&&tr.TryGetComponent<Image>(out var image)){image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ArrowCommercialKit/Art/AssetBundleLocal/"+asset);image.enabled=image.sprite!=null;}}
    static void Populate(GameObject view,string name){
        // Keep each authored layout visible. Runtime business state is tested separately.
        foreach(var text in view.GetComponentsInChildren<Text>(true)){
            if(text.text==""||text.text.StartsWith("配置错误"))text.text="";
        }
        if(name=="UIWithdrawGoal"){
            Set(view,"Plane/Balance/BlanceMoney","$831.2");
            foreach(var t in view.GetComponentsInChildren<Text>(true)){
                if(t.name.Contains("GoalText"))t.text="Reach 100% progress";
                if(t.name.Contains("GoldSliderText"))t.text="99.99%";
                if(t.name=="TCValue")t.text="player@example.com";
            }
        }
        if(name=="UIWithdrawableMultiple"){
            Active(view,"Planes/PreLevelPlane",false);Active(view,"Planes/PrePreLevelPlane",false);
            Set(view,"Planes/Plane/CenterBg/curWMoney","$831.2");Set(view,"Planes/Plane/TitleBg/LevelTitle","Level 24");
            Set(view,"Planes/Plane/AccoutInfo/Account","player@example.com");
            Set(view,"Planes/Plane/StageProgress/ProgressTips",CommercialCopy.LongTip(WStatu.Progress,"$1,000",0,0));
            Set(view,"Planes/Plane/StageProgress/CULSlider/ProgressPer","99.99%");SliderValue(view,"Planes/Plane/StageProgress/CULSlider",.9999f);
            Set(view,"Planes/Plane/WithdrawBtn/Text","Withdraw");
            Set(view,"DayNotice/DNTitle","12 / 15 / 2026");Set(view,"DayNotice/DayInfo/peopleNum/PNpeopleCount","48");
            Set(view,"DayNotice/DayInfo/averageCNum/ACNpeopleCount","3");Set(view,"DayNotice/DayInfo/averageWNum/AWNpeopleCount","$1,250");
        }
        if(name=="UIEnterInfo"){
            Active(view,"Plane/ContentBg/Options/HelpBtn",false);
            Active(view,"Plane/ContentBg/InputArea/Phone",false);Active(view,"Plane/ContentBg/InputArea/AddressOrPhoneInput",false);
            var n=view.transform.Find("Plane/ContentBg/InputArea/NameInput");if(n)n.GetComponent<InputField>().text="Player";
            var e=view.transform.Find("Plane/ContentBg/InputArea/AddressInput");if(e)e.GetComponent<InputField>().text="player@example.com";
            string[] channelNames={"venmo","zelle","paypal","cashapp","skrill","revolut"};
            for(int i=1;i<=6;i++){
                string toggle="Plane/ContentBg/Options/Options/Options/PayType"+i+"Toggle";
                Active(view,toggle,true);SpriteAt(view,toggle+"/Mask/PY"+i+"Icon","Sprites/UI/PayType/TogglePic/"+channelNames[i-1]+".png");
            }
            var tick=view.transform.Find("Plane/ContentBg/Options/Options/Tick");var paypal=view.transform.Find("Plane/ContentBg/Options/Options/Options/PayType3Toggle");if(tick&&paypal)tick.position=paypal.position;
        }
        if(name=="UIWithdrawStatus"){
            Active(view,"Plane/Status/CheckInProcess",false);Active(view,"Plane/Status/TargetProcess",true);
            for(int i=3;i<=5;i++)Active(view,"Plane/Status/TargetProcess/TP"+i,false);
            Active(view,"Plane/Status/TargetProcess/TP1",true);Active(view,"Plane/Status/TargetProcess/TP2",true);
            Active(view,"Plane/Status/TargetProcess/TP1/TP1Whirl",false);Active(view,"Plane/Status/TargetProcess/TP1/TP1Correct",true);
            Active(view,"Plane/Status/TargetProcess/TP2/TP1Whirl",true);Active(view,"Plane/BtnContinue",true);
            SliderValue(view,"Plane/Status/TargetProcess/TP1/TP1Line",1);
            Set(view,"Plane/CurMoney/CurMoneyText","$831.2");Set(view,"Plane/OrderInfo/AppTime/ATContent","12.15.2026");Set(view,"Plane/OrderInfo/OrderNum/ONContent","1234567890");
            var copy=CommercialCopy.Status(WStatu.Progress,"$1,000");
            Set(view,"Plane/Status/TargetProcess/TP1/TP1Text",copy.Tp1);Set(view,"Plane/Status/TargetProcess/TP1/TP1TextExplain",copy.Tp1Desc);
            Set(view,"Plane/Status/TargetProcess/TP2/TP2Text",copy.Tp2);Set(view,"Plane/Status/TargetProcess/TP2/TP2TextExplain",copy.Tp2Desc);
            Set(view,"Plane/ProgressExplain",copy.ProgressNote);
        }
        if(name=="UILuckyUser"){
            Set(view,"Plane/RewardMoeny/RewardMoenyText","$31.2");Set(view,"Plane/IntroductionText","Claim your bonus to continue");
        }
        if(name=="UILevelSuccess"||name=="UILuckyReward"){
            Active(view,"Plane/RewardRoot/Reward/CoinIcon",false);Active(view,"Plane/RewardRoot/Reward/MoneyIcon",true);
            Set(view,"Plane/RewardRoot/Reward/MoneyCount","$25.8");Set(view,"Plane/OnlyText","Only $2.58");
            if(name=="UILevelSuccess")Set(view,"Plane/RewardRoot/ImgProgress/TxtProgress","Progress +0.01%");
        }
        if(name=="UILuckySpin"){
            string[] labels={"Cash","Hint","Cash","Cash","Grid","Cash"};
            for(int i=1;i<=6;i++){
                string item="Plane/Turntable/SpinBg/Table/TTItem"+i+"/TTItem"+i;
                Set(view,item+"name",labels[i-1]);
                string asset=i==2?"Sprites/UI/FuncIcon/SFuncIcon_Prop1.png":i==5?"Sprites/UI/FuncIcon/SFuncIcon_Prop2.png":"Sprites/UI/Money/Middle/icon_qianbidui.png";
                SpriteAt(view,item+"Icon",asset);
            }
            Active(view,"BlockMask",false);
        }
    }
}
}
#endif
