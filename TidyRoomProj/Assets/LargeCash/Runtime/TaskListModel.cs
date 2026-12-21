using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace LargeCash {
// ringsArrowTaskPopupView normalization and regrouping; response tab does not own if_daily.
public static class TaskListModel {
    public sealed class Entry {
        public string Id,Type,Description,ClaimType;
        public int Status;
        public bool Daily;
        public double Reward,Amount,Finished,Target,DescriptionTarget;
        public JObject Raw;
    }
    static double? Number(JToken token){
        if(token==null)return null;
        if(token.Type==JTokenType.Null)return 0;
        if(token.Type==JTokenType.Boolean)return token.Value<bool>()?1:0;
        string value=token.ToString().Trim();if(value.Length==0)return 0;
        return double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var number)&&!double.IsNaN(number)&&!double.IsInfinity(number)?number:null;
    }
    static double? Amount(JToken value){var number=Number(value);return number.HasValue?Math.Max(0,Math.Floor(number.Value)):null;}
    static JToken First(params JToken[] values)=>values.FirstOrDefault(v=>ServiceProfile.Truthy(v));
    public static string ParseType(string value){string type=Regex.Replace((value??"").ToLowerInvariant(),@"\s+","");switch(type){
        case "daily_login":case "signin":case "sign":case "login":return "login";
        case "pass_level":case "clear_level":case "passlevel":case "clearlevel":case "level":return "level";
        case "watch_ad":case "watchad":case "watch_video":case "watchvideo":case "video":case "ads":case "ad":return "ad";
        default:return type;
    }}
    public static Entry Normalize(JObject raw,int index,bool dailyDefault){
        var count=Number(raw["task_num"])??Number(First(raw["task_count"],raw["count"]));
        double target=count>0?count.Value:1,finished=Math.Max(0,Number(raw["finished_num"])??0);
        var reward=Amount(raw["task_reward"])??Amount(raw["reward"]);
        var amount=Amount(raw["show_amount"])??Amount(raw["double_amount"])??Amount(raw["show_reward"])??reward;
        reward=reward??amount??0;amount=amount??reward;
        var flag=raw["if_daily"];bool daily=flag==null||flag.Type==JTokenType.Null||flag.Type==JTokenType.String&&flag.Value<string>()==""?dailyDefault:flag.Type==JTokenType.Boolean?flag.Value<bool>():flag.Type==JTokenType.Integer||flag.Type==JTokenType.Float?flag.Value<double>()==1:flag.Type==JTokenType.String&&(flag.Value<string>()=="1"||flag.Value<string>()=="true");
        double status=Number(raw["status"])??0;
        return new Entry{Raw=raw,Id=First(raw["id"])?.ToString()??"task_"+index,Type=ParseType(First(raw["task_type"],raw["task"],raw["type"])?.ToString()),Description=First(raw["task_desc"],raw["desc"],raw["title"])?.ToString()??"",Daily=daily,ClaimType=daily?"":"ltv",Status=status==1?1:status==2?2:0,Reward=reward.Value,Amount=amount.Value,Finished=finished,Target=target,DescriptionTarget=Math.Max(0,count??target)};
    }
    public static Entry[] ForTab(IDictionary<string,JArray> responses,string tab){
        var daily=new List<Entry>();var career=new List<Entry>();int index=0;
        foreach(string source in new[]{"daily","career"})if(responses.TryGetValue(source,out var rows))foreach(var row in rows.OfType<JObject>()){
            var entry=Normalize(row,index++,source=="daily");if(entry.Daily)daily.Add(entry);else career.Add(entry);
        }
        bool own=responses.ContainsKey(tab);var result=tab=="daily"?(own?daily.Where(e=>e.Raw.Parent==responses["daily"]):daily):(own?career.Where(e=>e.Raw.Parent==responses["career"]):career);
        var ids=new HashSet<string>();return result.Where(e=>ids.Add(e.Id)).OrderBy(e=>e.Status==2?1:0).ToArray();
    }
    public static string Describe(Entry entry)=>entry.Type=="login"?GameText.Get("key_task_desc_login"):entry.Type=="level"?GameText.Get("key_task_desc_level",entry.DescriptionTarget):entry.Type=="ad"?GameText.Get("key_task_desc_ad",entry.DescriptionTarget):entry.Description.Length>0?entry.Description:GameText.Get("key_task_desc_fallback",entry.Type.Length>0?entry.Type:"-",entry.Finished,entry.Target);
}
}
