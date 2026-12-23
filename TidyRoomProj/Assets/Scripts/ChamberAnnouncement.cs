using UnityEngine;
using UnityEngine.Scripting;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomNotice")]
public sealed class ChamberAnnouncement : MonoBehaviour
    {
        internal const string AgreementAddress = "https://circle.gs/terms-of-use";
        internal const string ConfidentialityAddress = "https://circle.gs/privacy-policy";
        string headingEntryEntryEntry, bodyEntry, agreement, confidentiality, consent;
        public bool Approved { get; private set; }
        public ChamberAnnouncementPanel view;

        void Start()
        {
            headingEntryEntryEntry = ChamberDirectory.CopyEntry("NOTICE", "Notice");
            bodyEntry = ChamberDirectory.CopyEntry("NOTICE_PRIVACY_AND_TERMS_DESCRIPTION",
                "By tapping \"Agree\", you accept the Terms of Service and confirm that you have read the Privacy Policy.");
            agreement = ChamberDirectory.CopyEntry("NOTICE_TERMS_OF_SERVICE", "Terms of Service");
            confidentiality = ChamberDirectory.CopyEntry("NOTICE_PRIVACY_POLICY", "Privacy Policy");
            consent = ChamberDirectory.CopyEntry("NOTICE_AGREE", "Agree");
#if UNITY_ANDROID && !UNITY_EDITOR
            using var playerEntry = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activityEntry = playerEntry.GetStatic<AndroidJavaObject>("currentActivity");
            using var popupEntry = new AndroidJavaClass("com.tidyroom.RoomNoticeDialog");
            popupEntry.CallStatic("show", activityEntry, gameObject.name, headingEntryEntryEntry, bodyEntry, agreement, confidentiality, consent);
#else
            view.Prepare(this,headingEntryEntryEntry,bodyEntry,agreement,confidentiality,consent);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            if(view)view.gameObject.SetActive(false);
#endif
        }

        [Preserve] public void AcceptNotice(string argumentEntry) { Approved = true; }

        [Preserve] public void OpenNoticeLink(string codeEntry)
        {
            if (codeEntry == "terms") Application.OpenURL(AgreementAddress);
            if (codeEntry == "privacy") Application.OpenURL(ConfidentialityAddress);
        }

    }
}
