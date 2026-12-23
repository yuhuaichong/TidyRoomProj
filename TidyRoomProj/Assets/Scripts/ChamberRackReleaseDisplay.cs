using System;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomTrayUnlockPreview")]
public sealed class ChamberRackReleaseDisplay:MonoBehaviour
    {
        public SpriteRenderer TrayLeft,TrayRight;
        public Transform NewSlot;
        public SpriteRenderer Burst;
        public SpriteRenderer[] Streaks,Confetti;
        public Transform Badge;
        public float SlotSpacing=.308f,BurstScale=.3f;
        public const float CycleTimespan=3.22f;
        public float Passed=>Time.time-startedEntry;
        public int DoneLoops=>Mathf.FloorToInt(Passed/CycleTimespan);
        struct PoseEntry
        {
            public Transform View;
            public Vector3 Position,Scale;
            public Quaternion Rotation;
            public SpriteRenderer Sprite;
            public Color Color;
            public Vector2 Size;
            public PoseEntry(Transform panelEntry)
            {
                View=panelEntry;Position=panelEntry.localPosition;Scale=panelEntry.localScale;Rotation=panelEntry.localRotation;
                Sprite=panelEntry.GetComponent<SpriteRenderer>();Color=Sprite?Sprite.color:UnityEngine.Color.white;Size=Sprite?Sprite.size:Vector2.zero;
            }
            public void RestoreEntry()
            {
                if(!View)return;View.localPosition=Position;View.localScale=Scale;View.localRotation=Rotation;
                if(Sprite){Sprite.color=Color;Sprite.size=Size;}
            }
            public void AlphaEntry(float alphaEntry){var tintEntry=Color;tintEntry.a=alphaEntry;Sprite.color=tintEntry;}
        }
        PoseEntry west,east,slotEntryEntry,burstEntry,emblem;
        PoseEntry[] streaksEntry,confettiEntry;
        bool initializedEntry;
        float startedEntry,shortBreadth,shortXEntry;
        void OnEnable()
        {
            if(!initializedEntry)
            {
                west=new PoseEntry(TrayLeft.transform);east=new PoseEntry(TrayRight.transform);slotEntryEntry=new PoseEntry(NewSlot);
                burstEntry=new PoseEntry(Burst.transform);emblem=new PoseEntry(Badge);
                streaksEntry=Array.ConvertAll(Streaks,panelEntry=>new PoseEntry(panelEntry.transform));confettiEntry=Array.ConvertAll(Confetti,panelEntry=>new PoseEntry(panelEntry.transform));
                shortBreadth=west.Size.x-SlotSpacing*.5f/west.Scale.x;shortXEntry=west.Position.x-SlotSpacing*.5f;
                initializedEntry=true;
            }
            startedEntry=Time.time;EvaluateEntry(0);
        }
        void OnDisable()
        {
            if(!initializedEntry)return;
            west.RestoreEntry();east.RestoreEntry();slotEntryEntry.RestoreEntry();burstEntry.RestoreEntry();emblem.RestoreEntry();
            foreach(var poseEntry in streaksEntry)poseEntry.RestoreEntry();foreach(var poseEntry in confettiEntry)poseEntry.RestoreEntry();
        }
        void Update()=>EvaluateEntry(Passed);
        static float PhaseEntry(float moment,float begin,float timespan)=>Mathf.Clamp01((moment-begin)/timespan);
        static float QuadEntry(float tEntry)=>1-(1-tEntry)*(1-tEntry);
        static float CubicEntry(float tEntry)=>1-Mathf.Pow(1-tEntry,3);
        static float BackEntry(float tEntry,float overshootEntry){tEntry-=1;return 1+tEntry*tEntry*((overshootEntry+1)*tEntry+overshootEntry);}
        static float WithinBack(float tEntry)=>tEntry*tEntry*(2.70158f*tEntry-1.70158f);
        static float PopEntry(float moment,float begin,float timespan,float overshootEntry,float conceal,float concealTimespan)
        {
            if(moment<.001f)return 1-QuadEntry(PhaseEntry(moment,0,.001f));
            if(moment<begin)return 0;
            if(moment<conceal)return BackEntry(PhaseEntry(moment,begin,timespan),overshootEntry);
            return 1-WithinBack(PhaseEntry(moment,conceal,concealTimespan));
        }
        public static float EmblemPunch(float durationEntry)
        {
            // Native DOTween.Punch: three weighted OutQuad segments, elasticity .5, direction Z=20.
            if(durationEntry<=0 || durationEntry>=.5f)return 0;
            if(durationEntry<1f/12f)return 20*QuadEntry(durationEntry*12);
            if(durationEntry<.25f)return Mathf.LerpUnclamped(20,-20f/3f,QuadEntry((durationEntry-1f/12f)*6));
            return Mathf.LerpUnclamped(-20f/3f,0,QuadEntry((durationEntry-.25f)*4));
        }
        static void HalfEntry(SpriteRenderer panelEntry,float breadth,float xEntry)
        {
            var extent=panelEntry.size;extent.x=breadth;panelEntry.size=extent;
            var location=panelEntry.transform.localPosition;location.x=xEntry;panelEntry.transform.localPosition=location;
        }
        public void EvaluateEntry(float passedEntry)
        {
            if(!initializedEntry)return;
            float moment=Mathf.Repeat(Mathf.Max(0,passedEntry),CycleTimespan);
            float breadth,xEntry;
            if(moment<.001f)
            {float tEntry=QuadEntry(PhaseEntry(moment,0,.001f));breadth=Mathf.Lerp(west.Size.x,shortBreadth,tEntry);xEntry=Mathf.Lerp(west.Position.x,shortXEntry,tEntry);}
            else if(moment<.35f){breadth=shortBreadth;xEntry=shortXEntry;}
            else if(moment<2.7f)
            {float tEntry=BackEntry(PhaseEntry(moment,.35f,.35f),2.2f);breadth=Mathf.LerpUnclamped(shortBreadth,west.Size.x,tEntry);xEntry=Mathf.LerpUnclamped(shortXEntry,west.Position.x,tEntry);}
            else
            {float tEntry=Mathf.Pow(PhaseEntry(moment,2.7f,.22f),3);breadth=Mathf.Lerp(west.Size.x,shortBreadth,tEntry);xEntry=Mathf.Lerp(west.Position.x,shortXEntry,tEntry);}
            HalfEntry(TrayLeft,breadth,xEntry);HalfEntry(TrayRight,breadth,xEntry);
            NewSlot.localScale=slotEntryEntry.Scale*PopEntry(moment,.62f,.32f,2.5f,2.65f,.18f);
            Badge.localScale=emblem.Scale*PopEntry(moment,.87f,.3f,3,2.55f,.15f);
            Badge.localRotation=emblem.Rotation*Quaternion.Euler(0,0,EmblemPunch(moment-.87f));
            Burst.transform.localScale=moment<.62f?burstEntry.Scale:moment<1.02f?Vector3.LerpUnclamped(burstEntry.Scale,Vector3.one*BurstScale,CubicEntry(PhaseEntry(moment,.62f,.3f))):
                Vector3.Lerp(Vector3.one*BurstScale,Vector3.zero,QuadEntry(PhaseEntry(moment,1.02f,.001f)));
            burstEntry.AlphaEntry(moment<.62f?burstEntry.Color.a:moment<.72f?Mathf.Lerp(burstEntry.Color.a,1,QuadEntry(PhaseEntry(moment,.62f,.05f))):1-QuadEntry(PhaseEntry(moment,.72f,.28f)));
            for(int iEntry=0;iEntry<streaksEntry.Length;iEntry++)
            {
                var rayEntry=streaksEntry[iEntry];float begin=.35f+iEntry*.04f;
                float shiftEntry=moment<begin?0:moment<begin+.001f?Mathf.Lerp(0,-.15f,QuadEntry(PhaseEntry(moment,begin,.001f))):
                    moment<begin+.4f?Mathf.Lerp(-.15f,.35f,QuadEntry(PhaseEntry(moment,begin+.001f,.35f))):Mathf.Lerp(.35f,0,QuadEntry(PhaseEntry(moment,begin+.4f,.001f)));
                rayEntry.View.localPosition=rayEntry.Position+Vector3.right*shiftEntry;
                float alphaEntry=moment<begin?rayEntry.Color.a:moment<begin+.15f?Mathf.Lerp(rayEntry.Color.a,.9f,QuadEntry(PhaseEntry(moment,begin,.08f))):.9f*(1-QuadEntry(PhaseEntry(moment,begin+.15f,.2f)));
                rayEntry.AlphaEntry(alphaEntry);
            }
            for(int iEntry=0;iEntry<confettiEntry.Length;iEntry++)
            {
                var confettiEntryEntry=confettiEntry[iEntry];float begin=.67f+iEntry*.02f;
                Vector3 location;
                if(moment<.001f)location=Vector3.Lerp(confettiEntryEntry.Position,slotEntryEntry.Position,QuadEntry(PhaseEntry(moment,0,.001f)));
                else if(moment<begin)location=slotEntryEntry.Position;
                else
                {
                    float travelEntry=QuadEntry(PhaseEntry(moment,begin,.7f));
                    location=Vector3.Lerp(slotEntryEntry.Position,confettiEntryEntry.Position,travelEntry);
                    location.y=slotEntryEntry.Position.y+(confettiEntryEntry.Position.y-slotEntryEntry.Position.y)*QuadEntry(travelEntry)+.48f*travelEntry*(1-travelEntry);
                }
                confettiEntryEntry.View.localPosition=location;
                float sizeEntry=moment<.001f?1-QuadEntry(PhaseEntry(moment,0,.001f)):moment<begin?0:
                    moment<2.7f?QuadEntry(PhaseEntry(moment,begin,.15f)):1-QuadEntry(PhaseEntry(moment,2.7f,.001f));
                confettiEntryEntry.View.localScale=confettiEntryEntry.Scale*sizeEntry;
                confettiEntryEntry.View.localRotation=confettiEntryEntry.Rotation*Quaternion.Euler(0,0,360*QuadEntry(PhaseEntry(moment,begin,.9f)));
                confettiEntryEntry.AlphaEntry(moment<begin+.55f?confettiEntryEntry.Color.a:moment<2.7f?confettiEntryEntry.Color.a*(1-QuadEntry(PhaseEntry(moment,begin+.55f,.35f))):
                    Mathf.Lerp(0,1,QuadEntry(PhaseEntry(moment,2.7f,.001f))));
            }
        }
    }
}
