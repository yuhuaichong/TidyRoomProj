using UnityEngine;

namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "ScreenSafeArea")]
[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public sealed class DisplayUsableRegion : MonoBehaviour {
    public bool simulateNotch;
    public Rect EffectiveRegion=>RegionEntry();
    Rect priorEntry; Vector2 displayEntryEntryEntryEntry;
    void OnEnable() { Use(); }
    void Update() { if (priorEntry != RegionEntry() || displayEntryEntryEntryEntry != new Vector2(Screen.width,Screen.height)) Use(); }
    Rect RegionEntry() { return simulateNotch ? new Rect(0,Screen.height*.035f,Screen.width,Screen.height*.915f) : Screen.safeArea; }
    void Use() {
        if(Screen.width<=0 || Screen.height<=0) return;
        priorEntry=RegionEntry(); displayEntryEntryEntryEntry=new Vector2(Screen.width,Screen.height);
        var tEntry=(RectTransform)transform;
        tEntry.anchorMin=priorEntry.min/displayEntryEntryEntryEntry; tEntry.anchorMax=priorEntry.max/displayEntryEntryEntryEntry;
        tEntry.offsetMin=tEntry.offsetMax=Vector2.zero;
    }
}
}
