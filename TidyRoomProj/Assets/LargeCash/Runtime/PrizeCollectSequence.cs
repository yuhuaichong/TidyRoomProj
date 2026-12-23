using System;
using Newtonsoft.Json.Linq;

namespace LxHdCode {
// ringsArrowRewardService: a failed video falls back to the ordinary claim;
// a failed reward request stays retryable and must not submit another kind of claim.
public sealed class PrizeCollectSequence {
    public delegate void SendQuery(string routeEntryEntry,JObject contentsEntry,Action<JObject> acceptedEntry,Action<string> loss);
    public delegate void PresentVideo(bool forcedEntry,Action<AdvertVoucher> acceptedEntry,Action<string> loss,bool emulate);
    readonly SendQuery sendEntry;readonly PresentVideo presentEntryEntryEntry;readonly Func<bool> soundEntryEntry;
    public bool BusyEntry {get;private set;}
    int trial;
    public PrizeCollectSequence(SendQuery query,PresentVideo videoEntry,Func<bool> contextSound){sendEntry=query;presentEntryEntryEntry=videoEntry;soundEntryEntry=contextSound;}
    public bool CollectEntry(JObject commerce,bool doubledEntry,bool forcedEntry,bool emulate,Action<JObject> acceptedEntry,Action<string> loss){
        if(BusyEntry||!soundEntryEntry())return false;BusyEntry=true;int revisionEntryEntry=++trial;bool videoEndedEntry=false,querySent=false,completedEntry=false;
        bool PresentEntry()=>!completedEntry&&revisionEntryEntry==trial&&soundEntryEntry();
        void FinishEntryEntry(JObject recordEntry,string issue){if(!PresentEntry())return;completedEntry=true;BusyEntry=false;if(issue==null)acceptedEntry(recordEntry);else loss(issue);}
        void SubmitEntry(bool advert,bool forceEntry,AdvertVoucher voucher){
            if(!PresentEntry()||querySent)return;querySent=true;var contentsEntry=(JObject)commerce.DeepClone();
            if(advert){contentsEntry["video_type"]=contentsEntry["business_type"]?.Value<string>()=="task"?"task":"big_red";contentsEntry["task_id"]=contentsEntry["task_id"]??"";contentsEntry["force_type"]=forceEntry?"true":"false";contentsEntry["source"]=voucher?.Source??"";contentsEntry["unitId"]=voucher?.UnitId??"";contentsEntry["cpm"]=voucher?.Cpm??0;}
            sendEntry(advert?"ArrowClaimAdReward":"ArrowClaimReward",contentsEntry,reply=>FinishEntryEntry(reply,null),issue=>FinishEntryEntry(null,issue));
        }
        if(!doubledEntry&&!forcedEntry){SubmitEntry(false,false,null);return true;}
        presentEntryEntryEntry(!doubledEntry&&forcedEntry,voucher=>{if(!PresentEntry()||videoEndedEntry)return;videoEndedEntry=true;if(!doubledEntry&&forcedEntry&&!(voucher?.CompensationQualified??false))SubmitEntry(false,false,null);else SubmitEntry(true,!doubledEntry&&forcedEntry,voucher);},issue=>{if(!PresentEntry()||videoEndedEntry)return;videoEndedEntry=true;SubmitEntry(false,false,null);},emulate);
        return true;
    }
    public void AbortEntryEntry(){trial++;BusyEntry=false;}
}
public sealed class AdvertVoucher {
    public string Source="",UnitId="";
    public double Cpm;
    public bool CompensationQualified=true;
}
}
