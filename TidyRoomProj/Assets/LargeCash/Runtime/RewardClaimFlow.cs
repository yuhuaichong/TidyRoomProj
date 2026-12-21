using System;
using Newtonsoft.Json.Linq;

namespace LargeCash {
// ringsArrowRewardService: a failed video falls back to the ordinary claim;
// a failed reward request stays retryable and must not submit another kind of claim.
public sealed class RewardClaimFlow {
    public delegate void SendRequest(string route,JObject payload,Action<JObject> success,Action<string> failure);
    public delegate void ShowVideo(bool forced,Action<AdReceipt> success,Action<string> failure,bool simulate);
    readonly SendRequest send;readonly ShowVideo show;readonly Func<bool> valid;
    public bool Busy {get;private set;}
    int attempt;
    public RewardClaimFlow(SendRequest request,ShowVideo video,Func<bool> contextValid){send=request;show=video;valid=contextValid;}
    public bool Claim(JObject business,bool doubled,bool forced,bool simulate,Action<JObject> success,Action<string> failure){
        if(Busy||!valid())return false;Busy=true;int version=++attempt;bool videoEnded=false,requestSent=false,finished=false;
        bool Current()=>!finished&&version==attempt&&valid();
        void Finish(JObject data,string error){if(!Current())return;finished=true;Busy=false;if(error==null)success(data);else failure(error);}
        void Submit(bool ad,bool force,AdReceipt receipt){
            if(!Current()||requestSent)return;requestSent=true;var payload=(JObject)business.DeepClone();
            if(ad){payload["video_type"]=payload["business_type"]?.Value<string>()=="task"?"task":"big_red";payload["task_id"]=payload["task_id"]??"";payload["force_type"]=force?"true":"false";payload["source"]=receipt?.Source??"";payload["unitId"]=receipt?.UnitId??"";payload["cpm"]=receipt?.Cpm??0;}
            send(ad?"ArrowClaimAdReward":"ArrowClaimReward",payload,response=>Finish(response,null),error=>Finish(null,error));
        }
        if(!doubled&&!forced){Submit(false,false,null);return true;}
        show(!doubled&&forced,receipt=>{if(!Current()||videoEnded)return;videoEnded=true;if(!doubled&&forced&&!(receipt?.CompensationQualified??false))Submit(false,false,null);else Submit(true,!doubled&&forced,receipt);},error=>{if(!Current()||videoEnded)return;videoEnded=true;Submit(false,false,null);},simulate);
        return true;
    }
    public void Cancel(){attempt++;Busy=false;}
}
public sealed class AdReceipt {
    public string Source="",UnitId="";
    public double Cpm;
    public bool CompensationQualified=true;
}
}
