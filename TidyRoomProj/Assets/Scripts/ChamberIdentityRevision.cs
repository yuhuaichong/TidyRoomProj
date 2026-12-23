using System;
using LxHdCode.ServerProtocol;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        public ChamberIdentitySettings IdentitySettings {get;set;}=new ChamberIdentitySettings();
        string chosenPortrait,queuedIdentityTitle;
        ChamberPortraitMatrix portraitMatrix;
        bool savingPortrait,identityUsingLesson;
        long portraitOperation;
        string PresentPortraitCode=>Array.IndexOf(PortraitKeys,statusEntry.avatar)>=0?statusEntry.avatar:DevicePortraitCode();
        void EnterIdentity(bool usingLesson=false)
        {identityUsingLesson=usingLesson;chosenPortrait=PresentPortraitCode;PresentPopup(string.IsNullOrEmpty(statusEntry.username)?"EnterNamePopUp":"EditProfileDialog");}
        void RenewIdentityPortrait()
        {
            if(homeEntry)homeEntry.Find(HomePageRoute+"/TopUI/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+PresentPortraitCode);
        }
        void SetupIdentityRevision()
        {
            if(Array.IndexOf(PortraitKeys,chosenPortrait)<0)chosenPortrait=PresentPortraitCode;
            Enabled(popupEntryEntry,"Root/CloseButton",!identityUsingLesson);
            Caption(popupEntryEntry,"Root/ProfileHeader/UsernameField/NameText",statusEntry.username);
            portraitMatrix=popupEntryEntry.gameObject.AddComponent<ChamberPortraitMatrix>();
            portraitMatrix.Prepare(PortraitKeys,roomCamera,codeEntry=>
            {
                chosenPortrait=codeEntry;portraitMatrix.SelectEntry(codeEntry);
                popupEntryEntry.Find("Root/ProfileHeader/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+codeEntry);
            });
            portraitMatrix.SelectEntry(chosenPortrait);
            popupEntryEntry.Find("Root/ProfileHeader/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+chosenPortrait);
        }
        void PresentIdentityNotification(string copyEntry)
        {
            var originEntry=popupEntryEntry?popupEntryEntry.Find("Root/NameInput"):null;
            PresentHoveringNotification(copyEntry,originEntry?originEntry.position:(popupEntryEntry?popupEntryEntry.position:Vector3.zero));
        }
        bool DismissIdentityLayer()
        {
            if(popupEntryEntry.name=="ProfileAreYouSureDialog"){PresentPopup("ChangeNameDialog");return true;}
            if(popupEntryEntry.name=="ChangeNameDialog" || popupEntryEntry.name=="ProfileNameChangeSuccessDialog")
            {PresentPopup("EditProfileDialog");return true;}
            return false;
        }
        bool TapIdentityPopup(Vector2 spot)
        {
            string kindEntry=popupEntryEntry.name;
            if(kindEntry=="EditProfileDialog")
            {
                var baseEntry=popupEntryEntry.Find("Root");
                if(HitEntry(baseEntry.Find("SaveButton"),spot)){PersistIdentityPortrait();return true;}
                if(HitEntry(baseEntry.Find("ProfileHeader/ChangeNameButton"),spot)){PresentPopup("ChangeNameDialog");return true;}
                portraitMatrix.TapEntryEntry(spot);return false;
            }
            if(kindEntry=="ChangeNameDialog")
            {
                if(TapTitleElement(spot))return true;
                if(HitEntry(popupEntryEntry.Find("Root/CloseButton"),spot)){PresentPopup("EditProfileDialog");return true;}
            }
            if(kindEntry=="ProfileAreYouSureDialog")
            {
                var baseEntry=popupEntryEntry.Find("Root/Default");
                if(HitEntry(baseEntry.Find("YesButton"),spot)){SubmitIdentityTitle(queuedIdentityTitle,true);return true;}
                if(HitEntry(baseEntry.Find("NoButton"),spot)||HitEntry(baseEntry.Find("CloseButton"),spot)){PresentPopup("ChangeNameDialog");return true;}
            }
            if(kindEntry=="ProfileNameChangeSuccessDialog")
            {
                if(HitEntry(popupEntryEntry.Find("Root/CloseButton"),spot)||HitEntry(popupEntryEntry.Find("Root/PopUpButtonBig"),spot))
                {PresentPopup("EditProfileDialog");return true;}
            }
            return false;
        }
        void ArrangeTitleChange()
        {
            string titleEntry=typedTitle;
            if(!ChamberIdentityCriteria.CheckSound(titleEntry,IdentitySettings,out var issue)){PresentIdentityNotification(issue);return;}
            if(titleEntry==statusEntry.username){PresentIdentityNotification(ChamberDirectory.CopyEntry("NAME_ALREADY_IN_USE","Choose a different name."));return;}
            if(BackendEntry==null){PresentIdentityNotification(ChamberDirectory.CopyEntry("CHECK_INTERNET_CONNECTION","Check your internet connection."));return;}
            if(statusEntry.coins<IdentitySettings.CostEntry(statusEntry.nameChangeCount)){EnterLossShop();return;}
            queuedIdentityTitle=titleEntry;PresentPopup("ProfileAreYouSureDialog");
            Caption(popupEntryEntry,"Root/Default/TextFrame/UsernameBar/UserName",titleEntry);
        }
        async void PersistIdentityPortrait()
        {
            if(savingPortrait)return;
            if(BackendEntry==null){PresentIdentityNotification(ChamberDirectory.CopyEntry("CHECK_INTERNET_CONNECTION","Check your internet connection."));return;}
            if(chosenPortrait==statusEntry.avatar){identityUsingLesson=false;DismissPopup();return;}
            var agent=BackendEntry;var popupEntry=popupEntryEntry;string codeEntry=chosenPortrait;long operationEntry=++portraitOperation;
            savingPortrait=true;
            try
            {
                await agent.RefreshPortraitAsync(new RefreshPortraitQuery{Portrait=codeEntry});
                serviceCallbacksEntry.Enqueue(()=>
                {
                    if(operationEntry!=portraitOperation)return;savingPortrait=false;
                    if(!this || BackendEntry!=agent)return;
                    statusEntry.avatar=codeEntry;Commit();RenewIdentityPortrait();if(popupEntryEntry==popupEntry){identityUsingLesson=false;DismissPopup();}
                });
            }
            catch(Exception)
            {
                serviceCallbacksEntry.Enqueue(()=>
                {
                    if(operationEntry!=portraitOperation)return;savingPortrait=false;
                    if(this && BackendEntry==agent && popupEntryEntry==popupEntry)PresentIdentityNotification(ChamberDirectory.CopyEntry("CHECK_INTERNET_CONNECTION","Check your internet connection."));
                });
            }
        }
    }
}
