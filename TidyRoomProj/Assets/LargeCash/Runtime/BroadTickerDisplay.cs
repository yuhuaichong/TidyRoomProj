using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
public sealed partial class TickerDisplay {
    RectTransform broadPane;Text broadCaption;Image broadSymbol;
    JToken broadRecord;
    bool broadScheduled,broadShown;string broadPhase="hidden";float broadMovement;
    void PrepareBroad(Transform panelEntry){
        broadPane=GrandPayoutApplication.Locate(panelEntry,"big_barrage_panel") as RectTransform;
        if(!broadPane)return;
        broadCaption=GrandPayoutApplication.Locate(broadPane,"big_barrage_label")?.GetComponent<Text>();
        broadSymbol=GrandPayoutApplication.Locate(broadPane,"icon_barrage")?.GetComponent<Image>();
        if(!broadCaption)return;
        foreach(var elementEntryEntryEntryEntry in broadPane.GetComponentsInChildren<OriginElement>(true))elementEntryEntryEntryEntry.enabled=false;
        foreach(var drawing in broadPane.GetComponentsInChildren<Graphic>(true))drawing.raycastTarget=false;
        broadCaption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");broadCaption.fontStyle=FontStyle.Normal;broadCaption.color=Color.white;broadCaption.supportRichText=true;broadCaption.alignment=TextAnchor.MiddleLeft;broadCaption.horizontalOverflow=HorizontalWrapMode.Wrap;broadCaption.verticalOverflow=VerticalWrapMode.Overflow;broadCaption.resizeTextForBestFit=false;
        broadPane.gameObject.SetActive(false);
    }
    void PlanBroad(){if(broadScheduled||broadShown||!broadPane||!broadCaption)return;broadScheduled=true;StartCoroutine(BroadOnce());}
    IEnumerator BroadOnce(){
        var application=GetComponent<GrandPayoutApplication>();while(application&&application.LoadingEntry)yield return null;
        // The original triggers once, 15-25 seconds after the game UI starts.
        // This UI is initialized before native login, so start its clock when feed data arrives.
        yield return new WaitForSeconds(Random.Range(15f,25f));
        if(linesEntryEntry==null||linesEntryEntry.Count==0)yield break;
        broadRecord=linesEntryEntry[Random.Range(0,linesEntryEntry.Count)];RenderBroad(broadRecord);
        broadShown=true;broadPane.SetAsLastSibling();broadPane.gameObject.SetActive(true);broadPhase="enter";
        float moment=0;while(moment<.35f){moment+=Time.deltaTime;broadMovement=Mathf.Sin(Mathf.Clamp01(moment/.35f)*Mathf.PI/2);ArrangementBroad();yield return null;}
        broadMovement=1;broadPhase="hold";ArrangementBroad();yield return new WaitForSeconds(3);
        broadPhase="exit";moment=0;while(moment<.35f){moment+=Time.deltaTime;broadMovement=Mathf.Cos(Mathf.Clamp01(moment/.35f)*Mathf.PI/2);ArrangementBroad();yield return null;}
        broadMovement=0;broadPhase="hidden";broadPane.gameObject.SetActive(false);
    }
    void RenderBroad(JToken recordEntry){if(!broadCaption)return;string titleEntry=recordEntry["name"]?.ToString()??SessionCopy.ReadEntry("key_common_user_default");broadCaption.text="<color=#43586C>"+SessionCopy.ReadEntry("key_barrage_success_plain",titleEntry,"\u0001").Replace("\u0001","</color><color=#008B80>"+GrandPayoutApplication.Funds(recordEntry["money"]?.Value<double>()??0)+"</color><color=#43586C>")+"</color>";if(broadSymbol){broadSymbol.sprite=SessionCopy.CountryImage("with_arrow_"+Random.Range(1,5));broadSymbol.enabled=broadSymbol.sprite;}ArrangementBroad();}
    void ArrangementBroad(){
        if(!broadPane||!broadCaption)return;var ownerEntryEntry=broadPane.parent as RectTransform;if(!ownerEntryEntry)return;
        var usableEntry=Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ownerEntryEntry,usableEntry.min,null,out var lowerEntryEntry);RectTransformUtility.ScreenPointToLocalPointInRectangle(ownerEntryEntry,usableEntry.max,null,out var upperEntryEntry);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ownerEntryEntry,new Vector2(Screen.width,Screen.height),null,out var displayUpper);
        float breadth=Mathf.Min(702,Mathf.Max(1,upperEntryEntry.x-lowerEntryEntry.x-48));broadPane.anchorMin=broadPane.anchorMax=ownerEntryEntry.pivot;broadPane.pivot=new Vector2(.5f,.5f);
        var copyEntry=broadCaption.rectTransform;copyEntry.anchorMin=copyEntry.anchorMax=new Vector2(.5f,.5f);copyEntry.pivot=new Vector2(0,.5f);copyEntry.anchoredPosition=new Vector2(-breadth/2+94,0);copyEntry.sizeDelta=new Vector2(Mathf.Max(1,breadth-118),1024);
        broadCaption.fontSize=26;
        float Altitude(){float naturalEntry=broadCaption.font.lineHeight*(float)broadCaption.fontSize/Mathf.Max(1,broadCaption.font.fontSize);broadCaption.lineSpacing=(broadCaption.fontSize+8)/Mathf.Max(1,naturalEntry);return Mathf.Max(1,broadCaption.preferredHeight);}
        float altitude=Altitude();while(altitude>102&&broadCaption.fontSize>18){broadCaption.fontSize--;altitude=Altitude();}
        float sizeEntry=Mathf.Min(1,102/altitude);copyEntry.sizeDelta=new Vector2(copyEntry.sizeDelta.x,altitude);copyEntry.localScale=Vector3.one*sizeEntry;
        float paneAltitude=Mathf.Max(104,altitude*sizeEntry+32);broadPane.sizeDelta=new Vector2(breadth,paneAltitude);
        broadPane.anchoredPosition=new Vector2((lowerEntryEntry.x+upperEntryEntry.x)/2,Mathf.Lerp(displayUpper.y+paneAltitude/2+16,upperEntryEntry.y-16-paneAltitude/2,broadMovement));
        if(broadSymbol){var symbolEntry=broadSymbol.rectTransform;symbolEntry.anchorMin=symbolEntry.anchorMax=new Vector2(.5f,.5f);symbolEntry.anchoredPosition=new Vector2(-breadth/2+50,0);symbolEntry.sizeDelta=new Vector2(56,56);}
    }
}
}
