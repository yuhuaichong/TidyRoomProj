using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Source setupCelebration/playEnterAnim/update from ringsArrowSettleRewardView.
[DefaultExecutionOrder(200)]
public sealed class RewardCelebration : MonoBehaviour {
    RectTransform content,money;CanvasGroup contentAlpha,moneyAlpha;Vector2 contentOrigin,moneyOrigin;Vector3 moneyScale;
    SourceWidget contentWidget;bool align;float age;
    public float CelebrationTime {get;private set;}
    public bool Entering=>age<.78f;
    public RewardPaperGraphic Paper {get;private set;}
    public RewardSparklesGraphic Sparkles {get;private set;}
    public void Initialize(LargeCashApp app,bool passed){
        content=LargeCashApp.Find(transform,"content") as RectTransform;money=LargeCashApp.Find(transform,"money_icon") as RectTransform;
        if(!content||!money)return;
        contentOrigin=content.anchoredPosition;moneyOrigin=money.anchoredPosition;moneyScale=money.localScale;
        contentWidget=content.GetComponent<SourceWidget>();align=contentWidget&&contentWidget.enabled;if(contentWidget)contentWidget.enabled=false;
        contentAlpha=Group(content);moneyAlpha=Group(money);contentAlpha.alpha=moneyAlpha.alpha=0;
        content.anchoredPosition=contentOrigin+Vector2.up*28;money.anchoredPosition=moneyOrigin-Vector2.up*55;money.localScale=moneyScale*.42f;money.localEulerAngles=new Vector3(0,0,-9);
        var glow=LargeCashApp.Find(transform,"bg_glow");if(glow){if(glow.TryGetComponent<Image>(out var image))image.enabled=false;Group(glow).alpha=180f/255;glow.localEulerAngles=Vector3.zero;var halo=new GameObject("RewardHalo",typeof(RectTransform),typeof(RewardHaloGraphic));halo.transform.SetParent(glow,false);halo.GetComponent<RectTransform>().sizeDelta=new Vector2(448,448);halo.GetComponent<RewardHaloGraphic>().raycastTarget=false;}
        var confetti=LargeCashApp.Find(transform,"confetti");if(!confetti){confetti=new GameObject("confetti",typeof(RectTransform)).transform;confetti.SetParent(transform,false);}confetti.gameObject.SetActive(true);confetti.localPosition=Vector3.zero;confetti.localScale=Vector3.one;if(confetti.TryGetComponent<Image>(out var oldPaper))oldPaper.enabled=false;Group(confetti).alpha=1;
        confetti.SetSiblingIndex(Mathf.Min(2,transform.childCount-1));content.SetAsLastSibling();
        var paper=new GameObject("CelebrationPaper",typeof(RectTransform),typeof(RewardPaperGraphic));paper.transform.SetParent(confetti,false);Paper=paper.GetComponent<RewardPaperGraphic>();Paper.raycastTarget=false;Paper.Initialize((RectTransform)transform);
        var sparkle=new GameObject("MoneySparkles",typeof(RectTransform),typeof(RewardSparklesGraphic));sparkle.transform.SetParent(content,false);sparkle.transform.SetSiblingIndex(money.GetSiblingIndex()+1);Sparkles=sparkle.GetComponent<RewardSparklesGraphic>();Sparkles.raycastTarget=false;Sparkles.money=money;
        app.PlayCue(passed?"rr_sfx_level_complete_2":"arrow_sfx_reward_chime");
    }
    static CanvasGroup Group(Transform node){var group=node.GetComponent<CanvasGroup>();if(!group)group=node.gameObject.AddComponent<CanvasGroup>();return group;}
    static float BackOut(float t){t-=1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
    static float CubicOut(float t)=>1-Mathf.Pow(1-t,3);
    void LateUpdate(){if(!content||!money)return;float dt=Time.deltaTime;age+=dt;CelebrationTime+=Mathf.Min(dt,.05f);
        if(age<.3f){float t=BackOut(Mathf.Clamp01(age/.3f));content.anchoredPosition=contentOrigin+Vector2.up*(28*(1-t));contentAlpha.alpha=Mathf.Clamp01(t);}else{content.anchoredPosition=contentOrigin;contentAlpha.alpha=1;if(contentWidget)contentWidget.enabled=align;}
        if(age<.08f)moneyAlpha.alpha=0;
        else if(age<.48f){float t=CubicOut((age-.08f)/.4f);moneyAlpha.alpha=t;money.anchoredPosition=moneyOrigin+Vector2.up*Mathf.Lerp(-55,14,t);money.localScale=moneyScale*Mathf.Lerp(.42f,1.08f,t);money.localEulerAngles=new Vector3(0,0,Mathf.Lerp(-9,2,t));}
        else if(age<.78f){float t=.5f-.5f*Mathf.Cos(Mathf.PI*(age-.48f)/.3f);moneyAlpha.alpha=1;money.anchoredPosition=moneyOrigin+Vector2.up*Mathf.Lerp(14,0,t);money.localScale=moneyScale*Mathf.Lerp(1.08f,1,t);money.localEulerAngles=new Vector3(0,0,Mathf.Lerp(2,0,t));}
        else{moneyAlpha.alpha=1;float t=Mathf.Max(0,CelebrationTime-.78f);money.anchoredPosition=moneyOrigin+Vector2.up*(9*Mathf.Sin(2.1f*t));money.localEulerAngles=new Vector3(0,0,1.4f*Mathf.Sin(1.7f*t));money.localScale=moneyScale*(1+.018f*Mathf.Sin(2.1f*t));}
        Paper.Step(Mathf.Min(dt,.05f),CelebrationTime);Sparkles.time=CelebrationTime;Sparkles.SetVerticesDirty();
    }
}
}
