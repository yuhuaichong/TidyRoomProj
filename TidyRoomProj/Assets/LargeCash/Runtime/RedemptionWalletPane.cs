using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source: ringsCashArrowSetView.js, including channel-scoped input caches.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WithdrawalAccountPanel")]
public sealed class RedemptionWalletPane : MonoBehaviour {
    sealed class CardEntry {public RectTransform rect;public Image image;public Text label;public WalkthroughCycleDrawing border;public bool remoteLoaded;public Transform check;}
    sealed class Member {public RectTransform labelRect,inputRect,bg;public Text label;public InputField input;public JObject data;}
    GrandPayoutApplication application;RectTransform pane,baseEntry,choiceEntryEntry;StreamPictures pictures;JArray channelsEntry,members;int chosen,pictureRevision;float paneUpper,bodyUpper,paneLower;bool initializedEntry,verifyingEntry,linkEntry,closingEntry;
    Func<bool> presentEntry;Action<JObject,Action<bool>> validatedEntry;
    readonly List<CardEntry> cardsEntry=new List<CardEntry>();readonly List<Member> linesEntryEntry=new List<Member>();readonly Dictionary<string,JObject> entryStorage=new Dictionary<string,JObject>();
    public int ChosenOffset=>chosen;public JArray ChannelsEntry=>(JArray)channelsEntry.DeepClone();public bool BusyEntry=>verifyingEntry||linkEntry;
    public int OnlinePicturesLoaded=>cardsEntry.Count(cardEntry=>cardEntry.remoteLoaded);
    public InputField EntryEntry(int offsetEntry)=>offsetEntry>=0&&offsetEntry<linesEntryEntry.Count&&linesEntryEntry[offsetEntry].bg.gameObject.activeSelf?linesEntryEntry[offsetEntry].input:null;
    Transform ElementEntry(string titleEntry)=>GrandPayoutApplication.Locate(transform,titleEntry);RectTransform RectEntry(string titleEntry)=>(RectTransform)ElementEntry(titleEntry);
    bool PresentEntry=>this&&!closingEntry&&isActiveAndEnabled&&application.ContainsPopupEntry(gameObject)&&(presentEntry==null||presentEntry());
    static string CopyEntryEntry(JToken credential)=>credential?.Type==JTokenType.Null?"":credential?.ToString()??"";
    static JObject Standards(JObject lineEntryEntry){string walletEntry=CopyEntryEntry(lineEntryEntry["account_label"]);if(walletEntry=="")walletEntry=SessionCopy.ReadEntry("key_cash_set_input_account_placeholder");string titleEntry=CopyEntryEntry(lineEntryEntry["name_label"]);if(titleEntry=="")titleEntry=SessionCopy.ReadEntry("key_cash_set_input_username_placeholder");return new JObject{{"account",walletEntry},{"name",titleEntry}};}
    static JArray StandardMembers(JObject lineEntryEntry){var namesEntry=Standards(lineEntryEntry);return new JArray(new JObject{{"field_value","account"},{"field_desc",namesEntry["account"].DeepClone()},{"fail_desc",namesEntry["account"].DeepClone()},{"field_value_translate","account"}},new JObject{{"field_value","payee_name"},{"field_desc",namesEntry["name"].DeepClone()},{"fail_desc",namesEntry["name"].DeepClone()},{"field_value_translate","name"}});}
    public void Prepare(GrandPayoutApplication ownerEntry,JObject streamRecord,JObject initialEntry,Func<bool> checkPresent,Action<JObject,Action<bool>> onValidatedEntry){
        application=ownerEntry;presentEntry=checkPresent;validatedEntry=onValidatedEntry;baseEntry=(RectTransform)transform;pane=RectEntry("block_panel");pictures=new StreamPictures(this);
        channelsEntry=new JArray(RedemptionLink.ExtractStreamSequence(streamRecord).OfType<JObject>().Select(lineEntryEntry=>{var normalizedEntry=RedemptionLink.NormalizeMembers(lineEntryEntry);return new JObject{{"channel",lineEntryEntry["channel"]?.DeepClone()??new JValue("")},{"sub_channel",lineEntryEntry["sub_channel"]?.DeepClone()??new JValue("")},{"show_channel",lineEntryEntry["show_channel"]?.DeepClone()??lineEntryEntry["name"]?.DeepClone()??new JValue("")},{"channel_pic",RedemptionLink.StreamPicture(lineEntryEntry)},{"tax_desc",lineEntryEntry["tax_desc"]?.DeepClone()??new JValue("")},{"account_type",lineEntryEntry["account_type"]?.DeepClone()??new JValue("")},{"need_field",normalizedEntry.Count>0?normalizedEntry:StandardMembers(lineEntryEntry)}};}));
        var templateEntryEntry=RectEntry("btn_channel_0");var originalsEntry=new List<RectTransform>{templateEntryEntry};for(int iEntry=1;iEntry<channelsEntry.Count;iEntry++){var replicate=Instantiate(templateEntryEntry,templateEntryEntry.parent);replicate.name="WithdrawalChannel"+iEntry;originalsEntry.Add(replicate);}choiceEntryEntry=RectEntry("icon_channel_selected");var layerEntryEntry=ElementEntry("img_channel_select_overlay");if(layerEntryEntry)layerEntryEntry.gameObject.SetActive(false);
        for(int iEntry=0;iEntry<originalsEntry.Count;iEntry++)cardsEntry.Add(ConstructCard(originalsEntry[iEntry],iEntry));linesEntryEntry.Add(ConstructMember(RectEntry("txt_input_account"),RectEntry("txt_account_value"),RectEntry("img_input_account_bg")));linesEntryEntry.Add(ConstructMember(RectEntry("txt_input_username"),RectEntry("txt_username_value"),RectEntry("img_input_username_bg")));
        var pairEntry=RedemptionLink.LocateStream(initialEntry,channelsEntry);if(pairEntry!=null){chosen=channelsEntry.IndexOf(pairEntry);var storedEntry=new JObject();foreach(var member in (JArray)pairEntry["need_field"]){string codeEntry=member["field_value"].Value<string>(),entryEntryEntry=RedemptionLink.MemberEntry(initialEntry,codeEntry);storedEntry[codeEntry]=RedemptionLink.CheckMasked(entryEntryEntry)?"":entryEntryEntry;}entryStorage[StorageCode(pairEntry)]=storedEntry;}
        GrandPayoutApplication.AttachEntryEntry(transform,"btn_submit",SubmitEntry);GrandPayoutApplication.AttachEntryEntry(transform,"btn_close",DismissEntry);GrandPayoutApplication.CopyOn(transform,"txt_enter_account_details",SessionCopy.ReadEntry("key_cash_set_title"));GrandPayoutApplication.CopyOn(transform,"txt_select_account_info",SessionCopy.ReadEntry("key_cash_set_select_account_info"));GrandPayoutApplication.CopyOn(transform,"txt_withdraw_btn",SessionCopy.ReadEntry("key_cash_set_submit_btn"));initializedEntry=true;Renew();
    }
    CardEntry ConstructCard(RectTransform elementEntryEntryEntry,int offsetEntry){
        GrandPayoutApplication.AttachEntryEntry(elementEntryEntryEntry,elementEntryEntryEntry.name,()=>SelectEntry(offsetEntry));
        return new CardEntry{rect=elementEntryEntryEntry,image=GrandPayoutApplication.Locate(elementEntryEntryEntry,"ChannelArtwork").GetComponent<Image>(),label=GrandPayoutApplication.Locate(elementEntryEntryEntry,"ChannelName").GetComponent<Text>(),border=GrandPayoutApplication.Locate(elementEntryEntryEntry,"ChannelBorder").GetComponent<WalkthroughCycleDrawing>(),check=GrandPayoutApplication.Locate(elementEntryEntryEntry,"icon_channel_selected")};
    }
    Member ConstructMember(RectTransform captionEntry,RectTransform copyEntry,RectTransform backgroundEntryEntry){
        return new Member{labelRect=captionEntry,inputRect=copyEntry,bg=backgroundEntryEntry,label=captionEntry.GetComponent<Text>(),input=backgroundEntryEntry.GetComponent<InputField>()};
    }
    string StorageCode(JObject stream)=>CopyEntryEntry(stream["channel"])+"|"+CopyEntryEntry(stream["sub_channel"])+"|"+CopyEntryEntry(stream["show_channel"]);
    void PersistInputs(){if(channelsEntry.Count==0)return;var entryEntry=CollectEntryEntry(false);if(entryEntry!=null)entryStorage[StorageCode((JObject)channelsEntry[chosen])]=entryEntry;}
    public void SelectEntry(int offsetEntry){if(BusyEntry||!PresentEntry||offsetEntry<0||offsetEntry>=channelsEntry.Count)return;PersistInputs();chosen=offsetEntry;Renew();}
    void Renew(){
        int revisionEntryEntry=++pictureRevision;chosen=Mathf.Clamp(chosen,0,Mathf.Max(0,channelsEntry.Count-1));
        for(int iEntry=0;iEntry<cardsEntry.Count;iEntry++){
            var cardEntry=cardsEntry[iEntry];cardEntry.rect.gameObject.SetActive(iEntry<channelsEntry.Count);if(iEntry>=channelsEntry.Count)continue;
            cardEntry.border.color=iEntry==chosen?new Color32(37,141,128,255):new Color32(188,198,200,255);if(cardEntry.check)cardEntry.check.gameObject.SetActive(iEntry==chosen);
            var stream=(JObject)channelsEntry[iEntry];cardEntry.label.text=CopyEntryEntry(stream["show_channel"]);
            pictures.Fetch(RedemptionLink.StreamPicture(stream),imageEntry=>{if(!this||!imageEntry||revisionEntryEntry!=pictureRevision)return;cardEntry.image.sprite=imageEntry;cardEntry.remoteLoaded=true;cardEntry.label.gameObject.SetActive(false);});cardEntry.label.gameObject.SetActive(!cardEntry.image.sprite);
        }
        members=channelsEntry.Count>0?(JArray)channelsEntry[chosen]["need_field"]:new JArray();
        while(linesEntryEntry.Count<members.Count){
            var originEntryEntry=linesEntryEntry[linesEntryEntry.Count-1];var replicate=Instantiate(originEntryEntry.labelRect.parent,originEntryEntry.labelRect.parent.parent);replicate.name="DynamicField"+linesEntryEntry.Count;
            var entryEntry=replicate.GetComponentInChildren<InputField>(true);var copyEntry=entryEntry.textComponent.rectTransform;var captionEntry=replicate.GetComponentsInChildren<Text>(true).First(tEntry=>tEntry.transform.parent==replicate);
            linesEntryEntry.Add(ConstructMember(captionEntry.rectTransform,copyEntry,(RectTransform)entryEntry.transform));
        }
        JObject storedEntry=null;if(channelsEntry.Count>0)entryStorage.TryGetValue(StorageCode((JObject)channelsEntry[chosen]),out storedEntry);
        for(int iEntry=0;iEntry<linesEntryEntry.Count;iEntry++){
            var lineEntryEntry=linesEntryEntry[iEntry];bool shownEntryEntry=iEntry<members.Count;lineEntryEntry.labelRect.parent.gameObject.SetActive(shownEntryEntry);if(!shownEntryEntry)continue;
            lineEntryEntry.data=(JObject)members[iEntry];string codeEntry=lineEntryEntry.data["field_value"].Value<string>(),legend=CopyEntryEntry(lineEntryEntry.data["field_desc"]);lineEntryEntry.label.text=legend;
            lineEntryEntry.input.SetTextWithoutNotify(CopyEntryEntry(storedEntry?[codeEntry]));((Text)lineEntryEntry.input.placeholder).text=legend;
            string variantEntry=CopyEntryEntry(channelsEntry[chosen]["account_type"] is JArray modesEntry?modesEntry.FirstOrDefault():channelsEntry[chosen]["account_type"]).ToLowerInvariant();string lowerEntryEntry=codeEntry.ToLowerInvariant();
            lineEntryEntry.input.keyboardType=lowerEntryEntry.Contains("phone")||lowerEntryEntry=="account"&&variantEntry=="phone"?TouchScreenKeyboardType.PhonePad:lowerEntryEntry.Contains("email")||lowerEntryEntry=="account"&&variantEntry=="email"?TouchScreenKeyboardType.EmailAddress:TouchScreenKeyboardType.Default;
        }
        RectEntry("btn_submit").gameObject.SetActive(channelsEntry.Count>0);LayoutRebuilder.ForceRebuildLayoutImmediate(pane);
    }
    void LateUpdate(){if(initializedEntry&&presentEntry!=null&&!presentEntry())DismissEntry();}
    JObject CollectEntryEntry(bool requiredEntry){var outcomeEntry=new JObject();for(int iEntry=0;iEntry<members.Count;iEntry++){var lineEntryEntry=linesEntryEntry[iEntry];string entryEntryEntry=lineEntryEntry.input.text.Trim();if(requiredEntry&&entryEntryEntry==""){MessageEntry(CopyEntryEntry(lineEntryEntry.data["field_desc"]));lineEntryEntry.input.ActivateInputField();return null;}outcomeEntry[lineEntryEntry.data["field_value"].Value<string>()]=entryEntryEntry;}return outcomeEntry;}
    void MessageEntry(string copyEntry)=>ApplicationMessage.PresentEntryEntryEntry(application.LayerBase,copyEntry);
    public void FillGmTrialFacts(){
        if(BusyEntry||!PresentEntry)return;
        foreach(var lineEntryEntry in linesEntryEntry){if(!lineEntryEntry.bg.gameObject.activeInHierarchy||!string.IsNullOrWhiteSpace(lineEntryEntry.input.text))continue;
            string codeEntry=lineEntryEntry.data["field_value"]?.ToString().ToLowerInvariant()??"";
            lineEntryEntry.input.text=codeEntry.Contains("name")?"GM Test":lineEntryEntry.input.keyboardType==TouchScreenKeyboardType.PhonePad?"2025550147":codeEntry=="cpf"?"52998224725":"gm.test@example.com";
        }
    }
    public void SubmitEntry(){if(BusyEntry||!PresentEntry||channelsEntry.Count==0)return;var entryEntry=CollectEntryEntry(true);if(entryEntry==null)return;var stream=(JObject)channelsEntry[chosen];verifyingEntry=true;RectEntry("btn_submit").GetComponent<Button>().interactable=false;application.service.Query("VerifyBindInfo",new JObject{{"channel",stream["channel"].DeepClone()},{"sub_channel",stream["sub_channel"].DeepClone()},{"info",entryEntry.DeepClone()}},reply=>{if(!PresentEntry)return;verifyingEntry=false;if(RedeemWalkthroughSequence.Ordinal(reply["code"])!=1){Rejected(CopyEntryEntry(reply["message"]));return;}var rejectedEntry=RedemptionLink.EarliestRejectedMember(members,RedemptionLink.InterpretInspectInfo(reply));if(rejectedEntry!=null){Rejected(CopyEntryEntry(rejectedEntry["fail_desc"]));return;}entryStorage[StorageCode(stream)]=(JObject)entryEntry.DeepClone();var infoEntry=RedemptionLink.AssembleAttachInfo(stream,entryEntry);if(validatedEntry==null){DismissEntry();return;}linkEntry=true;validatedEntry(infoEntry,acceptedEntry=>{if(!this)return;linkEntry=false;RectEntry("btn_submit").GetComponent<Button>().interactable=true;});},issue=>{if(PresentEntry){verifyingEntry=false;Rejected(issue);}});}
    void Rejected(string notification){RectEntry("btn_submit").GetComponent<Button>().interactable=true;MessageEntry(string.IsNullOrEmpty(notification)?SessionCopy.ReadEntry("key_cash_set_validation_failed"):notification);}
    public void DismissEntry(){if(linkEntry||closingEntry)return;closingEntry=true;application.DismissPopupEntry(gameObject);}
    void OnDestroy(){closingEntry=true;pictures?.Dispose();}
}
}
