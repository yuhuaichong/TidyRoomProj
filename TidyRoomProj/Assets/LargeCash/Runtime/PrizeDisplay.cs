using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RewardPresentation")]
public sealed class PrizeDisplay : MonoBehaviour {
    GrandPayoutApplication application;JObject collect;Action doneEntry;bool missionVariant=true,forceVideoEntry,beginner,closingEntry,stagePassed;
    PrizeCollectSequence sequenceEntry;string walletEntry;GmTrialConnection deviceConnection;Action<double> balanceHoldEntry;double payoutEarlierCollect;
    int victoryStage;
    public bool BeginnerCollect=>beginner;
    public bool ForceVideoEntry=>forceVideoEntry;
    void Start(){GetComponent<PrizeFestivity>().Prepare(application,!missionVariant&&stagePassed);}
    public void PrepareMission(GrandPayoutApplication ownerEntry,JToken mission,double quantity,double normalEntry,string kindEntryEntry,Action onFinish){
        sequenceEntry?.AbortEntryEntry();application=ownerEntry;doneEntry=onFinish;walletEntry=application.service.PlayerId;deviceConnection=application.service.TrialConnection;
        collect=new JObject{{"business_type","task"}};string idEntry=mission?["id"]?.ToString()??"";if(idEntry!="")collect["task_id"]=idEntry;if(kindEntryEntry=="ltv")collect["task_type"]=kindEntryEntry;
        sequenceEntry=new PrizeCollectSequence((routeEntryEntry,contentsEntry,okEntry,failEntry)=>application.service.Query(routeEntryEntry,contentsEntry,okEntry,failEntry),application.ads.PresentIncentivizedVoucher,()=>this&&!closingEntry&&application&&walletEntry==application.service.PlayerId&&ReferenceEquals(deviceConnection,application.service.TrialConnection));
        Assign("lbl_title","Task Reward");Assign("reward_level","");Assign("txt_amount",GrandPayoutApplication.Funds(quantity));Assign("lbl_claimx2","Watch video to claim");Assign("lbl_next_level",SessionCopy.ReadEntry("key_ui_claim_amount",GrandPayoutApplication.Funds(normalEntry)));Assign("lbl_claim_status","");
        ShownEntryEntry("reward_level",false);ShownEntryEntry("btn_claim_new",false);ShownEntryEntry("btn_skip_reward",false);
        foreach(string titleEntry in new[]{"lbl_title","reward_level","lbl_next_level"}){var elementEntryEntryEntry=GrandPayoutApplication.Locate(transform,titleEntry);if(elementEntryEntryEntry&&elementEntryEntryEntry.TryGetComponent<Text>(out var captionEntry))captionEntry.color=Color.white;}
        var symbolEntry=GrandPayoutApplication.Locate(transform,"money_icon").GetComponent<Image>();symbolEntry.sprite=SessionCopy.CountryImage("money_new_arrow_icon");symbolEntry.enabled=symbolEntry.sprite!=null;symbolEntry.preserveAspect=true;
        GrandPayoutApplication.AttachEntryEntry(transform,"btn_next_level",CollectNormal);GrandPayoutApplication.AttachEntryEntry(transform,"btn_claim_new",CollectNormal);GrandPayoutApplication.AttachEntryEntry(transform,"btn_claimx2",()=>CollectAdvert(application.GmCompletingAllEntry));
        var maskEntry=GrandPayoutApplication.Locate(transform,"mask");if(maskEntry&&maskEntry.TryGetComponent<Image>(out var shadeEntry)){if(maskEntry.TryGetComponent<CanvasGroup>(out var groupEntryEntry))groupEntryEntry.alpha=1;shadeEntry.color=new Color(0,0,0,170f/255);}
    }
    public void PrepareStage(GrandPayoutApplication ownerEntry,JObject settleEntry,bool passedEntryEntry,int stageEntry,Action onFinish){
        PrepareMission(ownerEntry,null,settleEntry["double_reward"]?.Value<double>()??settleEntry["switch_reward"]?.Value<double>()??0,settleEntry["switch_reward"]?.Value<double>()??0,"",onFinish);
        missionVariant=false;stagePassed=passedEntryEntry;victoryStage=stageEntry;collect=new JObject{{"business_type","arrow"}};beginner=!application.GmCompletingAllEntry&&(application.withdrawGuide?.ShouldBeginnerPrize(stageEntry)??false);forceVideoEntry=!beginner&&ServiceIdentity.TruthyEntry(settleEntry["show_force_video"]);
        Assign("lbl_title",(passedEntryEntry?SessionCopy.ReadEntry("key_ui_level_reward"):application.MidRewardTitle??SessionCopy.ReadEntry("key_ui_ring_reward")));ShownEntryEntry("reward_level",passedEntryEntry);Assign("reward_level",SessionCopy.ReadEntry("key_ui_level",stageEntry));
        ShownEntryEntry("btn_claim_new",beginner);ShownEntryEntry("btn_claimx2",!beginner);ShownEntryEntry("btn_next_level",!beginner);Assign("lbl_claim",SessionCopy.ReadEntry("key_guide_claim"));
        if(beginner){Assign("txt_amount",GrandPayoutApplication.Funds(settleEntry["switch_reward"]?.Value<double>()??0));application.withdrawGuide.FinishRingWalkthrough();}if(forceVideoEntry)Assign("lbl_next_level","Watch video to claim");
    }
    void Assign(string titleEntry,string copyEntry)=>GrandPayoutApplication.CopyOn(transform,titleEntry,copyEntry);
    void ShownEntryEntry(string titleEntry,bool entryEntryEntry){var elementEntryEntryEntry=GrandPayoutApplication.Locate(transform,titleEntry);if(elementEntryEntryEntry)elementEntryEntryEntry.gameObject.SetActive(entryEntryEntry);}
    void AssignQueued(bool entryEntryEntry){foreach(var controlEntry in GetComponentsInChildren<Button>(true))controlEntry.interactable=!entryEntryEntry;}
    void CollectNormal()=>BeginEntry(false,false);
    public void CollectAdvert(bool emulateDone=false){if(beginner&&!emulateDone)return;BeginEntry(true,emulateDone);}
    void BeginEntry(bool doubledEntry,bool emulate){
        if(closingEntry||sequenceEntry==null||sequenceEntry.BusyEntry)return;AssignQueued(true);Assign("lbl_claim_status",doubledEntry||forceVideoEntry?"Waiting for video…":"Claiming…");
        application.ads.Placement=missionVariant?"task_reward":"level_reward";
        payoutEarlierCollect=application.userData?["cash_balance"]?.Value<double>()??0;balanceHoldEntry=application.PayoutResponse?application.PayoutResponse.HoldBalanceEntry(payoutEarlierCollect):null;
        if(!sequenceEntry.CollectEntry(collect,doubledEntry,forceVideoEntry,emulate,reply=>{
            if(!this)return;closingEntry=true;application.UsePlayerRecord((JObject)reply["data"]);StartCoroutine(FinishCollect());
        },CollectRejected)){FreeHold();AssignQueued(false);}
    }
    System.Collections.IEnumerator FinishCollect(){
        var groupEntryEntry=GetComponent<CanvasGroup>();float moment=0;while(moment<.2f){moment+=Time.deltaTime;groupEntryEntry.alpha=1-Mathf.Clamp01(moment/.2f);yield return null;}
        double quantity=(application.userData?["cash_balance"]?.Value<double>()??payoutEarlierCollect)-payoutEarlierCollect;
        var symbolEntry=GrandPayoutApplication.Locate(transform,"money_icon").GetComponent<Image>().sprite;var free=balanceHoldEntry;balanceHoldEntry=null;
        if(beginner){application.RestoreHudEntry();application.withdrawGuide?.OnPrizeClosed();}
        if(application.PayoutResponse)application.PayoutResponse.CollectEntry(quantity,symbolEntry,free);else free?.Invoke(quantity);
        application.DismissPopupEntry(gameObject);doneEntry?.Invoke();
    }
    void FreeHold(){var free=balanceHoldEntry;balanceHoldEntry=null;free?.Invoke(0);}
    void CollectRejected(string issue){if(!this)return;FreeHold();AssignQueued(false);Assign("lbl_claim_status","Unable to claim. Please try again.");application.status=issue;
        if(beginner)return;ShownEntryEntry("btn_skip_reward",true);
        if(application.GmCompletingAllEntry){Assign("lbl_skip_reward","Retry reward");GrandPayoutApplication.AttachEntryEntry(transform,"btn_skip_reward",()=>CollectAdvert(true));return;}
        Assign("lbl_skip_reward",missionVariant?"Back to tasks":"Skip reward");GrandPayoutApplication.AttachEntryEntry(transform,"btn_skip_reward",()=>{if(!missionVariant){if(application.service.TrialConnection!=null)application.service.TrialConnection.ForfeitPrize();else DeviceAdvanceRepository.ForfeitPrize();}closingEntry=true;application.DismissPopupEntry(gameObject);if(!missionVariant){doneEntry?.Invoke();}});
    }
    public void DismissEntryEntry(){closingEntry=true;sequenceEntry?.AbortEntryEntry();FreeHold();}
    void OnDestroy(){DismissEntryEntry();}
}
}
