using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Elimination cash flight, held visible balance and arrival gain from ringsCashRewardFeedback.js.
public sealed partial class CashFlightFeedback : MonoBehaviour {
    LargeCashApp app;RectTransform root;Text wallet,gain;Coroutine gainRoutine;string scope;double visible,gainAmount;int pending;
    public bool HasBalanceHold {get {EnsureScope();return pending>0;}}
    public int Flights {get {EnsureScope();return pending;}}
    public bool IsClaimAnimating {get {EnsureScope();return claimCount>0;}}
    public void Initialize(LargeCashApp owner){app=owner;wallet=LargeCashApp.Find(app.GameView,"money_text").GetComponent<Text>();root=new GameObject("CashRewardFeedback",typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();root.SetParent(app.OverlayRoot,false);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;root.SetAsLastSibling();var canvas=root.GetComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=900;}
    string CurrentScope=>app&&app.service?app.service.UserId+(app.service.TestSession==null?":live":":qa:"+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(app.service.TestSession)):"";
    void EnsureScope(){string current=CurrentScope;if(current==scope)return;scope=current;StopAllCoroutines();if(root)foreach(Transform child in root)Destroy(child.gameObject);pending=0;gain=null;gainRoutine=null;gainAmount=0;claims.Clear();claimCount=0;claimBusy=false;}
    public double VisibleBalance(double actual){EnsureScope();return pending>0?Math.Min(actual,visible):actual;}
    public Action<double> HoldBalance(double before){EnsureScope();if(pending==0)visible=before;pending++;string account=scope;bool released=false;return amount=>{if(released)return;released=true;EnsureScope();if(account!=scope)return;visible+=amount;pending=Mathf.Max(0,pending-1);app.RefreshMoneyText();};}
    public void Eliminate(double amount,Vector3 world,double before){EnsureScope();if(amount<=0||!root||!wallet)return;var release=HoldBalance(before);var sprite=GameText.CountrySprite("money_arrow_icon");if(!sprite){release(amount);return;}StartCoroutine(FlightsToWallet(sprite,(Vector2)root.InverseTransformPoint(world),1,amount,()=>release(amount)));}
    Vector2 Destination=>(Vector2)root.InverseTransformPoint(wallet.rectTransform.position);
    void ShowGain(double amount){if(!gain){var rect=new GameObject("CashGain",typeof(RectTransform),typeof(Text),typeof(Outline)).GetComponent<RectTransform>();rect.SetParent(root,false);rect.sizeDelta=new Vector2(320,46);gain=rect.GetComponent<Text>();gain.font=wallet.font;gain.fontSize=32;gain.alignment=TextAnchor.MiddleCenter;gain.raycastTarget=false;gain.color=new Color32(16,156,66,255);var outline=rect.GetComponent<Outline>();outline.effectColor=new Color32(255,253,239,255);outline.effectDistance=new Vector2(3,-3);gainAmount=0;}gainAmount+=amount;gain.text="+"+LargeCashApp.Money(gainAmount);var position=Destination;position.x=Mathf.Clamp(position.x,-root.rect.width/2+165,root.rect.width/2-165);position.y-=46;gain.rectTransform.anchoredPosition=position;if(gainRoutine!=null)StopCoroutine(gainRoutine);gainRoutine=StartCoroutine(Gain(gain,position));StartCoroutine(Halo(Destination));}
    IEnumerator Gain(Text text,Vector2 origin){float time=0;var color=text.color;color.a=1;text.color=color;while(time<1.28f){time+=Time.deltaTime;float scale;if(time<.16f){float t=Mathf.Clamp01(time/.16f)-1,ease=1+2.70158f*t*t*t+1.70158f*t*t;scale=Mathf.LerpUnclamped(.85f,1.08f,ease);}else if(time<.28f)scale=Mathf.Lerp(1.08f,1,(time-.16f)/.12f);else scale=1;text.rectTransform.localScale=Vector3.one*scale;if(time>.73f){float t=Mathf.Clamp01((time-.73f)/.55f);text.rectTransform.anchoredPosition=origin+Vector2.up*(22*t);color.a=1-t;text.color=color;}yield return null;}if(gain==text){gain=null;gainAmount=0;gainRoutine=null;}Destroy(text.gameObject);}
    IEnumerator Halo(Vector2 position){var rect=new GameObject("CashArrivalHalo",typeof(RectTransform),typeof(CanvasRenderer),typeof(CashArrivalHalo)).GetComponent<RectTransform>();rect.SetParent(root,false);rect.anchoredPosition=position;var halo=rect.GetComponent<CashArrivalHalo>();halo.raycastTarget=false;float time=0;while(time<.35f){time+=Time.deltaTime;float t=Mathf.Clamp01(time/.35f);rect.localScale=Vector3.one*Mathf.Lerp(1,1.8f,t);halo.color=new Color(1,204f/255,71f/255,(200f/255)*(1-t));yield return null;}Destroy(rect.gameObject);}
    void OnDestroy(){if(root)Destroy(root.gameObject);}
}
}
