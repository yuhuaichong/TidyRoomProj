using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LxHdCode {
// Source: ringsWithMoodView's channel, bind, receipt and final preflight chain.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WithdrawalCoordinator")]
public sealed class RedemptionOrganizer : MonoBehaviour {
    GrandPayoutApplication application;RedeemPane pageEntry;bool busyEntry,executingEntry;Action financialDeadlineEntryEntry;float financialDeadlineEntry;
    public bool BusyEntry=>busyEntry||executingEntry;
    bool PresentEntry=>this&&pageEntry&&pageEntry.ContextPresent;
    public void Prepare(GrandPayoutApplication ownerEntry,RedeemPane panelEntry){application=ownerEntry;pageEntry=panelEntry;}
    void AssignBusy(bool entryEntryEntry){busyEntry=entryEntryEntry;if(PresentEntry)pageEntry.RenewControls();}
    void MessageEntry(string codeEntry)=>Notification(SessionCopy.ReadEntry(codeEntry));
    void Notification(string copyEntry){if(PresentEntry)ApplicationMessage.PresentEntryEntryEntry(GetComponentInParent<Canvas>().transform,copyEntry);}
    static bool AcceptedEntry(JObject reply)=>RedeemWalkthroughSequence.Ordinal(reply?["code"])==1;
    static bool StreamReply(JObject reply){var tagEntry=RedeemWalkthroughSequence.Ordinal(reply?["code"]);return reply?["data"]!=null&&(!tagEntry.HasValue||tagEntry==1);}
    public static JObject PickLink(JToken valuesEntry,JArray channelsEntry,JObject preferredEntry=null){
        if(!(valuesEntry is JArray bindingsEntry))return null;var wantedEntry=preferredEntry==null?null:RedemptionLink.LocateStream(preferredEntry,channelsEntry);if(preferredEntry!=null&&wantedEntry==null)return null;
        foreach(var linkEntry in bindingsEntry.OfType<JObject>()){var stream=RedemptionLink.LocateStream(linkEntry,channelsEntry);if(stream!=null&&(wantedEntry==null||ReferenceEquals(wantedEntry,stream)))return RedemptionLink.CombineStream(linkEntry,stream);}return null;
    }
    public void BeginEntry(JObject chosen){
        if(!PresentEntry||BusyEntry||chosen==null)return;string idEntry=RedeemWalkthroughSequence.TierIdEntry(chosen);AssignBusy(true);
        pageEntry.ReloadEntry(okEntry=>{if(!PresentEntry)return;if(!okEntry){AssignBusy(false);return;}var objectEntry=pageEntry.LocateOption(idEntry);if(objectEntry==null){AssignBusy(false);return;}if(application.withdrawGuide.ActionEntry(objectEntry,pageEntry.CheckOld,pageEntry.BalanceEntry,false)=="WAIT"){AssignBusy(false);MessageEntry("key_withdraw_cond_not_met");return;}
            application.service.Query("WithdrawChannels",null,reply=>{if(!PresentEntry)return;AssignBusy(false);if(!StreamReply(reply)){MessageEntry("key_common_network_error");return;}var recordEntry=reply["data"] as JObject??new JObject{{"list",reply["data"].DeepClone()}};var channelsEntry=RedemptionLink.ExtractStreamSequence(recordEntry);if(channelsEntry.Count==0){MessageEntry("key_ui_channels_unavailable");return;}var freshEntry=pageEntry.LocateOption(idEntry);if(freshEntry==null||application.withdrawGuide.ActionEntry(freshEntry,pageEntry.CheckOld,pageEntry.BalanceEntry,false)=="WAIT"){MessageEntry("key_withdraw_cond_not_met");return;}var linkEntry=PickLink(application.userData["tx_bind_info"],channelsEntry);if(linkEntry!=null)EnterAdvance(freshEntry,linkEntry);else PresentWallet(freshEntry,recordEntry,null);},issue=>{if(PresentEntry){AssignBusy(false);MessageEntry("key_common_network_error");}});
        });
    }
    void PresentWallet(JObject objectEntry,JObject channelsEntry,JObject initialEntry){
        if(!PresentEntry)return;application.EnterEntryEntry("ringsCashArrowSetView");var elementEntryEntryEntry=application.UpperPopup;if(!elementEntryEntryEntry||elementEntryEntryEntry.name!="ringsCashArrowSetView")return;var formEntry=elementEntryEntryEntry.GetComponent<RedemptionWalletPane>();
        formEntry.Prepare(application,channelsEntry,initialEntry,()=>PresentEntry,(entryEntry,doneEntryEntry)=>{
            if(!PresentEntry||BusyEntry){doneEntryEntry(false);return;}AssignBusy(true);
            application.service.Query("BindTxAccount",RedemptionLink.AssembleQuery(entryEntry),reply=>{if(!PresentEntry){doneEntryEntry(false);return;}AssignBusy(false);if(!AcceptedEntry(reply)){Notification(reply?["message"]?.ToString()??SessionCopy.ReadEntry("key_cash_check_bind_failed"));doneEntryEntry(false);return;}var linkEntry=ReconcileLink(reply,entryEntry);doneEntryEntry(true);if(formEntry&&application.ContainsPopupEntry(elementEntryEntryEntry)){application.DismissPopupEntry(elementEntryEntryEntry);PresentConfirmation(objectEntry,channelsEntry,linkEntry,entryEntry);}},issue=>{if(PresentEntry){AssignBusy(false);MessageEntry("key_common_network_error");}doneEntryEntry(false);});
        });
    }
    JObject ReconcileLink(JObject reply,JObject entryEntry){
        var returnedEntry=reply?["data"]?["tx_bind_info"] as JArray;var bindingsEntry=(JArray)(returnedEntry??application.userData["tx_bind_info"] as JArray??new JArray()).DeepClone();int offsetEntry=bindingsEntry.ToList().FindIndex(linkEntry=>RedemptionLink.LocateStream(linkEntry,new JArray(entryEntry.DeepClone()))!=null);var entryEntryEntry=offsetEntry>=0&&returnedEntry!=null?RedemptionLink.CombineStream((JObject)bindingsEntry[offsetEntry],entryEntry):(JObject)entryEntry.DeepClone();entryEntryEntry.Remove("_input_data");if(offsetEntry>=0)bindingsEntry[offsetEntry]=entryEntryEntry;else bindingsEntry.Add(entryEntryEntry);application.UsePlayerRecord(new JObject{{"tx_bind_info",bindingsEntry}});return (JObject)entryEntryEntry.DeepClone();
    }
    void PresentConfirmation(JObject objectEntry,JObject channelsEntry,JObject linkEntry,JObject entryEntry){
        if(!PresentEntry)return;application.EnterEntryEntry("ringsCashArrowCheckView");var elementEntryEntryEntry=application.UpperPopup;if(!elementEntryEntryEntry||elementEntryEntryEntry.name!="ringsCashArrowCheckView")return;
        elementEntryEntryEntry.GetComponent<RedemptionApprovePane>().Prepare(application,channelsEntry,linkEntry,()=>PresentEntry,()=>PresentWallet(objectEntry,channelsEntry,entryEntry),()=>{
            if(!PresentEntry||BusyEntry)return;AssignBusy(true);string idEntry=RedeemWalkthroughSequence.TierIdEntry(objectEntry);pageEntry.ReloadEntry(okEntry=>{if(!PresentEntry)return;AssignBusy(false);if(!okEntry)return;var freshEntry=pageEntry.LocateOption(idEntry);if(freshEntry==null||application.withdrawGuide.ActionEntry(freshEntry,pageEntry.CheckOld,pageEntry.BalanceEntry,true)=="WAIT"){MessageEntry("key_withdraw_cond_not_met");return;}var attached=PickLink(application.userData["tx_bind_info"],RedemptionLink.ExtractStreamSequence(channelsEntry),linkEntry);EnterAdvance(freshEntry,attached!=null&&RedemptionLink.SameWallet(linkEntry,attached)?attached:linkEntry);});
        });
    }
    public void EnterAdvance(JObject chosen,JObject linkEntry,bool suppressApprove=false){
        if(!PresentEntry||application.withdrawGuide.ActionEntry(chosen,pageEntry.CheckOld,pageEntry.BalanceEntry,linkEntry!=null)=="WAIT")return;
        var sequenceEntry=application.withdrawGuide;bool earliest=sequenceEntry.CheckEarliest(chosen);string idEntry=RedeemWalkthroughSequence.TierIdEntry(chosen);double? funds=RedeemWalkthroughSequence.Ordinal(chosen["money"]);var dataEntry=sequenceEntry.GateData(chosen,pageEntry.CheckOld,pageEntry.BalanceEntry);string credential=dataEntry["token"].Value<string>();dataEntry["confirm"]=dataEntry["confirm"].Value<bool>()&&linkEntry!=null&&!suppressApprove;
        bool CheckPresent(){if(!PresentEntry||!ReferenceEquals(sequenceEntry,application.withdrawGuide)||(earliest?sequenceEntry.Credential!=credential:sequenceEntry.CheckEarliest(chosen)))return false;var freshEntry=earliest?sequenceEntry.StatusEntry["snapshot"] as JObject:pageEntry.LocateOption(idEntry);return RedeemWalkthroughSequence.BackendCondition(freshEntry)==dataEntry["revealStatus"].Value<int>()&&RedeemWalkthroughSequence.Ordinal(freshEntry?["money"])==funds&&RedeemWalkthroughSequence.GateMetEntry(freshEntry,0,pageEntry.CheckOld,pageEntry.BalanceEntry);}
        if(!CheckPresent())return;application.EnterEntryEntry("ringsWithdrawGateGuide");var elementEntryEntryEntry=application.UpperPopup;if(!elementEntryEntryEntry||elementEntryEntryEntry.name!="ringsWithdrawGateGuide")return;
        elementEntryEntryEntry.GetComponent<RedemptionVoucherPane>().Prepare(application,dataEntry,CheckPresent,stageEntryEntry=>{bool approved=!earliest||sequenceEntry.StampRevealed(stageEntryEntry,credential);if(PresentEntry)pageEntry.RenewControls();return approved;},titleEntry=>{if(earliest)sequenceEntry.StampGateSeen(titleEntry,credential);},()=>{
            if(!PresentEntry)return;var bannerEntry=earliest?sequenceEntry.BannerLaterReveal(sequenceEntry.StatusEntry["snapshot"] as JObject,pageEntry.CheckOld,pageEntry.BalanceEntry):null;application.DismissPopupEntry(pageEntry.gameObject);if(bannerEntry!=null)application.intro.PresentHomeBanner(bannerEntry);
        },doneEntryEntry=>{if(dataEntry["confirm"].Value<bool>()&&CheckPresent())ExecuteEntry(chosen,linkEntry,elementEntryEntryEntry,credential,earliest,doneEntryEntry);else doneEntryEntry(false);});
    }
    void ExecuteEntry(JObject chosen,JObject linkEntry,GameObject voucher,string credential,bool earliest,Action<bool> doneEntry){
        var sequenceEntry=application.withdrawGuide;string idEntry=RedeemWalkthroughSequence.TierIdEntry(chosen);bool endedEntry=false;
        bool ScopeEntry()=>PresentEntry&&ReferenceEquals(sequenceEntry,application.withdrawGuide)&&earliest==sequenceEntry.CheckEarliest(chosen)&&(!earliest||sequenceEntry.Credential==credential);
        void FinishEntryEntry(bool okEntry){if(endedEntry)return;endedEntry=true;financialDeadlineEntryEntry=null;executingEntry=false;if(PresentEntry)pageEntry.RenewControls();doneEntry(okEntry);}
        void RejectEntry(){if(!endedEntry){MessageEntry("key_withdraw_cond_not_met");FinishEntryEntry(false);}}
        if(executingEntry||linkEntry==null||idEntry==""||!ScopeEntry()){doneEntry(false);return;}executingEntry=true;pageEntry.RenewControls();
        pageEntry.ReloadEntry(okEntry=>{if(endedEntry)return;if(!okEntry||!ScopeEntry()){RejectEntry();return;}var freshEntry=pageEntry.LocateOption(idEntry);int revisionEntry=pageEntry.RevisionEntry;
            if(freshEntry==null||RedeemWalkthroughSequence.Ordinal(freshEntry["money"])!=RedeemWalkthroughSequence.Ordinal(chosen["money"])||RedeemWalkthroughSequence.BackendCondition(freshEntry)!=4||!RedeemWalkthroughSequence.GateMetEntry(freshEntry,0,pageEntry.CheckOld,pageEntry.BalanceEntry)||!(application.userData["tx_bind_info"] is JArray)){RejectEntry();return;}
            var accountsEntry=application.userData["tx_bind_info"].DeepClone();
            application.service.Query("WithdrawChannels",null,reply=>{if(endedEntry)return;if(!ScopeEntry()||pageEntry.RevisionEntry!=revisionEntry||!StreamReply(reply)||!RedeemWalkthroughSequence.GateMetEntry(freshEntry,0,pageEntry.CheckOld,pageEntry.BalanceEntry)){RejectEntry();return;}var attached=PickLink(accountsEntry,RedemptionLink.ExtractStreamSequence(reply["data"]),linkEntry);if(attached==null||!RedemptionLink.SameWallet(linkEntry,attached)){RejectEntry();return;}var tierEntry=freshEntry["tx_id"]??freshEntry["id"];if(tierEntry==null||tierEntry.Type==JTokenType.Null||tierEntry.ToString()==""){RejectEntry();return;}
                financialDeadlineEntry=Time.unscaledTime+20;financialDeadlineEntryEntry=()=>{MessageEntry("key_common_network_error");FinishEntryEntry(false);};
                application.service.Query("WithdrawCash",new JObject{{"tx_id",tierEntry.DeepClone()},{"channel",attached["channel"]?.DeepClone()??new JValue("")},{"sub_channel",attached["sub_channel"]?.DeepClone()??new JValue("")}},outcomeEntry=>{
                    if(endedEntry)return;if(!ScopeEntry()){FinishEntryEntry(false);return;}if(AcceptedEntry(outcomeEntry)){if(earliest){sequenceEntry.Reconcile(freshEntry,pageEntry.CheckOld,pageEntry.BalanceEntry);sequenceEntry.FinishTier(credential);}if(outcomeEntry["data"] is JObject playerEntryEntry)application.UsePlayerRecord(playerEntryEntry);MessageEntry("key_cash_check_withdraw_success");if(voucher)application.DismissPopupEntry(voucher);FinishEntryEntry(true);pageEntry.Fetch();}else{Notification(outcomeEntry?["message"]?.ToString()??SessionCopy.ReadEntry("key_cash_check_withdraw_failed"));FinishEntryEntry(false);pageEntry.Fetch();}
                },issue=>{if(endedEntry)return;if(PresentEntry)MessageEntry("key_common_network_error");FinishEntryEntry(false);if(PresentEntry)pageEntry.Fetch();});
            },issue=>RejectEntry());
        });
    }
    void Update(){if(financialDeadlineEntryEntry!=null&&Time.unscaledTime>=financialDeadlineEntry){var actionEntry=financialDeadlineEntryEntry;financialDeadlineEntryEntry=null;actionEntry();}}
}
}
