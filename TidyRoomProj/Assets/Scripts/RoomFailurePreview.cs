using System;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomFailurePreview : MonoBehaviour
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
        Transform[] hoppers=Array.Empty<Transform>();
        Vector3[] starts,ends,scales,landingScales;
        float egoCenter,arrowGap,started;
        bool configured;
        public float Elapsed=>Time.time-started;
        public int CompletedLoops=>configured && LoopDuration>0?(int)(Elapsed/LoopDuration):0;
        public int HopperCount=>hoppers.Length;
        public Transform Hopper(int index)=>hoppers[index];
        public float FirstHop=>PopInDuration+PopInStagger*Mathf.Max(0,hoppers.Length-1)+WaitBeforeHop;
        public float PopOutStart=>FirstHop+HopStagger*Mathf.Max(0,hoppers.Length-1)+HopDuration+LandPunchDuration+HoldDuration;
        public float LoopDuration=>PopOutStart+PopInStagger*Mathf.Max(0,hoppers.Length-1)+PopOutDuration+WaitAfterPopOut;
        void Awake()
        {
            egoCenter=EgoRoot.localPosition.x+EgoBackground.transform.localPosition.x*EgoRoot.localScale.x;
            arrowGap=Arrow.localPosition.x-egoCenter-EgoHalfWidth();
        }
        float EgoHalfWidth()=>EgoBackground.size.x*EgoBackground.transform.localScale.x*EgoRoot.localScale.x*.5f;
        public void Setup(Sprite[] sprites,Vector3[] itemScales,int openSlots,int reserveCount)
        {
            if(configured)Apply(0);
            float right=SlotSpacing*(openSlots-1)*.5f;
            foreach(var half in new[]{TrayLeft,TrayRight})
            {var size=half.size;size.x=(TrayPadding+right)/Mathf.Abs(half.transform.localScale.x);half.size=size;}
            for(int i=0;i<Slots.Length;i++)
            {Slots[i].gameObject.SetActive(i<openSlots);if(i<openSlots)Slots[i].localPosition=Vector3.right*(SlotSpacing*i-right);}
            for(int i=0;i<Items.Length;i++)
            {
                Items[i].gameObject.SetActive(i<sprites.Length);
                if(i>=sprites.Length)continue;
                Items[i].sprite=sprites[i];Items[i].transform.position=Slots[i].position;Items[i].transform.localScale=itemScales[i];
            }
            int count=Mathf.Min(reserveCount,sprites.Length);
            for(int i=0;i<EgoSlots.Length;i++)
            {EgoSlots[i].gameObject.SetActive(i<count);EgoSlots[i].localPosition=Vector3.right*(SlotSpacing*i);}
            float middle=SlotSpacing*(count-1)*.5f;
            var position=EgoRoot.localPosition;position.x=egoCenter-middle*EgoRoot.localScale.x;EgoRoot.localPosition=position;
            EgoBackground.gameObject.SetActive(count>0);
            var width=EgoBackground.size;width.x=EgoPadding+SlotSpacing*count;EgoBackground.size=width;
            position=EgoBackground.transform.localPosition;position.x=middle;EgoBackground.transform.localPosition=position;
            position=Arrow.localPosition;position.x=egoCenter+EgoHalfWidth()+arrowGap;Arrow.localPosition=position;
            hoppers=new Transform[count];starts=new Vector3[count];ends=new Vector3[count];scales=new Vector3[count];landingScales=new Vector3[count];
            for(int i=0;i<count;i++)
            {
                hoppers[i]=Items[sprites.Length-count+i].transform;starts[i]=hoppers[i].localPosition;scales[i]=hoppers[i].localScale;
                ends[i]=hoppers[i].parent.InverseTransformPoint(EgoSlots[i].position);landingScales[i]=EgoSlots[i].localScale;
            }
            configured=true;started=Time.time;Apply(0);
        }
        static float Phase(float time,float start,float duration)=>Mathf.Clamp01((time-start)/Mathf.Max(.00001f,duration));
        static float Quad(float t)=>1-(1-t)*(1-t);
        static float Back(float t){t-=1;return 1+t*t*(2.70158f*t+1.70158f);}
        static float InBack(float t)=>t*t*(2.70158f*t-1.70158f);
        public static float LandingPunch(float time,float duration)
        {
            if(time<=0 || time>=duration)return 0;
            float first=duration/3;
            return time<first?Quad(time/first):1-Quad((time-first)/(duration-first));
        }
        public static Vector3 Jump(Vector3 from,Vector3 to,float progress,float power)
        {
            float travel=(1-Mathf.Cos(Mathf.PI*Mathf.Clamp01(progress)))*.5f;
            var point=Vector3.Lerp(from,to,travel);
            point.y=Mathf.Lerp(from.y,to.y,Quad(travel))+4*power*travel*(1-travel);return point;
        }
        void Apply(float time)
        {
            for(int i=0;i<hoppers.Length;i++)
            {
                float hopAt=FirstHop+HopStagger*i,landAt=hopAt+HopDuration;
                float jump=Phase(time,hopAt,HopDuration);
                hoppers[i].localPosition=Jump(starts[i],ends[i],jump,HopPower);
                float punch=LandingPunch(time-landAt,LandPunchDuration);
                float scale=time<PopOutStart+PopInStagger*i?Back(Phase(time,PopInStagger*i,PopInDuration)):
                    1-InBack(Phase(time,PopOutStart+PopInStagger*i,PopOutDuration));
                hoppers[i].localScale=scales[i]*scale*(1+.15f*punch);
                EgoSlots[i].localScale=landingScales[i]*(1+.12f*punch);
            }
        }
        void Update(){if(configured && hoppers.Length>0)Apply(Mathf.Repeat(Elapsed,LoopDuration));}
        void OnEnable(){if(configured){started=Time.time;Apply(0);}}
        void OnDisable(){if(configured)Apply(0);}
    }
}
