using UnityEngine;

namespace LargeCash {
[ExecuteAlways,RequireComponent(typeof(RectTransform))]
public sealed class SourceWidget : MonoBehaviour {
    public int flags;
    public float top,bottom,left,right,horizontalCenter,verticalCenter;
    public void Apply() {
        var t=(RectTransform)transform; var p=transform.parent as RectTransform; if(!p) return;
        var s=t.sizeDelta; var pos=t.anchoredPosition; var r=p.rect;
        bool l=(flags&8)!=0, rr=(flags&32)!=0, u=(flags&1)!=0, d=(flags&4)!=0;
        if(l&&rr) s.x=Mathf.Max(0,r.width-left-right);
        if(u&&d) s.y=Mathf.Max(0,r.height-top-bottom);
        if(l) pos.x=r.xMin+left+s.x*t.pivot.x;
        else if(rr) pos.x=r.xMax-right-s.x*(1-t.pivot.x);
        else if((flags&16)!=0) pos.x=r.center.x+horizontalCenter+s.x*(t.pivot.x-.5f);
        if(u) pos.y=r.yMax-top-s.y*(1-t.pivot.y);
        else if(d) pos.y=r.yMin+bottom+s.y*t.pivot.y;
        else if((flags&2)!=0) pos.y=r.center.y+verticalCenter+s.y*(t.pivot.y-.5f);
        t.sizeDelta=s; t.anchoredPosition=pos;
    }
    void LateUpdate() {Apply();}
}
}
