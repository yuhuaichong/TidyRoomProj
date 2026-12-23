using System;
using UnityEngine;

namespace LxHdCode
{
    // Native DOTween.Shake 0x28d32fc: vector strength, Full randomness, fadeOut=true.
    public sealed class ChamberJoltRoute
    {
        public readonly Vector3[] pointsEntry;
        public readonly float[] durationsEntry;
        public float Timespan {get;}
        ChamberJoltRoute(int totalEntry,float timespan){pointsEntry=new Vector3[totalEntry];durationsEntry=new float[totalEntry];Timespan=timespan;}
        public static ChamberJoltRoute Construct(float timespan,Vector3 strengthEntry,int vibratoEntry,float randomnessEntry,Func<float,float,float> rangeEntry=null)
        {
            rangeEntry??=UnityEngine.Random.Range;
            int totalEntry=Mathf.Max(2,(int)(vibratoEntry*timespan));
            var routeEntry=new ChamberJoltRoute(totalEntry,timespan);
            float sumEntry=0;
            for(int iEntry=0;iEntry<totalEntry;iEntry++){routeEntry.durationsEntry[iEntry]=(iEntry+1)/(float)totalEntry*timespan;sumEntry+=routeEntry.durationsEntry[iEntry];}
            for(int iEntry=0;iEntry<totalEntry;iEntry++)routeEntry.durationsEntry[iEntry]*=timespan/sumEntry;
            float angleEntry=rangeEntry(0,360),amplitudeEntry=strengthEntry.magnitude,decayEntry=amplitudeEntry/totalEntry;
            for(int iEntry=0;iEntry<totalEntry-1;iEntry++)
            {
                if(iEntry>0)angleEntry=angleEntry-180+rangeEntry(-randomnessEntry,randomnessEntry);
                var orientation=Quaternion.AngleAxis(rangeEntry(-randomnessEntry,randomnessEntry),Vector3.up);
                float radiansEntry=angleEntry*Mathf.Deg2Rad;
                var spot=orientation*new Vector3(Mathf.Cos(radiansEntry)*amplitudeEntry,Mathf.Sin(radiansEntry)*amplitudeEntry,0);
                // Native clamps each component sequentially, then normalizes to the current radius.
                spot.x=Vector3.ClampMagnitude(spot,strengthEntry.x).x;
                spot.y=Vector3.ClampMagnitude(spot,strengthEntry.y).y;
                spot.z=Vector3.ClampMagnitude(spot,strengthEntry.z).z;
                routeEntry.pointsEntry[iEntry]=spot.normalized*amplitudeEntry;
                amplitudeEntry-=decayEntry;strengthEntry=Vector3.ClampMagnitude(strengthEntry,amplitudeEntry);
            }
            return routeEntry;
        }
        public Vector3 SampleEntryEntry(float passedEntry)
        {
            if(passedEntry<=0 || passedEntry>=Timespan)return Vector3.zero;
            Vector3 begin=Vector3.zero;
            for(int iEntry=0;iEntry<durationsEntry.Length;iEntry++)
            {
                if(passedEntry<=durationsEntry[iEntry])return Vector3.LerpUnclamped(begin,pointsEntry[iEntry],passedEntry/durationsEntry[iEntry]);
                passedEntry-=durationsEntry[iEntry];begin=pointsEntry[iEntry];
            }
            return Vector3.zero;
        }
    }
}
