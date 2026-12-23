using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source: ringsWithdrawGateGuide.js. Receipt animation never advances server gates.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WithdrawalReceiptPanel")]
public sealed class RedemptionVoucherPane : MonoBehaviour {
    sealed class LineEntryEntry {public JObject model;public RectTransform rect;public Text title,detail,progress;public VoucherStampDrawing mark;public CanvasGroup opacity;public bool reveal;}
    GrandPayoutApplication application;JObject dataEntry;RectTransform pane,baseEntry,controlEntry;Text legend;Func<bool> presentEntry;Func<int,bool> shownEntry;Action<string> seenEntry;Action closedEntry;Action<Action<bool>> approve;
    readonly List<LineEntryEntry> linesEntryEntry=new List<LineEntryEntry>();bool initializedEntry,notifiedEntry,animatingEntry,submittingEntry,closingEntry;int lineOffset;float passedEntry;
    public bool AnimatingEntry=>animatingEntry;public bool SubmittingEntry=>submittingEntry;public bool ShownEntry=>notifiedEntry;public JObject Data=>(JObject)dataEntry.DeepClone();
    public int ShownLines=>linesEntryEntry.Count;public RectTransform Pane=>pane;
    Transform ElementEntry(string titleEntry)=>GrandPayoutApplication.Locate(transform,titleEntry);
    public void Prepare(GrandPayoutApplication ownerEntry,JObject recordEntry,Func<bool> checkPresent,Func<int,bool> onShownEntry,Action<string> onSeenEntry,Action onClosedEntry,Action<Action<bool>> onApprove){
        application=ownerEntry;dataEntry=(JObject)recordEntry.DeepClone();presentEntry=checkPresent;shownEntry=onShownEntry;seenEntry=onSeenEntry;closedEntry=onClosedEntry;approve=onApprove;baseEntry=(RectTransform)transform;baseEntry.anchorMin=Vector2.zero;baseEntry.anchorMax=Vector2.one;baseEntry.offsetMin=baseEntry.offsetMax=Vector2.zero;pane=(RectTransform)ElementEntry("panel");controlEntry=(RectTransform)ElementEntry("btn");legend=GrandPayoutApplication.Locate(controlEntry,"label").GetComponent<Text>();PopupPaneArrangement.DisableWidgetsEntry(transform);
        var maskEntry=ElementEntry("mask").GetComponent<Image>();maskEntry.color=new Color32(19,37,59,150);maskEntry.raycastTarget=true;GrandPayoutApplication.AttachEntryEntry(transform,"mask",FinishAnimationsEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn",OnControl);var controlPicture=controlEntry.GetComponent<Image>();if(controlPicture)controlPicture.color=Color.clear;
        foreach(string titleEntry in new[]{"row_amount","row_account","row_count","row_sign","row_level"})ElementEntry(titleEntry).gameObject.SetActive(false);
        foreach(var objectEntry in ((JArray)dataEntry["rows"]).OfType<JObject>()){
            if(objectEntry["state"].Value<string>()=="hidden")continue;var elementEntryEntryEntry=ElementEntry(objectEntry["name"].Value<string>());if(!elementEntryEntryEntry)continue;elementEntryEntryEntry.gameObject.SetActive(true);var stampEntry=GrandPayoutApplication.Locate(elementEntryEntryEntry,"mark");stampEntry.GetComponent<Text>().text="";var artEntry=GrandPayoutApplication.Locate(stampEntry,"ReceiptMark").gameObject;
            var lineEntryEntry=new LineEntryEntry{model=objectEntry,rect=(RectTransform)elementEntryEntryEntry,title=GrandPayoutApplication.Locate(elementEntryEntryEntry,"title").GetComponent<Text>(),detail=GrandPayoutApplication.Locate(elementEntryEntryEntry,"detail").GetComponent<Text>(),progress=GrandPayoutApplication.Locate(elementEntryEntryEntry,"progress").GetComponent<Text>(),mark=artEntry.GetComponent<VoucherStampDrawing>(),opacity=elementEntryEntryEntry.GetComponent<CanvasGroup>(),reveal=dataEntry["animateRows"].Value<bool>()&&objectEntry["state"].Value<string>()=="done"};lineEntryEntry.rect.pivot=new Vector2(.5f,1);lineEntryEntry.opacity.alpha=0;lineEntryEntry.mark.raycastTarget=false;lineEntryEntry.mark.SpinningEntry=objectEntry["state"].Value<string>()=="current"||lineEntryEntry.reveal;linesEntryEntry.Add(lineEntryEntry);
            lineEntryEntry.title.text=LocalizedEntry(objectEntry,"titleKey","titleParams");lineEntryEntry.detail.text=LocalizedEntry(objectEntry,"subKey","subParams");var advance=objectEntry["progress"] as JArray;lineEntryEntry.progress.text=advance!=null&&RedeemWalkthroughSequence.Ordinal(advance[0]).HasValue&&RedeemWalkthroughSequence.Ordinal(advance[1])>0?SessionCopy.ReadEntry("key_task_progress",advance.Select(vEntry=>(object)vEntry.ToString()).ToArray()):"— / —";bool enabledEntry=objectEntry["state"].Value<string>()=="current";lineEntryEntry.detail.gameObject.SetActive(enabledEntry&&!string.IsNullOrEmpty(objectEntry["subKey"].Value<string>()));lineEntryEntry.progress.gameObject.SetActive(enabledEntry&&advance!=null);
        }
        ElementEntry("heading").GetComponent<Text>().text=SessionCopy.ReadEntry("key_guide_gate_title");ElementEntry("amount").GetComponent<Text>().text=dataEntry["amount"].Value<string>();ElementEntry("status").GetComponent<Text>().text=SessionCopy.ReadEntry("key_guide_gate_status");legend.text=SessionCopy.ReadEntry(dataEntry["confirm"].Value<bool>()?"key_guide_gate_confirm":"key_guide_gate_close");
        foreach(var drawing in pane.GetComponentsInChildren<Graphic>(true))drawing.raycastTarget=false;
        // A panel tap, like a mask tap, may finish checks but does not confirm a payout.
        GrandPayoutApplication.AttachEntryEntry(transform,"panel",FinishAnimationsEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn",OnControl);
        Arrangement();initializedEntry=true;animatingEntry=linesEntryEntry.Count>0;RevealLine();
    }
    static string LocalizedEntry(JObject lineEntryEntry,string codeEntry,string argsEntry){string titleEntry=lineEntryEntry[codeEntry]?.Value<string>();return string.IsNullOrEmpty(titleEntry)?"":SessionCopy.ReadEntry(titleEntry,((JArray)lineEntryEntry[argsEntry]).Select(vEntry=>(object)vEntry.ToString()).ToArray());}
    void Arrangement(){
        foreach(var lineEntryEntry in linesEntryEntry){
            bool enabledEntry=lineEntryEntry.model["state"].Value<string>()=="current";
            GrandPayoutApplication.Locate(lineEntryEntry.rect,"CurrentGate").gameObject.SetActive(enabledEntry);
            var trackEntry=(RectTransform)GrandPayoutApplication.Locate(lineEntryEntry.rect,"ProgressTrack");trackEntry.gameObject.SetActive(lineEntryEntry.progress.gameObject.activeSelf);
            var entryEntryEntry=(RectTransform)GrandPayoutApplication.Locate(trackEntry,"ProgressValue");var pEntry=lineEntryEntry.model["progress"] as JArray;
            double? nEntry=pEntry!=null?RedeemWalkthroughSequence.Ordinal(pEntry[0]):null,limitEntry=pEntry!=null?RedeemWalkthroughSequence.Ordinal(pEntry[1]):null;
            float ratioEntry=nEntry.HasValue&&limitEntry>0?Mathf.Clamp01((float)(nEntry.Value/limitEntry.Value)):0;entryEntryEntry.gameObject.SetActive(ratioEntry>0);entryEntryEntry.anchorMax=new Vector2(ratioEntry,1);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(pane);
    }
    bool NotifyShownEntry(){if(notifiedEntry||closingEntry)return !closingEntry;notifiedEntry=true;if(shownEntry!=null&&!shownEntry(dataEntry["revealStatus"].Value<int>())){AbortEntry();return false;}return true;}
    void RevealLine(){while(lineOffset<linesEntryEntry.Count){var lineEntryEntry=linesEntryEntry[lineOffset];lineEntryEntry.opacity.alpha=1;if(lineEntryEntry.model["state"].Value<string>()=="current"&&!NotifyShownEntry())return;if(lineEntryEntry.reveal&&lineEntryEntry.model["state"].Value<string>()=="done"){lineEntryEntry.mark.SpinningEntry=true;passedEntry=0;return;}lineOffset++;}animatingEntry=false;NotifyShownEntry();}
    void FinishLine(LineEntryEntry lineEntryEntry){bool notifyEntry=lineEntryEntry.model["animate"].Value<bool>();lineEntryEntry.reveal=false;lineEntryEntry.model["animate"]=false;lineEntryEntry.mark.SpinningEntry=false;lineEntryEntry.mark.rectTransform.localRotation=Quaternion.identity;if(notifyEntry)seenEntry?.Invoke(lineEntryEntry.model["name"].Value<string>());}
    public void FinishAnimationsEntry(){if(!initializedEntry||closingEntry||submittingEntry||!animatingEntry)return;foreach(var lineEntryEntry in linesEntryEntry){lineEntryEntry.opacity.alpha=1;if((lineEntryEntry.reveal||lineEntryEntry.model["animate"].Value<bool>())&&lineEntryEntry.model["state"].Value<string>()=="done")FinishLine(lineEntryEntry);else lineEntryEntry.mark.SpinningEntry=lineEntryEntry.model["state"].Value<string>()=="current";}animatingEntry=false;NotifyShownEntry();}
    public void OnControl(){if(!initializedEntry||closingEntry||submittingEntry)return;if(presentEntry!=null&&!presentEntry()){AbortEntry();return;}if(animatingEntry){FinishAnimationsEntry();return;}if(dataEntry["confirm"].Value<bool>()&&approve!=null){submittingEntry=true;legend.text=SessionCopy.ReadEntry("key_ui_loading");approve(okEntry=>{submittingEntry=false;if(this&&!closingEntry)legend.text=SessionCopy.ReadEntry("key_guide_gate_confirm");});}else DismissEntry();}
    public void DismissEntry(){if(!initializedEntry||closingEntry||submittingEntry)return;FinishAnimationsEntry();if(closingEntry)return;closingEntry=true;application.DismissPopupEntry(gameObject);closedEntry?.Invoke();}
    void AbortEntry(){if(closingEntry)return;closingEntry=true;application.DismissPopupEntry(gameObject);}
    void Update(){if(!initializedEntry||closingEntry)return;if(!submittingEntry&&presentEntry!=null&&!presentEntry()){AbortEntry();return;}passedEntry+=Time.unscaledDeltaTime*1f;if(animatingEntry&&passedEntry>=1&&lineOffset<linesEntryEntry.Count){FinishLine(linesEntryEntry[lineOffset]);lineOffset++;RevealLine();}foreach(var lineEntryEntry in linesEntryEntry)if(lineEntryEntry.mark.SpinningEntry)lineEntryEntry.mark.rectTransform.Rotate(0,0,-240*Time.unscaledDeltaTime);}
}
}
