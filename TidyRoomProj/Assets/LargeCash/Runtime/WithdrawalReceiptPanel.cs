using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// Source: ringsWithdrawGateGuide.js. Receipt animation never advances server gates.
public sealed class WithdrawalReceiptPanel : MonoBehaviour {
    sealed class Row {public JObject model;public RectTransform rect;public Text title,detail,progress;public ReceiptMarkGraphic mark;public CanvasGroup opacity;public bool reveal;}
    LargeCashApp app;JObject model;RectTransform panel,root,button;Text caption;Func<bool> current;Func<int,bool> shown;Action<string> seen;Action closed;Action<Action<bool>> confirm;
    readonly List<Row> rows=new List<Row>();bool initialized,notified,animating,submitting,closing;int rowIndex;float elapsed;
    public bool Animating=>animating;public bool Submitting=>submitting;public bool Shown=>notified;public JObject Model=>(JObject)model.DeepClone();
    public int VisibleRows=>rows.Count;public RectTransform Panel=>panel;
    Transform Node(string name)=>LargeCashApp.Find(transform,name);
    public void Initialize(LargeCashApp owner,JObject data,Func<bool> isCurrent,Func<int,bool> onShown,Action<string> onSeen,Action onClosed,Action<Action<bool>> onConfirm){
        app=owner;model=(JObject)data.DeepClone();current=isCurrent;shown=onShown;seen=onSeen;closed=onClosed;confirm=onConfirm;root=(RectTransform)transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;panel=(RectTransform)Node("panel");button=(RectTransform)Node("btn");caption=LargeCashApp.Find(button,"label").GetComponent<Text>();PopupPanelLayout.DisableWidgets(transform);
        var mask=Node("mask").GetComponent<Image>();mask.color=new Color32(19,37,59,150);mask.raycastTarget=true;LargeCashApp.Bind(transform,"mask",FinishAnimations);LargeCashApp.Bind(transform,"btn",OnButton);var buttonImage=button.GetComponent<Image>();if(buttonImage)buttonImage.color=Color.clear;
        foreach(string name in new[]{"row_amount","row_account","row_count","row_sign","row_level"})Node(name).gameObject.SetActive(false);
        foreach(var item in ((JArray)model["rows"]).OfType<JObject>()){
            if(item["state"].Value<string>()=="hidden")continue;var node=Node(item["name"].Value<string>());if(!node)continue;node.gameObject.SetActive(true);var mark=LargeCashApp.Find(node,"mark");mark.GetComponent<Text>().text="";var art=new GameObject("ReceiptMark",typeof(RectTransform),typeof(ReceiptMarkGraphic));art.transform.SetParent(mark,false);art.GetComponent<RectTransform>().sizeDelta=new Vector2(42,42);
            var row=new Row{model=item,rect=(RectTransform)node,title=LargeCashApp.Find(node,"title").GetComponent<Text>(),detail=LargeCashApp.Find(node,"detail").GetComponent<Text>(),progress=LargeCashApp.Find(node,"progress").GetComponent<Text>(),mark=art.GetComponent<ReceiptMarkGraphic>(),opacity=node.gameObject.AddComponent<CanvasGroup>(),reveal=model["animateRows"].Value<bool>()&&item["state"].Value<string>()=="done"};row.rect.pivot=new Vector2(.5f,1);row.opacity.alpha=0;row.mark.raycastTarget=false;row.mark.Spinning=item["state"].Value<string>()=="current"||row.reveal;rows.Add(row);
            row.title.text=Localized(item,"titleKey","titleParams");row.detail.text=Localized(item,"subKey","subParams");var progress=item["progress"] as JArray;row.progress.text=progress!=null&&WithdrawGuideFlow.Number(progress[0]).HasValue&&WithdrawGuideFlow.Number(progress[1])>0?GameText.Get("key_task_progress",progress.Select(v=>(object)v.ToString()).ToArray()):"— / —";bool active=item["state"].Value<string>()=="current";row.detail.gameObject.SetActive(active&&!string.IsNullOrEmpty(item["subKey"].Value<string>()));row.progress.gameObject.SetActive(active&&progress!=null);
        }
        Node("heading").GetComponent<Text>().text=GameText.Get("key_guide_gate_title");Node("amount").GetComponent<Text>().text=model["amount"].Value<string>();Node("status").GetComponent<Text>().text=GameText.Get("key_guide_gate_status");caption.text=GameText.Get(model["confirm"].Value<bool>()?"key_guide_gate_confirm":"key_guide_gate_close");
        foreach(var graphic in panel.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
        // A panel tap, like a mask tap, may finish checks but does not confirm a payout.
        LargeCashApp.Bind(transform,"panel",FinishAnimations);LargeCashApp.Bind(transform,"btn",OnButton);
        Layout();initialized=true;animating=rows.Count>0;RevealRow();
    }
    static string Localized(JObject row,string key,string args){string name=row[key]?.Value<string>();return string.IsNullOrEmpty(name)?"":GameText.Get(name,((JArray)row[args]).Select(v=>(object)v.ToString()).ToArray());}
    static void Place(RectTransform rect,Vector2 position,Vector2 size,Vector2? pivot=null){rect.anchorMin=rect.anchorMax=rect.parent is RectTransform parent?parent.pivot:new Vector2(.5f,.5f);rect.pivot=pivot??new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;}
    static float Style(Text text,float width,int size,bool wrap,bool bold,Color color){text.fontSize=size;text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;text.color=color;text.raycastTarget=false;text.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.resizeTextForBestFit=!wrap;text.resizeTextMinSize=20;text.resizeTextMaxSize=size;text.alignment=TextAnchor.MiddleLeft;text.rectTransform.sizeDelta=new Vector2(width,size+12);float height=wrap?Mathf.Max(size+12,text.preferredHeight):size+12;text.rectTransform.sizeDelta=new Vector2(width,height);return height;}
    static RectTransform Plate(string name,Transform parent,Vector2 position,Vector2 size,Color color,float radius){var go=new GameObject(name,typeof(RectTransform),typeof(RoundedPanelGraphic));go.transform.SetParent(parent,false);go.transform.SetAsFirstSibling();var rect=go.GetComponent<RectTransform>();Place(rect,position,size);var plate=go.GetComponent<RoundedPanelGraphic>();plate.color=color;plate.radius=radius;plate.raycastTarget=false;return rect;}
    void Layout(){
        var ink=new Color32(98,65,43,255);var secondary=new Color32(135,96,71,255);float total=0;var heights=new List<float>();
        var heading=Node("heading").GetComponent<Text>();var amount=Node("amount").GetComponent<Text>();var status=Node("status").GetComponent<Text>();Style(heading,540,36,false,true,ink);Style(amount,550,58,false,true,new Color32(213,63,49,255));Style(status,550,24,true,true,secondary);heading.alignment=amount.alignment=TextAnchor.MiddleCenter;
        foreach(var row in rows){bool active=row.model["state"].Value<string>()=="current";float titleHeight=Style(row.title,480,28,false,active,ink);Place(row.title.rectTransform,new Vector2(-218,-18),new Vector2(480,titleHeight),new Vector2(0,1));Place((RectTransform)row.mark.transform.parent,new Vector2(-263,-36),new Vector2(42,42));float detailHeight=0,height=Mathf.Max(76,titleHeight+36);
            if(row.detail.gameObject.activeSelf){detailHeight=Style(row.detail,480,26,true,false,secondary);Place(row.detail.rectTransform,new Vector2(-218,-titleHeight-30),new Vector2(480,detailHeight),new Vector2(0,1));}float d=titleHeight+(detailHeight>0?detailHeight+12:0);
            if(row.progress.gameObject.activeSelf){Style(row.progress,480,24,false,true,new Color32(167,91,19,255));Place(row.progress.rectTransform,new Vector2(-218,-d-64),new Vector2(480,36),new Vector2(0,1));height=d+120;var p=(JArray)row.model["progress"];double? n=WithdrawGuideFlow.Number(p[0]),limit=WithdrawGuideFlow.Number(p[1]);float ratio=n.HasValue&&limit>0?Mathf.Clamp01((float)(n.Value/limit.Value)):0;
                Plate("ProgressTrack",row.rect,new Vector2(22,-d-37),new Vector2(480,18),new Color32(229,209,170,255),9);if(ratio>0){float width=476*ratio,h=Mathf.Min(14,width);Plate("ProgressValue",row.rect,new Vector2(-216+width/2,-d-37),new Vector2(width,h),new Color32(240,180,61,255),h/2).SetSiblingIndex(1);}
            }else if(active)height=d+36;
            if(active)Plate("CurrentGate",row.rect,new Vector2(0,-height/2),new Vector2(592,height-8),new Color32(255,240,207,255),18);heights.Add(height);total+=height;
        }
        float fullHeight=300+total+32+108+48,top=fullHeight/2;Place(panel,Vector2.zero,new Vector2(650,fullHeight));var existing=panel.GetComponent<Image>();if(existing)existing.color=Color.clear;Plate("ReceiptPaper",panel,Vector2.zero,panel.sizeDelta,new Color32(255,250,242,255),28);
        var border=new GameObject("ReceiptBorder",typeof(RectTransform),typeof(GuideFrameGraphic));border.transform.SetParent(panel,false);Place(border.GetComponent<RectTransform>(),Vector2.zero,new Vector2(642,fullHeight-8));var edge=border.GetComponent<GuideFrameGraphic>();edge.radius=25;edge.thickness=3;edge.color=new Color32(218,186,128,255);edge.raycastTarget=false;
        Plate("HeaderDivider",panel,new Vector2(0,top-226),new Vector2(550,2),new Color32(232,216,187,255),0).SetSiblingIndex(1);Place(heading.rectTransform,new Vector2(0,top-62),heading.rectTransform.sizeDelta);Place(amount.rectTransform,new Vector2(0,top-160),amount.rectTransform.sizeDelta);Place(status.rectTransform,new Vector2(-275,top-250),status.rectTransform.sizeDelta,new Vector2(0,1));
        float y=top-300;for(int i=0;i<rows.Count;i++){Place(rows[i].rect,new Vector2(0,y),new Vector2(650,heights[i]),new Vector2(.5f,1));y-=heights[i];}
        Place(button,new Vector2(0,y-86),new Vector2(530,108));Plate("ConfirmFill",button,Vector2.zero,button.sizeDelta,new Color32(0,139,128,255),24);Style(caption,466,34,false,true,Color.white);caption.alignment=TextAnchor.MiddleCenter;Place(caption.rectTransform,Vector2.zero,caption.rectTransform.sizeDelta);Fit();
    }
    void Fit(){if(panel&&root)panel.localScale=Vector3.one*Mathf.Min(1,Mathf.Max(1,root.rect.width-48)/650,Mathf.Max(1,root.rect.height-64)/panel.rect.height);}
    bool NotifyShown(){if(notified||closing)return !closing;notified=true;if(shown!=null&&!shown(model["revealStatus"].Value<int>())){Abort();return false;}return true;}
    void RevealRow(){while(rowIndex<rows.Count){var row=rows[rowIndex];row.opacity.alpha=1;if(row.model["state"].Value<string>()=="current"&&!NotifyShown())return;if(row.reveal&&row.model["state"].Value<string>()=="done"){row.mark.Spinning=true;elapsed=0;return;}rowIndex++;}animating=false;NotifyShown();}
    void CompleteRow(Row row){bool notify=row.model["animate"].Value<bool>();row.reveal=false;row.model["animate"]=false;row.mark.Spinning=false;row.mark.rectTransform.localRotation=Quaternion.identity;if(notify)seen?.Invoke(row.model["name"].Value<string>());}
    public void FinishAnimations(){if(!initialized||closing||submitting||!animating)return;foreach(var row in rows){row.opacity.alpha=1;if((row.reveal||row.model["animate"].Value<bool>())&&row.model["state"].Value<string>()=="done")CompleteRow(row);else row.mark.Spinning=row.model["state"].Value<string>()=="current";}animating=false;NotifyShown();}
    public void OnButton(){if(!initialized||closing||submitting)return;if(current!=null&&!current()){Abort();return;}if(animating){FinishAnimations();return;}if(model["confirm"].Value<bool>()&&confirm!=null){submitting=true;caption.text=GameText.Get("key_ui_loading");confirm(ok=>{submitting=false;if(this&&!closing)caption.text=GameText.Get("key_guide_gate_confirm");});}else Close();}
    public void Close(){if(!initialized||closing||submitting)return;FinishAnimations();if(closing)return;closing=true;app.ClosePopup(gameObject);closed?.Invoke();}
    void Abort(){if(closing)return;closing=true;app.ClosePopup(gameObject);}
    void Update(){if(!initialized||closing)return;if(!submitting&&current!=null&&!current()){Abort();return;}Fit();elapsed+=Time.unscaledDeltaTime*1f;if(animating&&elapsed>=1&&rowIndex<rows.Count){CompleteRow(rows[rowIndex]);rowIndex++;RevealRow();}foreach(var row in rows)if(row.mark.Spinning)row.mark.rectTransform.Rotate(0,0,-240*Time.unscaledDeltaTime);}
}
}
