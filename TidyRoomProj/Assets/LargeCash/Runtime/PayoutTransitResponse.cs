using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// Elimination cash flight, held visible balance and arrival gain from ringsCashRewardFeedback.js.
public sealed partial class PayoutTransitResponse : MonoBehaviour {
    GrandPayoutApplication application;RectTransform baseEntry;Text walletEntryEntry,gainEntry;Coroutine gainRoutineEntry;string scopeEntry;double shownEntryEntry,gainQuantity;int queued;
    public bool ContainsBalanceHold {get {GuaranteeScope();return queued>0;}}
    public int FlightsEntry {get {GuaranteeScope();return queued;}}
    public bool CheckCollectAnimating {get {GuaranteeScope();return collectTotal>0;}}
    public void Prepare(GrandPayoutApplication ownerEntry){application=ownerEntry;walletEntryEntry=GrandPayoutApplication.Locate(application.SessionPanel,"money_text").GetComponent<Text>();baseEntry=(RectTransform)GrandPayoutApplication.Locate(application.LayerBase,"CashRewardFeedback");}
    string PresentScope=>application&&application.service?application.service.PlayerId+(application.service.TrialConnection==null?":live":":qa:"+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(application.service.TrialConnection)):"";
    void GuaranteeScope(){string presentEntry=PresentScope;if(presentEntry==scopeEntry)return;scopeEntry=presentEntry;StopAllCoroutines();if(baseEntry)foreach(Transform descendant in baseEntry)Destroy(descendant.gameObject);queued=0;gainEntry=null;gainRoutineEntry=null;gainQuantity=0;claimsEntry.Clear();collectTotal=0;collectBusy=false;}
    public double ShownBalance(double actualEntry){GuaranteeScope();return queued>0?Math.Min(actualEntry,shownEntryEntry):actualEntry;}
    public Action<double> HoldBalanceEntry(double earlier){GuaranteeScope();if(queued==0)shownEntryEntry=earlier;queued++;string walletEntry=scopeEntry;bool releasedEntry=false;return quantity=>{if(releasedEntry)return;releasedEntry=true;GuaranteeScope();if(walletEntry!=scopeEntry)return;shownEntryEntry+=quantity;queued=Mathf.Max(0,queued-1);application.RenewFundsCopy();};}
    public void EliminateEntry(double quantity,Vector3 sceneEntryEntry,double earlier){GuaranteeScope();if(quantity<=0||!baseEntry||!walletEntryEntry)return;var free=HoldBalanceEntry(earlier);var imageEntry=SessionCopy.CountryImage("money_arrow_icon");if(!imageEntry){free(quantity);return;}StartCoroutine(FlightsTowardWallet(imageEntry,(Vector2)baseEntry.InverseTransformPoint(sceneEntryEntry),1,quantity,()=>free(quantity)));}
    Vector2 DestinationEntry=>(Vector2)baseEntry.InverseTransformPoint(walletEntryEntry.rectTransform.position);
    void PresentGain(double quantity){if(!gainEntry){var rectEntry=TemplateInterfaceBuilder.Construct("CashGain",baseEntry).GetComponent<RectTransform>();gainEntry=rectEntry.GetComponent<Text>();gainEntry.font=walletEntryEntry.font;gainQuantity=0;}gainQuantity+=quantity;gainEntry.text="+"+GrandPayoutApplication.Funds(gainQuantity);var location=DestinationEntry;location.x=Mathf.Clamp(location.x,-baseEntry.rect.width/2+165,baseEntry.rect.width/2-165);location.y-=46;gainEntry.rectTransform.anchoredPosition=location;if(gainRoutineEntry!=null)StopCoroutine(gainRoutineEntry);gainRoutineEntry=StartCoroutine(GainEntry(gainEntry,location));StartCoroutine(Glow(DestinationEntry));}
    IEnumerator GainEntry(Text copyEntry,Vector2 originEntry){float moment=0;var tintEntry=copyEntry.color;tintEntry.a=1;copyEntry.color=tintEntry;while(moment<1.28f){moment+=Time.deltaTime;float sizeEntry;if(moment<.16f){float tEntry=Mathf.Clamp01(moment/.16f)-1,smooth=1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;sizeEntry=Mathf.LerpUnclamped(.85f,1.08f,smooth);}else if(moment<.28f)sizeEntry=Mathf.Lerp(1.08f,1,(moment-.16f)/.12f);else sizeEntry=1;copyEntry.rectTransform.localScale=Vector3.one*sizeEntry;if(moment>.73f){float tEntry=Mathf.Clamp01((moment-.73f)/.55f);copyEntry.rectTransform.anchoredPosition=originEntry+Vector2.up*(22*tEntry);tintEntry.a=1-tEntry;copyEntry.color=tintEntry;}yield return null;}if(gainEntry==copyEntry){gainEntry=null;gainQuantity=0;gainRoutineEntry=null;}Destroy(copyEntry.gameObject);}
    IEnumerator Glow(Vector2 location){var rectEntry=TemplateInterfaceBuilder.Construct("CashArrivalHalo",baseEntry).GetComponent<RectTransform>();rectEntry.anchoredPosition=location;var glowEntryEntry=rectEntry.GetComponent<PayoutLandingGlow>();glowEntryEntry.raycastTarget=false;float moment=0;while(moment<.35f){moment+=Time.deltaTime;float tEntry=Mathf.Clamp01(moment/.35f);rectEntry.localScale=Vector3.one*Mathf.Lerp(1,1.8f,tEntry);glowEntryEntry.color=new Color(1,204f/255,71f/255,(200f/255)*(1-tEntry));yield return null;}Destroy(rectEntry.gameObject);}
    void OnDestroy(){if(baseEntry)Destroy(baseEntry.gameObject);}
}
}
