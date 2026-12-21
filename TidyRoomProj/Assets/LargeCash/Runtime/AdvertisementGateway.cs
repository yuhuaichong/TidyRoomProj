using System;
using System.Collections;
using UnityEngine;
namespace LargeCash {
public interface ICommercialAdProvider {
    void ShowRewarded(string placement,bool forced,Action<AdReceipt> rewarded,Action<string> failed);
}
public sealed class AdvertisementGateway : MonoBehaviour {
    public ICommercialAdProvider Provider;
    public string Placement;
    public bool Busy {get;private set;}
    public void ShowRewardedReceipt(bool forced,Action<AdReceipt> ok,Action<string> fail,bool simulate){
        if(Busy){fail("Ad is already showing");return;}
        Busy=true;bool ended=false;
        void Finish(AdReceipt receipt,string error){if(ended)return;ended=true;Busy=false;if(receipt!=null)ok(receipt);else fail(error??"Ad unavailable");}
        StartCoroutine(Deadline(()=>ended,()=>Finish(null,"Ad timed out")));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(simulate){Finish(new AdReceipt{Source="explicit-qa",UnitId="qa-only"},null);return;}
#endif
        if(Provider==null){Finish(null,"Ad provider is not connected");return;}
        try{Provider.ShowRewarded(Placement,forced,r=>Finish(r,null),e=>Finish(null,e));}catch(Exception ex){Finish(null,ex.Message);}
    }
    IEnumerator Deadline(Func<bool> done,Action timeout){float until=Time.realtimeSinceStartup+90;while(!done()&&Time.realtimeSinceStartup<until)yield return null;if(!done())timeout();}
}
}
