using System.Collections;
using System.Linq;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        Transform tutorial,badge;
        RoomFeedbackMilestones badgeMilestones;
        Coroutine badgeAnimation;
        public float OrderProgress
        {
            get
            {
                int total=0,inFlight=0;foreach(var order in level.Orders)total+=order.Count;
                foreach(int count in basketFlights.Values)inFlight+=count;
                return total>0?Mathf.Clamp01(RoomFeedbackProgress.Delivered(level,state)-(float)inFlight/total):0;
            }
        }
        const string HomePagePath="UI/Pages/Root/HomePage";
        const string SettingsRoot="UI/Pages/Root/SettingsPage/Root";
        const string NotificationPref="TidyRoom.Notifications";
        bool notificationRequestPending;
        const string PlayButtonPath="Root/PlayButtonPrefab";
        string homePage;
        int LifeIntervalSeconds=1800, RefillLivesPrice=900;
        long displayedLifeSecond=-1;
        public bool IsHome => home;
        public string HomePage => homePage;
        void SetupPinch()
        {
            if(state.level!=2||state.pinchLearned||state.removed.Count>0)return;
            tutorial=Instantiate(Resources.Load<GameObject>("Views/LevelTutorialView"),levelView,false).transform;
            Active(tutorial,"TapHand",false);
            Active(tutorial,"Bubble/Root/PopUpButtonBig",false);
            Label(tutorial,"Bubble/Root/Background/Text",RoomCatalog.Text("TUTORIAL_PINCH_ZOOM","双指张开即可放大"));
            var bubble=tutorial.Find("Bubble/Root/Background");
            foreach(var part in bubble.GetComponentsInChildren<SpriteRenderer>())
            {
                var size=part.size;
                size.y*=.58f;part.size=size;
            }
            bubble.Find("Text").localPosition+=Vector3.down*.15f;
            var caption=bubble.Find("Text").GetComponent<TMPro.TextMeshPro>();
            caption.ForceMeshUpdate();
            StartCoroutine(RevealGuideCaption(tutorial.Find("Bubble/Root"),caption));
            foreach(var r in tutorial.GetComponentsInChildren<SpriteRenderer>(true))
                if(!r.GetComponentInParent<UnityEngine.Rendering.SortingGroup>()) {r.sortingLayerName="UI";r.sortingOrder+=95;}
            var center=new Vector3(roomCamera.transform.position.x,roomCamera.transform.position.y,0);
            var diagonal=new Vector3(1,-1,0)*.70710677f;
            tutorial.Find("PinchHandA").gameObject.AddComponent<RoomTutorialHand>().Drag(center+diagonal*.15f,center+diagonal*.8f,3);
            tutorial.Find("PinchHandB").gameObject.AddComponent<RoomTutorialHand>().Drag(center-diagonal*.15f,center-diagonal*.8f,7);
            AnimatePinch();
        }
        void AnimatePinch()
        {
            if(!tutorial||modal||home)return;
            tutorial.Find("Bubble").position=new Vector3(top.position.x,top.position.y-2.5f,0);
        }
        void UpdateBadge()
        {
            if(home || state.lost)return;
            badgeMilestones??=new RoomFeedbackMilestones(OrderProgress);
            if(!badgeMilestones.Advance(OrderProgress,out float from,out float to))return;
            if(!badge) badge=Instantiate(Resources.Load<GameObject>("Views/ProgressBadge"),levelView,false).transform;
            if(badgeAnimation!=null)StopCoroutine(badgeAnimation);
            badge.gameObject.SetActive(true);
            float boardTop=hud.Find("Tray/Slot0/Root").GetComponentsInChildren<SpriteRenderer>()
                .First(renderer=>renderer.name=="Background" && renderer.enabled).bounds.min.y;
            float right=roomCamera.transform.position.x+roomCamera.orthographicSize*roomCamera.aspect;
            badgeAnimation=StartCoroutine(badge.GetComponent<RoomProgressBadge>().Play(from,to,right,boardTop,
                ()=>BurstBadgeEffects(badge.Find("Ring/FxAnchor"))));
        }
        int BaseWinCoins=20,normalWinMultiplier=1,hardWinMultiplier=3,superWinMultiplier=5;
        int currentWinReward;
        int WinMultiplier => level.Difficulty==1?hardWinMultiplier:level.Difficulty==2?superWinMultiplier:normalWinMultiplier;
        int WinCoins => BaseWinCoins*WinMultiplier;
        [System.Serializable] sealed class WinTagArt {public FeedbackStyle hard,superX,superMultiplier;}
        WinTagArt winTagArt;
        void SetWinTagStyle(WorldLabel label,FeedbackStyle style)
        {
            label.styleKey=style.name;label.face=style.face;label.edge=style.edge;label.width=style.width;label.dilate=style.dilate;
            label.underlay=style.underlay;label.underColor=style.underColor;label.underOffsetX=style.underOffsetX;
            label.underOffsetY=style.underOffsetY;label.underDilate=style.underDilate;label.underSoftness=style.underSoftness;label.Set(label.caption);
        }
        void SetupWin()
        {
            currentWinReward=WinCoins;
            ClearFeedbackEffects();
            if(badge)badge.gameObject.SetActive(false);
            var dialog=modal;
            var root=dialog.Find("Root");
            dialog.Find("Blackout").GetComponent<SpriteRenderer>().color=new Color(0,0,0,190f/255f);
            foreach(var label in root.Find("LevelWinTitle").GetComponentsInChildren<WorldLabel>(true)) label.Set("完美!");
            Label(root,"Reward/Coin/Root/Text","0");
            Label(root,"DoubleReward/ContinueButton/Button/PressDownTransform/BaseText","继续");
            Label(root,"DoubleReward/DoubleRewardButton/Button/PressDownTransform/BaseText","领取 x2");
            Label(root,"DoubleReward/DoubleRewardButton/Button/PressDownTransform/BaseText (1)",(WinCoins*2).ToString());
            Active(root,"DoubleReward",CanOfferDoubleReward);Active(root,"Single",!CanOfferDoubleReward);
            Label(root,"Single/ContinueButton/Button/PressDownTransform/BaseText","继续");
            Active(dialog,"Root",true);Active(dialog,"Logo",true);
            var logo=dialog.Find("Logo/LogoIcon").GetComponent<Animator>();
            if(logo)logo.Play("LevelWinLogoAnimation",0,0);
            var tag=root.Find("DialogMultiplierTag");
            int multiplier=WinMultiplier;
            tag.gameObject.SetActive(multiplier>1);
            if(multiplier>1)
            {
                var face=tag.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
                var sprite=Resources.Load<Sprite>("Interface/"+(level.Difficulty==1?"RewardTagPurple":"RewardTagRed"));
                face.Find("Left").GetComponent<SpriteRenderer>().sprite=sprite;
                face.Find("Right").GetComponent<SpriteRenderer>().sprite=sprite;
                Active(face,"Text",false);
                Label(face,"Multiplier Reward/Text",multiplier.ToString());
                winTagArt??=JsonUtility.FromJson<WinTagArt>(Resources.Load<TextAsset>("WinRewardArt").text);
                SetWinTagStyle(face.Find("Multiplier Reward/x").GetComponent<WorldLabel>(),level.Difficulty==1?winTagArt.hard:winTagArt.superX);
                SetWinTagStyle(face.Find("Multiplier Reward/Text").GetComponent<WorldLabel>(),level.Difficulty==1?winTagArt.hard:winTagArt.superMultiplier);
            }
            var presentation=dialog.gameObject.AddComponent<RoomWinPresentation>();
            presentation.Initialize(multiplier,manual=>
            {
                if(manual)foreach(var system in dialog.GetComponentsInChildren<ParticleSystem>())
                    if(system.name.StartsWith("LevelWinConfettiParticle",System.StringComparison.Ordinal))system.Stop(false,ParticleSystemStopBehavior.StopEmitting);
                Sound(AudioClipType.LevelEndRewardShow);Sound(AudioClipType.LevelEndWinRewardShimmer);
            },()=>
            {
                Sound(AudioClipType.RewardClaim);
                var amount=root.Find("Reward/Coin/Root/Text");
                var effect=PickupEffect("UIHitParticles",amount.parent,amount.position,1000);
                effect.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName="Dialog";
                effect.transform.localScale=Vector3.one*1.5f;
                StartCoroutine(ReleasePickupEffect(effect));
            },BaseWinCoins);
            PlayVictoryParticles(dialog);
        }
        void FinishLevel(int rewardMultiplier=1)
        {
            ShowLevelEndInterstitial(true,()=>CompleteLevelReward(rewardMultiplier));
        }
        void CompleteLevelReward(int rewardMultiplier)
        {
            int before=state.coins;
            int amount=currentWinReward*rewardMultiplier;
            int next=state.level==int.MaxValue?state.level:state.level+1;
            int coins=state.coins+amount;
            state=new RoomProgress{level=next,coins=coins,lives=state.lives,lifeTick=state.lifeTick,maxLifeAmountOverride=state.maxLifeAmountOverride,seconds=LoadRoomLevel(next).TimeLimit,
                profileTutorialShown=state.profileTutorialShown,purchaseTransactions=state.purchaseTransactions,
                username=state.username,avatar=state.avatar,nameChangeCount=state.nameChangeCount,noAds=state.noAds,
                adContinuationDay=state.adContinuationDay,adContinuationDayCount=state.adContinuationDayCount,bonuses=state.bonuses,
                server=state.server,firstTryWinCount=state.firstTryWinCount,commercialState=state.commercialState};
            ShowHome();
            StartCoinCollection(amount,before);
        }
        void SyncSettings(Transform view)
        {
            foreach(var t in view.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!="OffIcon")continue;
                for(var ancestor=t.parent;ancestor&&ancestor!=view;ancestor=ancestor.parent)
                {
                    string setting=null;
                    if(ancestor.name.Contains("Music"))setting="Music";
                    else if(ancestor.name.Contains("Sound"))setting="Sound";
                    else if(ancestor.name.Contains("Vibration"))setting="Vibration";
                    else if(ancestor.name.Contains("Hint"))setting="Hints";
                    if(setting==null)continue;
                    t.gameObject.SetActive(PlayerPrefs.GetInt("TidyRoom."+setting,1)==0);break;
                }
            }
        }
        void ToggleSetting(string setting,Transform view)
        {
            var pref="TidyRoom."+(setting=="Hint"?"Hints":setting);
            int value=1-PlayerPrefs.GetInt(pref,1);
            PlayerPrefs.SetInt(pref,value);PlayerPrefs.Save();
            if(setting=="Music")
            {
                if(value==0)music.Pause();
                else
                {
                    music.UnPause();
                    if(!music.isPlaying&&music.clip)music.Play();
                }
            }
            SyncSettings(view);
        }
        void SetHomePage(string pageName)
        {
            homePage=pageName;
            var backdrop=home.Find("Root/Background/HomeBackground/Root/Background");
            backdrop.localPosition=Vector3.zero;
            var pages=home.Find("UI/Pages/Root");
            foreach(Transform page in pages)
            {
                if(!page.name.EndsWith("Page"))continue;
                page.gameObject.SetActive(page.name==pageName);
                if(page.gameObject.activeSelf)page.localPosition=Vector3.zero;
            }
            var nav=home.Find("UI/NavigationBar/Root");
            LayoutTabs(nav,pageName);
            var pageRoot=home.Find(HomePagePath);
            if(pageName=="SettingsPage")
            {
                var settings=pages.Find("SettingsPage/Root");
                Active(settings,"VersionButton",true);
                Active(settings,"SupportSection/WithoutConsentButton",false);
                RefreshNotificationToggle();
            }
            if(pageName=="ShopPage")SetShop(pages.Find("ShopPage"));
            var play=pageRoot.Find(PlayButtonPath+"/Button/PressDownTransform");
            Active(play,"Simple",false);Active(play,"Default",true);
            int difficulty=LoadRoomLevel(state.level,state.sourceLevel).Difficulty;
            var (textGroup,surfaceName,backgroundName)=difficulty switch
            {
                1 => ("HardText","PopUpButtonPurple","PlayButtonHardLevelBackground"),
                2 => ("SuperHardText","PopUpButtonRed","PlayButtonSuperHardLevelBackground"),
                _ => ("DefaultText","PlayButton","PlayButtonBackground")
            };
            foreach(Transform variant in play.Find("Default"))variant.gameObject.SetActive(variant.name==textGroup);
            var heading=play.Find("Default/"+textGroup);
            string levelTitle="第"+state.level+"关";
            Label(heading,"BaseText",levelTitle);
            Label(heading,"BaseTextShadow",levelTitle);
            var buttonRoot=pageRoot.Find(PlayButtonPath);
            var surface=Resources.Load<Sprite>("Interface/"+surfaceName);
            var backing=Resources.Load<Sprite>("Interface/"+backgroundName);
            foreach(string side in new[]{"Left","Right"})
            {
                buttonRoot.Find("Background"+side).GetComponent<SpriteRenderer>().sprite=backing;
                play.Find("BaseTop"+side).GetComponent<SpriteRenderer>().sprite=surface;
            }
            var header=pageRoot.Find("TopUI");
            header.Find("ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+CurrentAvatarKey);
            Active(header,"LiveOpsContainer",false);
            const string lives="LivesButton/Button/PressDownTransform/";
            Active(header,lives+"InfiniteLifeTimerContainer",false);
            Active(header,lives+"LifeTimerContainer",true);
            RefreshLifeDisplay();
            SyncSettings(home);
        }
        void SetShop(Transform shop,string balancePath="Background/CoinsButton")
        {
            Label(shop,balancePath+"/Button/PressDownTransform/Text",state.coins.ToString());
            var content=shop.Find("ScrollArea/Scroll/Root");
            Active(content,"NoAds",false);
            var offers=content.Find("Offers");
            offers.localPosition=Vector3.zero;
            offers.localScale=Vector3.one;
            var catalog=Resources.Load<TextAsset>("ShopCatalog");
            var entries=JsonUtility.FromJson<ShopCatalog>(catalog.text).entries;
            for(int i=0;i<entries.Length;i++)
            {
                var row=offers.Find("Root/BundleOfferEntry - "+(i+1)+"/Root");
                Active(row,"Ribbon",false);
                Label(row,"CoinAmountText",entries[i].coins);
                string price=entries[i].displayPrice;
                if(modal && shop.parent==modal && price.StartsWith("US$",System.StringComparison.Ordinal))
                    price=price.Substring(2);
                Label(row,"BuyButton/Button/PressDownTransform/Text",price);
            }
        }
        [System.Serializable] class ShopCatalog {public ShopEntry[] entries;}
        [System.Serializable] class ShopEntry
        {
            public string coins,displayPrice,productId;
            public int coinAmount,boosterCount,infiniteLivesMinutes;
            public int freezer,hammer,wand,brush,infiniteFreezerMinutes;
            public bool noAds;
        }
        [System.Serializable] class TabCatalog {public TabStyle[] tabs;}
        [System.Serializable] class TabStyle
        {
            public string name;
            public Vector3 DefaultIconPosition,SelectedIconPosition,DefaultIconScale,SelectedIconScale;
            public Vector3 DefaultTextPosition,SelectedTextPosition,DefaultTextScale,SelectedTextScale;
            public Vector3 DefaultColliderSize,SelectedColliderSize;
        }
        static TabCatalog tabs;
        static void LayoutTabs(Transform nav,string pageName)
        {
            tabs??=JsonUtility.FromJson<TabCatalog>(Resources.Load<TextAsset>("HomeTabs").text);
            string current=pageName.Replace("Page","Button");
            const float scale=.807f;
            float total=0;
            foreach(var tab in tabs.tabs)total+=(tab.name==current?tab.SelectedColliderSize.x:tab.DefaultColliderSize.x)*scale;
            float edge=-total/2;
            foreach(var tab in tabs.tabs)
            {
                var button=nav.Find(tab.name);bool selected=tab.name==current;
                float width=(selected?tab.SelectedColliderSize.x:tab.DefaultColliderSize.x)*scale;
                button.localScale=Vector3.one*scale;
                button.localPosition=new Vector3(edge+width/2,0,0);edge+=width;
                Active(button,"Selected",selected);Active(button,"Default",!selected);Active(button,"Text",selected);
                var icon=button.Find("Icon");var label=button.Find("Text");
                var pos=selected?tab.SelectedIconPosition:tab.DefaultIconPosition;
                if(!selected)pos.x=0;
                icon.localPosition=pos;icon.localScale=selected?tab.SelectedIconScale:tab.DefaultIconScale;
                label.localPosition=selected?tab.SelectedTextPosition:tab.DefaultTextPosition;
                label.localScale=selected?tab.SelectedTextScale:tab.DefaultTextScale;
                Label(button,"Text",tab.name=="HomeButton"?"主页":tab.name=="ShopButton"?"商店":"设置");
            }
        }
        void FitHome(Vector2 center,float w,float h)
        {
            float factor=Mathf.Min(1,w/4.6154f,h/8);
            var nav=home.Find("UI/NavigationBar");
            nav.localScale=Vector3.one*factor;nav.localPosition=new Vector3(center.x,center.y-h/2,-1);
            var header=home.Find(HomePagePath+"/TopUI");
            header.localScale=Vector3.one*factor;
            header.localPosition=new Vector3(center.x,center.y+h/2-.9f*factor,0);
            var play=home.Find(HomePagePath+"/"+PlayButtonPath);
            play.localScale=Vector3.one*factor;
            play.localPosition=new Vector3(center.x,center.y-h/2+2.25f*factor,0);
            if(profileGuide)FitProfileGuide(center,h,factor);
            foreach(string pageName in new[]{"ShopPage","SettingsPage"})
            {
                var page=home.Find("UI/Pages/Root/"+pageName);
                var pinned=page.Find("Background/Header");pinned.localScale=Vector3.one*factor;
                pinned.localPosition=new Vector3(center.x,center.y+h/2,0);
                var solid=page.Find("Background/SpriteRenderer").GetComponent<SpriteRenderer>();
                var pattern=page.Find("Background/Pattern").GetComponent<SpriteRenderer>();
                var fullSize=new Vector2(roomCamera.orthographicSize*roomCamera.aspect*2,roomCamera.orthographicSize*2);
                solid.size=fullSize;pattern.size=fullSize;solid.sortingOrder=-100;pattern.sortingOrder=-99;
                var bar=pinned.Find("Backround").GetComponent<SpriteRenderer>();
                bar.size=new Vector2(fullSize.x/factor,bar.size.y);bar.sortingOrder=-95;
                var body=page.Find(pageName=="ShopPage"?"ScrollArea/Scroll":"Root");
                body.localScale=Vector3.one*factor;
                body.localPosition=new Vector3(center.x,center.y+h/2-(pageName=="ShopPage"?1.475f:1.547f)*factor,body.localPosition.z);
                if(pageName=="ShopPage")
                {
                    var balance=page.Find("Background/CoinsButton");
                    balance.localScale=Vector3.one*factor;
                    balance.localPosition=new Vector3(center.x-1.38f*factor,center.y+h/2-.98f*factor,balance.localPosition.z);
                }
            }
        }
        void RefreshLifeDisplay()
        {
            var now=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            displayedLifeSecond=now;
            RestoreLives();
            bool infinite=HasInfiniteLives;
            if(state.bonuses!=null && state.bonuses.infiniteLivesEndUtc>0 && !infinite)
            {state.bonuses.infiniteLivesEndUtc=0;Persist();}
            bool full=state.lives>=MaxLives;
            var time=System.TimeSpan.FromSeconds(System.Math.Clamp(state.lifeTick+LifeIntervalSeconds-now,0L,(long)LifeIntervalSeconds));
            if(home && homePage=="HomePage")
            {
                var header=home.Find(HomePagePath+"/TopUI");
                const string container="LivesButton/Button/PressDownTransform/";
                Active(header,container+"InfiniteLifeTimerContainer",infinite);
                Active(header,container+"LifeTimerContainer",!infinite);
                if(infinite)
                {
                    var remaining=System.TimeSpan.FromSeconds(state.bonuses.infiniteLivesEndUtc-now);
                    Label(header,container+"InfiniteLifeTimerContainer/InfiniteTimerText",
                        ((int)remaining.TotalHours).ToString("D2")+":"+remaining.ToString(@"mm\:ss"));
                }
                var timer=header.Find("LivesButton/Button/PressDownTransform/LifeTimerContainer");
                Label(timer,"Icon/IconText",state.lives.ToString());
                Active(timer,"Icon/PlusIcon",!full);
                Label(timer,"FullText","已满");
                Active(timer,"FullText",full);
                Active(timer,"TimerText",!full);
                if(!full)Label(timer,"TimerText",time.ToString(@"mm\:ss"));
                Label(header,"CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
            }
            if(!modal || modal.name!="MoreLivesDialog")return;
            var root=modal.Find("Root");
            var frame=root.Find("LivesFrame");
            Label(frame,"Icon/IconText",state.lives.ToString());
            Active(frame,"FullText",full);
            Active(frame,"TimerParent",!full);
            Label(frame,"TimerParent/MinuteText",time.Minutes.ToString("00"));
            Label(frame,"TimerParent/SecondsText",time.Seconds.ToString("00"));
            Active(root,"RefillButton",!full);
            Label(root,"RefillButton/Button/PressDownTransform/CostText",RefillLivesPrice.ToString());
            Label(root,"CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
        }
        void RestoreLives()
        {
            if(state.lives>=MaxLives)return;
            long now=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if(state.lifeTick==0){state.lifeTick=now;Persist();return;}
            long gained=(now-state.lifeTick)/LifeIntervalSeconds;
            if(gained<=0)return;
            long previous=state.lifeTick;
            SetLifeAmount((int)System.Math.Min(MaxLives,(long)state.lives+gained));
            if(state.lives<MaxLives)state.lifeTick=previous+(long)LifeIntervalSeconds*gained;
            Persist();
        }
        void SetLifeAmount(int amount)
        {
            int before=state.lives;state.lives=Mathf.Clamp(amount,0,MaxLives);
            if(state.lives>before)PlayLifeInventoryHit();
            if(before<MaxLives && state.lives==MaxLives)state.lifeTick=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        void SpendLife()
        {
            if(HasInfiniteLives)return;
            RestoreLives();
            if(state.lives>=MaxLives)state.lifeTick=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            state.lives=Mathf.Max(0,state.lives-1);
        }
        void RefreshNotificationToggle()
        {
            if(!home || homePage!="SettingsPage")return;
            bool enabled=PlayerPrefs.GetInt(NotificationPref,0)!=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            enabled=enabled && AndroidNotificationCenter.UserPermissionToPost==PermissionStatus.Allowed;
#endif
            var toggle=home.Find(SettingsRoot+"/Preferences/Notification/NotificationToggle");
            Active(toggle,"OnText",enabled);
            Active(toggle,"OffText",!enabled);
            var handle=toggle.Find("Button");
            var pos=handle.localPosition;
            pos.x=Mathf.Abs(pos.x)*(enabled?1:-1);
            handle.localPosition=pos;
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused)ReleaseButtonPress();
            if(focused){ClearLocalNotifications();RefreshNotificationToggle();}
        }
        IEnumerator ChangeNotificationSetting()
        {
            if(notificationRequestPending)yield break;
            bool enable=PlayerPrefs.GetInt(NotificationPref,0)==0;
#if UNITY_ANDROID && !UNITY_EDITOR
            var permission=AndroidNotificationCenter.UserPermissionToPost;
            if(permission==PermissionStatus.NotRequested)
            {
                notificationRequestPending=true;
                var request=new PermissionRequest();
                while(request.Status==PermissionStatus.RequestPending)yield return null;
                notificationRequestPending=false;
                enable=request.Status==PermissionStatus.Allowed;
            }
            else if(permission!=PermissionStatus.Allowed)
            {
                PlayerPrefs.SetInt(NotificationPref,1);
                PlayerPrefs.Save();
                AndroidNotificationCenter.OpenNotificationSettings();
                yield break;
            }
#endif
            PlayerPrefs.SetInt(NotificationPref,enable?1:0);
            PlayerPrefs.Save();
            if(!enable)ClearLocalNotifications();
            RefreshNotificationToggle();
        }
        // Settings link boxes in HomeScenePrefab use an offset from each button's origin.
        static bool InLinkBox(Transform button,Vector2 point,Vector2 center,Vector2 size)
        {
            Vector2 local=button.InverseTransformPoint(point);
            return new Rect(center-size*.5f,size).Contains(local);
        }
        public static string SettingsLinkAt(Transform links,Vector2 point)
        {
            if(InLinkBox(links.Find("TermsButton"),point,new Vector2(.042586327f,-.027255297f),new Vector2(.82183266f,.3386755f)))
                return RoomNotice.TermsUrl;
            if(InLinkBox(links.Find("PrivacyButton"),point,new Vector2(-.09028292f,-.020441532f),new Vector2(.91722775f,.3454895f)))
                return RoomNotice.PrivacyUrl;
            return null;
        }
        public static string SupportMailUrl(string localIdentity,string version)
        {
            return RoomSupportMail.Create(localIdentity,version);
        }
        void TapHome(Vector2 point)
        {
            if(profileGuide)
            {
                if(Hit(home.Find(HomePagePath+"/TopUI/ProfileAvatarButton"),point))
                {
                    profileGuide.gameObject.SetActive(false);Destroy(profileGuide.gameObject);profileGuide=null;
                    OpenProfile(true);
                }
                return;
            }
            var nav=home.Find("UI/NavigationBar/Root");
            var navPoint=nav.InverseTransformPoint(point);
            if(navPoint.y>=0 && navPoint.y<=1.03f)
            {
                SetHomePage(navPoint.x<-.85f?"ShopPage":navPoint.x>.85f?"SettingsPage":"HomePage");
                return;
            }
            if(homePage=="HomePage")
            {
                var page=home.Find(HomePagePath);
                if(Hit(page.Find(PlayButtonPath),point)){RestoreLives();if(state.lives>0||HasInfiniteLives)OpenLevel(state.level,reserveLife:true);else ShowDialog("MoreLivesDialog");return;}
                if(Hit(page.Find("TopUI/ProfileAvatarButton"),point))OpenProfile();
                else if(Hit(page.Find("TopUI/LivesButton"),point))
                {
                    RestoreLives();
                    if(state.lives<MaxLives && !HasInfiniteLives)ShowDialog("MoreLivesDialog");
                }
                else if(Hit(page.Find("TopUI/CoinsButton"),point))SetHomePage("ShopPage");
            }
            if(homePage=="SettingsPage")
            {
                var settings=home.Find(SettingsRoot);
                var version=settings.Find("VersionButton").GetComponent<RoomVersionButton>();
                if(version && version.Contains(point)){version.Click(state.server?.userId??0);return;}
                if(Hit(settings.Find("SupportSection/RestorePurchaseButton"),point))
                {
                    RestorePurchases();
                    return;
                }
                if(Hit(settings.Find("SupportSection/SupportButton"),point))
                {
                    string identity=SupportIdentityProvider?.Invoke()??ServerSupportIdentity();
                    if(string.IsNullOrEmpty(identity))identity=PlayerPrefs.GetString("TidyRoom.Profile.DeviceId",SystemInfo.deviceUniqueIdentifier);
                    Application.OpenURL(SupportMailUrl(identity,Application.version));
                    return;
                }
                var toggles=settings.Find("Preferences/Buttons");
                foreach(string setting in new[]{"Music","Sound","Vibration","Hint"})
                    if(Hit(toggles.Find("PauseDialog"+setting+"Button"),point)){ToggleSetting(setting,home);return;}
                if(Hit(settings.Find("Preferences/Notification/NotificationToggle"),point))
                {
                    StartCoroutine(ChangeNotificationSetting());
                    return;
                }
                var links=settings.Find("SupportSection/WithConsentButton");
                string url=SettingsLinkAt(links,point);
                if(url!=null)Application.OpenURL(url);
            }
            if(homePage=="ShopPage")TapShop(home.Find("UI/Pages/Root/ShopPage"),point);
        }
    }
}
