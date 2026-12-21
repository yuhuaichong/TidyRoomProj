using System;
using System.Collections.Generic;
using UnityEngine;
namespace LargeCash {
// UIMgr.waitCount and ringsWaitingUI: one blocking overlay, paired request holds.
public sealed class WaitingOverlay : MonoBehaviour {
    public RectTransform spinner;
    readonly List<Lease> leases=new List<Lease>();
    sealed class Lease : IDisposable {
        public WaitingOverlay view;public Transform owner;
        public void Dispose(){if(view)view.Release(this);view=null;}
    }
    public IDisposable Acquire(Transform owner){var lease=new Lease{view=this,owner=owner};leases.Add(lease);return lease;}
    void Release(Lease lease){leases.Remove(lease);if(leases.Count==0){gameObject.SetActive(false);Destroy(gameObject);}}
    void Update(){for(int i=leases.Count-1;i>=0;i--)if(!leases[i].owner||!leases[i].owner.gameObject.activeInHierarchy)leases[i].Dispose();if(spinner)spinner.Rotate(0,0,-240*Time.unscaledDeltaTime);}
}
}
