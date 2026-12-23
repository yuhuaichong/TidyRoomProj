using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LxHdCode {
// Implement in the destination product. Never reuse the source app's account or host.
public interface ICommerceBackend {
    void Query(string routeEntryEntry,JObject recordEntry,Action<JObject> acceptedEntry,Action<string> loss);
}
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "BusinessClient")]
public sealed class CommerceAgent : MonoBehaviour {
    public ICommerceBackend Backend;
    public string PlayerId {get;set;}="device";
    public bool Prepared=>true;
    public GmTrialConnection TrialConnection {get;set;}
    public Coroutine Query(string routeEntryEntry,JObject recordEntry,Action<JObject> okEntry,Action<string> failEntry=null)=>StartCoroutine(SendEntry(routeEntryEntry,recordEntry,okEntry,failEntry));
    IEnumerator SendEntry(string routeEntryEntry,JObject recordEntry,Action<JObject> okEntry,Action<string> failEntry){
        yield return null;
        if(Backend!=null){
            bool endedEntry=false;JObject outcomeEntry=null;string issue=null;
            Backend.Query(routeEntryEntry,recordEntry,rEntry=>{if(!endedEntry){outcomeEntry=rEntry;endedEntry=true;}},eEntry=>{if(!endedEntry){issue=eEntry;endedEntry=true;}});
            float deadlineEntry=Time.realtimeSinceStartup+25;
            while(!endedEntry&&Time.realtimeSinceStartup<deadlineEntry)yield return null;
            endedEntry=true;
            if(outcomeEntry?["code"]?.Value<int>()==1)okEntry(outcomeEntry);else failEntry?.Invoke(issue??outcomeEntry?["message"]?.ToString()??"Request timed out");
            yield break;
        }
        JObject reply=null;string deviceIssue=null;
        try{reply=TrialConnection!=null?TrialConnection.HandleEntry(routeEntryEntry,recordEntry):DeviceAdvanceRepository.HandleEntry(routeEntryEntry,recordEntry);}
        catch(Exception exEntry){deviceIssue=exEntry.Message;}
        if(deviceIssue!=null)failEntry?.Invoke(deviceIssue);else if(reply?["code"]?.Value<int>()!=1)failEntry?.Invoke(reply?["message"]?.ToString()??"Request failed");else okEntry(reply);
    }
}
// An explicit memory sandbox, separate from normal saved progress.
public sealed class GmTrialConnection {
    readonly JObject checkpointEntryEntry;
    public bool EnableRedemptionServiceFixture=>true;
    public GmTrialConnection(JObject statusEntry){checkpointEntryEntry=(JObject)statusEntry.DeepClone();}
    public JObject HandleEntry(string routeEntryEntry,JObject recordEntry)=>DeviceAdvanceRepository.HandleCheckpoint(checkpointEntryEntry,routeEntryEntry,recordEntry);
    public JObject Player=>(JObject)HandleEntry("UserInfo",null)["data"];
    public void ForfeitPrize(){checkpointEntryEntry["rewardPending"]=false;}
}
public static class ServiceIdentity {
    public static bool TruthyEntry(JToken vEntry)=>vEntry!=null&&vEntry.Type!=JTokenType.Null&&(vEntry.Type==JTokenType.Boolean?vEntry.Value<bool>():vEntry.Type==JTokenType.Integer||vEntry.Type==JTokenType.Float?vEntry.Value<double>()!=0:vEntry.Type!=JTokenType.String||vEntry.Value<string>().Length>0);
}
public static class ServiceCryptoEntry {
    public static string Digest(string copyEntry){using(var digest=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(digest.ComputeHash(System.Text.Encoding.UTF8.GetBytes(copyEntry))).Replace("-","").ToLowerInvariant();}
}
}
