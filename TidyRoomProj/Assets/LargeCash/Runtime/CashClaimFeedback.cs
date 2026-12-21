using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Queued 2-second claim toast and nine-bill flight from ringsCashRewardFeedback.f/g.
public sealed partial class CashFlightFeedback {
    sealed class ClaimJob {public double amount;public Sprite sprite;public Action<double> release;}
    readonly Queue<ClaimJob> claims=new Queue<ClaimJob>();
    int claimCount;bool claimBusy;

    public void Claim(double amount,Sprite sprite,Action<double> release){
        EnsureScope();
        if(amount<=0||double.IsNaN(amount)||double.IsInfinity(amount)||!root||!wallet){release?.Invoke(0);return;}
        if(!sprite)sprite=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/cash");
        if(!sprite){release?.Invoke(amount);return;}
        claims.Enqueue(new ClaimJob{amount=amount,sprite=sprite,release=release});claimCount++;
        if(!claimBusy){claimBusy=true;StartCoroutine(ProcessClaims());}
    }

    RectTransform Bill(Sprite sprite,Transform parent,float maximum){
        var rect=new GameObject("CashFlight",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        var image=rect.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=false;image.preserveAspect=true;
        var size=sprite.rect.size;rect.sizeDelta=size*(maximum/Mathf.Max(1,Mathf.Max(size.x,size.y)));return rect;
    }

    IEnumerator ProcessClaims(){
        while(claims.Count>0){
            var job=claims.Dequeue();
            var toast=new GameObject("CashRewardToast",typeof(RectTransform),typeof(CanvasGroup),typeof(RoundedPanelGraphic)).GetComponent<RectTransform>();toast.SetParent(root,false);
            toast.sizeDelta=new Vector2(360,252);toast.anchoredPosition=new Vector2(0,40);
            var plate=toast.GetComponent<RoundedPanelGraphic>();plate.radius=24;plate.color=new Color32(0,0,0,195);plate.raycastTarget=false;
            var group=toast.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;group.alpha=0;
            var icon=Bill(job.sprite,toast,116);icon.anchoredPosition=new Vector2(0,42);
            var label=new GameObject("CashRewardAmount",typeof(RectTransform),typeof(Text)).GetComponent<RectTransform>();label.SetParent(toast,false);label.sizeDelta=new Vector2(324,62);label.anchoredPosition=new Vector2(0,-70);
            var text=label.GetComponent<Text>();text.font=wallet.font;text.fontSize=42;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;text.text="+"+LargeCashApp.Money(job.amount);
            float time=0;while(time<.12f){time+=Time.deltaTime;float t=Mathf.Clamp01(time/.12f),u=t-1,ease=1+2.70158f*u*u*u+1.70158f*u*u;group.alpha=Mathf.Clamp01(ease);toast.localScale=Vector3.one*Mathf.LerpUnclamped(.92f,1,ease);yield return null;}
            group.alpha=1;toast.localScale=Vector3.one;yield return new WaitForSeconds(2);
            time=0;while(time<.12f){time+=Time.deltaTime;group.alpha=1-Mathf.Clamp01(time/.12f);yield return null;}
            var origin=(Vector2)root.InverseTransformPoint(icon.position);Destroy(toast.gameObject);
            yield return FlightsToWallet(job.sprite,origin,9,job.amount,()=>job.release?.Invoke(job.amount));
            claimCount--;
        }
        claimBusy=false;
    }

    IEnumerator FlightsToWallet(Sprite sprite,Vector2 origin,int count,double amount,Action completed){
        if(!wallet){completed?.Invoke();yield break;}
        int arrived=0;
        for(int i=0;i<count;i++)StartCoroutine(Flight(sprite,origin,Destination,i,count,()=>arrived++));
        while(arrived<count)yield return null;
        ShowGain(amount);completed?.Invoke();
    }

    IEnumerator Flight(Sprite sprite,Vector2 origin,Vector2 target,int index,int count,Action arrived){
        var rect=Bill(sprite,root,count==1?58:64);rect.anchoredPosition=origin;
        float initialAngle=count==1?-8:18*(index%3-1);rect.localEulerAngles=new Vector3(0,0,initialAngle);
        if(index>0)yield return new WaitForSeconds(.045f*index);
        float angle=index*Mathf.PI*2/count;
        var scatter=count==1?origin+Vector2.up*24:origin+new Vector2(Mathf.Cos(angle)*(48+index%3*14),44*Mathf.Sin(angle));
        float time=0;while(time<.16f){time+=Time.deltaTime;float t=Mathf.Clamp01(time/.16f),ease=1-(1-t)*(1-t);rect.anchoredPosition=Vector2.LerpUnclamped(origin,scatter,ease);yield return null;}
        float side=(index%2==1?1:-1)*(55+6*index);var a=scatter+new Vector2(side,100);var b=target+new Vector2(side,-100);
        time=0;while(time<.62f){time+=Time.deltaTime;float t=Mathf.Clamp01(time/.62f),s=1-t;rect.anchoredPosition=s*s*s*scatter+3*s*s*t*a+3*s*t*t*b+t*t*t*target;rect.localScale=Vector3.one*Mathf.Lerp(1,.28f,t);rect.localEulerAngles=new Vector3(0,0,Mathf.Lerp(initialAngle,0,t));yield return null;}
        Destroy(rect.gameObject);arrived();
    }
}
}
