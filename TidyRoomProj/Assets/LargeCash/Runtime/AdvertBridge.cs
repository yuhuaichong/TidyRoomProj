using System;
using System.Collections;
using UnityEngine;
namespace LxHdCode {
public interface ICommerceAdvertSupplier {
    void PresentIncentivized(string slotEntry,bool forcedEntry,Action<AdvertVoucher> incentivized,Action<string> rejectedEntry);
}
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "AdvertisementGateway")]
public sealed class AdvertBridge : MonoBehaviour {
    public ICommerceAdvertSupplier Provider;
    public string Placement;
    public bool BusyEntry {get;private set;}
    public void PresentIncentivizedVoucher(bool forcedEntry,Action<AdvertVoucher> okEntry,Action<string> failEntry,bool emulate){
        if(BusyEntry){failEntry("Ad is already showing");return;}
        BusyEntry=true;bool endedEntry=false;
        void FinishEntryEntry(AdvertVoucher voucher,string issue){if(endedEntry)return;endedEntry=true;BusyEntry=false;if(voucher!=null)okEntry(voucher);else failEntry(issue??"Ad unavailable");}
        StartCoroutine(DeadlineEntry(()=>endedEntry,()=>FinishEntryEntry(null,"Ad timed out")));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(emulate){FinishEntryEntry(new AdvertVoucher{Source="explicit-qa",UnitId="qa-only"},null);return;}
#endif
        if(Provider==null){FinishEntryEntry(null,"Ad provider is not connected");return;}
        try{Provider.PresentIncentivized(Placement,forcedEntry,rEntry=>FinishEntryEntry(rEntry,null),eEntry=>FinishEntryEntry(null,eEntry));}catch(Exception exEntry){FinishEntryEntry(null,exEntry.Message);}
    }
    IEnumerator DeadlineEntry(Func<bool> doneEntryEntry,Action deadlineEntryEntry){float untilEntry=Time.realtimeSinceStartup+90;while(!doneEntryEntry()&&Time.realtimeSinceStartup<untilEntry)yield return null;if(!doneEntryEntry())deadlineEntryEntry();}
}
}
