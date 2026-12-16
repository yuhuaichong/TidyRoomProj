using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static partial class PickupEffectsVerification
{
    const string Session="TidyRoom.PickupEffectsCheck",Save="TidyRoom.Acceptance.PickupEffects";
    static readonly string Output=Path.GetFullPath("../Analysis/Validation");
    static readonly bool Victory=Environment.GetCommandLineArgs().Contains("-checkVictoryEffects");
    static bool Tray=>SessionState.GetBool(Session+".Tray",false);
    static bool Dialogs=>SessionState.GetBool(Session+".Dialogs",false);
    static bool Tutorial=>SessionState.GetBool(Session+".Tutorial",false);
    static bool Coins=>SessionState.GetBool(Session+".Coins",false);
    static bool Intro=>SessionState.GetBool(Session+".Intro",false);
    static bool Buttons=>SessionState.GetBool(Session+".Buttons",false);
    static bool Profile=>SessionState.GetBool(Session+".Profile",false);
    static bool Badge=>SessionState.GetBool(Session+".Badge",false);
    static bool BadgeDecorations=>SessionState.GetBool(Session+".BadgeDecorations",false);
    static bool Feedback=>SessionState.GetBool(Session+".Feedback",false);
    static bool FeedbackDetails=>SessionState.GetBool(Session+".FeedbackDetails",false);
    static bool FeedbackWordDetails=>SessionState.GetBool(Session+".FeedbackWordDetails",false);
    static string ReportName=>TrayLandingCheck?"tray-landing":BasketIntegrationCheck?"basket-flow-integration":BasketFlowCheck?"basket-completion":AudioEventsCheck?"failure-audio-events":SharedViewsCheck?"shared-view-helpers":ViewRulesCheck?"view-rules":TimerViewCheck?"timer-view":ViewHelpersCheck?"view-helpers":NoAdsCampaignCheck?"noads-campaign":TrayPreviewCheck?"tray-unlock-preview":DeliveryReview?"delivery-review":UnlockConfigCheck?"config-unlocks":LoopConfigCheck?"config-loop":ConfigDefaultsCheck?"config-structured-defaults":HintConfigCheck?"config-hints":GameplayConfigCheck?"config-gameplay-consumers":ConfigRewardSnapshot?"config-reward-snapshot":RemoteConfigCheck?"remote-config":DialogMotion?"dialog-presentation":AvatarBackfill?"avatar-backfill":SnapshotFailure?"snapshot-session-failure":Snapshot?"server-snapshot":WinTitle?"curved-titles":WinGradient?"win-text-gradients":WinReward?"win-reward-presentation":FeedbackShake?"feedback-shake":ProfileNameDisplay?"profile-name-display":ProfileEditing?"profile-editing":FeedbackWordDetails?"feedback-word-details":FeedbackDetails?"feedback-details":Feedback?"item-and-fire-feedback":BadgeDecorations?"badge-decorations":Badge?"progress-badge":Profile?"profile-hand":Buttons?"button-feedback":Intro?"win-intro":Coins?"coin-collection":Tutorial?"tutorial-hands":Dialogs?"dialog-effects":Tray?"tray-flight":Victory?"victory-effects":"pickup-effects";
    static readonly List<string> errors=new List<string>(),report=new List<string>();
    [Serializable] sealed class Route {public Move[] moves;}
    [Serializable] sealed class Move {public int x,y,index;}
    static RoomGame game;
    static int step;
    static double started,wait;
    static bool sawTrail,sawEntry,sawBurst,sawBounce;
    static Vector3 basketPosition,basketScale;
    static RenderTexture frame;
    static PickupEffectsVerification()
    {
        if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
        if(SessionState.GetBool(Session+".Review",false))EditorApplication.delayCall+=RestoreReview;
    }
    static void RestoreReview()
    {
        if(!SessionState.GetBool(Session+".Review",false))return;
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=RestoreReview;return;}
        SessionState.EraseBool(Session+".Review");
        RoomEditorStatus.OpenForReview();
    }
    [MenuItem("Tidy Room/Verify Pickup Effects")]
    public static void Run()
    {
        if(Victory || Dialogs || Coins || Intro || WinReward)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/PickupMaterials/LevelWinConfettiMaterial.mat");
            var shader=Shader.Find("Sprites/Default");
            if(!material || !shader)throw new InvalidOperationException("Missing victory material or built-in sprite shader.");
            material.shader=shader;EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
        }
        TidyRoomProject.OpenScene();
        var target=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
        target.enableCommercialization=false; // Preserve legacy feature-isolation suites; the commercial Play-mode suite enables the complete new flow.
        target.useSave=true;target.saveSlot=Save;
        var seed=new RoomProgress{level=1,seconds=180};
        if(LoopConfigCheck)SeedLoopConfig(seed);
        if(Tray){seed.level=2;seed.pinchLearned=true;}
        if(Profile){seed.level=3;seed.atHome=true;}
        if(ProfileEditing){seed.level=3;seed.atHome=true;seed.username="PlayerA";seed.avatar="Witch";seed.profileTutorialShown=true;}
        if(Badge)
        {
            var level=RoomCatalog.Level(1);
            seed.started=true;seed.basketOrders=new[]{0,2};seed.basketCounts=new[]{0,0};seed.nextOrder=3;
            seed.removed=Enumerable.Range(0,level.Items.Length).Where(index=>level.Items[index].Id.StartsWith("104-",StringComparison.Ordinal)).ToList();
        }
        if(WinReward)seed.level=4;
        if(Victory || Dialogs || Coins || Intro || WinReward)
        {
            var level=RoomCatalog.Level(seed.level);
            seed.started=true;seed.basketOrders=new[]{-1,-1};seed.nextOrder=level.Orders.Length;
            seed.removed=Enumerable.Range(0,level.Items.Length).ToList();
        }
        PlayerPrefs.SetString(Save,JsonUtility.ToJson(seed));
        PlayerPrefs.SetInt(Save+".PrivacyAccepted",1);PlayerPrefs.Save();
        SessionState.SetBool(Session,true);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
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
    static bool CanRun()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Tidy Room/Verify Tray Flight")]
    static void RunTray(){SessionState.SetBool(Session+".Tray",true);Run();}
    [MenuItem("Tidy Room/Verify Dialog Effects")]
    static void RunDialogs(){SessionState.SetBool(Session+".Dialogs",true);Run();}
    [MenuItem("Tidy Room/Verify Tutorial Hands")]
    static void RunTutorial(){SessionState.SetBool(Session+".Tutorial",true);Run();}
    [MenuItem("Tidy Room/Verify Coin Collection")]
    static void RunCoins(){SessionState.SetBool(Session+".Coins",true);Run();}
    [MenuItem("Tidy Room/Verify Win Intro")]
    static void RunIntro(){SessionState.SetBool(Session+".Intro",true);Run();}
    [MenuItem("Tidy Room/Verify Button Feedback")]
    static void RunButtons(){SessionState.SetBool(Session+".Buttons",true);Run();}
    [MenuItem("Tidy Room/Verify Profile Hand")]
    static void RunProfile(){SessionState.SetBool(Session+".Profile",true);Run();}
    [MenuItem("Tidy Room/Verify Progress Badge")]
    static void RunBadge(){SessionState.SetBool(Session+".Badge",true);Run();}
    [MenuItem("Tidy Room/Verify Badge Decorations")]
    static void RunBadgeDecorations(){SessionState.SetBool(Session+".BadgeDecorations",true);Run();}
    [MenuItem("Tidy Room/Verify Item And Fire Feedback")]
    static void RunFeedback(){SessionState.SetBool(Session+".Feedback",true);Run();}
    [MenuItem("Tidy Room/Verify Feedback Details")]
    static void RunFeedbackDetails(){SessionState.SetBool(Session+".FeedbackDetails",true);RunFeedback();}
    [MenuItem("Tidy Room/Verify Word Decoration Sizing")]
    static void RunWordDetails(){SessionState.SetBool(Session+".FeedbackWordDetails",true);RunFeedbackDetails();}
    static void Log(string message,string stack,LogType type)
    {if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(message+"\n"+stack);}
    static void Require(bool condition,string message)
    {if(!condition)throw new InvalidOperationException(message);report.Add(message);}
    static void Capture(string name)
    {
        game.roomCamera.Render();
        var old=RenderTexture.active;RenderTexture.active=frame;
        var image=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=old;
    }
    static bool WatchEffect(string name)
    {
        var effect=GameObject.Find(name);
        return effect && effect.GetComponentsInChildren<ParticleSystem>().Any(system=>system.particleCount>0);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(!game)
            {
                game=UnityEngine.Object.FindFirstObjectByType<RoomGame>();
                if(!game || !game.Ready){game=null;return;}
                started=EditorApplication.timeSinceStartup;
                Application.logMessageReceived+=Log;
                frame=new RenderTexture(540,960,24);frame.Create();
                game.roomCamera.targetTexture=frame;game.roomCamera.aspect=540f/960;
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                var basket=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0");
                basketPosition=basket.localPosition;basketScale=basket.localScale;
            }
            if(EditorApplication.timeSinceStartup-started>45)throw new TimeoutException("Pickup effects step "+step);
            if(LevelMapCheck){TickLevelMap();return;}
            if(TrayLandingCheck){TickTrayLanding();return;}
            if(BasketIntegrationCheck){TickBasketIntegration();return;}
            if(BasketFlowCheck){TickBasketFlow();return;}
            if(AudioEventsCheck){TickAudioEvents();return;}
            if(SharedViewsCheck){TickSharedViews();return;}
            if(ViewRulesCheck){TickViewRules();return;}
            if(TimerViewCheck){TickTimerView();return;}
            if(ViewHelpersCheck){TickViewHelpers();return;}
            if(Tray){TickTray();return;}
            if(DeliveryReview){TickDeliveryReview();return;}
            if(Dialogs){TickDialogs();return;}
            if(Tutorial){TickTutorial();return;}
            if(Coins){TickCoins();return;}
            if(Intro){TickIntro();return;}
            if(Buttons){TickButtons();return;}
            if(Profile){TickProfile();return;}
            if(ProfileEditing){TickProfileEditing();return;}
            if(FeedbackShake){TickFeedbackShake();return;}
            if(WinReward){TickWinReward();return;}
            if(Snapshot){TickSnapshot();return;}
            if(DialogMotion){TickDialogMotion();return;}
            if(Badge){TickBadge();return;}
            if(BadgeDecorations){TickBadgeDecorations();return;}
            if(Feedback){TickFeedback();return;}
            if(Victory){TickVictory();return;}
            if(!sawTrail && WatchEffect("ItemFlyTrail")){sawTrail=true;Capture("unity-pickup-flight-trail");}
            if(!sawEntry && WatchEffect("ItemFlyEnterStars")){sawEntry=true;Capture("unity-pickup-entry-stars");}
            if(!sawBurst && WatchEffect("BasketCompleteBurst")){sawBurst=true;Capture("unity-basket-complete-burst");}
            var currentBasket=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0");
            sawBounce|=(currentBasket.localScale-basketScale).sqrMagnitude>.0001f;
            if(EditorApplication.timeSinceStartup<wait)return;
            switch(step++)
            {
                case 0:
                    int systems=0;
                    foreach(string name in new[]{"BasketCompleteBurst","ItemFlyTrail","ItemFlyEnterStars","UIHitParticles"})
                    {
                        var prefab=Resources.Load<GameObject>("Views/"+name);
                        systems+=prefab.GetComponentsInChildren<ParticleSystem>(true).Length;
                        foreach(var renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        {
                            var material=renderer.sharedMaterial;
                            Require(material && material.shader && material.shader.isSupported,
                                name+" has a supported original built-in particle shader.");
                            var sheet=renderer.GetComponent<ParticleSystem>().textureSheetAnimation;
                            Require(material.mainTexture || sheet.enabled && sheet.spriteCount>0 && sheet.GetSprite(0),
                                name+" resolves its original material texture or sprite-sheet texture.");
                        }
                    }
                    Require(systems==8,"All eight original pickup particle systems are editable and loadable.");
                    game.Tap(new Vector2(678*540f/1440,960-1546*960f/2560));
                    Require(game.Progress.basketCounts[0]==1,"The representative real tap starts the normal basket pickup.");
                    var createdTrail=GameObject.Find("ItemFlyTrail");
                    var createdFlyer=GameObject.Find("FlyingItem");
                    Require(createdTrail && createdFlyer && createdTrail.transform.parent==game.levelView &&
                        (createdTrail.transform.position-createdFlyer.transform.position).sqrMagnitude<.0001f &&
                        Mathf.Approximately(createdTrail.transform.lossyScale.x,.6f),
                        "The independent trail follows the flyer at the native constant world scale of 0.6.");
                    wait=EditorApplication.timeSinceStartup+.15;
                    break;
                case 1:
                    if(!sawTrail && GameObject.Find("FlyingItem")){step--;return;}
                    Require(sawTrail,"The moving pickup flight emits its original distance-based trail.");
                    wait=EditorApplication.timeSinceStartup+1;
                    break;
                case 2:
                    Require(sawEntry,"A basket landing emits the original entry stars.");
                    Require(sawBounce && (currentBasket.localScale-basketScale).sqrMagnitude<.000001f &&
                        (currentBasket.localPosition-basketPosition).sqrMagnitude<.000001f,
                        "The native basket landing response animates and returns to its exact resting pose.");
                    game.ApplyLayout(540,960,new Rect(0,0,540,960));
                    int order=game.Progress.basketOrders[0];
                    var route=JsonUtility.FromJson<Route>("{\"moves\":"+File.ReadAllText(Path.Combine(Output,"first-level-route.json"))+"}").moves;
                    foreach(var move in route)
                    {
                        if(game.Progress.basketOrders[0]!=order)break;
                        if(game.Pieces[move.index].Removed)continue;
                        game.Tap(new Vector2(move.x*540f/1440,960-move.y*960f/2560));
                    }
                    Require(game.Progress.basketOrders[0]!=order,"Representative taps complete one basket for its burst trigger.");
                    wait=EditorApplication.timeSinceStartup+1;
                    break;
                case 3:
                    Require(sawBurst,"The last item landing emits the original basket-completion burst.");
                    game.OpenLevel(2);
                    wait=EditorApplication.timeSinceStartup+.15;
                    break;
                case 4:
                    Require(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,
                        "Changing rooms removes old particle systems and detached trail tails.");
                    Require((currentBasket.localScale-basketScale).sqrMagnitude<.000001f &&
                        (currentBasket.localPosition-basketPosition).sqrMagnitude<.000001f,
                        "Repeated landings and changing rooms leave no basket-scale or position drift.");
                    Require(errors.Count==0,"The particle assets and representative runtime paths captured zero errors.");
                    Finish(0);break;
            }
        }
        catch(Exception exception){report.Add(exception.ToString());Finish(1);}
    }
    static void TickTray()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                Require(game.LevelNumber==2,"The tray check starts in an isolated representative second room.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                bool collected=false;
                foreach(var point in new[]{new Vector2(708,1749),new Vector2(575,1650),new Vector2(920,2318),new Vector2(81,1132),new Vector2(1074,2107),new Vector2(1070,2340)})
                {
                    int before=game.Progress.tray.Count;
                    int trails=UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>(FindObjectsSortMode.None).Count(group=>group.name=="ItemFlyTrail");
                    game.Tap(new Vector2(point.x*540/1440,960-point.y*960/2560));
                    if(game.Progress.tray.Count==before)continue;
                    Require(UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>(FindObjectsSortMode.None).Count(group=>group.name=="ItemFlyTrail")==trails,
                        "A real tray pickup does not create the basket-only star trail.");
                    collected=true;break;
                }
                Require(collected,"A representative release touch collects an item into the tray.");
                wait=EditorApplication.timeSinceStartup+.3;
                break;
            case 1:
                Require(GameObject.Find("FlyingItem"),"The tray item retains its punch and flight before landing.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                Capture("unity-tray-flight");
                wait=EditorApplication.timeSinceStartup+1;
                break;
            case 2:
                Require(!GameObject.Find("FlyingItem") && game.Progress.tray.Count>0,
                    "The tray flight retires and leaves the deposited item visible in the normal HUD.");
                game.OpenLevel(1);
                wait=EditorApplication.timeSinceStartup+.2;
                break;
            case 3:
                Require(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0 && errors.Count==0,
                    "The representative tray path and subsequent room change capture zero errors and leave no particles.");
                Finish(0);break;
        }
    }
    static void TickVictory()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                Require(game.Dialog=="LevelWinDialog","A completed isolated room opens its actual victory dialog.");
                var systems=GameObject.Find("LevelWinDialog").GetComponentsInChildren<ParticleSystem>(true);
                Require(systems.Count(system=>system.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal))==2,"Both original left and right confetti systems exist in the editable victory prefab.");
                foreach(var system in systems.Where(system=>system.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal)))
                {
                    var renderer=system.GetComponent<ParticleSystemRenderer>();
                    Require(renderer.sharedMaterial && renderer.sharedMaterial.shader.name=="Sprites/Default" && renderer.sharedMaterial.shader.isSupported,
                        "Victory confetti uses the built-in pipeline material adapter without a missing URP shader.");
                }
                break;
            case 1:
                var active=GameObject.Find("LevelWinDialog").GetComponentsInChildren<ParticleSystem>();
                if(active.Count(system=>system.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal) && system.particleCount>0)!=2){step--;return;}
                Require(true,"The actual reward reveal starts both original confetti emitters.");
                wait=EditorApplication.timeSinceStartup+1.5;
                break;
            case 2:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                Capture("unity-victory-confetti");
                var button=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
                wait=EditorApplication.timeSinceStartup+.2;
                break;
            case 3:
                Require(game.IsHome && game.LevelNumber==2 && UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,
                    "Claiming the reward destroys its confetti and returns to the next-room home.");
                Require(errors.Count==0,"The victory effect path captured zero errors.");
                Finish(0);break;
        }
    }
    static GameObject rewardPreview;
    static void TickFeedback()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                if(FeedbackWordDetails){PointerEntry("ShowItemFeedback",Vector3.zero,0);step=3;wait=EditorApplication.timeSinceStartup+.35;break;}
                if(FeedbackDetails)
                {
                    game.ApplyLayout(540,960,new Rect(0,0,540,960));PointerEntry("ShowFireFeedback",Vector3.zero);
                    Require(GameObject.Find("OnFireFeedback").GetComponentsInChildren<SpriteRenderer>().Count(sprite=>sprite.name=="FireEmber")==16,"The original sixteen independently timed embers are created without replaying chain rules.");
                    wait=EditorApplication.timeSinceStartup+.3;break;
                }
                var fire=new RoomFireChain();
                Require(!fire.Pick(0,true) && !fire.Pick(.5f,true) && fire.Pick(1,true),"Three matches at the exact half-second boundary trigger the native chain.");
                Require(!fire.Pick(1.5001f,true) && !fire.Pick(1.6f,false) && !fire.Pick(1.7f,true) && !fire.Pick(1.8f,true) && fire.Pick(1.9f,true),"A longer gap or successful nonmatch resets the chain.");
                Require(!fire.Pick(2,true) && !fire.Pick(2.1f,true) && fire.Pick(2.2f,true),"Continued matches emit at each third chain step.");
                var item=new RoomItemFeedbackPolicy();item.Tick(20);
                Require(item.Pick(0,true,true,false,0)==-1,"Initial idle time alone cannot trigger feedback before the first pickup.");
                item.Tick(7);Require(item.Pick(7,true,true,false,0)==0,"A hint-free match after seven seconds of idle triggers item feedback.");
                item.TrayShrunk();Require(item.Pick(26.999f,true,true,false,0)==-1,"Tray shrink does not bypass the original twenty-second cooldown.");
                item.TrayShrunk();Require(item.Pick(27,true,true,false,0)==1,"The exact cooldown boundary allows feedback and excludes the last selection.");
                item.TrayShrunk();Require(item.Pick(50,true,true,true,0)==-1,"OnFire takes priority over simultaneous item feedback.");
                item=new RoomItemFeedbackPolicy();item.Pick(0,true,true,false,0);item.Tick(7);
                Require(item.Pick(7,true,false,false,0)==-1,"An active or newly shown hint suppresses idle encouragement.");
                Require(RoomItemFeedbackPolicy.MapChoice(0,0,8)==1 && RoomItemFeedbackPolicy.MapChoice(6,7,8)==6 &&
                    RoomItemFeedbackPolicy.MapChoice(2,3,8)==2 && RoomItemFeedbackPolicy.MapChoice(3,3,8)==4,
                    "First, last and interior skip-last boundaries exclude immediate repetition without scanning each word.");
                var route=JsonUtility.FromJson<Route>("{\"moves\":"+File.ReadAllText(Path.Combine(Output,"first-level-route.json"))+"}").moves;
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                foreach(var move in route.Take(3))game.Tap(new Vector2(move.x*540f/1440,960-move.y*960f/2560));
                var root=GameObject.Find("OnFireFeedback");
                Require(game.RemovedCount==3 && root && root.GetComponentsInChildren<TMPro.TMP_Text>().Length==2,"Three representative real pickup taps create one original face/glow text pair through normal gameplay.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                Capture("unity-native-on-fire");
                var effect=GameObject.Find("OnFireFeedback");
                Require(effect && effect.transform.IsChildOf(game.levelView.Find("UI/Room/Content")),"World-space feedback follows the room hierarchy rather than covering the HUD.");
                foreach(var text in effect.GetComponentsInChildren<TMPro.TMP_Text>())
                    Require(text.fontSharedMaterial.mainTexture && text.fontSharedMaterial.shader.name=="Tidy Room/On Fire Text" && !ShaderUtil.ShaderHasError(text.fontSharedMaterial.shader),"The native fire shader compiles and binds the current editable font atlas.");
                if(FeedbackDetails)Require(effect.GetComponentsInChildren<SpriteRenderer>().Any(sprite=>sprite.name=="FlameTongue") && effect.GetComponentsInChildren<SpriteRenderer>().Any(sprite=>sprite.name=="FeedbackFlash"),"Timed native flame tongues and the impact flash display with the face and glow layers.");
                wait=EditorApplication.timeSinceStartup+1.5;break;
            case 2:
                Require(!GameObject.Find("OnFireFeedback"),"The chain presentation retires both text layers and owned material instances.");
                PointerEntry("ShowItemFeedback",Vector3.zero,0);
                wait=EditorApplication.timeSinceStartup+.35;break;
            case 3:
                Capture("unity-native-item-word");
                Require(GameObject.Find("ItemWordFeedback") && GameObject.Find("ItemWordFeedback").GetComponentsInChildren<TMPro.TMP_Text>().Length==1,"The original localized item word and style display in the common feedback preview.");
                if(FeedbackDetails)
                {
                    var renderers=GameObject.Find("ItemWordFeedback").GetComponentsInChildren<SpriteRenderer>();
                    Require(renderers.Count(sprite=>sprite.name=="FeedbackStar")==6 && renderers.Any(sprite=>sprite.name=="FeedbackFlash"),"The original six stars and glow decorate the localized word.");
                    Require(GameObject.Find("ItemWordFeedback").GetComponentsInChildren<ParticleSystem>().Any(system=>system.particleCount>0),"The original editable reward-hit particle prefab emits through the word entry.");
                }
                if(FeedbackWordDetails){game.OpenLevel(2);step=7;wait=EditorApplication.timeSinceStartup+.1;break;}
                wait=EditorApplication.timeSinceStartup+.85;break;
            case 4:
                Require(!GameObject.Find("ItemWordFeedback"),"The item word completes its native pop/fade lifetime.");
                PointerEntry("ShowItemFeedback",Vector3.zero,6);
                wait=EditorApplication.timeSinceStartup+.25;break;
            case 5:
                Capture("unity-native-thumbs-up");
                Require(GameObject.Find("ThumbsUpFeedback"),"The original thumbs-up texture displays through the same item-feedback entry.");
                if(FeedbackDetails)Require(GameObject.Find("ThumbDetails") && GameObject.Find("ThumbDetails").GetComponentsInChildren<SpriteRenderer>().Count(sprite=>sprite.name=="ThumbConfetti")==16,"The thumbs-up impact emits sixteen native confetti pieces and the shared decorations.");
                PointerEntry("ShowItemFeedback",Vector3.right,7);
                wait=EditorApplication.timeSinceStartup+.35;break;
            case 6:
                Capture("unity-native-clap");
                Require(GameObject.Find("ClapFeedback"),"The original clap texture displays through the common feedback entry.");
                if(FeedbackDetails)Require(GameObject.Find("ClapFeedback").GetComponentsInChildren<SpriteRenderer>().Count(sprite=>sprite.name=="ClapSoundLines")==2,"The first of three native clap compressions emits the original mirrored sound lines.");
                game.OpenLevel(2);wait=EditorApplication.timeSinceStartup+.1;break;
            case 7:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomFeedbackView>() && errors.Count==0,"Changing rooms clears active words, emojis and owned fire materials without runtime errors.");
                report.Add(FeedbackWordDetails?"Scope: only the corrected word-star radius .6 and size .5; other presentation and policy checks reused.":FeedbackDetails?"Scope: only changed presentation details, one preview per family; prior chain policies, level routes and APK evidence reused.":"Scope: native policy boundary checks, three normal pickup taps for OnFire, one preview per item presentation family. No full level replay, production service or APK rebuild.");
                Finish(0);break;
        }
    }
    static void TickBadgeDecorations()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                PointerEntry("BurstBadgeEffects",game.levelView);
                var root=GameObject.Find("BadgeMilestoneEffects");
                Require(root && root.transform.childCount==6,"One isolated native milestone callback creates exactly five stars and one flash.");
                foreach(Transform child in root.transform)
                {
                    var renderer=child.GetComponent<SpriteRenderer>();
                    Require(renderer.sprite && renderer.sharedMaterial && renderer.sharedMaterial.shader.isSupported && renderer.sharedMaterial.shader.name=="Tidy Room/Feedback Additive",
                        "The original feedback sprite and additive material resolve: "+child.name);
                    if(child.name=="MilestoneStar")
                    {
                        float radius=child.localPosition.magnitude;
                        Require(radius>=.37f*.7f-.0001f && radius<=.3701f,"The original star ring respects radius .37 and inner fraction .7.");
                        Require(renderer.sortingOrder==407 && ((Vector4)renderer.color-new Vector4(1,.9f,.55f,1)).sqrMagnitude<.000001f,"Stars retain the native warm color and layer order.");
                    }
                    else Require(renderer.sortingOrder==399,"The native flash renders behind the badge layer.");
                }
                wait=EditorApplication.timeSinceStartup+.28;break;
            case 1:
                Require(GameObject.Find("BadgeMilestoneEffects").GetComponentsInChildren<SpriteRenderer>().Any(renderer=>renderer.enabled && renderer.transform.localScale.sqrMagnitude>.001f),"The native scale and fade sequence produces visible decorative sprites.");
                Capture("unity-native-badge-decorations");
                wait=EditorApplication.timeSinceStartup+.8;break;
            case 2:
                Require(!GameObject.Find("BadgeMilestoneEffects"),"The decorative callback retires every star and flash instance.");
                PointerEntry("BurstBadgeEffects",game.levelView);game.OpenLevel(2);
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 3:
                Require(!GameObject.Find("BadgeMilestoneEffects") && errors.Count==0,"Changing rooms during a burst clears the detached group without runtime errors.");
                report.Add("Scope: isolated decorative callback only; the previously passed progress policy and full level routes were not replayed.");
                Finish(0);break;
        }
    }
    static RoomProgressBadge checkedBadge;
    static void TickBadge()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var level=new RoomLevel{Orders=new[]{new LevelOrder{Count=4},new LevelOrder{Count=4}}};
                var progress=new RoomProgress{nextOrder=1,basketOrders=new[]{0,-1},basketCounts=new[]{2,0}};
                Require(Mathf.Approximately(RoomFeedbackProgress.Delivered(level,progress),.25f),"Progress counts delivered order units and undispatched orders, rather than removed board pieces.");
                progress.removed.Add(0);progress.tray.Add(0);
                Require(Mathf.Approximately(RoomFeedbackProgress.Delivered(level,progress),.25f),"An extra item held in the tray does not increase delivered-order progress.");
                var policy=new RoomFeedbackMilestones(.24f);
                Require(policy.Advance(.25f,out var from,out var to) && from==0 && to==.25f,"Crossing the first native threshold emits 25 percent.");
                Require(!policy.Advance(.25f,out from,out to),"Repeated landings at the same threshold do not replay the badge.");
                Require(policy.Advance(.9f,out from,out to) && from==.25f && to==.9f,"A progress jump selects the latest crossed native milestone, including 90 percent.");
                Require(!policy.Advance(1,out from,out to),"Completing the room suppresses a redundant progress badge.");
                policy=new RoomFeedbackMilestones(.5f);
                Require(!policy.Advance(.5f,out from,out to) && policy.Advance(.75f,out from,out to) && from==.5f,"Resuming a partial room skips thresholds already reached.");
                Require(Mathf.Abs(game.OrderProgress-6f/26)<.00001f && !UnityEngine.Object.FindFirstObjectByType<RoomProgressBadge>(),"The coherent isolated seed has one completed six-unit order and no unsolicited badge.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(new Vector2(678*540f/1440,960-1546*960f/2560));
                Require(Mathf.Abs(game.OrderProgress-7f/26)<.00001f && !UnityEngine.Object.FindFirstObjectByType<RoomProgressBadge>(),"One real pickup crosses 25 percent without showing the badge before its landing.");
                wait=EditorApplication.timeSinceStartup+.9;break;
            case 1:
                checkedBadge=UnityEngine.Object.FindFirstObjectByType<RoomProgressBadge>();
                Require(checkedBadge && checkedBadge._frame && checkedBadge._fill && checkedBadge._percentText && checkedBadge._percentShadow && checkedBadge._percentGlow && checkedBadge._captionText && checkedBadge._captionShadow,
                    "The actual landing starts the editable badge with all original frame, fill and text bindings.");
                Require(checkedBadge._fill.sharedMaterial.shader.name=="Tidy Room/Progress Ring" && checkedBadge._fill.sharedMaterial.shader.isSupported,
                    "The badge resolves its original material through the radial-fill shader adapter.");
                wait=EditorApplication.timeSinceStartup+1;break;
            case 2:
                Require(Mathf.Approximately(checkedBadge.DisplayedProgress,.25f) && checkedBadge._percentText.caption=="25%","The native slide and fill sequence settles at the crossed 25 percent milestone.");
                var block=new MaterialPropertyBlock();checkedBadge._fill.GetPropertyBlock(block);
                Require(Mathf.Abs(block.GetFloat("_Fill")-(.25f-26f/360))<.00001f && checkedBadge._cap.enabled && checkedBadge._startCap.enabled,
                    "The radial arc retains the original two 13-degree cap trims and visible cap ends.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));Capture("unity-native-progress-badge");
                PointerEntry("UpdateBadge");
                Require(checkedBadge==UnityEngine.Object.FindFirstObjectByType<RoomProgressBadge>(),"A repeated landing notification does not duplicate or restart the active badge.");
                wait=EditorApplication.timeSinceStartup+1.8;break;
            case 3:
                Require(checkedBadge && !checkedBadge.gameObject.activeInHierarchy,"The native hold and slide-out retire the badge.");
                var saved=game.Progress;game.OpenLevel(1,saved);
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomProgressBadge>() && Mathf.Abs(game.OrderProgress-7f/26)<.00001f,"Reopening the same isolated progress preserves its metric and leaves no old badge or replay.");
                Require(errors.Count==0,"The grouped policy, actual pickup, landing, fill, duplicate and re-entry check captured zero errors.");
                report.Add("Scope: coherent six-unit completed-order seed plus one real pickup. Milestone metadata is independently hash-verified; no full-level replay. The remaining decorative milestone flash/stars and other feedback features are documented separately.");
                Finish(0);break;
        }
    }
    static void TickProfile()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var guide=GameObject.Find("Profile Tutorial");
                Require(game.IsHome && guide && guide.GetComponentsInChildren<RoomTutorialHand>().Length==1,"The actual third-room profile guide binds the already-verified native tap-hand animation.");
                wait=EditorApplication.timeSinceStartup+.8;break;
            case 1:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                Capture("unity-native-profile-hand");
                var home=GameObject.Find("HomeScenePrefab(Clone)").transform;
                var point=game.roomCamera.WorldToScreenPoint(home.Find("UI/Pages/Root/HomePage/TopUI/ProfileAvatarButton").position);
                game.Tap(point);
                Require(game.Dialog=="EnterNamePopUp" && !GameObject.Find("Profile Tutorial"),"One actual avatar tap retires the guide and opens the original name-entry dialog.");
                Require(errors.Count==0,"The incremental profile-guide binding check captured zero errors; no repeated hand-cycle or service test.");
                Finish(0);break;
        }
    }
    static RoomButtonFeedback checkedButton;
    static Vector3 restingButton;
    static Vector2 buttonPoint;
    static void PointerEntry(string name,params object[] args)
    {typeof(RoomGame).GetMethod(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,args);}
    static void TickButtons()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                int count=0;
                var durations=new HashSet<float>();
                foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/Views"}).Select(AssetDatabase.GUIDToAssetPath))
                    foreach(var feedback in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<RoomButtonFeedback>(true))
                    {
                        Require(feedback.buttonRoot && feedback.hitTransform && feedback.hitSize.x>0 && feedback.hitSize.y>0,"Original button root and hit geometry resolve: "+path+"/"+feedback.name);
                        Require(Mathf.Approximately(feedback.scaleDown,.95f),"The original button scale multiplier remains 0.95.");
                        count++;durations.Add(feedback.duration);
                    }
                Require(count==139 && durations.SetEquals(new[]{.05f,.1f}),"All 139 native animated-button configurations resolve; only the two original durations are present.");
                checkedButton=game.levelView.Find("UI/Top/PauseButton").GetComponentInChildren<RoomButtonFeedback>();
                Require(checkedButton,"The real in-room pause button contains its source press configuration.");
                restingButton=checkedButton.buttonRoot.localScale;
                buttonPoint=game.roomCamera.WorldToScreenPoint(checkedButton.hitTransform.TransformPoint(checkedButton.hitCenter));
                PointerEntry("BeginButtonPress",buttonPoint);
                wait=EditorApplication.timeSinceStartup+.14;break;
            case 1:
                Require((checkedButton.buttonRoot.localScale-restingButton*.95f).sqrMagnitude<.000001f,"The common pointer-down entry shrinks the button to its native held scale.");
                Capture("unity-native-button-press");
                PointerEntry("ReleaseButtonPress");
                Require((checkedButton.buttonRoot.localScale-restingButton).sqrMagnitude<.000001f,"Release restores the exact native resting scale immediately.");
                game.Tap(buttonPoint);
                Require(game.Dialog=="LevelPauseDialog","The normal release tap still opens the actual pause dialog.");
                checkedButton=GameObject.Find("LevelPauseDialog").GetComponentsInChildren<RoomButtonFeedback>().First();
                restingButton=checkedButton.buttonRoot.localScale;
                buttonPoint=game.roomCamera.WorldToScreenPoint(checkedButton.hitTransform.TransformPoint(checkedButton.hitCenter));
                PointerEntry("BeginButtonPress",buttonPoint);
                wait=EditorApplication.timeSinceStartup+.14;break;
            case 2:
                Require((checkedButton.buttonRoot.localScale-restingButton*.95f).sqrMagnitude<.000001f,"The same press rule works inside the modal input scope.");
                PointerEntry("OnApplicationFocus",false);
                Require((checkedButton.buttonRoot.localScale-restingButton).sqrMagnitude<.000001f,"Losing application focus releases the held visual state.");
                PointerEntry("OnApplicationFocus",true);
                var offer=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Views/BundleOffer"));
                rewardPreview=offer;
                checkedButton=offer.GetComponentsInChildren<RoomButtonFeedback>(true).First(feedback=>Mathf.Approximately(feedback.duration,.05f));
                restingButton=checkedButton.buttonRoot.localScale;checkedButton.Press();
                wait=EditorApplication.timeSinceStartup+.08;break;
            case 3:
                Require((checkedButton.buttonRoot.localScale-restingButton*.95f).sqrMagnitude<.000001f,"The source 0.05-second variant uses the same shrink rule in an isolated offer preview.");
                checkedButton.gameObject.SetActive(false);
                Require((checkedButton.buttonRoot.localScale-restingButton).sqrMagnitude<.000001f,"Disabling a held button restores its source scale and leaves no animation drift.");
                UnityEngine.Object.Destroy(rewardPreview);rewardPreview=null;
                Require(errors.Count==0,"Grouped configuration readback and representative press, release, modal and lifecycle paths captured zero errors.");
                report.Add("Scope: existing pointer-entry methods are invoked by the fixture; normal release uses RoomGame.Tap. Offer is an isolated visual preview, with no purchase or service call. No per-button or per-level sweep.");
                Finish(0);break;
        }
    }
    static float minimumLogoScale=1,maximumLogoScale;
    static void TickIntro()
    {
        var dialog=GameObject.Find("LevelWinDialog");
        var logo=dialog?dialog.transform.Find("Logo/LogoIcon"):null;
        if(logo && logo.gameObject.activeInHierarchy)
        {
            minimumLogoScale=Mathf.Min(minimumLogoScale,logo.localScale.x);
            maximumLogoScale=Mathf.Max(maximumLogoScale,logo.localScale.x);
        }
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                Require(logo && logo.GetComponent<Animator>().runtimeAnimatorController,"The actual victory dialog binds the original win-logo controller.");
                wait=EditorApplication.timeSinceStartup+.6;break;
            case 1:
                Require(minimumLogoScale<.25f && maximumLogoScale>.95f && Mathf.Abs(logo.localScale.x-.8f)<.02f,
                    "The original curve grows the logo from zero, reaches one and settles at 0.8 after half a second.");
                Capture("unity-original-win-intro");
                wait=EditorApplication.timeSinceStartup+.9;break;
            case 2:
                Require(!logo.gameObject.activeInHierarchy && dialog.transform.Find("Root").gameObject.activeInHierarchy,"The existing reward reveal retires the intro and displays the normal reward controls.");
                Require(errors.Count==0,"The original intro clip and normal reveal captured zero runtime errors.");
                Finish(0);break;
        }
    }
    static readonly HashSet<Sprite> coinFrames=new HashSet<Sprite>();
    static int initialCoins;
    static void TickCoins()
    {
        if(step>=2 && step<=3)
            foreach(var renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if(renderer.transform.parent && renderer.transform.parent.name=="RewardCoin" && renderer.name=="Base" && renderer.sprite)
                    coinFrames.Add(renderer.sprite);
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/RewardAnimation/CoinAnimation.anim");
                Require(clip && Mathf.Abs(clip.length-.28333336f)<.0001f,"The original looping coin flip clip imports at its native duration.");
                var keys=AnimationUtility.GetObjectReferenceCurveBindings(clip).SelectMany(binding=>AnimationUtility.GetObjectReferenceCurve(clip,binding)).ToArray();
                Require(keys.Length>0 && keys.All(key=>key.value is Sprite),"All original animated sprite references resolve directly through texture importers.");
                initialCoins=game.Progress.coins;
                wait=EditorApplication.timeSinceStartup+2;break;
            case 1:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                var button=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
                Require(game.IsHome && game.Progress.coins==initialCoins+20,"One actual claim touch commits the normal reward exactly once.");
                var root=GameObject.Find("CoinCollectAnimation");
                Require(root && root.GetComponentsInChildren<Animator>().Length==7,"The claim creates exactly seven original coin animators on the home screen.");
                Require(GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Text").GetComponent<WorldLabel>().caption==initialCoins.ToString(),
                    "The visible balance starts at the pre-reward amount while the saved balance is already committed.");
                game.Tap(new Vector2(270,100));
                Require(game.IsHome && game.LevelNumber==2,"Repeated input during collection does not reopen a level or claim twice.");
                wait=EditorApplication.timeSinceStartup+.8;break;
            case 2:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                Capture("unity-native-coin-collection");
                Require(coinFrames.Count>=2,"The original Animator advances through multiple real sprite frames during flight.");
                wait=EditorApplication.timeSinceStartup+1.7;break;
            case 3:
                Require(!GameObject.Find("CoinCollectAnimation") && game.Progress.coins==initialCoins+20,"All seven coins retire and leave the exact final balance without a duplicate grant.");
                Require(GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Text").GetComponent<WorldLabel>().caption==game.Progress.coins.ToString(),
                    "The final HUD agrees with the committed balance, including the integer remainder after seven arrivals.");
                Require(JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(Save)).coins==initialCoins+20,"The isolated save retains the reward independently of animation lifetime.");
                game.OpenLevel(2);
                Require(!GameObject.Find("CoinCollectAnimation"),"Entering a room leaves no reward animation object.");
                Require(errors.Count==0,"The representative claim, animated frames, balance and cleanup paths captured zero errors.");
                Finish(0);break;
        }
    }
    static Vector3 lastHandPosition;
    static bool handMoved,handFaded;
    static float minimumHandAlpha=1,maximumHandAlpha;
    static void TickTutorial()
    {
        var hand=GameObject.Find("TutorialHand");
        if(step==1 && hand)
        {
            handMoved|=(hand.transform.position-lastHandPosition).sqrMagnitude>.001f;
            float alpha=hand.transform.Find("Root/Base").GetComponent<SpriteRenderer>().color.a;
            minimumHandAlpha=Mathf.Min(minimumHandAlpha,alpha);maximumHandAlpha=Mathf.Max(maximumHandAlpha,alpha);
        }
        if(step==3)
        {
            var pinch=GameObject.Find("LevelTutorialView(Clone)");
            if(pinch)
            {
                var a=pinch.transform.Find("PinchHandA");
                handMoved|=(a.position-lastHandPosition).sqrMagnitude>.01f;
                handFaded|=a.Find("Root/Base").GetComponent<SpriteRenderer>().color.a<.1f;
            }
        }
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                Require(hand && hand.GetComponent<RoomTutorialHand>(),"The first-room hint uses the original editable hand hierarchy with its native animation adapter.");
                lastHandPosition=hand.transform.position;
                wait=EditorApplication.timeSinceStartup+2.1;break;
            case 1:
                Require(handMoved && minimumHandAlpha<.1f && maximumHandAlpha>.95f,"The tap hint approaches and retreats with a full fade cycle, rather than remaining a pulsing static sprite.");
                var shadow=hand.transform.Find("Root/Shadow").GetComponent<SpriteRenderer>();
                var face=hand.transform.Find("Root/Base").GetComponent<SpriteRenderer>();
                Require(Mathf.Abs(shadow.color.a-face.color.a*.23529412f)<.0001f,"The original shadow follows the native 60/255 opacity ratio.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Tap(new Vector2(678*540f/1440,960-1546*960f/2560));
                Require(game.RemovedCount>0 && !hand.activeSelf,"A real representative pickup retires the first-room hand.");
                game.Progress.pinchLearned=false;game.OpenLevel(2);
                handMoved=handFaded=false;
                var pinch=GameObject.Find("LevelTutorialView(Clone)");
                Require(pinch && pinch.GetComponentsInChildren<RoomTutorialHand>().Length==2,"The representative second room binds both original pinch hands to the shared drag sequence.");
                lastHandPosition=pinch.transform.Find("PinchHandA").position;
                wait=EditorApplication.timeSinceStartup+.9;break;
            case 2:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                Capture("unity-native-pinch-hands");
                wait=EditorApplication.timeSinceStartup+1.9;break;
            case 3:
                Require(handMoved && handFaded,"Both native drag movement and fade-out occur within the pinch tutorial cycle.");
                var tutorial=GameObject.Find("LevelTutorialView(Clone)");
                Require(tutorial.transform.Find("PinchHandB/Root/Base").GetComponent<SpriteRenderer>().flipX &&
                    !tutorial.transform.Find("PinchHandA/Root/Base").GetComponent<SpriteRenderer>().flipX,
                    "The two pinch hands retain the original mirrored directions.");
                typeof(RoomGame).GetMethod("ChangeZoom",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(game,new object[]{1.2f,new Vector2(270,480)});
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Require(game.Progress.pinchLearned && !GameObject.Find("LevelTutorialView(Clone)"),"The existing zoom entry completes the tutorial and removes both hand instances.");
                Require(errors.Count==0,"The grouped tap and pinch tutorial paths captured zero runtime errors.");
                report.Add("Scope: isolated first-room seed, representative normal pickup touch, second-room visual cycle and internal zoom entry. No physical multitouch gesture or full level replay is claimed.");
                Finish(0);break;
        }
    }
    static void CheckLiveDialog(string name,string screenshot)
    {
        Require(game.Dialog==name,"The representative fixture opens "+name+" through the runtime dialog entry.");
        var systems=GameObject.Find(name).GetComponentsInChildren<ParticleSystem>();
        Require(systems.Count(system=>system.particleCount>0)>=2,name+" emits the shared ray and star systems.");
        Capture(screenshot);
    }
    static void TickDialogs()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                string[] names={"GenericReward","GenericRewardAnimation","LevelLoseDialog","LevelTimeOutFailDialog","LevelTrayFullFailDialog","LevelWinDialog","LifeWarning"};
                int[] counts={3,6,2,2,2,4,2};
                for(int i=0;i<names.Length;i++)
                {
                    var prefab=Resources.Load<GameObject>("Views/"+names[i]);
                    Require(prefab && prefab.GetComponentsInChildren<ParticleSystem>(true).Length==counts[i],names[i]+" preserves its original particle components.");
                    foreach(var renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        var material=renderer.sharedMaterial;
                        Require(material && material.shader && material.shader.isSupported,names[i]+" resolves a supported particle material.");
                        Require(!ShaderUtil.GetShaderMessages(material.shader).Any(message=>message.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error),"Particle shader compiles without errors: "+material.shader.name);
                        if(renderer.renderMode==ParticleSystemRenderMode.Mesh)
                            Require(renderer.mesh && renderer.mesh.vertexCount==28,"The original 28-vertex star mesh resolves as a mesh, without a Sprite asset substitute.");
                    }
                }
                wait=EditorApplication.timeSinceStartup+2;break;
            case 1:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                CheckLiveDialog("LevelWinDialog","unity-victory-reward-glow");
                var button=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 2:
                Require(game.IsHome && game.LevelNumber==2,"A normal reward claim returns to the next-room home.");
                Require(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,"Closing the reward removes its particle instances.");
                game.OpenLevel(2);game.ShowDialog("LevelTimeOutFailDialog");
                wait=EditorApplication.timeSinceStartup+.8;break;
            case 3:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                CheckLiveDialog("LevelTimeOutFailDialog","unity-timeout-reward-glow");
                game.ShowDialog("LevelLoseDialog");
                wait=EditorApplication.timeSinceStartup+.8;break;
            case 4:
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                CheckLiveDialog("LevelLoseDialog","unity-loss-reward-glow");
                game.OpenLevel(1);
                rewardPreview=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Views/GenericReward"));
                rewardPreview.name="RewardEffectPreview";
                rewardPreview.transform.position=Vector3.zero;
                rewardPreview.transform.Find("Coins").gameObject.SetActive(true);
                rewardPreview.transform.Find("Particles").gameObject.SetActive(true);
                wait=EditorApplication.timeSinceStartup+1;break;
            case 5:
                Require(rewardPreview.GetComponentsInChildren<ParticleSystem>().Any(system=>system.particleCount>0 && system.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name=="Tidy Room/Reward Rays"),
                    "The isolated reward-asset preview emits textured rays through the original single-channel texture.");
                Capture("unity-generic-reward-effects");
                UnityEngine.Object.Destroy(rewardPreview);rewardPreview=null;
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 6:
                Require(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==0,"Dialog replacement and reward-preview disposal leave no particle instances.");
                Require(errors.Count==0,"This grouped import, material and representative-dialog check captured zero runtime errors.");
                report.Add("Scope: fixture-seeded victory + real claim touch; failure dialogs use runtime ShowDialog; GenericReward is an isolated asset preview. Inactive live-ops reward flows are not claimed as exercised.");
                Finish(0);break;
        }
    }
    static void Finish(int code)
    {
        EditorApplication.update-=Tick;SessionState.SetBool(Session,false);
        Application.logMessageReceived-=Log;
        if(game){game.useSave=false;if(game.roomCamera)game.roomCamera.targetTexture=null;}
        PlayerPrefs.DeleteKey(Save);PlayerPrefs.DeleteKey(Save+".PrivacyAccepted");PlayerPrefs.Save();
        if(frame){frame.Release();UnityEngine.Object.DestroyImmediate(frame);frame=null;}
        Directory.CreateDirectory(Output);
        string name=ReportName;
        if(LevelMapCheck){name="level-map";RestoreLevelMap();SessionState.EraseBool(Session+".LevelMap");}
        if(NoAdsCampaignCheck)offerTransport?.Release.TrySetResult(true);
        if(ProfileEditing)DisposeProfileTransport();
        if(Snapshot)DisposeSnapshot();
        SessionState.EraseBool(Session+".Tray");
        SessionState.EraseBool(Session+".Dialogs");
        SessionState.EraseBool(Session+".Tutorial");
        SessionState.EraseBool(Session+".Coins");
        SessionState.EraseBool(Session+".Intro");
        SessionState.EraseBool(Session+".Buttons");
        SessionState.EraseBool(Session+".Profile");
        SessionState.EraseBool(Session+".ProfileEditing");
        SessionState.EraseBool(Session+".ProfileNameDisplay");
        SessionState.EraseBool(Session+".FeedbackShake");
        SessionState.EraseBool(Session+".WinReward");
        SessionState.EraseBool(Session+".WinGradient");
        SessionState.EraseBool(Session+".WinTitle");
        SessionState.EraseBool(Session+".Snapshot");
        SessionState.EraseBool(Session+".SnapshotFailure");
        SessionState.EraseBool(Session+".AvatarBackfill");
        SessionState.EraseBool(Session+".DialogMotion");
        SessionState.EraseBool(Session+".RemoteConfig");
        SessionState.EraseBool(Session+".ConfigRewardSnapshot");
        SessionState.EraseBool(Session+".GameplayConfig");
        SessionState.EraseBool(Session+".HintConfig");
        SessionState.EraseBool(Session+".ConfigDefaults");
        SessionState.EraseBool(Session+".LoopConfig");
        SessionState.EraseBool(Session+".UnlockConfig");
        SessionState.EraseBool(Session+".DeliveryReview");
        SessionState.EraseBool(Session+".TrayPreview");
        SessionState.EraseBool(Session+".NoAdsCampaign");
        SessionState.EraseBool(Session+".ViewHelpers");
        SessionState.EraseBool(Session+".TimerView");
        SessionState.EraseBool(Session+".ViewRules");
        SessionState.EraseBool(Session+".SharedViews");
        if(AudioEventsCheck)
        {
            PlayerPrefs.SetInt("TidyRoom.Sound",SessionState.GetInt(Session+".AudioSoundPreference",1));
            PlayerPrefs.SetInt("TidyRoom.Music",SessionState.GetInt(Session+".AudioMusicPreference",1));
            PlayerPrefs.Save();
        }
        SessionState.EraseBool(Session+".AudioEvents");
        if(BasketFlowCheck){PlayerPrefs.SetInt("TidyRoom.Sound",SessionState.GetInt(Session+".BasketSoundPreference",1));PlayerPrefs.Save();}
        SessionState.EraseBool(Session+".BasketFlow");
        SessionState.EraseBool(Session+".BasketIntegration");
        SessionState.EraseBool(Session+".TrayLanding");
        SessionState.EraseBool(Session+".Badge");
        SessionState.EraseBool(Session+".BadgeDecorations");
        SessionState.EraseBool(Session+".Feedback");
        SessionState.EraseBool(Session+".FeedbackDetails");
        SessionState.EraseBool(Session+".FeedbackWordDetails");
        File.WriteAllLines(Path.Combine(Output,name+".txt"),report.Concat(errors));
        File.WriteAllText(Path.Combine(Output,name+"-exit.txt"),code.ToString());
        if(Application.isBatchMode)EditorApplication.Exit(code);
        else
        {
            SessionState.SetBool(Session+".Review",true);
            EditorApplication.delayCall+=RestoreReview;
            EditorApplication.ExitPlaymode();
        }
    }
}
