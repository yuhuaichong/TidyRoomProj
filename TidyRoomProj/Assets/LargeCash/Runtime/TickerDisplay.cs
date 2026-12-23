using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// ringsGameView row barrage: system rich text, full-line fit, four-second stay and .4s scroll.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "BarragePresentation")]
public sealed partial class TickerDisplay : MonoBehaviour {
    sealed class LineEntryEntry {public RectTransform root;public Text label;public Image icon;public JToken data;}
    RectTransform trackEntry;LineEntryEntry frontEntry,backEntry;JArray linesEntryEntry;int offsetEntry;float breadth;Coroutine scrollTransition;
    public Text PresentCaption=>frontEntry?.label;
    public RectTransform TrackEntry=>trackEntry;
    public bool CheckScrolling {get;private set;}
    public void RenewLanguage(){if(frontEntry!=null)RenderEntry(frontEntry,frontEntry.data);if(backEntry!=null)RenderEntry(backEntry,backEntry.data);if(broadRecord!=null)RenderBroad(broadRecord);}
    public void Prepare(Transform panelEntry){
        trackEntry=GrandPayoutApplication.Locate(panelEntry,"barrage_track_0") as RectTransform;
        if(!trackEntry)return;
        LineEntryEntry DecodeEntryEntry(string titleEntry,string captionEntry,string symbolEntry){var baseEntry=GrandPayoutApplication.Locate(panelEntry,titleEntry) as RectTransform;if(!baseEntry)return null;var copyEntry=GrandPayoutApplication.Locate(baseEntry,captionEntry)?.GetComponent<Text>();if(!copyEntry)return null;var elementEntryEntryEntryEntry=baseEntry.GetComponent<OriginElement>();if(elementEntryEntryEntryEntry)elementEntryEntryEntryEntry.enabled=false;elementEntryEntryEntryEntry=copyEntry.GetComponent<OriginElement>();if(elementEntryEntryEntryEntry)elementEntryEntryEntryEntry.enabled=false;if(!copyEntry.font)copyEntry.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");copyEntry.fontSize=22;copyEntry.fontStyle=FontStyle.Normal;copyEntry.color=Color.white;copyEntry.supportRichText=true;copyEntry.alignment=TextAnchor.MiddleLeft;copyEntry.resizeTextForBestFit=false;copyEntry.horizontalOverflow=HorizontalWrapMode.Overflow;copyEntry.verticalOverflow=VerticalWrapMode.Overflow;copyEntry.raycastTarget=false;return new LineEntryEntry{root=baseEntry,label=copyEntry,icon=GrandPayoutApplication.Locate(baseEntry,symbolEntry)?.GetComponent<Image>()};}
        frontEntry=DecodeEntryEntry("barrage_item_0","lbl_barrage_0","icon_barrage_0");backEntry=DecodeEntryEntry("barrage_item_next","lbl_barrage_next","icon_barrage_next");
        if(frontEntry!=null){frontEntry.root.gameObject.SetActive(true);frontEntry.root.anchoredPosition=Vector2.zero;RenderEntry(frontEntry,null);}
        if(backEntry!=null){backEntry.root.gameObject.SetActive(true);backEntry.root.anchoredPosition=new Vector2(0,-trackEntry.rect.height);RenderEntry(backEntry,null);}
        breadth=trackEntry.rect.width;PrepareBroad(panelEntry);
    }
    public void AssignLines(JArray valuesEntry){linesEntryEntry=valuesEntry==null?new JArray():(JArray)valuesEntry.DeepClone();offsetEntry=0;if(trackEntry)trackEntry.gameObject.SetActive(linesEntryEntry.Count>0);if(scrollTransition!=null)StopCoroutine(scrollTransition);CheckScrolling=false;if(frontEntry==null)return;frontEntry.root.anchoredPosition=Vector2.zero;RenderEntry(frontEntry,Following());if(backEntry!=null){backEntry.root.anchoredPosition=new Vector2(0,-trackEntry.rect.height);scrollTransition=StartCoroutine(ScrollEntry());}PlanBroad();}
    JToken Following()=>linesEntryEntry!=null&&linesEntryEntry.Count>0?linesEntryEntry[offsetEntry++%linesEntryEntry.Count]:null;
    void RenderEntry(LineEntryEntry lineEntryEntry,JToken recordEntry){
        lineEntryEntry.data=recordEntry;
        lineEntryEntry.label.text=recordEntry==null?"<color=#627985>"+SessionCopy.ReadEntry("key_common_barrage_empty")+"</color>":"<color=#627985>"+SessionCopy.ReadEntry("key_game_top_barrage_plain",recordEntry["name"]?.ToString()??SessionCopy.ReadEntry("key_common_user_default"),"\u0001").Replace("\u0001","</color><color=#008B80>"+GrandPayoutApplication.Funds(recordEntry["money"]?.Value<double>()??0)+"</color><color=#627985>")+"</color>";
        if(lineEntryEntry.icon){var imageEntry=SessionCopy.CountryImage("with_arrow_"+Random.Range(1,5));lineEntryEntry.icon.sprite=imageEntry;lineEntryEntry.icon.enabled=imageEntry;}
        Adapt(lineEntryEntry);
    }
    void Adapt(LineEntryEntry lineEntryEntry){if(lineEntryEntry==null)return;var rectEntry=lineEntryEntry.label.rectTransform;float measuredEntry=Mathf.Max(1,lineEntryEntry.label.preferredWidth),accessible=Mathf.Max(1,trackEntry.rect.width/2-rectEntry.anchoredPosition.x-18);rectEntry.sizeDelta=new Vector2(measuredEntry,36);rectEntry.localScale=Vector3.one*Mathf.Min(1,accessible/measuredEntry);}
    IEnumerator ScrollEntry(){while(true){yield return new WaitForSeconds(4);RenderEntry(backEntry,Following());float altitude=trackEntry.rect.height,moment=0;backEntry.root.anchoredPosition=new Vector2(0,-altitude);CheckScrolling=true;while(moment<.4f){moment+=Time.deltaTime;float tEntry=.5f-.5f*Mathf.Cos(Mathf.PI*Mathf.Clamp01(moment/.4f));frontEntry.root.anchoredPosition=new Vector2(0,altitude*tEntry);backEntry.root.anchoredPosition=new Vector2(0,-altitude*(1-tEntry));yield return null;}var oldEntry=frontEntry;frontEntry=backEntry;backEntry=oldEntry;frontEntry.root.anchoredPosition=Vector2.zero;backEntry.root.anchoredPosition=new Vector2(0,-altitude);CheckScrolling=false;}}
    void LateUpdate(){if(broadPhase!="hidden"&&broadPane&&broadPane.gameObject.activeSelf)ArrangementBroad();if(!trackEntry||trackEntry.rect.width==breadth)return;breadth=trackEntry.rect.width;Adapt(frontEntry);Adapt(backEntry);}
}
}
