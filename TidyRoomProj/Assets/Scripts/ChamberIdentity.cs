using System;
using System.Collections;
using System.Threading;
using LxHdCode.ServerProtocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        Transform identityWalkthrough, identityPointer, identityBubble, identityPortrait, identityShade;
        SceneCaption titleCaption;
        TouchScreenKeyboard titleKeyboard;
        string typedTitle;
        bool revisionTitle;
        bool submittingTitle;
        BackendAgent backendEntry;
        long titleOperation;
        public BackendAgent BackendEntry
        {
            get=>backendEntry;
            set{backendEntry=value;++backendGenerationEntry;onlineConnection=null;portraitFillNeeded=false;PortraitFillMission=null;++titleOperation;++portraitOperation;submittingTitle=false;savingPortrait=false;}
        }
        public Func<string> AssistanceSignatureSupplier {get;set;}
        static readonly string[] PortraitKeys = {
            "Witch", "Dino", "Fish", "Bot", "Pineapple", "Farmer", "Pigeon", "Astro",
            "Pirate", "Cowboy", "Banana", "Cactus", "Tropical", "Robin", "Jones"
        };

        public static string StandardPortraitCode(string signatureEntry)
        {
            uint digest = 2166136261;
            if (signatureEntry != null)
                foreach (char chEntry in signatureEntry) digest = unchecked((digest ^ chEntry) * 16777619u);
            return PortraitKeys[digest % (uint)PortraitKeys.Length];
        }

        static string DevicePortraitCode()
        {
            const string deviceCode = "TidyRoom.Profile.DeviceId";
            bool androidEntry = Application.platform == RuntimePlatform.Android;
            string signatureEntry = androidEntry ? PlayerPrefs.GetString(deviceCode) : null;
            if (string.IsNullOrEmpty(signatureEntry))
            {
                signatureEntry = SystemInfo.deviceUniqueIdentifier;
                if (signatureEntry == SystemInfo.unsupportedIdentifier) signatureEntry = System.Guid.NewGuid().ToString();
                if (androidEntry) { PlayerPrefs.SetString(deviceCode, signatureEntry); PlayerPrefs.Save(); }
            }
            return StandardPortraitCode(signatureEntry);
        }

        void PresentIdentityWalkthrough()
        {
            statusEntry.profileTutorialShown=true;
            identityWalkthrough=new GameObject("Profile Tutorial").transform;
            identityWalkthrough.SetParent(homeEntry,false);
            var shadeTemplateEntry=Resources.Load<GameObject>("Views/NoNetworkDialog").transform.Find("Blackout");
            identityShade=Instantiate(shadeTemplateEntry,identityWalkthrough,false);
            var shadeEntry=identityShade.GetComponent<SpriteRenderer>();
            shadeEntry.sortingLayerName="Dialog";
            shadeEntry.sortingOrder=450;
            shadeEntry.color=new Color(0,0,0,.83f);

            var portrait=homeEntry.Find(HomePageRoute+"/TopUI/ProfileAvatarButton");
            identityPortrait=Instantiate(portrait,identityWalkthrough,false);
            AssignWalkthroughDemand(identityPortrait,500);
            identityPointer=Instantiate(Resources.Load<GameObject>("Views/TutorialHand"),identityWalkthrough,false).transform;
            identityPointer.gameObject.AddComponent<ChamberLessonPointer>().Contact(identityPortrait,-1);
            AssignWalkthroughDemand(identityPointer,550);
            identityBubble=Instantiate(Resources.Load<GameObject>("Views/TextBubble"),identityWalkthrough,false).transform;
            AssignWalkthroughDemand(identityBubble,500);
            Enabled(identityBubble,"Root/PopUpButtonBig",false);
            var legend=identityBubble.Find("Root/Background/Text").GetComponent<SceneCaption>();
            legend.Assign(ChamberDirectory.CopyEntry("PROFILE_TUTORIAL_TOOLTIP","点击这里打开你的个人资料！"));
            var copyEntry=legend.GetComponent<TMPro.TextMeshPro>();
            copyEntry.textWrappingMode=TMPro.TextWrappingModes.Normal;
            copyEntry.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,2.5f);
            copyEntry.ForceMeshUpdate();
            StartCoroutine(RevealWalkthroughLegend(identityBubble.Find("Root"),copyEntry));
        }

        static IEnumerator RevealWalkthroughLegend(Transform baseEntry, TMPro.TextMeshPro copyEntry)
        {
            Vector3 extent = baseEntry.localScale;
            copyEntry.maxVisibleCharacters = 0;
            baseEntry.localScale = Vector3.zero;
            for (float passedEntry = 0; passedEntry < .2f; passedEntry += Time.deltaTime)
            {
                yield return null;
                if (!baseEntry || !baseEntry.gameObject.activeInHierarchy) yield break;
                float tEntry = passedEntry / .2f - 1f;
                baseEntry.localScale = extent * (1f + 2.70158f*tEntry*tEntry*tEntry + 1.70158f*tEntry*tEntry);
            }
            baseEntry.localScale = extent;
            var pauseEntryEntry = new WaitForSeconds(.02f);
            int span = copyEntry.textInfo.characterCount;
            for (int totalEntry = 1; totalEntry <= span; totalEntry++)
            {
                if (!copyEntry || !copyEntry.gameObject.activeInHierarchy) yield break;
                copyEntry.maxVisibleCharacters = totalEntry;
                if(copyEntry.textInfo.characterInfo[totalEntry-1].isVisible)yield return pauseEntryEntry;
            }
        }

        static void AssignWalkthroughDemand(Transform panelEntry,int demand)
        {
            if(!panelEntry.TryGetComponent<SortingGroup>(out var groupEntryEntry))groupEntryEntry=panelEntry.gameObject.AddComponent<SortingGroup>();
            groupEntryEntry.sortingLayerName="Dialog";
            groupEntryEntry.sortingOrder=demand;
        }

        void AdaptIdentityWalkthrough(Vector2 middleEntry,float usableAltitude,float factorEntry)
        {
            var portrait=homeEntry.Find(HomePageRoute+"/TopUI/ProfileAvatarButton");
            identityPortrait.position=portrait.position;
            identityPortrait.localScale=portrait.lossyScale;
            identityBubble.position=new Vector3(middleEntry.x,middleEntry.y+usableAltitude/2-3.08f*factorEntry,-1);
            identityBubble.localScale=new Vector3(.94f,.76f,1)*factorEntry;
            identityShade.localPosition=Vector3.zero;
            float hEntry=roomCamera.orthographicSize*2;
            identityShade.localScale=new Vector3(hEntry*roomCamera.aspect+2,hEntry+2,1);
        }

        void SetupTitleElement()
        {
            typedTitle="";
            var containerEntryEntry=popupEntryEntry.Find("Root/NameInput/Container");
            var entryEntry=containerEntryEntry.Find("Input");
            Enabled(entryEntry,"Canvas",false);
            titleCaption=entryEntry.Find("Entered Name").GetComponent<SceneCaption>();titleCaption.Assign("");titleCaption.gameObject.SetActive(true);
            if(popupEntryEntry.name=="ChangeNameDialog")
            {
                int costEntry=IdentitySettings.CostEntry(statusEntry.nameChangeCount);
                Enabled(popupEntryEntry,"Root/NameInput/ContinueButton",costEntry==0);Enabled(popupEntryEntry,"Root/NameInput/BuyButton",costEntry>0);
                Caption(popupEntryEntry,"Root/NameInput/BuyButton/Button/PressDownTransform/CoinText",costEntry.ToString());
            }
        }

        bool TapTitleElement(Vector2 spot)
        {
            var elementEntryEntry=popupEntryEntry.Find("Root/NameInput");
            if(HitEntry(elementEntryEntry.Find("Container/Input/InputField"),spot))
            {
                revisionTitle=true;
                if(Application.isMobilePlatform&&TouchScreenKeyboard.isSupported)
                    titleKeyboard=TouchScreenKeyboard.Open(typedTitle,TouchScreenKeyboardType.Default,false,false,false,false);
                return true;
            }
            string controlEntry=popupEntryEntry.name=="ChangeNameDialog"?(IdentitySettings.CostEntry(statusEntry.nameChangeCount)==0?"ContinueButton":"BuyButton"):"EnterButton";
            if(!HitEntry(elementEntryEntry.Find(controlEntry),spot))return false;
            if(!string.IsNullOrWhiteSpace(typedTitle))
            {
                EndTitleElement();if(popupEntryEntry.name=="ChangeNameDialog")ArrangeTitleChange();else SubmitTitle();
            }
            return true;
        }

        void RefreshIdentityEntry()
        {
            if(!revisionTitle||!titleCaption)return;
            if(titleKeyboard!=null)
            {
                typedTitle=titleKeyboard.text;
                if(titleKeyboard.status!=TouchScreenKeyboard.Status.Visible)EndTitleElement();
            }
            else
            {
                foreach(char cEntry in Input.inputString)
                {
                    if(cEntry=='\b'&&typedTitle.Length>0)typedTitle=typedTitle.Substring(0,typedTitle.Length-1);
                    else if(cEntry=='\n'||cEntry=='\r')EndTitleElement();
                    else if(!char.IsControl(cEntry))typedTitle+=cEntry;
                }
            }
            if(titleCaption&&titleCaption.caption!=typedTitle)titleCaption.Assign(typedTitle);
        }

        void EndTitleElement()
        {
            revisionTitle=false;
            if(titleKeyboard!=null)titleKeyboard.active=false;
            titleKeyboard=null;
        }

        void SubmitTitle()
        {
            if(!ChamberIdentityCriteria.CheckSound(typedTitle,IdentitySettings,out var issue)){PresentIdentityNotification(issue);return;}
            SubmitIdentityTitle(typedTitle,false);
        }
        async void SubmitIdentityTitle(string titleEntry,bool changingEntry)
        {
            if(submittingTitle)return;
            if(BackendEntry==null){PresentPopup("NoNetworkDialog");return;}
            var agent=BackendEntry;
            var popupEntry=popupEntryEntry;
            int costEntry=changingEntry?IdentitySettings.CostEntry(statusEntry.nameChangeCount):0;
            if(statusEntry.coins<costEntry)return;
            long operationEntry=++titleOperation;
            submittingTitle=true;
            try
            {
                using var deadlineEntryEntry=changingEntry?new CancellationTokenSource(10000):null;
                var reply=await agent.RefreshDisplayNameAsync(new RefreshDisplayNameQuery{
                    DisplayName=titleEntry,TotalAsChange=changingEntry
                },deadlineEntryEntry?.Token??default);
                serviceCallbacksEntry.Enqueue(()=>
                {
                    if(operationEntry!=titleOperation)return;submittingTitle=false;
                    if(!this || BackendEntry!=agent)return;
                    statusEntry.username=titleEntry;statusEntry.nameChangeCount=reply.TitleChangeTotal;
                    if(statusEntry.coins>=costEntry)statusEntry.coins-=costEntry;
                    Commit();
                    RenewCurrencyDisplays();
                    if(popupEntryEntry==popupEntry)
                    {
                        if(changingEntry)PresentPopup("ProfileNameChangeSuccessDialog");else PresentPopup("EditProfileDialog");
                    }
                });
            }
            catch(Exception)
            {
                serviceCallbacksEntry.Enqueue(()=>
                {
                    if(operationEntry!=titleOperation)return;submittingTitle=false;
                    if(this && BackendEntry==agent && popupEntryEntry==popupEntry)PresentIdentityNotification(ChamberDirectory.CopyEntry("CHECK_INTERNET_CONNECTION","Check your internet connection."));
                });
            }
        }
    }
}
