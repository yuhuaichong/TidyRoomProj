using System;
using System.Collections.Generic;
using System.Linq;
using TidyRoom.ServerProtocol;

namespace TidyRoom
{
    public sealed class RoomConfigContext
    {
        public string Region="",Version="86",Os="Android",CampaignId="";
        public long Level,InstallDate,InterstitialCpm;
        public RoomProgress Progress;
        public readonly Dictionary<string,string> Pairs=new Dictionary<string,string>(StringComparer.Ordinal);
        public readonly Dictionary<string,string> AbTests=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        public bool HasAnyPurchase;
    }
    public static class RoomConfigConditions
    {
        static bool Number(string value,out long parsed)=>long.TryParse(value.Trim(),out parsed);
        public static bool CompareNumber(string condition,long value)
        {
            if(condition==null)return false;
            foreach(string op in new[]{">=<=",">=<", "><=", "><"})
                if(condition.StartsWith(op,StringComparison.Ordinal))
                {
                    var ends=condition.Substring(op.Length).Trim().Split(new[]{','},2);
                    if(ends.Length!=2 || !Number(ends[0],out long min) || !Number(ends[1],out long max))return false;
                    return (op.StartsWith(">=",StringComparison.Ordinal)?value>=min:value>min) &&
                        (op.EndsWith("<=",StringComparison.Ordinal)?value<=max:value<max);
                }
            foreach(string op in new[]{"<=",">=","<","=",">"})
                if(condition.StartsWith(op,StringComparison.Ordinal))
                {
                    if(!Number(condition.Substring(op.Length),out long threshold))return false;
                    return op=="<="?value<=threshold:op==">="?value>=threshold:op=="<"?value<threshold:op==">"?value>threshold:value==threshold;
                }
            return false;
        }
        static string StripEquality(string value,out bool negate)
        {
            negate=value.StartsWith("!=",StringComparison.Ordinal);
            return value.Substring(negate?2:value.StartsWith("=",StringComparison.Ordinal)?1:0);
        }
        public static bool CompareString(string condition,string actual)
        {
            if(condition==null)return false;
            var list=StripEquality(condition,out bool negate).Split(',');
            bool matches=list.Any(value=>string.Equals(value.Trim(),actual,StringComparison.OrdinalIgnoreCase));
            return negate?!matches:matches;
        }
        static bool AnyKey(string condition,Func<string,bool> contains)
        {
            var list=StripEquality(condition,out bool negate).Split(',');
            bool matches=list.Any(value=>value.Trim().Length>0 && contains(value.Trim()));
            return negate?!matches:matches;
        }
        static bool KeyValue(string condition,Func<string,string> lookup)
        {
            var value=StripEquality(condition,out bool negate);var parts=value.Split(new[]{':'},2);
            if(parts.Length!=2 || parts[0].Trim().Length==0)return false;
            return CompareString((negate?"!=":"=")+parts[1].Trim(),lookup(parts[0].Trim())??"");
        }
        public static bool Check(RoomConfigContext context,ConditionPair pair)
        {
            if(context==null || pair==null || pair.Type==null || pair.Value==null)return false;
            string value=pair.Value;
            switch(pair.Type.ToLower())
            {
                case "region":return CompareString(value,context.Region);
                case "os":return CompareString(value,context.Os);
                case "campaign_id":return CompareString(value,context.CampaignId);
                case "version":return long.TryParse(context.Version,out long version) && CompareNumber(value.Trim(),version);
                case "level":return CompareNumber(value,context.Level);
                case "install_date":return CompareNumber(value,context.InstallDate);
                case "interstitial_cpm":return CompareNumber(value,context.InterstitialCpm);
                case "is_payer":return CompareString(value,context.HasAnyPurchase?"true":"false");
                case "kvp_exists":return AnyKey(value,context.Pairs.ContainsKey);
                case "kvp":return KeyValue(value,key=>context.Pairs.TryGetValue(key,out var item)?item:"");
                case "userab":return AnyKey(value,context.AbTests.ContainsKey);
                case "userab_variant":return KeyValue(value,key=>context.AbTests.TryGetValue(key,out var item)?item:"");
                case "inventory":
                    if(context.Progress==null)return false;
                    string lower=value.ToLower();var state=context.Progress;
                    foreach(string key in new[]{"coins","lives","freezer","hammer","wand","brush"})
                        if(lower.StartsWith(key,StringComparison.Ordinal))
                        {
                            long amount=key=="coins"?state.coins:key=="lives"?state.lives:key=="freezer"?state.bonuses?.freezer??0:
                                key=="hammer"?state.bonuses?.hammer??0:key=="wand"?state.bonuses?.wand??0:state.bonuses?.brush??0;
                            return CompareNumber(value.Substring(key.Length),amount);
                        }
                    return false;
                default:return false;
            }
        }
        public static bool All(RoomConfigContext context,IEnumerable<ConditionPair> conditions)=>
            conditions!=null && conditions.All(pair=>Check(context,pair));
    }
}
