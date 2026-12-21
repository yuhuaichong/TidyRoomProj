using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LargeCash {
// PlayerPrefs is the saved account, level, reward, task and withdrawal state.
// Level clears after GameDefines.LocalSettlementLevel still wait for a separate settlement response before this store advances.
public static class LocalProgressStore {
    static string Key=>LargeCashApp.SavePrefix+".Progress";
    static readonly string[] Routes={"UserInfo","ArrowLevelConfig","ArrowRewardSettle","ArrowClaimReward","ArrowClaimAdReward","TaskInfo","TaskShowReward","TaskOnlyReward","WithdrawInfo","WithdrawCash","WithdrawChannels","BindTxAccount","VerifyBindInfo","BarrageList","GetGameConfig"};
    public static bool Handles(string route)=>Routes.Contains(route);
    public static bool TryReplay(string route,JObject data,out JObject response){
        response=null;if(route!="ArrowRewardSettle")return false;
        var state=Load();string id=data?["settlement_id"]?.Value<string>()??"";
        if(id==""||state["lastSettlementId"]?.Value<string>()!=id||state["lastSettlement"] is not JObject saved)return false;
        response=(JObject)saved.DeepClone();
        if(LegacyFirstReward(state)&&response["data"] is JObject quote){quote["switch_reward"]=GameDefines.FirstClearRewardCents;quote["double_reward"]=GameDefines.FirstClearRewardCents;}
        return true;
    }
    public static void Credit(double cents){if(cents==0)return;var state=Load();state["cash_balance"]=Number(state,"cash_balance")+cents;foreach(var tier in GoalRows(state).OfType<JObject>())PresentTier(state,tier);Save(state);}
    // Only the existing explicit "Skip reward" action abandons a locked quote.
    public static void ForfeitReward(){var state=Load();state["rewardPending"]=false;Save(state);}
    public static JObject Handle(string route,JObject data)=>HandleState(Load(),route,data,true);
    // The same rules also serve the GM memory branch, without writing PlayerPrefs.
    public static JObject HandleSnapshot(JObject snapshot,string route,JObject data)=>HandleState(snapshot,route,data,false);
    static JObject HandleState(JObject state,string route,JObject data,bool persist){
        TouchSignIn(state);
        JObject result;
        switch(route){
        case "UserInfo":result=User(state);break;
        case "ArrowLevelConfig":
            var level=Level(state);
            if(state["rewardPending"]?.Value<bool>()==true&&state["lastSettlement"]?["data"] is JObject waiting){
                level["pending_reward"]=waiting.DeepClone();level["pending_reward_passed"]=state["pendingRewardPassed"]?.DeepClone()??new JValue(false);level["pending_reward_level"]=state["pendingRewardLevel"]?.DeepClone()??state["current_arrow_level_id"]?.DeepClone();
            }
            result=new JObject{{"arrow_level",level}};break;
        case "ArrowRewardSettle":result=Settle(state,data);break;
        case "ArrowClaimReward":case "ArrowClaimAdReward":result=Claim(state,data,route=="ArrowClaimAdReward");break;
        case "TaskInfo":TouchTasks(state);result=new JObject{{"task_list",Tasks(state,data?["task_type"]?.Value<string>()=="ltv")}};break;
        case "TaskShowReward":case "TaskOnlyReward":result=User(state);break;
        case "WithdrawInfo":result=new JObject{{"info",Tiers(state)}};break;
        case "WithdrawCash":result=Withdraw(state,data);if(result["code"]!=null)return result;break;
        case "WithdrawChannels":result=new JObject{{"channel_list",Channels()}};break;
        case "BindTxAccount":result=Bind(state,data);break;
        case "VerifyBindInfo":return new JObject{{"code",1},{"data",new JObject{{"check_info",Checks(data)}}}};
        case "BarrageList":result=new JObject{{"money_list",new JArray()}};break;
        case "GetGameConfig":result=new JObject();break;
        default:throw new InvalidOperationException("This record is stored on the device.");
        }
        if(persist)Save(state);return new JObject{{"code",1},{"data",result}};
    }
    static JObject Settle(JObject state,JObject data){
        string id=data?["settlement_id"]?.Value<string>()??"";if(id=="")throw new InvalidOperationException("A settlement ID is required.");
        if(state["lastSettlementId"]?.Value<string>()==id&&state["lastSettlement"]?["data"] is JObject replay)return (JObject)replay.DeepClone();
        if(state["rewardPending"]?.Value<bool>()==true)throw new InvalidOperationException("Claim the pending reward before settling again.");
        int version=data?["progress_ver"]?.Value<int>()??-1;if(version!=(int)Number(state,"progress_ver"))throw new InvalidOperationException("The saved level session has changed.");
        bool passed=data?["level_passed"]?.Value<int>()==1;
        var quote=MoneyIntervalRewards.Quote(state.Value<decimal?>("cash_balance")??0m,passed);
        state["pendingNormalReward"]=quote["switch_reward"].DeepClone();
        state["pendingAdReward"]=quote["double_reward"].DeepClone();
        state["pendingRewardRule"]="MoneyInterval-v1";
        state["pendingRewardPassed"]=passed;state["pendingRewardLevel"]=Math.Max(1,(int)Number(state,"current_arrow_level_id"));
        if(passed){state["progress_ver"]=version+1;state["current_arrow_level_id"]=Math.Max(1,(int)Number(state,"current_arrow_level_id"))+1;state["levels_passed_count"]=Number(state,"levels_passed_count")+1;state["user_level"]=Math.Max(1,(int)Number(state,"current_arrow_level_id"));}
        state["rewardPending"]=true;TouchTasks(state);
        var result=User(state);result["arrow_level"]=Level(state);result["switch_reward"]=Number(state,"pendingNormalReward");result["double_reward"]=Number(state,"pendingAdReward");result["show_force_video"]=GameDefines.ShowForceVideo;
        result["money_interval_sn"]=quote["money_interval_sn"].DeepClone();result["money_interval_kind"]=quote["money_interval_kind"].DeepClone();
        var response=new JObject{{"code",1},{"data",result}};state["lastSettlementId"]=id;state["lastSettlement"]=response.DeepClone();return result;
    }
    static JObject Claim(JObject state,JObject data,bool ad){
        if(data?["business_type"]?.Value<string>()=="task"){var task=FindTask(state,data?["task_id"]?.Value<string>());if(task==null||task["status"]?.Value<int>()!=1)throw new InvalidOperationException("This task reward has already been claimed.");double reward=Number(task,ad?"show_amount":"task_reward");if(reward<=0)reward=Number(task,"task_reward");state["cash_balance"]=Number(state,"cash_balance")+reward;task["status"]=2;return User(state);}
        if(state["rewardPending"]?.Value<bool>()!=true)throw new InvalidOperationException("This level reward has already been claimed.");
        double amount=LegacyFirstReward(state)?GameDefines.FirstClearRewardCents:state[ad?"pendingAdReward":"pendingNormalReward"]?.Value<double>()??Number(state,ad?"double_reward":"switch_reward");
        state["rewardPending"]=false;state["cash_balance"]=Number(state,"cash_balance")+amount;return User(state);
    }
    static JObject Withdraw(JObject state,JObject data){
        string id=data?["tx_id"]?.Value<string>()??"";
        var tier=Tiers(state).OfType<JObject>().FirstOrDefault(item=>item["tx_id"]?.Value<string>()==id);
        if(id==""||tier==null||tier["status"]?.Value<int>()!=4)return new JObject{{"code",0},{"message","Withdrawal conditions are not met"}};
        double money=Number(tier,"money"),balance=Number(state,"cash_balance");if(balance<money)return new JObject{{"code",0},{"message","Insufficient balance"}};
        state["cash_balance"]=balance-money;
        var saved=GoalRows(state).OfType<JObject>().First(item=>item["tx_id"]?.Value<string>()==id);saved["withdrawn"]=true;
        var history=state["withdrawals"] as JArray;if(history==null)state["withdrawals"]=history=new JArray();
        history.Add(new JObject{{"tx_id",id},{"money",money},{"completed_at",DateTimeOffset.Now.ToString("o")}});
        return User(state);
    }
    static JObject Bind(JObject state,JObject data){
        var binding=data==null?new JObject():(JObject)data.DeepClone();
        state["tx_bind_info"]=new JArray(binding);return new JObject{{"tx_bind_info",state["tx_bind_info"].DeepClone()}};
    }
    static JObject Checks(JObject data){var info=data?["info"] as JObject??data??new JObject();var result=new JObject();foreach(var pair in info.Properties())if(pair.Name!="channel"&&pair.Name!="sub_channel")result[pair.Name]=true;if(!result.Properties().Any())result["account"]=true;return result;}
    static JObject User(JObject state){
        TouchTasks(state);var tier=Tier(state);
        return new JObject{{"cash_balance",Number(state,"cash_balance")},{"user_level",Math.Max(1,(int)Number(state,"user_level"))},{"current_arrow_level_id",Math.Max(1,(int)Number(state,"current_arrow_level_id"))},{"levels_passed_count",Number(state,"levels_passed_count")},{"sign_in",Number(state,"sign_in")},{"is_old",state["is_old"]?.Value<int>()??1},{"is_tourists","false"},{"tx_bind_info",state["tx_bind_info"] is JArray bound?(JArray)bound.DeepClone():new JArray()},{"withdrawal_tiers",GoalRows(state).DeepClone()},{"withdrawal_complete",!GoalRows(state).OfType<JObject>().Any(item=>item["withdrawn"]?.Value<bool>()!=true)},{"conf",new JObject{{"cash_extract_conf",tier}}}};
    }
    static JObject Level(JObject state)=>new JObject{{"arrow_level_id",Math.Max(1,(int)Number(state,"current_arrow_level_id"))}};
    static JObject DefaultTier(string id,double cents)=>new JObject{{"tx_id",id},{"money",cents},{"levels_passed_limit",0},{"current_extract_levels_passed_count",0},{"sign_in",0},{"sign_in_limit",0},{"level",1},{"level_limit",0},{"video_count",0},{"video_count_limit",0},{"play_count",0},{"play_count1_limit",0}};
    static JArray GoalRows(JObject state){
        if(state["tiers"] is JArray configured&&configured.Count>0){ApplySourceRules(state,configured);return configured;}
        var tier=state["tier"] as JObject;if(tier==null)tier=DefaultTier("local-tier",GameDefines.DefaultTierCents);
        // Repair the previous built-in $50 default in returning saves as well.
        if(tier["tx_id"]?.Value<string>()=="local-tier"&&Number(tier,"money")==GameDefines.LegacyDefaultTierCents)tier["money"]=GameDefines.DefaultTierCents;
        var rows=new JArray(tier.DeepClone());
        if(tier["tx_id"]?.Value<string>()=="local-tier")foreach(int dollars in GameDefines.ExtraTierDollars)rows.Add(DefaultTier("local-tier-"+dollars,dollars*100));
        state["tiers"]=rows;ApplySourceRules(state,rows);return rows;
    }
    static JObject sourceWithdrawalRules;
    static void ApplySourceRules(JObject state,JArray rows){
        if(Number(state,"withdrawal_rules_version")>=1)return;
        if(sourceWithdrawalRules==null)sourceWithdrawalRules=JObject.Parse(Resources.Load<TextAsset>("LargeCash/GameData/SourceWithdrawalRules").text);
        foreach(var tier in rows.OfType<JObject>()){
            string id=tier["tx_id"]?.Value<string>()??"";if(id!="local-tier"&&!id.StartsWith("local-tier-",StringComparison.Ordinal))continue;
            var rule=((JArray)sourceWithdrawalRules["tiers"]).OfType<JObject>().FirstOrDefault(item=>Number(item,"money")==Number(tier,"money"));if(rule==null)continue;
            foreach(var field in rule.Properties())tier[field.Name]=field.Value.DeepClone();
            // Original cached total clears=9 but current-target clears=0. These
            // counters are separate; clears before cash eligibility do not satisfy it.
            tier["count_after_cash"]=true;
        }
        state["withdrawal_rules_version"]=1;
    }
    static JObject Tier(JObject state){
        var rows=GoalRows(state);var active=rows.OfType<JObject>().FirstOrDefault(item=>item["withdrawn"]?.Value<bool>()!=true)??rows.OfType<JObject>().Last();
        state["tier"]=active;return PresentTier(state,active);
    }
    static JArray Tiers(JObject state){
        return new JArray(GoalRows(state).OfType<JObject>().Where(item=>item["withdrawn"]?.Value<bool>()!=true).Select(item=>PresentTier(state,item)));
    }
    static JObject PresentTier(JObject state,JObject tier){
        bool afterCash=tier["count_after_cash"]?.Value<bool>()==true;
        if(afterCash&&tier["levels_passed_at_start"]==null&&Number(state,"cash_balance")>=Number(tier,"money"))tier["levels_passed_at_start"]=Number(state,"levels_passed_count");
        double passed=afterCash&&tier["levels_passed_at_start"]==null?0:Math.Max(0,Number(state,"levels_passed_count")-Number(tier,"levels_passed_at_start"));
        var shown=(JObject)tier.DeepClone();shown["current_extract_levels_passed_count"]=Math.Max(Number(tier,"current_extract_levels_passed_count"),passed);shown["play_count"]=Math.Max(Number(tier,"play_count"),passed);shown["sign_in"]=Math.Max(Number(tier,"sign_in"),Number(state,"sign_in"));shown["level"]=Math.Max(Number(tier,"level"),Math.Max(1,(int)Number(state,"user_level")));int stage=0;
        if(Number(state,"cash_balance")>=Number(shown,"money")&&Number(shown,"money")>0){
            stage=4;
            var counter=WithdrawGuideFlow.Counter(shown,state["is_old"]?.Value<int>()??1);
            bool hasCounter=Number(shown,"levels_passed_limit")>0||Number(shown,"play_count1_limit")>0||Number(shown,"video_count_limit")>0;
            if(hasCounter&&!counter["met"].Value<bool>())stage=1;
            else if(Number(shown,"sign_in_limit")>Number(shown,"sign_in"))stage=2;
            else if(Number(shown,"level_limit")>Number(shown,"level"))stage=3;
        }
        shown["status"]=stage;return shown;
    }
    // Only time/level gates are accelerated; cash, level IDs and rewards are untouched.
    public static bool AccelerateGoal(JObject snapshot=null){
        var state=snapshot??Load();var tier=GoalRows(state).OfType<JObject>().FirstOrDefault(item=>item["withdrawn"]?.Value<bool>()!=true);if(tier==null)return false;bool changed=false;
        foreach(var pair in new[]{new[]{"current_extract_levels_passed_count","levels_passed_limit"},new[]{"sign_in","sign_in_limit"},new[]{"level","level_limit"},new[]{"play_count","play_count1_limit"}}){
            double target=Number(tier,pair[1]);if(target>Number(tier,pair[0])){tier[pair[0]]=target;changed=true;}
        }
        if(changed&&snapshot==null)Save(state);return changed;
    }
    static void TouchSignIn(JObject state){
        string day=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        if(state["last_sign_in_day"]?.Value<string>()==day)return;
        if(DateTime.TryParseExact(state["last_sign_in_day"]?.Value<string>(),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var prior)&&prior.Date>=DateTime.Today)return;
        state["last_sign_in_day"]=day;state["sign_in"]=Number(state,"sign_in")+1;
    }
    static JArray sourceChannels;
    static JArray Channels(){if(sourceChannels==null)sourceChannels=(JArray)JObject.Parse(Resources.Load<TextAsset>("LargeCash/GameData/SourceWithdrawalChannels").text)["channel_list"];return (JArray)sourceChannels.DeepClone();}
    static void TouchTasks(JObject state){
        if(state["tasks"] is not JArray)state["tasks"]=new JArray(Task("daily-login","login",true,1,GameDefines.DailyLoginRewardCents,1,1),Task("daily-level","level",true,0,GameDefines.DailyLevelRewardCents,1,0),Task("career-levels","level",false,0,GameDefines.CareerLevelsRewardCents,GameDefines.CareerLevelsTarget,0));
        foreach(var task in ((JArray)state["tasks"]).OfType<JObject>())if(task["task_type"]?.Value<string>()=="level"&&task["status"]?.Value<int>()!=2){task["finished_num"]=Math.Min(Number(task,"task_num"),Number(state,"levels_passed_count"));if(task["status"]?.Value<int>()!=1&&Number(task,"finished_num")>=Number(task,"task_num"))task["status"]=1;}
    }
    static JArray Tasks(JObject state,bool career)=>new JArray(((JArray)state["tasks"]).OfType<JObject>().Where(task=>(task["if_daily"]?.Value<int>()!=1)==career).Select(task=>task.DeepClone()));
    static JObject FindTask(JObject state,string id){TouchTasks(state);return ((JArray)state["tasks"]).OfType<JObject>().FirstOrDefault(task=>task["id"]?.Value<string>()==id);}
    static JObject Task(string id,string type,bool daily,int status,double reward,int target,int finished)=>new JObject{{"id",id},{"task_type",type},{"if_daily",daily?1:0},{"status",status},{"task_reward",reward},{"show_amount",reward*2},{"task_num",target},{"finished_num",finished}};
    static double Number(JObject data,string field)=>data?[field]?.Value<double>()??0;
    static bool LegacyFirstReward(JObject state)=>state["rewardPending"]?.Value<bool>()==true&&state["pendingNormalReward"]==null&&Number(state,"current_arrow_level_id")==2&&Number(state,"levels_passed_count")==1;
    public static JObject Snapshot=>Load();
    public static void SetHostLevel(int level){var s=Load();s["current_arrow_level_id"]=Math.Max(1,level);s["user_level"]=Math.Max(1,level);Save(s);}
    public static bool CreditEvent(string id,int cents){if(string.IsNullOrEmpty(id)||cents<=0)return false;var s=Load();var ledger=s["creditedEvents"] as JObject??new JObject();if(ledger[id]!=null)return false;ledger[id]=true;s["creditedEvents"]=ledger;s["cash_balance"]=Number(s,"cash_balance")+cents;foreach(var tier in GoalRows(s).OfType<JObject>())PresentTier(s,tier);Save(s);return true;}
    static JObject Load(){
        var state=new JObject{{"cash_balance",0},{"user_level",1},{"current_arrow_level_id",1},{"levels_passed_count",0},{"progress_ver",0},{"eliminate_reward",GameDefines.EliminateRewardCents},{"switch_reward",GameDefines.NormalRewardCents},{"double_reward",GameDefines.AdRewardCents},{"rewardPending",false}};
        string text=PlayerPrefs.GetString(Key,"");if(text=="")return state;
        try{var saved=JObject.Parse(text);state.Merge(saved,new JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});}catch(JsonReaderException){}
        return state;
    }
    static void Save(JObject state){PlayerPrefs.SetString(Key,state.ToString(Newtonsoft.Json.Formatting.None));PlayerPrefs.Save();}
}
}
