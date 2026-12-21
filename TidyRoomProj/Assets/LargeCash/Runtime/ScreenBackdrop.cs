using UnityEngine;
namespace LargeCash {
// Interactive content stays in SafeArea; a modal's dimming layer covers the display.
[DefaultExecutionOrder(100),RequireComponent(typeof(RectTransform))]
public sealed class ScreenBackdrop : MonoBehaviour {
    void OnEnable(){Apply();}
    void LateUpdate(){Apply();}
    void Apply(){
        if(Screen.width<=0||Screen.height<=0)return;var rect=(RectTransform)transform;var parent=rect.parent as RectTransform;if(!parent)return;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,null,out var lower)||!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(Screen.width,Screen.height),null,out var upper))return;
        rect.anchorMin=rect.anchorMax=parent.pivot;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=(lower+upper)/2;rect.sizeDelta=upper-lower;
    }
}
}
