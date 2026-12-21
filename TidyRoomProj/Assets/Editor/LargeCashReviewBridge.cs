using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using LargeCash;
using TidyRoom;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class LargeCashReviewBridge {
    const string Command="UserSettings/LargeCashCommand.json";
    static string Output=>Path.GetFullPath("../Analysis/LargeCashCompact20261219");
    static LargeCashReviewBridge(){EditorApplication.update+=Tick;}
    static void Tick(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Command))return;
        try{
            var c=JObject.Parse(File.ReadAllText(Command));File.Delete(Command);Directory.CreateDirectory(Output);
            switch(c["action"]?.ToString()){
                case "play":
                    if(!EditorApplication.isPlaying){
                        EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity");
                        var g=Object.FindFirstObjectByType<RoomGame>();
                        if(c["qa"]?.Value<bool>()==true){g.useSave=true;g.saveSlot="TidyRoom.LargeCash.CompactReview";g.initialLevel=c["level"]?.Value<int>()??1;if(c["reset"]?.Value<bool>()==true){PlayerPrefs.DeleteKey(g.saveSlot);PlayerPrefs.DeleteKey(g.saveSlot+".PrivacyAccepted");PlayerPrefs.DeleteKey("LargeCash.tidyroom:"+g.saveSlot+".Progress");PlayerPrefs.DeleteKey("arrow_newbie_withdraw_guide_v1:"+Uri.EscapeDataString("tidyroom:"+g.saveSlot));PlayerPrefs.Save();}}
                        EditorApplication.isPlaying=true;
                    }break;
                case "stop":EditorApplication.isPlaying=false;break;
                case "restore-editor":
                    if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
                    EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity");RoomPreview.Tall();var normal=Object.FindFirstObjectByType<RoomGame>();
                    File.WriteAllText(Path.Combine(Output,"restored-editor.json"),new JObject{{"playing",EditorApplication.isPlaying},{"scene","Assets/Scenes/TidyRoom.unity"},{"saveSlot",normal.saveSlot},{"useSave",normal.useSave},{"enableLargeCash",normal.enableLargeCash}}.ToString());break;
                case "focus":RoomPreview.Tall();var w=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));w.maximized=true;w.Focus();break;
                case "size":if(c["height"].Value<int>()==960)RoomPreview.Standard();else if(c["height"].Value<int>()==1260)RoomPreview.WidePhone();else RoomPreview.Tall();break;
                case "export":AssetDatabase.ExportPackage("Assets/LargeCash",c["path"].ToString(),ExportPackageOptions.Recurse);break;
                case "audit":
                    var issues=new JArray();var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LargeCash"});
                    foreach(var guid in prefabs){string path=AssetDatabase.GUIDToAssetPath(guid);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);foreach(var t in prefab.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)issues.Add(path+":"+t.name);}
                    if(!Resources.Load<Shader>("LargeCash/Shaders/SourceRewardHalo"))issues.Add("Missing dynamic reward Shader");
                    File.WriteAllText(Path.Combine(Output,"resource-audit.json"),new JObject{{"prefabs",prefabs.Length},{"missingScriptsOrShader",issues},{"unity",Application.unityVersion}}.ToString());break;
                case "probe":Probe();break;
                case "capture":Object.FindFirstObjectByType<LargeCashApp>().StartCoroutine(Capture(c["name"].ToString()));break;
                case "seed":
                    if(!EditorApplication.isPlaying||!Object.FindFirstObjectByType<RoomGame>().saveSlot.Contains("LargeCash.CompactReview"))throw new Exception("QA save required");
                    var a=Object.FindFirstObjectByType<LargeCashApp>();if(a.HasPopup)throw new Exception("Close popup before seeding");
                    var state=LocalProgressStore.Snapshot;state.Merge(c["state"]);PlayerPrefs.SetString(LargeCashApp.SavePrefix+".Progress",state.ToString());PlayerPrefs.Save();a.RefreshUser();Probe();break;
                case "pending-win-fixture":
                    var game=Object.FindFirstObjectByType<RoomGame>();if(!game||!game.saveSlot.Contains("LargeCash.CompactReview")||game.Commercial.HasPopup)throw new Exception("QA save without popup required");
                    var round=(RoomLevel)typeof(RoomGame).GetField("level",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(game);
                    var progress=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));progress.atHome=false;progress.basketOrders=progress.basketOrders.Select(_=>-1).ToArray();progress.basketCounts=progress.basketCounts.Select(_=>0).ToArray();progress.nextOrder=round.Orders.Length;
                    PlayerPrefs.SetString(game.saveSlot,JsonUtility.ToJson(progress));
                    var stored=LocalProgressStore.Snapshot;var pending=LocalProgressStore.Handle("ArrowRewardSettle",new JObject{{"settlement_id","win:room:"+game.LevelNumber},{"level_passed",1},{"progress_ver",stored["progress_ver"]},{"arrow_level_id",game.LevelNumber}});
                    PlayerPrefs.Save();File.WriteAllText(Path.Combine(Output,"pending-win-fixture.json"),new JObject{{"fixture","QA completed-order snapshot, not an actually played extra room"},{"level",game.LevelNumber},{"quote",pending}}.ToString());
                    // Disable the normal quit save so this explicit disk snapshot survives the stop.
                    game.useSave=false;break;
                default:throw new Exception("Unknown command");
            }
        }catch(IOException){return;}catch(Exception e){File.WriteAllText(Path.Combine(Output,"command-error.txt"),e.ToString());Debug.LogException(e);}
    }
    static void Probe(){
        var a=Object.FindFirstObjectByType<LargeCashApp>();var g=Object.FindFirstObjectByType<RoomGame>();
        var o=new JObject{{"utc",DateTimeOffset.UtcNow.ToString("o")},{"playing",EditorApplication.isPlaying},{"screen",new JArray(Screen.width,Screen.height)},{"unity",Application.unityVersion}};
        if(g){o["room"]=new JObject{{"ready",g.Ready},{"level",g.Ready?g.LevelNumber:0},{"removed",g.Ready?g.RemovedCount:0},{"dialog",g.Dialog}};if(g.Ready){o["room"]["baskets"]=new JArray(g.Progress.basketOrders.Select(id=>id<0?-1:RoomCatalog.Level(g.LevelNumber).Orders[id].Type));o["pieces"]=new JArray(g.Pieces.Where(p=>!p.Removed).Select(p=>{var v=g.PiecePosition(p.Index);return new JObject{{"index",p.Index},{"type",p.Type},{"x",v.x},{"y",v.y},{"covered",g.IsCovered(p)}};}));}}
        if(a){o["popup"]=a.PopupName;o["balance"]=a.userData?["cash_balance"];o["snapshot"]=LocalProgressStore.Snapshot;o["guide"]=a.withdrawGuide?.State;var withdraw=a.TopPopup?a.TopPopup.GetComponent<WithdrawPanel>():null;if(withdraw)o["withdrawPage"]=withdraw.Evidence;o["buttons"]=new JArray(a.GetComponentsInChildren<Button>(true).Where(b=>b.gameObject.activeInHierarchy).Select(b=>{var v=RectTransformUtility.WorldToScreenPoint(null,b.transform.position);return new JObject{{"name",b.name},{"x",v.x},{"y",v.y},{"interactable",b.IsInteractable()}};}));o["labels"]=new JArray(a.GetComponentsInChildren<Text>(true).Where(t=>t.gameObject.activeInHierarchy&&!string.IsNullOrEmpty(t.text)).Select(t=>new JObject{{"name",t.name},{"text",t.text}}));}
        if(a&&g&&g.Ready)o["compactHud"]=MeasureHud(g,a);
        var count=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries")?.GetMethod("GetCountsByType",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
        if(count!=null){object[] counts={0,0,0};count.Invoke(null,counts);o["console"]=new JObject{{"errors",(int)counts[0]},{"warnings",(int)counts[1]},{"logs",(int)counts[2]}};}
        var view=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w=>w.GetType().Name=="GameView");if(view){o["gameViewWindow"]=new JArray(view.position.x,view.position.y,view.position.width,view.position.height);var property=view.GetType().GetProperty("targetInParent",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);if(property!=null){var rect=(Rect)property.GetValue(view);float dpi=EditorGUIUtility.pixelsPerPoint;var origin=(view.position.position+rect.position)*dpi;o["renderOnDesktop"]=new JArray(origin.x,origin.y,rect.width*dpi,rect.height*dpi);}}
        if(EditorApplication.isPlaying)o["legacyMouse"]=new JArray(Input.mousePosition.x,Input.mousePosition.y);
        File.WriteAllText(Path.Combine(Output,"latest-state.json"),o.ToString());
    }
    static JObject MeasureHud(RoomGame game,LargeCashApp app){
        float low=Screen.safeArea.yMax;var groups=new JObject();
        foreach(string name in new[]{"nav_left_bg","icon","money_text","withdraw_btn","nav_right_bg","btn_set","btn_change","txt_level","barrage_track_0"}){
            var node=LargeCashApp.Find(app.GameView,name) as RectTransform;if(!node||!node.gameObject.activeInHierarchy)continue;
            var corners=new Vector3[4];node.GetWorldCorners(corners);float min=corners.Min(v=>v.y),max=corners.Max(v=>v.y);low=Mathf.Min(low,min);
            groups[name]=new JArray(min,max);
        }
        foreach(string path in new[]{"UI/Top/RestartButton","UI/Top/PauseButton","UI/Top/RoomHud/Baskets","UI/Top/RoomHud/Tray"}){
            var node=game.levelView.Find(path);if(!node||!node.gameObject.activeInHierarchy)continue;bool any=false;Bounds bounds=default;
            foreach(var renderer in node.GetComponentsInChildren<Renderer>())if(renderer.enabled&&renderer.gameObject.activeInHierarchy&&(renderer is SpriteRenderer||renderer is MeshRenderer)){if(!any){bounds=renderer.bounds;any=true;}else bounds.Encapsulate(renderer.bounds);}
            if(!any)continue;float min=game.roomCamera.WorldToScreenPoint(bounds.min).y,max=game.roomCamera.WorldToScreenPoint(bounds.max).y;low=Mathf.Min(low,min);groups[path]=new JArray(min,max);
        }
        var content=game.levelView.Find("UI/Room/Content");var alpha=new JObject();foreach(string name in new[]{"nav_left_bg","nav_right_bg","btn_set","btn_change"}){var node=LargeCashApp.Find(app.GameView,name);if(node&&node.TryGetComponent<Image>(out var image))alpha[name]=image.color.a;}
        float depth=Screen.safeArea.yMax-low;return new JObject{{"depthPixels",depth},{"depthDesignPixels",depth/(Screen.width/750f)},{"limitDesignPixels",CommercialHudLayout.ReservedHeight},{"withinBudget",depth/(Screen.width/750f)<=CommercialHudLayout.ReservedHeight+.5f},{"containerAlpha",alpha},{"roomScaleXY",new JArray(content.localScale.x,content.localScale.y)},{"groups",groups}};
    }
    static System.Collections.IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());Probe();}finally{Object.Destroy(texture);}}
}
