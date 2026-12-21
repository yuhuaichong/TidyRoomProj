using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// ringsGameView row barrage: system rich text, full-line fit, four-second stay and .4s scroll.
public sealed partial class BarragePresentation : MonoBehaviour {
    sealed class Row {public RectTransform root;public Text label;public Image icon;public JToken data;}
    RectTransform track;Row front,back;JArray rows;int index;float width;Coroutine scrollAnimation;
    public Text CurrentLabel=>front?.label;
    public RectTransform Track=>track;
    public bool IsScrolling {get;private set;}
    public void RefreshLanguage(){if(front!=null)Render(front,front.data);if(back!=null)Render(back,back.data);if(bigData!=null)RenderBig(bigData);}
    public void Initialize(Transform view){
        track=LargeCashApp.Find(view,"barrage_track_0") as RectTransform;
        if(!track)return;
        Row Read(string name,string label,string icon){var root=LargeCashApp.Find(view,name) as RectTransform;if(!root)return null;var text=LargeCashApp.Find(root,label)?.GetComponent<Text>();if(!text)return null;var widget=root.GetComponent<SourceWidget>();if(widget)widget.enabled=false;widget=text.GetComponent<SourceWidget>();if(widget)widget.enabled=false;if(!text.font)text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=22;text.fontStyle=FontStyle.Normal;text.color=Color.white;text.supportRichText=true;text.alignment=TextAnchor.MiddleLeft;text.resizeTextForBestFit=false;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;return new Row{root=root,label=text,icon=LargeCashApp.Find(root,icon)?.GetComponent<Image>()};}
        front=Read("barrage_item_0","lbl_barrage_0","icon_barrage_0");back=Read("barrage_item_next","lbl_barrage_next","icon_barrage_next");
        if(front!=null){front.root.gameObject.SetActive(true);front.root.anchoredPosition=Vector2.zero;Render(front,null);}
        if(back!=null){back.root.gameObject.SetActive(true);back.root.anchoredPosition=new Vector2(0,-track.rect.height);Render(back,null);}
        width=track.rect.width;InitializeBig(view);
    }
    public void SetRows(JArray values){rows=values==null?new JArray():(JArray)values.DeepClone();index=0;if(track)track.gameObject.SetActive(rows.Count>0);if(scrollAnimation!=null)StopCoroutine(scrollAnimation);IsScrolling=false;if(front==null)return;front.root.anchoredPosition=Vector2.zero;Render(front,Next());if(back!=null){back.root.anchoredPosition=new Vector2(0,-track.rect.height);scrollAnimation=StartCoroutine(Scroll());}ScheduleBig();}
    JToken Next()=>rows!=null&&rows.Count>0?rows[index++%rows.Count]:null;
    void Render(Row row,JToken data){
        row.data=data;
        row.label.text=data==null?"<color=#627985>"+GameText.Get("key_common_barrage_empty")+"</color>":"<color=#627985>"+GameText.Get("key_game_top_barrage_plain",data["name"]?.ToString()??GameText.Get("key_common_user_default"),"\u0001").Replace("\u0001","</color><color=#008B80>"+LargeCashApp.Money(data["money"]?.Value<double>()??0)+"</color><color=#627985>")+"</color>";
        if(row.icon){var sprite=GameText.CountrySprite("with_arrow_"+Random.Range(1,5));row.icon.sprite=sprite;row.icon.enabled=sprite;}
        Fit(row);
    }
    void Fit(Row row){if(row==null)return;var rect=row.label.rectTransform;float measured=Mathf.Max(1,row.label.preferredWidth),available=Mathf.Max(1,track.rect.width/2-rect.anchoredPosition.x-18);rect.sizeDelta=new Vector2(measured,36);rect.localScale=Vector3.one*Mathf.Min(1,available/measured);}
    IEnumerator Scroll(){while(true){yield return new WaitForSeconds(4);Render(back,Next());float height=track.rect.height,time=0;back.root.anchoredPosition=new Vector2(0,-height);IsScrolling=true;while(time<.4f){time+=Time.deltaTime;float t=.5f-.5f*Mathf.Cos(Mathf.PI*Mathf.Clamp01(time/.4f));front.root.anchoredPosition=new Vector2(0,height*t);back.root.anchoredPosition=new Vector2(0,-height*(1-t));yield return null;}var old=front;front=back;back=old;front.root.anchoredPosition=Vector2.zero;back.root.anchoredPosition=new Vector2(0,-height);IsScrolling=false;}}
    void LateUpdate(){if(bigPhase!="hidden"&&bigPanel&&bigPanel.gameObject.activeSelf)LayoutBig();if(!track||track.rect.width==width)return;width=track.rect.width;Fit(front);Fit(back);}
}
}
