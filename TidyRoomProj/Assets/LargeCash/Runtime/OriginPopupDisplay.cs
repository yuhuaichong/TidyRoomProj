using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// UIParams creates this additional mask; prefab masks remain separate source artwork.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SourceModalPresentation")]
public sealed class OriginPopupDisplay : MonoBehaviour {
    public Image BackgroundEntry {get;private set;}
    public bool EnteringEntry {get;private set;}
    public void Prepare(GrandPayoutApplication application,string panelTitle,Transform maskOwner=null){
        var maskEntry=transform.Find("SourceModalMask").gameObject;
        BackgroundEntry=maskEntry.GetComponent<Image>();
        var controlEntry=maskEntry.GetComponent<Button>();controlEntry.onClick.RemoveAllListeners();
        if(panelTitle!="ringsAppReviewView"&&panelTitle!="ringsArrowSettleRewardView")controlEntry.onClick.AddListener(()=>{if(!EnteringEntry)application.DismissPopupEntry(gameObject);});
        string paneTitle=panelTitle=="ringsCashArrowSettingView"?"block_panel":panelTitle=="ringsRestartView"?"bg":null;
        if(paneTitle!=null){var pane=GrandPayoutApplication.Locate(transform,paneTitle) as RectTransform;if(pane)StartCoroutine(EnterEntry(pane));}
    }
    IEnumerator EnterEntry(RectTransform pane){
        EnteringEntry=true;var originEntry=pane.anchoredPosition;var elementEntryEntryEntryEntry=pane.GetComponent<OriginElement>();bool alignEntry=elementEntryEntryEntryEntry&&elementEntryEntryEntryEntry.enabled;if(elementEntryEntryEntryEntry)elementEntryEntryEntryEntry.enabled=false;
        var groupEntryEntry=pane.GetComponent<CanvasGroup>();float alphaEntry=groupEntryEntry.alpha;groupEntryEntry.alpha=0;
        pane.anchoredPosition=originEntry+Vector2.up*2000;float startedEntry=Time.unscaledTime;
        while(pane&&Time.unscaledTime-startedEntry<.6f){
            float passedEntry=Time.unscaledTime-startedEntry;
            float shiftEntry=passedEntry<.3f?Mathf.Lerp(2000,-100,passedEntry/.3f):Mathf.LerpUnclamped(-100,0,BackOutside((passedEntry-.3f)/.3f));
            pane.anchoredPosition=originEntry+Vector2.up*shiftEntry;groupEntryEntry.alpha=alphaEntry*Mathf.Clamp01((passedEntry-.15f)/.2f);yield return null;
        }
        if(pane){pane.anchoredPosition=originEntry;groupEntryEntry.alpha=alphaEntry;if(elementEntryEntryEntryEntry)elementEntryEntryEntryEntry.enabled=alignEntry;}EnteringEntry=false;
    }
    static float BackOutside(float moment){float tEntry=moment-1;return 1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;}
    void OnDisable(){if(BackgroundEntry)BackgroundEntry.gameObject.SetActive(false);}
    void OnDestroy(){if(BackgroundEntry&&!BackgroundEntry.transform.IsChildOf(transform))Destroy(BackgroundEntry.gameObject);}
    // Only views registered with a mask in ringsUIDefine use UIParams' backdrop.
    // ringsPropGuide is instantiated manually by the source and owns borrowed live cards.
    public static bool ContainsMask(string panelTitle){switch(panelTitle){
        case "homeUI":case "ringsGameView":case "ringsFuhuoView":case "ringsRestartView":
        case "ringsWithMoodView_v2":case "ringsArrowTaskPopup":case "ringsCashArrowSettingView":
        case "ringsArrowSettleRewardView":case "ringsAppReviewView":case "ringsCashArrowReviveView":
        case "ringsCashArrowFailView":case "ringsGmView":return true;
        default:return false;
    }}
}
}
