using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LargeCash {
// Table values are dollars; all game/API/save amounts are integer cents.
public static class MoneyIntervalRewards {
    static JArray rows;
    public static JArray Rows {
        get {
            if(rows==null){
                var asset=Resources.Load<TextAsset>("LargeCash/GameData/MoneyInterval");
                if(!asset)throw new InvalidOperationException("MoneyInterval configuration is missing.");
                rows=(JArray)JObject.Parse(asset.text)["rows"];
                if(rows==null||rows.Count!=19||rows.OfType<JObject>().Select(r=>r.Value<int>("sn")).Distinct().Count()!=19)
                    throw new InvalidOperationException("MoneyInterval must contain sn 0 through 18.");
            }
            return (JArray)rows.DeepClone();
        }
    }
    public static JObject SelectRow(decimal balanceCents){
        decimal gap=500m-balanceCents/100m;
        var table=Rows.OfType<JObject>();
        var row=gap>300m?table.Single(r=>r.Value<int>("sn")==0):gap<=0m?table.Single(r=>r.Value<int>("sn")==18):
            table.SingleOrDefault(r=>r.Value<decimal>("moneyMin")<gap&&gap<=r.Value<decimal>("moneyMax"));
        return row??throw new InvalidOperationException("No MoneyInterval row matches the withdrawal gap.");
    }
    public static int OrdinaryCents(int sampledCents)=>Math.Max(1,(int)decimal.Round(sampledCents/3m,0,MidpointRounding.AwayFromZero));
    public static int EliminationCents(decimal balanceCents,Func<int,int,int> sample=null)=>Sample(SelectRow(balanceCents),"SE",sample);
    // Optional sampler is used only by deterministic rule checks. Unity's integer
    // random upper bound is exclusive, so add one to include the designer maximum.
    public static JObject Quote(decimal balanceCents,bool passed,Func<int,int,int> sample=null){
        var row=SelectRow(balanceCents);string prefix=passed?"LS":"LR";
        int cents=Sample(row,prefix,sample);
        return new JObject{{"switch_reward",OrdinaryCents(cents)},{"double_reward",cents},{"money_interval_sn",row["sn"].DeepClone()},{"money_interval_kind",prefix}};
    }
    static int Sample(JObject row,string prefix,Func<int,int,int> sample){
        decimal min=row.Value<decimal>(prefix+"Min"),max=row.Value<decimal>(prefix+"Max");
        if(min>max)throw new InvalidOperationException("MoneyInterval sn="+row.Value<int>("sn")+" has an inverted "+prefix+" range.");
        int low=Math.Max(1,(int)decimal.Ceiling(min*100m)),high=Math.Max(1,(int)decimal.Floor(max*100m));
        if(low>high)throw new InvalidOperationException("MoneyInterval contains no cent value in the reward range.");
        int cents=(sample??UnityEngine.Random.Range)(low,checked(high+1));
        if(cents<low||cents>high)throw new InvalidOperationException("Reward sampler returned an out-of-range value.");
        return cents;
    }
}
}
