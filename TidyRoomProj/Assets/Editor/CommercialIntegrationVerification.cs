using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using TidyCommercial;
using TidyRoom;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static partial class CommercialIntegrationVerification
{
    const string Session="TidyRoom.CommercialIntegration";
    const string Save="TidyRoom.CommercialIntegration.IsolatedProgress";
    const string Request="Temp/CommercialIntegration.request";
    static readonly string Output=Path.GetFullPath("../Analysis/Commercialization");
    static readonly List<string> report=new List<string>(),errors=new List<string>();
    static RoomGame game;
    static int step,taps,caseTaps;
    static double started,wait,stageStarted;
    static double heartbeat;
    static int panCursor;
    static float savedScale;
    static double before,expected;
    static string originalMainSave;
    static CommercialController C=>game.Commercial;
    static BindingFlags Private=>BindingFlags.Instance|BindingFlags.NonPublic;
    static CommercialIntegrationVerification(){EditorApplication.update+=Poll;if(SessionState.GetBool(Session+".Restore",false))EditorApplication.delayCall+=Restore;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(!EditorApplication.isPlaying)
        {
            if(SessionState.GetBool(Session,false)&&!EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetBool(Session,false);SessionState.SetBool(Session+".Restore",true);Restore();}
            if(File.Exists(Request)){File.Delete(Request);Run();}
            return;
        }
        if(!SessionState.GetBool(Session,false))return;
        Tick();
    }
    [MenuItem("Tidy Room/Commercialization/Run Actual Gameplay And UI Verification")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        CommercializationSetup.Build();TidyRoomProject.OpenScene();
        const string map="Assets/Resources/LevelMap.json";
        SessionState.SetString(Session+".MapBackup",Convert.ToBase64String(File.ReadAllBytes(map)));
        var mapJson=JObject.Parse(File.ReadAllText(map));var entries=(JArray)mapJson["Levels"];
        var entry=entries.FirstOrDefault(row=>(int)row["LevelNumber"]==34);
        if(entry==null)entries.Add(new JObject{["LevelNumber"]=34,["OrderCount"]=2});else entry["OrderCount"]=2;
        File.WriteAllText(map,mapJson.ToString());AssetDatabase.ImportAsset(map,ImportAssetOptions.ForceSynchronousImport);
        var host=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
        SessionState.SetString(Session+".OriginalSlot",host.saveSlot);
        SessionState.SetString(Session+".OriginalSave",PlayerPrefs.GetString(host.saveSlot,""));
        host.useSave=true;host.saveSlot=Save;host.enableCommercialization=true;
        PlayerPrefs.SetString(Save,JsonUtility.ToJson(new RoomProgress{level=1,coins=1000,lives=5,seconds=180}));
        PlayerPrefs.SetInt(Save+".PrivacyAccepted",1);PlayerPrefs.Save();
        SessionState.SetBool(Session,true);EditorApplication.EnterPlaymode();
    }
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);report.Add("PASS "+message);}
    static void OnLog(string message,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors.Add(message+"\n"+stack);}
    static void Go(int next,double delay=.2){step=next;wait=EditorApplication.timeSinceStartup+delay;stageStarted=EditorApplication.timeSinceStartup;}
    static void Click(string path)
    {
        var root=GameObject.Find(C.Screen);var target=root?root.transform.Find(path):null;
        var button=target?target.GetComponent<Button>():null;
        if(!button||!button.gameObject.activeInHierarchy||!button.interactable)throw new Exception("Button unavailable: "+C.Screen+"/"+path);
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }
    static void Input(string path,string text)=>GameObject.Find(C.Screen).transform.Find(path).GetComponent<InputField>().text=text;
    static void OpenBalance()
    {
        var hud=GameObject.Find("Commercial HUD");if(!hud)throw new Exception("Real HUD is unavailable.");
        ExecuteEvents.Execute(hud,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }
    static void Counter(string name,int value)
    {
        var module=typeof(CommercialController).GetField("module",Private).GetValue(C);
        module.GetType().GetField(name,Private).SetValue(module,value);
    }
    static void Capture(string name,int width=540,int height=960,bool cutout=false)
    {
        Directory.CreateDirectory(Output);var camera=game.roomCamera;var old=camera.targetTexture;float aspect=camera.aspect;
        var frame=new RenderTexture(width,height,24);frame.Create();camera.targetTexture=frame;camera.aspect=(float)width/height;
        game.ApplyLayout(width,height,cutout?new Rect(0,24,width,height-88):new Rect(0,0,width,height));Canvas.ForceUpdateCanvases();camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=frame;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=previous;camera.targetTexture=old;camera.aspect=aspect;frame.Release();UnityEngine.Object.DestroyImmediate(frame);
        game.ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
    }
    static bool Pick()
    {
        if(C.BlocksInput||!game.CommercialPlayable)return false;
        // Real screen coordinates pass through RoomGame.Tap, coverage, reservations and flight callbacks.
        var level=RoomCatalog.Level(game.LevelNumber);
        var types=game.Progress.basketOrders.Where(i=>i>=0).Select(i=>level.Orders[i].Type).ToHashSet();
        var content=game.levelView.Find("UI/Room/Content");
        foreach(var piece in game.Pieces.OrderByDescending(piece=>types.Contains(piece.Type)).ThenByDescending(piece=>piece.Index))
        {
            if(piece.Removed||game.IsCovered(piece))continue;
            if(!types.Contains(piece.Type)&&game.Progress.tray.Count>=game.Progress.trayCapacity-1)continue;
            var points=new List<Vector2>{piece.Bounds.center,new Vector2(piece.Touch.Average(p=>p.x),piece.Touch.Average(p=>p.y))};
            for(int y=1;y<12;y++)for(int x=1;x<12;x++)points.Add(new Vector2(Mathf.Lerp(piece.Bounds.xMin,piece.Bounds.xMax,x/12f),Mathf.Lerp(piece.Bounds.yMin,piece.Bounds.yMax,y/12f)));
            foreach(var point in points)
            {
                if(!piece.Contains(point)||game.Pieces.Any(top=>!top.Removed&&top.Index>piece.Index&&top.Contains(point)))continue;
                Vector2 position=game.roomCamera.WorldToScreenPoint(content.TransformPoint(point/RoomCatalog.PixelsPerUnit));
                if(position.x<3||position.x>Screen.width-3||position.y<3||position.y>Screen.height-3||C.ConsumesPoint(position))continue;
                int count=game.RemovedCount;game.Tap(position);
                if(game.RemovedCount>count){taps++;caseTaps++;return true;}
            }
        }
        // Wide rooms deliberately require the native pan/zoom interaction. Reframe through
        // the same ChangeZoom/ApplyPan functions, then continue tapping visible polygons.
        var remaining=game.Pieces.Where(piece=>!piece.Removed).OrderByDescending(piece=>types.Contains(piece.Type)).ThenByDescending(piece=>piece.Index).ToArray();
        if(remaining.Length>0)
        {
            var target=remaining[(panCursor++)%remaining.Length];
            var zoomMethod=typeof(RoomGame).GetMethod("ChangeZoom",Private);
            float zoom=(float)typeof(RoomGame).GetField("zoom",Private).GetValue(game);
            if(zoom<1.3f)zoomMethod.Invoke(game,new object[]{1.3f/zoom,new Vector2(Screen.width*.5f,Screen.height*.45f)});
            else zoomMethod.Invoke(game,new object[]{1f,new Vector2(Screen.width*.5f,Screen.height*.45f)});
            Vector2 current=content.TransformPoint(target.Bounds.center/RoomCatalog.PixelsPerUnit);
            Vector2 desired=game.roomCamera.ScreenToWorldPoint(new Vector2(Screen.width*.5f,Screen.height*.45f));
            var pan=typeof(RoomGame).GetField("pan",Private);pan.SetValue(game,(Vector2)pan.GetValue(game)+desired-current);
            typeof(RoomGame).GetMethod("ApplyPan",Private).Invoke(game,null);
        }
        return false;
    }
    static void HandleIncidentalPopup()
    {
        if(C.Screen=="UILuckySpin")
        {
            var spin=GameObject.Find(C.Screen).transform.Find("Plane/LotteryBtn").GetComponent<Button>();
            if(!C.Store.Get("pendingChestType",-1).Equals(-1))return;
            if(spin.interactable)Click("Plane/LotteryBtn");
        }
        else if(C.Screen=="UILuckyReward")Click("Plane/AdBtn");
    }
    static void Tick()
    {
        try
        {
            if(!game)
            {
                game=UnityEngine.Object.FindFirstObjectByType<RoomGame>();if(!game||!game.Ready){game=null;return;}
                if(started==0)
                {
                    started=stageStarted=EditorApplication.timeSinceStartup;savedScale=Time.timeScale;
                    originalMainSave=SessionState.GetString(Session+".OriginalSave","");
                    Application.logMessageReceived+=OnLog;Directory.CreateDirectory(Output);
                }
            }
            if(EditorApplication.timeSinceStartup-started>480)throw new TimeoutException("Commercial actual-flow timeout at step "+step);
            if(errors.Count>0)throw new InvalidOperationException("Unity reported an error during actual flow; see the captured error log.");
            if(EditorApplication.timeSinceStartup>heartbeat)
            {
                heartbeat=EditorApplication.timeSinceStartup+2;
                File.WriteAllText(Path.Combine(Output,"status.json"),new JObject{["step"]=step,["screen"]=C?C.Screen:"",["nativeDialog"]=game.Dialog,["room"]=game.LevelNumber,["removed"]=game.RemovedCount,["taps"]=taps,["checks"]=report.Count,["playable"]=game.CommercialPlayable,["blocked"]=C&&C.BlocksInput,["tray"]=game.Progress.tray.Count}.ToString());
                if(step==8)Capture("debug-room-34-current");
            }
            if(EditorApplication.timeSinceStartup<wait)return;
            if(step>=29){TickAdvanced();return;}
            switch(step)
            {
                case 0:
                    Require(C&&C.Screen=="UIEarningTipsPanel","Real startup loads the production commercial controller and early earning panel.");
                    Require(game.Progress.coins==1000&&FacadePlayer.GetMoney()==0,"Original 1,000 coins and separate zero withdrawal wallet coexist.");
                    Capture("01-startup-earning");Click("Plane/BtnStart");Go(1,1.6);break;
                case 1:
                    Require(!C.BlocksInput,"Banner completes and restores actual board input.");Capture("02-playable-room-hud");
                    OpenBalance();Go(2);break;
                case 2:
                    Require(C.Screen=="UIWithdrawableMultiple","Actual HUD opens the primary migrated withdrawal view.");
                    Click("Planes/Plane/WithdrawBtn");Require(C.Screen=="UIWithdrawableMultiple"&&FacadeWithdraw.GetWStatu()==WStatu.Progress,"Missing account blocks withdrawal before stage validation.");
                    int removed=game.RemovedCount;game.Tap(game.PiecePosition(0));Require(game.RemovedCount==removed,"Commercial modal prevents click-through into the real board.");
                    Click("Planes/Plane/AccoutInfo/BtnEdit");Go(3);break;
                case 3:
                    Require(C.Screen=="UIEnterInfo","Edit routes to the actual account entry view.");
                    Input("Plane/ContentBg/InputArea/NameInput","Player");
                    Input("Plane/ContentBg/InputArea/AddressInput","bad");Input("Plane/ContentBg/InputArea/AddressOrPhoneInput","bad");Input("Plane/ContentBg/InputArea/Phone/PhoneInput","bad");
                    Click("Plane/ConfirmBtn");Require(C.Screen=="UIEnterInfo","Invalid contact does not commit an account.");
                    Input("Plane/ContentBg/InputArea/AddressInput","player@example.com");Input("Plane/ContentBg/InputArea/AddressOrPhoneInput","player@example.com");Input("Plane/ContentBg/InputArea/Phone/PhoneInput","1234567890");
                    Capture("03-account-entry");Click("Plane/ConfirmBtn");Go(4);break;
                case 4:
                    Require(FacadeWithdraw.HasAccount()&&C.Screen=="UIWithdrawableMultiple","Valid account persists and returns to primary withdrawal view.");
                    var overlay=GameObject.Find("Commercial Canvas").GetComponent<Canvas>();int overlayLayer=SortingLayer.GetLayerValueFromID(overlay.sortingLayerID);
                    Require(game.levelView.GetComponentsInChildren<Renderer>().Where(renderer=>renderer.enabled&&renderer.gameObject.activeInHierarchy).All(renderer=>
                        SortingLayer.GetLayerValueFromID(renderer.sortingLayerID)<overlayLayer||SortingLayer.GetLayerValueFromID(renderer.sortingLayerID)==overlayLayer&&renderer.sortingOrder<overlay.sortingOrder),
                        "Actual commercial modal renders above every active native room, basket, tray and control renderer.");
                    Capture("04-withdraw-progress");Click("Planes/Plane/ExitBtn");Time.timeScale=8;Go(5,.3);break;
                case 5:
                    if(C.Screen=="UILevelSuccess"){Go(6,0);break;}
                    HandleIncidentalPopup();Pick();break;
                case 6:
                    Require(game.LevelNumber==1&&game.Progress.basketOrders.All(i=>i<0),"Real taps, flights and basket completions finish the first room.");
                    Require(caseTaps>0&&FacadeWithdraw.GetProgress()>=.09999f&&game.Progress.coins==1000,"Logical completion adds 10% exactly once before reward claim, without crediting old coins yet.");
                    before=FacadePlayer.GetMoney();expected=C.Store.Get("pendingReward",0f);Capture("05-real-room-settlement");
                    Click("Plane/AdBtn");Go(7,1.6);break;
                case 7:
                    Require(game.LevelNumber==2&&game.Progress.coins==1020,"Claim unavailable-ad branch advances the real room and credits original win coins once.");
                    Require(Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Claim credits full commercial reward when no actual SDK is ready.");
                    Require(C.Events.Any(e=>e.name=="ad_unavailable"),"Unavailable provider is recorded rather than presented as a watched ad.");
                    // Seed only the long economic gate; the final room still uses actual gameplay.
                    FacadeWithdraw.GMApplyJumpProgress(31);Require(Math.Abs(FacadeWithdraw.GetProgress()-.9999f)<.00001f,"Explicit checkpoint at completed logical goal 23 creates 99.99%, without pre-completing logical goal 24.");
                    game.OpenLevel(34);Require(game.Progress.activeOrderCount==2,"Room-34 transition fixture uses two actual orders; the original authored map is backed up for restoration.");caseTaps=0;Go(8,1.6);break;
                case 8:
                    if(C.Screen=="UILevelSuccess"){Go(9,0);break;}
                    HandleIncidentalPopup();Pick();break;
                case 9:
                    Require(caseTaps>0&&game.LevelNumber==34&&FacadeWithdraw.GetProgress()==1,"After an explicit 99.99% fixture, real room-34 gameplay reaches 100%.");
                    Require(FacadeWithdraw.GetWStatu()==WStatu.Progress,"Progress goal completion alone does not change the stage.");
                    before=FacadePlayer.GetMoney();expected=Math.Max(.01,C.Store.Get("pendingReward",0f)/10d);Click("Plane/OnlyText/OnlyBtn");Go(10,1.6);break;
                case 10:
                    Require(game.LevelNumber==35&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Only below passive threshold grants one tenth and advances the actual room.");
                    Time.timeScale=1;OpenBalance();Click("Planes/Plane/WithdrawBtn");Go(11,.2);break;
                case 11:
                    Require(C.Screen=="UIWithdrawStatus"&&FacadeWithdraw.GetWStatu()==WStatu.Duration&&FacadeWithdraw.GetStatusDisplayStatu()==WStatu.Progress,"Actual primary status view displays prior Progress while entering Duration.");
                    Require(!GameObject.Find(C.Screen).transform.Find("Plane/BtnContinue").gameObject.activeSelf,"Status animation gates Continue until its real 1.7-second sequence completes.");
                    Go(12,1.7);break;
                case 12:
                    Capture("06-progress-to-duration-status");Click("Plane/BtnContinue");FacadeWithdraw.OnPlayerAction();before=FacadeWithdraw.GetWithdrawProgress();Go(13,.7);break;
                case 13:
                    Require(FacadeWithdraw.GetWithdrawProgress()>before,"Duration is advanced by the real running module, not an isolated fake clock.");
                    FacadeWithdraw.GMAddDurationSeconds(1200);Require(FacadeWithdraw.GetWStatu()==WStatu.Duration,"Accelerating the long duration gate does not auto-advance stage.");
                    OpenBalance();Click("Planes/Plane/WithdrawBtn");Go(14,1.9);break;
                case 14:
                    Require(FacadeWithdraw.GetWStatu()==WStatu.TargetW&&FacadeWithdraw.NeedMoneyBonus(),"Duration request enters amount stage with pending bonus.");
                    Click("Plane/BtnContinue");before=FacadePlayer.GetMoney();Go(15);break;
                case 15:
                    Require(C.Screen=="UILuckyUser"&&FacadePlayer.GetMoney()==before,"Opening the real bonus page displays but does not credit money.");
                    Capture("07-pending-bonus");
                    // Save/recreate the production controller and host, exercising real RoomProgress serialization.
                    Recreate();Go(16,2);break;
                case 16:
                    Require(C.Screen=="UILuckyUser"&&FacadeWithdraw.NeedMoneyBonus(),"Recreated game resumes pending bonus ahead of gameplay.");
                    before=FacadePlayer.GetMoney();expected=FacadeWithdraw.CalcMoneyBonus();Click("Plane/ClaimBtn");Go(17,1.6);break;
                case 17:
                    Require(!FacadeWithdraw.NeedMoneyBonus()&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Resumed bonus commits wallet and claim marker once through the real save.");
                    float target=FacadeWithdraw.GetWTarget();FacadePlayer.AddMoney(Math.Max(0,target-.001-FacadePlayer.GetMoney()));
                    Require(FacadeWithdraw.IsStageGoalReached(),"Displayed currency precision accepts a rounded-to-target amount.");
                    OpenBalance();Capture("08-amount-withdraw");Click("Planes/Plane/WithdrawBtn");Go(18,1.9);break;
                case 18:
                    Require(FacadeWithdraw.GetWStatu()==WStatu.CheckIn,"Amount request enters CheckIn through actual UI routing.");
                    Capture("09-amount-to-checkin");Click("Plane/BtnContinue");Go(19,.3);break;
                case 19:
                    for(int i=36;i<71;i++)FacadeWithdraw.OnGameplayLevelCleared(i);
                    Require(FacadeWithdraw.IsStageGoalReached(),"Explicit clear-event fixture reaches the source's seven check-in counters.");
                    before=FacadePlayer.GetMoney();OpenBalance();Click("Planes/Plane/WithdrawBtn");Go(20,1.9);break;
                case 20:
                    Require(FacadeWithdraw.GetWStatu()==WStatu.CheckIn&&!FacadeWithdraw.GetCanWithdraw()&&FacadePlayer.GetMoney()==before,"Completed check-in UI neither pays out, clears balance nor leaves the final stage.");
                    Capture("10-completed-checkin-status");Click("Plane/BtnContinue");Go(21,.3);break;
                case 21:
                    if(C.Screen!=""){HandleIncidentalPopup();break;}
                    Counter("chestEatCount",0);
                    game.CommercialAdsProvider=new TestAds();
                    TestAds.Next=CommercialAdSignal.Rewarded;before=FacadePlayer.GetMoney();
                    for(int i=0;i<7;i++)FacadeWithdraw.OnElimination(false);
                    // Trigger timer naturally under the validated minimum 10-second config.
                    C.ApplyConfig("{\"ext\":{\"ClockTimeArr\":\"10,10,10,10,10\",\"LimitLinkCount\":7}}");
                    Go(22,.2);break;
                case 22:
                    if(C.Screen!="UILuckyReward")break;
                    Capture("11-real-timed-lucky-reward");before=FacadePlayer.GetMoney();Click("Plane/AdBtn");Go(23,.3);break;
                case 23:
                    Require(C.Screen!="UILuckyReward"&&FacadePlayer.GetMoney()>before,"Actual timed lucky reward flows through successful provider signals once.");
                    Require(C.Events.Any(e=>e.name=="ad_signal"&&e.detail.EndsWith("Rewarded")),"Production ad bridge consumes earned-reward signals.");
                    before=FacadePlayer.GetMoney();TestAds.Next=CommercialAdSignal.Failed;
                    C.OpenLuckyReward();Click("Plane/AdBtn");Go(24,.3);break;
                case 24:
                    Require(FacadePlayer.GetMoney()>before&&C.Screen!="UILuckyReward","Active ad failure still grants the source's full lucky reward and closes the real UI.");
                    TestAds.Next=CommercialAdSignal.Rewarded;FacadeWithdraw.OnLuckyChestClosed();Counter("chestEatCount",0);
                    for(int i=0;i<55;i++)FacadeWithdraw.OnElimination(false);
                    Go(25,.7);break;
                case 25:
                    if(C.Screen!="UILuckySpin")break;
                    Capture("12-regular-chest");Click("Plane/LotteryBtn");Go(26,.2);break;
                case 26:
                    Require(C.Store.Get("pendingChestType",-1)>=0,"Real spin persists its selected pending reward before animation completes.");
                    before=FacadePlayer.GetMoney();expected=C.Store.Get("pendingChestType",-1)==0?C.Store.Get("pendingChestAmount",0f):0;
                    Recreate();Go(27,4.4);break;
                case 27:
                    Require(C.Store.Get("pendingChestType",-1)==-1,"Restart resumes and consumes the persisted spinning reward.");
                    Require(Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Pending chest reward credits exactly once after controller recreation.");
                    OpenBalance();Capture("13-integrated-withdraw-tall",540,1170);Capture("14-integrated-withdraw-cutout",540,1260,true);
                    Click("Planes/Plane/ExitBtn");Go(28,.3);break;
                case 28:
                    Require(PlayerPrefs.GetString(SessionState.GetString(Session+".OriginalSlot",""),"")==originalMainSave,"Real-flow tests preserve the user's original main save byte for byte.");
                    Require(errors.Count==0,"Full actual-gameplay/UI run captured zero Unity errors or exceptions.");
                    report.Add("Actual input: "+taps+" accepted screen-coordinate RoomGame.Tap collections, real flights and basket completion callbacks. Room 1 uses the unchanged authored order map; room 34 temporarily selects a two-order prefix. Long progress/duration/check-in gates use explicit fixtures; they are not represented as 34 manually replayed rooms or seven real dates.");
                    Go(29,.3);break;
            }
        }
        catch(Exception error){errors.Add(error.ToString());Finish(false);}
    }
    static void Recreate()
    {
        var camera=game.roomCamera;var view=game.levelView;
        C.Shutdown();UnityEngine.Object.Destroy(game.gameObject);UnityEngine.Object.Destroy(view.gameObject);
        var go=new GameObject("Tidy Room — Commercial integration reload");go.SetActive(false);
        var replacement=go.AddComponent<RoomGame>();replacement.roomCamera=camera;replacement.useSave=true;replacement.saveSlot=Save;replacement.enableCommercialization=true;
        go.SetActive(true);game=replacement;
    }
    static void Finish(bool success)
    {
        http?.Dispose();http=null;
        Application.logMessageReceived-=OnLog;Time.timeScale=savedScale==0?1:savedScale;
        if(game){game.Commercial?.Shutdown();game.useSave=false;}
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output,"actual-integration-report.md"),"# TidyRoom actual gameplay and UI verification\n\n"+(success?"PASS":"FAIL")+"\n\n"+string.Join("\n",report.Select(x=>"- "+x))+"\n\n"+string.Join("\n",errors)+"\n");
        File.WriteAllText(Path.Combine(Output,"actual-integration-exit.txt"),success?"0":"1");
        SessionState.SetBool(Session,false);SessionState.SetBool(Session+".Restore",true);PlayerPrefs.DeleteKey(Save);PlayerPrefs.DeleteKey(Save+".PrivacyAccepted");PlayerPrefs.Save();
        EditorApplication.ExitPlaymode();EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Restore;return;}
        string backup=SessionState.GetString(Session+".MapBackup","");
        if(backup.Length>0)
        {
            byte[] original=Convert.FromBase64String(backup);const string map="Assets/Resources/LevelMap.json";
            File.WriteAllBytes(map,original);AssetDatabase.ImportAsset(map,ImportAssetOptions.ForceSynchronousImport);SessionState.EraseString(Session+".MapBackup");
            var reportPath=Path.Combine(Output,"actual-integration-report.md");if(File.Exists(reportPath))File.AppendAllText(reportPath,"\n- PASS Original LevelMap asset restored byte for byte after the temporary room-34 order fixture.\n");
        }
        SessionState.EraseBool(Session+".Restore");
        TidyRoomProject.OpenScene();
    }
    sealed class TestAds:ICommercialAdProvider
    {
        public static CommercialAdSignal Next=CommercialAdSignal.Rewarded;
        public bool IsReady(CommercialAdKind kind,string placement)=>kind!=CommercialAdKind.AppOpen;
        public void Show(CommercialAdKind kind,string id,string placement,Action<CommercialAdSignal> signal)
        {
            signal(CommercialAdSignal.Displayed);signal(Next);
            if(Next==CommercialAdSignal.Rewarded){signal(CommercialAdSignal.Rewarded);signal(CommercialAdSignal.Closed);}
        }
    }
}
