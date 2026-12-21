using System;
using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// Source: ringsCashBanner.js, 0.3s enter / 1.7s hold / 0.3s leave.
public sealed class IntroCashBanner : MonoBehaviour {
    RectTransform ribbon;Text copy,remaining;Func<bool> current;Action<bool> closed;float elapsed;bool playing;
    public bool IsHolding=>playing&&elapsed>=.3f&&elapsed<2;
    public void Initialize(string text,Func<bool> isCurrent,Action<bool> onClose){
        current=isCurrent;closed=onClose;var root=(RectTransform)transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var canvas=gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=500;
        ribbon=(RectTransform)LargeCashApp.Find(transform,"ribbon");var image=ribbon.gameObject.AddComponent<Image>();image.color=new Color32(255,247,225,255);image.raycastTarget=false;
        copy=LargeCashApp.Find(ribbon,"copy").GetComponent<Text>();remaining=LargeCashApp.Find(ribbon,"remaining").GetComponent<Text>();string[] lines=text.Split(new[]{'\n'},2);remaining.text=lines[0];copy.text=lines.Length>1?lines[1].Replace("\n"," "):"";
        foreach(var label in GetComponentsInChildren<Graphic>())label.raycastTarget=false;foreach(var widget in GetComponentsInChildren<SourceWidget>(true))widget.enabled=false;
        foreach(int sign in new[]{-1,1}){var edge=new GameObject(sign<0?"LowerEdge":"UpperEdge",typeof(RectTransform),typeof(Image));edge.transform.SetParent(ribbon,false);var rect=edge.GetComponent<RectTransform>();rect.anchorMin=new Vector2(0,sign<0?0:1);rect.anchorMax=new Vector2(1,sign<0?0:1);rect.sizeDelta=new Vector2(0,3);rect.anchoredPosition=new Vector2(0,sign<0?1.5f:-1.5f);edge.GetComponent<Image>().color=new Color32(236,179,66,255);edge.GetComponent<Image>().raycastTarget=false;}
        playing=true;Place();
    }
    void Update(){if(!playing)return;if(current!=null&&!current()){Finish(false);return;}elapsed+=Time.unscaledDeltaTime*1f;Place();if(elapsed>=2.3f)Finish(true);}
    void Place(){float width=((RectTransform)transform).rect.width;ribbon.sizeDelta=new Vector2(width,156);ribbon.anchoredPosition=new Vector2(elapsed<.3f?-width*(1-elapsed/.3f):elapsed<2?0:width*Mathf.Min(1,(elapsed-2)/.3f),0);copy.rectTransform.sizeDelta=remaining.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,width-48),60);}
    public void Finish(bool completed){if(!playing)return;playing=false;var action=closed;closed=null;gameObject.SetActive(false);Destroy(gameObject);action?.Invoke(completed);}
    void OnDestroy(){if(playing){playing=false;closed?.Invoke(false);}}
}
}
