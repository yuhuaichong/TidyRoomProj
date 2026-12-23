using UnityEngine;
namespace LxHdCode {
// Interactive content stays in SafeArea; a modal's dimming layer covers the display.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "ScreenBackdrop")]
[DefaultExecutionOrder(100),RequireComponent(typeof(RectTransform))]
public sealed class DisplayBackground : MonoBehaviour {
    void OnEnable(){Use();}
    void LateUpdate(){Use();}
    void Use(){
        if(Screen.width<=0||Screen.height<=0)return;var rectEntry=(RectTransform)transform;var ownerEntryEntry=rectEntry.parent as RectTransform;if(!ownerEntryEntry)return;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(ownerEntryEntry,Vector2.zero,null,out var lowerEntryEntry)||!RectTransformUtility.ScreenPointToLocalPointInRectangle(ownerEntryEntry,new Vector2(Screen.width,Screen.height),null,out var upperEntryEntry))return;
        rectEntry.anchorMin=rectEntry.anchorMax=ownerEntryEntry.pivot;rectEntry.pivot=new Vector2(.5f,.5f);rectEntry.anchoredPosition=(lowerEntryEntry+upperEntryEntry)/2;rectEntry.sizeDelta=upperEntryEntry-lowerEntryEntry;
    }
}
}
