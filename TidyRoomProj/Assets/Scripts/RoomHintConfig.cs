using System;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class RoomHintConfig
    {
        public int[] Delays={10,15,20};
        public int MaxUses=3;
        public int GetDelay(int useCount)=>Delays[Mathf.Min(useCount,Delays.Length-1)];
        public static RoomHintConfig Parse(string json)
        {
            var config=new RoomHintConfig();
            if(!string.IsNullOrEmpty(json))
                try{JsonUtility.FromJsonOverwrite(json,config);}catch(ArgumentException){config=new RoomHintConfig();}
            if(config.Delays==null || config.Delays.Length==0)config.Delays=new[]{10,15,20};
            for(int i=0;i<config.Delays.Length;i++)config.Delays[i]=Mathf.Max(1,config.Delays[i]);
            if(config.MaxUses< -1)config.MaxUses=-1;
            return config;
        }
    }
}
