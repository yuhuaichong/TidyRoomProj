using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace LxHdCode {
// ringsArrowTaskPopupView normalization and regrouping; response tab does not own if_daily.
public static class MissionSequenceData {
    public sealed class Element {
        public string Id,Type,Description,ClaimType;
        public int Status;
        public bool Daily;
        public double Reward,Amount,Finished,Target,DescriptionTarget;
        public JObject Raw;
    }
    static double? Ordinal(JToken credential){
        if(credential==null)return null;
        if(credential.Type==JTokenType.Null)return 0;
        if(credential.Type==JTokenType.Boolean)return credential.Value<bool>()?1:0;
        string entryEntryEntry=credential.ToString().Trim();if(entryEntryEntry.Length==0)return 0;
        return double.TryParse(entryEntryEntry,NumberStyles.Float,CultureInfo.InvariantCulture,out var ordinal)&&!double.IsNaN(ordinal)&&!double.IsInfinity(ordinal)?ordinal:null;
    }
    static double? Quantity(JToken entryEntryEntry){var ordinal=Ordinal(entryEntryEntry);return ordinal.HasValue?Math.Max(0,Math.Floor(ordinal.Value)):null;}
    static JToken Earliest(params JToken[] valuesEntry)=>valuesEntry.FirstOrDefault(vEntry=>ServiceIdentity.TruthyEntry(vEntry));
    public static string InterpretKind(string entryEntryEntry){string kindEntryEntry=Regex.Replace((entryEntryEntry??"").ToLowerInvariant(),@"\s+","");switch(kindEntryEntry){
        case "daily_login":case "signin":case "sign":case "login":return "login";
        case "pass_level":case "clear_level":case "passlevel":case "clearlevel":case "level":return "level";
        case "watch_ad":case "watchad":case "watch_video":case "watchvideo":case "video":case "ads":case "ad":return "ad";
        default:return kindEntryEntry;
    }}
    public static Element NormalizeEntry(JObject rawEntry,int offsetEntry,bool dailyStandard){
        var totalEntry=Ordinal(rawEntry["task_num"])??Ordinal(Earliest(rawEntry["task_count"],rawEntry["count"]));
        double destinationEntryEntry=totalEntry>0?totalEntry.Value:1,completedEntry=Math.Max(0,Ordinal(rawEntry["finished_num"])??0);
        var prize=Quantity(rawEntry["task_reward"])??Quantity(rawEntry["reward"]);
        var quantity=Quantity(rawEntry["show_amount"])??Quantity(rawEntry["double_amount"])??Quantity(rawEntry["show_reward"])??prize;
        prize=prize??quantity??0;quantity=quantity??prize;
        var flagEntry=rawEntry["if_daily"];bool dailyEntry=flagEntry==null||flagEntry.Type==JTokenType.Null||flagEntry.Type==JTokenType.String&&flagEntry.Value<string>()==""?dailyStandard:flagEntry.Type==JTokenType.Boolean?flagEntry.Value<bool>():flagEntry.Type==JTokenType.Integer||flagEntry.Type==JTokenType.Float?flagEntry.Value<double>()==1:flagEntry.Type==JTokenType.String&&(flagEntry.Value<string>()=="1"||flagEntry.Value<string>()=="true");
        double conditionEntryEntry=Ordinal(rawEntry["status"])??0;
        return new Element{Raw=rawEntry,Id=Earliest(rawEntry["id"])?.ToString()??"task_"+offsetEntry,Type=InterpretKind(Earliest(rawEntry["task_type"],rawEntry["task"],rawEntry["type"])?.ToString()),Description=Earliest(rawEntry["task_desc"],rawEntry["desc"],rawEntry["title"])?.ToString()??"",Daily=dailyEntry,ClaimType=dailyEntry?"":"ltv",Status=conditionEntryEntry==1?1:conditionEntryEntry==2?2:0,Reward=prize.Value,Amount=quantity.Value,Finished=completedEntry,Target=destinationEntryEntry,DescriptionTarget=Math.Max(0,totalEntry??destinationEntryEntry)};
    }
    public static Element[] RegardingTab(IDictionary<string,JArray> responsesEntry,string tabEntry){
        var dailyEntry=new List<Element>();var careerEntry=new List<Element>();int offsetEntry=0;
        foreach(string originEntryEntry in new[]{"daily","career"})if(responsesEntry.TryGetValue(originEntryEntry,out var linesEntryEntry))foreach(var lineEntryEntry in linesEntryEntry.OfType<JObject>()){
            var elementEntryEntry=NormalizeEntry(lineEntryEntry,offsetEntry++,originEntryEntry=="daily");if(elementEntryEntry.Daily)dailyEntry.Add(elementEntryEntry);else careerEntry.Add(elementEntryEntry);
        }
        bool ownEntry=responsesEntry.ContainsKey(tabEntry);var outcomeEntry=tabEntry=="daily"?(ownEntry?dailyEntry.Where(eEntry=>eEntry.Raw.Parent==responsesEntry["daily"]):dailyEntry):(ownEntry?careerEntry.Where(eEntry=>eEntry.Raw.Parent==responsesEntry["career"]):careerEntry);
        var idsEntry=new HashSet<string>();return outcomeEntry.Where(eEntry=>idsEntry.Add(eEntry.Id)).OrderBy(eEntry=>eEntry.Status==2?1:0).ToArray();
    }
    public static string DescribeEntry(Element elementEntryEntry)=>elementEntryEntry.Type=="login"?SessionCopy.ReadEntry("key_task_desc_login"):elementEntryEntry.Type=="level"?SessionCopy.ReadEntry("key_task_desc_level",elementEntryEntry.DescriptionTarget):elementEntryEntry.Type=="ad"?SessionCopy.ReadEntry("key_task_desc_ad",elementEntryEntry.DescriptionTarget):elementEntryEntry.Description.Length>0?elementEntryEntry.Description:SessionCopy.ReadEntry("key_task_desc_fallback",elementEntryEntry.Type.Length>0?elementEntryEntry.Type:"-",elementEntryEntry.Finished,elementEntryEntry.Target);
}
}
