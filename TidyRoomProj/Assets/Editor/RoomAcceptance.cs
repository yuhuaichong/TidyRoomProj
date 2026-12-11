using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Any=Google.Protobuf.WellKnownTypes.Any;
using TidyRoom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class RoomAcceptance
{
    const string Session="TidyRoom.Acceptance";
    static readonly string Output=Path.GetFullPath("../Analysis/Validation");
    static int step,frames;
    static double waitUntil;
    static bool watching, sawNotice;
    static bool running;
    static double firstFrame;
    static RoomGame game;
    static RenderTexture frame;
    static Vector2 originalClick;
    [Serializable] class Route { public Move[] moves; }
    [Serializable] class Move { public int x,y,index,centered_x,coin_continue; public string swipe; }
    static int auditLevel=1,placed;
    static int missingRoutes,failedRoutes;
    static int routeCoins=240; // Five release wins and the verified third-room 900-coin continue.
    static readonly bool playEveryRoute=Environment.GetCommandLineArgs().Contains("-playAllRoomRoutes");
    static readonly bool checkRewardAndLoop=Environment.GetCommandLineArgs().Contains("-checkRewardAndLoop");
    static readonly bool checkSettingsLinks=Environment.GetCommandLineArgs().Contains("-checkSettingsLinks");
    static readonly bool checkRoomSounds=Environment.GetCommandLineArgs().Contains("-checkRoomSounds");
    static readonly bool checkAdCallbacks=Environment.GetCommandLineArgs().Contains("-checkAdCallbacks");
    static string ReportName => checkAdCallbacks?"ad-callbacks":checkRoomSounds?"room-sounds":checkSettingsLinks?"settings-links":checkRewardAndLoop?"reward-and-loop":"playmode";
    const string RuleSave="TidyRoom.Acceptance.RewardAndLoop";
    const string SettingsSave="TidyRoom.Acceptance.Settings";
    const string SoundSave="TidyRoom.Acceptance.Sounds";
    const string AdSave="TidyRoom.Acceptance.Ads";
    sealed class ManualAds : IRewardedAdProvider
    {
        public bool ready=true;
        public Action<bool> loaded;
        public bool IsReady(AdPlacement placement)=>ready;
        public void Load(AdPlacement placement,Action<bool> completed){loaded=completed;}
        public AdRequest request;
        public Action<AdOutcome> complete;
        public void Show(AdRequest value,Action<AdOutcome> callback){request=value;complete=callback;}
    }
    static ManualAds testAds;
    static Action<AdOutcome> oldAdCallback;
    sealed class ManualStore : IPurchaseProvider,IPurchaseVerifier
    {
        public PurchaseRequest request;
        public Action<PurchaseResult> complete;
        public Action<bool> verified;
        public int confirmations;
        public void Purchase(PurchaseRequest value,Action<PurchaseResult> callback){request=value;complete=callback;}
        public void Restore(Action<PurchaseResult> purchase,Action<bool> completed){purchase(TestPurchase());completed(true);}
        public void Confirm(PurchaseResult purchase){confirmations++;}
        public void Verify(PurchaseResult purchase,Action<bool> callback){verified=callback;}
    }
    static ManualStore testStore;
    sealed class ProfileTransport : HttpMessageHandler
    {
        public TidyRoom.ServerProtocol.UpdateUsernameRequest Submitted;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellation)
        {
            var envelope=TidyRoom.ServerProtocol.Request.Parser.ParseFrom(await request.Content.ReadAsByteArrayAsync());
            Submitted=envelope.Payload.Unpack<TidyRoom.ServerProtocol.UpdateUsernameRequest>();
            var response=new TidyRoom.ServerProtocol.Response{
                Result=TidyRoom.ServerProtocol.ResponseResult.Success,
                Payload=Any.Pack(new TidyRoom.ServerProtocol.UpdateUsernameResponse{NameChangeCount=1})
            };
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(response.ToByteArray())};
        }
    }
    static ProfileTransport profileTransport;
    sealed class ManualInterstitial : IInterstitialAdProvider
    {
        public bool IsReady => true;
        public AdRequest request;
        public Action<AdOutcome> complete;
        public void Show(AdRequest value,Action<AdOutcome> callback){request=value;complete=callback;}
    }
    static ManualInterstitial testInterstitial;
    static string priorAdDate;
    static int currencyBeforeModalPurchase;
    static int currencyBeforeBundle;
    static long bundleEndTime;
    static int filledOrder,fillCount,removedBeforeFill;
    static void TapLevelControl(string path)
    {
        game.Tap(game.roomCamera.WorldToScreenPoint(game.levelView.Find(path).position));
    }
    static PurchaseResult TestPurchase()=>new PurchaseResult{Outcome=PurchaseOutcome.Purchased,
        ProductId="tidyroom.coinoffer1",TransactionId="test-coin-order",Receipt="controlled-receipt"};
    static bool sawSuperHardTag;
    static bool sawMouthMask;
    static AsyncOperation unloading;
    static RoomProgress checkpoint;
    static bool trackingTour;
    static float tourStartTime,tourLeft,tourRight;
    static bool trackingHardReward,sawHardMultiplier,capturedHardTag;
    static readonly List<string> facts=new List<string>(), errors=new List<string>();
    static RoomAcceptance()
    {
        if(SessionState.GetBool(Session,false)) EditorApplication.update+=Tick;
        if(SessionState.GetBool("TidyRoom.OpenPreview",false))
            EditorApplication.delayCall+=OpenPreviewAfterTest;
    }
    static void OpenPreviewAfterTest()
    {
        if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=OpenPreviewAfterTest;return;}
        SessionState.EraseBool("TidyRoom.OpenPreview");
        RoomPreview.Tall();
    }
    [MenuItem("Tidy Room/Run Play Mode Verification")]
    static void RunFromMenu()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Run();
    }
    [MenuItem("Tidy Room/Run Play Mode Verification",true)]
    static bool CanVerify() => !EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling;
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        if(checkRewardAndLoop||checkSettingsLinks||checkRoomSounds||checkAdCallbacks)
        {
            TidyRoomProject.OpenScene();
            var target=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
            target.useSave=true;
            target.saveSlot=checkAdCallbacks?AdSave:checkRoomSounds?SoundSave:checkSettingsLinks?SettingsSave:RuleSave;
            var save=checkAdCallbacks?ClearedRoom(9):checkRoomSounds?new RoomProgress{level=1,seconds=180}:checkSettingsLinks?new RoomProgress{level=9,atHome=true,profileTutorialShown=true}:ClearedRoom(200);
            if(checkRoomSounds)
            {
                SessionState.SetInt(SoundSave,PlayerPrefs.GetInt("TidyRoom.Sound",-1));
                PlayerPrefs.SetInt("TidyRoom.Sound",1);
            }
            PlayerPrefs.SetString(target.saveSlot,JsonUtility.ToJson(save));
            PlayerPrefs.SetInt(target.saveSlot+".PrivacyAccepted",1);
            PlayerPrefs.Save();
            SessionState.SetBool(Session,true);
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            EditorApplication.EnterPlaymode();
            return;
        }
        TidyRoomProject.Configure();
        if(Environment.GetCommandLineArgs().Contains("-checkAllRooms"))
        {
            TidyRoomProject.Audit();
            File.WriteAllText(Path.Combine(Output,"rooms-played.txt"),"");
            if(playEveryRoute)File.WriteAllText(Path.Combine(Output,"board-route-results.tsv"),"level\titems\tcollected\tresult\n");
        }
        else if(!File.Exists(Path.Combine(Output,"asset-audit.txt"))) TidyRoomProject.Audit();
        // Give the editor its normal first-use index before entering Play Mode.
        var search=Type.GetType("UnityEditor.Search.SearchDatabase, UnityEditor.QuickSearchModule");
        search?.GetMethod("GetDefaultSearchDatabase",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static)?.Invoke(null,null);
        TidyRoomProject.OpenScene();
        // Save an independently named scene copy to verify native serialization and read it back.
        const string testScene="Assets/Scenes/RoomValidationCopy.unity";
        if(File.Exists(testScene)) throw new InvalidOperationException("Existing validation scene "+testScene);
        var scene=EditorSceneManager.GetActiveScene();
        if(!EditorSceneManager.SaveScene(scene,testScene,true)) throw new IOException("Could not save test copy");
        EditorSceneManager.OpenScene(testScene);
        var local=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
        local.initialLevel=2;
        EditorUtility.SetDirty(local);EditorSceneManager.MarkSceneDirty(local.gameObject.scene);EditorSceneManager.SaveScene(local.gameObject.scene);
        EditorSceneManager.OpenScene(testScene);
        local=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
        if(local.initialLevel!=2||!local.levelView||!local.roomCamera)throw new InvalidDataException("Scene persistence");
        TidyRoomProject.OpenScene();
        AssetDatabase.DeleteAsset(testScene);
        local=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
        bool saveTest=Environment.GetCommandLineArgs().Any(arg=>arg=="-writeRoomSave"||arg=="-readRoomSave");
        local.useSave=saveTest;
        if(saveTest)local.saveSlot="TidyRoom.AcceptanceCheckpoint";
        if(Environment.GetCommandLineArgs().Contains("-writeRoomSave"))
        {
            PlayerPrefs.DeleteKey(local.saveSlot);
            PlayerPrefs.DeleteKey(local.saveSlot+".PrivacyAccepted");
        }
        SessionState.SetBool(Session,true);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Record(string value)
    {
        facts.Add(value); File.WriteAllLines(Path.Combine(Output,ReportName+".txt"),facts);
    }
    static void Require(bool condition,string message) {if(!condition)throw new InvalidOperationException(message);Record(message);}
    static void Log(string message,string trace,LogType type)
    {
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) errors.Add(message);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(checkRoomSounds && game && !sawMouthMask)
            {
                var flyer=GameObject.Find("FlyingItem");
                if(flyer && flyer.GetComponent<SpriteRenderer>().maskInteraction==SpriteMaskInteraction.VisibleOutsideMask)
                {
                    sawMouthMask=true;
                    Capture("unity-basket-entry-mask",540,960,0);
                }
            }
            if(EditorApplication.timeSinceStartup<waitUntil)return;
            if(trackingTour)
            {
                float x=game.levelView.Find("UI/Room/Content").localPosition.x;
                tourLeft=Mathf.Min(tourLeft,x);
                tourRight=Mathf.Max(tourRight,x);
            }
            if(trackingHardReward)
            {
                var activeTag=GameObject.Find("DialogMultiplierTag");
                if(activeTag)
                {
                    var tag=activeTag.transform.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
                    sawHardMultiplier|=tag.Find("Left").GetComponent<SpriteRenderer>().sprite.name=="RewardTagPurple" &&
                        tag.Find("Multiplier Reward/Text").GetComponent<WorldLabel>().caption=="3";
                    var amount=activeTag.transform.parent.Find("Reward/Coin/Root/Text").GetComponent<WorldLabel>();
                    if(sawHardMultiplier&&!capturedHardTag&&amount.caption=="20")
                    {
                        capturedHardTag=true;
                        Capture("unity-fourth-reward-multiplier",540,960,0);
                    }
                }
            }
            if(unloading!=null && !unloading.isDone)return;
            if(++frames<4)return;frames=0;
            if(!game)game=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
            if(!watching){watching=true;Application.logMessageReceived+=Log;}
            if(!game||!game.Ready)
            {
                var notice=UnityEngine.Object.FindFirstObjectByType<RoomNotice>();
                if(notice && !notice.Accepted)
                {
                    if(Environment.GetCommandLineArgs().Contains("-readRoomSave"))throw new InvalidOperationException("Accepted notice repeated on cold resume");
                    if(!sawNotice)
                    {
                        sawNotice=true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(Output,"unity-first-notice.png"));
                        waitUntil=EditorApplication.timeSinceStartup+.6;
                    }
                    else notice.AcceptNotice("");
                    return;
                }
                if(firstFrame==0)firstFrame=EditorApplication.timeSinceStartup;
                if(EditorApplication.timeSinceStartup-firstFrame>60)throw new TimeoutException("Loading first room");
                return;
            }
            if(checkAdCallbacks){CheckAdCallbacks();return;}
            if(checkRoomSounds){CheckRoomSounds();return;}
            if(checkSettingsLinks)
            {
                SetFrameSize(360,640);
                game.ApplyLayout(360,640,new Rect(0,0,360,640));
                game.Tap(new Vector2(283,26));
                Require(game.HomePage=="SettingsPage","The settings tab opens from the isolated home save.");
                var links=GameObject.Find("SettingsPage").transform.Find("Root/SupportSection/WithConsentButton");
                string Link(float x)=>RoomGame.SettingsLinkAt(links,game.roomCamera.ViewportToWorldPoint(new Vector3(x/360f,1f-388.75f/640f,0)));
                Require(Link(107)=="https://circle.gs/terms-of-use","The release Terms touch selects the terms URL.");
                Require(Link(152)=="https://circle.gs/privacy-policy","The release Privacy touch selects the privacy URL.");
                Require(Link(203)==null,"The gap beside the privacy label selects neither URL.");
                var mail=new Uri(RoomGame.SupportMailUrl("测试设备&value=1#part","86"));
                Require(mail.Scheme=="mailto" && mail.UserInfo=="support" && mail.Host=="circle.gs" &&
                    mail.Query.StartsWith("?subject=Tidy%20Room%20Support%20Request&body="),
                    "The support entry addresses the release support mailbox with its original subject.");
                Require(SupportIdentityVerification.Decode(SupportIdentityVerification.Body(mail.AbsoluteUri))==
                    "测试设备&value=1#part" && mail.Fragment=="",
                    "Support drafts preserve the original encoded identity without splitting URI query fields.");
                Require(errors.Count==0,"The settings check produced zero captured errors.");
                Finish(0);return;
            }
            if(checkRewardAndLoop){CheckRewardAndLoop();return;}
            if(!running)
            {
                running=true;
                game=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
                Record("Unity "+Application.unityVersion+" Play Mode. "+SystemInfo.graphicsDeviceName);
            }
            if(Environment.GetCommandLineArgs().Contains("-readRoomSave"))
            {
                Require(game.LevelNumber==1 && game.RemovedCount==1 && game.Progress.basketCounts[0]==1,
                    "Fresh Editor process loaded the accepted snack and 1/5 basket from PlayerPrefs.");
                File.WriteAllText(Path.Combine(Output,"cold-read.txt"),"PASS new Editor process, room 1, collected 1, basket 1/5.");
                game.useSave=false;PlayerPrefs.DeleteKey(game.saveSlot);PlayerPrefs.Save();Finish(0);return;
            }
            switch(step++)
            {
                case 0:
                    Require(sawNotice && !game.IsHome && game.Progress.coins==1000 && game.Progress.lives==5,
                        "Accepting the first-launch notice enters level one directly with 1000 coins and five lives.");
                    Require(game&&game.LevelNumber==1&&game.PieceCount==26&&game.RemovedCount==0,"Level one starts with 26 items and zero collected.");
                    Capture("unity-first-full",1440,2560,0);
                    Capture("unity-first",540,960,0);
                    originalClick=new Vector2(678f/1440*540,960-1546f/2560*960);
                    break;
                case 1:
                    Capture("unity-nineteen",540,1170,0);Capture("unity-twentyone",540,1260,0);Capture("unity-cutout",540,1260,72);
                    Capture("unity-first",540,960,0);
                    game.Tap(new Vector2(1168f/1440*540,960-172f/2560*960));
                    Require(game.Dialog=="LevelPauseDialog","Original pause-button coordinates open the pause dialog.");
                    break;
                case 2:
                    Capture("unity-pause",540,960,0);
                    Capture("unity-pause-cutout",540,1260,72);
                    Capture("unity-pause",540,960,0);
                    game.Tap(new Vector2(465f/1440*540,960-1500f/2560*960));
                    Require(game.Dialog=="","Continue returns to the room.");
                    game.Tap(originalClick);
                    Require(game.RemovedCount==1 && game.Progress.basketCounts[0]==1,"Original snack tap removes one item and changes order one to 1/5.");
                    waitUntil=EditorApplication.timeSinceStartup+.5;break;
                case 3:
                    Capture("unity-after-tap-full",1440,2560,0);
                    Capture("unity-after-tap",540,960,0);
                    if(Environment.GetCommandLineArgs().Contains("-writeRoomSave"))
                    {
                        File.WriteAllText(Path.Combine(Output,"cold-write.txt"),"PASS stored test checkpoint by normal Tap and save.");
                        Finish(0);return;
                    }
                    checkpoint=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                    game.OpenLevel(1,checkpoint);
                    Require(game.RemovedCount==1&&game.Progress.basketCounts[0]==1,"Board state round-trip preserves the basket and collected item.");
                    break;
                case 4:
                    Capture("unity-resume",540,960,0);
                    var json=File.ReadAllText(Path.Combine(Output,"first-level-route.json"));
                    var route=JsonUtility.FromJson<Route>("{\"moves\":"+json+"}").moves;
                    for(int i=1;i<route.Length;i++)
                    {
                        var m=route[i];
                        game.Tap(new Vector2(m.x*540f/1440,960-m.y*960f/2560));
                        Require(game.RemovedCount==i+1 && game.Pieces[m.index].Removed,"Original tap "+(i+1)+" collects "+game.Pieces[m.index].View.name+".");
                    }
                    Require(game.Dialog=="LevelWinDialog","All 26 original taps finish the first level.");
                    waitUntil=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 5:
                    var win=GameObject.Find("LevelWinDialog");
                    var continueButton=win?win.transform.Find("Root/DoubleReward/ContinueButton"):null;
                    if(!continueButton||!continueButton.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntil>30)throw new TimeoutException("Waiting for the win buttons");
                        step--;break;
                    }
                    Capture("unity-win",540,960,0);
                    game.Tap(new Vector2(423f/1440*540,960-1970f/2560*960));
                    Require(game.IsHome && game.LevelNumber==2 && game.Progress.coins==1020,"Continue credits 20 coins and opens the level-two home screen.");
                    break;
                case 6:
                    Capture("unity-home",540,960,0);Capture("unity-home-cutout",540,1260,72);Capture("unity-home",540,960,0);
                    game.Tap(DevicePoint(1160,2440));
                    Require(game.HomePage=="SettingsPage","Bottom right tab opens Settings.");
                    Capture("unity-settings",540,960,0);Capture("unity-settings-cutout",540,1260,72);Capture("unity-settings",540,960,0);
                    bool existingMusic=PlayerPrefs.HasKey("TidyRoom.Music");
                    int music=PlayerPrefs.GetInt("TidyRoom.Music",1);
                    try
                    {
                        game.Tap(DevicePoint(370,638));
                        Require(PlayerPrefs.HasKey("TidyRoom.Music")&&PlayerPrefs.GetInt("TidyRoom.Music")==1-music,"Settings music switch changes the saved preference at the device position.");
                        Capture("unity-settings-toggle",540,960,0);
                        game.Tap(DevicePoint(370,638));
                    }
                    finally
                    {
                        if(existingMusic)PlayerPrefs.SetInt("TidyRoom.Music",music);else PlayerPrefs.DeleteKey("TidyRoom.Music");
                        PlayerPrefs.Save();
                    }
                    game.Tap(DevicePoint(280,2440));
                    Require(game.HomePage=="ShopPage","Bottom left tab opens the six-offer shop.");
                    Capture("unity-shop",540,960,0);Capture("unity-shop-cutout",540,1260,72);Capture("unity-shop",540,960,0);
                    game.Tap(DevicePoint(700,2440));
                    int homeLives=game.Progress.lives;
                    game.Tap(new Vector2(720f/1440*540,960-1985f/2560*960));
                    Require(game.Progress.lifeReserved&&game.Progress.lives==homeLives-1&&game.Progress.lifeTick>0,
                        "Entering from home reserves one life and starts regeneration immediately.");
                    Require(!game.IsHome && game.LevelNumber==2 && game.PieceCount==RoomCatalog.Level(2).Items.Length,"Original home Play button opens level two.");
                    Capture("unity-level-two",540,960,0);Capture("unity-level-two-195",540,1170,0);Capture("unity-level-two-21",540,1260,0);Capture("unity-level-two-cutout",540,1260,72);
                    break;
                case 7:
                    Capture("unity-level-two",540,960,0);
                    game.Tap(new Vector2(1168f*540/1440,960-172f*960/2560));
                    game.Tap(new Vector2(964f*540/1440,960-1500f*960/2560));
                    Require(game.Dialog=="LevelQuitDialog","Level two pause and quit open the same confirmation as the device.");
                    Capture("unity-two-quit",540,960,0);
                    int lives=game.Progress.lives;
                    game.Tap(new Vector2(473f*540/1440,960-1616f*960/2560));
                    Require(game.Dialog==""&&game.Progress.lives==lives,"Stay dismisses the quit confirmation and preserves lives.");
                    game.Tap(new Vector2(268f*540/1440,960-170f*960/2560));
                    Require(game.Dialog=="LevelRestartDialog","Level two restart displays the confirmation.");
                    Capture("unity-two-restart",540,960,0);
                    game.Tap(new Vector2(1176f*540/1440,960-576f*960/2560));
                    Require(game.Dialog==""&&game.Progress.lives==lives,"Closing restart preserves the current room and lives.");
                    game.Tap(new Vector2(960f*540/1440,960-647f*960/2560));
                    Require(game.levelView.Find("UI/Top/RoomHud/ToastRoot").childCount>0&&game.RemovedCount==0,"Locked storage displays the unavailable ad message and preserves the board.");
                    game.Tap(DevicePoint(1070,2340));
                    Require(game.RemovedCount==1,"The recorded level two move fills a storage slot.");
                    game.Tap(DevicePoint(1168,172));game.Tap(DevicePoint(964,1500));game.Tap(DevicePoint(964,1616));
                    Require(game.Dialog=="LevelLoseDialog"&&game.Progress.lives==lives&&!game.Progress.lifeReserved,"Confirming quit consumes the reserved life exactly once.");
                    Capture("unity-two-loss",540,960,0);
                    game.Tap(DevicePoint(1232,256));
                    Require(game.IsHome&&game.LevelNumber==2&&game.Progress.lives==lives,"Closing the loss screen returns to home with the revised balance.");
                    game.OpenLevel(2);
                    Capture("unity-two-tray-start",540,960,0);
                    foreach(var move in new[]{DevicePoint(708,1749),DevicePoint(575,1650),DevicePoint(920,2318),DevicePoint(81,1132),DevicePoint(1074,2107),DevicePoint(1070,2340)})
                        game.Tap(move);
                    Require(game.Dialog=="LevelTrayFullFailDialog"&&game.Progress.tray.Count==5,"The same six device taps fill the second room tray and open the continue offer.");
                    var preview=GameObject.Find("LevelTrayFullFailDialog").transform.Find("Root/Center/Warnings/Root/EGO/TrayFullPreview");
                    var previewIcons=preview.Find("Items").GetComponentsInChildren<SpriteRenderer>();
                    Require(previewIcons.Length==5&&!preview.parent.Find("BaseText").gameObject.activeSelf&&
                        previewIcons.Select(icon=>icon.sprite).SequenceEqual(game.Progress.tray.Select(index=>game.Pieces[index].View.sprite)),
                        "The tray preview has five actual collected sprites in order and no extra sample items.");
                    Capture("unity-two-tray-full",540,960,0);
                    int balance=game.Progress.coins;
                    game.Tap(DevicePoint(1000,1980));
                    Require(game.Dialog=="LevelTrayFullFailDialog"&&game.Progress.coins==balance,"The unavailable ad leaves the full tray and balance intact.");
                    game.Tap(DevicePoint(412,1980));
                    Require(game.Dialog==""&&game.Progress.coins==balance-900&&game.Progress.tray.Count==2&&game.Progress.reserve.Count==3,"First coin continue moves the last three tray items into reserve and charges 900 once.");
                    waitUntil=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 8:
                    Capture("unity-two-continue",540,960,0);
                    CheckSecondRoomRoute();
                    waitUntil=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 9:
                    var secondWin=GameObject.Find("LevelWinDialog");
                    var secondContinue=secondWin?secondWin.transform.Find("Root/DoubleReward/ContinueButton"):null;
                    if(!secondContinue||!secondContinue.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntil>30)throw new TimeoutException("Second room win reveal");
                        step--;break;
                    }
                    Capture("unity-second-win",540,960,0);
                    game.Tap(DevicePoint(423,1970));
                    Require(game.IsHome&&game.LevelNumber==3&&GameObject.Find("Profile Tutorial"),"Finishing the second level opens the third-level profile tutorial.");
                    Require(RoomGame.DefaultAvatarKey("")=="Dino" && RoomGame.DefaultAvatarKey("86")=="Bot" &&
                        RoomGame.DefaultAvatarKey("房间")=="Banana","Avatar collection order and UTF-16 identity hashing match the release.");
                    Require(ProfileCaption().maxVisibleCharacters==0,"Profile bubble starts with its caption hidden.");
                    waitUntil=EditorApplication.timeSinceStartup+.25;
                    break;
                case 10:
                    var guideCaption=ProfileCaption();
                    if(guideCaption.maxVisibleCharacters<guideCaption.text.Length)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntil>30)throw new TimeoutException("Profile guide text animation");
                        step--;break;
                    }
                    Require(guideCaption.textInfo.characterCount==guideCaption.text.Length,"All localized profile tutorial characters are revealed.");
                    Capture("unity-profile-guide",540,960,0);
                    game.Tap(DevicePoint(270,210));
                    Require(game.Dialog=="EnterNamePopUp","The highlighted avatar opens the name entry dialog.");
                    Capture("unity-profile-name",540,960,0);
                    game.Tap(DevicePoint(1177,600));
                    Require(game.IsHome&&game.Dialog=="","Closing the name field leaves the level-three home active.");
                    game.Tap(DevicePoint(270,210));
                    Require(game.Dialog=="EnterNamePopUp","A returning unnamed player can reopen the name entry field from the avatar.");
                    game.Tap(DevicePoint(1177,600));
                    game.Tap(DevicePoint(720,1980));
                    Require(game.LevelNumber==3&&!game.IsHome,"The original home coordinates open level three after dismissing the profile prompt.");
                    Capture("unity-third-room",540,960,0);
                    game.Progress.coins=1040; // Match the separate release save used for the third-room trace.
                    PlayRouteFile("level-3-partial-route.json");
                    PlayRouteFile("level-3-continuation.json");
                    Require(game.RemovedCount==209&&game.Dialog=="LevelWinDialog"&&game.Progress.coins==140,
                        "Third-room route clears all 209 placements with one 900-coin continue.");
                    waitUntil=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 11:
                    var thirdReward=GameObject.Find("LevelWinDialog")?.transform.Find("Root/DoubleReward/ContinueButton");
                    if(!thirdReward||!thirdReward.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntil>30)throw new TimeoutException("Third-room reward");
                        step--;break;
                    }
                    Capture("unity-third-win",540,960,0);
                    game.Tap(DevicePoint(423,1970));
                    Require(game.IsHome&&game.LevelNumber==4&&game.Progress.coins==160,"Third-room reward returns the player to level four with 160 coins.");
                    var fourthButton=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/Root/PlayButtonPrefab/Button/PressDownTransform");
                    Require(fourthButton.Find("BaseTopLeft").GetComponent<SpriteRenderer>().sprite.name=="PopUpButtonPurple" &&
                        fourthButton.Find("Default/HardText/BaseText").GetComponent<WorldLabel>().caption=="第4关",
                        "The fourth-level home uses the released purple hard-level button and current level number.");
                    Capture("unity-fourth-home",540,960,0);
                    game.Tap(DevicePoint(720,1980));
                    Require(!game.IsHome&&game.LevelNumber==4&&game.PieceCount==202,"The hard-level button opens the 202-item classroom.");
                    tourLeft=tourRight=0;
                    tourStartTime=Time.time;
                    trackingTour=true;
                    break;
                case 12:
                    if(Time.time-tourStartTime<4.2f){step--;break;}
                    trackingTour=false;
                    Require(tourRight>.5f && tourLeft<-.5f && Mathf.Abs(game.levelView.Find("UI/Room/Content").localPosition.x)<.01f,
                        $"Fourth-room camera tour visits both sides and returns to center (min {tourLeft:F3}, max {tourRight:F3}).");
                    Capture("unity-fourth-room",540,960,0);
                    PlayRouteFile("level-4-route.json");
                    Require(game.RemovedCount==202&&game.Dialog=="LevelWinDialog","All 202 classroom placements reach the hard-level win.");
                    sawHardMultiplier=capturedHardTag=false;trackingHardReward=true;tourStartTime=Time.time;
                    break;
                case 13:
                    var payout=GameObject.Find("LevelWinDialog").transform.Find("Root/Reward/Coin/Root/Text").GetComponent<WorldLabel>();
                    if(payout.caption!="60"||GameObject.Find("DialogMultiplierTag"))
                    {
                        if(Time.time-tourStartTime>12)throw new TimeoutException("Hard-level multiplier animation");
                        step--;break;
                    }
                    trackingHardReward=false;
                    Require(sawHardMultiplier,"The hard reward shows the purple x3 tag and settles at 60 coins.");
                    Capture("unity-fourth-reward",540,960,0);
                    game.Tap(DevicePoint(423,1970));
                    Require(game.IsHome&&game.LevelNumber==5&&game.Progress.coins==220,"The fifth home shows 220 coins after the hard reward.");
                    Capture("unity-fifth-home",540,960,0);
                    OpenLifeRefill();
                    break;
                case 14:
                    if(EditorApplication.timeSinceStartup<lifeDisplayReady){step--;break;}
                    CheckLifeRefill();
                    game.Tap(DevicePoint(720,1980));
                    int fifthEntryLives=game.Progress.lives;
                    Require(game.Progress.lifeReserved,"The fifth room holds its entry life.");
                    PlayRouteFile("level-5-route.json");
                    Require(game.RemovedCount==201&&game.Dialog=="LevelWinDialog","All 201 fifth-room placements reach the win.");
                    Require(!game.Progress.lifeReserved&&game.Progress.lives==fifthEntryLives+1,"Winning returns the entry life before the rewards are claimed.");
                    game.OpenLevel(200);
                    Require(game.PieceCount==RoomCatalog.Level(200).Items.Length,"Last packaged level loads with all placements.");
                    Capture("unity-level-last",540,1260,0);
                    break;
                case 15:
                    if(!Environment.GetCommandLineArgs().Contains("-checkAllRooms"))break;
                    game.OpenLevel(auditLevel);
                    var data=RoomCatalog.Level(auditLevel);
                    if(data.Items.Length!=game.PieceCount || data.Orders.Sum(order=>order.Count)!=game.PieceCount ||
                        game.Pieces.Any(piece=>!piece.View.sprite || piece.Touch.Length<3 || piece.Image.Length<3))
                        throw new InvalidDataException("Invalid room "+auditLevel);
                    placed+=game.PieceCount;
                    if(playEveryRoute&&auditLevel>5)
                    {
                        string relative=Path.Combine("BoardRoutes",$"level-{auditLevel}-route.json");
                        string result="win";
                        if(!File.Exists(Path.Combine(Output,relative))) {missingRoutes++;result="route unavailable";}
                        else
                        {
                            try
                            {
                                game.Progress.coins=routeCoins;
                                PlayRouteFile(relative);
                                if(game.RemovedCount!=game.PieceCount||game.Dialog!="LevelWinDialog")
                                    throw new InvalidDataException("Route did not open the win dialog");
                                routeCoins=game.Progress.coins+20*(data.Difficulty==1?3:data.Difficulty==2?5:1);
                            }
                            catch(Exception ex)
                            {
                                failedRoutes++;
                                result=ex.Message.Replace("\r"," ").Replace("\n"," ").Replace("\t"," ");
                            }
                        }
                        File.AppendAllText(Path.Combine(Output,"board-route-results.tsv"),
                            $"{auditLevel}\t{game.PieceCount}\t{game.RemovedCount}\t{result}\n");
                    }
                    if(auditLevel%5==0)
                    {
                        File.AppendAllText(Path.Combine(Output,"rooms-played.txt"),"Through level "+auditLevel+", "+placed+" player objects loaded."+Environment.NewLine);
                        unloading=Resources.UnloadUnusedAssets();
                    }
                    if(++auditLevel<=200)step--;
                    else Require(placed==39237,"All 200 rooms loaded in Play Mode, with all 39237 configured placements and their Sprite and touch outlines.");
                    break;
                default:
                    Require(errors.Count==0,"Play Mode produced zero captured errors or exceptions.");
                    if(playEveryRoute)Require(missingRoutes==0&&failedRoutes==0,
                        $"Full Play Mode routes for rooms 6–200: {missingRoutes} missing, {failedRoutes} failed.");
                    Finish(0);break;
            }
        }
        catch(Exception ex){Record("FAILED "+ex);Finish(2);}
    }
    static Vector2 DevicePoint(float x,float y) => new Vector2(x*540/1440,960-y*960/2560);
    static TMPro.TextMeshPro ProfileCaption() => GameObject.Find("Profile Tutorial")
        .GetComponentsInChildren<TMPro.TextMeshPro>().Single(label=>label.text==RoomCatalog.Text("PROFILE_TUTORIAL_TOOLTIP","点击这里打开你的个人资料！"));
    static void CheckSecondRoomRoute()
    {
        game.OpenLevel(2);
        PlayRouteFile("level-2-route.json");
        Require(game.RemovedCount==80&&game.Dialog=="LevelWinDialog","The 80 original second-room touches, including panned views, complete level two.");
    }
    static int savedCoins,savedLives;
    static long savedTick;
    static string firstLifeSeconds;
    static double lifeDisplayReady;
    static void OpenLifeRefill()
    {
        var state=game.Progress;
        savedCoins=state.coins;savedLives=state.lives;savedTick=state.lifeTick;
        var heart=DevicePoint(530,215);
        state.lives=5;
        game.Tap(heart);
        Require(game.Dialog=="","Tapping a full heart meter stays on the home page.");
        state.lives=2;state.coins=80;state.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1810;
        game.Tap(heart);
        Require(game.Dialog=="MoreLivesDialog"&&state.lives==3,"The home heart opens the refill dialog and credits an elapsed half hour.");
        var frame=GameObject.Find("MoreLivesDialog").transform.Find("Root/LivesFrame");
        Require(frame.Find("Icon/IconText").GetComponent<WorldLabel>().caption=="3"
            &&frame.Find("TimerParent/MinuteText").GetComponent<WorldLabel>().caption=="29",
            "The refill dialog shows the current lives and regeneration timer.");
        firstLifeSeconds=frame.Find("TimerParent/SecondsText").GetComponent<WorldLabel>().caption;
        lifeDisplayReady=EditorApplication.timeSinceStartup+1.3;
    }
    static RoomProgress ClearedRoom(int number)
    {
        var data=RoomCatalog.Level(number);
        return new RoomProgress{level=number,started=true,seconds=data.TimeLimit,coins=500,
            basketOrders=new[]{-1,-1},nextOrder=data.Orders.Length,
            removed=Enumerable.Range(0,data.Items.Length).ToList()};
    }
    static void CheckRewardAndLoop()
    {
        if(firstFrame==0)firstFrame=EditorApplication.timeSinceStartup;
        if(EditorApplication.timeSinceStartup-firstFrame>90)throw new TimeoutException("Reward and loop check at step "+step);
        if(step==0)
        {
            Require(game.saveSlot==RuleSave&&game.LevelNumber==200&&game.Dialog=="LevelWinDialog",
                "An isolated completed room-200 save resumes at its reward.");
            step++;
        }
        var dialog=GameObject.Find("LevelWinDialog");
        if(!dialog)return;
        if(dialog.TryGetComponent<RoomWinPresentation>(out var winPresentation) && !winPresentation.CanContinue)return;
        var reward=dialog.transform.Find("Root/Reward/Coin/Root/Text");
        if(!reward.gameObject.activeInHierarchy)return;
        var tag=dialog.transform.Find("Root/DialogMultiplierTag");
        if(step==2 && tag && tag.gameObject.activeInHierarchy)
        {
            var label=tag.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
            sawSuperHardTag|=label.Find("Left").GetComponent<SpriteRenderer>().sprite.name=="RewardTagRed"
                &&label.Find("Multiplier Reward/Text").GetComponent<WorldLabel>().caption=="5";
        }
        if(reward.GetComponent<WorldLabel>().caption!=(step==1?"20":"100"))return;
        var button=dialog.transform.Find("Root/DoubleReward/ContinueButton");
        game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
        if(step==1)
        {
            Require(game.IsHome&&game.LevelNumber==201&&game.Progress.coins==520,"Claiming the final packaged reward advances the save to room 201.");
            var play=GameObject.Find("HomeScenePrefab(Clone)/UI/Pages/Root/HomePage/Root/PlayButtonPrefab");
            game.Tap(game.roomCamera.WorldToScreenPoint(play.transform.position));
            Require(!game.IsHome&&game.LevelNumber==201&&game.PieceCount==RoomCatalog.Level(10).Items.Length
                &&game.levelView.Find("UI/Room/Content/Background").GetComponent<SpriteRenderer>().sprite.name==RoomCatalog.Level(10).Background
                &&Mathf.Approximately(game.Progress.seconds,310),"Room 201 opens the bakery layout with the first-cycle time of 310 seconds.");
            Require(RoomCatalog.SourceLevelNumber(391)==200&&RoomCatalog.SourceLevelNumber(392)==10&&RoomCatalog.Level(392).TimeLimit==290,
                "The next cycle wraps from room 200 to room 10 with its 15 percent reduction.");
            game.OpenLevel(9,ClearedRoom(9));step++;
        }
        else
        {
            Require(sawSuperHardTag&&game.IsHome&&game.LevelNumber==10&&game.Progress.coins==600,
                "The super-hard reward shows a red x5 label, settles at 100 and credits 100 coins.");
            Require(errors.Count==0,"The targeted Play Mode checks produced zero captured errors.");
            Finish(0);
        }
    }
    static void CheckLifeRefill()
    {
        var state=game.Progress;
        void TapControl(string path)
        {
            var target=GameObject.Find(game.Dialog).transform.Find("Root/"+path);
            game.Tap(game.roomCamera.WorldToScreenPoint(target.position));
        }
        try
        {
            var frame=GameObject.Find("MoreLivesDialog").transform.Find("Root/LivesFrame");
            Require(frame.Find("TimerParent/SecondsText").GetComponent<WorldLabel>().caption!=firstLifeSeconds,
                "The open refill dialog counts down in real time.");
            Capture("unity-more-lives",540,960,0);
            TapControl("RefillButton");
            Require(game.Dialog=="ShopDialog"&&state.coins==80&&state.lives==3,"A low balance opens the shop and preserves lives and coins.");
            var shop=GameObject.Find("ShopDialog").transform.Find("Root");
            Require(shop.Find("Header/CoinsButton/Button/PressDownTransform/Text").GetComponent<WorldLabel>().caption=="80"
                && !shop.Find("ScrollArea/Scroll/Root/NoAds").gameObject.activeSelf,"The refill shop displays the current balance and the coin offers.");
            var firstOffer=shop.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton/Button/PressDownTransform/Text");
            Require(firstOffer.GetComponent<WorldLabel>().caption=="$1.99","The modal shop uses the observed dollar price label.");
            Capture("unity-refill-shop",540,960,0);
            foreach(var size in new[]{(height:1170,inset:0),(height:1260,inset:0),(height:1260,inset:72)})
            {
                Capture("unity-refill-shop-"+size.height+"-"+size.inset,540,size.height,size.inset);
                var band=shop.Find("Header/Backround").GetComponent<SpriteRenderer>().bounds;
                float left=game.roomCamera.WorldToViewportPoint(band.min).x;
                float right=game.roomCamera.WorldToViewportPoint(band.max).x;
                Require(left<=.001f&&right>=.999f,"The shop header covers the full viewport at "+size.height+" with top inset "+size.inset+".");
            }
            SetFrameSize(540,960);
            game.ApplyLayout(540,960,new Rect(0,0,540,960));
            TapControl("Header/CloseButton");
            Require(game.Dialog=="MoreLivesDialog","Closing the coin shop returns to the refill dialog.");
            state.coins=1020;
            TapControl("RefillButton");
            Require(game.Dialog==""&&state.lives==5&&state.lifeTick==0&&state.coins==120,"Refill charges 900 game coins once and restores five lives.");
        }
        finally
        {
            state.coins=savedCoins;state.lives=savedLives;state.lifeTick=savedTick;
        }
    }
    static void PlayRouteFile(string name)
    {
        var json=File.ReadAllText(Path.Combine(Output,name));
        var route=JsonUtility.FromJson<Route>("{\"moves\":"+json+"}").moves;
        SetFrameSize(540,960);
        game.ApplyLayout(540,960,new Rect(0,0,540,960));
        var content=game.levelView.Find("UI/Room/Content");
        foreach(var move in route)
        {
            if(!string.IsNullOrEmpty(move.swipe))continue;
            if(move.coin_continue!=0)
            {
                Require(move.coin_continue==900&&game.Dialog=="LevelTrayFullFailDialog","The third-room tray is full before continuing.");
                game.Tap(DevicePoint(420,1970));
                Require(game.Dialog==""&&game.Progress.reserve.Count==3,"Three pieces go into reserve after the third-room continue.");
                continue;
            }
            content.localPosition=Vector3.right*((move.x-move.centered_x)/2560f*game.roomCamera.orthographicSize*2);
            var screen=DevicePoint(move.x,move.y);
            game.Tap(screen);
            if(game.Pieces[move.index].Removed)continue;
            var world=game.roomCamera.ScreenToWorldPoint(screen);
            var local=(Vector2)content.InverseTransformPoint(world)*RoomCatalog.PixelsPerUnit;
            var hit=game.Pieces.Reverse().FirstOrDefault(piece=>!piece.Removed&&BoardPiece.Inside(local,piece.Touch));
            var coveringHud=game.levelView.Find("UI/Top/RoomHud").GetComponentsInChildren<SpriteRenderer>()
                .Where(r=>r.enabled&&r.sprite&&r.bounds.Contains(new Vector3(world.x,world.y,r.bounds.center.z))).Select(r=>r.name);
            throw new InvalidOperationException($"Level {game.LevelNumber} piece {move.index}, count {game.RemovedCount}, hit {hit?.Index}, covered {game.IsCovered(game.Pieces[move.index])}, HUD {string.Join(",",coveringHud)}, dialog {game.Dialog}");
        }
    }
    static void SetFrameSize(int width,int height)
    {
        var cam=game.roomCamera;
        if(frame && (frame.width!=width||frame.height!=height))
        {cam.targetTexture=null;frame.Release();UnityEngine.Object.DestroyImmediate(frame);frame=null;}
        if(!frame){frame=new RenderTexture(width,height,24);frame.Create();}
        cam.targetTexture=frame;cam.aspect=(float)width/height;
    }
    static void Capture(string name,int width,int height,int topInset)
    {
        SetFrameSize(width,height);
        var cam=game.roomCamera;
        var safe=new Rect(0,topInset==0?0:24,width,height-topInset-(topInset==0?0:24));
        game.ApplyLayout(width,height,safe);
        var controls = new List<Transform>();
        if(game.IsHome)
        {
            var pages=GameObject.Find("HomeScenePrefab(Clone)/UI/Pages/Root").transform;
            foreach(Transform page in pages)
            {
                if(!page.gameObject.activeInHierarchy)continue;
                if(page.name=="HomePage")
                    foreach(var path in new[]{"Root/PlayButtonPrefab","TopUI/ProfileAvatarButton","TopUI/CoinsButton","TopUI/LivesButton"})
                        controls.Add(page.Find(path));
                if(page.name=="SettingsPage")
                    foreach(Transform button in page.Find("Root/Preferences/Buttons"))controls.Add(button);
                if(page.name=="ShopPage")
                    foreach(Transform offer in page.Find("ScrollArea/Scroll/Root/Offers/Root"))controls.Add(offer.Find("Root/BuyButton"));
            }
        }
        else
        {
            var hud=game.levelView.Find("UI/Top/RoomHud");
            foreach(var path in new[]{"Baskets/Basket0","Baskets/Basket1","Baskets/Basket2","Tray/Slot0","Tray/Slot6"})
                controls.Add(hud.Find(path));
        }
        if(!string.IsNullOrEmpty(game.Dialog))
            controls.AddRange(GameObject.Find(game.Dialog).transform.GetComponentsInChildren<Transform>().Where(t=>t.name=="ContinueButton"||t.name=="CloseButton"||t.name=="QuitButton"||t.name=="DoubleRewardButton"));
        foreach(var control in controls)
        {
            if(!control)throw new InvalidOperationException(name+" missing control");
            var point=cam.WorldToScreenPoint(control.position);
            if(!safe.Contains(new Vector2(point.x,point.y)))throw new InvalidOperationException(name+" obscures "+control.name+" at "+point);
        }
        foreach(string nameOfButton in new[]{"PauseButton","RestartButton"})
        {
            var rt=game.levelView.Find("UI/Top/"+nameOfButton);
            foreach(var sprite in rt.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!sprite.sprite||!sprite.enabled)continue;
                var a=cam.WorldToScreenPoint(sprite.bounds.min);var b=cam.WorldToScreenPoint(sprite.bounds.max);
                if(a.y<safe.yMin-.1f||b.y>safe.yMax+.1f||a.x<safe.xMin-.1f||b.x>safe.xMax+.1f) throw new InvalidOperationException(name+" obscures "+nameOfButton);
            }
        }
        UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        cam.Render();
        var old=RenderTexture.active; RenderTexture.active=frame;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=old;
        Record(name+" "+width+"x"+height+" safe "+safe);
    }
    static void TapControl(string name)
    {
        var control=GameObject.Find(game.Dialog).GetComponentsInChildren<Transform>().First(t=>t.name==name);
        game.Tap(game.roomCamera.WorldToScreenPoint(control.position));
    }
    static void CheckAdCallbacks()
    {
        switch(step++)
        {
            case 0:
                var win=GameObject.Find("LevelWinDialog");
                var rewardButton=win.transform.Find("Root/DoubleReward/DoubleRewardButton");
                if(!rewardButton.gameObject.activeInHierarchy){step--;return;}
                testAds=new ManualAds();game.AdProvider=testAds;
                TapControl("DoubleRewardButton");
                Require(game.IsAdPending && testAds.request.Placement==AdPlacement.DoubleCoinRewardedAd,
                    "The real double-reward button submits the original placement and waits for completion.");
                oldAdCallback=testAds.complete;
                testAds.complete(AdOutcome.Unavailable);
                break;
            case 1:
                Require(!game.IsAdPending && game.Dialog=="LevelWinDialog" && game.Progress.coins==500,
                    "Unavailable ads preserve the reward screen and balance.");
                TapControl("DoubleRewardButton");
                oldAdCallback(AdOutcome.Rewarded);
                testAds.complete(AdOutcome.Rewarded);
                testAds.complete(AdOutcome.Rewarded);
                break;
            case 2:
                Require(game.IsHome && game.LevelNumber==10 && game.Progress.coins==700,
                    "A rewarded callback pays the super-hard double reward once despite duplicates and a stale callback.");
                game.Progress.lives=3;game.Progress.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var heart=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/LivesButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(heart.position));
                TapControl("WatchAdButton");
                Require(testAds.request.Placement==AdPlacement.LivesRewardedAd,"The life dialog submits its own placement.");
                testAds.complete(AdOutcome.Closed);
                break;
            case 3:
                Require(game.Progress.lives==3 && game.Dialog=="MoreLivesDialog","Closing an unrewarded ad grants no life.");
                TapControl("WatchAdButton");
                testAds.complete(AdOutcome.Rewarded);testAds.complete(AdOutcome.Rewarded);
                break;
            case 4:
                Require(game.Progress.lives==4,"The life-ad reward adds one life exactly once.");
                TapControl("WatchAdButton");oldAdCallback=testAds.complete;
                TapControl("CloseButton");oldAdCallback(AdOutcome.Rewarded);
                break;
            case 5:
                Require(game.Progress.lives==4 && !game.IsAdPending && game.Dialog=="",
                    "A late reward after dismissing its dialog cannot mutate the home save.");
                testStore=new ManualStore();game.PurchaseProvider=testStore;game.PurchaseVerifier=testStore;
                SetFrameSize(540,960);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(new Vector2(50,25));
                var buy=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(buy.position));
                Require(testStore.request.ProductId=="tidyroom.coinoffer1","The first shop offer submits its original store product ID.");
                testStore.complete(TestPurchase());testStore.complete(TestPurchase());
                break;
            case 6:
                Require(game.Progress.coins==700 && testStore.confirmations==0,
                    "A pending receipt verification grants no coins and confirms no store order.");
                testStore.verified(true);testStore.verified(true);
                break;
            case 7:
                Require(game.Progress.coins==1700 && testStore.confirmations==1 &&
                    game.Progress.purchaseTransactions.Count==1,"Verified purchase callbacks credit 1000 coins and acknowledge the order once.");
                var balance=GameObject.Find("ShopPage").transform.Find("Background/CoinsButton/Button/PressDownTransform/Text").GetComponent<WorldLabel>();
                Require(balance.caption=="1700","The visible shop balance refreshes when purchased currency is committed.");
                var stored=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(AdSave));
                Require(stored.coins==1700 && stored.purchaseTransactions.Contains("test-coin-order"),
                    "The balance and transaction are saved together.");
                game.OpenLevel(10,stored);
                testStore.complete(TestPurchase());
                break;
            case 8:
                Require(game.Progress.coins==1700 && testStore.confirmations==2,
                    "Redelivering a saved transaction acknowledges it without granting duplicate coins.");
                TapLevelControl("UI/Top/RoomHud/Tray/Slot5/Locked");
                Require(testAds.request.Placement==AdPlacement.SlotAddRewardedAd,"The locked tray submits the slot-unlock placement.");
                testAds.complete(AdOutcome.Rewarded);testAds.complete(AdOutcome.Rewarded);
                break;
            case 9:
                Require(game.Progress.trayCapacity==6,"One slot reward opens exactly one extra slot.");
                TapLevelControl("UI/Top/RoomHud/Tray/Slot6/Locked");
                testAds.complete(AdOutcome.Rewarded);
                break;
            case 10:
                Require(game.Progress.trayCapacity==7,"The second slot reward reaches the packaged tray capacity.");
                TapLevelControl("UI/Top/RoomHud/Baskets/Basket2/Locked");
                Require(testAds.request.Placement==AdPlacement.ObjectiveAddRewardedAd,"The locked basket submits the objective-unlock placement.");
                testAds.complete(AdOutcome.Rewarded);testAds.complete(AdOutcome.Rewarded);
                break;
            case 11:
                Require(game.Progress.basketOrders.Length==3 && game.Progress.nextOrder==3,
                    "A basket reward allocates exactly one extra order.");
                filledOrder=game.Progress.basketOrders[1];
                fillCount=RoomCatalog.Level(game.LevelNumber).Orders[filledOrder].Count-game.Progress.basketCounts[1];
                removedBeforeFill=game.RemovedCount;
                TapLevelControl("UI/Top/RoomHud/Baskets/Basket1/Root/Info/FillButton");
                Require(testAds.request.Placement==AdPlacement.ObjectiveFillRewardedAd,"The fill control submits its original placement.");
                testAds.complete(AdOutcome.Rewarded);testAds.complete(AdOutcome.Rewarded);
                break;
            case 12:
                Require(game.Progress.basketOrders[1]!=filledOrder && game.RemovedCount==removedBeforeFill+fillCount,
                    "An objective-fill reward removes the required pieces and completes the selected basket once.");
                var expanded=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(AdSave));
                game.OpenLevel(game.LevelNumber,expanded);
                Require(game.Progress.trayCapacity==7 && game.Progress.basketOrders.Length==3,
                    "Extra slots and the extra basket survive the saved-state round trip.");
                game.SendMessage("ShowHome");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(new Vector2(490,25));
                var restore=GameObject.Find("SettingsPage").transform.Find("Root/SupportSection/RestorePurchaseButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(restore.position));
                break;
            case 13:
                Require(game.Dialog=="PurchaseRestoredPopUp" && game.Progress.coins==1700 && testStore.confirmations==3,
                    "The restore-purchases button acknowledges the saved order without issuing its coins again.");
                Require(GameObject.Find("PurchaseRestoredPopUp").GetComponentsInChildren<WorldLabel>().Any(label=>label.caption=="购买已\n成功恢复！"),
                    "The restore result displays a real line break without escaped quotes.");
                Capture("unity-purchases-restored",540,960,0);
                TapControl("PopUpButtonBig");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(new Vector2(50,25));
                var offer=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(offer.position));
                testStore.complete(new PurchaseResult{Outcome=PurchaseOutcome.Cancelled});
                break;
            case 14:
                Require(game.Dialog=="PurchaseCanceledPopUp" && game.Progress.coins==1700,
                    "Cancelling a store purchase closes the purchase attempt without granting currency.");
                TapControl("CloseButton");
                var retry=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(retry.position));
                testStore.complete(new PurchaseResult{Outcome=PurchaseOutcome.Failed});
                break;
            case 15:
                Require(game.Dialog=="NoNetworkDialog" && game.Progress.coins==1700,
                    "A failed store request reports failure and preserves currency.");
                TapControl("CloseButton");
                profileTransport=new ProfileTransport();
                game.Backend=new TidyRoom.ServerProtocol.ServerClient(profileTransport);
                game.SendMessage("ShowDialog","EnterNamePopUp");
                typeof(RoomGame).GetField("typedName",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(game,"测试昵称");
                var submit=GameObject.Find("EnterNamePopUp").transform.Find("Root/NameInput/EnterButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(submit.position));
                waitUntil=EditorApplication.timeSinceStartup+.4;
                break;
            case 16:
                Require(profileTransport.Submitted.Username=="测试昵称" && game.Progress.username=="测试昵称" &&
                    game.Progress.nameChangeCount==1 && game.Dialog=="",
                    "The actual name submit control sends the original username protocol and commits the successful reply.");
                game.OpenLevel(10);
                Require(game.Progress.username=="测试昵称" && game.Progress.purchaseTransactions.Contains("test-coin-order"),
                    "Name state and committed transactions survive entering the next room.");
                game.Backend.Dispose();game.Backend=null;
                priorAdDate=PlayerPrefs.GetString("TidyRoom.LastAdShown","");
                PlayerPrefs.DeleteKey("TidyRoom.LastAdShown");
                testInterstitial=new ManualInterstitial();game.InterstitialProvider=testInterstitial;
                game.OpenLevel(27,ClearedRoom(27));
                break;
            case 17:
                var end=GameObject.Find("LevelWinDialog");
                if(!end.transform.Find("Root/DoubleReward/ContinueButton").gameObject.activeInHierarchy){step--;return;}
                TapControl("ContinueButton");
                Require(testInterstitial.request.Placement==AdPlacement.LevelEndInterstitialAd && game.Dialog=="LevelWinDialog",
                    "Closing an eligible win dialog submits the original interstitial placement before leaving the reward.");
                testInterstitial.complete(AdOutcome.Closed);testInterstitial.complete(AdOutcome.Closed);
                break;
            case 18:
                Require(game.IsHome && game.LevelNumber==28,"Duplicate interstitial close callbacks advance the room only once.");
                if(priorAdDate.Length==0)PlayerPrefs.DeleteKey("TidyRoom.LastAdShown");
                else PlayerPrefs.SetString("TidyRoom.LastAdShown",priorAdDate);
                PlayerPrefs.Save();
                game.InterstitialProvider=null;
                game.OpenLevel(2);
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                foreach(var point in new[]{DevicePoint(708,1749),DevicePoint(575,1650),DevicePoint(920,2318),
                    DevicePoint(81,1132),DevicePoint(1074,2107),DevicePoint(1070,2340)})game.Tap(point);
                Require(game.Dialog=="LevelTrayFullFailDialog","The modal-shop scenario starts from a representative full tray.");
                TapControl("CoinsButton");
                var modalBuy=GameObject.Find("ShopDialog").transform.Find("Root/ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                currencyBeforeModalPurchase=game.Progress.coins;
                game.Tap(game.roomCamera.WorldToScreenPoint(modalBuy.position));
                var modalPurchase=TestPurchase();modalPurchase.TransactionId="test-modal-order";
                testStore.complete(modalPurchase);
                break;
            case 19:
                Require(game.Progress.coins==currencyBeforeModalPurchase,"The failure-shop purchase also waits for receipt validation.");
                testStore.verified(true);
                break;
            case 20:
                Require(game.Dialog=="PurchaseSuccessPopUp" && game.Progress.coins==currencyBeforeModalPurchase+1000,
                    "A verified modal-shop purchase commits its coins.");
                TapControl("PopUpButtonBig");
                Require(game.Dialog=="ShopDialog","Closing the purchase result restores the modal shop.");
                TapControl("CloseButton");
                Require(game.Dialog=="LevelTrayFullFailDialog" && game.Progress.tray.Count==5,
                    "Closing the modal shop returns to the same unfinished room and failure state.");
                testAds.ready=false;
                TapControl("AdPlayOnButton");
                Require(game.IsAdPending && testAds.loaded!=null,"An unready rewarded placement starts loading before playback.");
                testAds.ready=true;testAds.loaded(true);testAds.loaded(true);
                break;
            case 21:
                Require(testAds.request.Placement==AdPlacement.EgoRewardedAd,"Loaded continuation ads dispatch the requested placement.");
                testAds.complete(AdOutcome.Rewarded);testAds.complete(AdOutcome.Rewarded);
                break;
            case 22:
                Require(game.Dialog=="" && game.Progress.tray.Count==4 && game.Progress.reserve.Count==1 &&
                    game.Progress.coins==currencyBeforeModalPurchase+1000 &&
                    game.Progress.continuesUsed==0 && game.Progress.adContinuesUsed==1,
                    "The release's one-slot ad continuation moves one item without spending coins or increasing the paid-continuation price.");
                currencyBeforeBundle=game.Progress.coins;
                game.Progress.lives=0;game.Progress.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                game.PurchaseProduct("tidyroom.shopbundle0","ControlledBundle");
                var bundle=TestPurchase();bundle.ProductId="tidyroom.shopbundle0";bundle.TransactionId="test-bundle-order";
                testStore.complete(bundle);
                break;
            case 23:
                Require(!game.Progress.noAds && !game.HasInfiniteLives,"Bundle entitlements wait for receipt acceptance.");
                testStore.verified(true);
                break;
            case 24:
                var bonuses=game.Progress.bonuses;
                Require(game.Progress.coins==currencyBeforeBundle+2000 && game.Progress.noAds && game.HasInfiniteLives &&
                    bonuses.freezer==1 && bonuses.hammer==1 && bonuses.wand==1 && bonuses.brush==1 &&
                    bonuses.infiniteLivesEndUtc>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+880,
                    "The original first bundle grants 2000 coins, four single boosters, fifteen infinite-life minutes and no ads.");
                bundleEndTime=bonuses.infiniteLivesEndUtc;
                TapControl("PopUpButtonBig");
                game.SendMessage("ShowHome");
                Capture("unity-bundle-infinite-life",540,960,0);
                var play=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/Root/PlayButtonPrefab");
                game.Tap(game.roomCamera.WorldToScreenPoint(play.position));
                Require(!game.IsHome && game.Progress.lives==0 && game.Progress.lifeWasFree && !game.Progress.lifeReserved,
                    "Infinite lives permit entry from zero ordinary lives without reserving a life.");
                var delivered=TestPurchase();delivered.ProductId="tidyroom.shopbundle0";delivered.TransactionId="test-bundle-order";
                testStore.complete(delivered);
                break;
            case 25:
                Require(game.Progress.bonuses.infiniteLivesEndUtc==bundleEndTime && game.Progress.bonuses.freezer==1 &&
                    game.Progress.coins==currencyBeforeBundle+2000 && game.Progress.noAds,
                    "Replayed bundle transactions do not repeat currency, boosters or infinite-life duration after changing rooms.");
                Require(errors.Count==0,"The advertising and purchase interface checks captured zero errors.");
                Finish(0);break;
        }
    }
    static bool Heard(string clip,float volume,float minPitch,float maxPitch)
    {
        return game.GetComponents<AudioSource>().Any(source=>source.clip && source.clip.name==clip &&
            Mathf.Abs(source.volume-volume)<.002f && source.pitch>=minPitch-.002f && source.pitch<=maxPitch+.002f);
    }
    static void CheckRoomSounds()
    {
        switch(step++)
        {
            case 0:
                SetFrameSize(540,960);
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(DevicePoint(678,1546));
                Require(game.Progress.basketCounts[0]==1 && Heard("ShooterClickSFX",1f,1.06f,1.16f),
                    "A basket pickup selects the release clip, gain and pitch range.");
                Require(GameObject.Find("FlyingItem") && !game.Pieces[25].View.enabled,
                    "A separate flyer replaces the collected board sprite during its flight.");
                waitUntil=EditorApplication.timeSinceStartup+1.05;
                break;
            case 1:
                Require(Heard("PixelHitSFX",1f,.96f,1.04f),"The basket landing plays its own release sound.");
                var mask=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0/Root/Mouth/MouthMask").GetComponent<SpriteMask>();
                Require(sawMouthMask && mask.sprite && mask.frontSortingOrder==200,
                    "Basket entry uses the original mouth mask and its UI sorting range.");
                Require(!GameObject.Find("FlyingItem"),"The basket flyer is removed after entering the mouth.");
                game.OpenLevel(2);
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                foreach(var point in new[]{DevicePoint(708,1749),DevicePoint(575,1650),DevicePoint(920,2318),
                    DevicePoint(81,1132),DevicePoint(1074,2107),DevicePoint(1070,2340)})
                {
                    game.Tap(point);
                    if(game.Progress.tray.Count==4)break;
                }
                Require(Heard("ShooterClickSFX",.86f,.94f,1.04f),"A tray pickup uses its quieter release mix.");
                Require(game.Progress.tray.Count==4 && GameObject.Find("OneSlotLeftToast(Clone)") &&
                    Heard("ShooterMisclickSFX",.97f,.7f,.75f),"Four occupied slots show the release warning and play its low-pitched cue.");
                Require(GameObject.Find("FlyingItem"),"Tray pickups keep their visual flight active before landing.");
                waitUntil=EditorApplication.timeSinceStartup+1.05;
                break;
            case 2:
                Require(Heard("PixelHitSFX",.72f,.75f,.81f),"The tray landing plays the lower-pitched impact.");
                Require(!GameObject.Find("FlyingItem"),"The tray flyer is removed after landing.");
                game.OpenLevel(1);
                game.Tap(DevicePoint(678,1546));
                Require(GameObject.Find("FlyingItem"),"A new room can start another pickup flight.");
                game.OpenLevel(2);
                waitUntil=EditorApplication.timeSinceStartup+1.05;
                break;
            case 3:
                Require(!GameObject.Find("FlyingItem") && game.LevelNumber==2 && game.RemovedCount==0,
                    "Changing rooms cancels old flights and preserves the new board.");
                game.OpenLevel(1);
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                var moves=JsonUtility.FromJson<Route>("{\"moves\":"+File.ReadAllText(Path.Combine(Output,"first-level-route.json"))+"}").moves;
                foreach(var move in moves)
                {
                    if(game.Progress.halfwayShown)break;
                    game.Tap(DevicePoint(move.x,move.y));
                }
                Require(game.Progress.halfwayShown && GameObject.Find("HalfwayToast(Clone)") && game.RemovedCount<game.PieceCount,
                    "Completing half the orders shows the release halfway message before the room ends.");
                var resumed=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                game.OpenLevel(1,resumed);
                waitUntil=EditorApplication.timeSinceStartup+.2;
                break;
            case 4:
                Require(game.Progress.halfwayShown && !GameObject.Find("HalfwayToast(Clone)"),
                    "The halfway reminder persists through a save round trip.");
                Require(errors.Count==0,"The targeted sound and tray checks recorded zero errors.");
                Finish(0);break;
        }
    }
    static void Finish(int code)
    {
        Application.logMessageReceived-=Log;EditorApplication.update-=Tick;SessionState.SetBool(Session,false);
        if(game && game.roomCamera)game.roomCamera.targetTexture=null;
        if(frame)frame.Release();
        foreach(var error in errors)Record("ERROR "+error);
        if(checkRoomSounds)
        {
            int previous=SessionState.GetInt(SoundSave,-1);
            if(previous==-1)PlayerPrefs.DeleteKey("TidyRoom.Sound");else PlayerPrefs.SetInt("TidyRoom.Sound",previous);
            SessionState.EraseInt(SoundSave);
        }
        if(game && (game.saveSlot==RuleSave||game.saveSlot==SettingsSave||game.saveSlot==SoundSave||game.saveSlot==AdSave))
        {
            game.useSave=false;PlayerPrefs.DeleteKey(game.saveSlot);PlayerPrefs.DeleteKey(game.saveSlot+".PrivacyAccepted");PlayerPrefs.Save();
        }
        File.WriteAllText(Path.Combine(Output,ReportName+"-exit.txt"),code.ToString());
        if(!Application.isBatchMode||Environment.GetCommandLineArgs().Contains("-keepRoomEditor"))
        {
            SessionState.SetBool("TidyRoom.OpenPreview",true);
            EditorApplication.ExitPlaymode();
        }
        else EditorApplication.Exit(code);
    }
}
