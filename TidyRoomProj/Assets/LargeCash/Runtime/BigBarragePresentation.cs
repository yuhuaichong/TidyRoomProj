using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
public sealed partial class BarragePresentation {
    RectTransform bigPanel;Text bigLabel;Image bigIcon;
    JToken bigData;
    bool bigScheduled,bigShown;string bigPhase="hidden";float bigMotion;
    void InitializeBig(Transform view){
        bigPanel=LargeCashApp.Find(view,"big_barrage_panel") as RectTransform;
        if(!bigPanel)return;
        bigLabel=LargeCashApp.Find(bigPanel,"big_barrage_label")?.GetComponent<Text>();
        bigIcon=LargeCashApp.Find(bigPanel,"icon_barrage")?.GetComponent<Image>();
        if(!bigLabel)return;
        foreach(var widget in bigPanel.GetComponentsInChildren<SourceWidget>(true))widget.enabled=false;
        foreach(var graphic in bigPanel.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
        bigLabel.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");bigLabel.fontStyle=FontStyle.Normal;bigLabel.color=Color.white;bigLabel.supportRichText=true;bigLabel.alignment=TextAnchor.MiddleLeft;bigLabel.horizontalOverflow=HorizontalWrapMode.Wrap;bigLabel.verticalOverflow=VerticalWrapMode.Overflow;bigLabel.resizeTextForBestFit=false;
        bigPanel.gameObject.SetActive(false);
    }
    void ScheduleBig(){if(bigScheduled||bigShown||!bigPanel||!bigLabel)return;bigScheduled=true;StartCoroutine(BigOnce());}
    IEnumerator BigOnce(){
        var app=GetComponent<LargeCashApp>();while(app&&app.Loading)yield return null;
        // The original triggers once, 15-25 seconds after the game UI starts.
        // This UI is initialized before native login, so start its clock when feed data arrives.
        yield return new WaitForSeconds(Random.Range(15f,25f));
        if(rows==null||rows.Count==0)yield break;
        bigData=rows[Random.Range(0,rows.Count)];RenderBig(bigData);
        bigShown=true;bigPanel.SetAsLastSibling();bigPanel.gameObject.SetActive(true);bigPhase="enter";
        float time=0;while(time<.35f){time+=Time.deltaTime;bigMotion=Mathf.Sin(Mathf.Clamp01(time/.35f)*Mathf.PI/2);LayoutBig();yield return null;}
        bigMotion=1;bigPhase="hold";LayoutBig();yield return new WaitForSeconds(3);
        bigPhase="exit";time=0;while(time<.35f){time+=Time.deltaTime;bigMotion=Mathf.Cos(Mathf.Clamp01(time/.35f)*Mathf.PI/2);LayoutBig();yield return null;}
        bigMotion=0;bigPhase="hidden";bigPanel.gameObject.SetActive(false);
    }
    void RenderBig(JToken data){if(!bigLabel)return;string name=data["name"]?.ToString()??GameText.Get("key_common_user_default");bigLabel.text="<color=#43586C>"+GameText.Get("key_barrage_success_plain",name,"\u0001").Replace("\u0001","</color><color=#008B80>"+LargeCashApp.Money(data["money"]?.Value<double>()??0)+"</color><color=#43586C>")+"</color>";if(bigIcon){bigIcon.sprite=GameText.CountrySprite("with_arrow_"+Random.Range(1,5));bigIcon.enabled=bigIcon.sprite;}LayoutBig();}
    void LayoutBig(){
        if(!bigPanel||!bigLabel)return;var parent=bigPanel.parent as RectTransform;if(!parent)return;
        var safe=Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.min,null,out var lower);RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.max,null,out var upper);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(Screen.width,Screen.height),null,out var screenTop);
        float width=Mathf.Min(702,Mathf.Max(1,upper.x-lower.x-48));bigPanel.anchorMin=bigPanel.anchorMax=parent.pivot;bigPanel.pivot=new Vector2(.5f,.5f);
        var text=bigLabel.rectTransform;text.anchorMin=text.anchorMax=new Vector2(.5f,.5f);text.pivot=new Vector2(0,.5f);text.anchoredPosition=new Vector2(-width/2+94,0);text.sizeDelta=new Vector2(Mathf.Max(1,width-118),1024);
        bigLabel.fontSize=26;
        float Height(){float natural=bigLabel.font.lineHeight*(float)bigLabel.fontSize/Mathf.Max(1,bigLabel.font.fontSize);bigLabel.lineSpacing=(bigLabel.fontSize+8)/Mathf.Max(1,natural);return Mathf.Max(1,bigLabel.preferredHeight);}
        float height=Height();while(height>102&&bigLabel.fontSize>18){bigLabel.fontSize--;height=Height();}
        float scale=Mathf.Min(1,102/height);text.sizeDelta=new Vector2(text.sizeDelta.x,height);text.localScale=Vector3.one*scale;
        float panelHeight=Mathf.Max(104,height*scale+32);bigPanel.sizeDelta=new Vector2(width,panelHeight);
        bigPanel.anchoredPosition=new Vector2((lower.x+upper.x)/2,Mathf.Lerp(screenTop.y+panelHeight/2+16,upper.y-16-panelHeight/2,bigMotion));
        if(bigIcon){var icon=bigIcon.rectTransform;icon.anchorMin=icon.anchorMax=new Vector2(.5f,.5f);icon.anchoredPosition=new Vector2(-width/2+50,0);icon.sizeDelta=new Vector2(56,56);}
    }
}
}
