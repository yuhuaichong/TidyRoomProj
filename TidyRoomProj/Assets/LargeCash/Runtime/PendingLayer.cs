using System;
using System.Collections.Generic;
using UnityEngine;
namespace LxHdCode {
// UIMgr.waitCount and ringsWaitingUI: one blocking overlay, paired request holds.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WaitingOverlay")]
public sealed class PendingLayer : MonoBehaviour {
    public RectTransform spinner;
    readonly List<LeaseEntry> leasesEntry=new List<LeaseEntry>();
    sealed class LeaseEntry : IDisposable {
        public PendingLayer view;public Transform owner;
        public void Dispose(){if(view)view.Free(this);view=null;}
    }
    public IDisposable AcquireEntry(Transform ownerEntry){var leaseEntry=new LeaseEntry{view=this,owner=ownerEntry};leasesEntry.Add(leaseEntry);return leaseEntry;}
    void Free(LeaseEntry leaseEntry){leasesEntry.Remove(leaseEntry);if(leasesEntry.Count==0){gameObject.SetActive(false);Destroy(gameObject);}}
    void Update(){for(int iEntry=leasesEntry.Count-1;iEntry>=0;iEntry--)if(!leasesEntry[iEntry].owner||!leasesEntry[iEntry].owner.gameObject.activeInHierarchy)leasesEntry[iEntry].Dispose();if(spinner)spinner.Rotate(0,0,-240*Time.unscaledDeltaTime);}
}
}
