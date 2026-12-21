using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
public sealed class RewardPresentation : MonoBehaviour {
    LargeCashApp app;JObject claim;Action completed;bool taskMode=true,forceVideo,newbie,closing,levelPassed;
    RewardClaimFlow flow;string account;GmTestSession localSession;Action<double> balanceHold;double cashBeforeClaim;
    int winLevel;
    public bool NewbieClaim=>newbie;
    public bool ForceVideo=>forceVideo;
    void Start(){gameObject.AddComponent<RewardCelebration>().Initialize(app,!taskMode&&levelPassed);}
    public void InitializeTask(LargeCashApp owner,JToken task,double amount,double normal,string type,Action onComplete){
        flow?.Cancel();app=owner;completed=onComplete;account=app.service.UserId;localSession=app.service.TestSession;
        claim=new JObject{{"business_type","task"}};string id=task?["id"]?.ToString()??"";if(id!="")claim["task_id"]=id;if(type=="ltv")claim["task_type"]=type;
        flow=new RewardClaimFlow((route,payload,ok,fail)=>app.service.Request(route,payload,ok,fail),app.ads.ShowRewardedReceipt,()=>this&&!closing&&app&&account==app.service.UserId&&ReferenceEquals(localSession,app.service.TestSession));
        Set("lbl_title","Task Reward");Set("reward_level","");Set("txt_amount",LargeCashApp.Money(amount));Set("lbl_claimx2","Watch video to claim");Set("lbl_next_level",GameText.Get("key_ui_claim_amount",LargeCashApp.Money(normal)));Set("lbl_claim_status","");
        Visible("reward_level",false);Visible("btn_claim_new",false);Visible("btn_skip_reward",false);
        foreach(string name in new[]{"lbl_title","reward_level","lbl_next_level"}){var node=LargeCashApp.Find(transform,name);if(node&&node.TryGetComponent<Text>(out var label))label.color=Color.white;}
        var icon=LargeCashApp.Find(transform,"money_icon").GetComponent<Image>();icon.sprite=GameText.CountrySprite("money_new_arrow_icon");icon.enabled=icon.sprite!=null;icon.preserveAspect=true;
        LargeCashApp.Bind(transform,"btn_next_level",ClaimNormal);LargeCashApp.Bind(transform,"btn_claim_new",ClaimNormal);LargeCashApp.Bind(transform,"btn_claimx2",()=>ClaimAd(app.GmCompletingAll));
        var mask=LargeCashApp.Find(transform,"mask");if(mask&&mask.TryGetComponent<Image>(out var shade)){if(mask.TryGetComponent<CanvasGroup>(out var group))group.alpha=1;shade.color=new Color(0,0,0,170f/255);}
    }
    public void InitializeLevel(LargeCashApp owner,JObject settle,bool passed,int level,Action onComplete){
        InitializeTask(owner,null,settle["double_reward"]?.Value<double>()??settle["switch_reward"]?.Value<double>()??0,settle["switch_reward"]?.Value<double>()??0,"",onComplete);
        taskMode=false;levelPassed=passed;winLevel=level;claim=new JObject{{"business_type","arrow"}};newbie=!app.GmCompletingAll&&(app.withdrawGuide?.ShouldNewbieReward(level)??false);forceVideo=!newbie&&ServiceProfile.Truthy(settle["show_force_video"]);
        Set("lbl_title",(passed?GameText.Get("key_ui_level_reward"):app.MidRewardTitle??GameText.Get("key_ui_ring_reward")));Visible("reward_level",passed);Set("reward_level",GameText.Get("key_ui_level",level));
        Visible("btn_claim_new",newbie);Visible("btn_claimx2",!newbie);Visible("btn_next_level",!newbie);Set("lbl_claim",GameText.Get("key_guide_claim"));
        if(newbie){Set("txt_amount",LargeCashApp.Money(settle["switch_reward"]?.Value<double>()??0));app.withdrawGuide.CompleteRingGuide();}if(forceVideo)Set("lbl_next_level","Watch video to claim");
    }
    void Set(string name,string text)=>LargeCashApp.TextAt(transform,name,text);
    void Visible(string name,bool value){var node=LargeCashApp.Find(transform,name);if(node)node.gameObject.SetActive(value);}
    void SetPending(bool value){foreach(var button in GetComponentsInChildren<Button>(true))button.interactable=!value;}
    void ClaimNormal()=>Begin(false,false);
    public void ClaimAd(bool simulateCompleted=false){if(newbie&&!simulateCompleted)return;Begin(true,simulateCompleted);}
    void Begin(bool doubled,bool simulate){
        if(closing||flow==null||flow.Busy)return;SetPending(true);Set("lbl_claim_status",doubled||forceVideo?"Waiting for video…":"Claiming…");
        app.ads.Placement=taskMode?"task_reward":"level_reward";
        cashBeforeClaim=app.userData?["cash_balance"]?.Value<double>()??0;balanceHold=app.CashFeedback?app.CashFeedback.HoldBalance(cashBeforeClaim):null;
        if(!flow.Claim(claim,doubled,forceVideo,simulate,response=>{
            if(!this)return;closing=true;app.ApplyUserData((JObject)response["data"]);StartCoroutine(FinishClaim());
        },ClaimFailed)){ReleaseHold();SetPending(false);}
    }
    System.Collections.IEnumerator FinishClaim(){
        var group=GetComponent<CanvasGroup>();if(!group)group=gameObject.AddComponent<CanvasGroup>();float time=0;while(time<.2f){time+=Time.deltaTime;group.alpha=1-Mathf.Clamp01(time/.2f);yield return null;}
        double amount=(app.userData?["cash_balance"]?.Value<double>()??cashBeforeClaim)-cashBeforeClaim;
        var icon=LargeCashApp.Find(transform,"money_icon").GetComponent<Image>().sprite;var release=balanceHold;balanceHold=null;
        if(newbie){app.RestoreHud();app.withdrawGuide?.OnRewardClosed();}
        if(app.CashFeedback)app.CashFeedback.Claim(amount,icon,release);else release?.Invoke(amount);
        app.ClosePopup(gameObject);completed?.Invoke();
    }
    void ReleaseHold(){var release=balanceHold;balanceHold=null;release?.Invoke(0);}
    void ClaimFailed(string error){if(!this)return;ReleaseHold();SetPending(false);Set("lbl_claim_status","Unable to claim. Please try again.");app.status=error;
        if(newbie)return;Visible("btn_skip_reward",true);
        if(app.GmCompletingAll){Set("lbl_skip_reward","Retry reward");LargeCashApp.Bind(transform,"btn_skip_reward",()=>ClaimAd(true));return;}
        Set("lbl_skip_reward",taskMode?"Back to tasks":"Skip reward");LargeCashApp.Bind(transform,"btn_skip_reward",()=>{if(!taskMode){if(app.service.TestSession!=null)app.service.TestSession.ForfeitReward();else LocalProgressStore.ForfeitReward();}closing=true;app.ClosePopup(gameObject);if(!taskMode){completed?.Invoke();}});
    }
    public void Dismiss(){closing=true;flow?.Cancel();ReleaseHold();}
    void OnDestroy(){Dismiss();}
}
}
