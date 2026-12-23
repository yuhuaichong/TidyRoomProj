using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// Source setupCelebration/playEnterAnim/update from ringsArrowSettleRewardView.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RewardCelebration")]
[DefaultExecutionOrder(200)]
public sealed class PrizeFestivity : MonoBehaviour {
    RectTransform bodyEntryEntry,funds;CanvasGroup bodyAlpha,fundsAlpha;Vector2 bodyOrigin,fundsOrigin;Vector3 fundsSize;
    OriginElement bodyElement;bool alignEntry;float ageEntry;
    public float FestivityMoment {get;private set;}
    public bool EnteringEntry=>ageEntry<.78f;
    public PrizeConfettiDrawing ConfettiEntry {get;private set;}
    public PrizeGlintsDrawing Glints {get;private set;}
    public void Prepare(GrandPayoutApplication application,bool passedEntryEntry){
        bodyEntryEntry=GrandPayoutApplication.Locate(transform,"content") as RectTransform;funds=GrandPayoutApplication.Locate(transform,"money_icon") as RectTransform;
        if(!bodyEntryEntry||!funds)return;
        bodyOrigin=bodyEntryEntry.anchoredPosition;fundsOrigin=funds.anchoredPosition;fundsSize=funds.localScale;
        bodyElement=bodyEntryEntry.GetComponent<OriginElement>();alignEntry=bodyElement&&bodyElement.enabled;if(bodyElement)bodyElement.enabled=false;
        bodyAlpha=GroupEntry(bodyEntryEntry);fundsAlpha=GroupEntry(funds);bodyAlpha.alpha=fundsAlpha.alpha=0;
        bodyEntryEntry.anchoredPosition=bodyOrigin+Vector2.up*28;funds.anchoredPosition=fundsOrigin-Vector2.up*55;funds.localScale=fundsSize*.42f;funds.localEulerAngles=new Vector3(0,0,-9);
        var glowEntry=GrandPayoutApplication.Locate(transform,"bg_glow");if(glowEntry)glowEntry.localEulerAngles=Vector3.zero;
        ConfettiEntry=GrandPayoutApplication.Locate(transform,"CelebrationPaper").GetComponent<PrizeConfettiDrawing>();ConfettiEntry.Prepare((RectTransform)transform);
        Glints=GrandPayoutApplication.Locate(transform,"MoneySparkles").GetComponent<PrizeGlintsDrawing>();
        application.RunCue(passedEntryEntry?"rr_sfx_level_complete_2":"arrow_sfx_reward_chime");
    }
    static CanvasGroup GroupEntry(Transform elementEntryEntryEntry){return elementEntryEntryEntry.GetComponent<CanvasGroup>();}
    static float BackOutside(float tEntry){tEntry-=1;return 1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;}
    static float CubicOutside(float tEntry)=>1-Mathf.Pow(1-tEntry,3);
    void LateUpdate(){if(!bodyEntryEntry||!funds)return;float dtEntry=Time.deltaTime;ageEntry+=dtEntry;FestivityMoment+=Mathf.Min(dtEntry,.05f);
        if(ageEntry<.3f){float tEntry=BackOutside(Mathf.Clamp01(ageEntry/.3f));bodyEntryEntry.anchoredPosition=bodyOrigin+Vector2.up*(28*(1-tEntry));bodyAlpha.alpha=Mathf.Clamp01(tEntry);}else{bodyEntryEntry.anchoredPosition=bodyOrigin;bodyAlpha.alpha=1;if(bodyElement)bodyElement.enabled=alignEntry;}
        if(ageEntry<.08f)fundsAlpha.alpha=0;
        else if(ageEntry<.48f){float tEntry=CubicOutside((ageEntry-.08f)/.4f);fundsAlpha.alpha=tEntry;funds.anchoredPosition=fundsOrigin+Vector2.up*Mathf.Lerp(-55,14,tEntry);funds.localScale=fundsSize*Mathf.Lerp(.42f,1.08f,tEntry);funds.localEulerAngles=new Vector3(0,0,Mathf.Lerp(-9,2,tEntry));}
        else if(ageEntry<.78f){float tEntry=.5f-.5f*Mathf.Cos(Mathf.PI*(ageEntry-.48f)/.3f);fundsAlpha.alpha=1;funds.anchoredPosition=fundsOrigin+Vector2.up*Mathf.Lerp(14,0,tEntry);funds.localScale=fundsSize*Mathf.Lerp(1.08f,1,tEntry);funds.localEulerAngles=new Vector3(0,0,Mathf.Lerp(2,0,tEntry));}
        else{fundsAlpha.alpha=1;float tEntry=Mathf.Max(0,FestivityMoment-.78f);funds.anchoredPosition=fundsOrigin+Vector2.up*(9*Mathf.Sin(2.1f*tEntry));funds.localEulerAngles=new Vector3(0,0,1.4f*Mathf.Sin(1.7f*tEntry));funds.localScale=fundsSize*(1+.018f*Mathf.Sin(2.1f*tEntry));}
        ConfettiEntry.PhaseEntryEntry(Mathf.Min(dtEntry,.05f),FestivityMoment);Glints.time=FestivityMoment;Glints.SetVerticesDirty();
    }
}
}
