using System.Collections;
using System.Linq;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        Transform lesson,emblem;
        ChamberResponseMilestones emblemMilestones;
        Coroutine emblemTransition;
        public float DemandAdvance
        {
            get
            {
                int aggregate=0,withinTransit=0;foreach(var demand in stageEntry.Orders)aggregate+=demand.Count;
                foreach(int totalEntry in containerFlights.Values)withinTransit+=totalEntry;
                return aggregate>0?Mathf.Clamp01(ChamberResponseAdvance.DeliveredEntry(stageEntry,statusEntry)-(float)withinTransit/aggregate):0;
            }
        }
        const string HomePageRoute="UI/Pages/Root/HomePage";
        const string PreferencesBase="UI/Pages/Root/SettingsPage/Root";
        const string ReminderPref="TidyRoom.Notifications";
        bool reminderQueryQueued;
        const string RunControlRoute="Root/PlayButtonPrefab";
        string homePageEntry;
        int HeartPeriodDuration=1800, RefillHeartsPrice=900;
        long displayedHeartSecond=-1;
        public bool CheckHome => homeEntry;
        public string HomePageEntry => homePageEntry;
        void SetupSpread()
        {
            if(statusEntry.level!=2||statusEntry.pinchLearned||statusEntry.removed.Count>0)return;
            lesson=Instantiate(Resources.Load<GameObject>("Views/LevelTutorialView"),levelView,false).transform;
            Enabled(lesson,"TapHand",false);
            Enabled(lesson,"Bubble/Root/PopUpButtonBig",false);
            Caption(lesson,"Bubble/Root/Background/Text",ChamberDirectory.CopyEntry("TUTORIAL_PINCH_ZOOM","双指张开即可放大"));
            var bubbleEntry=lesson.Find("Bubble/Root/Background");
            foreach(var partEntry in bubbleEntry.GetComponentsInChildren<SpriteRenderer>())
            {
                var extent=partEntry.size;
                extent.y*=.58f;partEntry.size=extent;
            }
            bubbleEntry.Find("Text").localPosition+=Vector3.down*.15f;
            var legend=bubbleEntry.Find("Text").GetComponent<TMPro.TextMeshPro>();
            legend.ForceMeshUpdate();
            StartCoroutine(RevealWalkthroughLegend(lesson.Find("Bubble/Root"),legend));
            foreach(var rEntry in lesson.GetComponentsInChildren<SpriteRenderer>(true))
                if(!rEntry.GetComponentInParent<UnityEngine.Rendering.SortingGroup>()) {rEntry.sortingLayerName="UI";rEntry.sortingOrder+=95;}
            var middleEntry=new Vector3(roomCamera.transform.position.x,roomCamera.transform.position.y,0);
            var diagonalEntry=new Vector3(1,-1,0)*.70710677f;
            lesson.Find("PinchHandA").gameObject.AddComponent<ChamberLessonPointer>().Swipe(middleEntry+diagonalEntry*.15f,middleEntry+diagonalEntry*.8f,3);
            lesson.Find("PinchHandB").gameObject.AddComponent<ChamberLessonPointer>().Swipe(middleEntry-diagonalEntry*.15f,middleEntry-diagonalEntry*.8f,7);
            TweenSpread();
        }
        void TweenSpread()
        {
            if(!lesson||popupEntryEntry||homeEntry)return;
            lesson.Find("Bubble").position=new Vector3(upperEntry.position.x,upperEntry.position.y-2.5f,0);
        }
        void RefreshEmblem()
        {
            if(homeEntry || statusEntry.lost)return;
            emblemMilestones??=new ChamberResponseMilestones(DemandAdvance);
            if(!emblemMilestones.AdvanceEntry(DemandAdvance,out float usingEntry,out float toward))return;
            if(!emblem) emblem=Instantiate(Resources.Load<GameObject>("Views/ProgressBadge"),levelView,false).transform;
            if(emblemTransition!=null)StopCoroutine(emblemTransition);
            emblem.gameObject.SetActive(true);
            float playfieldUpper=hudEntry.Find("Tray/Slot0/Root").GetComponentsInChildren<SpriteRenderer>()
                .First(rendererEntry=>rendererEntry.name=="Background" && rendererEntry.enabled).bounds.min.y;
            float east=roomCamera.transform.position.x+roomCamera.orthographicSize*roomCamera.aspect;
            emblemTransition=StartCoroutine(emblem.GetComponent<ChamberAdvanceEmblem>().RunEntry(usingEntry,toward,east,playfieldUpper,
                ()=>BurstEmblemVisuals(emblem.Find("Ring/FxAnchor"))));
        }
        int BaseVictoryTokens=20,normalVictoryFactor=1,hardVictoryFactor=3,superVictoryFactor=5;
        int presentVictoryPrize;
        int VictoryFactor => stageEntry.Difficulty==1?hardVictoryFactor:stageEntry.Difficulty==2?superVictoryFactor:normalVictoryFactor;
        int VictoryTokens => BaseVictoryTokens*VictoryFactor;
        [System.Serializable] sealed class VictoryTagArt {public ResponseAppearance hard,superX,superMultiplier;}
        VictoryTagArt victoryTagArt;
        void AssignVictoryTagAppearance(SceneCaption captionEntry,ResponseAppearance appearanceEntryEntry)
        {
            captionEntry.styleKey=appearanceEntryEntry.name;captionEntry.face=appearanceEntryEntry.face;captionEntry.edge=appearanceEntryEntry.edge;captionEntry.width=appearanceEntryEntry.width;captionEntry.dilate=appearanceEntryEntry.dilate;
            captionEntry.underlay=appearanceEntryEntry.underlay;captionEntry.underColor=appearanceEntryEntry.underColor;captionEntry.underOffsetX=appearanceEntryEntry.underOffsetX;
            captionEntry.underOffsetY=appearanceEntryEntry.underOffsetY;captionEntry.underDilate=appearanceEntryEntry.underDilate;captionEntry.underSoftness=appearanceEntryEntry.underSoftness;captionEntry.Assign(captionEntry.caption);
        }
        void SetupVictory()
        {
            presentVictoryPrize=VictoryTokens;
            ResetResponseVisuals();
            if(emblem)emblem.gameObject.SetActive(false);
            var popupEntry=popupEntryEntry;
            var baseEntry=popupEntry.Find("Root");
            popupEntry.Find("Blackout").GetComponent<SpriteRenderer>().color=new Color(0,0,0,190f/255f);
            foreach(var captionEntry in baseEntry.Find("LevelWinTitle").GetComponentsInChildren<SceneCaption>(true)) captionEntry.Assign("完美!");
            Caption(baseEntry,"Reward/Coin/Root/Text","0");
            Caption(baseEntry,"DoubleReward/ContinueButton/Button/PressDownTransform/BaseText","继续");
            Caption(baseEntry,"DoubleReward/DoubleRewardButton/Button/PressDownTransform/BaseText","领取 x2");
            Caption(baseEntry,"DoubleReward/DoubleRewardButton/Button/PressDownTransform/BaseText (1)",(VictoryTokens*2).ToString());
            Enabled(baseEntry,"DoubleReward",AllowDealDoublePrize);Enabled(baseEntry,"Single",!AllowDealDoublePrize);
            Caption(baseEntry,"Single/ContinueButton/Button/PressDownTransform/BaseText","继续");
            Enabled(popupEntry,"Root",true);Enabled(popupEntry,"Logo",true);
            var logoEntry=popupEntry.Find("Logo/LogoIcon").GetComponent<Animator>();
            if(logoEntry)logoEntry.Play("LevelWinLogoAnimation",0,0);
            var tagEntryEntry=baseEntry.Find("DialogMultiplierTag");
            int factorEntryEntry=VictoryFactor;
            tagEntryEntry.gameObject.SetActive(factorEntryEntry>1);
            if(factorEntryEntry>1)
            {
                var faceEntry=tagEntryEntry.Find("FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag");
                var imageEntry=Resources.Load<Sprite>("Interface/"+(stageEntry.Difficulty==1?"RewardTagPurple":"RewardTagRed"));
                faceEntry.Find("Left").GetComponent<SpriteRenderer>().sprite=imageEntry;
                faceEntry.Find("Right").GetComponent<SpriteRenderer>().sprite=imageEntry;
                Enabled(faceEntry,"Text",false);
                Caption(faceEntry,"Multiplier Reward/Text",factorEntryEntry.ToString());
                victoryTagArt??=JsonUtility.FromJson<VictoryTagArt>(Resources.Load<TextAsset>("WinRewardArt").text);
                AssignVictoryTagAppearance(faceEntry.Find("Multiplier Reward/x").GetComponent<SceneCaption>(),stageEntry.Difficulty==1?victoryTagArt.hard:victoryTagArt.superX);
                AssignVictoryTagAppearance(faceEntry.Find("Multiplier Reward/Text").GetComponent<SceneCaption>(),stageEntry.Difficulty==1?victoryTagArt.hard:victoryTagArt.superMultiplier);
            }
            var displayEntryEntry=popupEntry.gameObject.AddComponent<ChamberVictoryDisplay>();
            displayEntryEntry.Prepare(factorEntryEntry,controlled=>
            {
                if(controlled)foreach(var systemEntry in popupEntry.GetComponentsInChildren<ParticleSystem>())
                    if(systemEntry.name.StartsWith("LevelWinConfettiParticle",System.StringComparison.Ordinal))systemEntry.Stop(false,ParticleSystemStopBehavior.StopEmitting);
                Audio(SoundSampleKind.StageEndPrizePresent);Audio(SoundSampleKind.StageEndVictoryPrizeShimmer);
            },()=>
            {
                Audio(SoundSampleKind.PrizeCollect);
                var quantity=baseEntry.Find("Reward/Coin/Root/Text");
                var effectEntry=GatherEffect("UIHitParticles",quantity.parent,quantity.position,1000);
                effectEntry.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName="Dialog";
                effectEntry.transform.localScale=Vector3.one*1.5f;
                StartCoroutine(FreeGatherEffect(effectEntry));
            },BaseVictoryTokens);
            RunVictoryParticles(popupEntry);
        }
        void FinishStageEntry(int prizeFactor=1)
        {
            PresentStageEndInterstitial(true,()=>FinishStagePrize(prizeFactor));
        }
        void FinishStagePrize(int prizeFactor)
        {
            int earlier=statusEntry.coins;
            int quantity=presentVictoryPrize*prizeFactor;
            int following=statusEntry.level==int.MaxValue?statusEntry.level:statusEntry.level+1;
            int tokens=statusEntry.coins+quantity;
            statusEntry=new ChamberAdvance{level=following,coins=tokens,lives=statusEntry.lives,lifeTick=statusEntry.lifeTick,maxLifeAmountOverride=statusEntry.maxLifeAmountOverride,seconds=FetchChamberStage(following).TimeLimit,
                profileTutorialShown=statusEntry.profileTutorialShown,purchaseTransactions=statusEntry.purchaseTransactions,
                username=statusEntry.username,avatar=statusEntry.avatar,nameChangeCount=statusEntry.nameChangeCount,noAds=statusEntry.noAds,
                adContinuationDay=statusEntry.adContinuationDay,adContinuationDayCount=statusEntry.adContinuationDayCount,bonuses=statusEntry.bonuses,
                server=statusEntry.server,firstTryWinCount=statusEntry.firstTryWinCount};
            PresentHome();
            BeginTokenGathering(quantity,earlier);
        }
        void ReconcilePreferences(Transform panelEntry)
        {
            foreach(var tEntry in panelEntry.GetComponentsInChildren<Transform>(true))
            {
                if(tEntry.name!="OffIcon")continue;
                for(var ancestorEntry=tEntry.parent;ancestorEntry&&ancestorEntry!=panelEntry;ancestorEntry=ancestorEntry.parent)
                {
                    string settingEntry=null;
                    if(ancestorEntry.name.Contains("Music"))settingEntry="Music";
                    else if(ancestorEntry.name.Contains("Sound"))settingEntry="Sound";
                    else if(ancestorEntry.name.Contains("Vibration"))settingEntry="Vibration";
                    else if(ancestorEntry.name.Contains("Hint"))settingEntry="Hints";
                    if(settingEntry==null)continue;
                    tEntry.gameObject.SetActive(PlayerPrefs.GetInt("TidyRoom."+settingEntry,1)==0);break;
                }
            }
        }
        void ToggleSettingEntry(string settingEntry,Transform panelEntry)
        {
            var prefEntry="TidyRoom."+(settingEntry=="Hint"?"Hints":settingEntry);
            int entryEntryEntry=1-PlayerPrefs.GetInt(prefEntry,1);
            PlayerPrefs.SetInt(prefEntry,entryEntryEntry);PlayerPrefs.Save();
            if(settingEntry=="Music")
            {
                if(entryEntryEntry==0)melody.Pause();
                else
                {
                    melody.UnPause();
                    if(!melody.isPlaying&&melody.clip)melody.Play();
                }
            }
            ReconcilePreferences(panelEntry);
        }
        void AssignHomePage(string pageTitle)
        {
            homePageEntry=pageTitle;
            var backgroundEntry=homeEntry.Find("Root/Background/HomeBackground/Root/Background");
            backgroundEntry.localPosition=Vector3.zero;
            var pagesEntry=homeEntry.Find("UI/Pages/Root");
            foreach(Transform pageEntry in pagesEntry)
            {
                if(!pageEntry.name.EndsWith("Page"))continue;
                pageEntry.gameObject.SetActive(pageEntry.name==pageTitle);
                if(pageEntry.gameObject.activeSelf)pageEntry.localPosition=Vector3.zero;
            }
            var navEntry=homeEntry.Find("UI/NavigationBar/Root");
            ArrangementTabs(navEntry,pageTitle);
            var pageBase=homeEntry.Find(HomePageRoute);
            if(pageTitle=="SettingsPage")
            {
                var preferences=pagesEntry.Find("SettingsPage/Root");
                Enabled(preferences,"VersionButton",true);
                Enabled(preferences,"SupportSection/WithoutConsentButton",false);
                RenewReminderToggle();
            }
            if(pageTitle=="ShopPage")AssignShop(pagesEntry.Find("ShopPage"));
            var run=pageBase.Find(RunControlRoute+"/Button/PressDownTransform");
            Enabled(run,"Simple",false);Enabled(run,"Default",true);
            int difficultyEntry=FetchChamberStage(statusEntry.level,statusEntry.sourceLevel).Difficulty;
            var (copyGroup,surfaceTitle,backgroundTitle)=difficultyEntry switch
            {
                1 => ("HardText","PopUpButtonPurple","PlayButtonHardLevelBackground"),
                2 => ("SuperHardText","PopUpButtonRed","PlayButtonSuperHardLevelBackground"),
                _ => ("DefaultText","PlayButton","PlayButtonBackground")
            };
            foreach(Transform variantEntryEntry in run.Find("Default"))variantEntryEntry.gameObject.SetActive(variantEntryEntry.name==copyGroup);
            var headingEntryEntry=run.Find("Default/"+copyGroup);
            string stageHeading="第"+statusEntry.level+"关";
            Caption(headingEntryEntry,"BaseText",stageHeading);
            Caption(headingEntryEntry,"BaseTextShadow",stageHeading);
            var controlBase=pageBase.Find(RunControlRoute);
            var surfaceEntryEntryEntry=Resources.Load<Sprite>("Interface/"+surfaceTitle);
            var backingEntry=Resources.Load<Sprite>("Interface/"+backgroundTitle);
            foreach(string sideEntry in new[]{"Left","Right"})
            {
                controlBase.Find("Background"+sideEntry).GetComponent<SpriteRenderer>().sprite=backingEntry;
                run.Find("BaseTop"+sideEntry).GetComponent<SpriteRenderer>().sprite=surfaceEntryEntryEntry;
            }
            var headingEntry=pageBase.Find("TopUI");
            headingEntry.Find("ProfileAvatarButton/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+PresentPortraitCode);
            Enabled(headingEntry,"LiveOpsContainer",false);
            const string hearts="LivesButton/Button/PressDownTransform/";
            Enabled(headingEntry,hearts+"InfiniteLifeTimerContainer",false);
            Enabled(headingEntry,hearts+"LifeTimerContainer",true);
            RenewHeartDisplay();
            ReconcilePreferences(homeEntry);
        }
        void AssignShop(Transform shopEntry,string balanceRoute="Background/CoinsButton")
        {
            Caption(shopEntry,balanceRoute+"/Button/PressDownTransform/Text",statusEntry.coins.ToString());
            var bodyEntryEntry=shopEntry.Find("ScrollArea/Scroll/Root");
            Enabled(bodyEntryEntry,"NoAds",false);
            var deals=bodyEntryEntry.Find("Offers");
            deals.localPosition=Vector3.zero;
            deals.localScale=Vector3.one;
            var directory=Resources.Load<TextAsset>("ShopCatalog");
            var entriesEntry=JsonUtility.FromJson<ShopDirectory>(directory.text).entries;
            for(int iEntry=0;iEntry<entriesEntry.Length;iEntry++)
            {
                var lineEntryEntry=deals.Find("Root/BundleOfferEntry - "+(iEntry+1)+"/Root");
                Enabled(lineEntryEntry,"Ribbon",false);
                Caption(lineEntryEntry,"CoinAmountText",entriesEntry[iEntry].coins);
                string priceEntry=entriesEntry[iEntry].displayPrice;
                if(popupEntryEntry && shopEntry.parent==popupEntryEntry && priceEntry.StartsWith("US$",System.StringComparison.Ordinal))
                    priceEntry=priceEntry.Substring(2);
                Caption(lineEntryEntry,"BuyButton/Button/PressDownTransform/Text",priceEntry);
            }
        }
        [System.Serializable] class ShopDirectory {public ShopElement[] entries;}
        [System.Serializable] class ShopElement
        {
            public string coins,displayPrice,productId;
            public int coinAmount,boosterCount,infiniteLivesMinutes;
            public int freezer,hammer,wand,brush,infiniteFreezerMinutes;
            public bool noAds;
        }
        [System.Serializable] class TabDirectory {public TabAppearance[] tabs;}
        [System.Serializable] class TabAppearance
        {
            public string name;
            public Vector3 DefaultIconPosition,SelectedIconPosition,DefaultIconScale,SelectedIconScale;
            public Vector3 DefaultTextPosition,SelectedTextPosition,DefaultTextScale,SelectedTextScale;
            public Vector3 DefaultColliderSize,SelectedColliderSize;
        }
        static TabDirectory tabsEntry;
        static void ArrangementTabs(Transform navEntry,string pageTitle)
        {
            tabsEntry??=JsonUtility.FromJson<TabDirectory>(Resources.Load<TextAsset>("HomeTabs").text);
            string presentEntry=pageTitle.Replace("Page","Button");
            const float sizeEntry=.807f;
            float aggregate=0;
            foreach(var tabEntry in tabsEntry.tabs)aggregate+=(tabEntry.name==presentEntry?tabEntry.SelectedColliderSize.x:tabEntry.DefaultColliderSize.x)*sizeEntry;
            float edgeEntry=-aggregate/2;
            foreach(var tabEntry in tabsEntry.tabs)
            {
                var controlEntry=navEntry.Find(tabEntry.name);bool chosen=tabEntry.name==presentEntry;
                float breadth=(chosen?tabEntry.SelectedColliderSize.x:tabEntry.DefaultColliderSize.x)*sizeEntry;
                controlEntry.localScale=Vector3.one*sizeEntry;
                controlEntry.localPosition=new Vector3(edgeEntry+breadth/2,0,0);edgeEntry+=breadth;
                Enabled(controlEntry,"Selected",chosen);Enabled(controlEntry,"Default",!chosen);Enabled(controlEntry,"Text",chosen);
                var symbolEntry=controlEntry.Find("Icon");var captionEntry=controlEntry.Find("Text");
                var posEntry=chosen?tabEntry.SelectedIconPosition:tabEntry.DefaultIconPosition;
                if(!chosen)posEntry.x=0;
                symbolEntry.localPosition=posEntry;symbolEntry.localScale=chosen?tabEntry.SelectedIconScale:tabEntry.DefaultIconScale;
                captionEntry.localPosition=chosen?tabEntry.SelectedTextPosition:tabEntry.DefaultTextPosition;
                captionEntry.localScale=chosen?tabEntry.SelectedTextScale:tabEntry.DefaultTextScale;
                Caption(controlEntry,"Text",tabEntry.name=="HomeButton"?"主页":tabEntry.name=="ShopButton"?"商店":"设置");
            }
        }
        void AdaptHome(Vector2 middleEntry,float wEntry,float hEntry)
        {
            float factorEntry=Mathf.Min(1,wEntry/4.6154f,hEntry/8);
            var navEntry=homeEntry.Find("UI/NavigationBar");
            navEntry.localScale=Vector3.one*factorEntry;navEntry.localPosition=new Vector3(middleEntry.x,middleEntry.y-hEntry/2,-1);
            var headingEntry=homeEntry.Find(HomePageRoute+"/TopUI");
            headingEntry.localScale=Vector3.one*factorEntry;
            headingEntry.localPosition=new Vector3(middleEntry.x,middleEntry.y+hEntry/2-.9f*factorEntry,0);
            var run=homeEntry.Find(HomePageRoute+"/"+RunControlRoute);
            run.localScale=Vector3.one*factorEntry;
            run.localPosition=new Vector3(middleEntry.x,middleEntry.y-hEntry/2+2.25f*factorEntry,0);
            if(identityWalkthrough)AdaptIdentityWalkthrough(middleEntry,hEntry,factorEntry);
            foreach(string pageTitle in new[]{"ShopPage","SettingsPage"})
            {
                var pageEntry=homeEntry.Find("UI/Pages/Root/"+pageTitle);
                var pinnedEntry=pageEntry.Find("Background/Header");pinnedEntry.localScale=Vector3.one*factorEntry;
                pinnedEntry.localPosition=new Vector3(middleEntry.x,middleEntry.y+hEntry/2,0);
                var solidEntry=pageEntry.Find("Background/SpriteRenderer").GetComponent<SpriteRenderer>();
                var patternEntry=pageEntry.Find("Background/Pattern").GetComponent<SpriteRenderer>();
                var fullExtent=new Vector2(roomCamera.orthographicSize*roomCamera.aspect*2,roomCamera.orthographicSize*2);
                solidEntry.size=fullExtent;patternEntry.size=fullExtent;solidEntry.sortingOrder=-100;patternEntry.sortingOrder=-99;
                var barEntry=pinnedEntry.Find("Backround").GetComponent<SpriteRenderer>();
                barEntry.size=new Vector2(fullExtent.x/factorEntry,barEntry.size.y);barEntry.sortingOrder=-95;
                var bodyEntry=pageEntry.Find(pageTitle=="ShopPage"?"ScrollArea/Scroll":"Root");
                bodyEntry.localScale=Vector3.one*factorEntry;
                bodyEntry.localPosition=new Vector3(middleEntry.x,middleEntry.y+hEntry/2-(pageTitle=="ShopPage"?1.475f:1.547f)*factorEntry,bodyEntry.localPosition.z);
                if(pageTitle=="ShopPage")
                {
                    var balanceEntry=pageEntry.Find("Background/CoinsButton");
                    balanceEntry.localScale=Vector3.one*factorEntry;
                    balanceEntry.localPosition=new Vector3(middleEntry.x-1.38f*factorEntry,middleEntry.y+hEntry/2-.98f*factorEntry,balanceEntry.localPosition.z);
                }
            }
        }
        void RenewHeartDisplay()
        {
            var nowEntry=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            displayedHeartSecond=nowEntry;
            RestoreHearts();
            bool infiniteEntry=ContainsInfiniteHearts;
            if(statusEntry.bonuses!=null && statusEntry.bonuses.infiniteLivesEndUtc>0 && !infiniteEntry)
            {statusEntry.bonuses.infiniteLivesEndUtc=0;Commit();}
            bool fullEntry=statusEntry.lives>=MaximumHearts;
            var moment=System.TimeSpan.FromSeconds(System.Math.Clamp(statusEntry.lifeTick+HeartPeriodDuration-nowEntry,0L,(long)HeartPeriodDuration));
            if(homeEntry && homePageEntry=="HomePage")
            {
                var headingEntry=homeEntry.Find(HomePageRoute+"/TopUI");
                const string containerEntryEntry="LivesButton/Button/PressDownTransform/";
                Enabled(headingEntry,containerEntryEntry+"InfiniteLifeTimerContainer",infiniteEntry);
                Enabled(headingEntry,containerEntryEntry+"LifeTimerContainer",!infiniteEntry);
                if(infiniteEntry)
                {
                    var leftEntry=System.TimeSpan.FromSeconds(statusEntry.bonuses.infiniteLivesEndUtc-nowEntry);
                    Caption(headingEntry,containerEntryEntry+"InfiniteLifeTimerContainer/InfiniteTimerText",
                        ((int)leftEntry.TotalHours).ToString("D2")+":"+leftEntry.ToString(@"mm\:ss"));
                }
                var clock=headingEntry.Find("LivesButton/Button/PressDownTransform/LifeTimerContainer");
                Caption(clock,"Icon/IconText",statusEntry.lives.ToString());
                Enabled(clock,"Icon/PlusIcon",!fullEntry);
                Caption(clock,"FullText","已满");
                Enabled(clock,"FullText",fullEntry);
                Enabled(clock,"TimerText",!fullEntry);
                if(!fullEntry)Caption(clock,"TimerText",moment.ToString(@"mm\:ss"));
                Caption(headingEntry,"CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
            }
            if(!popupEntryEntry || popupEntryEntry.name!="MoreLivesDialog")return;
            var baseEntry=popupEntryEntry.Find("Root");
            var cycleEntryEntry=baseEntry.Find("LivesFrame");
            Caption(cycleEntryEntry,"Icon/IconText",statusEntry.lives.ToString());
            Enabled(cycleEntryEntry,"FullText",fullEntry);
            Enabled(cycleEntryEntry,"TimerParent",!fullEntry);
            Caption(cycleEntryEntry,"TimerParent/MinuteText",moment.Minutes.ToString("00"));
            Caption(cycleEntryEntry,"TimerParent/SecondsText",moment.Seconds.ToString("00"));
            Enabled(baseEntry,"RefillButton",!fullEntry);
            Caption(baseEntry,"RefillButton/Button/PressDownTransform/CostText",RefillHeartsPrice.ToString());
            Caption(baseEntry,"CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
        }
        void RestoreHearts()
        {
            if(statusEntry.lives>=MaximumHearts)return;
            long nowEntry=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if(statusEntry.lifeTick==0){statusEntry.lifeTick=nowEntry;Commit();return;}
            long gainedEntry=(nowEntry-statusEntry.lifeTick)/HeartPeriodDuration;
            if(gainedEntry<=0)return;
            long priorEntry=statusEntry.lifeTick;
            AssignHeartQuantity((int)System.Math.Min(MaximumHearts,(long)statusEntry.lives+gainedEntry));
            if(statusEntry.lives<MaximumHearts)statusEntry.lifeTick=priorEntry+(long)HeartPeriodDuration*gainedEntry;
            Commit();
        }
        void AssignHeartQuantity(int quantity)
        {
            int earlier=statusEntry.lives;statusEntry.lives=Mathf.Clamp(quantity,0,MaximumHearts);
            if(statusEntry.lives>earlier)RunHeartStockHit();
            if(earlier<MaximumHearts && statusEntry.lives==MaximumHearts)statusEntry.lifeTick=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        void SpendHeart()
        {
            if(ContainsInfiniteHearts)return;
            RestoreHearts();
            if(statusEntry.lives>=MaximumHearts)statusEntry.lifeTick=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            statusEntry.lives=Mathf.Max(0,statusEntry.lives-1);
        }
        void RenewReminderToggle()
        {
            if(!homeEntry || homePageEntry!="SettingsPage")return;
            bool allowedEntryEntry=PlayerPrefs.GetInt(ReminderPref,0)!=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            allowedEntryEntry=allowedEntryEntry && AndroidNotificationCenter.UserPermissionToPost==PermissionStatus.Allowed;
#endif
            var toggleEntry=homeEntry.Find(PreferencesBase+"/Preferences/Notification/NotificationToggle");
            Enabled(toggleEntry,"OnText",allowedEntryEntry);
            Enabled(toggleEntry,"OffText",!allowedEntryEntry);
            var handleEntry=toggleEntry.Find("Button");
            var posEntry=handleEntry.localPosition;
            posEntry.x=Mathf.Abs(posEntry.x)*(allowedEntryEntry?1:-1);
            handleEntry.localPosition=posEntry;
        }
        void OnApplicationFocus(bool focusedEntry)
        {
            if(!focusedEntry)FreeControlPush();
            if(focusedEntry){ResetDeviceReminders();RenewReminderToggle();}
        }
        IEnumerator ChangeReminderSetting()
        {
            if(reminderQueryQueued)yield break;
            bool enableEntry=PlayerPrefs.GetInt(ReminderPref,0)==0;
#if UNITY_ANDROID && !UNITY_EDITOR
            var permissionEntry=AndroidNotificationCenter.UserPermissionToPost;
            if(permissionEntry==PermissionStatus.NotRequested)
            {
                reminderQueryQueued=true;
                var query=new PermissionRequest();
                while(query.Status==PermissionStatus.RequestPending)yield return null;
                reminderQueryQueued=false;
                enableEntry=query.Status==PermissionStatus.Allowed;
            }
            else if(permissionEntry!=PermissionStatus.Allowed)
            {
                PlayerPrefs.SetInt(ReminderPref,1);
                PlayerPrefs.Save();
                AndroidNotificationCenter.OpenNotificationSettings();
                yield break;
            }
#endif
            PlayerPrefs.SetInt(ReminderPref,enableEntry?1:0);
            PlayerPrefs.Save();
            if(!enableEntry)ResetDeviceReminders();
            RenewReminderToggle();
        }
        // Settings link boxes in HomeScenePrefab use an offset from each button's origin.
        static bool WithinLinkBox(Transform controlEntry,Vector2 spot,Vector2 middleEntry,Vector2 extent)
        {
            Vector2 device=controlEntry.InverseTransformPoint(spot);
            return new Rect(middleEntry-extent*.5f,extent).Contains(device);
        }
        public static string PreferencesLinkOn(Transform linksEntry,Vector2 spot)
        {
            if(WithinLinkBox(linksEntry.Find("TermsButton"),spot,new Vector2(.042586327f,-.027255297f),new Vector2(.82183266f,.3386755f)))
                return ChamberAnnouncement.AgreementAddress;
            if(WithinLinkBox(linksEntry.Find("PrivacyButton"),spot,new Vector2(-.09028292f,-.020441532f),new Vector2(.91722775f,.3454895f)))
                return ChamberAnnouncement.ConfidentialityAddress;
            return null;
        }
        public static string AssistanceLetterAddress(string deviceSignature,string revisionEntryEntry)
        {
            return ChamberAssistanceLetter.Construct(deviceSignature,revisionEntryEntry);
        }
        void TapHomeEntry(Vector2 spot)
        {
            if(identityWalkthrough)
            {
                if(HitEntry(homeEntry.Find(HomePageRoute+"/TopUI/ProfileAvatarButton"),spot))
                {
                    identityWalkthrough.gameObject.SetActive(false);Destroy(identityWalkthrough.gameObject);identityWalkthrough=null;
                    EnterIdentity(true);
                }
                return;
            }
            var navEntry=homeEntry.Find("UI/NavigationBar/Root");
            var navSpot=navEntry.InverseTransformPoint(spot);
            if(navSpot.y>=0 && navSpot.y<=1.03f)
            {
                AssignHomePage(navSpot.x<-.85f?"ShopPage":navSpot.x>.85f?"SettingsPage":"HomePage");
                return;
            }
            if(homePageEntry=="HomePage")
            {
                var pageEntry=homeEntry.Find(HomePageRoute);
                if(HitEntry(pageEntry.Find(RunControlRoute),spot)){RestoreHearts();if(statusEntry.lives>0||ContainsInfiniteHearts)EnterStage(statusEntry.level,holdHeart:true);else PresentPopup("MoreLivesDialog");return;}
                if(HitEntry(pageEntry.Find("TopUI/ProfileAvatarButton"),spot))EnterIdentity();
                else if(HitEntry(pageEntry.Find("TopUI/LivesButton"),spot))
                {
                    RestoreHearts();
                    if(statusEntry.lives<MaximumHearts && !ContainsInfiniteHearts)PresentPopup("MoreLivesDialog");
                }
                else if(HitEntry(pageEntry.Find("TopUI/CoinsButton"),spot))AssignHomePage("ShopPage");
            }
            if(homePageEntry=="SettingsPage")
            {
                var preferences=homeEntry.Find(PreferencesBase);
                var revisionEntryEntry=preferences.Find("VersionButton").GetComponent<ChamberRevisionControl>();
                if(revisionEntryEntry && revisionEntryEntry.ContainsEntry(spot)){revisionEntryEntry.TapEntry(statusEntry.server?.userId??0);return;}
                if(HitEntry(preferences.Find("SupportSection/RestorePurchaseButton"),spot))
                {
                    RestoreOrders();
                    return;
                }
                if(HitEntry(preferences.Find("SupportSection/SupportButton"),spot))
                {
                    string signatureEntry=AssistanceSignatureSupplier?.Invoke()??BackendAssistanceSignature();
                    if(string.IsNullOrEmpty(signatureEntry))signatureEntry=PlayerPrefs.GetString("TidyRoom.Profile.DeviceId",SystemInfo.deviceUniqueIdentifier);
                    Application.OpenURL(AssistanceLetterAddress(signatureEntry,Application.version));
                    return;
                }
                var togglesEntry=preferences.Find("Preferences/Buttons");
                foreach(string settingEntry in new[]{"Music","Sound","Vibration","Hint"})
                    if(HitEntry(togglesEntry.Find("PauseDialog"+settingEntry+"Button"),spot)){ToggleSettingEntry(settingEntry,homeEntry);return;}
                if(HitEntry(preferences.Find("Preferences/Notification/NotificationToggle"),spot))
                {
                    StartCoroutine(ChangeReminderSetting());
                    return;
                }
                var linksEntry=preferences.Find("SupportSection/WithConsentButton");
                string addressEntry=PreferencesLinkOn(linksEntry,spot);
                if(addressEntry!=null)Application.OpenURL(addressEntry);
            }
            if(homePageEntry=="ShopPage")TapShopEntry(homeEntry.Find("UI/Pages/Root/ShopPage"),spot);
        }
    }
}
