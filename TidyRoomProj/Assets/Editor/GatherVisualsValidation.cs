using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
[InitializeOnLoad]
public static partial class GatherVisualsValidation
{
    const string Connection="TidyRoom.PickupEffectsCheck",PersistEntry="TidyRoom.Acceptance.PickupEffects";
    static readonly string Exit=Path.GetFullPath("../Analysis/Validation");
    static readonly bool VictoryEntry=Environment.GetCommandLineArgs().Contains("-checkVictoryEffects");
    static bool Rack=>SessionState.GetBool(Connection+".Tray",false);
    static bool DialogsEntry=>SessionState.GetBool(Connection+".Dialogs",false);
    static bool Lesson=>SessionState.GetBool(Connection+".Tutorial",false);
    static bool Tokens=>SessionState.GetBool(Connection+".Coins",false);
    static bool Welcome=>SessionState.GetBool(Connection+".Intro",false);
    static bool ButtonsEntry=>SessionState.GetBool(Connection+".Buttons",false);
    static bool Identity=>SessionState.GetBool(Connection+".Profile",false);
    static bool Emblem=>SessionState.GetBool(Connection+".Badge",false);
    static bool EmblemDecorations=>SessionState.GetBool(Connection+".BadgeDecorations",false);
    static bool ResponseEntry=>SessionState.GetBool(Connection+".Feedback",false);
    static bool ResponseFacts=>SessionState.GetBool(Connection+".FeedbackDetails",false);
    static bool ResponseWordFacts=>SessionState.GetBool(Connection+".FeedbackWordDetails",false);
    static string SummaryTitle=>RackArrivalInspect?"tray-landing":ContainerConnectionInspect?"basket-flow-integration":ContainerSequenceInspect?"basket-completion":SoundEventsInspect?"failure-audio-events":SharedPanelsInspect?"shared-view-helpers":PanelCriteriaInspect?"view-rules":ClockPanelInspect?"timer-view":PanelUtilitiesInspect?"view-helpers":NoAdvertsPromotionInspect?"noads-campaign":RackDisplayInspect?"tray-unlock-preview":HandoverInspection?"delivery-review":ReleaseSettingsInspect?"config-unlocks":CycleSettingsInspect?"config-loop":SettingsStandardsInspect?"config-structured-defaults":ClueSettingsInspect?"config-hints":GameplaySettingsInspect?"config-gameplay-consumers":SettingsPrizeCheckpoint?"config-reward-snapshot":OnlineSettingsInspect?"remote-config":PopupMovement?"dialog-presentation":PortraitFill?"avatar-backfill":CheckpointLoss?"snapshot-session-failure":Checkpoint?"server-snapshot":VictoryHeading?"curved-titles":VictoryGradient?"win-text-gradients":VictoryPrize?"win-reward-presentation":ResponseJolt?"feedback-shake":IdentityTitleDisplay?"profile-name-display":IdentityRevision?"profile-editing":ResponseWordFacts?"feedback-word-details":ResponseFacts?"feedback-details":ResponseEntry?"item-and-fire-feedback":EmblemDecorations?"badge-decorations":Emblem?"progress-badge":Identity?"profile-hand":ButtonsEntry?"button-feedback":Welcome?"win-intro":Tokens?"coin-collection":Lesson?"tutorial-hands":DialogsEntry?"dialog-effects":Rack?"tray-flight":VictoryEntry?"victory-effects":"pickup-effects";
    static readonly List<string> issuesEntry=new List<string>(),summaryEntryEntry=new List<string>();
    [Serializable] sealed class RouteEntry {public MoveEntry[] moves;}
    [Serializable] sealed class MoveEntry {public int x,y,index;}
    static ChamberSession sessionEntry;
    static int phaseEntryEntry;
    static double startedEntry,waitEntry;
    static bool sawTrailEntry,sawElement,sawBurstEntry,sawBounceEntry;
    static Vector3 containerLocation,containerSize;
    static RenderTexture cycleEntryEntry;
    static GatherVisualsValidation()
    {
        if(SessionState.GetBool(Connection,false))EditorApplication.update+=Pulse;
        if(SessionState.GetBool(Connection+".Review",false))EditorApplication.delayCall+=RestoreInspection;
    }
    static void RestoreInspection()
    {
        if(!SessionState.GetBool(Connection+".Review",false))return;
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=RestoreInspection;return;}
        SessionState.EraseBool(Connection+".Review");
        ChamberAuthoringCondition.EnterRegardingInspection();
    }
    [MenuItem("Tidy Room/Verify Pickup Effects")]
    public static void RunEntryEntry()
    {
        if(VictoryEntry || DialogsEntry || Tokens || Welcome || VictoryPrize)
        {
            var surfaceEntryEntry=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/PickupMaterials/LevelWinConfettiMaterial.mat");
            var shaderEntry=Shader.Find("Sprites/Default");
            if(!surfaceEntryEntry || !shaderEntry)throw new InvalidOperationException("Missing victory material or built-in sprite shader.");
            surfaceEntryEntry.shader=shaderEntry;EditorUtility.SetDirty(surfaceEntryEntry);AssetDatabase.SaveAssetIfDirty(surfaceEntryEntry);
        }
        OrderlyChamberWorkspace.EnterScene();
        var destinationEntryEntry=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
        destinationEntryEntry.useSave=true;destinationEntryEntry.saveSlot=PersistEntry;
        var seedEntry=new ChamberAdvance{level=1,seconds=180};
        if(CycleSettingsInspect)SeedCycleSettings(seedEntry);
        if(Rack){seedEntry.level=2;seedEntry.pinchLearned=true;}
        if(Identity){seedEntry.level=3;seedEntry.atHome=true;}
        if(IdentityRevision){seedEntry.level=3;seedEntry.atHome=true;seedEntry.username="PlayerA";seedEntry.avatar="Witch";seedEntry.profileTutorialShown=true;}
        if(Emblem)
        {
            var stageEntry=ChamberDirectory.StageEntry(1);
            seedEntry.started=true;seedEntry.basketOrders=new[]{0,2};seedEntry.basketCounts=new[]{0,0};seedEntry.nextOrder=3;
            seedEntry.removed=Enumerable.Range(0,stageEntry.Items.Length).Where(offsetEntry=>stageEntry.Items[offsetEntry].Id.StartsWith("104-",StringComparison.Ordinal)).ToList();
        }
        if(VictoryPrize)seedEntry.level=4;
        if(VictoryEntry || DialogsEntry || Tokens || Welcome || VictoryPrize)
        {
            var stageEntry=ChamberDirectory.StageEntry(seedEntry.level);
            seedEntry.started=true;seedEntry.basketOrders=new[]{-1,-1};seedEntry.nextOrder=stageEntry.Orders.Length;
            seedEntry.removed=Enumerable.Range(0,stageEntry.Items.Length).ToList();
        }
        PlayerPrefs.SetString(PersistEntry,JsonUtility.ToJson(seedEntry));
        PlayerPrefs.SetInt(PersistEntry+".PrivacyAccepted",1);PlayerPrefs.Save();
        SessionState.SetBool(Connection,true);
        EditorApplication.update-=Pulse;EditorApplication.update+=Pulse;
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Tidy Room/Verify Pickup Effects",true)]
    [MenuItem("Tidy Room/Verify Tray Flight",true)]
    [MenuItem("Tidy Room/Verify Dialog Effects",true)]
    [MenuItem("Tidy Room/Verify Tutorial Hands",true)]
    [MenuItem("Tidy Room/Verify Coin Collection",true)]
    [MenuItem("Tidy Room/Verify Win Intro",true)]
    [MenuItem("Tidy Room/Verify Button Feedback",true)]
    [MenuItem("Tidy Room/Verify Profile Hand",true)]
    [MenuItem("Tidy Room/Verify Progress Badge",true)]
    [MenuItem("Tidy Room/Verify Badge Decorations",true)]
    [MenuItem("Tidy Room/Verify Item And Fire Feedback",true)]
    static bool AllowRun()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Tidy Room/Verify Tray Flight")]
    static void RunRack(){SessionState.SetBool(Connection+".Tray",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Dialog Effects")]
    static void RunDialogsEntry(){SessionState.SetBool(Connection+".Dialogs",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Tutorial Hands")]
    static void RunLesson(){SessionState.SetBool(Connection+".Tutorial",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Coin Collection")]
    static void RunTokens(){SessionState.SetBool(Connection+".Coins",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Win Intro")]
    static void RunWelcome(){SessionState.SetBool(Connection+".Intro",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Button Feedback")]
    static void RunButtonsEntry(){SessionState.SetBool(Connection+".Buttons",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Profile Hand")]
    static void RunIdentity(){SessionState.SetBool(Connection+".Profile",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Progress Badge")]
    static void RunEmblem(){SessionState.SetBool(Connection+".Badge",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Badge Decorations")]
    static void RunEmblemDecorations(){SessionState.SetBool(Connection+".BadgeDecorations",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Item And Fire Feedback")]
    static void RunResponse(){SessionState.SetBool(Connection+".Feedback",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Feedback Details")]
    static void RunResponseFacts(){SessionState.SetBool(Connection+".FeedbackDetails",true);RunResponse();}
    [MenuItem("Tidy Room/Verify Word Decoration Sizing")]
    static void RunWordFacts(){SessionState.SetBool(Connection+".FeedbackWordDetails",true);RunResponseFacts();}
    static void LogEntry(string notification,string stackEntry,LogType kindEntryEntry)
    {if(kindEntryEntry==LogType.Error || kindEntryEntry==LogType.Exception || kindEntryEntry==LogType.Assert)issuesEntry.Add(notification+"\n"+stackEntry);}
    static void Assert(bool conditionEntry,string notification)
    {if(!conditionEntry)throw new InvalidOperationException(notification);summaryEntryEntry.Add(notification);}
    static void CaptureEntry(string titleEntry)
    {
        sessionEntry.roomCamera.Render();
        var oldEntry=RenderTexture.active;RenderTexture.active=cycleEntryEntry;
        var picture=new Texture2D(cycleEntryEntry.width,cycleEntryEntry.height,TextureFormat.RGB24,false);
        picture.ReadPixels(new Rect(0,0,cycleEntryEntry.width,cycleEntryEntry.height),0,0);picture.Apply();
        File.WriteAllBytes(Path.Combine(Exit,titleEntry+".png"),picture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(picture);RenderTexture.active=oldEntry;
    }
    static bool WatchEffectEntry(string titleEntry)
    {
        var effectEntry=GameObject.Find(titleEntry);
        return effectEntry && effectEntry.GetComponentsInChildren<ParticleSystem>().Any(systemEntry=>systemEntry.particleCount>0);
    }
    static void Pulse()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(!sessionEntry)
            {
                sessionEntry=UnityEngine.Object.FindFirstObjectByType<ChamberSession>();
                if(!sessionEntry || !sessionEntry.Prepared){sessionEntry=null;return;}
                startedEntry=EditorApplication.timeSinceStartup;
                Application.logMessageReceived+=LogEntry;
                cycleEntryEntry=new RenderTexture(540,960,24);cycleEntryEntry.Create();
                sessionEntry.roomCamera.targetTexture=cycleEntryEntry;sessionEntry.roomCamera.aspect=540f/960;
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                var containerEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0");
                containerLocation=containerEntry.localPosition;containerSize=containerEntry.localScale;
            }
            if(EditorApplication.timeSinceStartup-startedEntry>45)throw new TimeoutException("Pickup effects step "+phaseEntryEntry);
            if(StageChartInspect){PulseStageChart();return;}
            if(RackArrivalInspect){PulseRackArrival();return;}
            if(ContainerConnectionInspect){PulseContainerConnection();return;}
            if(ContainerSequenceInspect){PulseContainerSequence();return;}
            if(SoundEventsInspect){PulseSoundEvents();return;}
            if(SharedPanelsInspect){PulseSharedPanels();return;}
            if(PanelCriteriaInspect){PulsePanelCriteria();return;}
            if(ClockPanelInspect){PulseClockPanel();return;}
            if(PanelUtilitiesInspect){PulsePanelUtilities();return;}
            if(Rack){PulseRack();return;}
            if(HandoverInspection){PulseHandoverInspection();return;}
            if(DialogsEntry){PulseDialogs();return;}
            if(Lesson){PulseLesson();return;}
            if(Tokens){PulseTokens();return;}
            if(Welcome){PulseWelcome();return;}
            if(ButtonsEntry){PulseButtons();return;}
            if(Identity){PulseIdentity();return;}
            if(IdentityRevision){PulseIdentityRevision();return;}
            if(ResponseJolt){PulseResponseJolt();return;}
            if(VictoryPrize){PulseVictoryPrize();return;}
            if(Checkpoint){PulseCheckpoint();return;}
            if(PopupMovement){PulsePopupMovement();return;}
            if(Emblem){PulseEmblem();return;}
            if(EmblemDecorations){PulseEmblemDecorations();return;}
            if(ResponseEntry){PulseResponse();return;}
            if(VictoryEntry){PulseVictory();return;}
            if(!sawTrailEntry && WatchEffectEntry("ItemFlyTrail")){sawTrailEntry=true;CaptureEntry("unity-pickup-flight-trail");}
            if(!sawElement && WatchEffectEntry("ItemFlyEnterStars")){sawElement=true;CaptureEntry("unity-pickup-entry-stars");}
            if(!sawBurstEntry && WatchEffectEntry("BasketCompleteBurst")){sawBurstEntry=true;CaptureEntry("unity-basket-complete-burst");}
            var presentContainer=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0");
            sawBounceEntry|=(presentContainer.localScale-containerSize).sqrMagnitude>.0001f;
            if(EditorApplication.timeSinceStartup<waitEntry)return;
            switch(phaseEntryEntry++)
            {
                case 0:
                    int systemsEntry=0;
                    foreach(string titleEntry in new[]{"BasketCompleteBurst","ItemFlyTrail","ItemFlyEnterStars","UIHitParticles"})
                    {
                        var templateEntry=Resources.Load<GameObject>("Views/"+titleEntry);
                        systemsEntry+=templateEntry.GetComponentsInChildren<ParticleSystem>(true).Length;
                        foreach(var rendererEntry in templateEntry.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        {
                            var surfaceEntryEntry=rendererEntry.sharedMaterial;
                            Assert(surfaceEntryEntry && surfaceEntryEntry.shader && surfaceEntryEntry.shader.isSupported,
                                titleEntry+" has a supported original built-in particle shader.");
                            var sheetEntry=rendererEntry.GetComponent<ParticleSystem>().textureSheetAnimation;
                            Assert(surfaceEntryEntry.mainTexture || sheetEntry.enabled && sheetEntry.spriteCount>0 && sheetEntry.GetSprite(0),
                                titleEntry+" resolves its original material texture or sprite-sheet texture.");
                        }
                    }
                    Assert(systemsEntry==8,"All eight original pickup particle systems are editable and loadable.");
                    sessionEntry.TapEntryEntry(new Vector2(678*540f/1440,960-1546*960f/2560));
                    Assert(sessionEntry.AdvanceEntryEntry.basketCounts[0]==1,"The representative real tap starts the normal basket pickup.");
                    var createdTrailEntry=GameObject.Find("ItemFlyTrail");
                    var createdFlyerEntry=GameObject.Find("FlyingItem");
                    Assert(createdTrailEntry && createdFlyerEntry && createdTrailEntry.transform.parent==sessionEntry.levelView &&
                        (createdTrailEntry.transform.position-createdFlyerEntry.transform.position).sqrMagnitude<.0001f &&
                        Mathf.Approximately(createdTrailEntry.transform.lossyScale.x,.6f),
                        "The independent trail follows the flyer at the native constant world scale of 0.6.");
                    waitEntry=EditorApplication.timeSinceStartup+.15;
                    break;
                case 1:
                    if(!sawTrailEntry && GameObject.Find("FlyingItem")){phaseEntryEntry--;return;}
                    Assert(sawTrailEntry,"The moving pickup flight emits its original distance-based trail.");
                    waitEntry=EditorApplication.timeSinceStartup+1;
                    break;
                case 2:
                    Assert(sawElement,"A basket landing emits the original entry stars.");
                    Assert(sawBounceEntry && (presentContainer.localScale-containerSize).sqrMagnitude<.000001f &&
                        (presentContainer.localPosition-containerLocation).sqrMagnitude<.000001f,
                        "The native basket landing response animates and returns to its exact resting pose.");
                    sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                    int demand=sessionEntry.AdvanceEntryEntry.basketOrders[0];
                    var routeEntryEntry=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+File.ReadAllText(Path.Combine(Exit,"first-level-route.json"))+"}").moves;
                    foreach(var moveEntry in routeEntryEntry)
                    {
                        if(sessionEntry.AdvanceEntryEntry.basketOrders[0]!=demand)break;
                        if(sessionEntry.Tiles[moveEntry.index].Removed)continue;
                        sessionEntry.TapEntryEntry(new Vector2(moveEntry.x*540f/1440,960-moveEntry.y*960f/2560));
                    }
                    Assert(sessionEntry.AdvanceEntryEntry.basketOrders[0]!=demand,"Representative taps complete one basket for its burst trigger.");
                    waitEntry=EditorApplication.timeSinceStartup+1;
                    break;
                case 3:
                    Assert(sawBurstEntry,"The last item landing emits the original basket-completion burst.");
                    sessionEntry.EnterStage(2);
                    waitEntry=EditorApplication.timeSinceStartup+.15;
                    break;
                case 4:
                    Assert(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,
                        "Changing rooms removes old particle systems and detached trail tails.");
                    Assert((presentContainer.localScale-containerSize).sqrMagnitude<.000001f &&
                        (presentContainer.localPosition-containerLocation).sqrMagnitude<.000001f,
                        "Repeated landings and changing rooms leave no basket-scale or position drift.");
                    Assert(issuesEntry.Count==0,"The particle assets and representative runtime paths captured zero errors.");
                    FinishEntryEntry(0);break;
            }
        }
        catch(Exception fault){summaryEntryEntry.Add(fault.ToString());FinishEntryEntry(1);}
    }
    static void PulseRack()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(sessionEntry.StageOrdinal==2,"The tray check starts in an isolated representative second room.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                bool collectedEntry=false;
                foreach(var spot in new[]{new Vector2(708,1749),new Vector2(575,1650),new Vector2(920,2318),new Vector2(81,1132),new Vector2(1074,2107),new Vector2(1070,2340)})
                {
                    int earlier=sessionEntry.AdvanceEntryEntry.tray.Count;
                    int trailsEntry=UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>(FindObjectsSortMode.None).Count(groupEntryEntry=>groupEntryEntry.name=="ItemFlyTrail");
                    sessionEntry.TapEntryEntry(new Vector2(spot.x*540/1440,960-spot.y*960/2560));
                    if(sessionEntry.AdvanceEntryEntry.tray.Count==earlier)continue;
                    Assert(UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>(FindObjectsSortMode.None).Count(groupEntryEntry=>groupEntryEntry.name=="ItemFlyTrail")==trailsEntry,
                        "A real tray pickup does not create the basket-only star trail.");
                    collectedEntry=true;break;
                }
                Assert(collectedEntry,"A representative release touch collects an item into the tray.");
                waitEntry=EditorApplication.timeSinceStartup+.3;
                break;
            case 1:
                Assert(GameObject.Find("FlyingItem"),"The tray item retains its punch and flight before landing.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                CaptureEntry("unity-tray-flight");
                waitEntry=EditorApplication.timeSinceStartup+1;
                break;
            case 2:
                Assert(!GameObject.Find("FlyingItem") && sessionEntry.AdvanceEntryEntry.tray.Count>0,
                    "The tray flight retires and leaves the deposited item visible in the normal HUD.");
                sessionEntry.EnterStage(1);
                waitEntry=EditorApplication.timeSinceStartup+.2;
                break;
            case 3:
                Assert(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0 && issuesEntry.Count==0,
                    "The representative tray path and subsequent room change capture zero errors and leave no particles.");
                FinishEntryEntry(0);break;
        }
    }
    static void PulseVictory()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(sessionEntry.Popup=="LevelWinDialog","A completed isolated room opens its actual victory dialog.");
                var systemsEntry=GameObject.Find("LevelWinDialog").GetComponentsInChildren<ParticleSystem>(true);
                Assert(systemsEntry.Count(systemEntry=>systemEntry.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal))==2,"Both original left and right confetti systems exist in the editable victory prefab.");
                foreach(var systemEntry in systemsEntry.Where(systemEntry=>systemEntry.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal)))
                {
                    var rendererEntry=systemEntry.GetComponent<ParticleSystemRenderer>();
                    Assert(rendererEntry.sharedMaterial && rendererEntry.sharedMaterial.shader.name=="Sprites/Default" && rendererEntry.sharedMaterial.shader.isSupported,
                        "Victory confetti uses the built-in pipeline material adapter without a missing URP shader.");
                }
                break;
            case 1:
                var enabledEntry=GameObject.Find("LevelWinDialog").GetComponentsInChildren<ParticleSystem>();
                if(enabledEntry.Count(systemEntry=>systemEntry.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal) && systemEntry.particleCount>0)!=2){phaseEntryEntry--;return;}
                Assert(true,"The actual reward reveal starts both original confetti emitters.");
                waitEntry=EditorApplication.timeSinceStartup+1.5;
                break;
            case 2:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                CaptureEntry("unity-victory-confetti");
                var controlEntry=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
                waitEntry=EditorApplication.timeSinceStartup+.2;
                break;
            case 3:
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==2 && UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,
                    "Claiming the reward destroys its confetti and returns to the next-room home.");
                Assert(issuesEntry.Count==0,"The victory effect path captured zero errors.");
                FinishEntryEntry(0);break;
        }
    }
    static GameObject prizeDisplay;
    static void PulseResponse()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                if(ResponseWordFacts){CursorElement("ShowItemFeedback",Vector3.zero,0);phaseEntryEntry=3;waitEntry=EditorApplication.timeSinceStartup+.35;break;}
                if(ResponseFacts)
                {
                    sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));CursorElement("ShowFireFeedback",Vector3.zero);
                    Assert(GameObject.Find("OnFireFeedback").GetComponentsInChildren<SpriteRenderer>().Count(imageEntry=>imageEntry.name=="FireEmber")==16,"The original sixteen independently timed embers are created without replaying chain rules.");
                    waitEntry=EditorApplication.timeSinceStartup+.3;break;
                }
                var fireEntry=new ChamberFireChain();
                Assert(!fireEntry.PickEntry(0,true) && !fireEntry.PickEntry(.5f,true) && fireEntry.PickEntry(1,true),"Three matches at the exact half-second boundary trigger the native chain.");
                Assert(!fireEntry.PickEntry(1.5001f,true) && !fireEntry.PickEntry(1.6f,false) && !fireEntry.PickEntry(1.7f,true) && !fireEntry.PickEntry(1.8f,true) && fireEntry.PickEntry(1.9f,true),"A longer gap or successful nonmatch resets the chain.");
                Assert(!fireEntry.PickEntry(2,true) && !fireEntry.PickEntry(2.1f,true) && fireEntry.PickEntry(2.2f,true),"Continued matches emit at each third chain step.");
                var objectEntry=new ChamberObjectResponseRules();objectEntry.Pulse(20);
                Assert(objectEntry.PickEntry(0,true,true,false,0)==-1,"Initial idle time alone cannot trigger feedback before the first pickup.");
                objectEntry.Pulse(7);Assert(objectEntry.PickEntry(7,true,true,false,0)==0,"A hint-free match after seven seconds of idle triggers item feedback.");
                objectEntry.RackShrunk();Assert(objectEntry.PickEntry(26.999f,true,true,false,0)==-1,"Tray shrink does not bypass the original twenty-second cooldown.");
                objectEntry.RackShrunk();Assert(objectEntry.PickEntry(27,true,true,false,0)==1,"The exact cooldown boundary allows feedback and excludes the last selection.");
                objectEntry.RackShrunk();Assert(objectEntry.PickEntry(50,true,true,true,0)==-1,"OnFire takes priority over simultaneous item feedback.");
                objectEntry=new ChamberObjectResponseRules();objectEntry.PickEntry(0,true,true,false,0);objectEntry.Pulse(7);
                Assert(objectEntry.PickEntry(7,true,false,false,0)==-1,"An active or newly shown hint suppresses idle encouragement.");
                Assert(ChamberObjectResponseRules.ChartChoice(0,0,8)==1 && ChamberObjectResponseRules.ChartChoice(6,7,8)==6 &&
                    ChamberObjectResponseRules.ChartChoice(2,3,8)==2 && ChamberObjectResponseRules.ChartChoice(3,3,8)==4,
                    "First, last and interior skip-last boundaries exclude immediate repetition without scanning each word.");
                var routeEntryEntry=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+File.ReadAllText(Path.Combine(Exit,"first-level-route.json"))+"}").moves;
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                foreach(var moveEntry in routeEntryEntry.Take(3))sessionEntry.TapEntryEntry(new Vector2(moveEntry.x*540f/1440,960-moveEntry.y*960f/2560));
                var baseEntry=GameObject.Find("OnFireFeedback");
                Assert(sessionEntry.DiscardedTotal==3 && baseEntry && baseEntry.GetComponentsInChildren<TMPro.TMP_Text>().Length==2,"Three representative real pickup taps create one original face/glow text pair through normal gameplay.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                CaptureEntry("unity-native-on-fire");
                var effectEntry=GameObject.Find("OnFireFeedback");
                Assert(effectEntry && effectEntry.transform.IsChildOf(sessionEntry.levelView.Find("UI/Room/Content")),"World-space feedback follows the room hierarchy rather than covering the HUD.");
                foreach(var copyEntry in effectEntry.GetComponentsInChildren<TMPro.TMP_Text>())
                    Assert(copyEntry.fontSharedMaterial.mainTexture && copyEntry.fontSharedMaterial.shader.name=="Tidy Room/On Fire Text" && !ShaderUtil.ShaderHasError(copyEntry.fontSharedMaterial.shader),"The native fire shader compiles and binds the current editable font atlas.");
                if(ResponseFacts)Assert(effectEntry.GetComponentsInChildren<SpriteRenderer>().Any(imageEntry=>imageEntry.name=="FlameTongue") && effectEntry.GetComponentsInChildren<SpriteRenderer>().Any(imageEntry=>imageEntry.name=="FeedbackFlash"),"Timed native flame tongues and the impact flash display with the face and glow layers.");
                waitEntry=EditorApplication.timeSinceStartup+1.5;break;
            case 2:
                Assert(!GameObject.Find("OnFireFeedback"),"The chain presentation retires both text layers and owned material instances.");
                CursorElement("ShowItemFeedback",Vector3.zero,0);
                waitEntry=EditorApplication.timeSinceStartup+.35;break;
            case 3:
                CaptureEntry("unity-native-item-word");
                Assert(GameObject.Find("ItemWordFeedback") && GameObject.Find("ItemWordFeedback").GetComponentsInChildren<TMPro.TMP_Text>().Length==1,"The original localized item word and style display in the common feedback preview.");
                if(ResponseFacts)
                {
                    var renderersEntry=GameObject.Find("ItemWordFeedback").GetComponentsInChildren<SpriteRenderer>();
                    Assert(renderersEntry.Count(imageEntry=>imageEntry.name=="FeedbackStar")==6 && renderersEntry.Any(imageEntry=>imageEntry.name=="FeedbackFlash"),"The original six stars and glow decorate the localized word.");
                    Assert(GameObject.Find("ItemWordFeedback").GetComponentsInChildren<ParticleSystem>().Any(systemEntry=>systemEntry.particleCount>0),"The original editable reward-hit particle prefab emits through the word entry.");
                }
                if(ResponseWordFacts){sessionEntry.EnterStage(2);phaseEntryEntry=7;waitEntry=EditorApplication.timeSinceStartup+.1;break;}
                waitEntry=EditorApplication.timeSinceStartup+.85;break;
            case 4:
                Assert(!GameObject.Find("ItemWordFeedback"),"The item word completes its native pop/fade lifetime.");
                CursorElement("ShowItemFeedback",Vector3.zero,6);
                waitEntry=EditorApplication.timeSinceStartup+.25;break;
            case 5:
                CaptureEntry("unity-native-thumbs-up");
                Assert(GameObject.Find("ThumbsUpFeedback"),"The original thumbs-up texture displays through the same item-feedback entry.");
                if(ResponseFacts)Assert(GameObject.Find("ThumbDetails") && GameObject.Find("ThumbDetails").GetComponentsInChildren<SpriteRenderer>().Count(imageEntry=>imageEntry.name=="ThumbConfetti")==16,"The thumbs-up impact emits sixteen native confetti pieces and the shared decorations.");
                CursorElement("ShowItemFeedback",Vector3.right,7);
                waitEntry=EditorApplication.timeSinceStartup+.35;break;
            case 6:
                CaptureEntry("unity-native-clap");
                Assert(GameObject.Find("ClapFeedback"),"The original clap texture displays through the common feedback entry.");
                if(ResponseFacts)Assert(GameObject.Find("ClapFeedback").GetComponentsInChildren<SpriteRenderer>().Count(imageEntry=>imageEntry.name=="ClapSoundLines")==2,"The first of three native clap compressions emits the original mirrored sound lines.");
                sessionEntry.EnterStage(2);waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 7:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberResponsePanel>() && issuesEntry.Count==0,"Changing rooms clears active words, emojis and owned fire materials without runtime errors.");
                summaryEntryEntry.Add(ResponseWordFacts?"Scope: only the corrected word-star radius .6 and size .5; other presentation and policy checks reused.":ResponseFacts?"Scope: only changed presentation details, one preview per family; prior chain policies, level routes and APK evidence reused.":"Scope: native policy boundary checks, three normal pickup taps for OnFire, one preview per item presentation family. No full level replay, production service or APK rebuild.");
                FinishEntryEntry(0);break;
        }
    }
    static void PulseEmblemDecorations()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                CursorElement("BurstBadgeEffects",sessionEntry.levelView);
                var baseEntry=GameObject.Find("BadgeMilestoneEffects");
                Assert(baseEntry && baseEntry.transform.childCount==6,"One isolated native milestone callback creates exactly five stars and one flash.");
                foreach(Transform descendant in baseEntry.transform)
                {
                    var rendererEntry=descendant.GetComponent<SpriteRenderer>();
                    Assert(rendererEntry.sprite && rendererEntry.sharedMaterial && rendererEntry.sharedMaterial.shader.isSupported && rendererEntry.sharedMaterial.shader.name=="Tidy Room/Feedback Additive",
                        "The original feedback sprite and additive material resolve: "+descendant.name);
                    if(descendant.name=="MilestoneStar")
                    {
                        float radiusEntry=descendant.localPosition.magnitude;
                        Assert(radiusEntry>=.37f*.7f-.0001f && radiusEntry<=.3701f,"The original star ring respects radius .37 and inner fraction .7.");
                        Assert(rendererEntry.sortingOrder==407 && ((Vector4)rendererEntry.color-new Vector4(1,.9f,.55f,1)).sqrMagnitude<.000001f,"Stars retain the native warm color and layer order.");
                    }
                    else Assert(rendererEntry.sortingOrder==399,"The native flash renders behind the badge layer.");
                }
                waitEntry=EditorApplication.timeSinceStartup+.28;break;
            case 1:
                Assert(GameObject.Find("BadgeMilestoneEffects").GetComponentsInChildren<SpriteRenderer>().Any(rendererEntry=>rendererEntry.enabled && rendererEntry.transform.localScale.sqrMagnitude>.001f),"The native scale and fade sequence produces visible decorative sprites.");
                CaptureEntry("unity-native-badge-decorations");
                waitEntry=EditorApplication.timeSinceStartup+.8;break;
            case 2:
                Assert(!GameObject.Find("BadgeMilestoneEffects"),"The decorative callback retires every star and flash instance.");
                CursorElement("BurstBadgeEffects",sessionEntry.levelView);sessionEntry.EnterStage(2);
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 3:
                Assert(!GameObject.Find("BadgeMilestoneEffects") && issuesEntry.Count==0,"Changing rooms during a burst clears the detached group without runtime errors.");
                summaryEntryEntry.Add("Scope: isolated decorative callback only; the previously passed progress policy and full level routes were not replayed.");
                FinishEntryEntry(0);break;
        }
    }
    static ChamberAdvanceEmblem checkedEmblem;
    static void PulseEmblem()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var stageEntry=new ChamberStage{Orders=new[]{new StageDemand{Count=4},new StageDemand{Count=4}}};
                var advance=new ChamberAdvance{nextOrder=1,basketOrders=new[]{0,-1},basketCounts=new[]{2,0}};
                Assert(Mathf.Approximately(ChamberResponseAdvance.DeliveredEntry(stageEntry,advance),.25f),"Progress counts delivered order units and undispatched orders, rather than removed board pieces.");
                advance.removed.Add(0);advance.tray.Add(0);
                Assert(Mathf.Approximately(ChamberResponseAdvance.DeliveredEntry(stageEntry,advance),.25f),"An extra item held in the tray does not increase delivered-order progress.");
                var rulesEntry=new ChamberResponseMilestones(.24f);
                Assert(rulesEntry.AdvanceEntry(.25f,out var usingEntry,out var toward) && usingEntry==0 && toward==.25f,"Crossing the first native threshold emits 25 percent.");
                Assert(!rulesEntry.AdvanceEntry(.25f,out usingEntry,out toward),"Repeated landings at the same threshold do not replay the badge.");
                Assert(rulesEntry.AdvanceEntry(.9f,out usingEntry,out toward) && usingEntry==.25f && toward==.9f,"A progress jump selects the latest crossed native milestone, including 90 percent.");
                Assert(!rulesEntry.AdvanceEntry(1,out usingEntry,out toward),"Completing the room suppresses a redundant progress badge.");
                rulesEntry=new ChamberResponseMilestones(.5f);
                Assert(!rulesEntry.AdvanceEntry(.5f,out usingEntry,out toward) && rulesEntry.AdvanceEntry(.75f,out usingEntry,out toward) && usingEntry==.5f,"Resuming a partial room skips thresholds already reached.");
                Assert(Mathf.Abs(sessionEntry.DemandAdvance-6f/26)<.00001f && !UnityEngine.Object.FindFirstObjectByType<ChamberAdvanceEmblem>(),"The coherent isolated seed has one completed six-unit order and no unsolicited badge.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(new Vector2(678*540f/1440,960-1546*960f/2560));
                Assert(Mathf.Abs(sessionEntry.DemandAdvance-7f/26)<.00001f && !UnityEngine.Object.FindFirstObjectByType<ChamberAdvanceEmblem>(),"One real pickup crosses 25 percent without showing the badge before its landing.");
                waitEntry=EditorApplication.timeSinceStartup+.9;break;
            case 1:
                checkedEmblem=UnityEngine.Object.FindFirstObjectByType<ChamberAdvanceEmblem>();
                Assert(checkedEmblem && checkedEmblem._frame && checkedEmblem._fill && checkedEmblem._percentText && checkedEmblem._percentShadow && checkedEmblem._percentGlow && checkedEmblem._captionText && checkedEmblem._captionShadow,
                    "The actual landing starts the editable badge with all original frame, fill and text bindings.");
                Assert(checkedEmblem._fill.sharedMaterial.shader.name=="Tidy Room/Progress Ring" && checkedEmblem._fill.sharedMaterial.shader.isSupported,
                    "The badge resolves its original material through the radial-fill shader adapter.");
                waitEntry=EditorApplication.timeSinceStartup+1;break;
            case 2:
                Assert(Mathf.Approximately(checkedEmblem.DisplayedAdvance,.25f) && checkedEmblem._percentText.caption=="25%","The native slide and fill sequence settles at the crossed 25 percent milestone.");
                var blockEntry=new MaterialPropertyBlock();checkedEmblem._fill.GetPropertyBlock(blockEntry);
                Assert(Mathf.Abs(blockEntry.GetFloat("_Fill")-(.25f-26f/360))<.00001f && checkedEmblem._cap.enabled && checkedEmblem._startCap.enabled,
                    "The radial arc retains the original two 13-degree cap trims and visible cap ends.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));CaptureEntry("unity-native-progress-badge");
                CursorElement("UpdateBadge");
                Assert(checkedEmblem==UnityEngine.Object.FindFirstObjectByType<ChamberAdvanceEmblem>(),"A repeated landing notification does not duplicate or restart the active badge.");
                waitEntry=EditorApplication.timeSinceStartup+1.8;break;
            case 3:
                Assert(checkedEmblem && !checkedEmblem.gameObject.activeInHierarchy,"The native hold and slide-out retire the badge.");
                var savedEntry=sessionEntry.AdvanceEntryEntry;sessionEntry.EnterStage(1,savedEntry);
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberAdvanceEmblem>() && Mathf.Abs(sessionEntry.DemandAdvance-7f/26)<.00001f,"Reopening the same isolated progress preserves its metric and leaves no old badge or replay.");
                Assert(issuesEntry.Count==0,"The grouped policy, actual pickup, landing, fill, duplicate and re-entry check captured zero errors.");
                summaryEntryEntry.Add("Scope: coherent six-unit completed-order seed plus one real pickup. Milestone metadata is independently hash-verified; no full-level replay. The remaining decorative milestone flash/stars and other feedback features are documented separately.");
                FinishEntryEntry(0);break;
        }
    }
    static void PulseIdentity()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var walkthrough=GameObject.Find("Profile Tutorial");
                Assert(sessionEntry.CheckHome && walkthrough && walkthrough.GetComponentsInChildren<ChamberLessonPointer>().Length==1,"The actual third-room profile guide binds the already-verified native tap-hand animation.");
                waitEntry=EditorApplication.timeSinceStartup+.8;break;
            case 1:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                CaptureEntry("unity-native-profile-hand");
                var homeEntry=GameObject.Find("HomeScenePrefab(Clone)").transform;
                var spot=sessionEntry.roomCamera.WorldToScreenPoint(homeEntry.Find("UI/Pages/Root/HomePage/TopUI/ProfileAvatarButton").position);
                sessionEntry.TapEntryEntry(spot);
                Assert(sessionEntry.Popup=="EnterNamePopUp" && !GameObject.Find("Profile Tutorial"),"One actual avatar tap retires the guide and opens the original name-entry dialog.");
                Assert(issuesEntry.Count==0,"The incremental profile-guide binding check captured zero errors; no repeated hand-cycle or service test.");
                FinishEntryEntry(0);break;
        }
    }
    static ChamberControlResponse checkedControl;
    static Vector3 restingControl;
    static Vector2 controlSpot;
    static void CursorElement(string titleEntry,params object[] argsEntry)
    {typeof(ChamberSession).GetMethod(titleEntry,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(sessionEntry,argsEntry);}
    static void PulseButtons()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                int totalEntry=0;
                var durationsEntry=new HashSet<float>();
                foreach(string routeEntry in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/Views"}).Select(AssetDatabase.GUIDToAssetPath))
                    foreach(var responseEntry in AssetDatabase.LoadAssetAtPath<GameObject>(routeEntry).GetComponentsInChildren<ChamberControlResponse>(true))
                    {
                        Assert(responseEntry.buttonRoot && responseEntry.hitTransform && responseEntry.hitSize.x>0 && responseEntry.hitSize.y>0,"Original button root and hit geometry resolve: "+routeEntry+"/"+responseEntry.name);
                        Assert(Mathf.Approximately(responseEntry.scaleDown,.95f),"The original button scale multiplier remains 0.95.");
                        totalEntry++;durationsEntry.Add(responseEntry.duration);
                    }
                Assert(totalEntry==139 && durationsEntry.SetEquals(new[]{.05f,.1f}),"All 139 native animated-button configurations resolve; only the two original durations are present.");
                checkedControl=sessionEntry.levelView.Find("UI/Top/PauseButton").GetComponentInChildren<ChamberControlResponse>();
                Assert(checkedControl,"The real in-room pause button contains its source press configuration.");
                restingControl=checkedControl.buttonRoot.localScale;
                controlSpot=sessionEntry.roomCamera.WorldToScreenPoint(checkedControl.hitTransform.TransformPoint(checkedControl.hitCenter));
                CursorElement("BeginButtonPress",controlSpot);
                waitEntry=EditorApplication.timeSinceStartup+.14;break;
            case 1:
                Assert((checkedControl.buttonRoot.localScale-restingControl*.95f).sqrMagnitude<.000001f,"The common pointer-down entry shrinks the button to its native held scale.");
                CaptureEntry("unity-native-button-press");
                CursorElement("ReleaseButtonPress");
                Assert((checkedControl.buttonRoot.localScale-restingControl).sqrMagnitude<.000001f,"Release restores the exact native resting scale immediately.");
                sessionEntry.TapEntryEntry(controlSpot);
                Assert(sessionEntry.Popup=="LevelPauseDialog","The normal release tap still opens the actual pause dialog.");
                checkedControl=GameObject.Find("LevelPauseDialog").GetComponentsInChildren<ChamberControlResponse>().First();
                restingControl=checkedControl.buttonRoot.localScale;
                controlSpot=sessionEntry.roomCamera.WorldToScreenPoint(checkedControl.hitTransform.TransformPoint(checkedControl.hitCenter));
                CursorElement("BeginButtonPress",controlSpot);
                waitEntry=EditorApplication.timeSinceStartup+.14;break;
            case 2:
                Assert((checkedControl.buttonRoot.localScale-restingControl*.95f).sqrMagnitude<.000001f,"The same press rule works inside the modal input scope.");
                CursorElement("OnApplicationFocus",false);
                Assert((checkedControl.buttonRoot.localScale-restingControl).sqrMagnitude<.000001f,"Losing application focus releases the held visual state.");
                CursorElement("OnApplicationFocus",true);
                var deal=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Views/BundleOffer"));
                prizeDisplay=deal;
                checkedControl=deal.GetComponentsInChildren<ChamberControlResponse>(true).First(responseEntry=>Mathf.Approximately(responseEntry.duration,.05f));
                restingControl=checkedControl.buttonRoot.localScale;checkedControl.Push();
                waitEntry=EditorApplication.timeSinceStartup+.08;break;
            case 3:
                Assert((checkedControl.buttonRoot.localScale-restingControl*.95f).sqrMagnitude<.000001f,"The source 0.05-second variant uses the same shrink rule in an isolated offer preview.");
                checkedControl.gameObject.SetActive(false);
                Assert((checkedControl.buttonRoot.localScale-restingControl).sqrMagnitude<.000001f,"Disabling a held button restores its source scale and leaves no animation drift.");
                UnityEngine.Object.Destroy(prizeDisplay);prizeDisplay=null;
                Assert(issuesEntry.Count==0,"Grouped configuration readback and representative press, release, modal and lifecycle paths captured zero errors.");
                summaryEntryEntry.Add("Scope: existing pointer-entry methods are invoked by the fixture; normal release uses RoomGame.Tap. Offer is an isolated visual preview, with no purchase or service call. No per-button or per-level sweep.");
                FinishEntryEntry(0);break;
        }
    }
    static float lowerLimitLogoSize=1,upperLimitLogoSize;
    static void PulseWelcome()
    {
        var popupEntry=GameObject.Find("LevelWinDialog");
        var logoEntry=popupEntry?popupEntry.transform.Find("Logo/LogoIcon"):null;
        if(logoEntry && logoEntry.gameObject.activeInHierarchy)
        {
            lowerLimitLogoSize=Mathf.Min(lowerLimitLogoSize,logoEntry.localScale.x);
            upperLimitLogoSize=Mathf.Max(upperLimitLogoSize,logoEntry.localScale.x);
        }
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(logoEntry && logoEntry.GetComponent<Animator>().runtimeAnimatorController,"The actual victory dialog binds the original win-logo controller.");
                waitEntry=EditorApplication.timeSinceStartup+.6;break;
            case 1:
                Assert(lowerLimitLogoSize<.25f && upperLimitLogoSize>.95f && Mathf.Abs(logoEntry.localScale.x-.8f)<.02f,
                    "The original curve grows the logo from zero, reaches one and settles at 0.8 after half a second.");
                CaptureEntry("unity-original-win-intro");
                waitEntry=EditorApplication.timeSinceStartup+.9;break;
            case 2:
                Assert(!logoEntry.gameObject.activeInHierarchy && popupEntry.transform.Find("Root").gameObject.activeInHierarchy,"The existing reward reveal retires the intro and displays the normal reward controls.");
                Assert(issuesEntry.Count==0,"The original intro clip and normal reveal captured zero runtime errors.");
                FinishEntryEntry(0);break;
        }
    }
    static readonly HashSet<Sprite> tokenCycles=new HashSet<Sprite>();
    static int initialTokens;
    static void PulseTokens()
    {
        if(phaseEntryEntry>=2 && phaseEntryEntry<=3)
            foreach(var rendererEntry in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if(rendererEntry.transform.parent && rendererEntry.transform.parent.name=="RewardCoin" && rendererEntry.name=="Base" && rendererEntry.sprite)
                    tokenCycles.Add(rendererEntry.sprite);
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var sampleEntry=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/RewardAnimation/CoinAnimation.anim");
                Assert(sampleEntry && Mathf.Abs(sampleEntry.length-.28333336f)<.0001f,"The original looping coin flip clip imports at its native duration.");
                var keysEntry=AnimationUtility.GetObjectReferenceCurveBindings(sampleEntry).SelectMany(linkEntry=>AnimationUtility.GetObjectReferenceCurve(sampleEntry,linkEntry)).ToArray();
                Assert(keysEntry.Length>0 && keysEntry.All(codeEntry=>codeEntry.value is Sprite),"All original animated sprite references resolve directly through texture importers.");
                initialTokens=sessionEntry.AdvanceEntryEntry.coins;
                waitEntry=EditorApplication.timeSinceStartup+2;break;
            case 1:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                var controlEntry=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
                Assert(sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.coins==initialTokens+20,"One actual claim touch commits the normal reward exactly once.");
                var baseEntry=GameObject.Find("CoinCollectAnimation");
                Assert(baseEntry && baseEntry.GetComponentsInChildren<Animator>().Length==7,"The claim creates exactly seven original coin animators on the home screen.");
                Assert(GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Text").GetComponent<SceneCaption>().caption==initialTokens.ToString(),
                    "The visible balance starts at the pre-reward amount while the saved balance is already committed.");
                sessionEntry.TapEntryEntry(new Vector2(270,100));
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==2,"Repeated input during collection does not reopen a level or claim twice.");
                waitEntry=EditorApplication.timeSinceStartup+.8;break;
            case 2:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                CaptureEntry("unity-native-coin-collection");
                Assert(tokenCycles.Count>=2,"The original Animator advances through multiple real sprite frames during flight.");
                waitEntry=EditorApplication.timeSinceStartup+1.7;break;
            case 3:
                Assert(!GameObject.Find("CoinCollectAnimation") && sessionEntry.AdvanceEntryEntry.coins==initialTokens+20,"All seven coins retire and leave the exact final balance without a duplicate grant.");
                Assert(GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Text").GetComponent<SceneCaption>().caption==sessionEntry.AdvanceEntryEntry.coins.ToString(),
                    "The final HUD agrees with the committed balance, including the integer remainder after seven arrivals.");
                Assert(JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(PersistEntry)).coins==initialTokens+20,"The isolated save retains the reward independently of animation lifetime.");
                sessionEntry.EnterStage(2);
                Assert(!GameObject.Find("CoinCollectAnimation"),"Entering a room leaves no reward animation object.");
                Assert(issuesEntry.Count==0,"The representative claim, animated frames, balance and cleanup paths captured zero errors.");
                FinishEntryEntry(0);break;
        }
    }
    static Vector3 latestPointerLocation;
    static bool pointerShifted,pointerFaded;
    static float lowerLimitPointerAlpha=1,upperLimitPointerAlpha;
    static void PulseLesson()
    {
        var pointerEntry=GameObject.Find("TutorialHand");
        if(phaseEntryEntry==1 && pointerEntry)
        {
            pointerShifted|=(pointerEntry.transform.position-latestPointerLocation).sqrMagnitude>.001f;
            float alphaEntry=pointerEntry.transform.Find("Root/Base").GetComponent<SpriteRenderer>().color.a;
            lowerLimitPointerAlpha=Mathf.Min(lowerLimitPointerAlpha,alphaEntry);upperLimitPointerAlpha=Mathf.Max(upperLimitPointerAlpha,alphaEntry);
        }
        if(phaseEntryEntry==3)
        {
            var spreadEntry=GameObject.Find("LevelTutorialView(Clone)");
            if(spreadEntry)
            {
                var aEntry=spreadEntry.transform.Find("PinchHandA");
                pointerShifted|=(aEntry.position-latestPointerLocation).sqrMagnitude>.01f;
                pointerFaded|=aEntry.Find("Root/Base").GetComponent<SpriteRenderer>().color.a<.1f;
            }
        }
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(pointerEntry && pointerEntry.GetComponent<ChamberLessonPointer>(),"The first-room hint uses the original editable hand hierarchy with its native animation adapter.");
                latestPointerLocation=pointerEntry.transform.position;
                waitEntry=EditorApplication.timeSinceStartup+2.1;break;
            case 1:
                Assert(pointerShifted && lowerLimitPointerAlpha<.1f && upperLimitPointerAlpha>.95f,"The tap hint approaches and retreats with a full fade cycle, rather than remaining a pulsing static sprite.");
                var shadowEntry=pointerEntry.transform.Find("Root/Shadow").GetComponent<SpriteRenderer>();
                var faceEntry=pointerEntry.transform.Find("Root/Base").GetComponent<SpriteRenderer>();
                Assert(Mathf.Abs(shadowEntry.color.a-faceEntry.color.a*.23529412f)<.0001f,"The original shadow follows the native 60/255 opacity ratio.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.TapEntryEntry(new Vector2(678*540f/1440,960-1546*960f/2560));
                Assert(sessionEntry.DiscardedTotal>0 && !pointerEntry.activeSelf,"A real representative pickup retires the first-room hand.");
                sessionEntry.AdvanceEntryEntry.pinchLearned=false;sessionEntry.EnterStage(2);
                pointerShifted=pointerFaded=false;
                var spreadEntry=GameObject.Find("LevelTutorialView(Clone)");
                Assert(spreadEntry && spreadEntry.GetComponentsInChildren<ChamberLessonPointer>().Length==2,"The representative second room binds both original pinch hands to the shared drag sequence.");
                latestPointerLocation=spreadEntry.transform.Find("PinchHandA").position;
                waitEntry=EditorApplication.timeSinceStartup+.9;break;
            case 2:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                CaptureEntry("unity-native-pinch-hands");
                waitEntry=EditorApplication.timeSinceStartup+1.9;break;
            case 3:
                Assert(pointerShifted && pointerFaded,"Both native drag movement and fade-out occur within the pinch tutorial cycle.");
                var lesson=GameObject.Find("LevelTutorialView(Clone)");
                Assert(lesson.transform.Find("PinchHandB/Root/Base").GetComponent<SpriteRenderer>().flipX &&
                    !lesson.transform.Find("PinchHandA/Root/Base").GetComponent<SpriteRenderer>().flipX,
                    "The two pinch hands retain the original mirrored directions.");
                typeof(ChamberSession).GetMethod("ChangeMagnification",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(sessionEntry,new object[]{1.2f,new Vector2(270,480)});
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Assert(sessionEntry.AdvanceEntryEntry.pinchLearned && !GameObject.Find("LevelTutorialView(Clone)"),"The existing zoom entry completes the tutorial and removes both hand instances.");
                Assert(issuesEntry.Count==0,"The grouped tap and pinch tutorial paths captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: isolated first-room seed, representative normal pickup touch, second-room visual cycle and internal zoom entry. No physical multitouch gesture or full level replay is claimed.");
                FinishEntryEntry(0);break;
        }
    }
    static void InspectLivePopup(string titleEntry,string screenshotEntry)
    {
        Assert(sessionEntry.Popup==titleEntry,"The representative fixture opens "+titleEntry+" through the runtime dialog entry.");
        var systemsEntry=GameObject.Find(titleEntry).GetComponentsInChildren<ParticleSystem>();
        Assert(systemsEntry.Count(systemEntry=>systemEntry.particleCount>0)>=2,titleEntry+" emits the shared ray and star systems.");
        CaptureEntry(screenshotEntry);
    }
    static void PulseDialogs()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                string[] namesEntry={"GenericReward","GenericRewardAnimation","LevelLoseDialog","LevelTimeOutFailDialog","LevelTrayFullFailDialog","LevelWinDialog","LifeWarning"};
                int[] countsEntry={3,6,2,2,2,4,2};
                for(int iEntry=0;iEntry<namesEntry.Length;iEntry++)
                {
                    var templateEntry=Resources.Load<GameObject>("Views/"+namesEntry[iEntry]);
                    Assert(templateEntry && templateEntry.GetComponentsInChildren<ParticleSystem>(true).Length==countsEntry[iEntry],namesEntry[iEntry]+" preserves its original particle components.");
                    foreach(var rendererEntry in templateEntry.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        var surfaceEntryEntry=rendererEntry.sharedMaterial;
                        Assert(surfaceEntryEntry && surfaceEntryEntry.shader && surfaceEntryEntry.shader.isSupported,namesEntry[iEntry]+" resolves a supported particle material.");
                        Assert(!ShaderUtil.GetShaderMessages(surfaceEntryEntry.shader).Any(notification=>notification.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error),"Particle shader compiles without errors: "+surfaceEntryEntry.shader.name);
                        if(rendererEntry.renderMode==ParticleSystemRenderMode.Mesh)
                            Assert(rendererEntry.mesh && rendererEntry.mesh.vertexCount==28,"The original 28-vertex star mesh resolves as a mesh, without a Sprite asset substitute.");
                    }
                }
                waitEntry=EditorApplication.timeSinceStartup+2;break;
            case 1:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                InspectLivePopup("LevelWinDialog","unity-victory-reward-glow");
                var controlEntry=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 2:
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==2,"A normal reward claim returns to the next-room home.");
                Assert(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,"Closing the reward removes its particle instances.");
                sessionEntry.EnterStage(2);sessionEntry.PresentPopup("LevelTimeOutFailDialog");
                waitEntry=EditorApplication.timeSinceStartup+.8;break;
            case 3:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                InspectLivePopup("LevelTimeOutFailDialog","unity-timeout-reward-glow");
                sessionEntry.PresentPopup("LevelLoseDialog");
                waitEntry=EditorApplication.timeSinceStartup+.8;break;
            case 4:
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                InspectLivePopup("LevelLoseDialog","unity-loss-reward-glow");
                sessionEntry.EnterStage(1);
                prizeDisplay=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Views/GenericReward"));
                prizeDisplay.name="RewardEffectPreview";
                prizeDisplay.transform.position=Vector3.zero;
                prizeDisplay.transform.Find("Coins").gameObject.SetActive(true);
                prizeDisplay.transform.Find("Particles").gameObject.SetActive(true);
                waitEntry=EditorApplication.timeSinceStartup+1;break;
            case 5:
                Assert(prizeDisplay.GetComponentsInChildren<ParticleSystem>().Any(systemEntry=>systemEntry.particleCount>0 && systemEntry.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name=="Tidy Room/Reward Rays"),
                    "The isolated reward-asset preview emits textured rays through the original single-channel texture.");
                CaptureEntry("unity-generic-reward-effects");
                UnityEngine.Object.Destroy(prizeDisplay);prizeDisplay=null;
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 6:
                Assert(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,"Dialog replacement and reward-preview disposal leave no particle instances.");
                Assert(issuesEntry.Count==0,"This grouped import, material and representative-dialog check captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: fixture-seeded victory + real claim touch; failure dialogs use runtime ShowDialog; GenericReward is an isolated asset preview. Inactive live-ops reward flows are not claimed as exercised.");
                FinishEntryEntry(0);break;
        }
    }
    static void FinishEntryEntry(int tagEntry)
    {
        EditorApplication.update-=Pulse;SessionState.SetBool(Connection,false);
        Application.logMessageReceived-=LogEntry;
        if(sessionEntry){sessionEntry.useSave=false;if(sessionEntry.roomCamera)sessionEntry.roomCamera.targetTexture=null;}
        PlayerPrefs.DeleteKey(PersistEntry);PlayerPrefs.DeleteKey(PersistEntry+".PrivacyAccepted");PlayerPrefs.Save();
        if(cycleEntryEntry){cycleEntryEntry.Release();UnityEngine.Object.DestroyImmediate(cycleEntryEntry);cycleEntryEntry=null;}
        Directory.CreateDirectory(Exit);
        string titleEntry=SummaryTitle;
        if(StageChartInspect){titleEntry="level-map";RestoreStageChart();SessionState.EraseBool(Connection+".LevelMap");}
        if(NoAdvertsPromotionInspect)dealCarrier?.Release.TrySetResult(true);
        if(IdentityRevision)DisposeIdentityCarrier();
        if(Checkpoint)DisposeCheckpoint();
        SessionState.EraseBool(Connection+".Tray");
        SessionState.EraseBool(Connection+".Dialogs");
        SessionState.EraseBool(Connection+".Tutorial");
        SessionState.EraseBool(Connection+".Coins");
        SessionState.EraseBool(Connection+".Intro");
        SessionState.EraseBool(Connection+".Buttons");
        SessionState.EraseBool(Connection+".Profile");
        SessionState.EraseBool(Connection+".ProfileEditing");
        SessionState.EraseBool(Connection+".ProfileNameDisplay");
        SessionState.EraseBool(Connection+".FeedbackShake");
        SessionState.EraseBool(Connection+".WinReward");
        SessionState.EraseBool(Connection+".WinGradient");
        SessionState.EraseBool(Connection+".WinTitle");
        SessionState.EraseBool(Connection+".Snapshot");
        SessionState.EraseBool(Connection+".SnapshotFailure");
        SessionState.EraseBool(Connection+".AvatarBackfill");
        SessionState.EraseBool(Connection+".DialogMotion");
        SessionState.EraseBool(Connection+".RemoteConfig");
        SessionState.EraseBool(Connection+".ConfigRewardSnapshot");
        SessionState.EraseBool(Connection+".GameplayConfig");
        SessionState.EraseBool(Connection+".HintConfig");
        SessionState.EraseBool(Connection+".ConfigDefaults");
        SessionState.EraseBool(Connection+".LoopConfig");
        SessionState.EraseBool(Connection+".UnlockConfig");
        SessionState.EraseBool(Connection+".DeliveryReview");
        SessionState.EraseBool(Connection+".TrayPreview");
        SessionState.EraseBool(Connection+".NoAdsCampaign");
        SessionState.EraseBool(Connection+".ViewHelpers");
        SessionState.EraseBool(Connection+".TimerView");
        SessionState.EraseBool(Connection+".ViewRules");
        SessionState.EraseBool(Connection+".SharedViews");
        if(SoundEventsInspect)
        {
            PlayerPrefs.SetInt("TidyRoom.Sound",SessionState.GetInt(Connection+".AudioSoundPreference",1));
            PlayerPrefs.SetInt("TidyRoom.Music",SessionState.GetInt(Connection+".AudioMusicPreference",1));
            PlayerPrefs.Save();
        }
        SessionState.EraseBool(Connection+".AudioEvents");
        if(ContainerSequenceInspect){PlayerPrefs.SetInt("TidyRoom.Sound",SessionState.GetInt(Connection+".BasketSoundPreference",1));PlayerPrefs.Save();}
        SessionState.EraseBool(Connection+".BasketFlow");
        SessionState.EraseBool(Connection+".BasketIntegration");
        SessionState.EraseBool(Connection+".TrayLanding");
        SessionState.EraseBool(Connection+".Badge");
        SessionState.EraseBool(Connection+".BadgeDecorations");
        SessionState.EraseBool(Connection+".Feedback");
        SessionState.EraseBool(Connection+".FeedbackDetails");
        SessionState.EraseBool(Connection+".FeedbackWordDetails");
        File.WriteAllLines(Path.Combine(Exit,titleEntry+".txt"),summaryEntryEntry.Concat(issuesEntry));
        File.WriteAllText(Path.Combine(Exit,titleEntry+"-exit.txt"),tagEntry.ToString());
        if(Application.isBatchMode)EditorApplication.Exit(tagEntry);
        else
        {
            SessionState.SetBool(Connection+".Review",true);
            EditorApplication.delayCall+=RestoreInspection;
            EditorApplication.ExitPlaymode();
        }
    }
}

}
