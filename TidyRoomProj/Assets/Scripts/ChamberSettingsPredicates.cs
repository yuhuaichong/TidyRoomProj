using System;
using System.Collections.Generic;
using System.Linq;
using LxHdCode.ServerProtocol;

namespace LxHdCode
{
    public sealed class ChamberSettingsContext
    {
        public string Region="",Version="86",Os="Android",CampaignId="";
        public long Level,InstallDate,InterstitialCpm;
        public ChamberAdvance Progress;
        public readonly Dictionary<string,string> PairsEntry=new Dictionary<string,string>(StringComparer.Ordinal);
        public readonly Dictionary<string,string> AbTestsEntry=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        public bool HasAnyPurchase;
    }
    public static class ChamberSettingsPredicates
    {
        static bool Ordinal(string entryEntryEntry,out long parsedEntry)=>long.TryParse(entryEntryEntry.Trim(),out parsedEntry);
        public static bool ContrastOrdinal(string conditionEntry,long entryEntryEntry)
        {
            if(conditionEntry==null)return false;
            foreach(string opEntry in new[]{">=<=",">=<", "><=", "><"})
                if(conditionEntry.StartsWith(opEntry,StringComparison.Ordinal))
                {
                    var endsEntry=conditionEntry.Substring(opEntry.Length).Trim().Split(new[]{','},2);
                    if(endsEntry.Length!=2 || !Ordinal(endsEntry[0],out long minimumEntry) || !Ordinal(endsEntry[1],out long maximumEntry))return false;
                    return (opEntry.StartsWith(">=",StringComparison.Ordinal)?entryEntryEntry>=minimumEntry:entryEntryEntry>minimumEntry) &&
                        (opEntry.EndsWith("<=",StringComparison.Ordinal)?entryEntryEntry<=maximumEntry:entryEntryEntry<maximumEntry);
                }
            foreach(string opEntry in new[]{"<=",">=","<","=",">"})
                if(conditionEntry.StartsWith(opEntry,StringComparison.Ordinal))
                {
                    if(!Ordinal(conditionEntry.Substring(opEntry.Length),out long boundaryEntryEntry))return false;
                    return opEntry=="<="?entryEntryEntry<=boundaryEntryEntry:opEntry==">="?entryEntryEntry>=boundaryEntryEntry:opEntry=="<"?entryEntryEntry<boundaryEntryEntry:opEntry==">"?entryEntryEntry>boundaryEntryEntry:entryEntryEntry==boundaryEntryEntry;
                }
            return false;
        }
        static string StripEqualityEntry(string entryEntryEntry,out bool negateEntry)
        {
            negateEntry=entryEntryEntry.StartsWith("!=",StringComparison.Ordinal);
            return entryEntryEntry.Substring(negateEntry?2:entryEntryEntry.StartsWith("=",StringComparison.Ordinal)?1:0);
        }
        public static bool ContrastLiteral(string conditionEntry,string actualEntry)
        {
            if(conditionEntry==null)return false;
            var sequenceEntryEntry=StripEqualityEntry(conditionEntry,out bool negateEntry).Split(',');
            bool matchesEntry=sequenceEntryEntry.Any(entryEntryEntry=>string.Equals(entryEntryEntry.Trim(),actualEntry,StringComparison.OrdinalIgnoreCase));
            return negateEntry?!matchesEntry:matchesEntry;
        }
        static bool AnyCode(string conditionEntry,Func<string,bool> containsEntry)
        {
            var sequenceEntryEntry=StripEqualityEntry(conditionEntry,out bool negateEntry).Split(',');
            bool matchesEntry=sequenceEntryEntry.Any(entryEntryEntry=>entryEntryEntry.Trim().Length>0 && containsEntry(entryEntryEntry.Trim()));
            return negateEntry?!matchesEntry:matchesEntry;
        }
        static bool CodeEntry(string conditionEntry,Func<string,string> lookupEntry)
        {
            var entryEntryEntry=StripEqualityEntry(conditionEntry,out bool negateEntry);var partsEntry=entryEntryEntry.Split(new[]{':'},2);
            if(partsEntry.Length!=2 || partsEntry[0].Trim().Length==0)return false;
            return ContrastLiteral((negateEntry?"!=":"=")+partsEntry[1].Trim(),lookupEntry(partsEntry[0].Trim())??"");
        }
        public static bool Inspect(ChamberSettingsContext contextEntry,ConditionPairEntry pairEntryEntry)
        {
            if(contextEntry==null || pairEntryEntry==null || pairEntryEntry.KindEntry==null || pairEntryEntry.EntryEntryEntry==null)return false;
            string entryEntryEntry=pairEntryEntry.EntryEntryEntry;
            switch(pairEntryEntry.KindEntry.ToLower())
            {
                case "region":return ContrastLiteral(entryEntryEntry,contextEntry.Region);
                case "os":return ContrastLiteral(entryEntryEntry,contextEntry.Os);
                case "campaign_id":return ContrastLiteral(entryEntryEntry,contextEntry.CampaignId);
                case "version":return long.TryParse(contextEntry.Version,out long revisionEntryEntry) && ContrastOrdinal(entryEntryEntry.Trim(),revisionEntryEntry);
                case "level":return ContrastOrdinal(entryEntryEntry,contextEntry.Level);
                case "install_date":return ContrastOrdinal(entryEntryEntry,contextEntry.InstallDate);
                case "interstitial_cpm":return ContrastOrdinal(entryEntryEntry,contextEntry.InterstitialCpm);
                case "is_payer":return ContrastLiteral(entryEntryEntry,contextEntry.HasAnyPurchase?"true":"false");
                case "kvp_exists":return AnyCode(entryEntryEntry,contextEntry.PairsEntry.ContainsKey);
                case "kvp":return CodeEntry(entryEntryEntry,codeEntry=>contextEntry.PairsEntry.TryGetValue(codeEntry,out var objectEntry)?objectEntry:"");
                case "userab":return AnyCode(entryEntryEntry,contextEntry.AbTestsEntry.ContainsKey);
                case "userab_variant":return CodeEntry(entryEntryEntry,codeEntry=>contextEntry.AbTestsEntry.TryGetValue(codeEntry,out var objectEntry)?objectEntry:"");
                case "inventory":
                    if(contextEntry.Progress==null)return false;
                    string lowerEntryEntry=entryEntryEntry.ToLower();var statusEntry=contextEntry.Progress;
                    foreach(string codeEntry in new[]{"coins","lives","freezer","hammer","wand","brush"})
                        if(lowerEntryEntry.StartsWith(codeEntry,StringComparison.Ordinal))
                        {
                            long quantity=codeEntry=="coins"?statusEntry.coins:codeEntry=="lives"?statusEntry.lives:codeEntry=="freezer"?statusEntry.bonuses?.freezer??0:
                                codeEntry=="hammer"?statusEntry.bonuses?.hammer??0:codeEntry=="wand"?statusEntry.bonuses?.wand??0:statusEntry.bonuses?.brush??0;
                            return ContrastOrdinal(entryEntryEntry.Substring(codeEntry.Length),quantity);
                        }
                    return false;
                default:return false;
            }
        }
        public static bool AllEntry(ChamberSettingsContext contextEntry,IEnumerable<ConditionPairEntry> predicates)=>
            predicates!=null && predicates.All(pairEntryEntry=>Inspect(contextEntry,pairEntryEntry));
    }
}
