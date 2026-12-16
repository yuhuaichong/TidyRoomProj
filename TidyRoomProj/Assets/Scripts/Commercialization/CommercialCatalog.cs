using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyCommercial
{
    public sealed class CommercialCatalog:ScriptableObject
    {
        public string[] keys=Array.Empty<string>();
        public UnityEngine.Object[] assets=Array.Empty<UnityEngine.Object>();
        Dictionary<string,UnityEngine.Object> lookup;
        T Get<T>(string key) where T:UnityEngine.Object
        {
            if(lookup==null){lookup=new Dictionary<string,UnityEngine.Object>();for(int i=0;i<Math.Min(keys.Length,assets.Length);i++)lookup[keys[i]]=assets[i];}
            return lookup.TryGetValue(key,out var asset)?asset as T:null;
        }
        public GameObject View(string name)=>Get<GameObject>("Views/"+name);
        public Sprite Sprite(string path)=>Get<Sprite>(path);
        public Font Font=>Get<Font>("Font")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
    [Serializable] public sealed class CommercialSettings
    {
        public bool enabled=true;
        public string backendUrl="",countryOverride="",languageOverride="";
        public float adTimeoutSeconds=30;
        public int networkTimeoutSeconds=7,analyticsCapacity=200;
    }
    [Serializable] public sealed class CommercialEvent
    {
        public string name,detail,time;
        public int gameplay,logical;
        public double balance;
    }
}
