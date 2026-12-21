// UI and normalization port from ringsArrowTaskPopupView.js. Lists come from the real service.
using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
public sealed class TaskPanel : MonoBehaviour {
    LargeCashApp app;GameObject itemPrefab;RectTransform content,viewport;string current="daily";
    readonly Dictionary<string,JArray> lists=new Dictionary<string,JArray>();
    readonly Dictionary<string,int> versions=new Dictionary<string,int>();
    readonly List<GameObject> nodes=new List<GameObject>();
    public int ItemCount=>nodes.Count;
    public bool AutoClaimReady(){
        var ordered=TaskListModel.ForTab(lists,current);
        for(int i=0;i<ordered.Length&&i<nodes.Count;i++)if(ordered[i].Status==1){var button=LargeCashApp.Find(nodes[i].transform,"btn_claim").GetComponent<Button>();if(button.IsInteractable()){button.onClick.Invoke();return true;}}
        if(current=="daily"&&TaskListModel.ForTab(lists,"career").Any(entry=>entry.Status==1)){Select("career");return true;}return false;
    }
    public void Initialize(LargeCashApp owner,GameObject prefab) {
        app=owner;itemPrefab=prefab;foreach(var tab in new[]{"daily","career"}){var label=LargeCashApp.Find(transform,"lbl_tab_"+tab).GetComponent<Text>();label.text=GameText.Get("key_task_tab_"+tab);GameText.ApplyFont(label);GameText.FitSingleLine(label);}LargeCashApp.TextAt(transform,"lbl_title_text",GameText.Get("key_task_popup_title"));content=LargeCashApp.Find(transform,"content").GetComponent<RectTransform>();viewport=LargeCashApp.Find(transform,"view").GetComponent<RectTransform>();var host=LargeCashApp.Find(transform,"scroll_view");var scroll=host.GetComponent<ScrollRect>()??host.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
        if(!viewport.GetComponent<RectMask2D>())viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.GetComponent<Image>()??viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
        content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
        LargeCashApp.Bind(transform,"btn_tab_daily",()=>Select("daily"));LargeCashApp.Bind(transform,"btn_tab_career",()=>Select("career"));LargeCashApp.Bind(transform,"mask",app.Close);LargeCashApp.Bind(transform,"btn_close",app.Close);
        Select("daily");Request("career");
    }
    void Select(string tab){current=tab;VisualTabs();Render();if(!lists.ContainsKey(tab))Request(tab);}
    void VisualTabs(){foreach(var tab in new[]{"daily","career"}){bool active=tab==current;foreach(var state in new[]{"active","inactive"}){var t=LargeCashApp.Find(transform,"img_tab_"+tab+"_"+state);if(t)t.gameObject.SetActive((state=="active")==active);}var label=LargeCashApp.Find(transform,"lbl_tab_"+tab);if(label&&label.TryGetComponent<Text>(out var text))text.color=active?Color.white:new Color32(41,69,81,255);var point=LargeCashApp.Find(transform,"tab_"+tab+"_red_point");if(point)point.gameObject.SetActive(lists.ContainsKey(tab)?TaskListModel.ForTab(lists,tab).Any(row=>row.Status==1):(app.userData?[tab=="daily"?"task_point_num":"ltv_task_point_num"]?.Value<int>()??0)>0);}}
    void Request(string tab){int version=versions.TryGetValue(tab,out var v)?v+1:1;versions[tab]=version;var data=tab=="career"?new JObject{{"task_type","ltv"}}:new JObject();
        var wait=tab==current?app.ShowWaiting(transform):null;
        app.service.Request("TaskInfo",data,response=>{wait?.Dispose();if(!this||versions[tab]!=version)return;var rows=response["data"]?["task_list"] as JArray??response["data"]?["data"]?["task_list"] as JArray;if(rows==null){app.status="Task list response is invalid";return;}lists[tab]=rows;VisualTabs();Render();},error=>{wait?.Dispose();if(this)app.status=error;});
    }
    static double Number(JToken row,string key,double fallback=0)=>double.TryParse(row[key]?.ToString(),out var value)?value:fallback;
    void Render(){foreach(var n in nodes)Destroy(n);nodes.Clear();
        var ordered=TaskListModel.ForTab(lists,current);
        content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(viewport.rect.height,ordered.Length*155+24*Mathf.Max(0,ordered.Length-1)+180));content.anchoredPosition=Vector2.zero;
        for(int i=0;i<ordered.Length;i++){
            var entry=ordered[i];var data=(JObject)entry.Raw.DeepClone();data["id"]=entry.Id;var node=Instantiate(itemPrefab,content);node.name="Task_"+entry.Type+"_"+i;nodes.Add(node);var r=node.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-102.5f-179*i);
            double reward=entry.Reward,amount=entry.Amount,target=entry.Target,finished=entry.Finished;string type=entry.Type;
            string desc=TaskListModel.Describe(entry);
            LargeCashApp.TextAt(node.transform,"lbl_reward",LargeCashApp.Money(amount));LargeCashApp.TextAt(node.transform,"lbl_desc",desc);LargeCashApp.TextAt(node.transform,"lbl_progress",Math.Min(finished,target)+"/"+target);
            var bg=LargeCashApp.Find(node.transform,"progress_bg").GetComponent<RectTransform>();var fill=LargeCashApp.Find(node.transform,"progress_fill").GetComponent<RectTransform>();fill.sizeDelta=new Vector2(bg.rect.width*(float)Math.Min(1,finished/target),fill.sizeDelta.y);fill.anchoredPosition=new Vector2(-bg.rect.width/2,fill.anchoredPosition.y);
            int status=entry.Status;string texture=status==1?"task_button_claim":status==2?"task_button_claimed":"task_play_native";var button=LargeCashApp.Find(node.transform,"btn_claim").GetComponent<Image>();button.type=Image.Type.Simple;var sprite=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/"+texture);if(sprite)button.sprite=sprite;
            LargeCashApp.TextAt(node.transform,"lbl_btn",GameText.Get(status==1?"key_task_btn_claim":status==2?"key_task_btn_claimed":"key_task_btn_unfinished"));var label=LargeCashApp.Find(node.transform,"lbl_btn").GetComponent<Text>();label.color=status==0?new Color32(36,91,135,255):Color.white;
            // Cocos shrinks the longer pending caption; retain a readable single line in UGUI.
            label.resizeTextForBestFit=false;if(status==0)label.fontSize=19;GameText.ApplyFont(label);GameText.FitSingleLine(label);
            var icon=LargeCashApp.Find(node.transform,"icon_reward").GetComponent<Image>();icon.sprite=GameText.CountrySprite("money_new_arrow_icon");icon.enabled=icon.sprite!=null;icon.preserveAspect=true;
            LargeCashApp.Bind(node.transform,"btn_claim",()=>{if(status==1)app.OpenTaskReward(data,amount,reward,entry.ClaimType,()=>{if(this){entry.Raw["status"]=2;VisualTabs();Render();Request(entry.Daily?"daily":"career");}});else if(status==0&&type=="level")app.Close();});var claimButton=node.GetComponentsInChildren<Button>(true).First(b=>b.name=="btn_claim");claimButton.interactable=status==1||(status==0&&type=="level");if(status!=1)claimButton.transition=Selectable.Transition.None;
        }
    }
}
}
