using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Google.Protobuf;
using TidyRoom.ServerProtocol;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class RoomRemoteConfigValue
    {
        public string key,value,definition;
        public bool dynamicChange;
    }
    [Serializable] sealed class RoomRemoteConfigCache
    {
        public int version;
        public List<RoomRemoteConfigValue> entries=new List<RoomRemoteConfigValue>();
    }
    public sealed class RoomRemoteConfigStore
    {
        RoomRemoteConfigCache cache=new RoomRemoteConfigCache();
        public int Version=>cache.version;
        public IReadOnlyList<RoomRemoteConfigValue> Entries=>cache.entries;
        public static RoomRemoteConfigStore Load(string serialized)
        {
            var store=new RoomRemoteConfigStore();
            if(!string.IsNullOrEmpty(serialized))
            {
                try{store.cache=JsonUtility.FromJson<RoomRemoteConfigCache>(serialized)??new RoomRemoteConfigCache();}
                catch(ArgumentException){store.cache=new RoomRemoteConfigCache();}
            }
            store.cache.entries??=new List<RoomRemoteConfigValue>();return store;
        }
        public string Serialize()=>JsonUtility.ToJson(cache);
        public void ResetVersion(){cache.version=0;}
        static bool Select(RoomRemoteConfigValue entry,RemoteConfig config,RoomConfigContext context)
        {
            var match=config.Conditions.OrderBy(condition=>condition.Priority).FirstOrDefault(condition=>RoomConfigConditions.All(context,condition.Pairs));
            // Native ProcessConditions retains the previous value when no condition matches.
            if(match==null || match.RemoteConfigValue==entry.value)return false;
            entry.value=match.RemoteConfigValue;return true;
        }
        public List<string> Apply(FetchAllRemoteConfigsResponse response,RoomConfigContext context)
        {
            if(response==null)throw new ArgumentNullException(nameof(response));
            var changed=new List<string>();
            foreach(var config in response.Configs)
            {
                var entry=cache.entries.Find(value=>value.key==config.Key);
                if(entry==null){entry=new RoomRemoteConfigValue{key=config.Key};cache.entries.Add(entry);}
                entry.definition=Convert.ToBase64String(config.ToByteArray());entry.dynamicChange=config.DynamicChange;
                if(Select(entry,config,context) && !changed.Contains(config.Key))changed.Add(config.Key);
            }
            cache.version=unchecked((int)response.Version);return changed;
        }
        public List<string> Reevaluate(RoomConfigContext context)
        {
            var changed=new List<string>();
            foreach(var entry in cache.entries)
            {
                if(!entry.dynamicChange || string.IsNullOrEmpty(entry.definition))continue;
                if(Select(entry,RemoteConfig.Parser.ParseFrom(Convert.FromBase64String(entry.definition)),context))changed.Add(entry.key);
            }
            return changed;
        }
        public bool TryGet<T>(string key,out T result)
        {
            result=default;var entry=cache.entries.Find(value=>value.key==key);
            if(entry==null || string.IsNullOrEmpty(entry.value))return false;
            try
            {
                var type=typeof(T);object value;
                if(type==typeof(string))value=entry.value;
                else if(type==typeof(int))value=int.Parse(entry.value,CultureInfo.InvariantCulture);
                else if(type==typeof(long))value=long.Parse(entry.value,CultureInfo.InvariantCulture);
                else if(type==typeof(float))value=float.Parse(entry.value,CultureInfo.InvariantCulture);
                else if(type==typeof(double))value=double.Parse(entry.value,CultureInfo.InvariantCulture);
                else if(type==typeof(bool))value=bool.Parse(entry.value);
                else return false;
                result=(T)value;return true;
            }
            catch(FormatException){return false;}
            catch(OverflowException){return false;}
        }
        public T Get<T>(string key,T fallback)=>TryGet<T>(key,out var value)?value:fallback;
    }
}
