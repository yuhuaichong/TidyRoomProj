using System;
using TidyRoom.ServerProtocol;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        public RoomProfileConfig ProfileConfig {get;set;}=new RoomProfileConfig();
        string selectedAvatar,pendingProfileName;
        RoomAvatarGrid avatarGrid;
        bool savingAvatar,profileFromTutorial;
        long avatarOperation;
        string CurrentAvatarKey=>Array.IndexOf(AvatarKeys,state.avatar)>=0?state.avatar:LocalAvatarKey();
        void OpenProfile(bool fromTutorial=false)
        {profileFromTutorial=fromTutorial;selectedAvatar=CurrentAvatarKey;ShowDialog(string.IsNullOrEmpty(state.username)?"EnterNamePopUp":"EditProfileDialog");}
        void RefreshProfileAvatar()
        {
            if(home)home.Find(HomePagePath+"/TopUI/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+CurrentAvatarKey);
        }
        void SetupProfileEditing()
        {
            if(Array.IndexOf(AvatarKeys,selectedAvatar)<0)selectedAvatar=CurrentAvatarKey;
            Active(modal,"Root/CloseButton",!profileFromTutorial);
            Label(modal,"Root/ProfileHeader/UsernameField/NameText",state.username);
            avatarGrid=modal.gameObject.AddComponent<RoomAvatarGrid>();
            avatarGrid.Initialize(AvatarKeys,roomCamera,key=>
            {
                selectedAvatar=key;avatarGrid.Select(key);
                modal.Find("Root/ProfileHeader/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+key);
            });
            avatarGrid.Select(selectedAvatar);
            modal.Find("Root/ProfileHeader/ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+selectedAvatar);
        }
        void ShowProfileMessage(string text)
        {
            var origin=modal?modal.Find("Root/NameInput"):null;
            ShowFloatingMessage(text,origin?origin.position:(modal?modal.position:Vector3.zero));
        }
        bool CloseProfileLayer()
        {
            if(modal.name=="ProfileAreYouSureDialog"){ShowDialog("ChangeNameDialog");return true;}
            if(modal.name=="ChangeNameDialog" || modal.name=="ProfileNameChangeSuccessDialog")
            {ShowDialog("EditProfileDialog");return true;}
            return false;
        }
        bool TapProfileDialog(Vector2 point)
        {
            string kind=modal.name;
            if(kind=="EditProfileDialog")
            {
                var root=modal.Find("Root");
                if(Hit(root.Find("SaveButton"),point)){SaveProfileAvatar();return true;}
                if(Hit(root.Find("ProfileHeader/ChangeNameButton"),point)){ShowDialog("ChangeNameDialog");return true;}
                avatarGrid.Tap(point);return false;
            }
            if(kind=="ChangeNameDialog")
            {
                if(TapNameEntry(point))return true;
                if(Hit(modal.Find("Root/CloseButton"),point)){ShowDialog("EditProfileDialog");return true;}
            }
            if(kind=="ProfileAreYouSureDialog")
            {
                var root=modal.Find("Root/Default");
                if(Hit(root.Find("YesButton"),point)){SubmitProfileName(pendingProfileName,true);return true;}
                if(Hit(root.Find("NoButton"),point)||Hit(root.Find("CloseButton"),point)){ShowDialog("ChangeNameDialog");return true;}
            }
            if(kind=="ProfileNameChangeSuccessDialog")
            {
                if(Hit(modal.Find("Root/CloseButton"),point)||Hit(modal.Find("Root/PopUpButtonBig"),point))
                {ShowDialog("EditProfileDialog");return true;}
            }
            return false;
        }
        void PrepareNameChange()
        {
            string name=typedName;
            if(!RoomProfileRules.IsValid(name,ProfileConfig,out var error)){ShowProfileMessage(error);return;}
            if(name==state.username){ShowProfileMessage(RoomCatalog.Text("NAME_ALREADY_IN_USE","Choose a different name."));return;}
            if(Backend==null){ShowProfileMessage(RoomCatalog.Text("CHECK_INTERNET_CONNECTION","Check your internet connection."));return;}
            if(state.coins<ProfileConfig.Cost(state.nameChangeCount)){OpenFailureShop();return;}
            pendingProfileName=name;ShowDialog("ProfileAreYouSureDialog");
            Label(modal,"Root/Default/TextFrame/UsernameBar/UserName",name);
        }
        async void SaveProfileAvatar()
        {
            if(savingAvatar)return;
            if(Backend==null){ShowProfileMessage(RoomCatalog.Text("CHECK_INTERNET_CONNECTION","Check your internet connection."));return;}
            if(selectedAvatar==state.avatar){profileFromTutorial=false;CloseDialog();return;}
            var client=Backend;var dialog=modal;string key=selectedAvatar;long operation=++avatarOperation;
            savingAvatar=true;
            try
            {
                await client.UpdateAvatarAsync(new UpdateAvatarRequest{Avatar=key});
                serviceCallbacks.Enqueue(()=>
                {
                    if(operation!=avatarOperation)return;savingAvatar=false;
                    if(!this || Backend!=client)return;
                    state.avatar=key;Persist();RefreshProfileAvatar();if(modal==dialog){profileFromTutorial=false;CloseDialog();}
                });
            }
            catch(Exception)
            {
                serviceCallbacks.Enqueue(()=>
                {
                    if(operation!=avatarOperation)return;savingAvatar=false;
                    if(this && Backend==client && modal==dialog)ShowProfileMessage(RoomCatalog.Text("CHECK_INTERNET_CONNECTION","Check your internet connection."));
                });
            }
        }
    }
}
