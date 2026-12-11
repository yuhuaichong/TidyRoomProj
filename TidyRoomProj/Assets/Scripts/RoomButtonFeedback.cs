using UnityEngine;

namespace TidyRoom
{
    // Visual part of the release CustomButton; click routing remains in RoomGame.
    public sealed class RoomButtonFeedback : MonoBehaviour
    {
        public Transform buttonRoot,hitTransform;
        public Vector3 hitCenter,hitSize;
        public float scaleDown=.95f,duration=.1f;
        Vector3 resting;
        float elapsed;
        bool pressing,initialized;
        void Awake()
        {if(buttonRoot){resting=buttonRoot.localScale;initialized=true;}}
        public bool Contains(Vector3 world)
        {
            if(!isActiveAndEnabled || !hitTransform || !buttonRoot)return false;
            var point=hitTransform.InverseTransformPoint(world)-hitCenter;
            return Mathf.Abs(point.x)<=hitSize.x*.5f && Mathf.Abs(point.y)<=hitSize.y*.5f;
        }
        public float HitArea=>hitTransform?Mathf.Abs(hitSize.x*hitSize.y*hitTransform.lossyScale.x*hitTransform.lossyScale.y):float.MaxValue;
        public void Press()
        {
            if(!buttonRoot)return;
            if(!initialized){resting=buttonRoot.localScale;initialized=true;}
            buttonRoot.localScale=resting;elapsed=0;pressing=true;
        }
        public void Release()
        {pressing=false;if(initialized && buttonRoot)buttonRoot.localScale=resting;}
        void Update()
        {
            if(!pressing || !buttonRoot)return;
            elapsed+=Time.deltaTime;
            float t=duration>0?Mathf.Clamp01(elapsed/duration):1;
            buttonRoot.localScale=resting*Mathf.Lerp(1,scaleDown,1-(1-t)*(1-t));
        }
        void OnDisable()=>Release();
    }
    public sealed partial class RoomGame
    {
        RoomButtonFeedback pressedButton;
        void BeginButtonPress(Vector2 screen)
        {
            ReleaseButtonPress();
            if(coinCollection || pendingInterstitial!=null)return;
            var root=modal?modal:profileGuide?profileGuide:home?home:levelView;
            var world=roomCamera.ScreenToWorldPoint(screen);
            foreach(var candidate in root.GetComponentsInChildren<RoomButtonFeedback>())
                if(candidate.Contains(world) && (!pressedButton || candidate.HitArea<pressedButton.HitArea))pressedButton=candidate;
            if(pressedButton)pressedButton.Press();
        }
        void ReleaseButtonPress()
        {if(pressedButton)pressedButton.Release();pressedButton=null;}
    }
}
