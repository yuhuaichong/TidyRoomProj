using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LxHdCode {
// Table values are dollars; all game/API/save amounts are integer cents.
public static class FundsPeriodPrizes {
    static JArray linesEntryEntry;
    public static JArray Lines {
        get {
            if(linesEntryEntry==null){
                var assetEntry=Resources.Load<TextAsset>("LargeCash/GameData/MoneyInterval");
                if(!assetEntry)throw new InvalidOperationException("MoneyInterval configuration is missing.");
                linesEntryEntry=(JArray)JObject.Parse(assetEntry.text)["rows"];
                if(linesEntryEntry==null||linesEntryEntry.Count!=19||linesEntryEntry.OfType<JObject>().Select(rEntry=>rEntry.Value<int>("sn")).Distinct().Count()!=19)
                    throw new InvalidOperationException("MoneyInterval must contain sn 0 through 18.");
            }
            return (JArray)linesEntryEntry.DeepClone();
        }
    }
    public static JObject SelectLine(decimal balanceCentsEntry){
        decimal gapEntry=500m-balanceCentsEntry/100m;
        var tableEntry=Lines.OfType<JObject>();
        var lineEntryEntry=gapEntry>300m?tableEntry.Single(rEntry=>rEntry.Value<int>("sn")==0):gapEntry<=0m?tableEntry.Single(rEntry=>rEntry.Value<int>("sn")==18):
            tableEntry.SingleOrDefault(rEntry=>rEntry.Value<decimal>("moneyMin")<gapEntry&&gapEntry<=rEntry.Value<decimal>("moneyMax"));
        return lineEntryEntry??throw new InvalidOperationException("No MoneyInterval row matches the withdrawal gap.");
    }
    public static int OrdinaryCentsEntry(int sampledCentsEntry)=>Math.Max(1,(int)decimal.Round(sampledCentsEntry/3m,0,MidpointRounding.AwayFromZero));
    public static int EliminationCentsEntry(decimal balanceCentsEntry,Func<int,int,int> sampleEntryEntry=null)=>SampleEntryEntry(SelectLine(balanceCentsEntry),"SE",sampleEntryEntry);
    // Optional sampler is used only by deterministic rule checks. Unity's integer
    // random upper bound is exclusive, so add one to include the designer maximum.
    public static JObject QuoteEntry(decimal balanceCentsEntry,bool passedEntryEntry,Func<int,int,int> sampleEntryEntry=null){
        var lineEntryEntry=SelectLine(balanceCentsEntry);string prefixEntry=passedEntryEntry?"LS":"LR";
        int centsEntry=SampleEntryEntry(lineEntryEntry,prefixEntry,sampleEntryEntry);
        return new JObject{{"switch_reward",OrdinaryCentsEntry(centsEntry)},{"double_reward",centsEntry},{"money_interval_sn",lineEntryEntry["sn"].DeepClone()},{"money_interval_kind",prefixEntry}};
    }
    static int SampleEntryEntry(JObject lineEntryEntry,string prefixEntry,Func<int,int,int> sampleEntryEntry){
        decimal minimumEntry=lineEntryEntry.Value<decimal>(prefixEntry+"Min"),maximumEntry=lineEntryEntry.Value<decimal>(prefixEntry+"Max");
        if(minimumEntry>maximumEntry)throw new InvalidOperationException("MoneyInterval sn="+lineEntryEntry.Value<int>("sn")+" has an inverted "+prefixEntry+" range.");
        int lowEntry=Math.Max(1,(int)decimal.Ceiling(minimumEntry*100m)),highEntry=Math.Max(1,(int)decimal.Floor(maximumEntry*100m));
        if(lowEntry>highEntry)throw new InvalidOperationException("MoneyInterval contains no cent value in the reward range.");
        int centsEntry=(sampleEntryEntry??UnityEngine.Random.Range)(lowEntry,checked(highEntry+1));
        if(centsEntry<lowEntry||centsEntry>highEntry)throw new InvalidOperationException("Reward sampler returned an out-of-range value.");
        return centsEntry;
    }
}
}
