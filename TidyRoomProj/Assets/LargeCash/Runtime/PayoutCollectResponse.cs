using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// Queued 2-second claim toast and nine-bill flight from ringsCashRewardFeedback.f/g.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "CashFlightFeedback")]
public sealed partial class PayoutTransitResponse {
    sealed class CollectJob {public double amount;public Sprite sprite;public Action<double> release;}
    readonly Queue<CollectJob> claimsEntry=new Queue<CollectJob>();
    int collectTotal;bool collectBusy;

    public void CollectEntry(double quantity,Sprite imageEntry,Action<double> free){
        GuaranteeScope();
        if(quantity<=0||double.IsNaN(quantity)||double.IsInfinity(quantity)||!baseEntry||!walletEntryEntry){free?.Invoke(0);return;}
        if(!imageEntry)imageEntry=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/cash");
        if(!imageEntry){free?.Invoke(quantity);return;}
        claimsEntry.Enqueue(new CollectJob{amount=quantity,sprite=imageEntry,release=free});collectTotal++;
        if(!collectBusy){collectBusy=true;StartCoroutine(HandleClaims());}
    }

    RectTransform BillEntry(Sprite imageEntry,Transform ownerEntryEntry,float upperLimit){
        var rectEntry=TemplateInterfaceBuilder.Construct("CashFlight",ownerEntryEntry).GetComponent<RectTransform>();rectEntry.GetComponent<Image>().sprite=imageEntry;
        var extent=imageEntry.rect.size;rectEntry.sizeDelta=extent*(upperLimit/Mathf.Max(1,Mathf.Max(extent.x,extent.y)));return rectEntry;
    }

    IEnumerator HandleClaims(){
        while(claimsEntry.Count>0){
            var jobEntry=claimsEntry.Dequeue();
            var messageEntry=TemplateInterfaceBuilder.Construct("CashRewardToast",baseEntry).GetComponent<RectTransform>();var groupEntryEntry=messageEntry.GetComponent<CanvasGroup>();groupEntryEntry.alpha=0;
            var symbolEntry=(RectTransform)messageEntry.Find("RewardIcon");symbolEntry.GetComponent<Image>().sprite=jobEntry.sprite;
            var copyEntry=messageEntry.GetComponentInChildren<Text>();copyEntry.font=walletEntryEntry.font;copyEntry.text="+"+GrandPayoutApplication.Funds(jobEntry.amount);
            float moment=0;while(moment<.12f){moment+=Time.deltaTime;float tEntry=Mathf.Clamp01(moment/.12f),uEntry=tEntry-1,smooth=1+2.70158f*uEntry*uEntry*uEntry+1.70158f*uEntry*uEntry;groupEntryEntry.alpha=Mathf.Clamp01(smooth);messageEntry.localScale=Vector3.one*Mathf.LerpUnclamped(.92f,1,smooth);yield return null;}
            groupEntryEntry.alpha=1;messageEntry.localScale=Vector3.one;yield return new WaitForSeconds(2);
            moment=0;while(moment<.12f){moment+=Time.deltaTime;groupEntryEntry.alpha=1-Mathf.Clamp01(moment/.12f);yield return null;}
            var originEntry=(Vector2)baseEntry.InverseTransformPoint(symbolEntry.position);Destroy(messageEntry.gameObject);
            yield return FlightsTowardWallet(jobEntry.sprite,originEntry,9,jobEntry.amount,()=>jobEntry.release?.Invoke(jobEntry.amount));
            collectTotal--;
        }
        collectBusy=false;
    }

    IEnumerator FlightsTowardWallet(Sprite imageEntry,Vector2 originEntry,int totalEntry,double quantity,Action doneEntry){
        if(!walletEntryEntry){doneEntry?.Invoke();yield break;}
        int arrivedEntry=0;
        for(int iEntry=0;iEntry<totalEntry;iEntry++)StartCoroutine(Transit(imageEntry,originEntry,DestinationEntry,iEntry,totalEntry,()=>arrivedEntry++));
        while(arrivedEntry<totalEntry)yield return null;
        PresentGain(quantity);doneEntry?.Invoke();
    }

    IEnumerator Transit(Sprite imageEntry,Vector2 originEntry,Vector2 destinationEntryEntry,int offsetEntry,int totalEntry,Action arrivedEntry){
        var rectEntry=BillEntry(imageEntry,baseEntry,totalEntry==1?58:64);rectEntry.anchoredPosition=originEntry;
        float initialAngleEntry=totalEntry==1?-8:18*(offsetEntry%3-1);rectEntry.localEulerAngles=new Vector3(0,0,initialAngleEntry);
        if(offsetEntry>0)yield return new WaitForSeconds(.045f*offsetEntry);
        float angleEntry=offsetEntry*Mathf.PI*2/totalEntry;
        var scatterEntry=totalEntry==1?originEntry+Vector2.up*24:originEntry+new Vector2(Mathf.Cos(angleEntry)*(48+offsetEntry%3*14),44*Mathf.Sin(angleEntry));
        float moment=0;while(moment<.16f){moment+=Time.deltaTime;float tEntry=Mathf.Clamp01(moment/.16f),smooth=1-(1-tEntry)*(1-tEntry);rectEntry.anchoredPosition=Vector2.LerpUnclamped(originEntry,scatterEntry,smooth);yield return null;}
        float sideEntry=(offsetEntry%2==1?1:-1)*(55+6*offsetEntry);var aEntry=scatterEntry+new Vector2(sideEntry,100);var bEntry=destinationEntryEntry+new Vector2(sideEntry,-100);
        moment=0;while(moment<.62f){moment+=Time.deltaTime;float tEntry=Mathf.Clamp01(moment/.62f),sEntry=1-tEntry;rectEntry.anchoredPosition=sEntry*sEntry*sEntry*scatterEntry+3*sEntry*sEntry*tEntry*aEntry+3*sEntry*tEntry*tEntry*bEntry+tEntry*tEntry*tEntry*destinationEntryEntry;rectEntry.localScale=Vector3.one*Mathf.Lerp(1,.28f,tEntry);rectEntry.localEulerAngles=new Vector3(0,0,Mathf.Lerp(initialAngleEntry,0,tEntry));yield return null;}
        Destroy(rectEntry.gameObject);arrivedEntry();
    }
}
}
