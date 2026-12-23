using System;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source: ringsCashBanner.js, 0.3s enter / 1.7s hold / 0.3s leave.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "IntroCashBanner")]
public sealed class WelcomePayoutBanner : MonoBehaviour {
    RectTransform ribbonEntry;Text duplicate,leftEntry;Func<bool> presentEntry;Action<bool> closedEntry;float passedEntry;bool playingEntry;
    public bool CheckHolding=>playingEntry&&passedEntry>=.3f&&passedEntry<2;
    public void Prepare(string copyEntry,Func<bool> checkPresent,Action<bool> onDismiss){
        presentEntry=checkPresent;closedEntry=onDismiss;var baseEntry=(RectTransform)transform;baseEntry.anchorMin=Vector2.zero;baseEntry.anchorMax=Vector2.one;baseEntry.offsetMin=baseEntry.offsetMax=Vector2.zero;
        ribbonEntry=(RectTransform)GrandPayoutApplication.Locate(transform,"ribbon");
        duplicate=GrandPayoutApplication.Locate(ribbonEntry,"copy").GetComponent<Text>();leftEntry=GrandPayoutApplication.Locate(ribbonEntry,"remaining").GetComponent<Text>();string[] linesEntry=copyEntry.Split(new[]{'\n'},2);leftEntry.text=linesEntry[0];duplicate.text=linesEntry.Length>1?linesEntry[1].Replace("\n"," "):"";
        foreach(var captionEntry in GetComponentsInChildren<Graphic>())captionEntry.raycastTarget=false;foreach(var elementEntryEntryEntryEntry in GetComponentsInChildren<OriginElement>(true))elementEntryEntryEntryEntry.enabled=false;
        playingEntry=true;PlaceEntry();
    }
    void Update(){if(!playingEntry)return;if(presentEntry!=null&&!presentEntry()){FinishEntryEntry(false);return;}passedEntry+=Time.unscaledDeltaTime*1f;PlaceEntry();if(passedEntry>=2.3f)FinishEntryEntry(true);}
    void PlaceEntry(){float breadth=((RectTransform)transform).rect.width;ribbonEntry.anchoredPosition=new Vector2(passedEntry<.3f?-breadth*(1-passedEntry/.3f):passedEntry<2?0:breadth*Mathf.Min(1,(passedEntry-2)/.3f),0);}
    public void FinishEntryEntry(bool doneEntry){if(!playingEntry)return;playingEntry=false;var actionEntry=closedEntry;closedEntry=null;gameObject.SetActive(false);Destroy(gameObject);actionEntry?.Invoke(doneEntry);}
    void OnDestroy(){if(playingEntry){playingEntry=false;closedEntry?.Invoke(false);}}
}
}
