using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomNoticeView")]
public sealed class ChamberAnnouncementPanel : MonoBehaviour {
    public Text title,description,termsCaption,privacyCaption,agreeCaption;
    public Button agree,terms,privacy;
    public EventSystem eventSystem;
    public void Prepare(ChamberAnnouncement ownerEntry,string headingEntryEntry,string bodyEntry,string agreementCopy,string confidentialityCopy,string consentCopy){
        if(eventSystem&&EventSystem.current&&EventSystem.current!=eventSystem)eventSystem.gameObject.SetActive(false);
        title.text=headingEntryEntry;description.text=bodyEntry;termsCaption.text=agreementCopy;privacyCaption.text=confidentialityCopy;agreeCaption.text=consentCopy;
        agree.onClick.AddListener(()=>{ownerEntry.AcceptNotice("");gameObject.SetActive(false);});terms.onClick.AddListener(()=>ownerEntry.OpenNoticeLink("terms"));privacy.onClick.AddListener(()=>ownerEntry.OpenNoticeLink("privacy"));
    }
}
}
