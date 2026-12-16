using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TidyCommercial;
using TidyRoom;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static partial class CommercialIntegrationVerification
{
    static ManualProvider manual;
    static HttpFixture http;
    static LifecycleProvider lifecycleProvider;
    static int beforeCount;
    static void TouchNative(string rootName,string buttonName)
    {
        var root=GameObject.Find(rootName);var button=root.GetComponentsInChildren<Transform>().First(t=>t.name==buttonName);
        game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
    }
    static float ShownReward()
    {
        var text=GameObject.Find(C.Screen).transform.Find("Plane/RewardRoot/Reward/MoneyCount").GetComponent<Text>().text;
        return float.Parse(text.Replace(C.Region.Symbol,"").Replace(",",""),System.Globalization.CultureInfo.InvariantCulture)/C.Region.Rate;
    }
    static void AtThreshold()
    {
        var count=typeof(CommercialAds).GetField("onlyCount",Private);count.SetValue(C.Ads,Math.Max(0,C.Ads.Threshold-1));
    }
    static void TickAdvanced()
    {
        switch(step)
        {
            case 29:
                if(C.Screen!=""){HandleIncidentalPopup();return;}
                manual=new ManualProvider();game.CommercialAdsProvider=manual;
                C.OpenLuckyReward();before=FacadePlayer.GetMoney();expected=Math.Max(.01,ShownReward()/10d);
                AtThreshold();manual.Mode=0;Click("Plane/OnlyText/OnlyBtn");Go(30,.2);break;
            case 30:
                Require(C.Ads.Busy&&C.Screen=="UILuckyReward"&&FacadePlayer.GetMoney()==before,"Rewarded close without earned signal keeps real Only UI locked during the one-second late-reward window.");
                Go(31,1.1);break;
            case 31:
                Require(!C.Ads.Busy&&C.Screen!="UILuckyReward"&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Closed-without-reward grants only the small reward and releases the actual UI.");
                C.OpenLuckyReward();before=FacadePlayer.GetMoney();expected=ShownReward();AtThreshold();manual.Mode=1;
                Click("Plane/OnlyText/OnlyBtn");Go(32,.35);break;
            case 32:
                Require(!C.Ads.Busy&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Late earned reward before timeout grants the full Only amount once despite duplicate SDK signals.");
                C.OpenLuckyReward();before=FacadePlayer.GetMoney();expected=ShownReward();manual.Mode=2;
                Click("Plane/AdBtn");Go(33,1.1);break;
            case 33:
                Require(C.Ads.Busy&&C.Screen=="UILuckyReward"&&FacadePlayer.GetMoney()==before,"An old close timer cannot settle the subsequent real ad request.");
                manual.Emit(CommercialAdSignal.Failed);manual.Emit(CommercialAdSignal.Rewarded);Go(34,.3);break;
            case 34:
                Require(!C.Ads.Busy&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Terminal failure and stale subsequent reward signal settle the active Claim UI only once.");
                if(C.Screen!="")return;
                OpenBalance();FacadeWithdraw.SetWStatu(WStatu.Duration);C.ApplyConfig("{\"ext\":{\"DiffVal\":\"99.5\"}}");
                Require(Math.Abs(GameDefines.DiffVal-99.5f)<.001,"Valid early-stage configuration reaches the running controller.");
                FacadeWithdraw.PrepareOpenWithdrawStatus();Recreate();Go(35,2);break;
            case 35:
                Require(C.Screen=="UILuckyUser"&&Math.Abs(GameDefines.DiffVal-99.5f)<.001,"Effective DiffVal survives a real reload while amount-stage bonus remains unclaimed.");
                Click("Plane/ClaimBtn");Go(36,1.7);break;
            case 36:
                FacadeWithdraw.SetWStatu(WStatu.CheckIn);
                if(C.Screen!="")return;
                OpenBalance();http=new HttpFixture();C.Settings.backendUrl=http.Url;C.Settings.networkTimeoutSeconds=2;C.RefreshRemoteConfig();Go(37,3);break;
            case 37:
                if(http.Requests<2){if(UnityEditor.EditorApplication.timeSinceStartup-stageStarted>15)throw new TimeoutException("Local config retry did not occur.");return;}
                Require(http.Requests>=2&&http.LastBody=="{}","Actual UnityWebRequest retries a local HTTP failure and sends the documented JSON GET body.");
                Require(GameDefines.ClockTimeArr[0]==12&&Math.Abs(GameDefines.DiffVal-99.5f)<.001,"Successful live config applies lucky timing while the amount/check-in DiffVal lock remains effective.");
                Require(C.Events.Any(e=>e.name=="config_retry"),"The real request lifecycle records default/retry behavior.");
                http.Dispose();http=null;C.Settings.backendUrl="";C.CloseView(false);Go(38,.4);break;
            case 38:
                if(!game.CommercialPlayable||C.BlocksInput)return;
                using(C.Store.Transaction()){C.Store.Set("hintTokens",1);C.Store.Set("fillTokens",1);C.Store.Save();}
                C.RefreshHud();beforeCount=game.RemovedCount;
                var hint=GameObject.Find("Commercial Boosts").transform.Find("Hint").gameObject;
                ExecuteEvents.Execute(hint,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
                Require(C.Store.Get("hintTokens",0)==0&&game.RemovedCount==beforeCount,"Hint inventory consumes once and drives the native hint presentation without collecting an item.");
                var fill=GameObject.Find("Commercial Boosts").transform.Find("Fill").gameObject;
                ExecuteEvents.Execute(fill,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
                Require(C.Store.Get("fillTokens",0)==0&&game.RemovedCount>beforeCount,"Migrated grid/fill reward drives native basket filling and real item collection.");
                Go(39,2.5);break;
            case 39:
                if(C.Screen!=""){HandleIncidentalPopup();return;}
                if(!game.CommercialPlayable)return;
                manual=new ManualProvider{Mode=3};game.CommercialAdsProvider=manual;
                before=game.Progress.coins;beforeCount=game.Progress.adContinuesUsed;
                game.Progress.seconds=0;game.Progress.started=true;game.enableLevelTimer=true;Go(40,.3);break;
            case 40:
                Require(game.Dialog=="LevelTimeOutFailDialog","The real gameplay timer opens the original native failure page under commercial mode.");
                C.RefreshHud();Require(!GameObject.Find("Commercial HUD")&&!GameObject.Find("Commercial Boosts"),"Native failure UI hides commercial HUD and boosters, avoiding overlap with its coin and continuation controls.");
                Capture("15-native-failure-with-commercial-hud");TouchNative("LevelTimeOutFailDialog","AdPlayOnButton");Go(41,.35);break;
            case 41:
                Require(game.Dialog=="LevelTimeOutFailDialog"&&game.Progress.seconds==0&&game.Progress.coins==before&&game.Progress.adContinuesUsed==beforeCount,"Failed native continuation ad preserves the failure dialog, coins and unearned benefit.");
                manual.Mode=4;TouchNative("LevelTimeOutFailDialog","AdPlayOnButton");Go(42,.4);break;
            case 42:
                Require(game.Dialog==""&&game.Progress.seconds>20&&game.Progress.coins==before&&game.Progress.adContinuesUsed==beforeCount+1,"Successful native continuation uses the new ad policy and grants the native time benefit exactly once.");
                game.enableLevelTimer=false;
                var module=typeof(CommercialController).GetField("module",Private).GetValue(C);
                Require(!(bool)module.GetType().GetField("luckyBoardUnplayable",Private).GetValue(module),"Native continuation releases commercial board-unplayable state rather than permanently stopping lucky rewards.");
                var pause=game.levelView.Find("UI/Top/PauseButton");game.Tap(game.roomCamera.WorldToScreenPoint(pause.position));Go(43,.35);break;
            case 43:
                Require(game.Dialog=="LevelPauseDialog","Repositioned native pause remains clickable beside the commercial HUD.");Capture("16-native-pause");
                TouchNative("LevelPauseDialog","ContinueButton");Go(44,.25);break;
            case 44:
                Require(game.Dialog=="","Native pause Continue returns to the actual board.");
                var rows=CommercialRegion.Rows("UIStrings");
                Require(rows.Count==15&&rows.All(row=>row.Children<JProperty>().Where(p=>p.Name!="Id").Count()==14&&row.Children<JProperty>().All(p=>!string.IsNullOrEmpty(p.Value.ToString()))),"All 15 added commercial UI strings retain all 14 source-compatible language/test columns.");
                var original=C.Region;var catalog=(CommercialCatalog)typeof(CommercialController).GetField("catalog",Private).GetValue(C);
                var german=new CommercialRegion(catalog,new CommercialSettings{languageOverride="German"});
                typeof(CommercialController).GetProperty("Region").SetValue(C,german);
                OpenBalance();Capture("17-live-german-withdraw");
                Require(GameObject.Find(C.Screen).GetComponentsInChildren<Text>().Any(text=>text.text.Contains("Guthaben")||text.text.Contains("Auszahlen")),"The actual bound withdrawal screen renders the added German UI copy.");
                C.CloseView(false);typeof(CommercialController).GetProperty("Region").SetValue(C,original);C.RefreshHud();Go(45,.3);break;
            case 45:
                Require(PlayerPrefs.GetString(UnityEditor.SessionState.GetString(Session+".OriginalSlot",""),"")==originalMainSave,"Advanced SDK, locale and real-network cases preserve the original main save.");
                lifecycleProvider=new LifecycleProvider();game.CommercialAdsProvider=lifecycleProvider;
                C.ApplyConfig("{\"ext\":{\"OpenScreenAd\":true,\"ActiveAdWeightArr\":\"0,0,0,0\"}}");
                typeof(CommercialController).GetField("openAttempted",Private).SetValue(C,false);C.EnterLevel();Go(46,2.3);break;
            case 46:
                Require(lifecycleProvider.OpenCount==1&&C.Ads.Busy&&C.BlocksInput,"Configured app-open waits at the real entry gate and prevents board interaction.");
                lifecycleProvider.CloseOpen();Go(47,1.5);break;
            case 47:
                Require(!C.Ads.Busy&&!C.BlocksInput,"Closing app-open completes the actual banner/entry sequence.");
                C.EnterLevel();Go(48,1.5);break;
            case 48:
                Require(lifecycleProvider.OpenCount==1&&!C.BlocksInput,"Subsequent room entry does not repeat app-open within the same controller session.");
                C.OpenLuckyReward();before=FacadePlayer.GetMoney();expected=ShownReward();Click("Plane/AdBtn");Go(49,.3);break;
            case 49:
                Require(lifecycleProvider.InterstitialCount==1&&!C.Ads.Busy&&Math.Abs(FacadePlayer.GetMoney()-before-expected)<.002,"Actual weighted interstitial closure grants the full Claim amount without inventing an earned-reward signal.");
                Require(errors.Count==0,"Expanded actual-gameplay/UI/service run has zero captured Unity errors.");
                Finish(true);break;
        }
    }
    sealed class LifecycleProvider:ICommercialAdProvider
    {
        public int OpenCount,InterstitialCount;
        Action<CommercialAdSignal> open;
        public bool IsReady(CommercialAdKind kind,string placement)=>kind!=CommercialAdKind.Rewarded;
        public void Show(CommercialAdKind kind,string id,string placement,Action<CommercialAdSignal> signal)
        {
            signal(CommercialAdSignal.Displayed);
            if(kind==CommercialAdKind.AppOpen){OpenCount++;open=signal;}
            else {InterstitialCount++;signal(CommercialAdSignal.Closed);}
        }
        public void CloseOpen()=>open(CommercialAdSignal.Closed);
    }
    sealed class ManualProvider:ICommercialAdProvider
    {
        public int Mode;
        Action<CommercialAdSignal> callback;
        public bool IsReady(CommercialAdKind kind,string placement)=>kind==CommercialAdKind.Rewarded;
        public void Show(CommercialAdKind kind,string id,string placement,Action<CommercialAdSignal> signal)
        {
            callback=signal;signal(CommercialAdSignal.Displayed);
            if(Mode==0)signal(CommercialAdSignal.Closed);
            if(Mode==1){signal(CommercialAdSignal.Closed);C.Delay(.15f,()=>{signal(CommercialAdSignal.Rewarded);signal(CommercialAdSignal.Rewarded);});}
            if(Mode==3)signal(CommercialAdSignal.Failed);
            if(Mode==4){signal(CommercialAdSignal.Rewarded);signal(CommercialAdSignal.Rewarded);signal(CommercialAdSignal.Closed);}
        }
        public void Emit(CommercialAdSignal signal)=>callback?.Invoke(signal);
    }
    sealed class HttpFixture:IDisposable
    {
        readonly TcpListener listener;
        volatile bool disposed;
        int requests;
        public string LastBody="";
        public int Requests=>Volatile.Read(ref requests);
        public string Url {get;}
        public HttpFixture()
        {
            listener=new TcpListener(IPAddress.Loopback,0);listener.Start();Url="http://127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port+"/commercial";
            Task.Run(Serve);
        }
        async Task Serve()
        {
            while(!disposed)
            {
                try
                {
                    using(var client=await listener.AcceptTcpClientAsync())
                    using(var stream=client.GetStream())
                    using(var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true))
                    {
                        await reader.ReadLineAsync();string line;int length=0;
                        while(!string.IsNullOrEmpty(line=await reader.ReadLineAsync()))if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))int.TryParse(line.Substring(15).Trim(),out length);
                        var body=new char[length];int read=0;while(read<length){int n=await reader.ReadAsync(body,read,length-read);if(n==0)break;read+=n;}
                        LastBody=new string(body);int number=Interlocked.Increment(ref requests);
                        string content=number==1?"retry":"{\"ext\":{\"DiffVal\":\"777\",\"ClockTimeArr\":\"12,12,12,12,12\"}}";
                        byte[] data=Encoding.UTF8.GetBytes(content);string header="HTTP/1.1 "+(number==1?"503 Service Unavailable":"200 OK")+"\r\nContent-Type: application/json\r\nContent-Length: "+data.Length+"\r\nConnection: close\r\n\r\n";
                        byte[] headers=Encoding.ASCII.GetBytes(header);await stream.WriteAsync(headers,0,headers.Length);await stream.WriteAsync(data,0,data.Length);
                    }
                }
                catch(Exception) when(disposed){return;}
            }
        }
        public void Dispose(){disposed=true;listener.Stop();}
    }
}
