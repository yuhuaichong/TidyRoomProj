using System;
using UnityEngine;

namespace TidyRoom
{
    // Native DOTween.Shake 0x28d32fc: vector strength, Full randomness, fadeOut=true.
    public sealed class RoomShakePath
    {
        public readonly Vector3[] points;
        public readonly float[] durations;
        public float Duration {get;}
        RoomShakePath(int count,float duration){points=new Vector3[count];durations=new float[count];Duration=duration;}
        public static RoomShakePath Create(float duration,Vector3 strength,int vibrato,float randomness,Func<float,float,float> range=null)
        {
            range??=UnityEngine.Random.Range;
            int count=Mathf.Max(2,(int)(vibrato*duration));
            var path=new RoomShakePath(count,duration);
            float sum=0;
            for(int i=0;i<count;i++){path.durations[i]=(i+1)/(float)count*duration;sum+=path.durations[i];}
            for(int i=0;i<count;i++)path.durations[i]*=duration/sum;
            float angle=range(0,360),amplitude=strength.magnitude,decay=amplitude/count;
            for(int i=0;i<count-1;i++)
            {
                if(i>0)angle=angle-180+range(-randomness,randomness);
                var rotation=Quaternion.AngleAxis(range(-randomness,randomness),Vector3.up);
                float radians=angle*Mathf.Deg2Rad;
                var point=rotation*new Vector3(Mathf.Cos(radians)*amplitude,Mathf.Sin(radians)*amplitude,0);
                // Native clamps each component sequentially, then normalizes to the current radius.
                point.x=Vector3.ClampMagnitude(point,strength.x).x;
                point.y=Vector3.ClampMagnitude(point,strength.y).y;
                point.z=Vector3.ClampMagnitude(point,strength.z).z;
                path.points[i]=point.normalized*amplitude;
                amplitude-=decay;strength=Vector3.ClampMagnitude(strength,amplitude);
            }
            return path;
        }
        public Vector3 Sample(float elapsed)
        {
            if(elapsed<=0 || elapsed>=Duration)return Vector3.zero;
            Vector3 start=Vector3.zero;
            for(int i=0;i<durations.Length;i++)
            {
                if(elapsed<=durations[i])return Vector3.LerpUnclamped(start,points[i],elapsed/durations[i]);
                elapsed-=durations[i];start=points[i];
            }
            return Vector3.zero;
        }
    }
}
