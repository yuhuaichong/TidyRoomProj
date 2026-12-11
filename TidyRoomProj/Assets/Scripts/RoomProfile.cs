using System;
using System.Collections;
using System.Threading;
using TidyRoom.ServerProtocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        Transform profileGuide, profileHand, profileBubble, profileAvatar, profileShade;
        WorldLabel nameLabel;
        TouchScreenKeyboard nameKeyboard;
        string typedName;
        bool editingName;
        bool submittingName;
        ServerClient backend;
        long nameOperation;
        public ServerClient Backend
        {
            get=>backend;
            set{backend=value;++backendGeneration;onlineSession=null;avatarBackfillNeeded=false;AvatarBackfillTask=null;++nameOperation;++avatarOperation;submittingName=false;savingAvatar=false;}
        }
        public Func<string> SupportIdentityProvider {get;set;}
        static readonly string[] AvatarKeys = {
            "Witch", "Dino", "Fish", "Bot", "Pineapple", "Farmer", "Pigeon", "Astro",
            "Pirate", "Cowboy", "Banana", "Cactus", "Tropical", "Robin", "Jones"
        };

        public static string DefaultAvatarKey(string identity)
        {
            uint hash = 2166136261;
            if (identity != null)
                foreach (char ch in identity) hash = unchecked((hash ^ ch) * 16777619u);
            return AvatarKeys[hash % (uint)AvatarKeys.Length];
        }

        static string LocalAvatarKey()
        {
            const string deviceKey = "TidyRoom.Profile.DeviceId";
            bool android = Application.platform == RuntimePlatform.Android;
            string identity = android ? PlayerPrefs.GetString(deviceKey) : null;
            if (string.IsNullOrEmpty(identity))
            {
                identity = SystemInfo.deviceUniqueIdentifier;
                if (identity == SystemInfo.unsupportedIdentifier) identity = System.Guid.NewGuid().ToString();
                if (android) { PlayerPrefs.SetString(deviceKey, identity); PlayerPrefs.Save(); }
            }
            return DefaultAvatarKey(identity);
        }

        void ShowProfileGuide()
        {
            state.profileTutorialShown=true;
            profileGuide=new GameObject("Profile Tutorial").transform;
            profileGuide.SetParent(home,false);
            var shadeTemplate=Resources.Load<GameObject>("Views/NoNetworkDialog").transform.Find("Blackout");
            profileShade=Instantiate(shadeTemplate,profileGuide,false);
            var shade=profileShade.GetComponent<SpriteRenderer>();
            shade.sortingLayerName="Dialog";
            shade.sortingOrder=450;
            shade.color=new Color(0,0,0,.83f);

            var avatar=home.Find(HomePagePath+"/TopUI/ProfileAvatarButton");
            profileAvatar=Instantiate(avatar,profileGuide,false);
            SetGuideOrder(profileAvatar,500);
            profileHand=Instantiate(Resources.Load<GameObject>("Views/TutorialHand"),profileGuide,false).transform;
            profileHand.gameObject.AddComponent<RoomTutorialHand>().Touch(profileAvatar,-1);
            SetGuideOrder(profileHand,550);
            profileBubble=Instantiate(Resources.Load<GameObject>("Views/TextBubble"),profileGuide,false).transform;
            SetGuideOrder(profileBubble,500);
            Active(profileBubble,"Root/PopUpButtonBig",false);
            var caption=profileBubble.Find("Root/Background/Text").GetComponent<WorldLabel>();
            caption.Set(RoomCatalog.Text("PROFILE_TUTORIAL_TOOLTIP","点击这里打开你的个人资料！"));
            var text=caption.GetComponent<TMPro.TextMeshPro>();
            text.textWrappingMode=TMPro.TextWrappingModes.Normal;
            text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,2.5f);
            text.ForceMeshUpdate();
            StartCoroutine(RevealGuideCaption(profileBubble.Find("Root"),text));
        }

        static IEnumerator RevealGuideCaption(Transform root, TMPro.TextMeshPro text)
        {
            Vector3 size = root.localScale;
            text.maxVisibleCharacters = 0;
            root.localScale = Vector3.zero;
            for (float elapsed = 0; elapsed < .2f; elapsed += Time.deltaTime)
            {
                yield return null;
                if (!root || !root.gameObject.activeInHierarchy) yield break;
                float t = elapsed / .2f - 1f;
                root.localScale = size * (1f + 2.70158f*t*t*t + 1.70158f*t*t);
            }
            root.localScale = size;
            var pause = new WaitForSeconds(.02f);
            int length = text.textInfo.characterCount;
            for (int count = 1; count <= length; count++)
            {
                if (!text || !text.gameObject.activeInHierarchy) yield break;
                text.maxVisibleCharacters = count;
                if(text.textInfo.characterInfo[count-1].isVisible)yield return pause;
            }
        }

        static void SetGuideOrder(Transform view,int order)
        {
            if(!view.TryGetComponent<SortingGroup>(out var group))group=view.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerName="Dialog";
            group.sortingOrder=order;
        }

        void FitProfileGuide(Vector2 center,float safeHeight,float factor)
        {
            var avatar=home.Find(HomePagePath+"/TopUI/ProfileAvatarButton");
            profileAvatar.position=avatar.position;
            profileAvatar.localScale=avatar.lossyScale;
            profileBubble.position=new Vector3(center.x,center.y+safeHeight/2-3.08f*factor,-1);
            profileBubble.localScale=new Vector3(.94f,.76f,1)*factor;
            profileShade.localPosition=Vector3.zero;
            float h=roomCamera.orthographicSize*2;
            profileShade.localScale=new Vector3(h*roomCamera.aspect+2,h+2,1);
        }

        void SetupNameEntry()
        {
            typedName="";
            var container=modal.Find("Root/NameInput/Container");
            var input=container.Find("Input");
            Active(input,"Canvas",false);
            var source=input.Find("Canvas/InputField (TMP)/Text Area/Text").GetComponent<WorldLabel>();
            var entered=new GameObject("Entered Name");entered.SetActive(false);entered.transform.SetParent(input,false);
            nameLabel=entered.AddComponent<WorldLabel>();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source),nameLabel);
            // Original UGUI uses a .005 canvas scale; world TMP uses .1 units per point.
            nameLabel.size*=.05f;nameLabel.minSize*=.05f;nameLabel.maxSize*=.05f;
            nameLabel.layerId=container.Find("Title").GetComponent<WorldLabel>().layerId;nameLabel.order=4;nameLabel.caption="";
            entered.SetActive(true);
            var mesh=entered.GetComponent<TMPro.TMP_Text>();mesh.rectTransform.sizeDelta=new Vector2(3,.65f);
            if(modal.name=="ChangeNameDialog")
            {
                int cost=ProfileConfig.Cost(state.nameChangeCount);
                Active(modal,"Root/NameInput/ContinueButton",cost==0);Active(modal,"Root/NameInput/BuyButton",cost>0);
                Label(modal,"Root/NameInput/BuyButton/Button/PressDownTransform/CoinText",cost.ToString());
            }
        }

        bool TapNameEntry(Vector2 point)
        {
            var entry=modal.Find("Root/NameInput");
            if(Hit(entry.Find("Container/Input/InputField"),point))
            {
                editingName=true;
                if(Application.isMobilePlatform&&TouchScreenKeyboard.isSupported)
                    nameKeyboard=TouchScreenKeyboard.Open(typedName,TouchScreenKeyboardType.Default,false,false,false,false);
                return true;
            }
            string button=modal.name=="ChangeNameDialog"?(ProfileConfig.Cost(state.nameChangeCount)==0?"ContinueButton":"BuyButton"):"EnterButton";
            if(!Hit(entry.Find(button),point))return false;
            if(!string.IsNullOrWhiteSpace(typedName))
            {
                EndNameEntry();if(modal.name=="ChangeNameDialog")PrepareNameChange();else SubmitName();
            }
            return true;
        }

        void UpdateProfileInput()
        {
            if(!editingName||!nameLabel)return;
            if(nameKeyboard!=null)
            {
                typedName=nameKeyboard.text;
                if(nameKeyboard.status!=TouchScreenKeyboard.Status.Visible)EndNameEntry();
            }
            else
            {
                foreach(char c in Input.inputString)
                {
                    if(c=='\b'&&typedName.Length>0)typedName=typedName.Substring(0,typedName.Length-1);
                    else if(c=='\n'||c=='\r')EndNameEntry();
                    else if(!char.IsControl(c))typedName+=c;
                }
            }
            if(nameLabel&&nameLabel.caption!=typedName)nameLabel.Set(typedName);
        }

        void EndNameEntry()
        {
            editingName=false;
            if(nameKeyboard!=null)nameKeyboard.active=false;
            nameKeyboard=null;
        }

        void SubmitName()
        {
            if(!RoomProfileRules.IsValid(typedName,ProfileConfig,out var error)){ShowProfileMessage(error);return;}
            SubmitProfileName(typedName,false);
        }
        async void SubmitProfileName(string name,bool changing)
        {
            if(submittingName)return;
            if(Backend==null){ShowDialog("NoNetworkDialog");return;}
            var client=Backend;
            var dialog=modal;
            int cost=changing?ProfileConfig.Cost(state.nameChangeCount):0;
            if(state.coins<cost)return;
            long operation=++nameOperation;
            submittingName=true;
            try
            {
                using var timeout=changing?new CancellationTokenSource(10000):null;
                var response=await client.UpdateUsernameAsync(new UpdateUsernameRequest{
                    Username=name,CountAsChange=changing
                },timeout?.Token??default);
                serviceCallbacks.Enqueue(()=>
                {
                    if(operation!=nameOperation)return;submittingName=false;
                    if(!this || Backend!=client)return;
                    state.username=name;state.nameChangeCount=response.NameChangeCount;
                    if(state.coins>=cost)state.coins-=cost;
                    Persist();
                    RefreshCurrencyDisplays();
                    if(modal==dialog)
                    {
                        if(changing)ShowDialog("ProfileNameChangeSuccessDialog");else ShowDialog("EditProfileDialog");
                    }
                });
            }
            catch(Exception)
            {
                serviceCallbacks.Enqueue(()=>
                {
                    if(operation!=nameOperation)return;submittingName=false;
                    if(this && Backend==client && modal==dialog)ShowProfileMessage(RoomCatalog.Text("CHECK_INTERNET_CONNECTION","Check your internet connection."));
                });
            }
        }
    }
}
