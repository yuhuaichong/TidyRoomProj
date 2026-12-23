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
using LxHdCode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LxHdCode.EditorTools
{
[InitializeOnLoad]
public static class ChamberAssurance
{
    const string Connection="TidyRoom.Acceptance";
    static readonly string Exit=Path.GetFullPath("../Analysis/Validation");
    static int phaseEntryEntry,cycles;
    static double waitUntilEntry;
    static bool observing, sawAnnouncement;
    static bool executingEntryEntry;
    static double earliestCycle;
    static ChamberSession sessionEntry;
    static RenderTexture cycleEntryEntry;
    static Vector2 initialTap;
    [Serializable] class RouteEntry { public MoveEntry[] moves; }
    [Serializable] class MoveEntry { public int x,y,index,centered_x,coin_continue; public string swipe; }
    static int inspectionStage=1,placedEntry;
    static int missingRoutesEntry,rejectedRoutes;
    static int routeTokens=240; // Five release wins and the verified third-room 900-coin continue.
    static readonly bool runEveryRoute=Environment.GetCommandLineArgs().Contains("-playAllRoomRoutes");
    static readonly bool inspectPrizeAndCycle=Environment.GetCommandLineArgs().Contains("-checkRewardAndLoop");
    static readonly bool inspectPreferencesLinks=Environment.GetCommandLineArgs().Contains("-checkSettingsLinks");
    static readonly bool inspectChamberSounds=Environment.GetCommandLineArgs().Contains("-checkRoomSounds");
    static readonly bool inspectAdvertCallbacks=Environment.GetCommandLineArgs().Contains("-checkAdCallbacks");
    static string SummaryTitle => inspectAdvertCallbacks?"ad-callbacks":inspectChamberSounds?"room-sounds":inspectPreferencesLinks?"settings-links":inspectPrizeAndCycle?"reward-and-loop":"playmode";
    const string CriterionPersist="TidyRoom.Acceptance.RewardAndLoop";
    const string PreferencesPersist="TidyRoom.Acceptance.Settings";
    const string AudioPersist="TidyRoom.Acceptance.Sounds";
    const string AdvertPersist="TidyRoom.Acceptance.Ads";
    sealed class ControlledAdverts : IIncentivizedAdvertSupplier
    {
        public bool ready=true;
        public Action<bool> loaded;
        public bool CheckPrepared(AdvertSlot slotEntry)=>ready;
        public void Fetch(AdvertSlot slotEntry,Action<bool> doneEntry){loaded=doneEntry;}
        public AdvertQuery request;
        public Action<AdvertResolution> complete;
        public void PresentEntryEntryEntry(AdvertQuery entryEntryEntry,Action<AdvertResolution> handlerEntry){request=entryEntryEntry;complete=handlerEntry;}
    }
    static ControlledAdverts trialAdverts;
    static Action<AdvertResolution> oldAdvertHandler;
    sealed class ControlledRepository : IPaymentSupplier,IPaymentValidator
    {
        public PaymentQuery request;
        public Action<PaymentOutcome> complete;
        public Action<bool> verified;
        public int confirmations;
        public void Payment(PaymentQuery entryEntryEntry,Action<PaymentOutcome> handlerEntry){request=entryEntryEntry;complete=handlerEntry;}
        public void RestoreEntry(Action<PaymentOutcome> payment,Action<bool> doneEntry){payment(TrialPayment());doneEntry(true);}
        public void Approve(PaymentOutcome payment){confirmations++;}
        public void VerifyEntry(PaymentOutcome payment,Action<bool> handlerEntry){verified=handlerEntry;}
    }
    static ControlledRepository trialRepository;
    sealed class IdentityCarrier : HttpMessageHandler
    {
        public LxHdCode.ServerProtocol.RefreshDisplayNameQuery Submitted;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage query,CancellationToken abortion)
        {
            var packet=LxHdCode.ServerProtocol.Query.Reader.ParseFrom(await query.Content.ReadAsByteArrayAsync());
            Submitted=packet.Contents.Unpack<LxHdCode.ServerProtocol.RefreshDisplayNameQuery>();
            var reply=new LxHdCode.ServerProtocol.ReplyEntryEntry{
                OutcomeEntry=LxHdCode.ServerProtocol.ReplyOutcome.AcceptedEntry,
                Contents=Any.Pack(new LxHdCode.ServerProtocol.RefreshDisplayNameReply{TitleChangeTotal=1})
            };
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(reply.ToByteArray())};
        }
    }
    static IdentityCarrier identityCarrier;
    sealed class ControlledInterstitial : IInterstitialAdvertSupplier
    {
        public bool CheckPrepared => true;
        public AdvertQuery request;
        public Action<AdvertResolution> complete;
        public void PresentEntryEntryEntry(AdvertQuery entryEntryEntry,Action<AdvertResolution> handlerEntry){request=entryEntryEntry;complete=handlerEntry;}
    }
    static ControlledInterstitial trialInterstitial;
    static string priorAdvertDate;
    static int currencyEarlierPopupPayment;
    static int currencyEarlierBundle;
    static long bundleEndMoment;
    static int filledDemand,fillTotal,discardedEarlierFill;
    static void TapStageControl(string routeEntry)
    {
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(sessionEntry.levelView.Find(routeEntry).position));
    }
    static PaymentOutcome TrialPayment()=>new PaymentOutcome{Outcome=PaymentResolution.PurchasedEntry,
        ProductId="tidyroom.coinoffer1",TransactionId="test-coin-order",Receipt="controlled-receipt"};
    static bool sawSuperHardTagEntry;
    static bool sawMouthMaskEntry;
    static AsyncOperation unloadingEntry;
    static ChamberAdvance checkpointEntry;
    static bool trackingTourEntry;
    static float tourBeginMoment,tourWest,tourEast;
    static bool trackingHardPrize,sawHardFactor,capturedHardTagEntry;
    static readonly List<string> evidence=new List<string>(), issuesEntry=new List<string>();
    static ChamberAssurance()
    {
        if(SessionState.GetBool(Connection,false)) EditorApplication.update+=Pulse;
        if(SessionState.GetBool("TidyRoom.OpenPreview",false))
            EditorApplication.delayCall+=EnterDisplayLaterTrial;
    }
    static void EnterDisplayLaterTrial()
    {
        if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=EnterDisplayLaterTrial;return;}
        SessionState.EraseBool("TidyRoom.OpenPreview");
        ChamberDisplay.Long();
    }
    [MenuItem("Tidy Room/Run Play Mode Verification")]
    static void RunUsingMenu()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        RunEntryEntry();
    }
    [MenuItem("Tidy Room/Run Play Mode Verification",true)]
    static bool AllowVerify() => !EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling;
    public static void RunEntryEntry()
    {
        Directory.CreateDirectory(Exit);
        if(inspectPrizeAndCycle||inspectPreferencesLinks||inspectChamberSounds||inspectAdvertCallbacks)
        {
            OrderlyChamberWorkspace.EnterScene();
            var destinationEntryEntry=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
            destinationEntryEntry.useSave=true;
            destinationEntryEntry.saveSlot=inspectAdvertCallbacks?AdvertPersist:inspectChamberSounds?AudioPersist:inspectPreferencesLinks?PreferencesPersist:CriterionPersist;
            var persistEntry=inspectAdvertCallbacks?ClearedChamber(9):inspectChamberSounds?new ChamberAdvance{level=1,seconds=180}:inspectPreferencesLinks?new ChamberAdvance{level=9,atHome=true,profileTutorialShown=true}:ClearedChamber(200);
            if(inspectChamberSounds)
            {
                SessionState.SetInt(AudioPersist,PlayerPrefs.GetInt("TidyRoom.Sound",-1));
                PlayerPrefs.SetInt("TidyRoom.Sound",1);
            }
            PlayerPrefs.SetString(destinationEntryEntry.saveSlot,JsonUtility.ToJson(persistEntry));
            PlayerPrefs.SetInt(destinationEntryEntry.saveSlot+".PrivacyAccepted",1);
            PlayerPrefs.Save();
            SessionState.SetBool(Connection,true);
            EditorApplication.update-=Pulse;EditorApplication.update+=Pulse;
            EditorApplication.EnterPlaymode();
            return;
        }
        OrderlyChamberWorkspace.ConfigureEntry();
        if(Environment.GetCommandLineArgs().Contains("-checkAllRooms"))
        {
            OrderlyChamberWorkspace.Inspection();
            File.WriteAllText(Path.Combine(Exit,"rooms-played.txt"),"");
            if(runEveryRoute)File.WriteAllText(Path.Combine(Exit,"board-route-results.tsv"),"level\titems\tcollected\tresult\n");
        }
        else if(!File.Exists(Path.Combine(Exit,"asset-audit.txt"))) OrderlyChamberWorkspace.Inspection();
        // Give the editor its normal first-use index before entering Play Mode.
        var searchEntry=Type.GetType("UnityEditor.Search.SearchDatabase, UnityEditor.QuickSearchModule");
        searchEntry?.GetMethod("GetDefaultSearchDatabase",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static)?.Invoke(null,null);
        OrderlyChamberWorkspace.EnterScene();
        // Save an independently named scene copy to verify native serialization and read it back.
        const string trialScene="Assets/Scenes/RoomValidationCopy.unity";
        if(File.Exists(trialScene)) throw new InvalidOperationException("Existing validation scene "+trialScene);
        var sceneEntry=EditorSceneManager.GetActiveScene();
        if(!EditorSceneManager.SaveScene(sceneEntry,trialScene,true)) throw new IOException("Could not save test copy");
        EditorSceneManager.OpenScene(trialScene);
        var device=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
        device.initialLevel=2;
        EditorUtility.SetDirty(device);EditorSceneManager.MarkSceneDirty(device.gameObject.scene);EditorSceneManager.SaveScene(device.gameObject.scene);
        EditorSceneManager.OpenScene(trialScene);
        device=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
        if(device.initialLevel!=2||!device.levelView||!device.roomCamera)throw new InvalidDataException("Scene persistence");
        OrderlyChamberWorkspace.EnterScene();
        AssetDatabase.DeleteAsset(trialScene);
        device=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
        bool persistTrial=Environment.GetCommandLineArgs().Any(argEntry=>argEntry=="-writeRoomSave"||argEntry=="-readRoomSave");
        device.useSave=persistTrial;
        if(persistTrial)device.saveSlot="TidyRoom.AcceptanceCheckpoint";
        if(Environment.GetCommandLineArgs().Contains("-writeRoomSave"))
        {
            PlayerPrefs.DeleteKey(device.saveSlot);
            PlayerPrefs.DeleteKey(device.saveSlot+".PrivacyAccepted");
        }
        SessionState.SetBool(Connection,true);
        EditorApplication.update-=Pulse;EditorApplication.update+=Pulse;
        EditorApplication.EnterPlaymode();
    }
    static void CaptureEntryEntry(string entryEntryEntry)
    {
        evidence.Add(entryEntryEntry); File.WriteAllLines(Path.Combine(Exit,SummaryTitle+".txt"),evidence);
    }
    static void Assert(bool conditionEntry,string notification) {if(!conditionEntry)throw new InvalidOperationException(notification);CaptureEntryEntry(notification);}
    static void LogEntry(string notification,string traceEntry,LogType kindEntryEntry)
    {
        if(kindEntryEntry==LogType.Error||kindEntryEntry==LogType.Exception||kindEntryEntry==LogType.Assert) issuesEntry.Add(notification);
    }
    static void Pulse()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(inspectChamberSounds && sessionEntry && !sawMouthMaskEntry)
            {
                var flyerEntry=GameObject.Find("FlyingItem");
                if(flyerEntry && flyerEntry.GetComponent<SpriteRenderer>().maskInteraction==SpriteMaskInteraction.VisibleOutsideMask)
                {
                    sawMouthMaskEntry=true;
                    CaptureEntry("unity-basket-entry-mask",540,960,0);
                }
            }
            if(EditorApplication.timeSinceStartup<waitUntilEntry)return;
            if(trackingTourEntry)
            {
                float xEntry=sessionEntry.levelView.Find("UI/Room/Content").localPosition.x;
                tourWest=Mathf.Min(tourWest,xEntry);
                tourEast=Mathf.Max(tourEast,xEntry);
            }
            if(trackingHardPrize)
            {
                var enabledTag=GameObject.Find("DialogMultiplierTag");
                if(enabledTag)
                {
                    var tagEntryEntry=enabledTag.transform.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
                    sawHardFactor|=tagEntryEntry.Find("Left").GetComponent<SpriteRenderer>().sprite.name=="RewardTagPurple" &&
                        tagEntryEntry.Find("Multiplier Reward/Text").GetComponent<SceneCaption>().caption=="3";
                    var quantity=enabledTag.transform.parent.Find("Reward/Coin/Root/Text").GetComponent<SceneCaption>();
                    if(sawHardFactor&&!capturedHardTagEntry&&quantity.caption=="20")
                    {
                        capturedHardTagEntry=true;
                        CaptureEntry("unity-fourth-reward-multiplier",540,960,0);
                    }
                }
            }
            if(unloadingEntry!=null && !unloadingEntry.isDone)return;
            if(++cycles<4)return;cycles=0;
            if(!sessionEntry)sessionEntry=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
            if(!observing){observing=true;Application.logMessageReceived+=LogEntry;}
            if(!sessionEntry||!sessionEntry.Prepared)
            {
                var announcement=UnityEngine.Object.FindFirstObjectByType<ChamberAnnouncement>();
                if(announcement && !announcement.Approved)
                {
                    if(Environment.GetCommandLineArgs().Contains("-readRoomSave"))throw new InvalidOperationException("Accepted notice repeated on cold resume");
                    if(!sawAnnouncement)
                    {
                        sawAnnouncement=true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(Exit,"unity-first-notice.png"));
                        waitUntilEntry=EditorApplication.timeSinceStartup+.6;
                    }
                    else announcement.AcceptNotice("");
                    return;
                }
                if(earliestCycle==0)earliestCycle=EditorApplication.timeSinceStartup;
                if(EditorApplication.timeSinceStartup-earliestCycle>60)throw new TimeoutException("Loading first room");
                return;
            }
            if(inspectAdvertCallbacks){InspectAdvertCallbacks();return;}
            if(inspectChamberSounds){InspectChamberSounds();return;}
            if(inspectPreferencesLinks)
            {
                AssignCycleExtent(360,640);
                sessionEntry.UseArrangement(360,640,new Rect(0,0,360,640));
                sessionEntry.TapEntryEntry(new Vector2(283,26));
                Assert(sessionEntry.HomePageEntry=="SettingsPage","The settings tab opens from the isolated home save.");
                var linksEntry=GameObject.Find("SettingsPage").transform.Find("Root/SupportSection/WithConsentButton");
                string LinkEntry(float xEntry)=>ChamberSession.PreferencesLinkOn(linksEntry,sessionEntry.roomCamera.ViewportToWorldPoint(new Vector3(xEntry/360f,1f-388.75f/640f,0)));
                Assert(LinkEntry(107)=="https://circle.gs/terms-of-use","The release Terms touch selects the terms URL.");
                Assert(LinkEntry(152)=="https://circle.gs/privacy-policy","The release Privacy touch selects the privacy URL.");
                Assert(LinkEntry(203)==null,"The gap beside the privacy label selects neither URL.");
                var letter=new Uri(ChamberSession.AssistanceLetterAddress("测试设备&value=1#part","86"));
                Assert(letter.Scheme=="mailto" && letter.UserInfo=="support" && letter.Host=="circle.gs" &&
                    letter.Query.StartsWith("?subject=Tidy%20Room%20Support%20Request&body="),
                    "The support entry addresses the release support mailbox with its original subject.");
                Assert(AssistanceSignatureValidation.DecodeEntry(AssistanceSignatureValidation.BodyEntry(letter.AbsoluteUri))==
                    "测试设备&value=1#part" && letter.Fragment=="",
                    "Support drafts preserve the original encoded identity without splitting URI query fields.");
                Assert(issuesEntry.Count==0,"The settings check produced zero captured errors.");
                FinishEntryEntry(0);return;
            }
            if(inspectPrizeAndCycle){InspectPrizeAndCycle();return;}
            if(!executingEntryEntry)
            {
                executingEntryEntry=true;
                sessionEntry=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
                CaptureEntryEntry("Unity "+Application.unityVersion+" Play Mode. "+SystemInfo.graphicsDeviceName);
            }
            if(Environment.GetCommandLineArgs().Contains("-readRoomSave"))
            {
                Assert(sessionEntry.StageOrdinal==1 && sessionEntry.DiscardedTotal==1 && sessionEntry.AdvanceEntryEntry.basketCounts[0]==1,
                    "Fresh Editor process loaded the accepted snack and 1/5 basket from PlayerPrefs.");
                File.WriteAllText(Path.Combine(Exit,"cold-read.txt"),"PASS new Editor process, room 1, collected 1, basket 1/5.");
                sessionEntry.useSave=false;PlayerPrefs.DeleteKey(sessionEntry.saveSlot);PlayerPrefs.Save();FinishEntryEntry(0);return;
            }
            switch(phaseEntryEntry++)
            {
                case 0:
                    Assert(sawAnnouncement && !sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.AdvanceEntryEntry.lives==5,
                        "Accepting the first-launch notice enters level one directly with 1000 coins and five lives.");
                    Assert(sessionEntry&&sessionEntry.StageOrdinal==1&&sessionEntry.TileTotal==26&&sessionEntry.DiscardedTotal==0,"Level one starts with 26 items and zero collected.");
                    CaptureEntry("unity-first-full",1440,2560,0);
                    CaptureEntry("unity-first",540,960,0);
                    initialTap=new Vector2(678f/1440*540,960-1546f/2560*960);
                    break;
                case 1:
                    CaptureEntry("unity-nineteen",540,1170,0);CaptureEntry("unity-twentyone",540,1260,0);CaptureEntry("unity-cutout",540,1260,72);
                    CaptureEntry("unity-first",540,960,0);
                    sessionEntry.TapEntryEntry(new Vector2(1168f/1440*540,960-172f/2560*960));
                    Assert(sessionEntry.Popup=="LevelPauseDialog","Original pause-button coordinates open the pause dialog.");
                    break;
                case 2:
                    CaptureEntry("unity-pause",540,960,0);
                    CaptureEntry("unity-pause-cutout",540,1260,72);
                    CaptureEntry("unity-pause",540,960,0);
                    sessionEntry.TapEntryEntry(new Vector2(465f/1440*540,960-1500f/2560*960));
                    Assert(sessionEntry.Popup=="","Continue returns to the room.");
                    sessionEntry.TapEntryEntry(initialTap);
                    Assert(sessionEntry.DiscardedTotal==1 && sessionEntry.AdvanceEntryEntry.basketCounts[0]==1,"Original snack tap removes one item and changes order one to 1/5.");
                    waitUntilEntry=EditorApplication.timeSinceStartup+.5;break;
                case 3:
                    CaptureEntry("unity-after-tap-full",1440,2560,0);
                    CaptureEntry("unity-after-tap",540,960,0);
                    if(Environment.GetCommandLineArgs().Contains("-writeRoomSave"))
                    {
                        File.WriteAllText(Path.Combine(Exit,"cold-write.txt"),"PASS stored test checkpoint by normal Tap and save.");
                        FinishEntryEntry(0);return;
                    }
                    checkpointEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                    sessionEntry.EnterStage(1,checkpointEntry);
                    Assert(sessionEntry.DiscardedTotal==1&&sessionEntry.AdvanceEntryEntry.basketCounts[0]==1,"Board state round-trip preserves the basket and collected item.");
                    break;
                case 4:
                    CaptureEntry("unity-resume",540,960,0);
                    var jsonEntry=File.ReadAllText(Path.Combine(Exit,"first-level-route.json"));
                    var routeEntryEntry=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+jsonEntry+"}").moves;
                    for(int iEntry=1;iEntry<routeEntryEntry.Length;iEntry++)
                    {
                        var mEntry=routeEntryEntry[iEntry];
                        sessionEntry.TapEntryEntry(new Vector2(mEntry.x*540f/1440,960-mEntry.y*960f/2560));
                        Assert(sessionEntry.DiscardedTotal==iEntry+1 && sessionEntry.Tiles[mEntry.index].Removed,"Original tap "+(iEntry+1)+" collects "+sessionEntry.Tiles[mEntry.index].PanelEntry.name+".");
                    }
                    Assert(sessionEntry.Popup=="LevelWinDialog","All 26 original taps finish the first level.");
                    waitUntilEntry=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 5:
                    var victory=GameObject.Find("LevelWinDialog");
                    var resumeControl=victory?victory.transform.Find("Root/DoubleReward/ContinueButton"):null;
                    if(!resumeControl||!resumeControl.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntilEntry>30)throw new TimeoutException("Waiting for the win buttons");
                        phaseEntryEntry--;break;
                    }
                    CaptureEntry("unity-win",540,960,0);
                    sessionEntry.TapEntryEntry(new Vector2(423f/1440*540,960-1970f/2560*960));
                    Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==2 && sessionEntry.AdvanceEntryEntry.coins==1020,"Continue credits 20 coins and opens the level-two home screen.");
                    break;
                case 6:
                    CaptureEntry("unity-home",540,960,0);CaptureEntry("unity-home-cutout",540,1260,72);CaptureEntry("unity-home",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(1160,2440));
                    Assert(sessionEntry.HomePageEntry=="SettingsPage","Bottom right tab opens Settings.");
                    CaptureEntry("unity-settings",540,960,0);CaptureEntry("unity-settings-cutout",540,1260,72);CaptureEntry("unity-settings",540,960,0);
                    bool existingMelody=PlayerPrefs.HasKey("TidyRoom.Music");
                    int melody=PlayerPrefs.GetInt("TidyRoom.Music",1);
                    try
                    {
                        sessionEntry.TapEntryEntry(DeviceSpot(370,638));
                        Assert(PlayerPrefs.HasKey("TidyRoom.Music")&&PlayerPrefs.GetInt("TidyRoom.Music")==1-melody,"Settings music switch changes the saved preference at the device position.");
                        CaptureEntry("unity-settings-toggle",540,960,0);
                        sessionEntry.TapEntryEntry(DeviceSpot(370,638));
                    }
                    finally
                    {
                        if(existingMelody)PlayerPrefs.SetInt("TidyRoom.Music",melody);else PlayerPrefs.DeleteKey("TidyRoom.Music");
                        PlayerPrefs.Save();
                    }
                    sessionEntry.TapEntryEntry(DeviceSpot(280,2440));
                    Assert(sessionEntry.HomePageEntry=="ShopPage","Bottom left tab opens the six-offer shop.");
                    CaptureEntry("unity-shop",540,960,0);CaptureEntry("unity-shop-cutout",540,1260,72);CaptureEntry("unity-shop",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(700,2440));
                    int homeHearts=sessionEntry.AdvanceEntryEntry.lives;
                    sessionEntry.TapEntryEntry(new Vector2(720f/1440*540,960-1985f/2560*960));
                    Assert(sessionEntry.AdvanceEntryEntry.lifeReserved&&sessionEntry.AdvanceEntryEntry.lives==homeHearts-1&&sessionEntry.AdvanceEntryEntry.lifeTick>0,
                        "Entering from home reserves one life and starts regeneration immediately.");
                    Assert(!sessionEntry.CheckHome && sessionEntry.StageOrdinal==2 && sessionEntry.TileTotal==ChamberDirectory.StageEntry(2).Items.Length,"Original home Play button opens level two.");
                    CaptureEntry("unity-level-two",540,960,0);CaptureEntry("unity-level-two-195",540,1170,0);CaptureEntry("unity-level-two-21",540,1260,0);CaptureEntry("unity-level-two-cutout",540,1260,72);
                    break;
                case 7:
                    CaptureEntry("unity-level-two",540,960,0);
                    sessionEntry.TapEntryEntry(new Vector2(1168f*540/1440,960-172f*960/2560));
                    sessionEntry.TapEntryEntry(new Vector2(964f*540/1440,960-1500f*960/2560));
                    Assert(sessionEntry.Popup=="LevelQuitDialog","Level two pause and quit open the same confirmation as the device.");
                    CaptureEntry("unity-two-quit",540,960,0);
                    int hearts=sessionEntry.AdvanceEntryEntry.lives;
                    sessionEntry.TapEntryEntry(new Vector2(473f*540/1440,960-1616f*960/2560));
                    Assert(sessionEntry.Popup==""&&sessionEntry.AdvanceEntryEntry.lives==hearts,"Stay dismisses the quit confirmation and preserves lives.");
                    sessionEntry.TapEntryEntry(new Vector2(268f*540/1440,960-170f*960/2560));
                    Assert(sessionEntry.Popup=="LevelRestartDialog","Level two restart displays the confirmation.");
                    CaptureEntry("unity-two-restart",540,960,0);
                    sessionEntry.TapEntryEntry(new Vector2(1176f*540/1440,960-576f*960/2560));
                    Assert(sessionEntry.Popup==""&&sessionEntry.AdvanceEntryEntry.lives==hearts,"Closing restart preserves the current room and lives.");
                    sessionEntry.TapEntryEntry(new Vector2(960f*540/1440,960-647f*960/2560));
                    Assert(sessionEntry.levelView.Find("UI/Top/RoomHud/ToastRoot").childCount>0&&sessionEntry.DiscardedTotal==0,"Locked storage displays the unavailable ad message and preserves the board.");
                    sessionEntry.TapEntryEntry(DeviceSpot(1070,2340));
                    Assert(sessionEntry.DiscardedTotal==1,"The recorded level two move fills a storage slot.");
                    sessionEntry.TapEntryEntry(DeviceSpot(1168,172));sessionEntry.TapEntryEntry(DeviceSpot(964,1500));sessionEntry.TapEntryEntry(DeviceSpot(964,1616));
                    Assert(sessionEntry.Popup=="LevelLoseDialog"&&sessionEntry.AdvanceEntryEntry.lives==hearts&&!sessionEntry.AdvanceEntryEntry.lifeReserved,"Confirming quit consumes the reserved life exactly once.");
                    CaptureEntry("unity-two-loss",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(1232,256));
                    Assert(sessionEntry.CheckHome&&sessionEntry.StageOrdinal==2&&sessionEntry.AdvanceEntryEntry.lives==hearts,"Closing the loss screen returns to home with the revised balance.");
                    sessionEntry.EnterStage(2);
                    CaptureEntry("unity-two-tray-start",540,960,0);
                    foreach(var moveEntry in new[]{DeviceSpot(708,1749),DeviceSpot(575,1650),DeviceSpot(920,2318),DeviceSpot(81,1132),DeviceSpot(1074,2107),DeviceSpot(1070,2340)})
                        sessionEntry.TapEntryEntry(moveEntry);
                    Assert(sessionEntry.Popup=="LevelTrayFullFailDialog"&&sessionEntry.AdvanceEntryEntry.tray.Count==5,"The same six device taps fill the second room tray and open the continue offer.");
                    var displayEntryEntryEntry=GameObject.Find("LevelTrayFullFailDialog").transform.Find("Root/Center/Warnings/Root/EGO/TrayFullPreview");
                    var displayIcons=displayEntryEntryEntry.Find("Items").GetComponentsInChildren<SpriteRenderer>();
                    Assert(displayIcons.Length==5&&!displayEntryEntryEntry.parent.Find("BaseText").gameObject.activeSelf&&
                        displayIcons.Select(symbolEntry=>symbolEntry.sprite).SequenceEqual(sessionEntry.AdvanceEntryEntry.tray.Select(offsetEntry=>sessionEntry.Tiles[offsetEntry].PanelEntry.sprite)),
                        "The tray preview has five actual collected sprites in order and no extra sample items.");
                    CaptureEntry("unity-two-tray-full",540,960,0);
                    int balanceEntry=sessionEntry.AdvanceEntryEntry.coins;
                    sessionEntry.TapEntryEntry(DeviceSpot(1000,1980));
                    Assert(sessionEntry.Popup=="LevelTrayFullFailDialog"&&sessionEntry.AdvanceEntryEntry.coins==balanceEntry,"The unavailable ad leaves the full tray and balance intact.");
                    sessionEntry.TapEntryEntry(DeviceSpot(412,1980));
                    Assert(sessionEntry.Popup==""&&sessionEntry.AdvanceEntryEntry.coins==balanceEntry-900&&sessionEntry.AdvanceEntryEntry.tray.Count==2&&sessionEntry.AdvanceEntryEntry.reserve.Count==3,"First coin continue moves the last three tray items into reserve and charges 900 once.");
                    waitUntilEntry=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 8:
                    CaptureEntry("unity-two-continue",540,960,0);
                    InspectSecondChamberRoute();
                    waitUntilEntry=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 9:
                    var secondVictory=GameObject.Find("LevelWinDialog");
                    var secondResume=secondVictory?secondVictory.transform.Find("Root/DoubleReward/ContinueButton"):null;
                    if(!secondResume||!secondResume.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntilEntry>30)throw new TimeoutException("Second room win reveal");
                        phaseEntryEntry--;break;
                    }
                    CaptureEntry("unity-second-win",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(423,1970));
                    Assert(sessionEntry.CheckHome&&sessionEntry.StageOrdinal==3&&GameObject.Find("Profile Tutorial"),"Finishing the second level opens the third-level profile tutorial.");
                    Assert(ChamberSession.StandardPortraitCode("")=="Dino" && ChamberSession.StandardPortraitCode("86")=="Bot" &&
                        ChamberSession.StandardPortraitCode("房间")=="Banana","Avatar collection order and UTF-16 identity hashing match the release.");
                    Assert(IdentityLegend().maxVisibleCharacters==0,"Profile bubble starts with its caption hidden.");
                    waitUntilEntry=EditorApplication.timeSinceStartup+.25;
                    break;
                case 10:
                    var walkthroughLegend=IdentityLegend();
                    if(walkthroughLegend.maxVisibleCharacters<walkthroughLegend.text.Length)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntilEntry>30)throw new TimeoutException("Profile guide text animation");
                        phaseEntryEntry--;break;
                    }
                    Assert(walkthroughLegend.textInfo.characterCount==walkthroughLegend.text.Length,"All localized profile tutorial characters are revealed.");
                    CaptureEntry("unity-profile-guide",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(270,210));
                    Assert(sessionEntry.Popup=="EnterNamePopUp","The highlighted avatar opens the name entry dialog.");
                    CaptureEntry("unity-profile-name",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(1177,600));
                    Assert(sessionEntry.CheckHome&&sessionEntry.Popup=="","Closing the name field leaves the level-three home active.");
                    sessionEntry.TapEntryEntry(DeviceSpot(270,210));
                    Assert(sessionEntry.Popup=="EnterNamePopUp","A returning unnamed player can reopen the name entry field from the avatar.");
                    sessionEntry.TapEntryEntry(DeviceSpot(1177,600));
                    sessionEntry.TapEntryEntry(DeviceSpot(720,1980));
                    Assert(sessionEntry.StageOrdinal==3&&!sessionEntry.CheckHome,"The original home coordinates open level three after dismissing the profile prompt.");
                    CaptureEntry("unity-third-room",540,960,0);
                    sessionEntry.AdvanceEntryEntry.coins=1040; // Match the separate release save used for the third-room trace.
                    RunRouteFile("level-3-partial-route.json");
                    RunRouteFile("level-3-continuation.json");
                    Assert(sessionEntry.DiscardedTotal==209&&sessionEntry.Popup=="LevelWinDialog"&&sessionEntry.AdvanceEntryEntry.coins==140,
                        "Third-room route clears all 209 placements with one 900-coin continue.");
                    waitUntilEntry=EditorApplication.timeSinceStartup+1.8;
                    break;
                case 11:
                    var thirdPrize=GameObject.Find("LevelWinDialog")?.transform.Find("Root/DoubleReward/ContinueButton");
                    if(!thirdPrize||!thirdPrize.gameObject.activeInHierarchy)
                    {
                        if(EditorApplication.timeSinceStartup-waitUntilEntry>30)throw new TimeoutException("Third-room reward");
                        phaseEntryEntry--;break;
                    }
                    CaptureEntry("unity-third-win",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(423,1970));
                    Assert(sessionEntry.CheckHome&&sessionEntry.StageOrdinal==4&&sessionEntry.AdvanceEntryEntry.coins==160,"Third-room reward returns the player to level four with 160 coins.");
                    var fourthControl=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/Root/PlayButtonPrefab/Button/PressDownTransform");
                    Assert(fourthControl.Find("BaseTopLeft").GetComponent<SpriteRenderer>().sprite.name=="PopUpButtonPurple" &&
                        fourthControl.Find("Default/HardText/BaseText").GetComponent<SceneCaption>().caption=="第4关",
                        "The fourth-level home uses the released purple hard-level button and current level number.");
                    CaptureEntry("unity-fourth-home",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(720,1980));
                    Assert(!sessionEntry.CheckHome&&sessionEntry.StageOrdinal==4&&sessionEntry.TileTotal==202,"The hard-level button opens the 202-item classroom.");
                    tourWest=tourEast=0;
                    tourBeginMoment=Time.time;
                    trackingTourEntry=true;
                    break;
                case 12:
                    if(Time.time-tourBeginMoment<4.2f){phaseEntryEntry--;break;}
                    trackingTourEntry=false;
                    Assert(tourEast>.5f && tourWest<-.5f && Mathf.Abs(sessionEntry.levelView.Find("UI/Room/Content").localPosition.x)<.01f,
                        $"Fourth-room camera tour visits both sides and returns to center (min {tourWest:F3}, max {tourEast:F3}).");
                    CaptureEntry("unity-fourth-room",540,960,0);
                    RunRouteFile("level-4-route.json");
                    Assert(sessionEntry.DiscardedTotal==202&&sessionEntry.Popup=="LevelWinDialog","All 202 classroom placements reach the hard-level win.");
                    sawHardFactor=capturedHardTagEntry=false;trackingHardPrize=true;tourBeginMoment=Time.time;
                    break;
                case 13:
                    var payoutEntryEntry=GameObject.Find("LevelWinDialog").transform.Find("Root/Reward/Coin/Root/Text").GetComponent<SceneCaption>();
                    if(payoutEntryEntry.caption!="60"||GameObject.Find("DialogMultiplierTag"))
                    {
                        if(Time.time-tourBeginMoment>12)throw new TimeoutException("Hard-level multiplier animation");
                        phaseEntryEntry--;break;
                    }
                    trackingHardPrize=false;
                    Assert(sawHardFactor,"The hard reward shows the purple x3 tag and settles at 60 coins.");
                    CaptureEntry("unity-fourth-reward",540,960,0);
                    sessionEntry.TapEntryEntry(DeviceSpot(423,1970));
                    Assert(sessionEntry.CheckHome&&sessionEntry.StageOrdinal==5&&sessionEntry.AdvanceEntryEntry.coins==220,"The fifth home shows 220 coins after the hard reward.");
                    CaptureEntry("unity-fifth-home",540,960,0);
                    EnterHeartRefill();
                    break;
                case 14:
                    if(EditorApplication.timeSinceStartup<heartDisplayPrepared){phaseEntryEntry--;break;}
                    InspectHeartRefill();
                    sessionEntry.TapEntryEntry(DeviceSpot(720,1980));
                    int fifthElementHearts=sessionEntry.AdvanceEntryEntry.lives;
                    Assert(sessionEntry.AdvanceEntryEntry.lifeReserved,"The fifth room holds its entry life.");
                    RunRouteFile("level-5-route.json");
                    Assert(sessionEntry.DiscardedTotal==201&&sessionEntry.Popup=="LevelWinDialog","All 201 fifth-room placements reach the win.");
                    Assert(!sessionEntry.AdvanceEntryEntry.lifeReserved&&sessionEntry.AdvanceEntryEntry.lives==fifthElementHearts+1,"Winning returns the entry life before the rewards are claimed.");
                    sessionEntry.EnterStage(200);
                    Assert(sessionEntry.TileTotal==ChamberDirectory.StageEntry(200).Items.Length,"Last packaged level loads with all placements.");
                    CaptureEntry("unity-level-last",540,1260,0);
                    break;
                case 15:
                    if(!Environment.GetCommandLineArgs().Contains("-checkAllRooms"))break;
                    sessionEntry.EnterStage(inspectionStage);
                    var recordEntry=ChamberDirectory.StageEntry(inspectionStage);
                    if(recordEntry.Items.Length!=sessionEntry.TileTotal || recordEntry.Orders.Sum(demand=>demand.Count)!=sessionEntry.TileTotal ||
                        sessionEntry.Tiles.Any(tile=>!tile.PanelEntry.sprite || tile.Contact.Length<3 || tile.Picture.Length<3))
                        throw new InvalidDataException("Invalid room "+inspectionStage);
                    placedEntry+=sessionEntry.TileTotal;
                    if(runEveryRoute&&inspectionStage>5)
                    {
                        string relativeEntry=Path.Combine("BoardRoutes",$"level-{inspectionStage}-route.json");
                        string outcomeEntry="win";
                        if(!File.Exists(Path.Combine(Exit,relativeEntry))) {missingRoutesEntry++;outcomeEntry="route unavailable";}
                        else
                        {
                            try
                            {
                                sessionEntry.AdvanceEntryEntry.coins=routeTokens;
                                RunRouteFile(relativeEntry);
                                if(sessionEntry.DiscardedTotal!=sessionEntry.TileTotal||sessionEntry.Popup!="LevelWinDialog")
                                    throw new InvalidDataException("Route did not open the win dialog");
                                routeTokens=sessionEntry.AdvanceEntryEntry.coins+20*(recordEntry.Difficulty==1?3:recordEntry.Difficulty==2?5:1);
                            }
                            catch(Exception exEntry)
                            {
                                rejectedRoutes++;
                                outcomeEntry=exEntry.Message.Replace("\r"," ").Replace("\n"," ").Replace("\t"," ");
                            }
                        }
                        File.AppendAllText(Path.Combine(Exit,"board-route-results.tsv"),
                            $"{inspectionStage}\t{sessionEntry.TileTotal}\t{sessionEntry.DiscardedTotal}\t{outcomeEntry}\n");
                    }
                    if(inspectionStage%5==0)
                    {
                        File.AppendAllText(Path.Combine(Exit,"rooms-played.txt"),"Through level "+inspectionStage+", "+placedEntry+" player objects loaded."+Environment.NewLine);
                        unloadingEntry=Resources.UnloadUnusedAssets();
                    }
                    if(++inspectionStage<=200)phaseEntryEntry--;
                    else Assert(placedEntry==39237,"All 200 rooms loaded in Play Mode, with all 39237 configured placements and their Sprite and touch outlines.");
                    break;
                default:
                    Assert(issuesEntry.Count==0,"Play Mode produced zero captured errors or exceptions.");
                    if(runEveryRoute)Assert(missingRoutesEntry==0&&rejectedRoutes==0,
                        $"Full Play Mode routes for rooms 6–200: {missingRoutesEntry} missing, {rejectedRoutes} failed.");
                    FinishEntryEntry(0);break;
            }
        }
        catch(Exception exEntry){CaptureEntryEntry("FAILED "+exEntry);FinishEntryEntry(2);}
    }
    static Vector2 DeviceSpot(float xEntry,float yEntry) => new Vector2(xEntry*540/1440,960-yEntry*960/2560);
    static TMPro.TextMeshPro IdentityLegend() => GameObject.Find("Profile Tutorial")
        .GetComponentsInChildren<TMPro.TextMeshPro>().Single(captionEntry=>captionEntry.text==ChamberDirectory.CopyEntry("PROFILE_TUTORIAL_TOOLTIP","点击这里打开你的个人资料！"));
    static void InspectSecondChamberRoute()
    {
        sessionEntry.EnterStage(2);
        RunRouteFile("level-2-route.json");
        Assert(sessionEntry.DiscardedTotal==80&&sessionEntry.Popup=="LevelWinDialog","The 80 original second-room touches, including panned views, complete level two.");
    }
    static int savedTokens,savedHearts;
    static long savedPulse;
    static string earliestHeartDuration;
    static double heartDisplayPrepared;
    static void EnterHeartRefill()
    {
        var statusEntry=sessionEntry.AdvanceEntryEntry;
        savedTokens=statusEntry.coins;savedHearts=statusEntry.lives;savedPulse=statusEntry.lifeTick;
        var heartEntry=DeviceSpot(530,215);
        statusEntry.lives=5;
        sessionEntry.TapEntryEntry(heartEntry);
        Assert(sessionEntry.Popup=="","Tapping a full heart meter stays on the home page.");
        statusEntry.lives=2;statusEntry.coins=80;statusEntry.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1810;
        sessionEntry.TapEntryEntry(heartEntry);
        Assert(sessionEntry.Popup=="MoreLivesDialog"&&statusEntry.lives==3,"The home heart opens the refill dialog and credits an elapsed half hour.");
        var cycleEntryEntry=GameObject.Find("MoreLivesDialog").transform.Find("Root/LivesFrame");
        Assert(cycleEntryEntry.Find("Icon/IconText").GetComponent<SceneCaption>().caption=="3"
            &&cycleEntryEntry.Find("TimerParent/MinuteText").GetComponent<SceneCaption>().caption=="29",
            "The refill dialog shows the current lives and regeneration timer.");
        earliestHeartDuration=cycleEntryEntry.Find("TimerParent/SecondsText").GetComponent<SceneCaption>().caption;
        heartDisplayPrepared=EditorApplication.timeSinceStartup+1.3;
    }
    static ChamberAdvance ClearedChamber(int ordinal)
    {
        var recordEntry=ChamberDirectory.StageEntry(ordinal);
        return new ChamberAdvance{level=ordinal,started=true,seconds=recordEntry.TimeLimit,coins=500,
            basketOrders=new[]{-1,-1},nextOrder=recordEntry.Orders.Length,
            removed=Enumerable.Range(0,recordEntry.Items.Length).ToList()};
    }
    static void InspectPrizeAndCycle()
    {
        if(earliestCycle==0)earliestCycle=EditorApplication.timeSinceStartup;
        if(EditorApplication.timeSinceStartup-earliestCycle>90)throw new TimeoutException("Reward and loop check at step "+phaseEntryEntry);
        if(phaseEntryEntry==0)
        {
            Assert(sessionEntry.saveSlot==CriterionPersist&&sessionEntry.StageOrdinal==200&&sessionEntry.Popup=="LevelWinDialog",
                "An isolated completed room-200 save resumes at its reward.");
            phaseEntryEntry++;
        }
        var popupEntry=GameObject.Find("LevelWinDialog");
        if(!popupEntry)return;
        if(popupEntry.TryGetComponent<ChamberVictoryDisplay>(out var victoryDisplay) && !victoryDisplay.AllowResume)return;
        var prize=popupEntry.transform.Find("Root/Reward/Coin/Root/Text");
        if(!prize.gameObject.activeInHierarchy)return;
        var tagEntryEntry=popupEntry.transform.Find("Root/DialogMultiplierTag");
        if(phaseEntryEntry==2 && tagEntryEntry && tagEntryEntry.gameObject.activeInHierarchy)
        {
            var captionEntry=tagEntryEntry.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
            sawSuperHardTagEntry|=captionEntry.Find("Left").GetComponent<SpriteRenderer>().sprite.name=="RewardTagRed"
                &&captionEntry.Find("Multiplier Reward/Text").GetComponent<SceneCaption>().caption=="5";
        }
        if(prize.GetComponent<SceneCaption>().caption!=(phaseEntryEntry==1?"20":"100"))return;
        var controlEntry=popupEntry.transform.Find("Root/DoubleReward/ContinueButton");
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
        if(phaseEntryEntry==1)
        {
            Assert(sessionEntry.CheckHome&&sessionEntry.StageOrdinal==201&&sessionEntry.AdvanceEntryEntry.coins==520,"Claiming the final packaged reward advances the save to room 201.");
            var run=GameObject.Find("HomeScenePrefab(Clone)/UI/Pages/Root/HomePage/Root/PlayButtonPrefab");
            sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(run.transform.position));
            Assert(!sessionEntry.CheckHome&&sessionEntry.StageOrdinal==201&&sessionEntry.TileTotal==ChamberDirectory.StageEntry(10).Items.Length
                &&sessionEntry.levelView.Find("UI/Room/Content/Background").GetComponent<SpriteRenderer>().sprite.name==ChamberDirectory.StageEntry(10).Background
                &&Mathf.Approximately(sessionEntry.AdvanceEntryEntry.seconds,310),"Room 201 opens the bakery layout with the first-cycle time of 310 seconds.");
            Assert(ChamberDirectory.OriginStageOrdinal(391)==200&&ChamberDirectory.OriginStageOrdinal(392)==10&&ChamberDirectory.StageEntry(392).TimeLimit==290,
                "The next cycle wraps from room 200 to room 10 with its 15 percent reduction.");
            sessionEntry.EnterStage(9,ClearedChamber(9));phaseEntryEntry++;
        }
        else
        {
            Assert(sawSuperHardTagEntry&&sessionEntry.CheckHome&&sessionEntry.StageOrdinal==10&&sessionEntry.AdvanceEntryEntry.coins==600,
                "The super-hard reward shows a red x5 label, settles at 100 and credits 100 coins.");
            Assert(issuesEntry.Count==0,"The targeted Play Mode checks produced zero captured errors.");
            FinishEntryEntry(0);
        }
    }
    static void InspectHeartRefill()
    {
        var statusEntry=sessionEntry.AdvanceEntryEntry;
        void TapControlEntry(string routeEntry)
        {
            var destinationEntryEntry=GameObject.Find(sessionEntry.Popup).transform.Find("Root/"+routeEntry);
            sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(destinationEntryEntry.position));
        }
        try
        {
            var cycleEntryEntry=GameObject.Find("MoreLivesDialog").transform.Find("Root/LivesFrame");
            Assert(cycleEntryEntry.Find("TimerParent/SecondsText").GetComponent<SceneCaption>().caption!=earliestHeartDuration,
                "The open refill dialog counts down in real time.");
            CaptureEntry("unity-more-lives",540,960,0);
            TapControlEntry("RefillButton");
            Assert(sessionEntry.Popup=="ShopDialog"&&statusEntry.coins==80&&statusEntry.lives==3,"A low balance opens the shop and preserves lives and coins.");
            var shopEntry=GameObject.Find("ShopDialog").transform.Find("Root");
            Assert(shopEntry.Find("Header/CoinsButton/Button/PressDownTransform/Text").GetComponent<SceneCaption>().caption=="80"
                && !shopEntry.Find("ScrollArea/Scroll/Root/NoAds").gameObject.activeSelf,"The refill shop displays the current balance and the coin offers.");
            var earliestDeal=shopEntry.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton/Button/PressDownTransform/Text");
            Assert(earliestDeal.GetComponent<SceneCaption>().caption=="$1.99","The modal shop uses the observed dollar price label.");
            CaptureEntry("unity-refill-shop",540,960,0);
            foreach(var extent in new[]{(height:1170,inset:0),(height:1260,inset:0),(height:1260,inset:72)})
            {
                CaptureEntry("unity-refill-shop-"+extent.height+"-"+extent.inset,540,extent.height,extent.inset);
                var bandEntry=shopEntry.Find("Header/Backround").GetComponent<SpriteRenderer>().bounds;
                float west=sessionEntry.roomCamera.WorldToViewportPoint(bandEntry.min).x;
                float east=sessionEntry.roomCamera.WorldToViewportPoint(bandEntry.max).x;
                Assert(west<=.001f&&east>=.999f,"The shop header covers the full viewport at "+extent.height+" with top inset "+extent.inset+".");
            }
            AssignCycleExtent(540,960);
            sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
            TapControlEntry("Header/CloseButton");
            Assert(sessionEntry.Popup=="MoreLivesDialog","Closing the coin shop returns to the refill dialog.");
            statusEntry.coins=1020;
            TapControlEntry("RefillButton");
            Assert(sessionEntry.Popup==""&&statusEntry.lives==5&&statusEntry.lifeTick==0&&statusEntry.coins==120,"Refill charges 900 game coins once and restores five lives.");
        }
        finally
        {
            statusEntry.coins=savedTokens;statusEntry.lives=savedHearts;statusEntry.lifeTick=savedPulse;
        }
    }
    static void RunRouteFile(string titleEntry)
    {
        var jsonEntry=File.ReadAllText(Path.Combine(Exit,titleEntry));
        var routeEntryEntry=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+jsonEntry+"}").moves;
        AssignCycleExtent(540,960);
        sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
        var bodyEntryEntry=sessionEntry.levelView.Find("UI/Room/Content");
        foreach(var moveEntry in routeEntryEntry)
        {
            if(!string.IsNullOrEmpty(moveEntry.swipe))continue;
            if(moveEntry.coin_continue!=0)
            {
                Assert(moveEntry.coin_continue==900&&sessionEntry.Popup=="LevelTrayFullFailDialog","The third-room tray is full before continuing.");
                sessionEntry.TapEntryEntry(DeviceSpot(420,1970));
                Assert(sessionEntry.Popup==""&&sessionEntry.AdvanceEntryEntry.reserve.Count==3,"Three pieces go into reserve after the third-room continue.");
                continue;
            }
            bodyEntryEntry.localPosition=Vector3.right*((moveEntry.x-moveEntry.centered_x)/2560f*sessionEntry.roomCamera.orthographicSize*2);
            var displayEntryEntryEntryEntry=DeviceSpot(moveEntry.x,moveEntry.y);
            sessionEntry.TapEntryEntry(displayEntryEntryEntryEntry);
            if(sessionEntry.Tiles[moveEntry.index].Removed)continue;
            var sceneEntryEntry=sessionEntry.roomCamera.ScreenToWorldPoint(displayEntryEntryEntryEntry);
            var device=(Vector2)bodyEntryEntry.InverseTransformPoint(sceneEntryEntry)*ChamberDirectory.PixelsPerUnitEntry;
            var hitEntry=sessionEntry.Tiles.Reverse().FirstOrDefault(tile=>!tile.Removed&&PlayfieldTile.InsideEntry(device,tile.Contact));
            var coveringHudEntry=sessionEntry.levelView.Find("UI/Top/RoomHud").GetComponentsInChildren<SpriteRenderer>()
                .Where(rEntry=>rEntry.enabled&&rEntry.sprite&&rEntry.bounds.Contains(new Vector3(sceneEntryEntry.x,sceneEntryEntry.y,rEntry.bounds.center.z))).Select(rEntry=>rEntry.name);
            throw new InvalidOperationException($"Level {sessionEntry.StageOrdinal} piece {moveEntry.index}, count {sessionEntry.DiscardedTotal}, hit {hitEntry?.OffsetEntry}, covered {sessionEntry.CheckCovered(sessionEntry.Tiles[moveEntry.index])}, HUD {string.Join(",",coveringHudEntry)}, dialog {sessionEntry.Popup}");
        }
    }
    static void AssignCycleExtent(int breadth,int altitude)
    {
        var camEntry=sessionEntry.roomCamera;
        if(cycleEntryEntry && (cycleEntryEntry.width!=breadth||cycleEntryEntry.height!=altitude))
        {camEntry.targetTexture=null;cycleEntryEntry.Release();UnityEngine.Object.DestroyImmediate(cycleEntryEntry);cycleEntryEntry=null;}
        if(!cycleEntryEntry){cycleEntryEntry=new RenderTexture(breadth,altitude,24);cycleEntryEntry.Create();}
        camEntry.targetTexture=cycleEntryEntry;camEntry.aspect=(float)breadth/altitude;
    }
    static void CaptureEntry(string titleEntry,int breadth,int altitude,int upperInset)
    {
        AssignCycleExtent(breadth,altitude);
        var camEntry=sessionEntry.roomCamera;
        var usableEntry=new Rect(0,upperInset==0?0:24,breadth,altitude-upperInset-(upperInset==0?0:24));
        sessionEntry.UseArrangement(breadth,altitude,usableEntry);
        var controlsEntry = new List<Transform>();
        if(sessionEntry.CheckHome)
        {
            var pagesEntry=GameObject.Find("HomeScenePrefab(Clone)/UI/Pages/Root").transform;
            foreach(Transform pageEntry in pagesEntry)
            {
                if(!pageEntry.gameObject.activeInHierarchy)continue;
                if(pageEntry.name=="HomePage")
                    foreach(var routeEntry in new[]{"Root/PlayButtonPrefab","TopUI/ProfileAvatarButton","TopUI/CoinsButton","TopUI/LivesButton"})
                        controlsEntry.Add(pageEntry.Find(routeEntry));
                if(pageEntry.name=="SettingsPage")
                    foreach(Transform controlEntry in pageEntry.Find("Root/Preferences/Buttons"))controlsEntry.Add(controlEntry);
                if(pageEntry.name=="ShopPage")
                    foreach(Transform deal in pageEntry.Find("ScrollArea/Scroll/Root/Offers/Root"))controlsEntry.Add(deal.Find("Root/BuyButton"));
            }
        }
        else
        {
            var hudEntry=sessionEntry.levelView.Find("UI/Top/RoomHud");
            foreach(var routeEntry in new[]{"Baskets/Basket0","Baskets/Basket1","Baskets/Basket2","Tray/Slot0","Tray/Slot6"})
                controlsEntry.Add(hudEntry.Find(routeEntry));
        }
        if(!string.IsNullOrEmpty(sessionEntry.Popup))
            controlsEntry.AddRange(GameObject.Find(sessionEntry.Popup).transform.GetComponentsInChildren<Transform>().Where(tEntry=>tEntry.name=="ContinueButton"||tEntry.name=="CloseButton"||tEntry.name=="QuitButton"||tEntry.name=="DoubleRewardButton"));
        foreach(var controlEntryEntry in controlsEntry)
        {
            if(!controlEntryEntry)throw new InvalidOperationException(titleEntry+" missing control");
            var spot=camEntry.WorldToScreenPoint(controlEntryEntry.position);
            if(!usableEntry.Contains(new Vector2(spot.x,spot.y)))throw new InvalidOperationException(titleEntry+" obscures "+controlEntryEntry.name+" at "+spot);
        }
        foreach(string titleRegardingControl in new[]{"PauseButton","RestartButton"})
        {
            var rtEntry=sessionEntry.levelView.Find("UI/Top/"+titleRegardingControl);
            foreach(var imageEntry in rtEntry.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!imageEntry.sprite||!imageEntry.enabled)continue;
                var aEntry=camEntry.WorldToScreenPoint(imageEntry.bounds.min);var bEntry=camEntry.WorldToScreenPoint(imageEntry.bounds.max);
                if(aEntry.y<usableEntry.yMin-.1f||bEntry.y>usableEntry.yMax+.1f||aEntry.x<usableEntry.xMin-.1f||bEntry.x>usableEntry.xMax+.1f) throw new InvalidOperationException(titleEntry+" obscures "+titleRegardingControl);
            }
        }
        UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        camEntry.Render();
        var oldEntry=RenderTexture.active; RenderTexture.active=cycleEntryEntry;
        var picture=new Texture2D(breadth,altitude,TextureFormat.RGB24,false);
        picture.ReadPixels(new Rect(0,0,breadth,altitude),0,0);picture.Apply();
        File.WriteAllBytes(Path.Combine(Exit,titleEntry+".png"),picture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(picture);RenderTexture.active=oldEntry;
        CaptureEntryEntry(titleEntry+" "+breadth+"x"+altitude+" safe "+usableEntry);
    }
    static void TapControlEntry(string titleEntry)
    {
        var controlEntryEntry=GameObject.Find(sessionEntry.Popup).GetComponentsInChildren<Transform>().First(tEntry=>tEntry.name==titleEntry);
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntryEntry.position));
    }
    static void InspectAdvertCallbacks()
    {
        switch(phaseEntryEntry++)
        {
            case 0:
                var victory=GameObject.Find("LevelWinDialog");
                var prizeControl=victory.transform.Find("Root/DoubleReward/DoubleRewardButton");
                if(!prizeControl.gameObject.activeInHierarchy){phaseEntryEntry--;return;}
                trialAdverts=new ControlledAdverts();sessionEntry.AdvertSupplier=trialAdverts;
                TapControlEntry("DoubleRewardButton");
                Assert(sessionEntry.CheckAdvertQueued && trialAdverts.request.Slot==AdvertSlot.DoubleTokenIncentivizedAdvert,
                    "The real double-reward button submits the original placement and waits for completion.");
                oldAdvertHandler=trialAdverts.complete;
                trialAdverts.complete(AdvertResolution.UnavailableEntry);
                break;
            case 1:
                Assert(!sessionEntry.CheckAdvertQueued && sessionEntry.Popup=="LevelWinDialog" && sessionEntry.AdvanceEntryEntry.coins==500,
                    "Unavailable ads preserve the reward screen and balance.");
                TapControlEntry("DoubleRewardButton");
                oldAdvertHandler(AdvertResolution.Incentivized);
                trialAdverts.complete(AdvertResolution.Incentivized);
                trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 2:
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==10 && sessionEntry.AdvanceEntryEntry.coins==700,
                    "A rewarded callback pays the super-hard double reward once despite duplicates and a stale callback.");
                sessionEntry.AdvanceEntryEntry.lives=3;sessionEntry.AdvanceEntryEntry.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var heartEntry=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/LivesButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(heartEntry.position));
                TapControlEntry("WatchAdButton");
                Assert(trialAdverts.request.Slot==AdvertSlot.HeartsIncentivizedAdvert,"The life dialog submits its own placement.");
                trialAdverts.complete(AdvertResolution.ClosedEntry);
                break;
            case 3:
                Assert(sessionEntry.AdvanceEntryEntry.lives==3 && sessionEntry.Popup=="MoreLivesDialog","Closing an unrewarded ad grants no life.");
                TapControlEntry("WatchAdButton");
                trialAdverts.complete(AdvertResolution.Incentivized);trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 4:
                Assert(sessionEntry.AdvanceEntryEntry.lives==4,"The life-ad reward adds one life exactly once.");
                TapControlEntry("WatchAdButton");oldAdvertHandler=trialAdverts.complete;
                TapControlEntry("CloseButton");oldAdvertHandler(AdvertResolution.Incentivized);
                break;
            case 5:
                Assert(sessionEntry.AdvanceEntryEntry.lives==4 && !sessionEntry.CheckAdvertQueued && sessionEntry.Popup=="",
                    "A late reward after dismissing its dialog cannot mutate the home save.");
                trialRepository=new ControlledRepository();sessionEntry.PaymentSupplier=trialRepository;sessionEntry.PaymentValidator=trialRepository;
                AssignCycleExtent(540,960);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(new Vector2(50,25));
                var buyEntry=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(buyEntry.position));
                Assert(trialRepository.request.ProductId=="tidyroom.coinoffer1","The first shop offer submits its original store product ID.");
                trialRepository.complete(TrialPayment());trialRepository.complete(TrialPayment());
                break;
            case 6:
                Assert(sessionEntry.AdvanceEntryEntry.coins==700 && trialRepository.confirmations==0,
                    "A pending receipt verification grants no coins and confirms no store order.");
                trialRepository.verified(true);trialRepository.verified(true);
                break;
            case 7:
                Assert(sessionEntry.AdvanceEntryEntry.coins==1700 && trialRepository.confirmations==1 &&
                    sessionEntry.AdvanceEntryEntry.purchaseTransactions.Count==1,"Verified purchase callbacks credit 1000 coins and acknowledge the order once.");
                var balanceEntry=GameObject.Find("ShopPage").transform.Find("Background/CoinsButton/Button/PressDownTransform/Text").GetComponent<SceneCaption>();
                Assert(balanceEntry.caption=="1700","The visible shop balance refreshes when purchased currency is committed.");
                var storedEntryEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(AdvertPersist));
                Assert(storedEntryEntry.coins==1700 && storedEntryEntry.purchaseTransactions.Contains("test-coin-order"),
                    "The balance and transaction are saved together.");
                sessionEntry.EnterStage(10,storedEntryEntry);
                trialRepository.complete(TrialPayment());
                break;
            case 8:
                Assert(sessionEntry.AdvanceEntryEntry.coins==1700 && trialRepository.confirmations==2,
                    "Redelivering a saved transaction acknowledges it without granting duplicate coins.");
                TapStageControl("UI/Top/RoomHud/Tray/Slot5/Locked");
                Assert(trialAdverts.request.Slot==AdvertSlot.SlotAppendIncentivizedAdvert,"The locked tray submits the slot-unlock placement.");
                trialAdverts.complete(AdvertResolution.Incentivized);trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 9:
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==6,"One slot reward opens exactly one extra slot.");
                TapStageControl("UI/Top/RoomHud/Tray/Slot6/Locked");
                trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 10:
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==7,"The second slot reward reaches the packaged tray capacity.");
                TapStageControl("UI/Top/RoomHud/Baskets/Basket2/Locked");
                Assert(trialAdverts.request.Slot==AdvertSlot.ObjectiveAppendIncentivizedAdvert,"The locked basket submits the objective-unlock placement.");
                trialAdverts.complete(AdvertResolution.Incentivized);trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 11:
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders.Length==3 && sessionEntry.AdvanceEntryEntry.nextOrder==3,
                    "A basket reward allocates exactly one extra order.");
                filledDemand=sessionEntry.AdvanceEntryEntry.basketOrders[1];
                fillTotal=ChamberDirectory.StageEntry(sessionEntry.StageOrdinal).Orders[filledDemand].Count-sessionEntry.AdvanceEntryEntry.basketCounts[1];
                discardedEarlierFill=sessionEntry.DiscardedTotal;
                TapStageControl("UI/Top/RoomHud/Baskets/Basket1/Root/Info/FillButton");
                Assert(trialAdverts.request.Slot==AdvertSlot.ObjectiveFillIncentivizedAdvert,"The fill control submits its original placement.");
                trialAdverts.complete(AdvertResolution.Incentivized);trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 12:
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders[1]!=filledDemand && sessionEntry.DiscardedTotal==discardedEarlierFill+fillTotal,
                    "An objective-fill reward removes the required pieces and completes the selected basket once.");
                var expandedEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(AdvertPersist));
                sessionEntry.EnterStage(sessionEntry.StageOrdinal,expandedEntry);
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==7 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==3,
                    "Extra slots and the extra basket survive the saved-state round trip.");
                sessionEntry.SendMessage("PresentHome");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(new Vector2(490,25));
                var restoreEntry=GameObject.Find("SettingsPage").transform.Find("Root/SupportSection/RestorePurchaseButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(restoreEntry.position));
                break;
            case 13:
                Assert(sessionEntry.Popup=="PurchaseRestoredPopUp" && sessionEntry.AdvanceEntryEntry.coins==1700 && trialRepository.confirmations==3,
                    "The restore-purchases button acknowledges the saved order without issuing its coins again.");
                Assert(GameObject.Find("PurchaseRestoredPopUp").GetComponentsInChildren<SceneCaption>().Any(captionEntry=>captionEntry.caption=="购买已\n成功恢复！"),
                    "The restore result displays a real line break without escaped quotes.");
                CaptureEntry("unity-purchases-restored",540,960,0);
                TapControlEntry("PopUpButtonBig");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(new Vector2(50,25));
                var deal=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(deal.position));
                trialRepository.complete(new PaymentOutcome{Outcome=PaymentResolution.CancelledEntry});
                break;
            case 14:
                Assert(sessionEntry.Popup=="PurchaseCanceledPopUp" && sessionEntry.AdvanceEntryEntry.coins==1700,
                    "Cancelling a store purchase closes the purchase attempt without granting currency.");
                TapControlEntry("CloseButton");
                var repeat=GameObject.Find("ShopPage").transform.Find("ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(repeat.position));
                trialRepository.complete(new PaymentOutcome{Outcome=PaymentResolution.Rejected});
                break;
            case 15:
                Assert(sessionEntry.Popup=="NoNetworkDialog" && sessionEntry.AdvanceEntryEntry.coins==1700,
                    "A failed store request reports failure and preserves currency.");
                TapControlEntry("CloseButton");
                identityCarrier=new IdentityCarrier();
                sessionEntry.BackendEntry=new LxHdCode.ServerProtocol.BackendAgent(identityCarrier);
                sessionEntry.SendMessage("PresentPopup","EnterNamePopUp");
                typeof(ChamberSession).GetField("typedTitle",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(sessionEntry,"测试昵称");
                var submitEntry=GameObject.Find("EnterNamePopUp").transform.Find("Root/NameInput/EnterButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(submitEntry.position));
                waitUntilEntry=EditorApplication.timeSinceStartup+.4;
                break;
            case 16:
                Assert(identityCarrier.Submitted.DisplayName=="测试昵称" && sessionEntry.AdvanceEntryEntry.username=="测试昵称" &&
                    sessionEntry.AdvanceEntryEntry.nameChangeCount==1 && sessionEntry.Popup=="",
                    "The actual name submit control sends the original username protocol and commits the successful reply.");
                sessionEntry.EnterStage(10);
                Assert(sessionEntry.AdvanceEntryEntry.username=="测试昵称" && sessionEntry.AdvanceEntryEntry.purchaseTransactions.Contains("test-coin-order"),
                    "Name state and committed transactions survive entering the next room.");
                sessionEntry.BackendEntry.Dispose();sessionEntry.BackendEntry=null;
                priorAdvertDate=PlayerPrefs.GetString("TidyRoom.LastAdShown","");
                PlayerPrefs.DeleteKey("TidyRoom.LastAdShown");
                trialInterstitial=new ControlledInterstitial();sessionEntry.InterstitialSupplier=trialInterstitial;
                sessionEntry.EnterStage(27,ClearedChamber(27));
                break;
            case 17:
                var endEntry=GameObject.Find("LevelWinDialog");
                if(!endEntry.transform.Find("Root/DoubleReward/ContinueButton").gameObject.activeInHierarchy){phaseEntryEntry--;return;}
                TapControlEntry("ContinueButton");
                Assert(trialInterstitial.request.Slot==AdvertSlot.StageEndInterstitialAdvert && sessionEntry.Popup=="LevelWinDialog",
                    "Closing an eligible win dialog submits the original interstitial placement before leaving the reward.");
                trialInterstitial.complete(AdvertResolution.ClosedEntry);trialInterstitial.complete(AdvertResolution.ClosedEntry);
                break;
            case 18:
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==28,"Duplicate interstitial close callbacks advance the room only once.");
                if(priorAdvertDate.Length==0)PlayerPrefs.DeleteKey("TidyRoom.LastAdShown");
                else PlayerPrefs.SetString("TidyRoom.LastAdShown",priorAdvertDate);
                PlayerPrefs.Save();
                sessionEntry.InterstitialSupplier=null;
                sessionEntry.EnterStage(2);
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                foreach(var spot in new[]{DeviceSpot(708,1749),DeviceSpot(575,1650),DeviceSpot(920,2318),
                    DeviceSpot(81,1132),DeviceSpot(1074,2107),DeviceSpot(1070,2340)})sessionEntry.TapEntryEntry(spot);
                Assert(sessionEntry.Popup=="LevelTrayFullFailDialog","The modal-shop scenario starts from a representative full tray.");
                TapControlEntry("CoinsButton");
                var popupBuy=GameObject.Find("ShopDialog").transform.Find("Root/ScrollArea/Scroll/Root/Offers/Root/BundleOfferEntry - 1/Root/BuyButton");
                currencyEarlierPopupPayment=sessionEntry.AdvanceEntryEntry.coins;
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(popupBuy.position));
                var popupPayment=TrialPayment();popupPayment.TransactionId="test-modal-order";
                trialRepository.complete(popupPayment);
                break;
            case 19:
                Assert(sessionEntry.AdvanceEntryEntry.coins==currencyEarlierPopupPayment,"The failure-shop purchase also waits for receipt validation.");
                trialRepository.verified(true);
                break;
            case 20:
                Assert(sessionEntry.Popup=="PurchaseSuccessPopUp" && sessionEntry.AdvanceEntryEntry.coins==currencyEarlierPopupPayment+1000,
                    "A verified modal-shop purchase commits its coins.");
                TapControlEntry("PopUpButtonBig");
                Assert(sessionEntry.Popup=="ShopDialog","Closing the purchase result restores the modal shop.");
                TapControlEntry("CloseButton");
                Assert(sessionEntry.Popup=="LevelTrayFullFailDialog" && sessionEntry.AdvanceEntryEntry.tray.Count==5,
                    "Closing the modal shop returns to the same unfinished room and failure state.");
                trialAdverts.ready=false;
                TapControlEntry("AdPlayOnButton");
                Assert(sessionEntry.CheckAdvertQueued && trialAdverts.loaded!=null,"An unready rewarded placement starts loading before playback.");
                trialAdverts.ready=true;trialAdverts.loaded(true);trialAdverts.loaded(true);
                break;
            case 21:
                Assert(trialAdverts.request.Slot==AdvertSlot.EgoIncentivizedAdvert,"Loaded continuation ads dispatch the requested placement.");
                trialAdverts.complete(AdvertResolution.Incentivized);trialAdverts.complete(AdvertResolution.Incentivized);
                break;
            case 22:
                Assert(sessionEntry.Popup=="" && sessionEntry.AdvanceEntryEntry.tray.Count==4 && sessionEntry.AdvanceEntryEntry.reserve.Count==1 &&
                    sessionEntry.AdvanceEntryEntry.coins==currencyEarlierPopupPayment+1000 &&
                    sessionEntry.AdvanceEntryEntry.continuesUsed==0 && sessionEntry.AdvanceEntryEntry.adContinuesUsed==1,
                    "The release's one-slot ad continuation moves one item without spending coins or increasing the paid-continuation price.");
                currencyEarlierBundle=sessionEntry.AdvanceEntryEntry.coins;
                sessionEntry.AdvanceEntryEntry.lives=0;sessionEntry.AdvanceEntryEntry.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                sessionEntry.PaymentProduct("tidyroom.shopbundle0","ControlledBundle");
                var bundleEntry=TrialPayment();bundleEntry.ProductId="tidyroom.shopbundle0";bundleEntry.TransactionId="test-bundle-order";
                trialRepository.complete(bundleEntry);
                break;
            case 23:
                Assert(!sessionEntry.AdvanceEntryEntry.noAds && !sessionEntry.ContainsInfiniteHearts,"Bundle entitlements wait for receipt acceptance.");
                trialRepository.verified(true);
                break;
            case 24:
                var boosters=sessionEntry.AdvanceEntryEntry.bonuses;
                Assert(sessionEntry.AdvanceEntryEntry.coins==currencyEarlierBundle+2000 && sessionEntry.AdvanceEntryEntry.noAds && sessionEntry.ContainsInfiniteHearts &&
                    boosters.freezer==1 && boosters.hammer==1 && boosters.wand==1 && boosters.brush==1 &&
                    boosters.infiniteLivesEndUtc>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+880,
                    "The original first bundle grants 2000 coins, four single boosters, fifteen infinite-life minutes and no ads.");
                bundleEndMoment=boosters.infiniteLivesEndUtc;
                TapControlEntry("PopUpButtonBig");
                sessionEntry.SendMessage("PresentHome");
                CaptureEntry("unity-bundle-infinite-life",540,960,0);
                var run=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/Root/PlayButtonPrefab");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(run.position));
                Assert(!sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.lives==0 && sessionEntry.AdvanceEntryEntry.lifeWasFree && !sessionEntry.AdvanceEntryEntry.lifeReserved,
                    "Infinite lives permit entry from zero ordinary lives without reserving a life.");
                var deliveredEntry=TrialPayment();deliveredEntry.ProductId="tidyroom.shopbundle0";deliveredEntry.TransactionId="test-bundle-order";
                trialRepository.complete(deliveredEntry);
                break;
            case 25:
                Assert(sessionEntry.AdvanceEntryEntry.bonuses.infiniteLivesEndUtc==bundleEndMoment && sessionEntry.AdvanceEntryEntry.bonuses.freezer==1 &&
                    sessionEntry.AdvanceEntryEntry.coins==currencyEarlierBundle+2000 && sessionEntry.AdvanceEntryEntry.noAds,
                    "Replayed bundle transactions do not repeat currency, boosters or infinite-life duration after changing rooms.");
                Assert(issuesEntry.Count==0,"The advertising and purchase interface checks captured zero errors.");
                FinishEntryEntry(0);break;
        }
    }
    static bool HeardEntry(string sampleEntry,float volumeEntry,float minimumPitch,float maximumPitch)
    {
        return sessionEntry.GetComponents<AudioSource>().Any(originEntryEntry=>originEntryEntry.clip && originEntryEntry.clip.name==sampleEntry &&
            Mathf.Abs(originEntryEntry.volume-volumeEntry)<.002f && originEntryEntry.pitch>=minimumPitch-.002f && originEntryEntry.pitch<=maximumPitch+.002f);
    }
    static void InspectChamberSounds()
    {
        switch(phaseEntryEntry++)
        {
            case 0:
                AssignCycleExtent(540,960);
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(DeviceSpot(678,1546));
                Assert(sessionEntry.AdvanceEntryEntry.basketCounts[0]==1 && HeardEntry("ShooterClickSFX",1f,1.06f,1.16f),
                    "A basket pickup selects the release clip, gain and pitch range.");
                Assert(GameObject.Find("FlyingItem") && !sessionEntry.Tiles[25].PanelEntry.enabled,
                    "A separate flyer replaces the collected board sprite during its flight.");
                waitUntilEntry=EditorApplication.timeSinceStartup+1.05;
                break;
            case 1:
                Assert(HeardEntry("PixelHitSFX",1f,.96f,1.04f),"The basket landing plays its own release sound.");
                var maskEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0/Root/Mouth/MouthMask").GetComponent<SpriteMask>();
                Assert(sawMouthMaskEntry && maskEntry.sprite && maskEntry.frontSortingOrder==200,
                    "Basket entry uses the original mouth mask and its UI sorting range.");
                Assert(!GameObject.Find("FlyingItem"),"The basket flyer is removed after entering the mouth.");
                sessionEntry.EnterStage(2);
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                foreach(var spot in new[]{DeviceSpot(708,1749),DeviceSpot(575,1650),DeviceSpot(920,2318),
                    DeviceSpot(81,1132),DeviceSpot(1074,2107),DeviceSpot(1070,2340)})
                {
                    sessionEntry.TapEntryEntry(spot);
                    if(sessionEntry.AdvanceEntryEntry.tray.Count==4)break;
                }
                Assert(HeardEntry("ShooterClickSFX",.86f,.94f,1.04f),"A tray pickup uses its quieter release mix.");
                Assert(sessionEntry.AdvanceEntryEntry.tray.Count==4 && GameObject.Find("OneSlotLeftToast(Clone)") &&
                    HeardEntry("ShooterMisclickSFX",.97f,.7f,.75f),"Four occupied slots show the release warning and play its low-pitched cue.");
                Assert(GameObject.Find("FlyingItem"),"Tray pickups keep their visual flight active before landing.");
                waitUntilEntry=EditorApplication.timeSinceStartup+1.05;
                break;
            case 2:
                Assert(HeardEntry("PixelHitSFX",.72f,.75f,.81f),"The tray landing plays the lower-pitched impact.");
                Assert(!GameObject.Find("FlyingItem"),"The tray flyer is removed after landing.");
                sessionEntry.EnterStage(1);
                sessionEntry.TapEntryEntry(DeviceSpot(678,1546));
                Assert(GameObject.Find("FlyingItem"),"A new room can start another pickup flight.");
                sessionEntry.EnterStage(2);
                waitUntilEntry=EditorApplication.timeSinceStartup+1.05;
                break;
            case 3:
                Assert(!GameObject.Find("FlyingItem") && sessionEntry.StageOrdinal==2 && sessionEntry.DiscardedTotal==0,
                    "Changing rooms cancels old flights and preserves the new board.");
                sessionEntry.EnterStage(1);
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                var movesEntry=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+File.ReadAllText(Path.Combine(Exit,"first-level-route.json"))+"}").moves;
                foreach(var moveEntry in movesEntry)
                {
                    if(sessionEntry.AdvanceEntryEntry.halfwayShown)break;
                    sessionEntry.TapEntryEntry(DeviceSpot(moveEntry.x,moveEntry.y));
                }
                Assert(sessionEntry.AdvanceEntryEntry.halfwayShown && GameObject.Find("HalfwayToast(Clone)") && sessionEntry.DiscardedTotal<sessionEntry.TileTotal,
                    "Completing half the orders shows the release halfway message before the room ends.");
                var resumedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                sessionEntry.EnterStage(1,resumedEntry);
                waitUntilEntry=EditorApplication.timeSinceStartup+.2;
                break;
            case 4:
                Assert(sessionEntry.AdvanceEntryEntry.halfwayShown && !GameObject.Find("HalfwayToast(Clone)"),
                    "The halfway reminder persists through a save round trip.");
                Assert(issuesEntry.Count==0,"The targeted sound and tray checks recorded zero errors.");
                FinishEntryEntry(0);break;
        }
    }
    static void FinishEntryEntry(int tagEntry)
    {
        Application.logMessageReceived-=LogEntry;EditorApplication.update-=Pulse;SessionState.SetBool(Connection,false);
        if(sessionEntry && sessionEntry.roomCamera)sessionEntry.roomCamera.targetTexture=null;
        if(cycleEntryEntry)cycleEntryEntry.Release();
        foreach(var issue in issuesEntry)CaptureEntryEntry("ERROR "+issue);
        if(inspectChamberSounds)
        {
            int priorEntry=SessionState.GetInt(AudioPersist,-1);
            if(priorEntry==-1)PlayerPrefs.DeleteKey("TidyRoom.Sound");else PlayerPrefs.SetInt("TidyRoom.Sound",priorEntry);
            SessionState.EraseInt(AudioPersist);
        }
        if(sessionEntry && (sessionEntry.saveSlot==CriterionPersist||sessionEntry.saveSlot==PreferencesPersist||sessionEntry.saveSlot==AudioPersist||sessionEntry.saveSlot==AdvertPersist))
        {
            sessionEntry.useSave=false;PlayerPrefs.DeleteKey(sessionEntry.saveSlot);PlayerPrefs.DeleteKey(sessionEntry.saveSlot+".PrivacyAccepted");PlayerPrefs.Save();
        }
        File.WriteAllText(Path.Combine(Exit,SummaryTitle+"-exit.txt"),tagEntry.ToString());
        if(!Application.isBatchMode||Environment.GetCommandLineArgs().Contains("-keepRoomEditor"))
        {
            SessionState.SetBool("TidyRoom.OpenPreview",true);
            EditorApplication.ExitPlaymode();
        }
        else EditorApplication.Exit(tagEntry);
    }
}

}
