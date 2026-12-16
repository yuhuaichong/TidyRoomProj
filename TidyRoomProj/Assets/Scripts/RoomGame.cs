using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public class RoomProgress
    {
        public int level=1;
        public int sourceLevel;
        public int activeOrderCount;
        public int[] basketOrders={0,1}, basketCounts={0,0};
        public int nextOrder=2;
        public int trayCapacity=5;
        public RoomUnlockConfig slotUnlockConfig,basketUnlockConfig;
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
        public RoomBonusInventory bonuses=new RoomBonusInventory();
        public bool lifeWasFree;
        public int firstTryWinCount;
        public RoomServerData server;
        public string commercialState="";
    }

    public sealed partial class RoomGame : MonoBehaviour
    {
        public Camera roomCamera;
        public Transform levelView;
        public int initialLevel=1;
        public bool useSave=true;
        public bool enableLevelTimer;
        public string saveSlot="TidyRoom.RoomProgress";
        readonly List<BoardPiece> pieces=new List<BoardPiece>();
        readonly Dictionary<int,HashSet<int>> measured=new Dictionary<int,HashSet<int>>();
        Transform content, itemParent, top, hud, bottom, modal, home, hand, toast;
        SpriteRenderer background;
        AudioSource music;
        RoomProgress state;
        RoomLevel level;
        Vector2 dragStart, lastPointer, pan;
        float zoom=1, roomScale=1, lastPinch;
        float tourElapsed, tourDistance;
        bool touring;
        bool trayWarningShown;
        bool drag, moved, ignoreRelease;
        Rect lastSafe;
        int lastWidth,lastHeight;
        RoomTimerView timerView;
        Coroutine transition;
        BoardPiece highlighted;
        Material hintMaterial,previousMaterial;
        float idleSeconds;
        int hintsUsed;
        public bool Ready {get;private set;}
        public int LevelNumber => state.level;
        public int PieceCount => pieces.Count;
        public int RemovedCount => state.removed.Count;
        public string Dialog => modal ? modal.name : "";
        public Vector2 PiecePosition(int index) => roomCamera.WorldToScreenPoint(pieces[index].View.transform.position);
        public IReadOnlyList<BoardPiece> Pieces => pieces;
        public RoomProgress Progress => state;
        AudioClip Clip(string name) => Resources.Load<AudioClip>("Audio/"+name);
        void Awake()
        {
            InitializeAdDates();
            if (!roomCamera) roomCamera=Camera.main;
            if (!levelView) levelView=Instantiate(Resources.Load<GameObject>("Views/LevelScenePrefab")).transform;
            content=levelView.Find("UI/Room/Content");
            itemParent=content.Find("Items");
            background=content.Find("Background").GetComponent<SpriteRenderer>();
            top=levelView.Find("UI/Top"); hud=top.Find("RoomHud"); bottom=levelView.Find("UI/Bottom");
            music=gameObject.AddComponent<AudioSource>(); music.loop=true; music.volume=0.45f;
            LoadSoundSettings();
            var saved=useSave ? PlayerPrefs.GetString(saveSlot,"") : "";
            if (saved.Length>0)
            {
                try {state=JsonUtility.FromJson<RoomProgress>(saved);}
                catch(ArgumentException) {state=null;}
                if(!UsableSave(state))
                {
                    PlayerPrefs.SetString(saveSlot+".backup",saved);PlayerPrefs.Save();state=null;
                }
            }
            StartCoroutine(LoadFirstRoom());
        }
        static bool UsableSave(RoomProgress candidate)
        {
            if(candidate==null||candidate.level<1||candidate.removed==null||candidate.tray==null||
               candidate.basketOrders==null||candidate.basketCounts==null||candidate.basketOrders.Length<1||
               candidate.basketOrders.Length>3||candidate.basketCounts.Length!=candidate.basketOrders.Length)return false;
            if(candidate.trayCapacity==0)candidate.trayCapacity=5;
            if(candidate.trayCapacity<1||candidate.trayCapacity>7)return false;
            if(candidate.sourceLevel<0 || candidate.sourceLevel>200)return false;
            var data=RoomCatalog.Level(candidate.level,RoomLoopConfig.FromCache(RoomRemoteConfigStore.Load(candidate.server?.remoteConfigCache)),candidate.sourceLevel);
            if(data==null)return false;
            PrepareSavedOrderSelection(candidate,data);
            if(candidate.nextOrder<0||candidate.nextOrder>data.Orders.Length)return false;
            var collected=new HashSet<int>();
            foreach(int index in candidate.removed)
                if(index<0||index>=data.Items.Length||!collected.Add(index))return false;
            var seen=new HashSet<int>();
            foreach(int index in candidate.tray)
                if(!collected.Contains(index)||!seen.Add(index))return false;
            candidate.reserve??=new List<int>();
            foreach(int index in candidate.reserve)
                if(!collected.Contains(index)||!seen.Add(index))return false;
            for(int i=0;i<candidate.basketOrders.Length;i++)
            {
                int order=candidate.basketOrders[i];
                if(order < -1||order>=data.Orders.Length||candidate.basketCounts[i]<0||
                   order>=0 && candidate.basketCounts[i]>data.Orders[order].Count)return false;
            }
            return true;
        }
        IEnumerator LoadFirstRoom()
        {
            InitializeRemoteConfig();
            var loading=Instantiate(Resources.Load<GameObject>("Views/LoadingPanel"));
            levelView.gameObject.SetActive(false);
            var art=loading.transform.Find("Root/Renderer");
            var renderer=art.GetComponent<SpriteRenderer>();
            float height=2*roomCamera.orthographicSize;
            float scale=Mathf.Max(height/renderer.sprite.bounds.size.y,height*roomCamera.aspect/renderer.sprite.bounds.size.x);
            art.localScale=Vector3.one*scale;
            var loadingText=loading.transform.Find("Root/LoadingText");
            var layout=Screen.safeArea;
            float floor=Screen.height>0?layout.yMin/Screen.height:0;
            loadingText.position=new Vector3(0,(floor-.5f)*height+.52f,-4);
            int number=state==null?initialLevel:state.level;
            int source=state?.sourceLevel>0?state.sourceLevel:RoomCatalog.SourceLevelNumber(number,loopConfig);
            var levelFile=Resources.LoadAsync<TextAsset>($"Levels/level_{source:D5}");
            var shapeFile=Resources.LoadAsync<TextAsset>("ItemShapes");
            yield return levelFile;yield return shapeFile;
            var info=LoadRoomLevel(number,state?.sourceLevel??0);
            yield return Resources.LoadAsync<Sprite>("RoomBackgrounds/"+info.Background);
            string noticeKey=saveSlot+".PrivacyAccepted";
            if (!useSave || PlayerPrefs.GetInt(noticeKey)==0)
            {
                var notice=new GameObject("Room Notice").AddComponent<RoomNotice>();
                yield return new WaitUntil(()=>notice.Accepted);
                if (useSave) { PlayerPrefs.SetInt(noticeKey,1); PlayerPrefs.Save(); }
                Destroy(notice.gameObject);
            }
            bool startAtHome=state!=null && state.atHome;
            OpenLevel(number,state);
            if(startAtHome)ShowHome();
            loading.SetActive(false);Destroy(loading);Ready=true;
        }
        void Persist()
        {
            if(Commercial?.Store?.InTransaction==true)return;
            if (useSave && state!=null) { PlayerPrefs.SetString(saveSlot,JsonUtility.ToJson(state)); PlayerPrefs.Save(); }
        }
        void OnDestroy(){if(Commercial)Commercial.Shutdown();if(hintMaterial)Destroy(hintMaterial);}
        void OnApplicationPause(bool paused)
        {
            if(paused){ReleaseButtonPress();Persist();ScheduleLocalNotifications();}
            else ClearLocalNotifications();
        }
        void OnApplicationQuit() { Persist(); }
        static void Active(Transform parent,string path,bool value)
        {
            var child=parent.Find(path); if(child) child.gameObject.SetActive(value);
        }
        static void Label(Transform parent,string path,string value)
        {
            var child=parent.Find(path);
            if(child && child.TryGetComponent<WorldLabel>(out var label)) label.Set(value);
        }
        void PlayMusic(string name)
        {
            music.clip=Clip(name);
            if(PlayerPrefs.GetInt("TidyRoom.Music",1)==1 && music.clip) music.Play();
        }
        public void OpenLevel(int number,RoomProgress saved=null,bool reserveLife=false)
        {
            HideCategoryTooltip();ClearFloatingMessage();
            ClearFeedbackEffects();
            ClearCoinCollection();
            pendingInterstitial=null;
            ClearFlights();
            if(transition!=null) {StopCoroutine(transition); transition=null;}
            if(toast){Destroy(toast.gameObject);toast=null;}
            CloseDialog();
            if(home) {home.gameObject.SetActive(false);Destroy(home.gameObject); home=null;}
            levelView.gameObject.SetActive(true);
            foreach(var piece in pieces) {piece.View.gameObject.SetActive(false); Destroy(piece.View.gameObject);}
            pieces.Clear(); measured.Clear();ClearHint();idleSeconds=0;hintsUsed=0;
            level=LoadRoomLevel(number,saved?.sourceLevel??0);
            if(level==null) throw new InvalidOperationException("Missing level "+number);
            if(saved!=null)PrepareSavedOrderSelection(saved,level);
            int coins=state!=null?state.coins:1000;
            var prior=state;
            state=saved??new RoomProgress{level=number,seconds=level.TimeLimit,coins=coins,lives=prior?.lives??MaxLives,lifeTick=prior?.lifeTick??0,maxLifeAmountOverride=prior?.maxLifeAmountOverride??0,
                profileTutorialShown=prior?.profileTutorialShown??false,purchaseTransactions=prior?.purchaseTransactions??new List<string>(),
                username=prior?.username??"",avatar=prior?.avatar??"",nameChangeCount=prior?.nameChangeCount??0,noAds=prior?.noAds??false,
                adContinuationDay=prior?.adContinuationDay??"",adContinuationDayCount=prior?.adContinuationDayCount??0,
                bonuses=prior?.bonuses??new RoomBonusInventory(),server=prior?.server,firstTryWinCount=prior?.firstTryWinCount??0,commercialState=prior?.commercialState??""};
            if(saved==null)ResetRoundUnlocks(state,level);else RestoreRoundUnlocks();
            state.atHome=false;
            if(state.sourceLevel==0)state.sourceLevel=loopConfig.Resolve(number).source;
            trayWarningShown=state.tray.Count==state.trayCapacity-1;
            if(reserveLife)
            {
                state.lifeWasFree=HasInfiniteLives;
                if(!state.lifeWasFree){state.lifeReserved=true;SpendLife();}
            }
            if(tutorial){Destroy(tutorial.gameObject);tutorial=null;}
            if(badgeAnimation!=null){StopCoroutine(badgeAnimation);badgeAnimation=null;}
            if(badge){Destroy(badge.gameObject);badge=null;}
            background.sprite=Resources.Load<Sprite>("RoomBackgrounds/"+level.Background);
            if(!background.sprite) throw new InvalidOperationException("Missing background "+level.Background);
            background.sortingLayerName="Background"; background.sortingOrder=-2;
            background.enabled=true;
            zoom=1;pan=Vector2.zero;touring=false;
            for(int i=0;i<level.Items.Length;i++) pieces.Add(new BoardPiece(level.Items[i],i,itemParent));
            foreach(int i in state.removed) if(i>=0 && i<pieces.Count) {pieces[i].Removed=true;pieces[i].View.enabled=false;}
            Active(top,"TimerView",enableLevelTimer); Active(top,"LevelNumber",false); Active(top,"CoinCount",false);
            timerView=top.Find("TimerView").GetComponent<RoomTimerView>();
            state.timerMaxTime=Mathf.Max(state.seconds,state.timerMaxTime>0?state.timerMaxTime:level.TimeLimit);
            timerView.Initialize(state.timerMaxTime,state.seconds);
            HideHand();
            ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
            RefreshHud();badgeMilestones=new RoomFeedbackMilestones(OrderProgress);ResetItemFeedback(); PlayMusic("InGameMusic"); UpdateHand(); SetupPinch(); Persist();
            if(remoteConfigs!=null)ReevaluateRemoteConfigs();
            ResumeCompletedBaskets();
            InitializeCommercial();
            if(state.lost)ShowDialog("LevelLoseDialog");
            else if(Array.TrueForAll(state.basketOrders,id=>id<0) && state.nextOrder>=level.Orders.Length)ShowDialog("LevelWinDialog");
            else if(state.tray.Count>=state.trayCapacity && flights.Count==0 && completingBaskets.Count==0)
            {
                state.trayFailures=Mathf.Max(1,state.trayFailures);
                ShowDialog("LevelTrayFullFailDialog");
            }
            else if(number>2)
            {
                tourDistance=background.sprite.bounds.extents.x*roomScale-roomCamera.orthographicSize*roomCamera.aspect-10f/RoomCatalog.PixelsPerUnit;
                tourElapsed=-.3f;
                touring=tourDistance>=100f/RoomCatalog.PixelsPerUnit;
            }
        }
        public void ApplyLayout(int width,int height,Rect safe)
        {
            if(width<=0||height<=0)return;
            if(safe.width<=0||safe.height<=0) safe=new Rect(0,0,width,height);
            lastWidth=width;lastHeight=height;lastSafe=safe;
            float aspect=(float)width/height;
            const float narrowPhoneWidth=10f*9f/21f;
            roomCamera.orthographicSize=Mathf.Max(5,narrowPhoneWidth/(2*aspect));
            float h=roomCamera.orthographicSize*2, w=h*aspect;
            if(timerView)timerView.SetViewport(w,h);
            Vector2 safeCenter=new Vector2((safe.center.x/width-.5f)*w,(safe.center.y/height-.5f)*h);
            float safeWidth=w*safe.width/width;
            float controlsScale=Mathf.Min(1,safeWidth/narrowPhoneWidth);
            top.localScale=Vector3.one*controlsScale;
            top.localPosition=new Vector3(safeCenter.x,(safe.yMax/height-.5f)*h-.694f*controlsScale,0);
            if(Commercial)
            {
                hud.localPosition=commercialHudRest+Vector3.down*.55f;
                var restart=top.Find("RestartButton");var pause=top.Find("PauseButton");
                if(restart){var position=restart.localPosition;position.x=-safeWidth/(2*controlsScale)+.36f;restart.localPosition=position;}
                if(pause){var position=pause.localPosition;position.x=safeWidth/(2*controlsScale)-.36f;pause.localPosition=position;}
            }
            bottom.localPosition=new Vector3(safeCenter.x,(safe.yMin/height-.5f)*h,0);
            if(home)FitHome(safeCenter,safeWidth,h*safe.height/height);
            if(modal) FitModal(safeCenter,safeWidth,h*safe.height/height);
            Commercial?.ApplyViewport(width,height,safe);
            if(background.sprite)
            {
                roomScale=Mathf.Max(w/background.sprite.bounds.size.x,h/background.sprite.bounds.size.y);
                ApplyPan();
            }
        }
        void FitModal(Vector2 center,float availableWidth,float availableHeight)
        {
            var root=modal.Find("Root");
            if(root)
            {
                root.localPosition=new Vector3(center.x,center.y,0);
                var scale=Vector3.one*Mathf.Min(1,availableWidth/4.6f,availableHeight/8f);
                if(modal.TryGetComponent<RoomDialogPresentation>(out var presentation))presentation.SetLayoutScale(scale);
                else root.localScale=scale;
            }
            if(root && modal.name=="ShopDialog")
            {
                float scale=root.lossyScale.x;
                float topEdge=availableHeight/(2*scale);
                var header=root.Find("Header");
                header.localPosition=new Vector3(0,topEdge,header.localPosition.z);
                var band=header.Find("Backround").GetComponent<SpriteRenderer>();
                float width=(roomCamera.orthographicSize*roomCamera.aspect+Mathf.Abs(center.x))*2/scale;
                band.size=new Vector2(width,band.size.y);
                root.Find("ScrollArea").localPosition=Vector3.up*(topEdge-5f-.11f);
            }
            var shade=modal.Find("Blackout");
            if(shade) shade.localScale=new Vector3(roomCamera.orthographicSize*2*roomCamera.aspect+2,roomCamera.orthographicSize*2+2,1);
        }
        void ApplyPan()
        {
            float scale=roomScale*zoom;
            content.localScale=new Vector3(scale,scale,1);
            Vector2 half=background.sprite.bounds.extents*scale;
            float camHeight=roomCamera.orthographicSize;
            float dx=Mathf.Max(0,half.x-camHeight*roomCamera.aspect),dy=Mathf.Max(0,half.y-camHeight);
            pan=new Vector2(Mathf.Clamp(pan.x,-dx,dx),Mathf.Clamp(pan.y,-dy,dy));
            content.localPosition=pan;
        }
        void ChangeZoom(float factor, Vector2 screen)
        {
            touring=false;
            Vector2 pivot=roomCamera.ScreenToWorldPoint(screen);
            float previous=zoom;
            zoom=Mathf.Clamp(zoom*factor,1,2);
            if(tutorial && state.level==2 && zoom>=1.15f){state.pinchLearned=true;Destroy(tutorial.gameObject);tutorial=null;Persist();}
            pan=pivot+(pan-pivot)*(zoom/previous); ApplyPan();
        }
        void UpdateRoomTour()
        {
            if(!touring)return;
            tourElapsed+=Time.deltaTime;
            if(tourElapsed<0)return;
            // The release pauses at both bounds and uses InOutSine for each leg.
            if(tourElapsed<=.9f)
                pan.x=tourDistance*EaseTour(tourElapsed/.8f);
            else if(tourElapsed<=2.6f)
                pan.x=Mathf.Lerp(tourDistance,-tourDistance,EaseTour((tourElapsed-.9f)/1.6f));
            else
                pan.x=Mathf.Lerp(-tourDistance,0,EaseTour((tourElapsed-2.6f)/.8f));
            ApplyPan();
            if(tourElapsed>=3.4f)touring=false;
        }
        static float EaseTour(float progress) => .5f-.5f*Mathf.Cos(Mathf.PI*Mathf.Clamp01(progress));
        void Update()
        {
            UpdateServiceCallbacks();
            if(!Ready)return;
            if(Commercial&&Commercial.BlocksInput)return;
            if(pendingInterstitial!=null)return;
            UpdateProfileInput();
            if(!modal && !home)CheckRoundCompletion();
            if(home && (state.lives<MaxLives || state.bonuses?.infiniteLivesEndUtc>0) && displayedLifeSecond!=DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                RefreshLifeDisplay();
            if(lastWidth!=Screen.width||lastHeight!=Screen.height||lastSafe!=Screen.safeArea) ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
            UpdateRoomTour();
            if(!modal && !home)itemFeedback?.Tick(Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(modal&&IsFailure(modal.name))FinishLoss();
                else if(modal&&modal.name=="ShopDialog")CloseShop();
                else if(modal&&modal.name=="LevelLoseDialog"){OpenLevel(state.level);ShowHome();}
                else if(modal){if(!CloseProfileLayer())CloseDialog();}else if(!home) ShowDialog("LevelPauseDialog");
            }
            if(!modal&&!home&&state.started && enableLevelTimer)
            {
                state.seconds=Mathf.Max(0,state.seconds-Time.deltaTime);
                if(timerView)timerView.Tick(state.seconds);
                int seconds=Mathf.CeilToInt(state.seconds);
                if(seconds==0){state.timeoutFailures++;Sound(AudioClipType.LevelFail);ShowDialog("LevelTimeOutFailDialog");}
            }
            AnimatePinch();
            TickHint();
            if(!modal&&!home && Input.touchCount==2)
            {
                var a=Input.GetTouch(0).position;var b=Input.GetTouch(1).position;float separation=Vector2.Distance(a,b);
                if(lastPinch>0) ChangeZoom(separation/lastPinch,(a+b)/2);
                lastPinch=separation;ignoreRelease=true;drag=false; return;
            }
            lastPinch=0;
            Vector2 pointer=Input.mousePosition;
            if(!modal&&!home && Mathf.Abs(Input.mouseScrollDelta.y)>.01f) ChangeZoom(Mathf.Pow(1.15f,Input.mouseScrollDelta.y),pointer);
            if(Input.GetMouseButtonDown(0))
            {
                HideCategoryTooltip();
                BeginButtonPress(pointer);
                idleSeconds=0;drag=true;moved=false;ignoreRelease=false;dragStart=lastPointer=pointer;
                if(modal&&IsFailure(modal.name)&&Hit(modal.Find("Peek/PeekButton"),roomCamera.ScreenToWorldPoint(pointer)))
                {PeekRoom(true);ignoreRelease=true;}
            }
            if(drag && Input.GetMouseButton(0))
            {
                moved|=Vector2.Distance(pointer,dragStart)>Mathf.Max(1,Screen.width/130f);
                if(moved)ReleaseButtonPress();
                if(moved&&!modal&&!home) {touring=false;pan+=(pointer-lastPointer)*roomCamera.orthographicSize*2/Screen.height;ApplyPan();}
                lastPointer=pointer;
            }
            if(Input.GetMouseButtonUp(0))
            {ReleaseButtonPress();if(peeking)PeekRoom(false);else if(drag&&!moved&&!ignoreRelease)Tap(pointer);drag=false;ignoreRelease=false;}
        }
        void UpdateTimer(int seconds)
        {
            if(timerView)timerView.Tick(state.seconds);
        }
        bool Hit(Transform root,Vector2 point,float minRadius=.12f)
        {
            if(!root||!root.gameObject.activeInHierarchy)return false;
            Bounds bounds=new Bounds(root.position,new Vector3(minRadius*2,minRadius*2,1));
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>()) if(r.enabled&&r.sprite) bounds.Encapsulate(r.bounds);
            return point.x>=bounds.min.x && point.x<=bounds.max.x && point.y>=bounds.min.y && point.y<=bounds.max.y;
        }
        static bool HitsVisibleSprite(Transform root,Vector2 point)
        {
            foreach(var renderer in root.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!renderer.enabled||!renderer.sprite)continue;
                var bounds=renderer.bounds;
                if(bounds.Contains(new Vector3(point.x,point.y,bounds.center.z)))return true;
            }
            return false;
        }
        public void Tap(Vector2 screen)
        {
            if(Commercial&&Commercial.ConsumesPoint(screen))return;
            Commercial?.PlayerAction();
            if(coinCollection)return;
            if(pendingInterstitial!=null)return;
            Vector2 point=roomCamera.ScreenToWorldPoint(screen);
            if(modal && modal.TryGetComponent<RoomWinPresentation>(out var winGate) && !winGate.CanContinue)return;
            bool clickSound=ButtonSoundAt(point);
            try
            {
            if(modal) {TapDialog(point); return;}
            if(home) {TapHome(point);return;}
            HideCategoryTooltip();
            touring=false;
            if(Hit(top.Find("PauseButton"),point)){ShowDialog("LevelPauseDialog");return;}
            if(Hit(top.Find("RestartButton"),point)){ShowDialog("LevelRestartDialog");return;}
            var baskets=hud.Find("Baskets"); var tray=hud.Find("Tray");
            if(HitsVisibleSprite(baskets,point)||HitsVisibleSprite(tray,point))
            {
                if(TapTrayCategory(point))return;
                int nextBasket=state.basketOrders.Length;
                if(nextBasket<MaximumBaskets && Hit(baskets.Find($"Basket{nextBasket}/Locked"),point)){BeginUnlock(true);return;}
                for(int i=state.trayCapacity;i<MaximumTraySlots;i++)
                    if(Hit(tray.Find($"Slot{i}/Locked"),point)){BeginUnlock(false);return;}
                for(int i=0;i<state.basketOrders.Length;i++)
                    if(Hit(baskets.Find($"Basket{i}/Root/Info/FillButton"),point))
                    {
                        int basket=i;
                        ShowRewardedAd(AdPlacement.ObjectiveFillRewardedAd,()=>FillRewardedBasket(basket));
                        break;
                    }
                return;
            }
            Vector2 room=(Vector2)content.InverseTransformPoint(point)*RoomCatalog.PixelsPerUnit;
            BoardPiece blocked=null;
            for(int i=pieces.Count-1;i>=0;i--)
            {
                var piece=pieces[i];
                if(piece.Removed || !piece.Contains(room))continue;
                if(IsCovered(piece)){blocked=piece;break;}
                Collect(piece);return;
            }
            var nearby=FindNearbyOrderItem(room);
            if(nearby!=null){Collect(nearby);return;}
            if(blocked!=null)
            {
                Sound(AudioClipType.Deny,.3f);
                StartCoroutine(Shake(blocked.View.transform));
                if(!state.coveredHintShown)
                {
                    state.coveredHintShown=true;
                    ShowRoomToast("CoveredToast");
                    Persist();
                }
            }
            else Sound(AudioClipType.TapMiss,.2f);
            }
            finally{if(clickSound)Sound(AudioClipType.ButtonClick);}
        }
        BoardPiece FindNearbyOrderItem(Vector2 room)
        {
            float radius=EffectiveSmartTouchRadius;
            if(radius<=0)return null;
            float best=radius*radius;
            BoardPiece selected=null;
            for(int i=pieces.Count-1;i>=0;i--)
            {
                var piece=pieces[i];
                if(piece.Removed||BasketFor(piece.Type)<0)continue;
                float distance=piece.DistanceSquared(room);
                if(distance>best || distance==best&&selected!=null || IsCovered(piece))continue;
                selected=piece;best=distance;
            }
            return selected;
        }
        public bool IsCovered(BoardPiece piece)
        {
            if(!measured.TryGetValue(piece.Index,out var checkedItems))
                measured[piece.Index]=checkedItems=new HashSet<int>();
            for(int i=piece.Index+1;i<pieces.Count;i++)
                if(!pieces[i].Removed && checkedItems.Add(i))piece.RegisterCover(pieces[i]);
            return piece.Covered();
        }
        IEnumerator Shake(Transform target)
        {
            Vector3 rest=target.localPosition;
            for(float t=0;t<.18f;t+=Time.deltaTime)
            {if(!target)yield break;target.localPosition=rest+Vector3.right*(.035f*Mathf.Sin(t*100));yield return null;}
            if(target)target.localPosition=rest;
        }
        void Collect(BoardPiece piece,int targetBasket=-1)
        {
            int basket=targetBasket>=0?targetBasket:BasketFor(piece.Type);
            if(basket>=0 && !BasketAvailable(basket))return;
            if(basket<0 && state.tray.Count>=state.trayCapacity)return;
            PickFeedback(piece,basket>=0);
            HideHand();ClearHint();idleSeconds=0;state.started=true;
            piece.Removed=true;state.removed.Add(piece.Index);
            var destination=basket>=0 ? hud.Find($"Baskets/Basket{basket}/Root/ItemTarget") : hud.Find($"Tray/Slot{Mathf.Min(state.tray.Count,state.trayCapacity-1)}/Root/Icon");
            Sound(basket>=0?AudioClipType.ItemTapBasket:AudioClipType.ItemTapTray);
            if(basket>=0)ReserveBasket(basket);else state.tray.Add(piece.Index);
            StartCoroutine(Fly(piece,destination,basket));
            PullWaitingItems();
            if(basket<0 && state.tray.Count==state.trayCapacity-1 && !trayWarningShown)
            {
                trayWarningShown=true;
                Sound(AudioClipType.TrayWarning);
                ShowRoomToast("OneSlotLeftToast");
            }
            else if(state.tray.Count<state.trayCapacity-1)trayWarningShown=false;
            RefreshHud();Commercial?.Collected(state.removed.Count>=pieces.Count);Persist();
            CheckRoundCompletion();
        }
        int BasketFor(int type)
        {
            for(int i=0;i<state.basketOrders.Length;i++)
            {int idx=state.basketOrders[i];if(BasketAvailable(i)&&level.Orders[idx].Type==type)return i;}
            return -1;
        }
        void RefreshHud()
        {
            for(int i=0;i<3;i++)
            {
                var box=hud.Find($"Baskets/Basket{i}");
                box.gameObject.SetActive(i<MaximumBaskets);
                bool locked=i>=state.basketOrders.Length;
                int index=locked ? -1 : state.basketOrders[i];
                Active(box,"Root",!locked&&index>=0);Active(box,"Locked",locked);
                var basketStep=locked?RoundBaskets.StepAt(i,3):null;
                Active(box,"Locked/CoinRoot",basketStep?.Type==RoomUnlockCost.Coin);Active(box,"Locked/AdRoot",basketStep?.Type==RoomUnlockCost.Ad);
                if(basketStep!=null)UnlockPrice(box.Find("Locked/CoinRoot"),basketStep.Price);
                Label(box,"Locked/AdRoot/Root/Text","解锁");
                if(index<0) continue;
                var order=level.Orders[index];
                Label(box,"Root/Info/Name",RoomCatalog.Text("ROOM_ITEM_"+order.Type,order.Type.ToString()));
                Label(box,"Root/Info/Count/Text",$"{BasketLanded(i)}/{order.Count}");
                Label(box,"Root/Info/FillButton/Root/Text","装满");
                Active(box,"Root/Info/FillButton",state.fillButtonActive);
            }
            for(int i=0;i<7;i++)
            {
                var slot=hud.Find($"Tray/Slot{i}");
                slot.gameObject.SetActive(i<MaximumTraySlots);
                Active(slot,"Root",i<state.trayCapacity);Active(slot,"Locked",i>=state.trayCapacity);
                var slotStep=i>=state.trayCapacity?RoundSlots.StepAt(i,7):null;
                Active(slot,"Locked/Root/Button/CoinRoot",slotStep?.Type==RoomUnlockCost.Coin);Active(slot,"Locked/Root/Button/AdIcon",slotStep?.Type==RoomUnlockCost.Ad);
                if(slotStep!=null)UnlockPrice(slot.Find("Locked/Root/Button/CoinRoot"),slotStep.Price);
                var icon=slot.Find("Root/Icon").GetComponent<SpriteRenderer>();
                icon.enabled=i<state.tray.Count && !flyingItems.Contains(state.tray[i]);
                if(icon.enabled)SetTrayPreview(icon,state.tray[i]);
            }
            UpdateTimer(Mathf.CeilToInt(state.seconds));
            RefreshReserve();
        }
        void ClearHint()
        {
            if(highlighted!=null && highlighted.View && previousMaterial)highlighted.View.sharedMaterial=previousMaterial;
            highlighted=null;previousMaterial=null;
        }
        void HideHand(){if(hand)hand.gameObject.SetActive(false);}
        void TickHint()
        {
            if(modal||home||tutorial||drag||highlighted!=null||(hintConfig.MaxUses>=0 && hintsUsed>=hintConfig.MaxUses)||
                PlayerPrefs.GetInt("TidyRoom.Hints",1)==0)return;
            idleSeconds+=Time.deltaTime;
            if(idleSeconds<hintConfig.GetDelay(hintsUsed))return;
            idleSeconds=0;
            for(int index=pieces.Count-1;index>=0;index--)
            {
                var candidate=pieces[index];
                if(candidate.Removed||BasketFor(candidate.Type)<0||IsCovered(candidate))continue;
                var center=roomCamera.WorldToViewportPoint(candidate.View.transform.position);
                if(center.x<.04f||center.x>.96f||center.y<.05f||center.y>.68f)continue;
                PresentHint(candidate);hintsUsed++;break;
            }
        }
        void UpdateHand()
        {
            if(state.level!=1 || state.removed.Count!=0 || PlayerPrefs.GetInt("TidyRoom.Hints",1)==0)return;
            var target=pieces.FindLast(p=>BasketFor(p.Type)>=0);
            if(target==null)return;
            PresentHint(target);
        }
        void PresentHint(BoardPiece target)
        {
            ClearHint();highlighted=target;previousMaterial=target.View.sharedMaterial;
            if(!hintMaterial)
            {
                var shader=Resources.Load<Shader>("Effects/RoomItemHint");
                if(shader)hintMaterial=new Material(shader);
            }
            if(hintMaterial)target.View.sharedMaterial=hintMaterial;
            if(!hand)
            {
                var template=Resources.Load<GameObject>("Views/LevelTutorialView").transform.Find("TapHand");
                hand=Instantiate(template,content,false);hand.name="TutorialHand";
                hand.gameObject.AddComponent<RoomTutorialHand>();
            }
            hand.gameObject.SetActive(true);
            hand.GetComponent<RoomTutorialHand>().Touch(target.View.transform);
        }
        void CloseDialog()
        {
            HideCategoryTooltip();ClearFloatingMessage();
            storeReturnDialog=null;
            pendingAd=null;
            if(!modal)return;
            if(modal.name=="EnterNamePopUp" || modal.name=="ChangeNameDialog")EndNameEntry();
            modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;
            if(tutorial)tutorial.gameObject.SetActive(true);
        }
        public void ShowDialog(string name)
        {
            if(name=="LevelWinDialog"&&Commercial){Commercial.RoomWon();return;}
            if(IsFailure(name)&&Commercial)TidyCommercial.FacadeWithdraw.NotifyLuckyBoardUnplayable?.Invoke();
            touring=false;
            CloseDialog();
            var prefab=Resources.Load<GameObject>("Views/"+name);
            if(!prefab)throw new InvalidOperationException("Missing dialog "+name);
            modal=Instantiate(prefab).transform;modal.name=name;
            if(tutorial)tutorial.gameObject.SetActive(false);
            ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
            if(name=="LevelWinDialog")
            {
                if(state.lifeReserved)
                {
                    RestoreLives();
                    SetLifeAmount(state.lives+1);
                    state.lifeReserved=false;
                    Persist();
                }
                SetupWin();
            }
            if(name=="EnterNamePopUp" || name=="ChangeNameDialog")SetupNameEntry();
            if(name=="EditProfileDialog")SetupProfileEditing();
            if(name=="MoreLivesDialog")RefreshLifeDisplay();
            if(name=="TrayUnlockDialog" || name=="BasketUnlockDialog")SetupUnlockDialog();
            if(name=="ShopDialog")SetShop(modal.Find("Root"),"Header/CoinsButton");
            if(IsFailure(name))SetupFailure();
            if(name=="LevelQuitDialog"||name=="LevelRestartDialog")
            {
                bool infinite=HasInfiniteLives;
                var information=modal.GetComponentsInChildren<WorldLabel>(true);
                foreach(var label in information)
                    if(label.caption==RoomCatalog.Text("LOSE_LIFE_INFORMATION","你将失去："))
                        label.Set(RoomCatalog.Text(infinite?"ARE_YOU_SURE":"LOSE_LIFE_INFORMATION",infinite?"你确定吗？":"你将失去："));
                Active(modal,"Root/TextFrame/LoseWarningPanel/Root/LivesIcon/Infinite Icon",infinite);
                var heart=modal.Find("Root/TextFrame/LoseWarningPanel/Root/LivesIcon").GetComponent<SpriteRenderer>();
                heart.transform.SetParent(modal.Find("Root/TextFrame"),true);
                heart.maskInteraction=SpriteMaskInteraction.None;
                heart.sortingLayerName="Dialog";heart.sortingOrder=35;
                var infinity=heart.transform.Find("Infinite Icon").GetComponent<SpriteRenderer>();
                infinity.maskInteraction=SpriteMaskInteraction.None;infinity.sortingLayerName="Dialog";infinity.sortingOrder=36;
            }
            if(name=="LevelPauseDialog")
            {
                SyncSettings(modal);
                foreach(var t in modal.GetComponentsInChildren<WorldLabel>(true))
                    if(t.caption=="Paused")t.Set("已暂停");else if(t.caption=="Continue")t.Set("继续");else if(t.caption=="Quit")t.Set("退出");
            }
            RoomDialogPresentation.Attach(modal);
        }
        void ShowAdStatus() => ShowFloatingMessage(RoomCatalog.Text("AD_IS_NOT_READY","广告加载中，请重试"));
        void ShowRoomToast(string prefab)
        {
            if(toast)Destroy(toast.gameObject);
            if(transition!=null)StopCoroutine(transition);
            toast=Instantiate(Resources.Load<GameObject>("Views/"+prefab),hud.Find("ToastRoot"),false).transform;
            toast.localPosition=Vector3.up*CurrentToastOffset;
            if(modal)
            {
                toast.SetParent(modal,false);toast.localPosition=Vector3.zero;
                foreach(var renderer in toast.GetComponentsInChildren<Renderer>()){renderer.sortingLayerName="Dialog";renderer.sortingOrder+=1000;}
            }
            transition=StartCoroutine(ExpireToast());
        }
        IEnumerator ExpireToast()
        {
            yield return new WaitForSeconds(1.4f);
            if(toast)Destroy(toast.gameObject);
            toast=null;transition=null;
        }
        void TapDialog(Vector2 point)
        {
            string kind=modal.name;
            if(kind=="LevelWinDialog" && modal.TryGetComponent<RoomWinPresentation>(out var win) && !win.CanContinue)return;
            if(TapProfileDialog(point))return;
            if(TapUnlockDialog(point))return;
            if(kind=="EnterNamePopUp"&&TapNameEntry(point))return;
            
            var root=modal.Find("Root");if(!root)root=modal;
            if(kind=="ShopDialog" && TapShop(root,point))return;
            foreach(var t in root.GetComponentsInChildren<Transform>())
            {
                if(t.name=="Button"||(!t.name.EndsWith("Button") && t.name!="Close" && t.name!="PopUpButtonBig"))continue;
                if(!Hit(t,point))continue;
                string key=t.name;
                if((key=="CloseButton"||key=="PopUpButtonBig") && (kind=="PurchaseSuccessPopUp"||kind=="PurchaseCanceledPopUp"||
                    kind=="PurchaseRestoredPopUp"||kind=="NoNetworkDialog"))
                {
                    CloseStoreResult();
                    return;
                }
                if(kind=="MoreLivesDialog")
                {
                    if(key=="CloseButton"){CloseDialog();return;}
                    if(key=="WatchAdButton"){ShowRewardedAd(AdPlacement.LivesRewardedAd,RewardLife);return;}
                    if(key=="CoinsButton"){OpenFailureShop();return;}
                    if(key=="RefillButton")
                    {
                        RestoreLives();
                        if(state.lives>=MaxLives){RefreshLifeDisplay();return;}
                        if(state.coins<RefillLivesPrice){OpenFailureShop();return;}
                        state.coins-=RefillLivesPrice;
                        SetLifeAmount(MaxLives);Persist();
                        CloseDialog();RefreshLifeDisplay();return;
                    }
                }
                if(IsFailure(kind))
                {
                    if(key=="CloseButton")FinishLoss();
                    else if(key=="AdPlayOnButton")ShowRewardedAd(AdPlacement.EgoRewardedAd,()=>ContinueRound(false));
                    else if(key=="PlayOnButton")ContinueRound();
                    else if(key=="CoinsButton")OpenFailureShop();
                    return;
                }
                if(kind=="ShopDialog"&&key=="CloseButton"){CloseShop();return;}
                if(kind=="LevelLoseDialog" && (key=="CloseButton"||key=="TryAgainButton"))
                {
                    OpenAfterLoss(key=="CloseButton");
                    return;
                }
                if(key=="CloseButton"||key=="StayButton"){CloseDialog();return;}
                if(kind=="LevelPauseDialog")
                {
                    if(key=="ContinueButton"){CloseDialog();return;}
                    if(key=="QuitButton"){ShowDialog("LevelQuitDialog");return;}
                    foreach(var setting in new[]{"Music","Sound","Vibration","Hint"})
                    {
                        if(!key.Contains(setting))continue;
                        ToggleSetting(setting,modal);
                        return;
                    }
                }
                if(kind=="LevelWinDialog" && key=="DoubleRewardButton"){ShowRewardedAd(AdPlacement.DoubleCoinRewardedAd,()=>FinishLevel(2));return;}
                if(kind=="LevelWinDialog" && key.Contains("Continue")) {FinishLevel();return;}
                if(kind=="LevelQuitDialog"&&key=="QuitButton")
                {
                    FinishLoss();return;
                }
                if(kind=="LevelRestartDialog"){RecordLifeLoss();OpenAfterLoss(false);return;}
                if(kind.Contains("Unlock")){ShowAdStatus();return;}
            }
        }
        void ShowHome()
        {
            HideCategoryTooltip();ClearFloatingMessage();
            ClearFeedbackEffects();
            touring=false;
            CloseDialog();levelView.gameObject.SetActive(false);
            home=Instantiate(Resources.Load<GameObject>("Views/HomeScenePrefab")).transform;
            state.atHome=true;SetHomePage("HomePage");
            if(remoteConfigs!=null)ReevaluateRemoteConfigs();
            if(state.level==profileTutorialLevel&&!state.profileTutorialShown)ShowProfileGuide();
            ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
            PlayMusic("MainMenuMusic");Persist();
        }
    }
}
