using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LxHdCode {
// Game-independent host for the source commercial UI. Game adapters report accepted events only.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "LargeCashApp")]
public sealed class GrandPayoutApplication : MonoBehaviour {
    public static string PersistPrefix {get;private set;}="LargeCash.default";
    public CommerceAgent service;
    public AdvertBridge ads;
    public BeginnerWelcomeDirector intro;
    public RedeemWalkthroughSequence withdrawGuide;
    public PayoutTransitResponse PayoutResponse {get;private set;}
    public GameObject[] popupPrefabs;
    public JObject userData;
    public string status;
    public int currentLevel=1;
    public bool GmCompletingAllEntry {get;set;}
    public bool LoadingEntry=>false;
    public bool InitializedEntry {get;private set;}
    public event Action<JObject> PlayerRecordUpdated;
    public event Action<bool> PopupModified;
    public event Action<bool,bool> PreferencesModified;
    public string PrivacyUrl,SupportUrl;
    public string MidRewardTitle;
    public string DisplayUserId;
    public Action RestartRequested;
    public Func<bool> SoundState,VibrationState;
    bool audioEntry=true,haptics=true;
    public RectTransform LayerBase {get;private set;}
    public RectTransform SessionPanel {get;private set;}
    public bool ContainsPopupEntryEntry=>popupEntryEntryEntry;
    public string PopupTitle=>popupEntryEntryEntry?popupEntryEntryEntry.name:"";
    public GameObject UpperPopup=>popupEntryEntryEntry;
    public bool BlocksGameplayEntry=>ContainsPopupEntryEntry||settlingEntry||ads&&ads.BusyEntry||intro&&intro.BlockingEntry;
    readonly List<GameObject> stackEntry=new List<GameObject>();
    GameObject popupEntryEntryEntry;
    AudioSource visuals;
    RectTransform usableEntry;
    TickerDisplay ticker;
    bool settlingEntry;
    int midTotal;
    Action finishQueuedStage;
    PendingLayer pendingEntry;
    public void Prepare(string productWallet,string countryEntry,int hostStage,Action finishRestoredVictory=null){
        if(InitializedEntry)throw new InvalidOperationException("Commercial host already initialized");
        if(string.IsNullOrWhiteSpace(productWallet))throw new ArgumentException("Stable product and account key required");
        PersistPrefix="LargeCash."+productWallet;
        audioEntry=PlayerPrefs.GetInt(PersistPrefix+".Sound",1)==1;haptics=PlayerPrefs.GetInt(PersistPrefix+".Vibration",1)==1;
        service=GetComponent<CommerceAgent>();service.PlayerId=productWallet;
        ads=GetComponent<AdvertBridge>();intro=GetComponent<BeginnerWelcomeDirector>();intro.Prepare(this);
        visuals=GetComponent<AudioSource>();visuals.playOnAwake=false;
        visuals.mute=!audioEntry;
        SessionCopy.ConfigureEntry(countryEntry);
        var panelEntry=GetComponent<CommerceSurfacePanel>();
        if(!panelEntry||!panelEntry.overlayRoot||!panelEntry.hud)throw new InvalidOperationException("Use the authored LargeCashRoot prefab");
        LayerBase=panelEntry.overlayRoot;usableEntry=panelEntry.safeArea;SessionPanel=panelEntry.hud;popupPrefabs=panelEntry.popupPrefabs;pendingEntry=panelEntry.waiting;
        panelEntry.AttachEventSystem();
        AttachEntryEntry(SessionPanel,"withdraw_btn",EnterRedemption);AttachEntryEntry(SessionPanel,"nav_left_bg",EnterRedemption);
        AttachEntryEntry(SessionPanel,"btn_set",()=>EnterEntryEntry("ringsArrowTaskPopup"));AttachEntryEntry(SessionPanel,"btn_change",()=>EnterEntryEntry("ringsCashArrowSettingView"));
        CopyOn(SessionPanel,"withdraw_text",SessionCopy.ReadEntry("key_ui_withdraw_caption"));
        SessionCopy.UseTypeface(Locate(SessionPanel,"withdraw_text").GetComponent<Text>());
        PayoutResponse=GetComponent<PayoutTransitResponse>();PayoutResponse.Prepare(this);
        ticker=GetComponent<TickerDisplay>();ticker.Prepare(SessionPanel);ticker.AssignLines(new JArray());
        withdrawGuide=new RedeemWalkthroughSequence(productWallet);
        var statusEntry=DeviceAdvanceRepository.Checkpoint;
        bool queued=statusEntry["rewardPending"]?.Value<bool>()==true;
        bool claimedVictory=!queued&&statusEntry["pendingRewardPassed"]?.Value<bool>()==true&&statusEntry["pendingRewardLevel"]?.Value<int>()==hostStage&&statusEntry["lastSettlementId"]?.ToString().StartsWith("win:",StringComparison.Ordinal)==true;
        if(!queued&&!claimedVictory)DeviceAdvanceRepository.AssignHostStage(hostStage);
        currentLevel=hostStage;
        UsePlayerRecord((JObject)DeviceAdvanceRepository.HandleEntry("UserInfo",null)["data"]);
        InitializedEntry=true;finishQueuedStage=finishRestoredVictory;
        if(queued&&statusEntry["lastSettlement"]?["data"] is JObject quoteEntry){
            bool passedEntryEntry=statusEntry["pendingRewardPassed"]?.Value<bool>()==true;
            StartCoroutine(RestorePrize(quoteEntry,passedEntryEntry,statusEntry["pendingRewardLevel"]?.Value<int>()??hostStage));
        }
        else if(claimedVictory)StartCoroutine(RestoreClaimedVictory());
    }
    IEnumerator RestoreClaimedVictory(){yield return null;if(withdrawGuide?.ContainsQueuedFollowing==true)intro.DeferFollowingStage(finishQueuedStage);else finishQueuedStage?.Invoke();}
    IEnumerator RestorePrize(JObject quoteEntry,bool passedEntryEntry,int stageEntry){yield return null;EnterStagePrize(quoteEntry,passedEntryEntry,()=>{if(passedEntryEntry)finishQueuedStage?.Invoke();},stageEntry);}
    public static void StretchEntry(RectTransform rEntry){rEntry.anchorMin=Vector2.zero;rEntry.anchorMax=Vector2.one;rEntry.offsetMin=rEntry.offsetMax=Vector2.zero;}
    public void AssignHostStage(int stageEntry){currentLevel=stageEntry;midTotal=0;if(!ContainsPopupEntryEntry)DeviceAdvanceRepository.AssignHostStage(stageEntry);RenewFundsCopy();}
    public void ApprovedElimination(string eventIdEntry,Vector2 displayLocation,bool allowMidPrize=true){
        if(!InitializedEntry||BlocksGameplayEntry)return;
        double earlier=userData?["cash_balance"]?.Value<double>()??0;
        int quantity=FundsPeriodPrizes.EliminationCentsEntry((decimal)earlier);
        if(!DeviceAdvanceRepository.CreditEventEntry(eventIdEntry,quantity))return;
        RectTransformUtility.ScreenPointToWorldPointInRectangle(LayerBase,displayLocation,null,out var sceneEntryEntry);
        PayoutResponse.EliminateEntry(quantity,sceneEntryEntry,earlier);RenewPlayer();
        if(allowMidPrize&&++midTotal>=SessionConstants.BroadPrizeTrigger){midTotal=0;SettleEntry(false,"mid:"+eventIdEntry,null);}
    }
    public void FinishStage(string stableResetId,Action following){if(!InitializedEntry||settlingEntry||ContainsPopupEntryEntry)return;SettleEntry(true,"win:"+stableResetId,following);}
    void SettleEntry(bool passedEntryEntry,string settlementIdEntry,Action following){
        settlingEntry=true;PopupModified?.Invoke(true);var checkpointEntryEntry=DeviceAdvanceRepository.Checkpoint;
        var contentsEntry=new JObject{{"settlement_id",settlementIdEntry},{"level_passed",passedEntryEntry?1:0},{"progress_ver",checkpointEntryEntry["progress_ver"]??0},{"arrow_level_id",currentLevel}};
        service.Query("ArrowRewardSettle",contentsEntry,reply=>{settlingEntry=false;var recordEntry=(JObject)reply["data"];UsePlayerRecord(recordEntry);EnterStagePrize(recordEntry,passedEntryEntry,following,currentLevel);},issue=>{settlingEntry=false;status=issue;PresentQueryRepeat(()=>SettleEntry(passedEntryEntry,settlementIdEntry,following));});
    }
    public void RenewPlayer()=>UsePlayerRecord((JObject)DeviceAdvanceRepository.HandleEntry("UserInfo",null)["data"]);
    public void UsePlayerRecord(JObject entryEntryEntry){if(entryEntryEntry==null)return;if(userData==null)userData=(JObject)entryEntryEntry.DeepClone();else userData.Merge(entryEntryEntry,new Newtonsoft.Json.Linq.JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});withdrawGuide?.ReconcilePlayer(userData);RenewFundsCopy();PlayerRecordUpdated?.Invoke(userData);}
    public void RenewFundsCopy(){if(!SessionPanel||userData==null)return;CopyOn(SessionPanel,"money_text",Funds(PayoutResponse?PayoutResponse.ShownBalance(userData["cash_balance"]?.Value<double>()??0):userData["cash_balance"]?.Value<double>()??0));CopyOn(SessionPanel,"txt_level",SessionCopy.ReadEntry("key_ui_level",currentLevel));RenewBubble();}
    void RenewBubble(){
        var bubbleEntry=Locate(SessionPanel,"nav_right_bg");var recordEntry=withdrawGuide?.BubbleEntry();if(bubbleEntry)bubbleEntry.gameObject.SetActive(recordEntry!=null);if(recordEntry==null)return;
        var argsEntry=recordEntry["params"] is JArray pEntry?pEntry.Select(vEntry=>(object)("<color=#CF365C>"+vEntry+"</color>")).ToArray():Array.Empty<object>();
        string codeEntry=recordEntry["key"].Value<string>(),notification=SessionCopy.ReadEntry(codeEntry,argsEntry);if(codeEntry=="key_guide_banner_cash_line")notification=notification.Replace(" to withdraw "," to\nwithdraw ");
        var copyEntry=Locate(SessionPanel,"pop_text").GetComponent<Text>();copyEntry.text=notification;copyEntry.horizontalOverflow=HorizontalWrapMode.Wrap;copyEntry.verticalOverflow=VerticalWrapMode.Truncate;
    }
    public void EnterRedemption(){withdrawGuide?.AdvanceEntry("entry","balance");EnterEntryEntry("ringsWithMoodView_v2");}
    public bool ContainsPopupEntry(GameObject goEntry)=>goEntry&&(popupEntryEntryEntry==goEntry||stackEntry.Contains(goEntry));
    public void EnterEntryEntry(string titleEntry){
        var templateEntry=popupPrefabs.FirstOrDefault(pEntry=>pEntry.name==titleEntry);if(!templateEntry)throw new InvalidOperationException("Missing commercial prefab "+titleEntry);
        if(popupEntryEntryEntry)stackEntry.Add(popupEntryEntryEntry);popupEntryEntryEntry=Instantiate(templateEntry,usableEntry);popupEntryEntryEntry.name=titleEntry;var rEntry=popupEntryEntryEntry.GetComponent<RectTransform>();rEntry.anchoredPosition=Vector2.zero;rEntry.sizeDelta=usableEntry.rect.size;
        
        AttachEntryEntry(popupEntryEntryEntry.transform,"btn_close",DismissEntry);AttachEntryEntry(popupEntryEntryEntry.transform,"close",DismissEntry);
        // Reward cannot be dismissed from outside: an unclaimed quote must remain resumable.
        if(OriginPopupDisplay.ContainsMask(titleEntry))popupEntryEntryEntry.GetComponent<OriginPopupDisplay>().Prepare(this,titleEntry);
        if(titleEntry=="ringsWithMoodView_v2")popupEntryEntryEntry.GetComponent<RedeemPane>().Prepare(this);
        if(titleEntry=="ringsArrowTaskPopup")popupEntryEntryEntry.GetComponent<MissionPane>().Prepare(this,popupPrefabs.First(pEntry=>pEntry.name=="ringsArrowTaskItem"));
        if(titleEntry=="ringsCashArrowSettingView")ConfigurePreferences(popupEntryEntryEntry.transform);
        OriginTapSound.AttachEntry(popupEntryEntryEntry.transform);PopupModified?.Invoke(true);
    }
    void ConfigurePreferences(Transform pageEntry){
        if(SoundState!=null)audioEntry=SoundState();if(VibrationState!=null)haptics=VibrationState();visuals.mute=!audioEntry;
        void ToggleEntry(bool soundEntry){if(soundEntry)audioEntry=!audioEntry;else haptics=!haptics;visuals.mute=!audioEntry;PlayerPrefs.SetInt(PersistPrefix+".Sound",audioEntry?1:0);PlayerPrefs.SetInt(PersistPrefix+".Vibration",haptics?1:0);PlayerPrefs.Save();PreferencesModified?.Invoke(audioEntry,haptics);RenewPreferences(pageEntry);}
        foreach(string titleEntry in new[]{"btn_channel_0","sound_toggle_knob","sound_toggle_mark"})AttachEntryEntry(pageEntry,titleEntry,()=>ToggleEntry(true));
        foreach(string titleEntry in new[]{"img_channel_select_overlay","vibrate_toggle_knob","vibrate_toggle_mark"})AttachEntryEntry(pageEntry,titleEntry,()=>ToggleEntry(false));
        CopyOn(pageEntry,"lbl_version_new","v"+Application.version);CopyOn(pageEntry,"txt_select_account_info","ID: "+(string.IsNullOrEmpty(DisplayUserId)?service.PlayerId:DisplayUserId));
        AttachEntryEntry(pageEntry,"btn_submit",()=>{EnterEntryEntry("ringsRestartView");AttachEntryEntry(popupEntryEntryEntry.transform,"btn_restart",()=>{while(popupEntryEntryEntry)DismissEntry();RestartRequested?.Invoke();});AttachEntryEntry(popupEntryEntryEntry.transform,"btn_no",DismissEntry);});
        var confidentiality=Locate(pageEntry,"lbl_privacy_new");if(confidentiality){confidentiality.gameObject.SetActive(!string.IsNullOrWhiteSpace(PrivacyUrl));if(confidentiality.gameObject.activeSelf)AttachEntryEntry(pageEntry,"lbl_privacy_new",()=>Application.OpenURL(PrivacyUrl));}
        if(!string.IsNullOrWhiteSpace(SupportUrl))AttachEntryEntry(pageEntry,"img_input_account_bg",()=>Application.OpenURL(SupportUrl));
        RenewPreferences(pageEntry);
    }
    void RenewPreferences(Transform pageEntry){foreach(var pairEntryEntry in new[]{("btn_channel_0",audioEntry),("img_channel_select_overlay",haptics)})Locate(pageEntry,pairEntryEntry.Item1).GetComponent<TemplateTogglePanel>().Use(pairEntryEntry.Item2);}
    public void DismissEntry()=>DismissPopupEntry(popupEntryEntryEntry);
    public void DismissPopupEntry(GameObject goEntry){
        if(!goEntry)return;if(goEntry.TryGetComponent<PrizeDisplay>(out var prize))prize.DismissEntryEntry();
        if(goEntry==popupEntryEntryEntry){popupEntryEntryEntry=null;while(stackEntry.Count>0&&!popupEntryEntryEntry){int iEntry=stackEntry.Count-1;popupEntryEntryEntry=stackEntry[iEntry];stackEntry.RemoveAt(iEntry);}}else stackEntry.Remove(goEntry);
        goEntry.SetActive(false);Destroy(goEntry);PopupModified?.Invoke(BlocksGameplayEntry);RenewBubble();
    }
    public void EnterMissionPrize(JToken mission,double quantity,double normalEntry,string kindEntryEntry,Action doneEntry=null){EnterEntryEntry("ringsArrowSettleRewardView");popupEntryEntryEntry.GetComponent<PrizeDisplay>().PrepareMission(this,mission,quantity,normalEntry,kindEntryEntry,doneEntry);}
    public void EnterStagePrize(JObject recordEntry,bool passedEntryEntry,Action doneEntry,int? stageEntry=null){int prizeStage=stageEntry??currentLevel;EnterEntryEntry("ringsArrowSettleRewardView");popupEntryEntryEntry.GetComponent<PrizeDisplay>().PrepareStage(this,recordEntry,passedEntryEntry,prizeStage,()=>{if(passedEntryEntry&&prizeStage==1&&withdrawGuide?.PhaseEntryEntry=="entry")intro.DeferFollowingStage(doneEntry);else doneEntry?.Invoke();});}
    public void RestoreHudEntry(){}
    public void RunCue(string titleEntry){if(SoundState!=null)visuals.mute=!SoundState();var sampleEntry=SessionCopy.CueEntry(titleEntry);if(sampleEntry)visuals.PlayOneShot(sampleEntry);}
    public void RunInterfaceTap(bool acceptedEntry=true){if(SoundState!=null)visuals.mute=!SoundState();var sampleEntry=Resources.Load<AudioClip>("LargeCash/Audio/cocos-module-common/audio/"+(acceptedEntry?"click_common":"click_error"));if(sampleEntry&&!visuals.mute)visuals.PlayOneShot(sampleEntry);}
    public IDisposable PresentPending(Transform ownerEntry){if(!pendingEntry){pendingEntry=Instantiate(Resources.Load<GameObject>("LargeCash/Views/WaitingOverlay"),LayerBase).GetComponent<PendingLayer>();}return pendingEntry.AcquireEntry(ownerEntry);}
    public void PresentQueryRepeat(Action repeat){ApplicationMessage.PresentEntryEntryEntry(LayerBase,SessionCopy.ReadEntry("key_common_network_error"));EnterEntryEntry("ringsRestartView");AttachEntryEntry(popupEntryEntryEntry.transform,"btn_restart",()=>{DismissEntry();repeat();});AttachEntryEntry(popupEntryEntryEntry.transform,"btn_no",DismissEntry);}
    public void HandleEntry(string handlerEntryEntry,GameObject originEntryEntry){if(handlerEntryEntry.IndexOf("close",StringComparison.OrdinalIgnoreCase)>=0)DismissEntry();}
    public static Transform Locate(Transform baseEntry,string titleEntry){
        if(!baseEntry)return null;var panelEntry=baseEntry.GetComponentInParent<TemplateInterfacePanel>(true);
        var storedEntry=panelEntry?panelEntry.Locate(baseEntry,titleEntry):null;
        return storedEntry?storedEntry:baseEntry.GetComponentsInChildren<Transform>(true).FirstOrDefault(tEntry=>tEntry.name==titleEntry);
    }
    public static void CopyOn(Transform baseEntry,string titleEntry,string entryEntryEntry){var elementEntryEntryEntry=Locate(baseEntry,titleEntry);if(elementEntryEntryEntry&&elementEntryEntryEntry.TryGetComponent<Text>(out var copyEntry))copyEntry.text=SessionCopy.LiteralEntry(entryEntryEntry);}
    public static void AttachEntryEntry(Transform baseEntry,string titleEntry,UnityAction handlerEntry){var tEntry=Locate(baseEntry,titleEntry);if(!tEntry)return;var drawing=tEntry.GetComponent<Graphic>();if(!drawing)throw new InvalidOperationException("Authored button graphic missing: "+titleEntry);drawing.raycastTarget=true;var bEntry=tEntry.GetComponent<Button>();if(!bEntry)throw new InvalidOperationException("Authored Button missing: "+titleEntry);bEntry.targetGraphic=drawing;bEntry.onClick=new Button.ButtonClickedEvent();bEntry.onClick.AddListener(handlerEntry);OriginTapSound.AttachControl(bEntry);}
    public static string Funds(double centsEntry)=>SessionCopy.Funds(centsEntry);
    void Update(){if(InitializedEntry&&!ContainsPopupEntryEntry&&Input.GetKeyDown(KeyCode.Escape))return;if(ContainsPopupEntryEntry&&Input.GetKeyDown(KeyCode.Escape)&&PopupTitle!="ringsArrowSettleRewardView")DismissEntry();}
}
}
