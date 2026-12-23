using System;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomFailurePreview")]
public sealed class ChamberLossDisplay : MonoBehaviour
    {
        public Transform Tray;
        public SpriteRenderer TrayLeft,TrayRight;
        public Transform[] Slots;
        public SpriteRenderer[] Items;
        public Transform EgoRoot;
        public SpriteRenderer EgoBackground;
        public Transform[] EgoSlots;
        public Transform Arrow;
        public float SlotSpacing=.308f,IconMaxSize=.2372883f,TrayPadding=.333f,EgoPadding=.15f;
        public float PopInDuration=.25f,PopInStagger=.06f,WaitBeforeHop=.6f,HopDuration=.45f,HopPower=.8f,HopStagger=.18f;
        public float LandPunchDuration=.22f,HoldDuration=1.1f,PopOutDuration=.2f,WaitAfterPopOut=.25f;
        Transform[] hoppersEntry=Array.Empty<Transform>();
        Vector3[] startsEntry,endsEntry,scalesEntry,arrivalScales;
        float egoMiddle,arrowGapEntry,startedEntry;
        bool configuredEntry;
        public float Passed=>Time.time-startedEntry;
        public int DoneLoops=>configuredEntry && CycleTimespan>0?(int)(Passed/CycleTimespan):0;
        public int HopperTotal=>hoppersEntry.Length;
        public Transform HopperEntry(int offsetEntry)=>hoppersEntry[offsetEntry];
        public float EarliestHop=>PopInDuration+PopInStagger*Mathf.Max(0,hoppersEntry.Length-1)+WaitBeforeHop;
        public float PopOutsideBegin=>EarliestHop+HopStagger*Mathf.Max(0,hoppersEntry.Length-1)+HopDuration+LandPunchDuration+HoldDuration;
        public float CycleTimespan=>PopOutsideBegin+PopInStagger*Mathf.Max(0,hoppersEntry.Length-1)+PopOutDuration+WaitAfterPopOut;
        void Awake()
        {
            egoMiddle=EgoRoot.localPosition.x+EgoBackground.transform.localPosition.x*EgoRoot.localScale.x;
            arrowGapEntry=Arrow.localPosition.x-egoMiddle-EgoHalfBreadth();
        }
        float EgoHalfBreadth()=>EgoBackground.size.x*EgoBackground.transform.localScale.x*EgoRoot.localScale.x*.5f;
        public void SetupEntry(Sprite[] spritesEntry,Vector3[] objectScales,int enterSlots,int holdTotal)
        {
            if(configuredEntry)Use(0);
            float east=SlotSpacing*(enterSlots-1)*.5f;
            foreach(var halfEntry in new[]{TrayLeft,TrayRight})
            {var extent=halfEntry.size;extent.x=(TrayPadding+east)/Mathf.Abs(halfEntry.transform.localScale.x);halfEntry.size=extent;}
            for(int iEntry=0;iEntry<Slots.Length;iEntry++)
            {Slots[iEntry].gameObject.SetActive(iEntry<enterSlots);if(iEntry<enterSlots)Slots[iEntry].localPosition=Vector3.right*(SlotSpacing*iEntry-east);}
            for(int iEntry=0;iEntry<Items.Length;iEntry++)
            {
                Items[iEntry].gameObject.SetActive(iEntry<spritesEntry.Length);
                if(iEntry>=spritesEntry.Length)continue;
                Items[iEntry].sprite=spritesEntry[iEntry];Items[iEntry].transform.position=Slots[iEntry].position;Items[iEntry].transform.localScale=objectScales[iEntry];
            }
            int totalEntry=Mathf.Min(holdTotal,spritesEntry.Length);
            for(int iEntry=0;iEntry<EgoSlots.Length;iEntry++)
            {EgoSlots[iEntry].gameObject.SetActive(iEntry<totalEntry);EgoSlots[iEntry].localPosition=Vector3.right*(SlotSpacing*iEntry);}
            float middleEntryEntry=SlotSpacing*(totalEntry-1)*.5f;
            var location=EgoRoot.localPosition;location.x=egoMiddle-middleEntryEntry*EgoRoot.localScale.x;EgoRoot.localPosition=location;
            EgoBackground.gameObject.SetActive(totalEntry>0);
            var breadth=EgoBackground.size;breadth.x=EgoPadding+SlotSpacing*totalEntry;EgoBackground.size=breadth;
            location=EgoBackground.transform.localPosition;location.x=middleEntryEntry;EgoBackground.transform.localPosition=location;
            location=Arrow.localPosition;location.x=egoMiddle+EgoHalfBreadth()+arrowGapEntry;Arrow.localPosition=location;
            hoppersEntry=new Transform[totalEntry];startsEntry=new Vector3[totalEntry];endsEntry=new Vector3[totalEntry];scalesEntry=new Vector3[totalEntry];arrivalScales=new Vector3[totalEntry];
            for(int iEntry=0;iEntry<totalEntry;iEntry++)
            {
                hoppersEntry[iEntry]=Items[spritesEntry.Length-totalEntry+iEntry].transform;startsEntry[iEntry]=hoppersEntry[iEntry].localPosition;scalesEntry[iEntry]=hoppersEntry[iEntry].localScale;
                endsEntry[iEntry]=hoppersEntry[iEntry].parent.InverseTransformPoint(EgoSlots[iEntry].position);arrivalScales[iEntry]=EgoSlots[iEntry].localScale;
            }
            configuredEntry=true;startedEntry=Time.time;Use(0);
        }
        static float PhaseEntry(float moment,float begin,float timespan)=>Mathf.Clamp01((moment-begin)/Mathf.Max(.00001f,timespan));
        static float QuadEntry(float tEntry)=>1-(1-tEntry)*(1-tEntry);
        static float BackEntry(float tEntry){tEntry-=1;return 1+tEntry*tEntry*(2.70158f*tEntry+1.70158f);}
        static float WithinBack(float tEntry)=>tEntry*tEntry*(2.70158f*tEntry-1.70158f);
        public static float ArrivalPunch(float moment,float timespan)
        {
            if(moment<=0 || moment>=timespan)return 0;
            float earliest=timespan/3;
            return moment<earliest?QuadEntry(moment/earliest):1-QuadEntry((moment-earliest)/(timespan-earliest));
        }
        public static Vector3 JumpEntry(Vector3 usingEntry,Vector3 toward,float advance,float powerEntry)
        {
            float travelEntry=(1-Mathf.Cos(Mathf.PI*Mathf.Clamp01(advance)))*.5f;
            var spot=Vector3.Lerp(usingEntry,toward,travelEntry);
            spot.y=Mathf.Lerp(usingEntry.y,toward.y,QuadEntry(travelEntry))+4*powerEntry*travelEntry*(1-travelEntry);return spot;
        }
        void Use(float moment)
        {
            for(int iEntry=0;iEntry<hoppersEntry.Length;iEntry++)
            {
                float hopOn=EarliestHop+HopStagger*iEntry,landOn=hopOn+HopDuration;
                float jumpEntry=PhaseEntry(moment,hopOn,HopDuration);
                hoppersEntry[iEntry].localPosition=JumpEntry(startsEntry[iEntry],endsEntry[iEntry],jumpEntry,HopPower);
                float punchEntry=ArrivalPunch(moment-landOn,LandPunchDuration);
                float sizeEntry=moment<PopOutsideBegin+PopInStagger*iEntry?BackEntry(PhaseEntry(moment,PopInStagger*iEntry,PopInDuration)):
                    1-WithinBack(PhaseEntry(moment,PopOutsideBegin+PopInStagger*iEntry,PopOutDuration));
                hoppersEntry[iEntry].localScale=scalesEntry[iEntry]*sizeEntry*(1+.15f*punchEntry);
                EgoSlots[iEntry].localScale=arrivalScales[iEntry]*(1+.12f*punchEntry);
            }
        }
        void Update(){if(configuredEntry && hoppersEntry.Length>0)Use(Mathf.Repeat(Passed,CycleTimespan));}
        void OnEnable(){if(configuredEntry){startedEntry=Time.time;Use(0);}}
        void OnDisable(){if(configuredEntry)Use(0);}
    }
}
