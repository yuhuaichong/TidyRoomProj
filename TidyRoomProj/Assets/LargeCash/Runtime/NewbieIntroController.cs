using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace LargeCash {
// Source reward -> wallet -> balance -> tier -> back -> banner, with no dependency on ring gameplay.
public sealed class NewbieIntroController : MonoBehaviour {
    LargeCashApp app;WithdrawGuideFlow scope;string token;Action nextLevel;SpotlightGuide guide;IntroCashBanner banner;
    public bool Blocking=>guide||banner||nextLevel!=null;
    public SpotlightGuide Guide=>guide;
    public IntroCashBanner Banner=>banner;
    public void Initialize(LargeCashApp owner){app=owner;}
    bool Current()=>app&&ReferenceEquals(scope,app.withdrawGuide)&&scope.Token==token;
    bool Intro=>scope!=null&&new[]{"entry","balance","tier","back"}.Contains(scope.Step);
    public void DeferNextLevel(Action next){scope=app.withdrawGuide;token=scope?.Token;if(!Intro){next?.Invoke();return;}nextLevel=next;}
    void Update(){
        if(!app||!app.Initialized||app.withdrawGuide==null)return;
        if(!ReferenceEquals(scope,app.withdrawGuide)||scope.Token!=token){if(guide)guide.Close();if(banner)banner.Finish(false);nextLevel=null;scope=app.withdrawGuide;token=scope.Token;}
        if(!scope.Ready)return;scope.ResumeRewardIntro(app.currentLevel);if(guide||banner)return;
        if(app.HasPopup){if(app.PopupName=="ringsWithMoodView_v2"){var page=app.TopPopup.GetComponent<WithdrawPanel>();if(page&&page.ReadyForGuide)PageGuide(page);}return;}
        if(Intro){Show((RectTransform)LargeCashApp.Find(app.GameView,"withdraw_btn"),"key_guide_enter_withdraw",app.OpenWithdrawal);return;}
        if(scope.Step=="done"&&scope.HasPendingNext)FinishIntro();
    }
    void PageGuide(WithdrawPanel page){
        string step=scope.Step,key="",next="";RectTransform target=null;
        if(step=="balance"){target=(RectTransform)LargeCashApp.Find(page.transform,"balance_card");key="key_guide_balance";next="tier";}
        else if(step=="tier"){target=page.SelectFirstGuideTier();key="key_guide_tier";next="back";}
        else if(step=="back"){target=(RectTransform)LargeCashApp.Find(page.transform,"btn_back");key="key_guide_back";}
        if(target)Show(target,key,()=>{if(!Current())return;if(next!="")scope.Advance(step,next);else{scope.Advance("back","done");app.Close();}});
    }
    void Show(RectTransform target,string key,Action action){
        if(!target||guide||banner)return;string step=scope.Step;var go=Instantiate(Resources.Load<GameObject>("LargeCash/Views/ringsNewbieGuide"),app.OverlayRoot);go.name="NewbieGuide";guide=go.AddComponent<SpotlightGuide>();
        guide.Initialize(target,key,()=>Current()&&scope.Step==step&&(key=="key_guide_enter_withdraw"?!app.HasPopup:app.PopupName=="ringsWithMoodView_v2"),action,()=>guide=null);
    }
    void FinishIntro(){var payload=scope.IntroCashBanner();if(payload==null){Complete();return;}Present(payload,Complete);}
    public void ShowHomeBanner(JObject data){if(data==null||!app||banner)return;scope=app.withdrawGuide;token=scope?.Token;if(!Current()||data["token"]?.Value<string>()!=token)return;Present(data,null);}
    void Present(JObject data,Action done){
        var go=Instantiate(Resources.Load<GameObject>("LargeCash/Views/ringsCashBanner"),app.OverlayRoot);go.name="CommercialCashBanner";banner=go.AddComponent<IntroCashBanner>();
        var args=((JArray)data["params"]).Select(v=>(object)v.ToString()).ToArray();string key=data["key"].Value<string>().Replace("_line","");
        banner.Initialize(GameText.Get(key,args),()=>Current()&&!app.HasPopup,completed=>{banner=null;if(completed&&Current()){scope.CommitBanner(data);done?.Invoke();}});
    }
    void Complete(){if(!Current())return;scope.TakePendingNext();var callback=nextLevel;nextLevel=null;callback?.Invoke();}
    void OnDestroy(){if(guide)guide.Close();if(banner)banner.Finish(false);}
}
}
