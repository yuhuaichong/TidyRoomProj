using UnityEngine;

namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SourceWidget")]
[ExecuteAlways,RequireComponent(typeof(RectTransform))]
public sealed class OriginElement : MonoBehaviour {
    public int flags;
    public float top,bottom,left,right,horizontalCenter,verticalCenter;
    public void Use() {
        var tEntry=(RectTransform)transform; var pEntry=transform.parent as RectTransform; if(!pEntry) return;
        var sEntry=tEntry.sizeDelta; var posEntry=tEntry.anchoredPosition; var rEntry=pEntry.rect;
        bool lEntry=(flags&8)!=0, rrEntry=(flags&32)!=0, uEntry=(flags&1)!=0, dEntry=(flags&4)!=0;
        if(lEntry&&rrEntry) sEntry.x=Mathf.Max(0,rEntry.width-left-right);
        if(uEntry&&dEntry) sEntry.y=Mathf.Max(0,rEntry.height-top-bottom);
        if(lEntry) posEntry.x=rEntry.xMin+left+sEntry.x*tEntry.pivot.x;
        else if(rrEntry) posEntry.x=rEntry.xMax-right-sEntry.x*(1-tEntry.pivot.x);
        else if((flags&16)!=0) posEntry.x=rEntry.center.x+horizontalCenter+sEntry.x*(tEntry.pivot.x-.5f);
        if(uEntry) posEntry.y=rEntry.yMax-top-sEntry.y*(1-tEntry.pivot.y);
        else if(dEntry) posEntry.y=rEntry.yMin+bottom+sEntry.y*tEntry.pivot.y;
        else if((flags&2)!=0) posEntry.y=rEntry.center.y+verticalCenter+sEntry.y*(tEntry.pivot.y-.5f);
        tEntry.sizeDelta=sEntry; tEntry.anchoredPosition=posEntry;
    }
    void LateUpdate() {Use();}
}
}
