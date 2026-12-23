using UnityEngine;

namespace LxHdCode
{
    // Visual part of the release CustomButton; click routing remains in RoomGame.
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomButtonFeedback")]
public sealed class ChamberControlResponse : MonoBehaviour
    {
        public Transform buttonRoot,hitTransform;
        public Vector3 hitCenter,hitSize;
        public float scaleDown=.95f,duration=.1f;
        Vector3 restingEntry;
        float passedEntry;
        bool pressingEntry,initializedEntry;
        void Awake()
        {if(buttonRoot){restingEntry=buttonRoot.localScale;initializedEntry=true;}}
        public bool ContainsEntry(Vector3 sceneEntryEntry)
        {
            if(!isActiveAndEnabled || !hitTransform || !buttonRoot)return false;
            var spot=hitTransform.InverseTransformPoint(sceneEntryEntry)-hitCenter;
            return Mathf.Abs(spot.x)<=hitSize.x*.5f && Mathf.Abs(spot.y)<=hitSize.y*.5f;
        }
        public float HitRegion=>hitTransform?Mathf.Abs(hitSize.x*hitSize.y*hitTransform.lossyScale.x*hitTransform.lossyScale.y):float.MaxValue;
        public void Push()
        {
            if(!buttonRoot)return;
            if(!initializedEntry){restingEntry=buttonRoot.localScale;initializedEntry=true;}
            buttonRoot.localScale=restingEntry;passedEntry=0;pressingEntry=true;
        }
        public void Free()
        {pressingEntry=false;if(initializedEntry && buttonRoot)buttonRoot.localScale=restingEntry;}
        void Update()
        {
            if(!pressingEntry || !buttonRoot)return;
            passedEntry+=Time.deltaTime;
            float tEntry=duration>0?Mathf.Clamp01(passedEntry/duration):1;
            buttonRoot.localScale=restingEntry*Mathf.Lerp(1,scaleDown,1-(1-tEntry)*(1-tEntry));
        }
        void OnDisable()=>Free();
    }
    public sealed partial class ChamberSession
    {
        ChamberControlResponse pressedControl;
        void BeginControlPush(Vector2 displayEntryEntryEntryEntry)
        {
            FreeControlPush();
            if(tokenGathering || queuedInterstitial!=null)return;
            var baseEntry=popupEntryEntry?popupEntryEntry:identityWalkthrough?identityWalkthrough:homeEntry?homeEntry:levelView;
            var sceneEntryEntry=roomCamera.ScreenToWorldPoint(displayEntryEntryEntryEntry);
            foreach(var candidateEntry in baseEntry.GetComponentsInChildren<ChamberControlResponse>())
                if(candidateEntry.ContainsEntry(sceneEntryEntry) && (!pressedControl || candidateEntry.HitRegion<pressedControl.HitRegion))pressedControl=candidateEntry;
            if(pressedControl)pressedControl.Push();
        }
        void FreeControlPush()
        {if(pressedControl)pressedControl.Free();pressedControl=null;}
    }
}
