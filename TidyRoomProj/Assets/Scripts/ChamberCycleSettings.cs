using System;
using System.Linq;
using UnityEngine;

namespace LxHdCode
{
    public sealed class ChamberCycleSettings
    {
        [Serializable] sealed class OffsetArray {public int[] values;}
        [Serializable] sealed class RateArrayEntry {public float[] values;}
        int[] indicesEntry=Enumerable.Range(10,191).ToArray();
        float[] ratesEntry={.10f,.15f};
        public int LowerLimitMoment {get;set;}=75;
        public void AssignIndices(string jsonEntry)
        {
            int[] parsedEntry=null;
            try{if(!string.IsNullOrEmpty(jsonEntry))parsedEntry=JsonUtility.FromJson<OffsetArray>("{\"values\":"+jsonEntry+"}")?.values;}
            catch(ArgumentException){} // Malformed external JSON falls back without logging an editor error.
            indicesEntry=parsedEntry?.Where(entryEntryEntry=>entryEntryEntry>=1 && entryEntryEntry<=200).ToArray();
            if(indicesEntry==null || indicesEntry.Length==0)indicesEntry=Enumerable.Range(10,191).ToArray();
        }
        public void AssignRates(string jsonEntry)
        {
            float[] parsedEntry=null;
            try{if(!string.IsNullOrEmpty(jsonEntry))parsedEntry=JsonUtility.FromJson<RateArrayEntry>("{\"values\":"+jsonEntry+"}")?.values;}
            catch(ArgumentException){}
            // The original retains negative and greater-than-one rates. Do not normalize valid finite values.
            ratesEntry=parsedEntry!=null && parsedEntry.Length>0 && parsedEntry.All(float.IsFinite)?parsedEntry:new[]{.10f,.15f};
        }
        public (int source,int cycle) Determine(int ordinal)=>ordinal<=200?(ordinal,0):(indicesEntry[(ordinal-201)%indicesEntry.Length],(ordinal-201)/indicesEntry.Length+1);
        public float ReductionEntry(int cycleEntry)=>cycleEntry<=0?0:ratesEntry[Math.Min(cycleEntry-1,ratesEntry.Length-1)];
        public float ReduceMoment(float durationEntry,int cycleEntry)=>durationEntry<=0 || cycleEntry<=0?durationEntry:
            Mathf.Max(LowerLimitMoment,5*(int)(durationEntry*(1-ReductionEntry(cycleEntry))/5));
        public static ChamberCycleSettings UsingStorage(ChamberOnlineSettingsRepository repository)
        {
            var settingsEntry=new ChamberCycleSettings();
            if(repository.AttemptRead<string>("LoopingLevelsIndices",out var indicesEntry))settingsEntry.AssignIndices(indicesEntry);
            if(repository.AttemptRead<string>("LoopingLevelsTimeReductionRates",out var ratesEntry))settingsEntry.AssignRates(ratesEntry);
            if(repository.AttemptRead<int>("LoopingLevelsMinTime",out var lowerLimit))settingsEntry.LowerLimitMoment=lowerLimit;
            return settingsEntry;
        }
    }
}
