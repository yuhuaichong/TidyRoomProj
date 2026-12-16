using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using TidyRoom;
using TidyCommercial.XrCode;
using UnityEngine;
using UnityEngine.Networking;

namespace TidyCommercial
{
    [DisallowMultipleComponent,DefaultExecutionOrder(-20)]
    public sealed partial class CommercialController:MonoBehaviour
    {
        public static CommercialController Current {get;private set;}
        public RoomGame Host {get;private set;}
        public CommercialStore Store {get;private set;}
        public CommercialRegion Region {get;private set;}
        public CommercialSettings Settings {get;private set;}
        public CommercialAds Ads {get;private set;}
        public int GameplayLevel=>Math.Max(1,Host.LevelNumber-Store.Get("startLevel",1)+1);
        public string Screen=>view?view.name:"";
        public bool BlocksInput=>view||gate||Ads?.Busy==true||Time.unscaledTime<inputReleaseUntil;
        public bool CanOpenPopup=>initialized&&!gate&&!view&&!Ads.Busy&&Host.CommercialPlayable&&Store.Get("pendingRoom",0)==0;
        public readonly List<CommercialEvent> Events=new List<CommercialEvent>();
        public event Action<CommercialEvent> Analytics;
        CommercialCatalog catalog;
        WithdrawModule module;
        bool initialized,gate,paused,startupReleased,openAttempted;
        Coroutine levelGate;
        int lifecycle;
        UnityWebRequest configRequest,settlementRequest;
        Coroutine settlementCheck;
        Coroutine loginConfig;
        readonly ConcurrentQueue<Action> callbacks=new ConcurrentQueue<Action>();
        public void Initialize(RoomGame host)
        {
            if(initialized)return;
            if(Current&&Current!=this)Current.Shutdown();
            Host=host;Current=this;
            Settings=JsonUtility.FromJson<CommercialSettings>(Resources.Load<TextAsset>("Commercial/Settings").text)??new CommercialSettings();
            if(!ValidEndpoint(Settings.backendUrl))Settings.backendUrl="";
            catalog=Resources.Load<CommercialCatalog>("Commercial/Catalog");
            if(!catalog)throw new InvalidOperationException("Commercial/Catalog is missing. Run Tidy Room/Commercialization/Build Catalog.");
            Store=new CommercialStore(host.Progress.commercialState,host.CommitCommercialState);
            if(Store.Get("startLevel",0)==0)Store.Set("startLevel",host.LevelNumber);
            Region=new CommercialRegion(catalog,Settings);
            CommercialConfig.ResetDefaults();GameDefines.DiffVal=Store.Get("effectiveDiffVal",GameDefines.DiffVal);ConfigModule.Instance.Load();
            module=new WithdrawModule();module.Load();
            Ads=new CommercialAds(this);
            CreateUi();initialized=true;
            CommercialCopy.UiState.SettlementOpen=false;CommercialCopy.UiState.StatusOpen=false;
            CommercialCopy.UiState.BonusOpen=false;CommercialCopy.UiState.LuckyRewardOpen=false;CommercialCopy.UiState.LuckyChestOpen=false;
            ApplyConfig(Resources.Load<TextAsset>("Commercial/Settings").text);
            if(host.RemoteConfigs.TryGet<string>("Commercialization",out var config))ApplyConfig(config);
            startupReleased=string.IsNullOrWhiteSpace(Settings.backendUrl);
            if(!startupReleased)loginConfig=StartCoroutine(LoginConfig());
            Record("initialized",Region.Country);
        }
        void Update()
        {
            while(callbacks.TryDequeue(out var callback))if(initialized)callback();
            if(!initialized||paused||!Host||!Host.Ready)return;
            module.Tick();TickUi();
        }
        public void Post(Action action){if(initialized)callbacks.Enqueue(action);}
        public void Delay(float seconds,Action action)
        {
            if(this&&isActiveAndEnabled)StartCoroutine(Delayed(seconds,action,lifecycle));
        }
        IEnumerator Delayed(float seconds,Action action,int generation)
        {yield return new WaitForSecondsRealtime(seconds);if(initialized&&generation==lifecycle)action?.Invoke();}
        public void Record(string name,string detail="")
        {
            var value=new CommercialEvent{name=name,detail=detail,time=DateTime.UtcNow.ToString("O"),gameplay=Host?.Progress?.level??0,
                logical=Host?.Progress==null?0:ProgressGoalConfig.Map(Host.Progress.level).LogicalSn,balance=Store?.Get("wallet",0d)??0};
            if(Events.Count>=Math.Max(20,Settings?.analyticsCapacity??200))Events.RemoveAt(0);
            Events.Add(value);Analytics?.Invoke(value);
        }
        public void EnterLevel()
        {
            if(!initialized)return;
            if(levelGate!=null)StopCoroutine(levelGate);
            levelGate=StartCoroutine(EnterRoutine());
        }
        IEnumerator EnterRoutine()
        {
            gate=true;RefreshHud();
            yield return new WaitUntil(()=>Host.Ready&&startupReleased);
            if(!openAttempted)
            {
                openAttempted=true;
                if(GameDefines.OpenScreenAd){yield return new WaitForSecondsRealtime(GameDefines.OpenScreenTime);bool done=false;Ads.AppOpen(()=>done=true);yield return new WaitUntil(()=>done);}
            }
            if(Store.Get("pendingRoom",0)>0){OpenSettlement();gate=false;yield break;}
            if(Store.Get("pendingChestType",-1)>=0)
            {ResumeChest();yield return new WaitUntil(()=>!view&&!Ads.Busy);}
            if(FacadeWithdraw.NeedMoneyBonus()){OpenBonus();yield return new WaitUntil(()=>!view);}
            if(FacadeWithdraw.ConsumeEarningTips()){OpenEarning();yield return new WaitUntil(()=>!view);}
            ShowBanner(FacadeWithdraw.GetTipInfo());yield return new WaitForSecondsRealtime(1.2f);HideBanner();
            gate=false;FacadeWithdraw.OnEnterLuckyLevel();Ads.EnterLevel();RefreshHud();
            Record("level_ready");Delay(.25f,()=>FacadeWithdraw.TryNotifyPendingStageGuides?.Invoke());levelGate=null;
        }
        public void PlayerAction(){if(initialized)FacadeWithdraw.OnPlayerAction?.Invoke();}
        public void ResumeAfterContinuation(){if(!initialized)return;FacadeWithdraw.OnEnterLuckyLevel?.Invoke();FacadeWithdraw.OnPlayerAction?.Invoke();}
        public void Collected(bool last)
        {
            if(!initialized)return;
            using(Store.Transaction())
            {Store.Set("collections",Store.Get("collections",0)+1);FacadePlayer.AddMoney(FacadeWithdraw.GetArrowEscapeReward());FacadeWithdraw.OnElimination?.Invoke(false);}
            Record("collection");RewardFeedback();
            if(!last)Delay(.55f,()=>FacadeWithdraw.TryNotifyPendingStageGuides?.Invoke());
        }
        public void RoomWon()
        {
            if(!initialized)return;
            int number=Host.LevelNumber;
            FacadeWithdraw.NotifyLuckyBoardUnplayable();
            if(Store.Get("wonThrough",0)>=number){Host.AdvanceCommercialRoom();return;}
            if(Store.Get("pendingRoom",0)==number){OpenSettlement();return;}
            bool logical;
            using(Store.Transaction())
            {
                Store.Set("pendingRoom",number);
                logical=FacadeWithdraw.OnGameplayLevelCleared(GameplayLevel);
                Store.Set("pendingProgressGain",FacadeWithdraw.ConsumeLastProgressGain());
                Store.Set("pendingReward",logical?FacadeWithdraw.GetLevelSuccessReward():0f);
                Store.Set("pendingOriginalCoins",Host.CommercialWinCoins);Store.Save();
            }
            Record("room_won",logical?"logical_complete":"sublevel_complete");
            if(logical)OpenSettlement();else CompleteRoom(0);
            if(settlementCheck==null&&FacadeWithdraw.GetLogicalLevel()>=7&&!string.IsNullOrEmpty(Settings.backendUrl))settlementCheck=StartCoroutine(CheckConnectivity());
        }
        void CompleteRoom(double amount)
        {
            int number=Store.Get("pendingRoom",0);if(number<=0||Store.Get("wonThrough",0)>=number)return;
            using(Store.Transaction())
            {
                FacadePlayer.AddMoney(amount);Host.CreditCommercialWin(Store.Get("pendingOriginalCoins",Host.CommercialWinCoins));
                Store.Set("wonThrough",number);Store.Set("pendingRoom",0);Store.Set("pendingReward",0f);Store.Save();
            }
            CloseView(false);CommercialCopy.UiState.SettlementOpen=false;
            Record("settlement_claim",amount.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture));
            Host.AdvanceCommercialRoom();
        }
        public bool ApplyConfig(string payload)
        {
            try
            {
                var config=CommercialConfig.Parse(payload);var stage=FacadeWithdraw.GetWStatu();
                bool changed=config.Apply(stage==WStatu.Progress||stage==WStatu.Duration);
                if(config.AFJustState.HasValue)GameDefines.AFJustState=config.AFJustState.Value;
                Store.Set("effectiveDiffVal",GameDefines.DiffVal);Store.Save();
                if(changed)FacadeWithdraw.OnLuckyConfigChanged?.Invoke();
                Record("config_applied",GameDefines.Version_A);return true;
            }
            catch(FormatException){Record("config_invalid");return false;}
        }
        IEnumerator LoginConfig()
        {
            int attempt=0;float[] delays={2,4,8,16,32,64};
            while(initialized)
            {
                using(var request=ConfigRequest())
                {
                    configRequest=request;request.timeout=Math.Max(1,Settings.networkTimeoutSeconds);
                    yield return request.SendWebRequest();
                    if(!initialized)yield break;
                    startupReleased=true;
                    if(request.result==UnityWebRequest.Result.Success){ApplyConfig(request.downloadHandler.text);configRequest=null;yield break;}
                }
                configRequest=null;Record("config_retry",attempt.ToString());
                yield return new WaitForSecondsRealtime(delays[Math.Min(attempt++,delays.Length-1)]);
            }
        }
        IEnumerator CheckConnectivity()
        {
            int attempt=0;float[] delays={2,4,8,16,32};
            while(initialized)
            {
                using(var request=ConfigRequest())
                {
                    settlementRequest=request;request.timeout=Math.Max(1,Settings.networkTimeoutSeconds);yield return request.SendWebRequest();
                    if(!initialized)yield break;
                    if(request.result==UnityWebRequest.Result.Success){SetNetworkWarning(false);settlementRequest=null;settlementCheck=null;yield break;}
                }
                settlementRequest=null;if(attempt>=delays.Length)SetNetworkWarning(true);
                yield return new WaitForSecondsRealtime(attempt<delays.Length?delays[attempt++]:3);
            }
        }
        UnityWebRequest ConfigRequest()
        {
            var request=new UnityWebRequest(Settings.backendUrl,UnityWebRequest.kHttpVerbGET);
            request.downloadHandler=new DownloadHandlerBuffer();request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
            request.SetRequestHeader("Content-Type","application/json");return request;
        }
        public void RefreshRemoteConfig()
        {
            if(string.IsNullOrWhiteSpace(Settings.backendUrl)||!ValidEndpoint(Settings.backendUrl)){Record("config_invalid_endpoint");return;}
            configRequest?.Abort();if(loginConfig!=null)StopCoroutine(loginConfig);loginConfig=StartCoroutine(LoginConfig());
        }
        static bool ValidEndpoint(string url)=>string.IsNullOrWhiteSpace(url)||Uri.TryCreate(url,UriKind.Absolute,out var parsed)&&(parsed.Scheme=="https"||parsed.Scheme=="http");
        void OnApplicationPause(bool value){paused=value;if(value&&initialized)Store.Save();}
        public void Shutdown()
        {
            if(!initialized)return;
            Store.Save();lifecycle++;initialized=false;configRequest?.Abort();settlementRequest?.Abort();
            Ads.Dispose();StopAllCoroutines();module.Dispose();DestroyUi();
            if(Current==this)Current=null;
        }
        void OnDestroy()=>Shutdown();
    }
}
