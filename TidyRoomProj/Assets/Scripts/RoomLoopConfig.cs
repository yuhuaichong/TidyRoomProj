using System;
using System.Linq;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomLoopConfig
    {
        [Serializable] sealed class IndexArray {public int[] values;}
        [Serializable] sealed class RateArray {public float[] values;}
        int[] indices=Enumerable.Range(10,191).ToArray();
        float[] rates={.10f,.15f};
        public int MinimumTime {get;set;}=75;
        public void SetIndices(string json)
        {
            int[] parsed=null;
            try{if(!string.IsNullOrEmpty(json))parsed=JsonUtility.FromJson<IndexArray>("{\"values\":"+json+"}")?.values;}
            catch(ArgumentException){} // Malformed external JSON falls back without logging an editor error.
            indices=parsed?.Where(value=>value>=1 && value<=200).ToArray();
            if(indices==null || indices.Length==0)indices=Enumerable.Range(10,191).ToArray();
        }
        public void SetRates(string json)
        {
            float[] parsed=null;
            try{if(!string.IsNullOrEmpty(json))parsed=JsonUtility.FromJson<RateArray>("{\"values\":"+json+"}")?.values;}
            catch(ArgumentException){}
            // The original retains negative and greater-than-one rates. Do not normalize valid finite values.
            rates=parsed!=null && parsed.Length>0 && parsed.All(float.IsFinite)?parsed:new[]{.10f,.15f};
        }
        public (int source,int cycle) Resolve(int number)=>number<=200?(number,0):(indices[(number-201)%indices.Length],(number-201)/indices.Length+1);
        public float Reduction(int cycle)=>cycle<=0?0:rates[Math.Min(cycle-1,rates.Length-1)];
        public float ReduceTime(float seconds,int cycle)=>seconds<=0 || cycle<=0?seconds:
            Mathf.Max(MinimumTime,5*(int)(seconds*(1-Reduction(cycle))/5));
        public static RoomLoopConfig FromCache(RoomRemoteConfigStore store)
        {
            var config=new RoomLoopConfig();
            if(store.TryGet<string>("LoopingLevelsIndices",out var indices))config.SetIndices(indices);
            if(store.TryGet<string>("LoopingLevelsTimeReductionRates",out var rates))config.SetRates(rates);
            if(store.TryGet<int>("LoopingLevelsMinTime",out var minimum))config.MinimumTime=minimum;
            return config;
        }
    }
}
