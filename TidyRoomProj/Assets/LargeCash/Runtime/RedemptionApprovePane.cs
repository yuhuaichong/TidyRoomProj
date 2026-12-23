using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source: ringsCashArrowCheckView.js. Sensitive fields use the original mask rule.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WithdrawalConfirmPanel")]
public sealed class RedemptionApprovePane : MonoBehaviour {
    GrandPayoutApplication application;JObject linkEntry;Func<bool> presentEntry;Action reviseEntry,approve;RectTransform pane,baseEntry,infoEntry;StreamPictures pictures;float upperEntry,lowerEntry,bodyUpper;bool initializedEntry,closingEntry;
    readonly List<Text> labelsEntry=new List<Text>(),valuesEntry=new List<Text>();readonly List<GameObject> linesEntry=new List<GameObject>();
    public IReadOnlyList<Text> DisplayValuesEntry=>valuesEntry;
    public bool OnlinePictureLoaded {get;private set;}
    Transform ElementEntry(string titleEntry)=>GrandPayoutApplication.Locate(transform,titleEntry);RectTransform RectEntry(string titleEntry)=>(RectTransform)ElementEntry(titleEntry);
    bool PresentEntry=>this&&!closingEntry&&application.ContainsPopupEntry(gameObject)&&(presentEntry==null||presentEntry());
    public void Prepare(GrandPayoutApplication ownerEntry,JObject streamRecord,JObject walletEntry,Func<bool> checkPresent,Action onReviseEntry,Action onApprove){
        application=ownerEntry;presentEntry=checkPresent;reviseEntry=onReviseEntry;approve=onApprove;baseEntry=(RectTransform)transform;pane=RectEntry("block_panel");infoEntry=RectEntry("info");
        var stream=RedemptionLink.LocateStream(walletEntry,RedemptionLink.ExtractStreamSequence(streamRecord));linkEntry=stream==null?(JObject)walletEntry.DeepClone():RedemptionLink.CombineStream(walletEntry,stream);
        GrandPayoutApplication.CopyOn(transform,"txt_enter_account_details",SessionCopy.ReadEntry("key_cash_check_title"));GrandPayoutApplication.CopyOn(transform,"txt_withdraw_btn",SessionCopy.ReadEntry("key_cash_check_withdraw_btn"));GrandPayoutApplication.CopyOn(transform,"lbl_revise",SessionCopy.ReadEntry("key_cash_check_edit"));ElementEntry("btn_revise").gameObject.SetActive(reviseEntry!=null);
        GrandPayoutApplication.AttachEntryEntry(transform,"btn_close",DismissEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn_revise",ReviseEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn_withdraw",Approve);
        labelsEntry.Add(ElementEntry("txt_input_account").GetComponent<Text>());labelsEntry.Add(ElementEntry("txt_input_username").GetComponent<Text>());valuesEntry.Add(ElementEntry("txt_account_value").GetComponent<Text>());valuesEntry.Add(ElementEntry("txt_username_value").GetComponent<Text>());
        var members=RedemptionLink.NormalizeMembers(linkEntry);if(members.Count==0)members=new JArray(new JObject{{"field_value","account"}},new JObject{{"field_value","payee_name"}});
        while(labelsEntry.Count<members.Count){var lineEntryEntry=Instantiate(labelsEntry[labelsEntry.Count-1].transform.parent,infoEntry);lineEntryEntry.name="DynamicConfirmField"+labelsEntry.Count;var copyEntry=lineEntryEntry.GetComponentsInChildren<Text>(true);labelsEntry.Add(copyEntry[0]);valuesEntry.Add(copyEntry[1]);}
        var primaryEntry=members.OfType<JObject>().FirstOrDefault(member=>Regex.IsMatch(member["field_value"].Value<string>(),"^account$",RegexOptions.IgnoreCase))??members.OfType<JObject>().FirstOrDefault(member=>Regex.IsMatch(member["field_value"].Value<string>(),"^(email|phone|phone_num)$",RegexOptions.IgnoreCase));
        for(int iEntry=0;iEntry<labelsEntry.Count;iEntry++){
            bool shownEntryEntry=iEntry<members.Count;labelsEntry[iEntry].transform.parent.gameObject.SetActive(shownEntryEntry);if(!shownEntryEntry)continue;var member=(JObject)members[iEntry];string codeEntry=member["field_value"].Value<string>();
            labelsEntry[iEntry].text=member==primaryEntry?SessionCopy.ReadEntry("key_cash_field_account"):Regex.IsMatch(codeEntry,"^(name|user_name|payee_name)$",RegexOptions.IgnoreCase)?SessionCopy.ReadEntry("key_cash_field_name"):codeEntry.ToLowerInvariant()=="cpf"?"CPF":member["field_value_translate"]?.ToString()??member["field_desc"]?.ToString()??codeEntry;
            string entryEntryEntry=RedemptionLink.MemberEntry(linkEntry,codeEntry);if(Regex.IsMatch(codeEntry,"^(account|cpf|phone|phone_num|email)$",RegexOptions.IgnoreCase))entryEntryEntry=RedemptionLink.MaskWallet(entryEntryEntry);valuesEntry[iEntry].text=entryEntryEntry==""?"—":entryEntryEntry;
        }
        var displayEntryEntryEntry=ElementEntry("img_channel_preview").GetComponent<Image>();displayEntryEntryEntry.sprite=null;displayEntryEntryEntry.enabled=false;var titleEntry=ElementEntry("lbl_channel_name").GetComponent<Text>();titleEntry.text=linkEntry["show_channel"]?.ToString()??linkEntry["channel_name"]?.ToString()??linkEntry["channel"]?.ToString()??"—";titleEntry.gameObject.SetActive(true);
        pictures=new StreamPictures(this);pictures.Fetch(RedemptionLink.StreamPicture(linkEntry),imageEntry=>{if(!this||!imageEntry)return;displayEntryEntryEntry.sprite=imageEntry;displayEntryEntryEntry.enabled=true;OnlinePictureLoaded=true;titleEntry.gameObject.SetActive(false);LayoutRebuilder.ForceRebuildLayoutImmediate(pane);});initializedEntry=true;LayoutRebuilder.ForceRebuildLayoutImmediate(pane);
    }
    void LateUpdate(){if(initializedEntry&&!PresentEntry)DismissEntry();}
    public void ReviseEntry(){if(!PresentEntry||reviseEntry==null)return;var actionEntry=reviseEntry;DismissEntry();actionEntry();}
    public void Approve(){if(!PresentEntry||approve==null)return;var actionEntry=approve;DismissEntry();actionEntry();}
    public void DismissEntry(){if(closingEntry)return;closingEntry=true;application.DismissPopupEntry(gameObject);}
    void OnDestroy(){closingEntry=true;pictures?.Dispose();}
}
}
