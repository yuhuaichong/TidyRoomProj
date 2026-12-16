#if UNITY_EDITOR
namespace ArrowCommercialProbe {
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using XrCode;

[InitializeOnLoad] public static class ProbeRunner {
    static readonly string Request=Path.GetFullPath("Temp/ArrowCommercialProbe.request");
    static readonly string Report=@"E:\_商业化\进度商业化版本-箭头Codex\验证\Unity源代码行为验证.md";
    static readonly List<string> Checks=new List<string>();
    static WithdrawModule mod;
    static ProbeRunner(){EditorApplication.update+=Poll;}
    static void Poll(){if(!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists(Request)){
        File.Delete(Request);Run();}}
    static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);Checks.Add("- PASS "+text);}
    static void Equal(float a,float b,string text)=>Check(Math.Abs(a-b)<0.0002f,text+" ("+a+" / "+b+")");
    static FieldInfo Field(string name)=>typeof(WithdrawModule).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic);
    static void Set(string name,object value)=>Field(name).SetValue(mod,value);
    static T Get<T>(string name)=>(T)Field(name).GetValue(mod);
    static object Call(string name,params object[] args)=>typeof(WithdrawModule).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(mod,args);
    static void Reset(bool clear=true){
        mod?.Dispose(); if(clear)SPlayerPrefs.Data.Clear();
        CommercialConfig.ResetDefaults();FacadePlayer.Money=0;FacadePlayer.Level=1;
        CommercialCopy.UiState.SettlementOpen=false;CommercialCopy.UiState.StatusOpen=false;
        CommercialCopy.UiState.BonusOpen=false;CommercialCopy.UiState.LuckyRewardOpen=false;CommercialCopy.UiState.LuckyChestOpen=false;
        UIManager.Instance.PopupOpen=false;UIManager.Instance.Opened.Clear();STimerManager.Instance.Pending.Clear();
        FacadeGuide.ShowStageFinger=()=>{};FacadeGuide.GetIfTutorial=()=>false;
        mod=new WithdrawModule();mod.Load();
    }
    [MenuItem("Tidy Room/Commercialization/Verify Arrow Source")]
    public static void Run(){
        Checks.Clear();var random=UnityEngine.Random.state;
        try{
            string dataRoot="Assets/Editor/ArrowCommercialProbe/";
            var money=JObject.Parse(File.ReadAllText(dataRoot+"MoneyInterval.json"))["rows"];
            ConfigModule.Instance.Tables.TBMoneyInterval.DataList=money.ToObject<List<cfg.ConfMoneyInterval>>();
            var language=JObject.Parse(File.ReadAllText(dataRoot+"Language.json"))["rows"].ToDictionary(x=>(string)x["Id"],x=>(string)x["English"]);
            FacadeLanguage.GetText=id=>language.TryGetValue(id,out var text)?text:"";
            Check(ConfigModule.Instance.Tables.TBMoneyInterval.DataList.Count==19,"Actual runtime MoneyInterval loads 19 tiers.");
            Check(Enumerable.Range(1,24).Select(i=>ProgressGoalConfig.CumulativeUnits(i)-ProgressGoalConfig.CumulativeUnits(i-1)).Sum()==10000,"24 logical goals total exactly 10,000 units.");
            Check(ProgressGoalConfig.Map(18).LogicalSn==18&&ProgressGoalConfig.Map(18).SubIndex==0&&ProgressGoalConfig.Map(19).SubIndex==1,"Gameplay 18 and 19 form logical level 18.");
            Check(ProgressGoalConfig.Map(34).LogicalSn==24&&ProgressGoalConfig.Map(35).LogicalSn==25&&ProgressGoalConfig.Map(35).ProgressUnits==0,"Gameplay 34 ends goal 24; gameplay 35 starts zero-progress goal 25.");
            Reset();Check(FacadeWithdraw.GetWStatu()==WStatu.Progress&&!FacadeWithdraw.GetCanWithdraw(),"New state begins Progress and never enables real payout.");
            for(int i=1;i<=33;i++)FacadeWithdraw.OnGameplayLevelCleared(i);
            Equal(FacadeWithdraw.GetProgress(),0.9999f,"First 33 gameplay clears yield 99.99%.");
            Check(!FacadeWithdraw.IsStageGoalReached(),"99.99% does not complete the stage.");
            FacadeWithdraw.OnGameplayLevelCleared(34);
            Equal(FacadeWithdraw.GetProgress(),1,"Gameplay 34 completes 100%.");
            Check(FacadeWithdraw.GetWStatu()==WStatu.Progress,"Completing progress does not change stage.");
            FacadeWithdraw.OnGameplayLevelCleared(34);Equal(FacadeWithdraw.ConsumeLastProgressGain(),0,"Repeated latest logical clear grants no progress twice.");
            FacadeWithdraw.PrepareOpenWithdrawStatus();
            Check(FacadeWithdraw.GetStatusDisplayStatu()==WStatu.Progress&&FacadeWithdraw.GetWStatu()==WStatu.Duration,"Status entry captures Progress while advancing to Duration.");
            FacadeWithdraw.AddDurationMinutes(19);Check(!FacadeWithdraw.IsStageGoalReached(),"19 game minutes remain incomplete.");
            FacadeWithdraw.AddDurationMinutes(1);Check(FacadeWithdraw.IsStageGoalReached()&&FacadeWithdraw.GetWStatu()==WStatu.Duration,"20 game minutes complete without automatic transition.");
            FacadePlayer.Money=800;FacadeWithdraw.PrepareOpenWithdrawStatus();
            Check(FacadeWithdraw.GetStatusDisplayStatu()==WStatu.Duration&&FacadeWithdraw.GetWStatu()==WStatu.TargetW&&FacadeWithdraw.NeedMoneyBonus(),"Duration status opens TargetW with pending bonus.");
            Equal(FacadeWithdraw.GetWTarget(),1000,"Exact 200 remainder uses next thousand.");
            Equal(FacadeWithdraw.CalcMoneyBonus(),31.2f,"Bonus at balance 800 is 1,000-168.8-800.");
            Check(FacadePlayer.Money==800,"Calculating/showing bonus does not credit money.");
            FacadePlayer.Money=800.01;Equal(FacadeWithdraw.SetWTarget(),2000,"Remainder below 200 uses the second next thousand.");
            FacadeWithdraw.MarkMoneyBonusClaimed();Check(!FacadeWithdraw.NeedMoneyBonus(),"Claim marker clears bonus resumption gate.");
            FacadeWithdraw.SetPayType(EPayType.PayPal);FacadeWithdraw.SetNameAndWEmailOrPhone("test","");
            Check(FacadeWithdraw.HasAccount(),"Source account predicate accepts selected channel plus name OR address.");
            FacadePlayer.Money=1999.999;Check(FacadeWithdraw.IsStageGoalReached(),"Target compares rounded display values, accepting 1999.999 for 2000.");
            FacadeWithdraw.PrepareOpenWithdrawStatus();
            Check(FacadeWithdraw.GetWStatu()==WStatu.CheckIn&&FacadeWithdraw.GetStatusDisplayStatu()==WStatu.TargetW,"Amount status advances to CheckIn and retains prior display stage.");
            for(int i=35;i<45;i++)FacadeWithdraw.OnGameplayLevelCleared(i);
            Check(Get<int>("wCurCheckIn")==2,"Observed source behavior: 10 same-day clears credit two check-in days (no daily cap).");
            Set("wCurCheckInLevel",3);Set("checkInDate",DateTime.Now.AddDays(-1).ToString("yyyyMMdd"));Call("KeepCheckInAcrossMidnight");
            Check(Get<int>("wCurCheckInLevel")==3,"Online midnight carries an incomplete day count.");
            SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel,3);SPlayerPrefs.SetString(PlayerPrefDefines.checkInDate,DateTime.Now.AddDays(-1).ToString("yyyyMMdd"));
            Reset(false);Check(Get<int>("wCurCheckInLevel")==0,"Reload after date change clears incomplete day count.");
            Set("wCurCheckIn",7);FacadePlayer.Money=2100;FacadeWithdraw.PrepareOpenWithdrawStatus();
            Check(FacadeWithdraw.GetWStatu()==WStatu.CheckIn&&FacadePlayer.Money==2100&&!FacadeWithdraw.GetCanWithdraw(),"Seven-day status retains stage and balance, with no payout.");
            FacadeWithdraw.PrepareOpenWithdrawStatus();Check(FacadeWithdraw.GetWStatu()==WStatu.CheckIn,"Completed CheckIn status can be reopened.");
            FacadeWithdraw.SetWStatu(WStatu.Finish);Check(FacadeWithdraw.GetWStatu()==WStatu.CheckIn,"Deprecated Finish is coerced to CheckIn.");
            Reset();FacadePlayer.Level=18;Check(!FacadeWithdraw.OnGameplayLevelCleared(18),"Intermediate sublevel suppresses logical settlement.");
            Check(FacadeWithdraw.OnGameplayLevelCleared(19),"Last sublevel permits logical settlement.");
            Check(GameDefines.LuckMoment_Count_Max==55,"Current code uses 55 regular chest eliminations, not historical 35.");
            FacadePlayer.Level=3;for(int i=0;i<7;i++)FacadeWithdraw.OnElimination(false);
            FacadeWithdraw.TryNotifyPendingStageGuides();Check(UIManager.Instance.Opened.Last()=="UILuckySpin","Logical 3 first chest opens after seven eliminations.");
            Check(!SPlayerPrefs.GetBool(PlayerPrefDefines.hasShownFirstLuckMoment),"Opening first chest does not consume first-spin marker.");
            Reset();FacadePlayer.Level=4;FacadeWithdraw.OnEnterLuckyLevel();Set("luckyDue",true);Set("luckyEatCount",7);Set("chestEatCount",7);
            FacadeWithdraw.TryNotifyPendingStageGuides();Check(UIManager.Instance.Opened.SequenceEqual(new[]{"UILuckyReward"}),"Simultaneous reward and chest prioritize lucky reward.");
            FacadeWithdraw.OnLuckyRewardClosed();STimerManager.Instance.Flush();Check(UIManager.Instance.Opened.Last()=="UILuckySpin","Pending chest opens after lucky reward closes.");
            Reset();FacadePlayer.Level=4;FacadeWithdraw.OnEnterLuckyLevel();Set("luckyElapsed",25f);Call("SetNewLuckyTimer",true);
            Equal(Get<float>("luckyElapsed"),20f,"New-level countdown protects ten seconds remaining.");
            Set("luckyDue",true);Set("luckyElapsed",30f);Call("SetNewLuckyTimer",true);
            Check(Get<bool>("luckyDue")&&Get<float>("luckyElapsed")==30,"Already-due countdown is not restarted.");
            Reset();FacadePlayer.Level=1;Check(FacadeWithdraw.ConsumeEarningTips(),"Early login offers earning panel.");
            FacadeWithdraw.MarkEarningTipsShown();Check(!FacadeWithdraw.ConsumeEarningTips(),"Earning panel displays once per session.");
            Reset();FacadePlayer.Level=3;Check(!FacadeWithdraw.ConsumeEarningTips(),"Logical 3 skips earning panel.");
            Reset();for(int i=0;i<150;i++){
                float v=FacadeWithdraw.GetArrowEscapeReward();CheckRange(v,.05f,.2f,"Progress elimination");
                v=FacadeWithdraw.GetLuckyReward();CheckRange(v,15,38,"Progress lucky reward");
            }
            Check(true,"150 random samples per source remain inside Progress elimination and reward ranges.");
            FacadeWithdraw.SetWStatu(WStatu.Duration);for(int i=0;i<150;i++)CheckRange(FacadeWithdraw.GetArrowEscapeReward(),.01f,.13f,"Duration elimination");
            Check(true,"150 Duration elimination samples remain inside 0.01..0.13.");
            FacadeWithdraw.SetWStatu(WStatu.TargetW);FacadePlayer.Money=0;Set("wTarget",270f);
            Equal(FacadeWithdraw.GetChestReward(false),6,"Shared boundary gap 270 chooses higher tier, chest 6.");
            Set("wTarget",10000f);Equal(FacadeWithdraw.GetChestReward(false),6,"Gap above table chooses highest tier.");
            Set("wTarget",.5f);Equal(FacadeWithdraw.GetChestReward(false),.01f,"Gap below table chooses lowest tier.");
            FacadeWithdraw.SetWStatu(WStatu.CheckIn);for(int i=0;i<150;i++)CheckRange(FacadeWithdraw.GetLuckyReward(),5,15,"CheckIn reward");
            Check(true,"150 CheckIn reward samples remain inside 5..15.");
            ConfigTests();AdTests();
            File.WriteAllText(Report,"# Unity 源代码行为验证\n\n环境：TidyRoomProj / Unity "+Application.unityVersion+"；"+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"\n\n结果：PASS，"+Checks.Count+" 项。运行原工程源码的命名空间包裹副本；宿主/UI/存储为内存替身。没有修改 TidyRoom 玩法和玩家存档，没有访问广告或打款服务。\n\n"+string.Join("\n",Checks)+"\n");
            Debug.Log("[ArrowCommercialProbe] PASS "+Checks.Count);
        }catch(Exception e){File.WriteAllText(Report,"# Unity 源代码行为验证\n\nFAIL\n\n"+string.Join("\n",Checks)+"\n\n```\n"+e+"\n```\n");Debug.LogException(e);}
        finally {mod?.Dispose();mod=null;UnityEngine.Random.state=random;}
    }
    static void CheckRange(float x,float min,float max,string source){if(x<min-.0001f||x>max+.0001f)throw new Exception(source+" out of range "+x);}
    static void ConfigTests(){
        var c=CommercialConfig.Parse("[{\"data\":true,\"ext\":\"{\\\"DiffVal\\\":\\\"99.5\\\",\\\"ClockLvArr\\\":\\\"4,7,14\\\"}\"}]");
        Check(c.DiffVal==99.5f&&c.ClockLvArr.SequenceEqual(new[]{4,7,14}),"Parser accepts singleton array and JSON-string ext.");
        c.Apply(false);Check(GameDefines.DiffVal==168.8f&&!GameDefines.ifIAA,"Late amount-stage config preserves DiffVal and remains money mode despite data=true.");
        c.Apply(true);Check(GameDefines.DiffVal==99.5f,"Early-stage config applies DiffVal.");
        c=CommercialConfig.Parse("{\"ext\":{\"ClockLvArr\":\"7,4\",\"LimitLinkCount\":0,\"DiffVal\":-1,\"OpenScreenAd\":true}}");
        Check(c.ClockLvArr[0]==4&&c.LimitLinkCount==7&&c.DiffVal==168.8f&&c.OpenScreenAd,"Invalid individual fields retain defaults while valid fields survive.");
        c=CommercialConfig.Parse("{\"ext\":{\"ClockTimeArr\":\"9,30\",\"ActiveAdWeightArr\":\"101\"}}");
        Check(c.ClockTimeArr[0]==30&&c.ActiveAdWeightArr[0]==1,"Timer less than ten and weights above 100 are rejected.");
        bool threw=false;try{CommercialConfig.Parse("{\"ext\":[]}");}catch(FormatException){threw=true;}
        Check(threw,"Unreadable ext rejects whole envelope.");
    }
    static void AdTests(){
        int success=0,fail=0,close=0,released=0;
        Func<Action,FullscreenAdRequest> make=cb=>new FullscreenAdRequest(EAdType.EReward,EAdSource.LuckyReward,_=>{success++;cb?.Invoke();},_=>fail++,()=>close++,_=>released++);
        var ad=make(null);ad.TryReward(1);ad.TryReward(1);ad.MarkClosed();ad.ResolveClosedWithoutReward();
        Check(success==1&&released==1&&fail==0&&close==0,"Repeated SDK reward plus close pays and releases once.");
        success=fail=close=released=0;ad=make(null);ad.MarkClosed();ad.TryReward(1);ad.ResolveClosedWithoutReward();
        Check(success==1&&released==1&&close==0,"Reward arriving after close wins before close timeout.");
        success=fail=close=released=0;ad=make(null);ad.MarkClosed();ad.ResolveClosedWithoutReward();ad.TryReward(1);
        Check(success==0&&close==1&&released==1,"Close without reward settles Only branch once.");
        success=fail=close=released=0;ad=make(null);ad.Fail("not ready");ad.TryReward(1);
        Check(fail==1&&success==0,"Terminal failure prevents late reward duplication.");
        success=fail=close=released=0;
        var active=new FullscreenAdRequest(EAdType.EReward,EAdSource.LevelSuccessReward,_=>success++,_=>fail++,null,_=>released++);
        active.MarkClosed();active.ResolveClosedWithoutReward();Check(success==1&&released==1,"Active claim without close handler uses source success fallback.");
        success=fail=close=released=0;ad=make(null);ad.Cancel();ad.TryReward(1);ad.ResolveClosedWithoutReward();
        Check(success==0&&close==0,"Disposal cancellation does not invoke stale UI callbacks.");
    }
}
}
#endif
