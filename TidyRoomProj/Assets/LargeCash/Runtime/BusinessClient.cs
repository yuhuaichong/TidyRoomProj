using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LargeCash {
// Implement in the destination product. Never reuse the source app's account or host.
public interface IBusinessBackend {
    void Request(string route,JObject data,Action<JObject> success,Action<string> failure);
}
public sealed class BusinessClient : MonoBehaviour {
    public IBusinessBackend Backend;
    public string UserId {get;set;}="device";
    public bool Ready=>true;
    public GmTestSession TestSession {get;set;}
    public Coroutine Request(string route,JObject data,Action<JObject> ok,Action<string> fail=null)=>StartCoroutine(Send(route,data,ok,fail));
    IEnumerator Send(string route,JObject data,Action<JObject> ok,Action<string> fail){
        yield return null;
        if(Backend!=null){
            bool ended=false;JObject result=null;string error=null;
            Backend.Request(route,data,r=>{if(!ended){result=r;ended=true;}},e=>{if(!ended){error=e;ended=true;}});
            float deadline=Time.realtimeSinceStartup+25;
            while(!ended&&Time.realtimeSinceStartup<deadline)yield return null;
            ended=true;
            if(result?["code"]?.Value<int>()==1)ok(result);else fail?.Invoke(error??result?["message"]?.ToString()??"Request timed out");
            yield break;
        }
        JObject response=null;string localError=null;
        try{response=TestSession!=null?TestSession.Handle(route,data):LocalProgressStore.Handle(route,data);}
        catch(Exception ex){localError=ex.Message;}
        if(localError!=null)fail?.Invoke(localError);else if(response?["code"]?.Value<int>()!=1)fail?.Invoke(response?["message"]?.ToString()??"Request failed");else ok(response);
    }
}
// An explicit memory sandbox, separate from normal saved progress.
public sealed class GmTestSession {
    readonly JObject snapshot;
    public bool UseWithdrawalServiceFixture=>true;
    public GmTestSession(JObject state){snapshot=(JObject)state.DeepClone();}
    public JObject Handle(string route,JObject data)=>LocalProgressStore.HandleSnapshot(snapshot,route,data);
    public JObject User=>(JObject)Handle("UserInfo",null)["data"];
    public void ForfeitReward(){snapshot["rewardPending"]=false;}
}
public static class ServiceProfile {
    public static bool Truthy(JToken v)=>v!=null&&v.Type!=JTokenType.Null&&(v.Type==JTokenType.Boolean?v.Value<bool>():v.Type==JTokenType.Integer||v.Type==JTokenType.Float?v.Value<double>()!=0:v.Type!=JTokenType.String||v.Value<string>().Length>0);
}
public static class ServiceCrypto {
    public static string Hash(string text){using(var hash=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();}
}
}
