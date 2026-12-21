using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
public static class PopupPanelLayout {
    // Decorative source sprites are normally not raycast targets. A modal panel
    // must consume blank-space clicks so they never reach the mask behind it.
    public static void BlockPanelInput(RectTransform panel){
        var graphic=panel.GetComponent<Graphic>();
        if(!graphic){var hit=panel.gameObject.AddComponent<Image>();hit.color=Color.clear;graphic=hit;}
        graphic.raycastTarget=true;
    }
    public static void DisableWidgets(Transform view){foreach(var widget in view.GetComponentsInChildren<SourceWidget>(true))widget.enabled=false;}
    public static void FitCaption(Text text,int minimum=22){int maximum=text.fontSize;text.resizeTextForBestFit=true;text.resizeTextMinSize=Mathf.Min(minimum,maximum);text.resizeTextMaxSize=maximum;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;}
    public static void Fit(RectTransform panel,float top,float bottom,float contentTop,Rect available){float height=Mathf.Max(1,top-bottom);panel.sizeDelta=new Vector2(panel.sizeDelta.x,height);panel.pivot=new Vector2(.5f,-bottom/height);foreach(Transform child in panel)if(child is RectTransform rect)rect.anchorMin=rect.anchorMax=panel.pivot;float scale=Mathf.Min(1,(available.width-40)/panel.rect.width,(available.height-40)/Mathf.Max(1,contentTop-bottom));if(scale>0){panel.localScale=Vector3.one*scale;panel.anchoredPosition=new Vector2(0,-(contentTop+bottom)*scale/2);}}
}
}
