using UnityEngine;

namespace LargeCash {
[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public sealed class ScreenSafeArea : MonoBehaviour {
    public bool simulateNotch;
    public Rect EffectiveArea=>Area();
    Rect previous; Vector2 screen;
    void OnEnable() { Apply(); }
    void Update() { if (previous != Area() || screen != new Vector2(Screen.width,Screen.height)) Apply(); }
    Rect Area() { return simulateNotch ? new Rect(0,Screen.height*.035f,Screen.width,Screen.height*.915f) : Screen.safeArea; }
    void Apply() {
        if(Screen.width<=0 || Screen.height<=0) return;
        previous=Area(); screen=new Vector2(Screen.width,Screen.height);
        var t=(RectTransform)transform;
        t.anchorMin=previous.min/screen; t.anchorMax=previous.max/screen;
        t.offsetMin=t.offsetMax=Vector2.zero;
    }
}
}
