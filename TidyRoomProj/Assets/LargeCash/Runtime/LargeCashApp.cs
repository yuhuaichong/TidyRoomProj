using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LargeCash {
// Game-independent host for the source commercial UI. Game adapters report accepted events only.
public sealed class LargeCashApp : MonoBehaviour {
    public static string SavePrefix {get;private set;}="LargeCash.default";
    public BusinessClient service;
    public AdvertisementGateway ads;
    public NewbieIntroController intro;
    public WithdrawGuideFlow withdrawGuide;
    public CashFlightFeedback CashFeedback {get;private set;}
    public GameObject[] popupPrefabs;
    public JObject userData;
    public string status;
    public int currentLevel=1;
    public bool GmCompletingAll {get;set;}
    public bool Loading=>false;
    public bool Initialized {get;private set;}
    public event Action<JObject> UserDataUpdated;
    public event Action<bool> ModalChanged;
    public event Action<bool,bool> SettingsChanged;
    public string PrivacyUrl,SupportUrl;
    public string MidRewardTitle;
    public string DisplayUserId;
    public Action RestartRequested;
    public Func<bool> SoundState,VibrationState;
    bool sound=true,vibration=true;
    public RectTransform OverlayRoot {get;private set;}
    public RectTransform GameView {get;private set;}
    public bool HasPopup=>popup;
    public string PopupName=>popup?popup.name:"";
    public GameObject TopPopup=>popup;
    public bool BlocksGameplay=>HasPopup||settling||ads&&ads.Busy||intro&&intro.Blocking;
    readonly List<GameObject> stack=new List<GameObject>();
    GameObject popup;
    AudioSource effects;
    RectTransform safe;
    BarragePresentation barrage;
    bool settling;
    int midCount;
    Action finishPendingLevel;
    WaitingOverlay waiting;
    public void Initialize(string productAccount,string country,int hostLevel,Action finishRestoredWin=null){
        if(Initialized)throw new InvalidOperationException("Commercial host already initialized");
        if(string.IsNullOrWhiteSpace(productAccount))throw new ArgumentException("Stable product and account key required");
        SavePrefix="LargeCash."+productAccount;
        sound=PlayerPrefs.GetInt(SavePrefix+".Sound",1)==1;vibration=PlayerPrefs.GetInt(SavePrefix+".Vibration",1)==1;
        service=gameObject.AddComponent<BusinessClient>();service.UserId=productAccount;
        ads=gameObject.AddComponent<AdvertisementGateway>();intro=gameObject.AddComponent<NewbieIntroController>();intro.Initialize(this);
        effects=gameObject.AddComponent<AudioSource>();effects.playOnAwake=false;
        effects.mute=!sound;
        GameText.Configure(country);
        var canvas=new GameObject("LargeCashCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform,false);var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=300;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(750,1334);scaler.matchWidthOrHeight=0;
        OverlayRoot=canvas.GetComponent<RectTransform>();
        safe=new GameObject("CommercialSafeArea",typeof(RectTransform),typeof(ScreenSafeArea)).GetComponent<RectTransform>();safe.SetParent(OverlayRoot,false);
        if(!EventSystem.current){var events=new GameObject("CommercialEventSystem",typeof(EventSystem),typeof(StandaloneInputModule));events.transform.SetParent(transform,false);}
        GameView=Instantiate(Resources.Load<GameObject>("LargeCash/Views/ringsGameView"),safe).GetComponent<RectTransform>();GameView.name="CommercialHUD";
        if(GameView.TryGetComponent<SourceWidget>(out var rootWidget))rootWidget.enabled=false;
        Stretch(GameView);
        // Retain source wallet, task/settings controls and prompt. World gameplay occupies the middle.
        foreach(string name in new[]{"bg","bottom","nav_right_bg"}){var node=Find(GameView,name);if(node)node.gameObject.SetActive(false);}
        popupPrefabs=Resources.LoadAll<GameObject>("LargeCash/Views");
        Canvas.ForceUpdateCanvases();foreach(var w in GameView.GetComponentsInChildren<SourceWidget>(true))if(w.enabled)w.Apply();
        foreach(var g in GameView.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;
        Bind(GameView,"withdraw_btn",OpenWithdrawal);Bind(GameView,"nav_left_bg",OpenWithdrawal);
        Bind(GameView,"btn_set",()=>Open("ringsArrowTaskPopup"));Bind(GameView,"btn_change",()=>Open("ringsCashArrowSettingView"));
        TextAt(GameView,"withdraw_text",GameText.Get("key_ui_withdraw_caption"));
        var caption=Find(GameView,"withdraw_text").GetComponent<Text>();GameText.ApplyFont(caption);GameText.FitSingleLine(caption);
        CashFeedback=gameObject.AddComponent<CashFlightFeedback>();CashFeedback.Initialize(this);
        barrage=gameObject.AddComponent<BarragePresentation>();barrage.Initialize(GameView);barrage.SetRows(new JArray());
        gameObject.AddComponent<CommercialHudLayout>().Initialize(this);
        withdrawGuide=new WithdrawGuideFlow(productAccount);
        var state=LocalProgressStore.Snapshot;
        bool pending=state["rewardPending"]?.Value<bool>()==true;
        bool claimedWin=!pending&&state["pendingRewardPassed"]?.Value<bool>()==true&&state["pendingRewardLevel"]?.Value<int>()==hostLevel&&state["lastSettlementId"]?.ToString().StartsWith("win:",StringComparison.Ordinal)==true;
        if(!pending&&!claimedWin)LocalProgressStore.SetHostLevel(hostLevel);
        currentLevel=hostLevel;
        ApplyUserData((JObject)LocalProgressStore.Handle("UserInfo",null)["data"]);
        Initialized=true;finishPendingLevel=finishRestoredWin;
        if(pending&&state["lastSettlement"]?["data"] is JObject quote){
            bool passed=state["pendingRewardPassed"]?.Value<bool>()==true;
            StartCoroutine(RestoreReward(quote,passed,state["pendingRewardLevel"]?.Value<int>()??hostLevel));
        }
        else if(claimedWin)StartCoroutine(RestoreClaimedWin());
    }
    IEnumerator RestoreClaimedWin(){yield return null;if(withdrawGuide?.HasPendingNext==true)intro.DeferNextLevel(finishPendingLevel);else finishPendingLevel?.Invoke();}
    IEnumerator RestoreReward(JObject quote,bool passed,int level){yield return null;OpenLevelReward(quote,passed,()=>{if(passed)finishPendingLevel?.Invoke();},level);}
    public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    public void SetHostLevel(int level){currentLevel=level;midCount=0;if(!HasPopup)LocalProgressStore.SetHostLevel(level);RefreshMoneyText();}
    public void AcceptedElimination(string eventId,Vector2 screenPosition,bool allowMidReward=true){
        if(!Initialized||BlocksGameplay)return;
        double before=userData?["cash_balance"]?.Value<double>()??0;
        int amount=MoneyIntervalRewards.EliminationCents((decimal)before);
        if(!LocalProgressStore.CreditEvent(eventId,amount))return;
        RectTransformUtility.ScreenPointToWorldPointInRectangle(OverlayRoot,screenPosition,null,out var world);
        CashFeedback.Eliminate(amount,world,before);RefreshUser();
        if(allowMidReward&&++midCount>=GameDefines.BigRewardTrigger){midCount=0;Settle(false,"mid:"+eventId,null);}
    }
    public void CompleteLevel(string stableClearId,Action next){if(!Initialized||settling||HasPopup)return;Settle(true,"win:"+stableClearId,next);}
    void Settle(bool passed,string settlementId,Action next){
        settling=true;ModalChanged?.Invoke(true);var snapshot=LocalProgressStore.Snapshot;
        var payload=new JObject{{"settlement_id",settlementId},{"level_passed",passed?1:0},{"progress_ver",snapshot["progress_ver"]??0},{"arrow_level_id",currentLevel}};
        service.Request("ArrowRewardSettle",payload,response=>{settling=false;var data=(JObject)response["data"];ApplyUserData(data);OpenLevelReward(data,passed,next,currentLevel);},error=>{settling=false;status=error;ShowRequestRetry(()=>Settle(passed,settlementId,next));});
    }
    public void RefreshUser()=>ApplyUserData((JObject)LocalProgressStore.Handle("UserInfo",null)["data"]);
    public void ApplyUserData(JObject value){if(value==null)return;if(userData==null)userData=(JObject)value.DeepClone();else userData.Merge(value,new Newtonsoft.Json.Linq.JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});withdrawGuide?.SyncUser(userData);RefreshMoneyText();UserDataUpdated?.Invoke(userData);}
    public void RefreshMoneyText(){if(!GameView||userData==null)return;TextAt(GameView,"money_text",Money(CashFeedback?CashFeedback.VisibleBalance(userData["cash_balance"]?.Value<double>()??0):userData["cash_balance"]?.Value<double>()??0));TextAt(GameView,"txt_level",GameText.Get("key_ui_level",currentLevel));RefreshBubble();}
    void RefreshBubble(){
        var bubble=Find(GameView,"nav_right_bg");var data=withdrawGuide?.Bubble();if(bubble)bubble.gameObject.SetActive(data!=null);if(data==null)return;
        var args=data["params"] is JArray p?p.Select(v=>(object)("<color=#CF365C>"+v+"</color>")).ToArray():Array.Empty<object>();
        string key=data["key"].Value<string>(),message=GameText.Get(key,args);if(key=="key_guide_banner_cash_line")message=message.Replace(" to withdraw "," to\nwithdraw ");
        var text=Find(GameView,"pop_text").GetComponent<Text>();text.text=message;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
    }
    public void OpenWithdrawal(){withdrawGuide?.Advance("entry","balance");Open("ringsWithMoodView_v2");}
    public bool ContainsPopup(GameObject go)=>go&&(popup==go||stack.Contains(go));
    public void Open(string name){
        var prefab=popupPrefabs.FirstOrDefault(p=>p.name==name);if(!prefab)throw new InvalidOperationException("Missing commercial prefab "+name);
        if(popup)stack.Add(popup);popup=Instantiate(prefab,safe);popup.name=name;var r=popup.GetComponent<RectTransform>();r.anchoredPosition=Vector2.zero;r.sizeDelta=safe.rect.size;
        foreach(var w in popup.GetComponentsInChildren<SourceWidget>(true))w.Apply();
        Bind(popup.transform,"btn_close",Close);Bind(popup.transform,"close",Close);
        // Reward cannot be dismissed from outside: an unclaimed quote must remain resumable.
        if(SourceModalPresentation.HasMask(name))popup.AddComponent<SourceModalPresentation>().Initialize(this,name);
        if(name=="ringsWithMoodView_v2")popup.AddComponent<WithdrawPanel>().Initialize(this);
        if(name=="ringsArrowTaskPopup")popup.AddComponent<TaskPanel>().Initialize(this,popupPrefabs.First(p=>p.name=="ringsArrowTaskItem"));
        if(name=="ringsCashArrowSettingView")ConfigureSettings(popup.transform);
        SourceClickAudio.Attach(popup.transform);ModalChanged?.Invoke(true);
    }
    void ConfigureSettings(Transform page){
        if(SoundState!=null)sound=SoundState();if(VibrationState!=null)vibration=VibrationState();effects.mute=!sound;
        void Toggle(bool audio){if(audio)sound=!sound;else vibration=!vibration;effects.mute=!sound;PlayerPrefs.SetInt(SavePrefix+".Sound",sound?1:0);PlayerPrefs.SetInt(SavePrefix+".Vibration",vibration?1:0);PlayerPrefs.Save();SettingsChanged?.Invoke(sound,vibration);RefreshSettings(page);}
        foreach(string name in new[]{"btn_channel_0","sound_toggle_knob","sound_toggle_mark"})Bind(page,name,()=>Toggle(true));
        foreach(string name in new[]{"img_channel_select_overlay","vibrate_toggle_knob","vibrate_toggle_mark"})Bind(page,name,()=>Toggle(false));
        TextAt(page,"lbl_version_new","v"+Application.version);TextAt(page,"txt_select_account_info","ID: "+(string.IsNullOrEmpty(DisplayUserId)?service.UserId:DisplayUserId));
        Bind(page,"btn_submit",()=>{Open("ringsRestartView");Bind(popup.transform,"btn_restart",()=>{while(popup)Close();RestartRequested?.Invoke();});Bind(popup.transform,"btn_no",Close);});
        var privacy=Find(page,"lbl_privacy_new");if(privacy){privacy.gameObject.SetActive(!string.IsNullOrWhiteSpace(PrivacyUrl));if(privacy.gameObject.activeSelf)Bind(page,"lbl_privacy_new",()=>Application.OpenURL(PrivacyUrl));}
        if(!string.IsNullOrWhiteSpace(SupportUrl))Bind(page,"img_input_account_bg",()=>Application.OpenURL(SupportUrl));
        RefreshSettings(page);
    }
    void RefreshSettings(Transform page){foreach(var pair in new[]{("sound",sound,"btn_channel_0"),("vibrate",vibration,"img_channel_select_overlay")}){foreach(string suffix in new[]{"_toggle_knob","_toggle_mark"}){var node=Find(page,pair.Item1+suffix);if(node){var r=(RectTransform)node;r.anchoredPosition=new Vector2(pair.Item2?216:170,r.anchoredPosition.y);}}var bg=Find(page,pair.Item3);if(bg&&bg.TryGetComponent<Image>(out var image))image.sprite=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/settings_toggle_"+(pair.Item2?"on":"off"));}}
    public void Close()=>ClosePopup(popup);
    public void ClosePopup(GameObject go){
        if(!go)return;if(go.TryGetComponent<RewardPresentation>(out var reward))reward.Dismiss();
        if(go==popup){popup=null;while(stack.Count>0&&!popup){int i=stack.Count-1;popup=stack[i];stack.RemoveAt(i);}}else stack.Remove(go);
        go.SetActive(false);Destroy(go);ModalChanged?.Invoke(BlocksGameplay);RefreshBubble();
    }
    public void OpenTaskReward(JToken task,double amount,double normal,string type,Action completed=null){Open("ringsArrowSettleRewardView");popup.AddComponent<RewardPresentation>().InitializeTask(this,task,amount,normal,type,completed);}
    public void OpenLevelReward(JObject data,bool passed,Action completed,int? level=null){int rewardLevel=level??currentLevel;Open("ringsArrowSettleRewardView");popup.AddComponent<RewardPresentation>().InitializeLevel(this,data,passed,rewardLevel,()=>{if(passed&&rewardLevel==1&&withdrawGuide?.Step=="entry")intro.DeferNextLevel(completed);else completed?.Invoke();});}
    public void RestoreHud(){}
    public void PlayCue(string name){if(SoundState!=null)effects.mute=!SoundState();var clip=GameText.Cue(name);if(clip)effects.PlayOneShot(clip);}
    public void PlayUiClick(bool success=true){if(SoundState!=null)effects.mute=!SoundState();var clip=Resources.Load<AudioClip>("LargeCash/Audio/cocos-module-common/audio/"+(success?"click_common":"click_error"));if(clip&&!effects.mute)effects.PlayOneShot(clip);}
    public IDisposable ShowWaiting(Transform owner){if(!waiting){waiting=Instantiate(Resources.Load<GameObject>("LargeCash/Views/WaitingOverlay"),OverlayRoot).GetComponent<WaitingOverlay>();}return waiting.Acquire(owner);}
    public void ShowRequestRetry(Action retry){AppToast.Show(OverlayRoot,GameText.Get("key_common_network_error"));Open("ringsRestartView");Bind(popup.transform,"btn_restart",()=>{Close();retry();});Bind(popup.transform,"btn_no",Close);}
    public void Handle(string handler,GameObject source){if(handler.IndexOf("close",StringComparison.OrdinalIgnoreCase)>=0)Close();}
    public static Transform Find(Transform root,string name)=>root?root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name):null;
    public static void TextAt(Transform root,string name,string value){var node=Find(root,name);if(node&&node.TryGetComponent<Text>(out var text))text.text=GameText.Literal(value);}
    public static void Bind(Transform root,string name,UnityAction callback){var t=Find(root,name);if(!t)return;var graphic=t.GetComponent<Graphic>();if(!graphic){var hit=t.gameObject.AddComponent<Image>();hit.color=Color.clear;graphic=hit;}graphic.raycastTarget=true;var b=t.GetComponent<Button>()??t.gameObject.AddComponent<Button>();b.targetGraphic=graphic;b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(callback);SourceClickAudio.AttachButton(b);}
    public static string Money(double cents)=>GameText.Money(cents);
    void Update(){if(Initialized&&!HasPopup&&Input.GetKeyDown(KeyCode.Escape))return;if(HasPopup&&Input.GetKeyDown(KeyCode.Escape)&&PopupName!="ringsArrowSettleRewardView")Close();}
}
}
