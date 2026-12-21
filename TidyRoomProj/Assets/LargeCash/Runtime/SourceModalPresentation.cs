using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// UIParams creates this additional mask; prefab masks remain separate source artwork.
public sealed class SourceModalPresentation : MonoBehaviour {
    public Image Backdrop {get;private set;}
    public bool Entering {get;private set;}
    public void Initialize(LargeCashApp app,string viewName,Transform maskParent=null){
        var mask=new GameObject("SourceModalMask",typeof(RectTransform),typeof(Image),typeof(Button),typeof(ScreenBackdrop));
        // UIParams creates a sibling behind the view. Making it a child puts its
        // close button above the view's full-screen BlockInputEvents equivalent.
        mask.transform.SetParent(maskParent?maskParent:transform.parent,false);
        if(maskParent)mask.transform.SetAsFirstSibling();else mask.transform.SetSiblingIndex(transform.GetSiblingIndex());
        Backdrop=mask.GetComponent<Image>();Backdrop.color=new Color(0,0,0,.7f);Backdrop.raycastTarget=true;
        var button=mask.GetComponent<Button>();button.targetGraphic=Backdrop;button.transition=Selectable.Transition.None;
        if(viewName!="ringsAppReviewView"&&viewName!="ringsArrowSettleRewardView")button.onClick.AddListener(()=>{if(!Entering)app.ClosePopup(gameObject);});
        string panelName=viewName=="ringsCashArrowSettingView"?"block_panel":viewName=="ringsRestartView"?"bg":null;
        if(panelName!=null){var panel=LargeCashApp.Find(transform,panelName) as RectTransform;if(panel)StartCoroutine(Enter(panel));}
    }
    IEnumerator Enter(RectTransform panel){
        Entering=true;var origin=panel.anchoredPosition;var widget=panel.GetComponent<SourceWidget>();bool align=widget&&widget.enabled;if(widget)widget.enabled=false;
        var group=panel.GetComponent<CanvasGroup>();if(!group)group=panel.gameObject.AddComponent<CanvasGroup>();float alpha=group.alpha;group.alpha=0;
        panel.anchoredPosition=origin+Vector2.up*2000;float started=Time.unscaledTime;
        while(panel&&Time.unscaledTime-started<.6f){
            float elapsed=Time.unscaledTime-started;
            float offset=elapsed<.3f?Mathf.Lerp(2000,-100,elapsed/.3f):Mathf.LerpUnclamped(-100,0,BackOut((elapsed-.3f)/.3f));
            panel.anchoredPosition=origin+Vector2.up*offset;group.alpha=alpha*Mathf.Clamp01((elapsed-.15f)/.2f);yield return null;
        }
        if(panel){panel.anchoredPosition=origin;group.alpha=alpha;if(widget)widget.enabled=align;}Entering=false;
    }
    static float BackOut(float time){float t=time-1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
    void OnDisable(){if(Backdrop)Backdrop.gameObject.SetActive(false);}
    void OnDestroy(){if(Backdrop&&!Backdrop.transform.IsChildOf(transform))Destroy(Backdrop.gameObject);}
    // Only views registered with a mask in ringsUIDefine use UIParams' backdrop.
    // ringsPropGuide is instantiated manually by the source and owns borrowed live cards.
    public static bool HasMask(string viewName){switch(viewName){
        case "homeUI":case "ringsGameView":case "ringsFuhuoView":case "ringsRestartView":
        case "ringsWithMoodView_v2":case "ringsArrowTaskPopup":case "ringsCashArrowSettingView":
        case "ringsArrowSettleRewardView":case "ringsAppReviewView":case "ringsCashArrowReviveView":
        case "ringsCashArrowFailView":case "ringsGmView":return true;
        default:return false;
    }}
}
}
