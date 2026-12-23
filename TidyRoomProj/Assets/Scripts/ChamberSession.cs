using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public class ChamberAdvance
    {
        public int level=1;
        public int sourceLevel;
        public int activeOrderCount;
        public int[] basketOrders={0,1}, basketCounts={0,0};
        public int nextOrder=2;
        public int trayCapacity=5;
        public ChamberReleaseSettings slotUnlockConfig,basketUnlockConfig;
        public bool hasUnlockSnapshot;
        public bool fillButtonActive=true;
        public List<int> removed=new List<int>(), tray=new List<int>(), reserve=new List<int>();
        public List<string> purchaseTransactions=new List<string>();
        public int continuesUsed;
        public int adContinuesUsed;
        public int timeoutFailures,trayFailures,adContinuationDayCount;
        public string adContinuationDay="";
        public float seconds,timerMaxTime;
        public bool started, atHome, pinchLearned, lost, profileTutorialShown, lifeReserved,coveredHintShown,halfwayShown;
        public int coins=1000, lives=5;
        public int maxLifeAmountOverride;
        public long lifeTick;
        public string username="",avatar="";
        public long nameChangeCount;
        public bool noAds;
        public ChamberBoostStock bonuses=new ChamberBoostStock();
        public bool lifeWasFree;
        public int firstTryWinCount;
        public ChamberBackendRecord server;
    }

    public sealed partial class ChamberSession : MonoBehaviour
    {
        public Camera roomCamera;
        public Transform levelView;
        public int initialLevel=1;
        public bool useSave=true;
        public bool enableLevelTimer;
        public string saveSlot="TidyRoom.RoomProgress";
        readonly List<PlayfieldTile> tiles=new List<PlayfieldTile>();
        readonly Dictionary<int,HashSet<int>> measuredEntry=new Dictionary<int,HashSet<int>>();
        Transform bodyEntryEntry, objectOwner, upperEntry, hudEntry, lowerEntry, popupEntryEntry, homeEntry, pointerEntry, messageEntry;
        SpriteRenderer backgroundEntryEntry;
        AudioSource melody;
        ChamberAdvance statusEntry;
        ChamberStage stageEntry;
        Vector2 swipeBegin, latestCursor, scrollEntry;
        float magnification=1, chamberSize=1, latestSpread;
        float tourPassed, tourSeparation;
        bool touringEntry;
        bool rackWarningShown;
        bool swipeEntry, shifted, ignoreFree;
        Rect latestUsable;
        int latestBreadth,latestAltitude;
        ChamberClockPanel clockPanel;
        Coroutine passage;
        PlayfieldTile highlightedEntry;
        Material clueSurface,priorSurface;
        float idleDuration;
        int hintsUsedEntry;
        public bool Prepared {get;private set;}
        public int StageOrdinal => statusEntry.level;
        public int TileTotal => tiles.Count;
        public int DiscardedTotal => statusEntry.removed.Count;
        public string Popup => popupEntryEntry ? popupEntryEntry.name : "";
        public Vector2 TileLocation(int offsetEntry) => roomCamera.WorldToScreenPoint(tiles[offsetEntry].PanelEntry.transform.position);
        public IReadOnlyList<PlayfieldTile> Tiles => tiles;
        public ChamberAdvance AdvanceEntryEntry => statusEntry;
        AudioClip SampleEntry(string titleEntry) => Resources.Load<AudioClip>("Audio/"+titleEntry);
        void Awake()
        {
            PrepareAdvertDates();
            if (!roomCamera) roomCamera=Camera.main;
            if (!levelView) levelView=Instantiate(Resources.Load<GameObject>("Views/LevelScenePrefab")).transform;
            bodyEntryEntry=levelView.Find("UI/Room/Content");
            objectOwner=bodyEntryEntry.Find("Items");
            backgroundEntryEntry=bodyEntryEntry.Find("Background").GetComponent<SpriteRenderer>();
            var platformSurface=levelView.Find("UI/NativeHudCanvas");
            if(platformSurface){platformSurface.GetComponent<Canvas>().worldCamera=roomCamera;var displayEntryEntryEntry=levelView.GetComponentInChildren<InterfaceTemplateDisplayLens>();if(displayEntryEntryEntry){platformSurface.GetComponent<Canvas>().planeDistance=displayEntryEntryEntry.runtimePlaneDistance;displayEntryEntryEntry.GetComponent<Camera>().enabled=false;}}
            upperEntry=platformSurface?platformSurface.Find("Top"):levelView.Find("UI/Top"); hudEntry=upperEntry.Find("RoomHud"); lowerEntry=levelView.Find("UI/Bottom");
            melody=gameObject.AddComponent<AudioSource>(); melody.loop=true; melody.volume=0.45f;
            FetchAudioPreferences();
            var savedEntry=useSave ? PlayerPrefs.GetString(saveSlot,"") : "";
            if (savedEntry.Length>0)
            {
                try {statusEntry=JsonUtility.FromJson<ChamberAdvance>(savedEntry);}
                catch(ArgumentException) {statusEntry=null;}
                if(!UsablePersist(statusEntry))
                {
                    PlayerPrefs.SetString(saveSlot+".backup",savedEntry);PlayerPrefs.Save();statusEntry=null;
                }
            }
            StartCoroutine(FetchEarliestChamber());
        }
        static bool UsablePersist(ChamberAdvance candidateEntry)
        {
            if(candidateEntry==null||candidateEntry.level<1||candidateEntry.removed==null||candidateEntry.tray==null||
               candidateEntry.basketOrders==null||candidateEntry.basketCounts==null||candidateEntry.basketOrders.Length<1||
               candidateEntry.basketOrders.Length>3||candidateEntry.basketCounts.Length!=candidateEntry.basketOrders.Length)return false;
            if(candidateEntry.trayCapacity==0)candidateEntry.trayCapacity=5;
            if(candidateEntry.trayCapacity<1||candidateEntry.trayCapacity>7)return false;
            if(candidateEntry.sourceLevel<0 || candidateEntry.sourceLevel>200)return false;
            var recordEntry=ChamberDirectory.StageEntry(candidateEntry.level,ChamberCycleSettings.UsingStorage(ChamberOnlineSettingsRepository.Fetch(candidateEntry.server?.remoteConfigCache)),candidateEntry.sourceLevel);
            if(recordEntry==null)return false;
            ArrangeSavedDemandChoice(candidateEntry,recordEntry);
            if(candidateEntry.nextOrder<0||candidateEntry.nextOrder>recordEntry.Orders.Length)return false;
            var collectedEntry=new HashSet<int>();
            foreach(int offsetEntry in candidateEntry.removed)
                if(offsetEntry<0||offsetEntry>=recordEntry.Items.Length||!collectedEntry.Add(offsetEntry))return false;
            var seenEntry=new HashSet<int>();
            foreach(int offsetEntry in candidateEntry.tray)
                if(!collectedEntry.Contains(offsetEntry)||!seenEntry.Add(offsetEntry))return false;
            candidateEntry.reserve??=new List<int>();
            foreach(int offsetEntry in candidateEntry.reserve)
                if(!collectedEntry.Contains(offsetEntry)||!seenEntry.Add(offsetEntry))return false;
            for(int iEntry=0;iEntry<candidateEntry.basketOrders.Length;iEntry++)
            {
                int demand=candidateEntry.basketOrders[iEntry];
                if(demand < -1||demand>=recordEntry.Orders.Length||candidateEntry.basketCounts[iEntry]<0||
                   demand>=0 && candidateEntry.basketCounts[iEntry]>recordEntry.Orders[demand].Count)return false;
            }
            return true;
        }
        IEnumerator FetchEarliestChamber()
        {
            PrepareOnlineSettings();
            var loadingEntry=Instantiate(Resources.Load<GameObject>("Views/LoadingPanel"));
            levelView.gameObject.SetActive(false);
            var artEntry=loadingEntry.transform.Find("Root/Renderer");
            var rendererEntry=artEntry.GetComponent<SpriteRenderer>();
            float altitude=2*roomCamera.orthographicSize;
            float sizeEntry=Mathf.Max(altitude/rendererEntry.sprite.bounds.size.y,altitude*roomCamera.aspect/rendererEntry.sprite.bounds.size.x);
            artEntry.localScale=Vector3.one*sizeEntry;
            var loadingCopy=loadingEntry.transform.Find("Root/LoadingText");
            var arrangement=Screen.safeArea;
            float floorEntry=Screen.height>0?arrangement.yMin/Screen.height:0;
            loadingCopy.position=new Vector3(0,(floorEntry-.5f)*altitude+.52f,-4);
            int ordinal=statusEntry==null?initialLevel:statusEntry.level;
            int originEntryEntry=statusEntry?.sourceLevel>0?statusEntry.sourceLevel:ChamberDirectory.OriginStageOrdinal(ordinal,cycleSettings);
            var stageFile=Resources.LoadAsync<TextAsset>($"Levels/level_{originEntryEntry:D5}");
            var shapeFileEntry=Resources.LoadAsync<TextAsset>("ItemShapes");
            yield return stageFile;yield return shapeFileEntry;
            var infoEntry=FetchChamberStage(ordinal,statusEntry?.sourceLevel??0);
            yield return Resources.LoadAsync<Sprite>("RoomBackgrounds/"+infoEntry.Background);
            string announcementCode=saveSlot+".PrivacyAccepted";
            if (!useSave || PlayerPrefs.GetInt(announcementCode)==0)
            {
                #if UNITY_ANDROID && !UNITY_EDITOR
                var announcement=Instantiate(Resources.Load<GameObject>("Views/NativeRoomNotice")).GetComponent<ChamberAnnouncement>();
#else
                var announcement=Instantiate(Resources.Load<GameObject>("Views/RoomNotice")).GetComponent<ChamberAnnouncement>();
#endif
                yield return new WaitUntil(()=>announcement.Approved);
                if (useSave) { PlayerPrefs.SetInt(announcementCode,1); PlayerPrefs.Save(); }
                Destroy(announcement.gameObject);
            }
            bool beginOnHome=statusEntry!=null && statusEntry.atHome;
            EnterStage(ordinal,statusEntry);
            if(beginOnHome)PresentHome();
            loadingEntry.SetActive(false);Destroy(loadingEntry);Prepared=true;PrepareCommerce();
        }
        void Commit()
        {
            if (useSave && statusEntry!=null) { PlayerPrefs.SetString(saveSlot,JsonUtility.ToJson(statusEntry)); PlayerPrefs.Save(); }
        }
        void OnDestroy(){TerminateCommerce();if(clueSurface)Destroy(clueSurface);}
        void OnApplicationPause(bool pausedEntry)
        {
            if(pausedEntry){FreeControlPush();Commit();PlanDeviceReminders();}
            else ResetDeviceReminders();
        }
        void OnApplicationQuit() { Commit(); }
        static void Enabled(Transform ownerEntryEntry,string routeEntry,bool entryEntryEntry)
        {
            var descendant=ownerEntryEntry.Find(routeEntry); if(descendant) descendant.gameObject.SetActive(entryEntryEntry);
        }
        static void Caption(Transform ownerEntryEntry,string routeEntry,string entryEntryEntry)
        {
            var descendant=ownerEntryEntry.Find(routeEntry);
            if(descendant && descendant.TryGetComponent<SceneCaption>(out var captionEntry)) captionEntry.Assign(entryEntryEntry);
        }
        void RunMelody(string titleEntry)
        {
            melody.clip=SampleEntry(titleEntry);
            if(PlayerPrefs.GetInt("TidyRoom.Music",1)==1 && melody.clip) melody.Play();
        }
        public void EnterStage(int ordinal,ChamberAdvance savedEntry=null,bool holdHeart=false)
        {
            ConcealGroupTip();ResetHoveringNotification();
            ResetResponseVisuals();
            ResetTokenGathering();
            queuedInterstitial=null;
            ResetFlights();
            if(passage!=null) {StopCoroutine(passage); passage=null;}
            if(messageEntry){Destroy(messageEntry.gameObject);messageEntry=null;}
            DismissPopup();
            if(homeEntry) {homeEntry.gameObject.SetActive(false);Destroy(homeEntry.gameObject); homeEntry=null;}
            levelView.gameObject.SetActive(true);
            foreach(var tile in tiles) {tile.PanelEntry.gameObject.SetActive(false); Destroy(tile.PanelEntry.gameObject);}
            tiles.Clear(); measuredEntry.Clear();ResetClue();idleDuration=0;hintsUsedEntry=0;
            stageEntry=FetchChamberStage(ordinal,savedEntry?.sourceLevel??0);
            if(stageEntry==null) throw new InvalidOperationException("Missing level "+ordinal);
            if(savedEntry!=null)ArrangeSavedDemandChoice(savedEntry,stageEntry);
            int tokens=statusEntry!=null?statusEntry.coins:1000;
            var priorEntryEntry=statusEntry;
            statusEntry=savedEntry??new ChamberAdvance{level=ordinal,seconds=stageEntry.TimeLimit,coins=tokens,lives=priorEntryEntry?.lives??MaximumHearts,lifeTick=priorEntryEntry?.lifeTick??0,maxLifeAmountOverride=priorEntryEntry?.maxLifeAmountOverride??0,
                profileTutorialShown=priorEntryEntry?.profileTutorialShown??false,purchaseTransactions=priorEntryEntry?.purchaseTransactions??new List<string>(),
                username=priorEntryEntry?.username??"",avatar=priorEntryEntry?.avatar??"",nameChangeCount=priorEntryEntry?.nameChangeCount??0,noAds=priorEntryEntry?.noAds??false,
                adContinuationDay=priorEntryEntry?.adContinuationDay??"",adContinuationDayCount=priorEntryEntry?.adContinuationDayCount??0,
                bonuses=priorEntryEntry?.bonuses??new ChamberBoostStock(),server=priorEntryEntry?.server,firstTryWinCount=priorEntryEntry?.firstTryWinCount??0};
            if(savedEntry==null)RestoreRoundReleases(statusEntry,stageEntry);else RestoreRoundReleasesEntry();
            statusEntry.atHome=false;
            if(statusEntry.sourceLevel==0)statusEntry.sourceLevel=cycleSettings.Determine(ordinal).source;
            rackWarningShown=statusEntry.tray.Count==statusEntry.trayCapacity-1;
            if(holdHeart)
            {
                statusEntry.lifeWasFree=ContainsInfiniteHearts;
                if(!statusEntry.lifeWasFree){statusEntry.lifeReserved=true;SpendHeart();}
            }
            if(lesson){Destroy(lesson.gameObject);lesson=null;}
            if(emblemTransition!=null){StopCoroutine(emblemTransition);emblemTransition=null;}
            if(emblem){Destroy(emblem.gameObject);emblem=null;}
            backgroundEntryEntry.sprite=Resources.Load<Sprite>("RoomBackgrounds/"+stageEntry.Background);
            if(!backgroundEntryEntry.sprite) throw new InvalidOperationException("Missing background "+stageEntry.Background);
            backgroundEntryEntry.sortingLayerName="Background"; backgroundEntryEntry.sortingOrder=-2;
            backgroundEntryEntry.enabled=true;
            magnification=1;scrollEntry=Vector2.zero;touringEntry=false;
            for(int iEntry=0;iEntry<stageEntry.Items.Length;iEntry++) tiles.Add(new PlayfieldTile(stageEntry.Items[iEntry],iEntry,objectOwner));
            foreach(int iEntry in statusEntry.removed) if(iEntry>=0 && iEntry<tiles.Count) {tiles[iEntry].Removed=true;tiles[iEntry].PanelEntry.enabled=false;}
            Enabled(upperEntry,"TimerView",enableLevelTimer); Enabled(upperEntry,"LevelNumber",false); Enabled(upperEntry,"CoinCount",false);
            clockPanel=upperEntry.Find("TimerView").GetComponent<ChamberClockPanel>();
            statusEntry.timerMaxTime=Mathf.Max(statusEntry.seconds,statusEntry.timerMaxTime>0?statusEntry.timerMaxTime:stageEntry.TimeLimit);
            clockPanel.Prepare(statusEntry.timerMaxTime,statusEntry.seconds);
            ConcealPointer();
            UseArrangement(Screen.width,Screen.height,Screen.safeArea);
            RenewHud();emblemMilestones=new ChamberResponseMilestones(DemandAdvance);RestoreObjectResponse(); RunMelody("InGameMusic"); RefreshPointer(); SetupSpread(); Commit();
            if(onlineConfigs!=null)ReevaluateOnlineConfigs();
            ResumeDoneBaskets();
            if(statusEntry.lost)PresentPopup("LevelLoseDialog");
            else if(Array.TrueForAll(statusEntry.basketOrders,idEntry=>idEntry<0) && statusEntry.nextOrder>=stageEntry.Orders.Length)PresentPopup("LevelWinDialog");
            else if(statusEntry.tray.Count>=statusEntry.trayCapacity && flightsEntry.Count==0 && completingBasketsEntry.Count==0)
            {
                statusEntry.trayFailures=Mathf.Max(1,statusEntry.trayFailures);
                PresentPopup("LevelTrayFullFailDialog");
            }
            else if(ordinal>2)
            {
                tourSeparation=backgroundEntryEntry.sprite.bounds.extents.x*chamberSize-roomCamera.orthographicSize*roomCamera.aspect-10f/ChamberDirectory.PixelsPerUnitEntry;
                tourPassed=-.3f;
                touringEntry=tourSeparation>=100f/ChamberDirectory.PixelsPerUnitEntry;
            }
        }
        public void UseArrangement(int breadth,int altitude,Rect usableEntry)
        {
            if(breadth<=0||altitude<=0)return;
            if(usableEntry.width<=0||usableEntry.height<=0) usableEntry=new Rect(0,0,breadth,altitude);
            latestBreadth=breadth;latestAltitude=altitude;latestUsable=usableEntry;
            float aspectEntry=(float)breadth/altitude;
            const float narrowHandsetBreadth=10f*9f/21f;
            roomCamera.orthographicSize=Mathf.Max(5,narrowHandsetBreadth/(2*aspectEntry));
            float hEntry=roomCamera.orthographicSize*2, wEntry=hEntry*aspectEntry;
            if(clockPanel)clockPanel.AssignFrame(wEntry,hEntry);
            Vector2 usableMiddle=new Vector2((usableEntry.center.x/breadth-.5f)*wEntry,(usableEntry.center.y/altitude-.5f)*hEntry);
            float usableBreadth=wEntry*usableEntry.width/breadth;
            lowerEntry.localPosition=new Vector3(usableMiddle.x,(usableEntry.yMin/altitude-.5f)*hEntry,0);
            if(homeEntry)AdaptHome(usableMiddle,usableBreadth,hEntry*usableEntry.height/altitude);
            if(popupEntryEntry) AdaptPopup(usableMiddle,usableBreadth,hEntry*usableEntry.height/altitude);
            if(backgroundEntryEntry.sprite)
            {
                chamberSize=Mathf.Max(wEntry/backgroundEntryEntry.sprite.bounds.size.x,hEntry/backgroundEntryEntry.sprite.bounds.size.y);
                UseScroll();
            }
        }
        void AdaptPopup(Vector2 middleEntry,float accessibleBreadth,float accessibleAltitude)
        {
            var baseEntry=popupEntryEntry.Find("Root");
            if(baseEntry)
            {
                baseEntry.localPosition=new Vector3(middleEntry.x,middleEntry.y,0);
                var sizeEntry=Vector3.one*Mathf.Min(1,accessibleBreadth/4.6f,accessibleAltitude/8f);
                if(popupEntryEntry.TryGetComponent<ChamberPopupDisplay>(out var displayEntryEntry))displayEntryEntry.AssignArrangementSize(sizeEntry);
                else baseEntry.localScale=sizeEntry;
            }
            if(baseEntry && popupEntryEntry.name=="ShopDialog")
            {
                float sizeEntry=baseEntry.lossyScale.x;
                float upperEdge=accessibleAltitude/(2*sizeEntry);
                var headingEntry=baseEntry.Find("Header");
                headingEntry.localPosition=new Vector3(0,upperEdge,headingEntry.localPosition.z);
                var bandEntry=headingEntry.Find("Backround").GetComponent<SpriteRenderer>();
                float breadth=(roomCamera.orthographicSize*roomCamera.aspect+Mathf.Abs(middleEntry.x))*2/sizeEntry;
                bandEntry.size=new Vector2(breadth,bandEntry.size.y);
                baseEntry.Find("ScrollArea").localPosition=Vector3.up*(upperEdge-5f-.11f);
            }
            var shadeEntry=popupEntryEntry.Find("Blackout");
            if(shadeEntry) shadeEntry.localScale=new Vector3(roomCamera.orthographicSize*2*roomCamera.aspect+2,roomCamera.orthographicSize*2+2,1);
        }
        void UseScroll()
        {
            float sizeEntry=chamberSize*magnification;
            bodyEntryEntry.localScale=new Vector3(sizeEntry,sizeEntry,1);
            Vector2 halfEntry=backgroundEntryEntry.sprite.bounds.extents*sizeEntry;
            float camAltitude=roomCamera.orthographicSize;
            float dxEntry=Mathf.Max(0,halfEntry.x-camAltitude*roomCamera.aspect),dyEntry=Mathf.Max(0,halfEntry.y-camAltitude);
            scrollEntry=new Vector2(Mathf.Clamp(scrollEntry.x,-dxEntry,dxEntry),Mathf.Clamp(scrollEntry.y,-dyEntry,dyEntry));
            bodyEntryEntry.localPosition=scrollEntry;
        }
        void ChangeMagnification(float factorEntry, Vector2 displayEntryEntryEntryEntry)
        {
            touringEntry=false;
            Vector2 pivotEntryEntry=roomCamera.ScreenToWorldPoint(displayEntryEntryEntryEntry);
            float priorEntry=magnification;
            magnification=Mathf.Clamp(magnification*factorEntry,1,2);
            if(lesson && statusEntry.level==2 && magnification>=1.15f){statusEntry.pinchLearned=true;Destroy(lesson.gameObject);lesson=null;Commit();}
            scrollEntry=pivotEntryEntry+(scrollEntry-pivotEntryEntry)*(magnification/priorEntry); UseScroll();
        }
        void RefreshChamberTour()
        {
            if(!touringEntry)return;
            tourPassed+=Time.deltaTime;
            if(tourPassed<0)return;
            // The release pauses at both bounds and uses InOutSine for each leg.
            if(tourPassed<=.9f)
                scrollEntry.x=tourSeparation*SmoothTour(tourPassed/.8f);
            else if(tourPassed<=2.6f)
                scrollEntry.x=Mathf.Lerp(tourSeparation,-tourSeparation,SmoothTour((tourPassed-.9f)/1.6f));
            else
                scrollEntry.x=Mathf.Lerp(-tourSeparation,0,SmoothTour((tourPassed-2.6f)/.8f));
            UseScroll();
            if(tourPassed>=3.4f)touringEntry=false;
        }
        static float SmoothTour(float advance) => .5f-.5f*Mathf.Cos(Mathf.PI*Mathf.Clamp01(advance));
        void Update()
        {
            RefreshServiceCallbacks();
            if(!Prepared)return;
            PulseCommerce();
            if(CommerceConsumesCursor(Input.mousePosition))return;
            if(queuedInterstitial!=null)return;
            RefreshIdentityEntry();
            if(!popupEntryEntry && !homeEntry)InspectRoundFinishing();
            if(homeEntry && (statusEntry.lives<MaximumHearts || statusEntry.bonuses?.infiniteLivesEndUtc>0) && displayedHeartSecond!=DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                RenewHeartDisplay();
            if(latestBreadth!=Screen.width||latestAltitude!=Screen.height||latestUsable!=Screen.safeArea) UseArrangement(Screen.width,Screen.height,Screen.safeArea);
            RefreshChamberTour();
            if(!popupEntryEntry && !homeEntry)objectResponse?.Pulse(Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(popupEntryEntry&&CheckLoss(popupEntryEntry.name))FinishLossEntry();
                else if(popupEntryEntry&&popupEntryEntry.name=="ShopDialog")DismissShop();
                else if(popupEntryEntry&&popupEntryEntry.name=="LevelLoseDialog"){EnterStage(statusEntry.level);PresentHome();}
                else if(popupEntryEntry){if(!DismissIdentityLayer())DismissPopup();}else if(!homeEntry) PresentPopup("LevelPauseDialog");
            }
            if(!popupEntryEntry&&!homeEntry&&statusEntry.started && enableLevelTimer)
            {
                statusEntry.seconds=Mathf.Max(0,statusEntry.seconds-Time.deltaTime);
                if(clockPanel)clockPanel.Pulse(statusEntry.seconds);
                int durationEntry=Mathf.CeilToInt(statusEntry.seconds);
                if(durationEntry==0){statusEntry.timeoutFailures++;Audio(SoundSampleKind.StageFail);PresentPopup("LevelTimeOutFailDialog");}
            }
            TweenSpread();
            PulseClue();
            if(!popupEntryEntry&&!homeEntry && Input.touchCount==2)
            {
                var aEntry=Input.GetTouch(0).position;var bEntry=Input.GetTouch(1).position;float separationEntryEntry=Vector2.Distance(aEntry,bEntry);
                if(latestSpread>0) ChangeMagnification(separationEntryEntry/latestSpread,(aEntry+bEntry)/2);
                latestSpread=separationEntryEntry;ignoreFree=true;swipeEntry=false; return;
            }
            latestSpread=0;
            Vector2 cursor=Input.mousePosition;
            if(!popupEntryEntry&&!homeEntry && Mathf.Abs(Input.mouseScrollDelta.y)>.01f) ChangeMagnification(Mathf.Pow(1.15f,Input.mouseScrollDelta.y),cursor);
            if(Input.GetMouseButtonDown(0))
            {
                ConcealGroupTip();
                BeginControlPush(cursor);
                idleDuration=0;swipeEntry=true;shifted=false;ignoreFree=false;swipeBegin=latestCursor=cursor;
                if(popupEntryEntry&&CheckLoss(popupEntryEntry.name)&&HitEntry(popupEntryEntry.Find("Peek/PeekButton"),roomCamera.ScreenToWorldPoint(cursor)))
                {PeekChamber(true);ignoreFree=true;}
            }
            if(swipeEntry && Input.GetMouseButton(0))
            {
                shifted|=Vector2.Distance(cursor,swipeBegin)>Mathf.Max(1,Screen.width/130f);
                if(shifted)FreeControlPush();
                if(shifted&&!popupEntryEntry&&!homeEntry) {touringEntry=false;scrollEntry+=(cursor-latestCursor)*roomCamera.orthographicSize*2/Screen.height;UseScroll();}
                latestCursor=cursor;
            }
            if(Input.GetMouseButtonUp(0))
            {FreeControlPush();if(peekingEntry)PeekChamber(false);else if(swipeEntry&&!shifted&&!ignoreFree)TapEntryEntry(cursor);swipeEntry=false;ignoreFree=false;}
        }
        void RefreshClock(int durationEntry)
        {
            if(clockPanel)clockPanel.Pulse(statusEntry.seconds);
        }
        bool HitEntry(Transform baseEntry,Vector2 spot,float minimumRadius=.12f)
        {
            if(!baseEntry||!baseEntry.gameObject.activeInHierarchy)return false;
            Bounds limits=new Bounds(baseEntry.position,new Vector3(minimumRadius*2,minimumRadius*2,1));
            foreach(var rEntry in baseEntry.GetComponentsInChildren<SpriteRenderer>()) if(rEntry.enabled&&rEntry.sprite) limits.Encapsulate(rEntry.bounds);
            return spot.x>=limits.min.x && spot.x<=limits.max.x && spot.y>=limits.min.y && spot.y<=limits.max.y;
        }
        static bool HitsShownImage(Transform baseEntry,Vector2 spot)
        {
            foreach(var rendererEntry in baseEntry.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!rendererEntry.enabled||!rendererEntry.sprite)continue;
                var limits=rendererEntry.bounds;
                if(limits.Contains(new Vector3(spot.x,spot.y,limits.center.z)))return true;
            }
            return false;
        }
        public void TapEntryEntry(Vector2 displayEntryEntryEntryEntry)
        {
            if(CommerceConsumesCursor(displayEntryEntryEntryEntry))return;
            if(tokenGathering)return;
            if(queuedInterstitial!=null)return;
            Vector2 spot=roomCamera.ScreenToWorldPoint(displayEntryEntryEntryEntry);
            if(popupEntryEntry && popupEntryEntry.TryGetComponent<ChamberVictoryDisplay>(out var victoryGate) && !victoryGate.AllowResume)return;
            bool tapAudio=ControlAudioOn(spot);
            try
            {
            if(popupEntryEntry) {TapPopup(spot); return;}
            if(homeEntry) {TapHomeEntry(spot);return;}
            ConcealGroupTip();
            touringEntry=false;
            if(HitEntry(upperEntry.Find("PauseButton"),spot)){PresentPopup("LevelPauseDialog");return;}
            if(HitEntry(upperEntry.Find("RestartButton"),spot)){PresentPopup("LevelRestartDialog");return;}
            var basketsEntry=hudEntry.Find("Baskets"); var rack=hudEntry.Find("Tray");
            if(HitsShownImage(basketsEntry,spot)||HitsShownImage(rack,spot))
            {
                if(TapRackGroup(spot))return;
                int followingContainer=statusEntry.basketOrders.Length;
                if(followingContainer<UpperLimitBaskets && HitEntry(basketsEntry.Find($"Basket{followingContainer}/Locked"),spot)){BeginRelease(true);return;}
                for(int iEntry=statusEntry.trayCapacity;iEntry<UpperLimitRackSlots;iEntry++)
                    if(HitEntry(rack.Find($"Slot{iEntry}/Locked"),spot)){BeginRelease(false);return;}
                for(int iEntry=0;iEntry<statusEntry.basketOrders.Length;iEntry++)
                    if(HitEntry(basketsEntry.Find($"Basket{iEntry}/Root/Info/FillButton"),spot))
                    {
                        int containerEntry=iEntry;
                        PresentIncentivizedAdvert(AdvertSlot.ObjectiveFillIncentivizedAdvert,()=>FillIncentivizedContainer(containerEntry));
                        break;
                    }
                return;
            }
            Vector2 chamber=(Vector2)bodyEntryEntry.InverseTransformPoint(spot)*ChamberDirectory.PixelsPerUnitEntry;
            PlayfieldTile blockedEntry=null;
            for(int iEntry=tiles.Count-1;iEntry>=0;iEntry--)
            {
                var tile=tiles[iEntry];
                if(tile.Removed || !tile.ContainsEntry(chamber))continue;
                if(CheckCovered(tile)){blockedEntry=tile;break;}
                CollectEntryEntry(tile);return;
            }
            var nearbyEntry=LocateNearbyDemandObject(chamber);
            if(nearbyEntry!=null){CollectEntryEntry(nearbyEntry);return;}
            if(blockedEntry!=null)
            {
                Audio(SoundSampleKind.DenyEntry,.3f);
                StartCoroutine(Jolt(blockedEntry.PanelEntry.transform));
                if(!statusEntry.coveredHintShown)
                {
                    statusEntry.coveredHintShown=true;
                    PresentChamberMessage("CoveredToast");
                    Commit();
                }
            }
            else Audio(SoundSampleKind.TapMissEntry,.2f);
            }
            finally{if(tapAudio)Audio(SoundSampleKind.ControlTap);}
        }
        PlayfieldTile LocateNearbyDemandObject(Vector2 chamber)
        {
            float radiusEntry=EffectiveSmartContactRadius;
            if(radiusEntry<=0)return null;
            float bestEntry=radiusEntry*radiusEntry;
            PlayfieldTile chosen=null;
            for(int iEntry=tiles.Count-1;iEntry>=0;iEntry--)
            {
                var tile=tiles[iEntry];
                if(tile.Removed||ContainerRegarding(tile.KindEntry)<0)continue;
                float separationEntry=tile.SeparationSquared(chamber);
                if(separationEntry>bestEntry || separationEntry==bestEntry&&chosen!=null || CheckCovered(tile))continue;
                chosen=tile;bestEntry=separationEntry;
            }
            return chosen;
        }
        public bool CheckCovered(PlayfieldTile tile)
        {
            if(!measuredEntry.TryGetValue(tile.OffsetEntry,out var checkedItemsEntry))
                measuredEntry[tile.OffsetEntry]=checkedItemsEntry=new HashSet<int>();
            for(int iEntry=tile.OffsetEntry+1;iEntry<tiles.Count;iEntry++)
                if(!tiles[iEntry].Removed && checkedItemsEntry.Add(iEntry))tile.RegisterCoverEntry(tiles[iEntry]);
            return tile.CoveredEntry();
        }
        IEnumerator Jolt(Transform destinationEntryEntry)
        {
            Vector3 restEntry=destinationEntryEntry.localPosition;
            for(float tEntry=0;tEntry<.18f;tEntry+=Time.deltaTime)
            {if(!destinationEntryEntry)yield break;destinationEntryEntry.localPosition=restEntry+Vector3.right*(.035f*Mathf.Sin(tEntry*100));yield return null;}
            if(destinationEntryEntry)destinationEntryEntry.localPosition=restEntry;
        }
        void CollectEntryEntry(PlayfieldTile tile,int destinationContainer=-1)
        {
            int containerEntry=destinationContainer>=0?destinationContainer:ContainerRegarding(tile.KindEntry);
            if(containerEntry>=0 && !ContainerAccessible(containerEntry))return;
            if(containerEntry<0 && statusEntry.tray.Count>=statusEntry.trayCapacity)return;
            PickResponse(tile,containerEntry>=0);
            ConcealPointer();ResetClue();idleDuration=0;statusEntry.started=true;
            tile.Removed=true;statusEntry.removed.Add(tile.OffsetEntry);
            CommerceGather(tile);
            var destinationEntry=containerEntry>=0 ? hudEntry.Find($"Baskets/Basket{containerEntry}/Root/ItemTarget") : hudEntry.Find($"Tray/Slot{Mathf.Min(statusEntry.tray.Count,statusEntry.trayCapacity-1)}/Root/Icon");
            Audio(containerEntry>=0?SoundSampleKind.ObjectTapContainer:SoundSampleKind.ObjectTapRack);
            if(containerEntry>=0)HoldContainer(containerEntry);else statusEntry.tray.Add(tile.OffsetEntry);
            StartCoroutine(FlyEntry(tile,destinationEntry,containerEntry));
            PullPendingItems();
            if(containerEntry<0 && statusEntry.tray.Count==statusEntry.trayCapacity-1 && !rackWarningShown)
            {
                rackWarningShown=true;
                Audio(SoundSampleKind.RackWarning);
                PresentChamberMessage("OneSlotLeftToast");
            }
            else if(statusEntry.tray.Count<statusEntry.trayCapacity-1)rackWarningShown=false;
            RenewHud();Commit();
            InspectRoundFinishing();
        }
        int ContainerRegarding(int kindEntryEntry)
        {
            for(int iEntry=0;iEntry<statusEntry.basketOrders.Length;iEntry++)
            {int idxEntry=statusEntry.basketOrders[iEntry];if(ContainerAccessible(iEntry)&&stageEntry.Orders[idxEntry].Type==kindEntryEntry)return iEntry;}
            return -1;
        }
        void RenewHud()
        {
            for(int iEntry=0;iEntry<3;iEntry++)
            {
                var boxEntry=hudEntry.Find($"Baskets/Basket{iEntry}");
                boxEntry.gameObject.SetActive(iEntry<UpperLimitBaskets);
                bool lockedEntry=iEntry>=statusEntry.basketOrders.Length;
                int offsetEntry=lockedEntry ? -1 : statusEntry.basketOrders[iEntry];
                Enabled(boxEntry,"Root",!lockedEntry&&offsetEntry>=0);Enabled(boxEntry,"Locked",lockedEntry);
                var containerPhase=lockedEntry?RoundBasketsEntry.PhaseOn(iEntry,3):null;
                Enabled(boxEntry,"Locked/CoinRoot",containerPhase?.Type==ChamberReleaseCost.Coin);Enabled(boxEntry,"Locked/AdRoot",containerPhase?.Type==ChamberReleaseCost.Ad);
                if(containerPhase!=null)ReleasePrice(boxEntry.Find("Locked/CoinRoot"),containerPhase.Price);
                Caption(boxEntry,"Locked/AdRoot/Root/Text","解锁");
                if(offsetEntry<0) continue;
                var demand=stageEntry.Orders[offsetEntry];
                Caption(boxEntry,"Root/Info/Name",ChamberDirectory.CopyEntry("ROOM_ITEM_"+demand.Type,demand.Type.ToString()));
                Caption(boxEntry,"Root/Info/Count/Text",$"{ContainerLanded(iEntry)}/{demand.Count}");
                Caption(boxEntry,"Root/Info/FillButton/Root/Text","装满");
                Enabled(boxEntry,"Root/Info/FillButton",statusEntry.fillButtonActive);
            }
            for(int iEntry=0;iEntry<7;iEntry++)
            {
                var slotEntryEntry=hudEntry.Find($"Tray/Slot{iEntry}");
                slotEntryEntry.gameObject.SetActive(iEntry<UpperLimitRackSlots);
                Enabled(slotEntryEntry,"Root",iEntry<statusEntry.trayCapacity);Enabled(slotEntryEntry,"Locked",iEntry>=statusEntry.trayCapacity);
                var slotPhase=iEntry>=statusEntry.trayCapacity?RoundSlotsEntry.PhaseOn(iEntry,7):null;
                Enabled(slotEntryEntry,"Locked/Root/Button/CoinRoot",slotPhase?.Type==ChamberReleaseCost.Coin);Enabled(slotEntryEntry,"Locked/Root/Button/AdIcon",slotPhase?.Type==ChamberReleaseCost.Ad);
                if(slotPhase!=null)ReleasePrice(slotEntryEntry.Find("Locked/Root/Button/CoinRoot"),slotPhase.Price);
                var symbolEntry=slotEntryEntry.Find("Root/Icon").GetComponent<SpriteRenderer>();
                symbolEntry.enabled=iEntry<statusEntry.tray.Count && !flyingItemsEntry.Contains(statusEntry.tray[iEntry]);
                if(symbolEntry.enabled)AssignRackDisplay(symbolEntry,statusEntry.tray[iEntry]);
            }
            RefreshClock(Mathf.CeilToInt(statusEntry.seconds));
            RenewHold();
        }
        void ResetClue()
        {
            if(highlightedEntry!=null && highlightedEntry.PanelEntry && priorSurface)highlightedEntry.PanelEntry.sharedMaterial=priorSurface;
            highlightedEntry=null;priorSurface=null;
        }
        void ConcealPointer(){if(pointerEntry)pointerEntry.gameObject.SetActive(false);}
        void PulseClue()
        {
            if(popupEntryEntry||homeEntry||lesson||swipeEntry||highlightedEntry!=null||(clueSettings.MaxUses>=0 && hintsUsedEntry>=clueSettings.MaxUses)||
                PlayerPrefs.GetInt("TidyRoom.Hints",1)==0)return;
            idleDuration+=Time.deltaTime;
            if(idleDuration<clueSettings.ReadPause(hintsUsedEntry))return;
            idleDuration=0;
            for(int offsetEntry=tiles.Count-1;offsetEntry>=0;offsetEntry--)
            {
                var candidateEntry=tiles[offsetEntry];
                if(candidateEntry.Removed||ContainerRegarding(candidateEntry.KindEntry)<0||CheckCovered(candidateEntry))continue;
                var middleEntry=roomCamera.WorldToViewportPoint(candidateEntry.PanelEntry.transform.position);
                if(middleEntry.x<.04f||middleEntry.x>.96f||middleEntry.y<.05f||middleEntry.y>.68f)continue;
                PresentClue(candidateEntry);hintsUsedEntry++;break;
            }
        }
        void RefreshPointer()
        {
            if(statusEntry.level!=1 || statusEntry.removed.Count!=0 || PlayerPrefs.GetInt("TidyRoom.Hints",1)==0)return;
            var destinationEntryEntry=tiles.FindLast(pEntry=>ContainerRegarding(pEntry.KindEntry)>=0);
            if(destinationEntryEntry==null)return;
            PresentClue(destinationEntryEntry);
        }
        void PresentClue(PlayfieldTile destinationEntryEntry)
        {
            ResetClue();highlightedEntry=destinationEntryEntry;priorSurface=destinationEntryEntry.PanelEntry.sharedMaterial;
            if(!clueSurface)
            {
                var shaderEntry=Resources.Load<Shader>("Effects/RoomItemHint");
                if(shaderEntry)clueSurface=new Material(shaderEntry);
            }
            if(clueSurface)destinationEntryEntry.PanelEntry.sharedMaterial=clueSurface;
            if(!pointerEntry)
            {
                var templateEntryEntry=Resources.Load<GameObject>("Views/LevelTutorialView").transform.Find("TapHand");
                pointerEntry=Instantiate(templateEntryEntry,bodyEntryEntry,false);pointerEntry.name="TutorialHand";
                pointerEntry.gameObject.AddComponent<ChamberLessonPointer>();
            }
            pointerEntry.gameObject.SetActive(true);
            pointerEntry.GetComponent<ChamberLessonPointer>().Contact(destinationEntryEntry.PanelEntry.transform);
        }
        void DismissPopup()
        {
            ConcealGroupTip();ResetHoveringNotification();
            repositoryReturnPopup=null;
            queuedAdvert=null;
            if(!popupEntryEntry)return;
            if(popupEntryEntry.name=="EnterNamePopUp" || popupEntryEntry.name=="ChangeNameDialog")EndTitleElement();
            popupEntryEntry.gameObject.SetActive(false);Destroy(popupEntryEntry.gameObject);popupEntryEntry=null;
            if(lesson)lesson.gameObject.SetActive(true);
        }
        public void PresentPopup(string titleEntry)
        {
            touringEntry=false;
            DismissPopup();
            var templateEntry=Resources.Load<GameObject>("Views/"+titleEntry);
            if(!templateEntry)throw new InvalidOperationException("Missing dialog "+titleEntry);
            popupEntryEntry=Instantiate(templateEntry).transform;popupEntryEntry.name=titleEntry;
            if(lesson)lesson.gameObject.SetActive(false);
            UseArrangement(Screen.width,Screen.height,Screen.safeArea);
            if(titleEntry=="LevelWinDialog")
            {
                if(statusEntry.lifeReserved)
                {
                    RestoreHearts();
                    AssignHeartQuantity(statusEntry.lives+1);
                    statusEntry.lifeReserved=false;
                    Commit();
                }
                SetupVictory();
                if(Commerce)CommerceVictory();
            }
            if(titleEntry=="EnterNamePopUp" || titleEntry=="ChangeNameDialog")SetupTitleElement();
            if(titleEntry=="EditProfileDialog")SetupIdentityRevision();
            if(titleEntry=="MoreLivesDialog")RenewHeartDisplay();
            if(titleEntry=="TrayUnlockDialog" || titleEntry=="BasketUnlockDialog")SetupReleasePopup();
            if(titleEntry=="ShopDialog")AssignShop(popupEntryEntry.Find("Root"),"Header/CoinsButton");
            if(CheckLoss(titleEntry))SetupLoss();
            if(titleEntry=="LevelQuitDialog"||titleEntry=="LevelRestartDialog")
            {
                bool infiniteEntry=ContainsInfiniteHearts;
                var informationEntry=popupEntryEntry.GetComponentsInChildren<SceneCaption>(true);
                foreach(var captionEntry in informationEntry)
                    if(captionEntry.caption==ChamberDirectory.CopyEntry("LOSE_LIFE_INFORMATION","你将失去："))
                        captionEntry.Assign(ChamberDirectory.CopyEntry(infiniteEntry?"ARE_YOU_SURE":"LOSE_LIFE_INFORMATION",infiniteEntry?"你确定吗？":"你将失去："));
                Enabled(popupEntryEntry,"Root/TextFrame/LoseWarningPanel/Root/LivesIcon/Infinite Icon",infiniteEntry);
                var heartEntry=popupEntryEntry.Find("Root/TextFrame/LoseWarningPanel/Root/LivesIcon").GetComponent<SpriteRenderer>();
                heartEntry.transform.SetParent(popupEntryEntry.Find("Root/TextFrame"),true);
                heartEntry.maskInteraction=SpriteMaskInteraction.None;
                heartEntry.sortingLayerName="Dialog";heartEntry.sortingOrder=35;
                var infinityEntry=heartEntry.transform.Find("Infinite Icon").GetComponent<SpriteRenderer>();
                infinityEntry.maskInteraction=SpriteMaskInteraction.None;infinityEntry.sortingLayerName="Dialog";infinityEntry.sortingOrder=36;
            }
            if(titleEntry=="LevelPauseDialog")
            {
                ReconcilePreferences(popupEntryEntry);
                foreach(var tEntry in popupEntryEntry.GetComponentsInChildren<SceneCaption>(true))
                    if(tEntry.caption=="Paused")tEntry.Assign("已暂停");else if(tEntry.caption=="Continue")tEntry.Assign("继续");else if(tEntry.caption=="Quit")tEntry.Assign("退出");
            }
            ChamberPopupDisplay.AttachEntry(popupEntryEntry);
        }
        void PresentAdvertCondition() => PresentHoveringNotification(ChamberDirectory.CopyEntry("AD_IS_NOT_READY","广告加载中，请重试"));
        void PresentChamberMessage(string templateEntry)
        {
            if(messageEntry)Destroy(messageEntry.gameObject);
            if(passage!=null)StopCoroutine(passage);
            messageEntry=Instantiate(Resources.Load<GameObject>("Views/"+templateEntry),hudEntry.Find("ToastRoot"),false).transform;
            messageEntry.localPosition=Vector3.up*PresentMessageShift;
            if(popupEntryEntry)
            {
                messageEntry.SetParent(popupEntryEntry,false);messageEntry.localPosition=Vector3.zero;
                foreach(var rendererEntry in messageEntry.GetComponentsInChildren<Renderer>()){rendererEntry.sortingLayerName="Dialog";rendererEntry.sortingOrder+=1000;}
            }
            passage=StartCoroutine(ExpireMessage());
        }
        IEnumerator ExpireMessage()
        {
            yield return new WaitForSeconds(1.4f);
            if(messageEntry)Destroy(messageEntry.gameObject);
            messageEntry=null;passage=null;
        }
        void TapPopup(Vector2 spot)
        {
            string kindEntry=popupEntryEntry.name;
            if(kindEntry=="LevelWinDialog" && popupEntryEntry.TryGetComponent<ChamberVictoryDisplay>(out var victory) && !victory.AllowResume)return;
            if(TapIdentityPopup(spot))return;
            if(TapReleasePopup(spot))return;
            if(kindEntry=="EnterNamePopUp"&&TapTitleElement(spot))return;
            
            var baseEntry=popupEntryEntry.Find("Root");if(!baseEntry)baseEntry=popupEntryEntry;
            if(kindEntry=="ShopDialog" && TapShopEntry(baseEntry,spot))return;
            foreach(var tEntry in baseEntry.GetComponentsInChildren<Transform>())
            {
                if(tEntry.name=="Button"||(!tEntry.name.EndsWith("Button") && tEntry.name!="Close" && tEntry.name!="PopUpButtonBig"))continue;
                if(!HitEntry(tEntry,spot))continue;
                string codeEntry=tEntry.name;
                if((codeEntry=="CloseButton"||codeEntry=="PopUpButtonBig") && (kindEntry=="PurchaseSuccessPopUp"||kindEntry=="PurchaseCanceledPopUp"||
                    kindEntry=="PurchaseRestoredPopUp"||kindEntry=="NoNetworkDialog"))
                {
                    DismissRepositoryOutcome();
                    return;
                }
                if(kindEntry=="MoreLivesDialog")
                {
                    if(codeEntry=="CloseButton"){DismissPopup();return;}
                    if(codeEntry=="WatchAdButton"){PresentIncentivizedAdvert(AdvertSlot.HeartsIncentivizedAdvert,PrizeHeart);return;}
                    if(codeEntry=="CoinsButton"){EnterLossShop();return;}
                    if(codeEntry=="RefillButton")
                    {
                        RestoreHearts();
                        if(statusEntry.lives>=MaximumHearts){RenewHeartDisplay();return;}
                        if(statusEntry.coins<RefillHeartsPrice){EnterLossShop();return;}
                        statusEntry.coins-=RefillHeartsPrice;
                        AssignHeartQuantity(MaximumHearts);Commit();
                        DismissPopup();RenewHeartDisplay();return;
                    }
                }
                if(CheckLoss(kindEntry))
                {
                    if(codeEntry=="CloseButton")FinishLossEntry();
                    else if(codeEntry=="AdPlayOnButton")PresentIncentivizedAdvert(AdvertSlot.EgoIncentivizedAdvert,()=>ResumeRound(false));
                    else if(codeEntry=="PlayOnButton")ResumeRound();
                    else if(codeEntry=="CoinsButton")EnterLossShop();
                    return;
                }
                if(kindEntry=="ShopDialog"&&codeEntry=="CloseButton"){DismissShop();return;}
                if(kindEntry=="LevelLoseDialog" && (codeEntry=="CloseButton"||codeEntry=="TryAgainButton"))
                {
                    EnterLaterLoss(codeEntry=="CloseButton");
                    return;
                }
                if(codeEntry=="CloseButton"||codeEntry=="StayButton"){DismissPopup();return;}
                if(kindEntry=="LevelPauseDialog")
                {
                    if(codeEntry=="ContinueButton"){DismissPopup();return;}
                    if(codeEntry=="QuitButton"){PresentPopup("LevelQuitDialog");return;}
                    foreach(var settingEntry in new[]{"Music","Sound","Vibration","Hint"})
                    {
                        if(!codeEntry.Contains(settingEntry))continue;
                        ToggleSettingEntry(settingEntry,popupEntryEntry);
                        return;
                    }
                }
                if(kindEntry=="LevelWinDialog" && codeEntry=="DoubleRewardButton"){PresentIncentivizedAdvert(AdvertSlot.DoubleTokenIncentivizedAdvert,()=>FinishStageEntry(2));return;}
                if(kindEntry=="LevelWinDialog" && codeEntry.Contains("Continue")) {FinishStageEntry();return;}
                if(kindEntry=="LevelQuitDialog"&&codeEntry=="QuitButton")
                {
                    FinishLossEntry();return;
                }
                if(kindEntry=="LevelRestartDialog"){CaptureHeartLoss();EnterLaterLoss(false);return;}
                if(kindEntry.Contains("Unlock")){PresentAdvertCondition();return;}
            }
        }
        void PresentHome()
        {
            ConcealGroupTip();ResetHoveringNotification();
            ResetResponseVisuals();
            touringEntry=false;
            DismissPopup();levelView.gameObject.SetActive(false);
            homeEntry=Instantiate(Resources.Load<GameObject>("Views/HomeScenePrefab")).transform;
            statusEntry.atHome=true;AssignHomePage("HomePage");
            if(onlineConfigs!=null)ReevaluateOnlineConfigs();
            if(statusEntry.level==identityLessonStage&&!statusEntry.profileTutorialShown)PresentIdentityWalkthrough();
            UseArrangement(Screen.width,Screen.height,Screen.safeArea);
            RunMelody("MainMenuMusic");Commit();
        }
    }
}
