using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool ProfileEditing=>SessionState.GetBool(Session+".ProfileEditing",false);
    static bool ProfileNameDisplay=>SessionState.GetBool(Session+".ProfileNameDisplay",false);
    [MenuItem("Tidy Room/Verify Profile Editing")]
    static void RunProfileEditing(){SessionState.SetBool(Session+".ProfileEditing",true);Run();}
    [MenuItem("Tidy Room/Verify Profile Name Display")]
    static void RunProfileNameDisplay(){SessionState.SetBool(Session+".ProfileNameDisplay",true);RunProfileEditing();}
    sealed class ProfileTransport : HttpMessageHandler
    {
        public bool Fail,Hold;
        public int Calls;
        public Request Last;
        public long Changes;
        public TaskCompletionSource<bool> Release;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellation)
        {
            Calls++;Last=Request.Parser.ParseFrom(await request.Content.ReadAsByteArrayAsync());
            if(Hold){Hold=false;Release=new TaskCompletionSource<bool>();await Release.Task;}
            bool fail=Fail;Fail=false;
            IMessage payload;
            if(Last.Action==RequestAction.UpdateAvatar)payload=new UpdateAvatarResponse();
            else
            {
                var update=Last.Payload.Unpack<UpdateUsernameRequest>();
                if(!fail && update.CountAsChange)Changes++;
                payload=new UpdateUsernameResponse{NameChangeCount=Changes};
            }
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new Response{
                Result=fail?ResponseResult.Failed:ResponseResult.Success,Payload=Any.Pack(payload)}.ToByteArray())};
        }
    }
    static ProfileTransport profileTransport;
    static ServerClient profileClient;
    static int priorProfileCalls;
    static void DisposeProfileTransport()
    {
        if(game)game.Backend=null;
        profileTransport?.Release?.TrySetCanceled();profileClient?.Dispose();profileTransport=null;profileClient=null;
    }
    static void ProfileTap(string path)
    {
        var root=GameObject.Find(game.Dialog).transform;
        game.Tap(game.roomCamera.WorldToScreenPoint(root.Find(path).position));
    }
    static void ProfileOpen()
    {
        game.ApplyLayout(540,960,new Rect(0,0,540,960));
        var button=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/ProfileAvatarButton");
        game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
    }
    static void ProfileName(string text)
    {
        typeof(RoomGame).GetField("typedName",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,text);
        ((WorldLabel)typeof(RoomGame).GetField("nameLabel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game)).Set(text);
    }
    static void TickProfileEditing()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                if(ProfileNameDisplay)
                {
                    game.Progress.username="";PointerEntry("OpenProfile",true);ProfileName("Player9");
                    profileTransport=new ProfileTransport();profileClient=new ServerClient(profileTransport,"https://controlled.invalid");game.Backend=profileClient;
                    step=9;wait=EditorApplication.timeSinceStartup+.1;break;
                }
                var config=new RoomProfileConfig();
                Require(config.Cost(0)==0 && config.Cost(1)==900 && config.Cost(2)==1900 && config.Cost(3)==2900 && config.Cost(long.MaxValue)==2900,
                    "Native name-change costs are free first, then 900/1900/2900 and capped at the last tier.");
                Require(!RoomProfileRules.IsValid("ab",config,out _) && !RoomProfileRules.IsValid(new string('A',16),config,out _) &&
                    RoomProfileRules.IsValid("Player9",config,out _) && RoomProfileRules.IsValid("玩家甲",config,out _) &&
                    !RoomProfileRules.IsValid("Player A",config,out _) && !RoomProfileRules.IsValid("fuck",config,out _),
                    "The original length, Unicode letter/digit and extracted profanity-filter rules reject invalid names before requests.");
                profileTransport=new ProfileTransport();profileClient=new ServerClient(profileTransport,"https://controlled.invalid");game.Backend=profileClient;
                ProfileOpen();
                Require(game.Dialog=="EditProfileDialog","A normal home avatar touch opens the original editing dialog for an existing name.");
                var grid=GameObject.Find("EditProfileDialog").GetComponent<RoomAvatarGrid>();
                Require(grid.contents.childCount==15 && grid.contents.GetComponentsInChildren<SpriteRenderer>(true).All(sprite=>sprite.sprite),
                    "All fifteen original avatar items resolve through texture-importer sprites in the three-column grid.");
                Require(Mathf.Approximately(grid.contents.GetChild(1).localPosition.x-grid.contents.GetChild(0).localPosition.x,1.2f),"The grid preserves the serialized native spacing.");
                ProfileTap("Root/GridArea/AvatarGridContainer/Contents/AvatarDino");
                Require(game.Progress.avatar=="Witch" && GameObject.Find("AvatarDino").transform.Find("Root/SelectedFrame").gameObject.activeSelf,
                    "Selecting an avatar previews its frame without saving prematurely.");
                profileTransport.Hold=true;ProfileTap("Root/SaveButton");ProfileTap("Root/SaveButton");
                Require(profileTransport.Calls==1 && profileTransport.Last.Payload.Unpack<UpdateAvatarRequest>().Avatar=="Dino" && game.Progress.avatar=="Witch",
                    "Repeated save touches send one typed avatar request and wait for its response.");
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 1:
                Capture("unity-profile-avatar-grid");profileTransport.Release.TrySetResult(true);
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 2:
                Require(game.Progress.avatar=="Dino" && game.Dialog=="","Successful avatar response saves the selection and closes its dialog.");
                ProfileOpen();var scroller=GameObject.Find("EditProfileDialog").GetComponent<RoomAvatarGrid>();scroller.ScrollBy(scroller.MaximumOffset);
                ProfileTap("Root/GridArea/AvatarGridContainer/Contents/AvatarJones");
                Require(GameObject.Find("AvatarJones").transform.Find("Root/SelectedFrame").gameObject.activeSelf,"Scrolling the shared grid makes the final row selectable.");
                profileTransport.Fail=true;ProfileTap("Root/SaveButton");wait=EditorApplication.timeSinceStartup+.2;break;
            case 3:
                Require(game.Progress.avatar=="Dino" && game.Dialog=="EditProfileDialog","A rejected avatar update preserves the saved avatar and leaves editing available.");
                ProfileTap("Root/SaveButton");wait=EditorApplication.timeSinceStartup+.2;break;
            case 4:
                Require(game.Progress.avatar=="Jones" && game.Dialog=="","Retrying the avatar update commits only its successful response.");
                ProfileOpen();ProfileTap("Root/ProfileHeader/ChangeNameButton");
                Require(game.Dialog=="ChangeNameDialog" && GameObject.Find("ChangeNameDialog").transform.Find("Root/NameInput/ContinueButton").gameObject.activeSelf,
                    "The native rename entrance shows the free confirmation variant before the first change.");
                ProfileName("PlayerB");ProfileTap("Root/NameInput/ContinueButton");
                Require(game.Dialog=="ProfileAreYouSureDialog","A valid changed name opens the original confirmation dialog.");
                priorProfileCalls=profileTransport.Calls;ProfileTap("Root/Default/NoButton");
                Require(game.Dialog=="ChangeNameDialog" && profileTransport.Calls==priorProfileCalls,"Cancelling confirmation sends no request or charge.");
                ProfileName("PlayerB");ProfileTap("Root/NameInput/ContinueButton");ProfileTap("Root/Default/YesButton");
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 5:
                Require(game.Progress.username=="PlayerB" && game.Progress.nameChangeCount==1 && game.Progress.coins==1000 && game.Dialog=="ProfileNameChangeSuccessDialog",
                    "The first confirmed rename consumes its returned change count, costs no coins and shows the native success dialog.");
                ProfileTap("Root/CloseButton");ProfileTap("Root/ProfileHeader/ChangeNameButton");
                Require(GameObject.Find("ChangeNameDialog").transform.Find("Root/NameInput/BuyButton/Button/PressDownTransform/CoinText").GetComponent<WorldLabel>().caption=="900",
                    "The next name change shows the original 900-coin cost.");
                ProfileName("PlayerC");Capture("unity-profile-paid-name-change");ProfileTap("Root/NameInput/BuyButton");
                profileTransport.Fail=true;ProfileTap("Root/Default/YesButton");wait=EditorApplication.timeSinceStartup+.2;break;
            case 6:
                Require(game.Progress.coins==1000 && game.Progress.username=="PlayerB" && game.Dialog=="ProfileAreYouSureDialog",
                    "A rejected paid rename grants neither a new name nor a local coin deduction.");
                profileTransport.Hold=true;priorProfileCalls=profileTransport.Calls;
                ProfileTap("Root/Default/YesButton");ProfileTap("Root/Default/YesButton");
                Require(profileTransport.Calls==priorProfileCalls+1 && game.Progress.coins==1000,
                    "Repeated confirmation while awaiting a paid response sends one request and does not charge early.");
                profileTransport.Release.TrySetResult(true);wait=EditorApplication.timeSinceStartup+.2;break;
            case 7:
                Require(game.Progress.username=="PlayerC" && game.Progress.nameChangeCount==2 && game.Progress.coins==100,
                    "A successful paid rename commits the returned count and deducts the captured 900 coins once.");
                var saved=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(Save));
                Require(saved.username=="PlayerC" && saved.avatar=="Jones" && saved.coins==100,"Name, avatar and charge persist in the isolated save.");
                ProfileTap("Root/CloseButton");ProfileTap("Root/GridArea/AvatarGridContainer/Contents/AvatarFish");
                profileTransport.Hold=true;ProfileTap("Root/SaveButton");game.Backend=null;profileTransport.Release.TrySetResult(true);
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 8:
                Require(game.Progress.avatar=="Jones","A result from a detached backend cannot overwrite the current profile.");
                game.OpenLevel(3);Require(game.Progress.avatar=="Jones" && game.Progress.username=="PlayerC","Normal room entry preserves the new profile fields.");
                Require(errors.Count==0,"The grouped editing, avatar, rename, cancel, failure and stale-response paths captured zero runtime errors.");
                report.Add("Scope: isolated profile seed, real UI touches, injected text field values and controlled protobuf responses; one scroll boundary. No production connection, full-level replay or APK build.");
                Finish(0);break;
            case 9:
                var entryText=GameObject.Find("Entered Name").GetComponent<TMPro.TMP_Text>();entryText.ForceMeshUpdate();
                report.Add("Input display: text="+entryText.text+", glyphs="+entryText.textInfo.characterCount+", order="+entryText.GetComponent<Renderer>().sortingOrder+", color="+entryText.color+", size="+entryText.fontSize);
                Capture("unity-profile-entered-name");
                Require(entryText.text=="Player9" && entryText.textInfo.characterCount==7 && entryText.GetComponent<Renderer>().sortingOrder==4 &&
                    entryText.color.r*entryText.fontSharedMaterial.GetColor("_FaceColor").r<.2f,"The shared name adapter builds all entered glyphs above the original input background using its original dark style.");
                ProfileTap("Root/NameInput/EnterButton");wait=EditorApplication.timeSinceStartup+.2;break;
            case 10:
                Require(game.Progress.username=="Player9" && game.Progress.nameChangeCount==0 && game.Dialog=="EditProfileDialog" &&
                    !profileTransport.Last.Payload.Unpack<UpdateUsernameRequest>().CountAsChange,
                    "Initial name submission uses CountAsChange=false and continues into the original avatar editor.");
                Require(!GameObject.Find("EditProfileDialog").transform.Find("Root/CloseButton").gameObject.activeSelf,
                    "The tutorial-specific editing dialog preserves the native hidden-close-button initialization.");
                game.Progress.nameChangeCount=1;ProfileTap("Root/ProfileHeader/ChangeNameButton");ProfileName("PlayerC");
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 11:
                var changedText=GameObject.Find("Entered Name").GetComponent<TMPro.TMP_Text>();changedText.ForceMeshUpdate();
                Require(changedText.textInfo.characterCount==7 && changedText.GetComponent<Renderer>().sortingOrder==4 && errors.Count==0,
                    "The rename variant reuses the corrected visible text adapter without runtime errors.");
                Capture("unity-profile-paid-name-change");
                report.Add("Scope: corrected input rendering for initial name and rename, plus the initial-name callback binding; previous avatar and paid-name rule checks reused. Text values injected, submit through the actual UI. No APK build.");
                Finish(0);break;
        }
    }
}
