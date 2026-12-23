// UI and normalization port from ringsArrowTaskPopupView.js. Lists come from the real service.
using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "TaskPanel")]
public sealed class MissionPane : MonoBehaviour {
    GrandPayoutApplication application;GameObject objectTemplate;RectTransform bodyEntryEntry,frameEntry;string presentEntry="daily";
    readonly Dictionary<string,JArray> listsEntry=new Dictionary<string,JArray>();
    readonly Dictionary<string,int> versionsEntry=new Dictionary<string,int>();
    readonly List<GameObject> elements=new List<GameObject>();
    public int ObjectTotal=>elements.Count;
    public bool AutoCollectPrepared(){
        var orderedEntry=MissionSequenceData.RegardingTab(listsEntry,presentEntry);
        for(int iEntry=0;iEntry<orderedEntry.Length&&iEntry<elements.Count;iEntry++)if(orderedEntry[iEntry].Status==1){var controlEntry=GrandPayoutApplication.Locate(elements[iEntry].transform,"btn_claim").GetComponent<Button>();if(controlEntry.IsInteractable()){controlEntry.onClick.Invoke();return true;}}
        if(presentEntry=="daily"&&MissionSequenceData.RegardingTab(listsEntry,"career").Any(elementEntryEntry=>elementEntryEntry.Status==1)){SelectEntry("career");return true;}return false;
    }
    public void Prepare(GrandPayoutApplication ownerEntry,GameObject templateEntry) {
        application=ownerEntry;objectTemplate=templateEntry;foreach(var tabEntry in new[]{"daily","career"}){var captionEntry=GrandPayoutApplication.Locate(transform,"lbl_tab_"+tabEntry).GetComponent<Text>();captionEntry.text=SessionCopy.ReadEntry("key_task_tab_"+tabEntry);SessionCopy.UseTypeface(captionEntry);SessionCopy.AdaptSingleLine(captionEntry);}GrandPayoutApplication.CopyOn(transform,"lbl_title_text",SessionCopy.ReadEntry("key_task_popup_title"));bodyEntryEntry=GrandPayoutApplication.Locate(transform,"content").GetComponent<RectTransform>();frameEntry=GrandPayoutApplication.Locate(transform,"view").GetComponent<RectTransform>();var hostEntry=GrandPayoutApplication.Locate(transform,"scroll_view");
        GrandPayoutApplication.AttachEntryEntry(transform,"btn_tab_daily",()=>SelectEntry("daily"));GrandPayoutApplication.AttachEntryEntry(transform,"btn_tab_career",()=>SelectEntry("career"));GrandPayoutApplication.AttachEntryEntry(transform,"mask",application.DismissEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn_close",application.DismissEntry);
        SelectEntry("daily");Query("career");
    }
    void SelectEntry(string tabEntry){presentEntry=tabEntry;VisualTabsEntry();RenderEntry();if(!listsEntry.ContainsKey(tabEntry))Query(tabEntry);}
    void VisualTabsEntry(){foreach(var tabEntry in new[]{"daily","career"}){bool enabledEntry=tabEntry==presentEntry;foreach(var statusEntry in new[]{"active","inactive"}){var tEntry=GrandPayoutApplication.Locate(transform,"img_tab_"+tabEntry+"_"+statusEntry);if(tEntry)tEntry.gameObject.SetActive((statusEntry=="active")==enabledEntry);}var captionEntry=GrandPayoutApplication.Locate(transform,"lbl_tab_"+tabEntry);if(captionEntry&&captionEntry.TryGetComponent<Text>(out var copyEntry))copyEntry.color=enabledEntry?Color.white:new Color32(41,69,81,255);var spot=GrandPayoutApplication.Locate(transform,"tab_"+tabEntry+"_red_point");if(spot)spot.gameObject.SetActive(listsEntry.ContainsKey(tabEntry)?MissionSequenceData.RegardingTab(listsEntry,tabEntry).Any(lineEntryEntry=>lineEntryEntry.Status==1):(application.userData?[tabEntry=="daily"?"task_point_num":"ltv_task_point_num"]?.Value<int>()??0)>0);}}
    void Query(string tabEntry){int revisionEntryEntry=versionsEntry.TryGetValue(tabEntry,out var vEntry)?vEntry+1:1;versionsEntry[tabEntry]=revisionEntryEntry;var recordEntry=tabEntry=="career"?new JObject{{"task_type","ltv"}}:new JObject();
        var waitEntry=tabEntry==presentEntry?application.PresentPending(transform):null;
        application.service.Query("TaskInfo",recordEntry,reply=>{waitEntry?.Dispose();if(!this||versionsEntry[tabEntry]!=revisionEntryEntry)return;var linesEntryEntry=reply["data"]?["task_list"] as JArray??reply["data"]?["data"]?["task_list"] as JArray;if(linesEntryEntry==null){application.status="Task list response is invalid";return;}listsEntry[tabEntry]=linesEntryEntry;VisualTabsEntry();RenderEntry();},issue=>{waitEntry?.Dispose();if(this)application.status=issue;});
    }
    static double Ordinal(JToken lineEntryEntry,string codeEntry,double fallbackEntry=0)=>double.TryParse(lineEntryEntry[codeEntry]?.ToString(),out var entryEntryEntry)?entryEntryEntry:fallbackEntry;
    void RenderEntry(){foreach(var nEntry in elements)Destroy(nEntry);elements.Clear();
        var orderedEntry=MissionSequenceData.RegardingTab(listsEntry,presentEntry);
        bodyEntryEntry.anchoredPosition=Vector2.zero;
        for(int iEntry=0;iEntry<orderedEntry.Length;iEntry++){
            var elementEntryEntry=orderedEntry[iEntry];var recordEntry=(JObject)elementEntryEntry.Raw.DeepClone();recordEntry["id"]=elementEntryEntry.Id;var elementEntryEntryEntry=Instantiate(objectTemplate,bodyEntryEntry);elementEntryEntryEntry.name="Task_"+elementEntryEntry.Type+"_"+iEntry;elements.Add(elementEntryEntryEntry);
            double prize=elementEntryEntry.Reward,quantity=elementEntryEntry.Amount,destinationEntryEntry=elementEntryEntry.Target,completedEntry=elementEntryEntry.Finished;string kindEntryEntry=elementEntryEntry.Type;
            string descEntry=MissionSequenceData.DescribeEntry(elementEntryEntry);
            GrandPayoutApplication.CopyOn(elementEntryEntryEntry.transform,"lbl_reward",GrandPayoutApplication.Funds(quantity));GrandPayoutApplication.CopyOn(elementEntryEntryEntry.transform,"lbl_desc",descEntry);GrandPayoutApplication.CopyOn(elementEntryEntryEntry.transform,"lbl_progress",Math.Min(completedEntry,destinationEntryEntry)+"/"+destinationEntryEntry);
            var bgEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry.transform,"progress_bg").GetComponent<RectTransform>();var fillEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry.transform,"progress_fill").GetComponent<RectTransform>();fillEntry.sizeDelta=new Vector2(bgEntry.rect.width*(float)Math.Min(1,completedEntry/destinationEntryEntry),fillEntry.sizeDelta.y);fillEntry.anchoredPosition=new Vector2(-bgEntry.rect.width/2,fillEntry.anchoredPosition.y);
            int conditionEntryEntry=elementEntryEntry.Status;string bitmap=conditionEntryEntry==1?"task_button_claim":conditionEntryEntry==2?"task_button_claimed":"task_play_native";var controlEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry.transform,"btn_claim").GetComponent<Image>();controlEntry.type=Image.Type.Simple;var imageEntry=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/"+bitmap);if(imageEntry)controlEntry.sprite=imageEntry;
            GrandPayoutApplication.CopyOn(elementEntryEntryEntry.transform,"lbl_btn",SessionCopy.ReadEntry(conditionEntryEntry==1?"key_task_btn_claim":conditionEntryEntry==2?"key_task_btn_claimed":"key_task_btn_unfinished"));var captionEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry.transform,"lbl_btn").GetComponent<Text>();captionEntry.color=conditionEntryEntry==0?new Color32(36,91,135,255):Color.white;
            // Cocos shrinks the longer pending caption; retain a readable single line in UGUI.
            captionEntry.resizeTextForBestFit=false;if(conditionEntryEntry==0)captionEntry.fontSize=19;SessionCopy.UseTypeface(captionEntry);SessionCopy.AdaptSingleLine(captionEntry);
            var symbolEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry.transform,"icon_reward").GetComponent<Image>();symbolEntry.sprite=SessionCopy.CountryImage("money_new_arrow_icon");symbolEntry.enabled=symbolEntry.sprite!=null;symbolEntry.preserveAspect=true;
            GrandPayoutApplication.AttachEntryEntry(elementEntryEntryEntry.transform,"btn_claim",()=>{if(conditionEntryEntry==1)application.EnterMissionPrize(recordEntry,quantity,prize,elementEntryEntry.ClaimType,()=>{if(this){elementEntryEntry.Raw["status"]=2;VisualTabsEntry();RenderEntry();Query(elementEntryEntry.Daily?"daily":"career");}});else if(conditionEntryEntry==0&&kindEntryEntry=="level")application.DismissEntry();});var collectControl=elementEntryEntryEntry.GetComponentsInChildren<Button>(true).First(bEntry=>bEntry.name=="btn_claim");collectControl.interactable=conditionEntryEntry==1||(conditionEntryEntry==0&&kindEntryEntry=="level");if(conditionEntryEntry!=1)collectControl.transition=Selectable.Transition.None;
        }
    }
}
}
