using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LxHdCode {
// PlayerPrefs is the saved account, level, reward, task and withdrawal state.
// Level clears after GameDefines.LocalSettlementLevel still wait for a separate settlement response before this store advances.
public static class DeviceAdvanceRepository {
    static string Code=>GrandPayoutApplication.PersistPrefix+".Progress";
    static readonly string[] RoutesEntry={"UserInfo","ArrowLevelConfig","ArrowRewardSettle","ArrowClaimReward","ArrowClaimAdReward","TaskInfo","TaskShowReward","TaskOnlyReward","WithdrawInfo","WithdrawCash","WithdrawChannels","BindTxAccount","VerifyBindInfo","BarrageList","GetGameConfig"};
    public static bool HandlesEntry(string routeEntryEntry)=>RoutesEntry.Contains(routeEntryEntry);
    public static bool AttemptReplay(string routeEntryEntry,JObject recordEntry,out JObject reply){
        reply=null;if(routeEntryEntry!="ArrowRewardSettle")return false;
        var statusEntry=Fetch();string idEntry=recordEntry?["settlement_id"]?.Value<string>()??"";
        if(idEntry==""||statusEntry["lastSettlementId"]?.Value<string>()!=idEntry||statusEntry["lastSettlement"] is not JObject savedEntry)return false;
        reply=(JObject)savedEntry.DeepClone();
        if(LegacyEarliestPrize(statusEntry)&&reply["data"] is JObject quoteEntry){quoteEntry["switch_reward"]=SessionConstants.EarliestResetPrizeCents;quoteEntry["double_reward"]=SessionConstants.EarliestResetPrizeCents;}
        return true;
    }
    public static void CreditEntry(double centsEntry){if(centsEntry==0)return;var statusEntry=Fetch();statusEntry["cash_balance"]=Ordinal(statusEntry,"cash_balance")+centsEntry;foreach(var tierEntry in GoalLines(statusEntry).OfType<JObject>())PresentTierEntry(statusEntry,tierEntry);PersistEntry(statusEntry);}
    // Only the existing explicit "Skip reward" action abandons a locked quote.
    public static void ForfeitPrize(){var statusEntry=Fetch();statusEntry["rewardPending"]=false;PersistEntry(statusEntry);}
    public static JObject HandleEntry(string routeEntryEntry,JObject recordEntry)=>HandleStatus(Fetch(),routeEntryEntry,recordEntry,true);
    // The same rules also serve the GM memory branch, without writing PlayerPrefs.
    public static JObject HandleCheckpoint(JObject checkpointEntryEntry,string routeEntryEntry,JObject recordEntry)=>HandleStatus(checkpointEntryEntry,routeEntryEntry,recordEntry,false);
    static JObject HandleStatus(JObject statusEntry,string routeEntryEntry,JObject recordEntry,bool commit){
        ContactSignWithin(statusEntry);
        JObject outcomeEntry;
        switch(routeEntryEntry){
        case "UserInfo":outcomeEntry=Player(statusEntry);break;
        case "ArrowLevelConfig":
            var stageEntry=StageEntry(statusEntry);
            if(statusEntry["rewardPending"]?.Value<bool>()==true&&statusEntry["lastSettlement"]?["data"] is JObject pendingEntry){
                stageEntry["pending_reward"]=pendingEntry.DeepClone();stageEntry["pending_reward_passed"]=statusEntry["pendingRewardPassed"]?.DeepClone()??new JValue(false);stageEntry["pending_reward_level"]=statusEntry["pendingRewardLevel"]?.DeepClone()??statusEntry["current_arrow_level_id"]?.DeepClone();
            }
            outcomeEntry=new JObject{{"arrow_level",stageEntry}};break;
        case "ArrowRewardSettle":outcomeEntry=SettleEntry(statusEntry,recordEntry);break;
        case "ArrowClaimReward":case "ArrowClaimAdReward":outcomeEntry=CollectEntry(statusEntry,recordEntry,routeEntryEntry=="ArrowClaimAdReward");break;
        case "TaskInfo":ContactTasks(statusEntry);outcomeEntry=new JObject{{"task_list",TasksEntry(statusEntry,recordEntry?["task_type"]?.Value<string>()=="ltv")}};break;
        case "TaskShowReward":case "TaskOnlyReward":outcomeEntry=Player(statusEntry);break;
        case "WithdrawInfo":outcomeEntry=new JObject{{"info",TiersEntry(statusEntry)}};break;
        case "WithdrawCash":outcomeEntry=Redeem(statusEntry,recordEntry);if(outcomeEntry["code"]!=null)return outcomeEntry;break;
        case "WithdrawChannels":outcomeEntry=new JObject{{"channel_list",ChannelsEntry()}};break;
        case "BindTxAccount":outcomeEntry=AttachEntryEntry(statusEntry,recordEntry);break;
        case "VerifyBindInfo":return new JObject{{"code",1},{"data",new JObject{{"check_info",ChecksEntry(recordEntry)}}}};
        case "BarrageList":outcomeEntry=new JObject{{"money_list",new JArray()}};break;
        case "GetGameConfig":outcomeEntry=new JObject();break;
        default:throw new InvalidOperationException("This record is stored on the device.");
        }
        if(commit)PersistEntry(statusEntry);return new JObject{{"code",1},{"data",outcomeEntry}};
    }
    static JObject SettleEntry(JObject statusEntry,JObject recordEntry){
        string idEntry=recordEntry?["settlement_id"]?.Value<string>()??"";if(idEntry=="")throw new InvalidOperationException("A settlement ID is required.");
        if(statusEntry["lastSettlementId"]?.Value<string>()==idEntry&&statusEntry["lastSettlement"]?["data"] is JObject replayEntry)return (JObject)replayEntry.DeepClone();
        if(statusEntry["rewardPending"]?.Value<bool>()==true)throw new InvalidOperationException("Claim the pending reward before settling again.");
        int revisionEntryEntry=recordEntry?["progress_ver"]?.Value<int>()??-1;if(revisionEntryEntry!=(int)Ordinal(statusEntry,"progress_ver"))throw new InvalidOperationException("The saved level session has changed.");
        bool passedEntryEntry=recordEntry?["level_passed"]?.Value<int>()==1;
        var quoteEntry=FundsPeriodPrizes.QuoteEntry(statusEntry.Value<decimal?>("cash_balance")??0m,passedEntryEntry);
        statusEntry["pendingNormalReward"]=quoteEntry["switch_reward"].DeepClone();
        statusEntry["pendingAdReward"]=quoteEntry["double_reward"].DeepClone();
        statusEntry["pendingRewardRule"]="MoneyInterval-v1";
        statusEntry["pendingRewardPassed"]=passedEntryEntry;statusEntry["pendingRewardLevel"]=Math.Max(1,(int)Ordinal(statusEntry,"current_arrow_level_id"));
        if(passedEntryEntry){statusEntry["progress_ver"]=revisionEntryEntry+1;statusEntry["current_arrow_level_id"]=Math.Max(1,(int)Ordinal(statusEntry,"current_arrow_level_id"))+1;statusEntry["levels_passed_count"]=Ordinal(statusEntry,"levels_passed_count")+1;statusEntry["user_level"]=Math.Max(1,(int)Ordinal(statusEntry,"current_arrow_level_id"));}
        statusEntry["rewardPending"]=true;ContactTasks(statusEntry);
        var outcomeEntry=Player(statusEntry);outcomeEntry["arrow_level"]=StageEntry(statusEntry);outcomeEntry["switch_reward"]=Ordinal(statusEntry,"pendingNormalReward");outcomeEntry["double_reward"]=Ordinal(statusEntry,"pendingAdReward");outcomeEntry["show_force_video"]=SessionConstants.PresentForceVideo;
        outcomeEntry["money_interval_sn"]=quoteEntry["money_interval_sn"].DeepClone();outcomeEntry["money_interval_kind"]=quoteEntry["money_interval_kind"].DeepClone();
        var reply=new JObject{{"code",1},{"data",outcomeEntry}};statusEntry["lastSettlementId"]=idEntry;statusEntry["lastSettlement"]=reply.DeepClone();return outcomeEntry;
    }
    static JObject CollectEntry(JObject statusEntry,JObject recordEntry,bool advert){
        if(recordEntry?["business_type"]?.Value<string>()=="task"){var mission=LocateMission(statusEntry,recordEntry?["task_id"]?.Value<string>());if(mission==null||mission["status"]?.Value<int>()!=1)throw new InvalidOperationException("This task reward has already been claimed.");double prize=Ordinal(mission,advert?"show_amount":"task_reward");if(prize<=0)prize=Ordinal(mission,"task_reward");statusEntry["cash_balance"]=Ordinal(statusEntry,"cash_balance")+prize;mission["status"]=2;return Player(statusEntry);}
        if(statusEntry["rewardPending"]?.Value<bool>()!=true)throw new InvalidOperationException("This level reward has already been claimed.");
        double quantity=LegacyEarliestPrize(statusEntry)?SessionConstants.EarliestResetPrizeCents:statusEntry[advert?"pendingAdReward":"pendingNormalReward"]?.Value<double>()??Ordinal(statusEntry,advert?"double_reward":"switch_reward");
        statusEntry["rewardPending"]=false;statusEntry["cash_balance"]=Ordinal(statusEntry,"cash_balance")+quantity;return Player(statusEntry);
    }
    static JObject Redeem(JObject statusEntry,JObject recordEntry){
        string idEntry=recordEntry?["tx_id"]?.Value<string>()??"";
        var tierEntry=TiersEntry(statusEntry).OfType<JObject>().FirstOrDefault(objectEntry=>objectEntry["tx_id"]?.Value<string>()==idEntry);
        if(idEntry==""||tierEntry==null||tierEntry["status"]?.Value<int>()!=4)return new JObject{{"code",0},{"message","Withdrawal conditions are not met"}};
        double funds=Ordinal(tierEntry,"money"),balanceEntry=Ordinal(statusEntry,"cash_balance");if(balanceEntry<funds)return new JObject{{"code",0},{"message","Insufficient balance"}};
        statusEntry["cash_balance"]=balanceEntry-funds;
        var savedEntry=GoalLines(statusEntry).OfType<JObject>().First(objectEntry=>objectEntry["tx_id"]?.Value<string>()==idEntry);savedEntry["withdrawn"]=true;
        var timelineEntry=statusEntry["withdrawals"] as JArray;if(timelineEntry==null)statusEntry["withdrawals"]=timelineEntry=new JArray();
        timelineEntry.Add(new JObject{{"tx_id",idEntry},{"money",funds},{"completed_at",DateTimeOffset.Now.ToString("o")}});
        return Player(statusEntry);
    }
    static JObject AttachEntryEntry(JObject statusEntry,JObject recordEntry){
        var linkEntry=recordEntry==null?new JObject():(JObject)recordEntry.DeepClone();
        statusEntry["tx_bind_info"]=new JArray(linkEntry);return new JObject{{"tx_bind_info",statusEntry["tx_bind_info"].DeepClone()}};
    }
    static JObject ChecksEntry(JObject recordEntry){var infoEntry=recordEntry?["info"] as JObject??recordEntry??new JObject();var outcomeEntry=new JObject();foreach(var pairEntryEntry in infoEntry.Properties())if(pairEntryEntry.Name!="channel"&&pairEntryEntry.Name!="sub_channel")outcomeEntry[pairEntryEntry.Name]=true;if(!outcomeEntry.Properties().Any())outcomeEntry["account"]=true;return outcomeEntry;}
    static JObject Player(JObject statusEntry){
        ContactTasks(statusEntry);var tierEntry=TierEntry(statusEntry);
        return new JObject{{"cash_balance",Ordinal(statusEntry,"cash_balance")},{"user_level",Math.Max(1,(int)Ordinal(statusEntry,"user_level"))},{"current_arrow_level_id",Math.Max(1,(int)Ordinal(statusEntry,"current_arrow_level_id"))},{"levels_passed_count",Ordinal(statusEntry,"levels_passed_count")},{"sign_in",Ordinal(statusEntry,"sign_in")},{"is_old",statusEntry["is_old"]?.Value<int>()??1},{"is_tourists","false"},{"tx_bind_info",statusEntry["tx_bind_info"] is JArray attached?(JArray)attached.DeepClone():new JArray()},{"withdrawal_tiers",GoalLines(statusEntry).DeepClone()},{"withdrawal_complete",!GoalLines(statusEntry).OfType<JObject>().Any(objectEntry=>objectEntry["withdrawn"]?.Value<bool>()!=true)},{"conf",new JObject{{"cash_extract_conf",tierEntry}}}};
    }
    static JObject StageEntry(JObject statusEntry)=>new JObject{{"arrow_level_id",Math.Max(1,(int)Ordinal(statusEntry,"current_arrow_level_id"))}};
    static JObject StandardTier(string idEntry,double centsEntry)=>new JObject{{"tx_id",idEntry},{"money",centsEntry},{"levels_passed_limit",0},{"current_extract_levels_passed_count",0},{"sign_in",0},{"sign_in_limit",0},{"level",1},{"level_limit",0},{"video_count",0},{"video_count_limit",0},{"play_count",0},{"play_count1_limit",0}};
    static JArray GoalLines(JObject statusEntry){
        if(statusEntry["tiers"] is JArray configuredEntry&&configuredEntry.Count>0){UseOriginCriteria(statusEntry,configuredEntry);return configuredEntry;}
        var tierEntry=statusEntry["tier"] as JObject;if(tierEntry==null)tierEntry=StandardTier("local-tier",SessionConstants.StandardTierCents);
        // Repair the previous built-in $50 default in returning saves as well.
        if(tierEntry["tx_id"]?.Value<string>()=="local-tier"&&Ordinal(tierEntry,"money")==SessionConstants.LegacyStandardTierCents)tierEntry["money"]=SessionConstants.StandardTierCents;
        var linesEntryEntry=new JArray(tierEntry.DeepClone());
        if(tierEntry["tx_id"]?.Value<string>()=="local-tier")foreach(int dollarsEntry in SessionConstants.ExtraTierDollarsEntry)linesEntryEntry.Add(StandardTier("local-tier-"+dollarsEntry,dollarsEntry*100));
        statusEntry["tiers"]=linesEntryEntry;UseOriginCriteria(statusEntry,linesEntryEntry);return linesEntryEntry;
    }
    static JObject originRedemptionCriteria;
    static void UseOriginCriteria(JObject statusEntry,JArray linesEntryEntry){
        if(Ordinal(statusEntry,"withdrawal_rules_version")>=1)return;
        if(originRedemptionCriteria==null)originRedemptionCriteria=JObject.Parse(Resources.Load<TextAsset>("LargeCash/GameData/SourceWithdrawalRules").text);
        foreach(var tierEntry in linesEntryEntry.OfType<JObject>()){
            string idEntry=tierEntry["tx_id"]?.Value<string>()??"";if(idEntry!="local-tier"&&!idEntry.StartsWith("local-tier-",StringComparison.Ordinal))continue;
            var criterion=((JArray)originRedemptionCriteria["tiers"]).OfType<JObject>().FirstOrDefault(objectEntry=>Ordinal(objectEntry,"money")==Ordinal(tierEntry,"money"));if(criterion==null)continue;
            foreach(var member in criterion.Properties())tierEntry[member.Name]=member.Value.DeepClone();
            // Original cached total clears=9 but current-target clears=0. These
            // counters are separate; clears before cash eligibility do not satisfy it.
            tierEntry["count_after_cash"]=true;
        }
        statusEntry["withdrawal_rules_version"]=1;
    }
    static JObject TierEntry(JObject statusEntry){
        var linesEntryEntry=GoalLines(statusEntry);var enabledEntry=linesEntryEntry.OfType<JObject>().FirstOrDefault(objectEntry=>objectEntry["withdrawn"]?.Value<bool>()!=true)??linesEntryEntry.OfType<JObject>().Last();
        statusEntry["tier"]=enabledEntry;return PresentTierEntry(statusEntry,enabledEntry);
    }
    static JArray TiersEntry(JObject statusEntry){
        return new JArray(GoalLines(statusEntry).OfType<JObject>().Where(objectEntry=>objectEntry["withdrawn"]?.Value<bool>()!=true).Select(objectEntry=>PresentTierEntry(statusEntry,objectEntry)));
    }
    static JObject PresentTierEntry(JObject statusEntry,JObject tierEntry){
        bool laterPayout=tierEntry["count_after_cash"]?.Value<bool>()==true;
        if(laterPayout&&tierEntry["levels_passed_at_start"]==null&&Ordinal(statusEntry,"cash_balance")>=Ordinal(tierEntry,"money"))tierEntry["levels_passed_at_start"]=Ordinal(statusEntry,"levels_passed_count");
        double passedEntryEntry=laterPayout&&tierEntry["levels_passed_at_start"]==null?0:Math.Max(0,Ordinal(statusEntry,"levels_passed_count")-Ordinal(tierEntry,"levels_passed_at_start"));
        var shownEntry=(JObject)tierEntry.DeepClone();shownEntry["current_extract_levels_passed_count"]=Math.Max(Ordinal(tierEntry,"current_extract_levels_passed_count"),passedEntryEntry);shownEntry["play_count"]=Math.Max(Ordinal(tierEntry,"play_count"),passedEntryEntry);shownEntry["sign_in"]=Math.Max(Ordinal(tierEntry,"sign_in"),Ordinal(statusEntry,"sign_in"));shownEntry["level"]=Math.Max(Ordinal(tierEntry,"level"),Math.Max(1,(int)Ordinal(statusEntry,"user_level")));int stageEntryEntry=0;
        if(Ordinal(statusEntry,"cash_balance")>=Ordinal(shownEntry,"money")&&Ordinal(shownEntry,"money")>0){
            stageEntryEntry=4;
            var counterEntry=RedeemWalkthroughSequence.CounterEntry(shownEntry,statusEntry["is_old"]?.Value<int>()??1);
            bool containsCounter=Ordinal(shownEntry,"levels_passed_limit")>0||Ordinal(shownEntry,"play_count1_limit")>0||Ordinal(shownEntry,"video_count_limit")>0;
            if(containsCounter&&!counterEntry["met"].Value<bool>())stageEntryEntry=1;
            else if(Ordinal(shownEntry,"sign_in_limit")>Ordinal(shownEntry,"sign_in"))stageEntryEntry=2;
            else if(Ordinal(shownEntry,"level_limit")>Ordinal(shownEntry,"level"))stageEntryEntry=3;
        }
        shownEntry["status"]=stageEntryEntry;return shownEntry;
    }
    // Only time/level gates are accelerated; cash, level IDs and rewards are untouched.
    public static bool AccelerateGoalEntry(JObject checkpointEntryEntry=null){
        var statusEntry=checkpointEntryEntry??Fetch();var tierEntry=GoalLines(statusEntry).OfType<JObject>().FirstOrDefault(objectEntry=>objectEntry["withdrawn"]?.Value<bool>()!=true);if(tierEntry==null)return false;bool modified=false;
        foreach(var pairEntryEntry in new[]{new[]{"current_extract_levels_passed_count","levels_passed_limit"},new[]{"sign_in","sign_in_limit"},new[]{"level","level_limit"},new[]{"play_count","play_count1_limit"}}){
            double destinationEntryEntry=Ordinal(tierEntry,pairEntryEntry[1]);if(destinationEntryEntry>Ordinal(tierEntry,pairEntryEntry[0])){tierEntry[pairEntryEntry[0]]=destinationEntryEntry;modified=true;}
        }
        if(modified&&checkpointEntryEntry==null)PersistEntry(statusEntry);return modified;
    }
    static void ContactSignWithin(JObject statusEntry){
        string dayEntry=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        if(statusEntry["last_sign_in_day"]?.Value<string>()==dayEntry)return;
        if(DateTime.TryParseExact(statusEntry["last_sign_in_day"]?.Value<string>(),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var priorEntryEntry)&&priorEntryEntry.Date>=DateTime.Today)return;
        statusEntry["last_sign_in_day"]=dayEntry;statusEntry["sign_in"]=Ordinal(statusEntry,"sign_in")+1;
    }
    static JArray originChannels;
    static JArray ChannelsEntry(){if(originChannels==null)originChannels=(JArray)JObject.Parse(Resources.Load<TextAsset>("LargeCash/GameData/SourceWithdrawalChannels").text)["channel_list"];return (JArray)originChannels.DeepClone();}
    static void ContactTasks(JObject statusEntry){
        if(statusEntry["tasks"] is not JArray)statusEntry["tasks"]=new JArray(Mission("daily-login","login",true,1,SessionConstants.DailySignInPrizeCents,1,1),Mission("daily-level","level",true,0,SessionConstants.DailyStagePrizeCents,1,0),Mission("career-levels","level",false,0,SessionConstants.CareerLevelsPrizeCents,SessionConstants.CareerLevelsDestination,0));
        foreach(var mission in ((JArray)statusEntry["tasks"]).OfType<JObject>())if(mission["task_type"]?.Value<string>()=="level"&&mission["status"]?.Value<int>()!=2){mission["finished_num"]=Math.Min(Ordinal(mission,"task_num"),Ordinal(statusEntry,"levels_passed_count"));if(mission["status"]?.Value<int>()!=1&&Ordinal(mission,"finished_num")>=Ordinal(mission,"task_num"))mission["status"]=1;}
    }
    static JArray TasksEntry(JObject statusEntry,bool careerEntry)=>new JArray(((JArray)statusEntry["tasks"]).OfType<JObject>().Where(mission=>(mission["if_daily"]?.Value<int>()!=1)==careerEntry).Select(mission=>mission.DeepClone()));
    static JObject LocateMission(JObject statusEntry,string idEntry){ContactTasks(statusEntry);return ((JArray)statusEntry["tasks"]).OfType<JObject>().FirstOrDefault(mission=>mission["id"]?.Value<string>()==idEntry);}
    static JObject Mission(string idEntry,string kindEntryEntry,bool dailyEntry,int conditionEntryEntry,double prize,int destinationEntryEntry,int completedEntry)=>new JObject{{"id",idEntry},{"task_type",kindEntryEntry},{"if_daily",dailyEntry?1:0},{"status",conditionEntryEntry},{"task_reward",prize},{"show_amount",prize*2},{"task_num",destinationEntryEntry},{"finished_num",completedEntry}};
    static double Ordinal(JObject recordEntry,string member)=>recordEntry?[member]?.Value<double>()??0;
    static bool LegacyEarliestPrize(JObject statusEntry)=>statusEntry["rewardPending"]?.Value<bool>()==true&&statusEntry["pendingNormalReward"]==null&&Ordinal(statusEntry,"current_arrow_level_id")==2&&Ordinal(statusEntry,"levels_passed_count")==1;
    public static JObject Checkpoint=>Fetch();
    public static void AssignHostStage(int stageEntry){var sEntry=Fetch();sEntry["current_arrow_level_id"]=Math.Max(1,stageEntry);sEntry["user_level"]=Math.Max(1,stageEntry);PersistEntry(sEntry);}
    public static bool CreditEventEntry(string idEntry,int centsEntry){if(string.IsNullOrEmpty(idEntry)||centsEntry<=0)return false;var sEntry=Fetch();var ledgerEntry=sEntry["creditedEvents"] as JObject??new JObject();if(ledgerEntry[idEntry]!=null)return false;ledgerEntry[idEntry]=true;sEntry["creditedEvents"]=ledgerEntry;sEntry["cash_balance"]=Ordinal(sEntry,"cash_balance")+centsEntry;foreach(var tierEntry in GoalLines(sEntry).OfType<JObject>())PresentTierEntry(sEntry,tierEntry);PersistEntry(sEntry);return true;}
    static JObject Fetch(){
        var statusEntry=new JObject{{"cash_balance",0},{"user_level",1},{"current_arrow_level_id",1},{"levels_passed_count",0},{"progress_ver",0},{"eliminate_reward",SessionConstants.EliminatePrizeCents},{"switch_reward",SessionConstants.NormalPrizeCents},{"double_reward",SessionConstants.AdvertPrizeCents},{"rewardPending",false}};
        string copyEntry=PlayerPrefs.GetString(Code,"");if(copyEntry=="")return statusEntry;
        try{var savedEntry=JObject.Parse(copyEntry);statusEntry.Merge(savedEntry,new JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});}catch(JsonReaderException){}
        return statusEntry;
    }
    static void PersistEntry(JObject statusEntry){PlayerPrefs.SetString(Code,statusEntry.ToString(Newtonsoft.Json.Formatting.None));PlayerPrefs.Save();}
}
}
