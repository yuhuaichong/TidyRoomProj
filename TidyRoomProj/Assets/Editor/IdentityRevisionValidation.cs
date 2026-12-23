using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool IdentityRevision=>SessionState.GetBool(Connection+".ProfileEditing",false);
    static bool IdentityTitleDisplay=>SessionState.GetBool(Connection+".ProfileNameDisplay",false);
    [MenuItem("Tidy Room/Verify Profile Editing")]
    static void RunIdentityRevision(){SessionState.SetBool(Connection+".ProfileEditing",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Profile Name Display")]
    static void RunIdentityTitleDisplay(){SessionState.SetBool(Connection+".ProfileNameDisplay",true);RunIdentityRevision();}
    sealed class IdentityCarrier : HttpMessageHandler
    {
        public bool Fail,Hold;
        public int Calls;
        public Query Last;
        public long Changes;
        public TaskCompletionSource<bool> Release;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage query,CancellationToken abortion)
        {
            Calls++;Last=Query.Reader.ParseFrom(await query.Content.ReadAsByteArrayAsync());
            if(Hold){Hold=false;Release=new TaskCompletionSource<bool>();await Release.Task;}
            bool failEntry=Fail;Fail=false;
            IMessage contentsEntry;
            if(Last.ActionEntry==QueryAction.RefreshPortrait)contentsEntry=new RefreshPortraitReply();
            else
            {
                var refresh=Last.Contents.Unpack<RefreshDisplayNameQuery>();
                if(!failEntry && refresh.TotalAsChange)Changes++;
                contentsEntry=new RefreshDisplayNameReply{TitleChangeTotal=Changes};
            }
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new ReplyEntryEntry{
                OutcomeEntry=failEntry?ReplyOutcome.Rejected:ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry)}.ToByteArray())};
        }
    }
    static IdentityCarrier identityCarrier;
    static BackendAgent identityAgent;
    static int priorIdentityCalls;
    static void DisposeIdentityCarrier()
    {
        if(sessionEntry)sessionEntry.BackendEntry=null;
        identityCarrier?.Release?.TrySetCanceled();identityAgent?.Dispose();identityCarrier=null;identityAgent=null;
    }
    static void IdentityTap(string routeEntry)
    {
        var baseEntry=GameObject.Find(sessionEntry.Popup).transform;
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(baseEntry.Find(routeEntry).position));
    }
    static void IdentityEnter()
    {
        sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
        var controlEntry=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/ProfileAvatarButton");
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
    }
    static void IdentityTitle(string copyEntry)
    {
        typeof(ChamberSession).GetField("typedTitle",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(sessionEntry,copyEntry);
        ((SceneCaption)typeof(ChamberSession).GetField("titleCaption",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(sessionEntry)).Assign(copyEntry);
    }
    static void PulseIdentityRevision()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                if(IdentityTitleDisplay)
                {
                    sessionEntry.AdvanceEntryEntry.username="";CursorElement("OpenProfile",true);IdentityTitle("Player9");
                    identityCarrier=new IdentityCarrier();identityAgent=new BackendAgent(identityCarrier,"https://controlled.invalid");sessionEntry.BackendEntry=identityAgent;
                    phaseEntryEntry=9;waitEntry=EditorApplication.timeSinceStartup+.1;break;
                }
                var settingsEntry=new ChamberIdentitySettings();
                Assert(settingsEntry.CostEntry(0)==0 && settingsEntry.CostEntry(1)==900 && settingsEntry.CostEntry(2)==1900 && settingsEntry.CostEntry(3)==2900 && settingsEntry.CostEntry(long.MaxValue)==2900,
                    "Native name-change costs are free first, then 900/1900/2900 and capped at the last tier.");
                Assert(!ChamberIdentityCriteria.CheckSound("ab",settingsEntry,out _) && !ChamberIdentityCriteria.CheckSound(new string('A',16),settingsEntry,out _) &&
                    ChamberIdentityCriteria.CheckSound("Player9",settingsEntry,out _) && ChamberIdentityCriteria.CheckSound("玩家甲",settingsEntry,out _) &&
                    !ChamberIdentityCriteria.CheckSound("Player A",settingsEntry,out _) && !ChamberIdentityCriteria.CheckSound("fuck",settingsEntry,out _),
                    "The original length, Unicode letter/digit and extracted profanity-filter rules reject invalid names before requests.");
                identityCarrier=new IdentityCarrier();identityAgent=new BackendAgent(identityCarrier,"https://controlled.invalid");sessionEntry.BackendEntry=identityAgent;
                IdentityEnter();
                Assert(sessionEntry.Popup=="EditProfileDialog","A normal home avatar touch opens the original editing dialog for an existing name.");
                var matrixEntry=GameObject.Find("EditProfileDialog").GetComponent<ChamberPortraitMatrix>();
                Assert(matrixEntry.contents.childCount==15 && matrixEntry.contents.GetComponentsInChildren<SpriteRenderer>(true).All(imageEntry=>imageEntry.sprite),
                    "All fifteen original avatar items resolve through texture-importer sprites in the three-column grid.");
                Assert(Mathf.Approximately(matrixEntry.contents.GetChild(1).localPosition.x-matrixEntry.contents.GetChild(0).localPosition.x,1.2f),"The grid preserves the serialized native spacing.");
                IdentityTap("Root/GridArea/AvatarGridContainer/Contents/AvatarDino");
                Assert(sessionEntry.AdvanceEntryEntry.avatar=="Witch" && GameObject.Find("AvatarDino").transform.Find("Root/SelectedFrame").gameObject.activeSelf,
                    "Selecting an avatar previews its frame without saving prematurely.");
                identityCarrier.Hold=true;IdentityTap("Root/SaveButton");IdentityTap("Root/SaveButton");
                Assert(identityCarrier.Calls==1 && identityCarrier.Last.Contents.Unpack<RefreshPortraitQuery>().Portrait=="Dino" && sessionEntry.AdvanceEntryEntry.avatar=="Witch",
                    "Repeated save touches send one typed avatar request and wait for its response.");
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 1:
                CaptureEntry("unity-profile-avatar-grid");identityCarrier.Release.TrySetResult(true);
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 2:
                Assert(sessionEntry.AdvanceEntryEntry.avatar=="Dino" && sessionEntry.Popup=="","Successful avatar response saves the selection and closes its dialog.");
                IdentityEnter();var scrollerEntry=GameObject.Find("EditProfileDialog").GetComponent<ChamberPortraitMatrix>();scrollerEntry.ScrollVia(scrollerEntry.UpperLimitShift);
                IdentityTap("Root/GridArea/AvatarGridContainer/Contents/AvatarJones");
                Assert(GameObject.Find("AvatarJones").transform.Find("Root/SelectedFrame").gameObject.activeSelf,"Scrolling the shared grid makes the final row selectable.");
                identityCarrier.Fail=true;IdentityTap("Root/SaveButton");waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 3:
                Assert(sessionEntry.AdvanceEntryEntry.avatar=="Dino" && sessionEntry.Popup=="EditProfileDialog","A rejected avatar update preserves the saved avatar and leaves editing available.");
                IdentityTap("Root/SaveButton");waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 4:
                Assert(sessionEntry.AdvanceEntryEntry.avatar=="Jones" && sessionEntry.Popup=="","Retrying the avatar update commits only its successful response.");
                IdentityEnter();IdentityTap("Root/ProfileHeader/ChangeNameButton");
                Assert(sessionEntry.Popup=="ChangeNameDialog" && GameObject.Find("ChangeNameDialog").transform.Find("Root/NameInput/ContinueButton").gameObject.activeSelf,
                    "The native rename entrance shows the free confirmation variant before the first change.");
                IdentityTitle("PlayerB");IdentityTap("Root/NameInput/ContinueButton");
                Assert(sessionEntry.Popup=="ProfileAreYouSureDialog","A valid changed name opens the original confirmation dialog.");
                priorIdentityCalls=identityCarrier.Calls;IdentityTap("Root/Default/NoButton");
                Assert(sessionEntry.Popup=="ChangeNameDialog" && identityCarrier.Calls==priorIdentityCalls,"Cancelling confirmation sends no request or charge.");
                IdentityTitle("PlayerB");IdentityTap("Root/NameInput/ContinueButton");IdentityTap("Root/Default/YesButton");
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 5:
                Assert(sessionEntry.AdvanceEntryEntry.username=="PlayerB" && sessionEntry.AdvanceEntryEntry.nameChangeCount==1 && sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.Popup=="ProfileNameChangeSuccessDialog",
                    "The first confirmed rename consumes its returned change count, costs no coins and shows the native success dialog.");
                IdentityTap("Root/CloseButton");IdentityTap("Root/ProfileHeader/ChangeNameButton");
                Assert(GameObject.Find("ChangeNameDialog").transform.Find("Root/NameInput/BuyButton/Button/PressDownTransform/CoinText").GetComponent<SceneCaption>().caption=="900",
                    "The next name change shows the original 900-coin cost.");
                IdentityTitle("PlayerC");CaptureEntry("unity-profile-paid-name-change");IdentityTap("Root/NameInput/BuyButton");
                identityCarrier.Fail=true;IdentityTap("Root/Default/YesButton");waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 6:
                Assert(sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.AdvanceEntryEntry.username=="PlayerB" && sessionEntry.Popup=="ProfileAreYouSureDialog",
                    "A rejected paid rename grants neither a new name nor a local coin deduction.");
                identityCarrier.Hold=true;priorIdentityCalls=identityCarrier.Calls;
                IdentityTap("Root/Default/YesButton");IdentityTap("Root/Default/YesButton");
                Assert(identityCarrier.Calls==priorIdentityCalls+1 && sessionEntry.AdvanceEntryEntry.coins==1000,
                    "Repeated confirmation while awaiting a paid response sends one request and does not charge early.");
                identityCarrier.Release.TrySetResult(true);waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 7:
                Assert(sessionEntry.AdvanceEntryEntry.username=="PlayerC" && sessionEntry.AdvanceEntryEntry.nameChangeCount==2 && sessionEntry.AdvanceEntryEntry.coins==100,
                    "A successful paid rename commits the returned count and deducts the captured 900 coins once.");
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(PersistEntry));
                Assert(savedEntry.username=="PlayerC" && savedEntry.avatar=="Jones" && savedEntry.coins==100,"Name, avatar and charge persist in the isolated save.");
                IdentityTap("Root/CloseButton");IdentityTap("Root/GridArea/AvatarGridContainer/Contents/AvatarFish");
                identityCarrier.Hold=true;IdentityTap("Root/SaveButton");sessionEntry.BackendEntry=null;identityCarrier.Release.TrySetResult(true);
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 8:
                Assert(sessionEntry.AdvanceEntryEntry.avatar=="Jones","A result from a detached backend cannot overwrite the current profile.");
                sessionEntry.EnterStage(3);Assert(sessionEntry.AdvanceEntryEntry.avatar=="Jones" && sessionEntry.AdvanceEntryEntry.username=="PlayerC","Normal room entry preserves the new profile fields.");
                Assert(issuesEntry.Count==0,"The grouped editing, avatar, rename, cancel, failure and stale-response paths captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: isolated profile seed, real UI touches, injected text field values and controlled protobuf responses; one scroll boundary. No production connection, full-level replay or APK build.");
                FinishEntryEntry(0);break;
            case 9:
                var elementCopy=GameObject.Find("Entered Name").GetComponent<TMPro.TMP_Text>();elementCopy.ForceMeshUpdate();
                summaryEntryEntry.Add("Input display: text="+elementCopy.text+", glyphs="+elementCopy.textInfo.characterCount+", order="+elementCopy.GetComponent<Renderer>().sortingOrder+", color="+elementCopy.color+", size="+elementCopy.fontSize);
                CaptureEntry("unity-profile-entered-name");
                Assert(elementCopy.text=="Player9" && elementCopy.textInfo.characterCount==7 && elementCopy.GetComponent<Renderer>().sortingOrder==4 &&
                    elementCopy.color.r*elementCopy.fontSharedMaterial.GetColor("_FaceColor").r<.2f,"The shared name adapter builds all entered glyphs above the original input background using its original dark style.");
                IdentityTap("Root/NameInput/EnterButton");waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 10:
                Assert(sessionEntry.AdvanceEntryEntry.username=="Player9" && sessionEntry.AdvanceEntryEntry.nameChangeCount==0 && sessionEntry.Popup=="EditProfileDialog" &&
                    !identityCarrier.Last.Contents.Unpack<RefreshDisplayNameQuery>().TotalAsChange,
                    "Initial name submission uses CountAsChange=false and continues into the original avatar editor.");
                Assert(!GameObject.Find("EditProfileDialog").transform.Find("Root/CloseButton").gameObject.activeSelf,
                    "The tutorial-specific editing dialog preserves the native hidden-close-button initialization.");
                sessionEntry.AdvanceEntryEntry.nameChangeCount=1;IdentityTap("Root/ProfileHeader/ChangeNameButton");IdentityTitle("PlayerC");
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 11:
                var modifiedCopy=GameObject.Find("Entered Name").GetComponent<TMPro.TMP_Text>();modifiedCopy.ForceMeshUpdate();
                Assert(modifiedCopy.textInfo.characterCount==7 && modifiedCopy.GetComponent<Renderer>().sortingOrder==4 && issuesEntry.Count==0,
                    "The rename variant reuses the corrected visible text adapter without runtime errors.");
                CaptureEntry("unity-profile-paid-name-change");
                summaryEntryEntry.Add("Scope: corrected input rendering for initial name and rename, plus the initial-name callback binding; previous avatar and paid-name rule checks reused. Text values injected, submit through the actual UI. No APK build.");
                FinishEntryEntry(0);break;
        }
    }
}

}
