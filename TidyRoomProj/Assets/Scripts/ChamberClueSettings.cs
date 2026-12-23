using System;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class ChamberClueSettings
    {
        public int[] Delays={10,15,20};
        public int MaxUses=3;
        public int ReadPause(int enableTotal)=>Delays[Mathf.Min(enableTotal,Delays.Length-1)];
        public static ChamberClueSettings Interpret(string jsonEntry)
        {
            var settingsEntry=new ChamberClueSettings();
            if(!string.IsNullOrEmpty(jsonEntry))
                try{JsonUtility.FromJsonOverwrite(jsonEntry,settingsEntry);}catch(ArgumentException){settingsEntry=new ChamberClueSettings();}
            if(settingsEntry.Delays==null || settingsEntry.Delays.Length==0)settingsEntry.Delays=new[]{10,15,20};
            for(int iEntry=0;iEntry<settingsEntry.Delays.Length;iEntry++)settingsEntry.Delays[iEntry]=Mathf.Max(1,settingsEntry.Delays[iEntry]);
            if(settingsEntry.MaxUses< -1)settingsEntry.MaxUses=-1;
            return settingsEntry;
        }
    }
}
