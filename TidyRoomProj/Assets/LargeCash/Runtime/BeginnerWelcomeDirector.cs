using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace LxHdCode {
// Source reward -> wallet -> balance -> tier -> back -> banner, with no dependency on ring gameplay.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "NewbieIntroController")]
public sealed class BeginnerWelcomeDirector : MonoBehaviour {
    GrandPayoutApplication application;RedeemWalkthroughSequence scopeEntry;string credential;Action followingStage;HighlightWalkthrough walkthrough;WelcomePayoutBanner bannerEntry;
    public bool BlockingEntry=>walkthrough||bannerEntry||followingStage!=null;
    public HighlightWalkthrough Walkthrough=>walkthrough;
    public WelcomePayoutBanner BannerEntry=>bannerEntry;
    public void Prepare(GrandPayoutApplication ownerEntry){application=ownerEntry;}
    bool PresentEntry()=>application&&ReferenceEquals(scopeEntry,application.withdrawGuide)&&scopeEntry.Credential==credential;
    bool Welcome=>scopeEntry!=null&&new[]{"entry","balance","tier","back"}.Contains(scopeEntry.PhaseEntryEntry);
    public void DeferFollowingStage(Action following){scopeEntry=application.withdrawGuide;credential=scopeEntry?.Credential;if(!Welcome){following?.Invoke();return;}followingStage=following;}
    void Update(){
        if(!application||!application.InitializedEntry||application.withdrawGuide==null)return;
        if(!ReferenceEquals(scopeEntry,application.withdrawGuide)||scopeEntry.Credential!=credential){if(walkthrough)walkthrough.DismissEntry();if(bannerEntry)bannerEntry.FinishEntryEntry(false);followingStage=null;scopeEntry=application.withdrawGuide;credential=scopeEntry.Credential;}
        if(!scopeEntry.Prepared)return;scopeEntry.ResumePrizeWelcome(application.currentLevel);if(walkthrough||bannerEntry)return;
        if(application.ContainsPopupEntryEntry){if(application.PopupTitle=="ringsWithMoodView_v2"){var pageEntry=application.UpperPopup.GetComponent<RedeemPane>();if(pageEntry&&pageEntry.PreparedRegardingWalkthrough)PageWalkthrough(pageEntry);}return;}
        if(Welcome){PresentEntryEntryEntry((RectTransform)GrandPayoutApplication.Locate(application.SessionPanel,"withdraw_btn"),"key_guide_enter_withdraw",application.EnterRedemption);return;}
        if(scopeEntry.PhaseEntryEntry=="done"&&scopeEntry.ContainsQueuedFollowing)FinishWelcome();
    }
    void PageWalkthrough(RedeemPane pageEntry){
        string phaseEntryEntry=scopeEntry.PhaseEntryEntry,codeEntry="",following="";RectTransform destinationEntryEntry=null;
        if(phaseEntryEntry=="balance"){destinationEntryEntry=(RectTransform)GrandPayoutApplication.Locate(pageEntry.transform,"balance_card");codeEntry="key_guide_balance";following="tier";}
        else if(phaseEntryEntry=="tier"){destinationEntryEntry=pageEntry.SelectEarliestWalkthroughTier();codeEntry="key_guide_tier";following="back";}
        else if(phaseEntryEntry=="back"){destinationEntryEntry=(RectTransform)GrandPayoutApplication.Locate(pageEntry.transform,"btn_back");codeEntry="key_guide_back";}
        if(destinationEntryEntry)PresentEntryEntryEntry(destinationEntryEntry,codeEntry,()=>{if(!PresentEntry())return;if(following!="")scopeEntry.AdvanceEntry(phaseEntryEntry,following);else{scopeEntry.AdvanceEntry("back","done");application.DismissEntry();}});
    }
    void PresentEntryEntryEntry(RectTransform destinationEntryEntry,string codeEntry,Action actionEntry){
        if(!destinationEntryEntry||walkthrough||bannerEntry)return;string phaseEntryEntry=scopeEntry.PhaseEntryEntry;var goEntry=Instantiate(Resources.Load<GameObject>("LargeCash/Views/ringsNewbieGuide"),application.LayerBase);goEntry.name="NewbieGuide";walkthrough=goEntry.GetComponent<HighlightWalkthrough>();
        walkthrough.Prepare(destinationEntryEntry,codeEntry,()=>PresentEntry()&&scopeEntry.PhaseEntryEntry==phaseEntryEntry&&(codeEntry=="key_guide_enter_withdraw"?!application.ContainsPopupEntryEntry:application.PopupTitle=="ringsWithMoodView_v2"),actionEntry,()=>walkthrough=null);
    }
    void FinishWelcome(){var contentsEntry=scopeEntry.WelcomePayoutBanner();if(contentsEntry==null){FinishEntry();return;}PresentEntryEntry(contentsEntry,FinishEntry);}
    public void PresentHomeBanner(JObject recordEntry){if(recordEntry==null||!application||bannerEntry)return;scopeEntry=application.withdrawGuide;credential=scopeEntry?.Credential;if(!PresentEntry()||recordEntry["token"]?.Value<string>()!=credential)return;PresentEntryEntry(recordEntry,null);}
    void PresentEntryEntry(JObject recordEntry,Action doneEntryEntry){
        var goEntry=Instantiate(Resources.Load<GameObject>("LargeCash/Views/ringsCashBanner"),application.LayerBase);goEntry.name="CommercialCashBanner";bannerEntry=goEntry.GetComponent<WelcomePayoutBanner>();
        var argsEntry=((JArray)recordEntry["params"]).Select(vEntry=>(object)vEntry.ToString()).ToArray();string codeEntry=recordEntry["key"].Value<string>().Replace("_line","");
        bannerEntry.Prepare(SessionCopy.ReadEntry(codeEntry,argsEntry),()=>PresentEntry()&&!application.ContainsPopupEntryEntry,doneEntry=>{bannerEntry=null;if(doneEntry&&PresentEntry()){scopeEntry.CommitBannerEntry(recordEntry);doneEntryEntry?.Invoke();}});
    }
    void FinishEntry(){if(!PresentEntry())return;scopeEntry.TakeQueuedFollowing();var handlerEntry=followingStage;followingStage=null;handlerEntry?.Invoke();}
    void OnDestroy(){if(walkthrough)walkthrough.DismissEntry();if(bannerEntry)bannerEntry.FinishEntryEntry(false);}
}
}
