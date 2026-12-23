using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Google.Protobuf;
using LxHdCode.ServerProtocol;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class ChamberOnlineSettingsEntry
    {
        public string key,value,definition;
        public bool dynamicChange;
    }
    [Serializable] sealed class ChamberOnlineSettingsStorage
    {
        public int version;
        public List<ChamberOnlineSettingsEntry> entries=new List<ChamberOnlineSettingsEntry>();
    }
    public sealed class ChamberOnlineSettingsRepository
    {
        ChamberOnlineSettingsStorage storage=new ChamberOnlineSettingsStorage();
        public int RevisionEntryEntry=>storage.version;
        public IReadOnlyList<ChamberOnlineSettingsEntry> EntriesEntry=>storage.entries;
        public static ChamberOnlineSettingsRepository Fetch(string serializedEntry)
        {
            var repository=new ChamberOnlineSettingsRepository();
            if(!string.IsNullOrEmpty(serializedEntry))
            {
                try{repository.storage=JsonUtility.FromJson<ChamberOnlineSettingsStorage>(serializedEntry)??new ChamberOnlineSettingsStorage();}
                catch(ArgumentException){repository.storage=new ChamberOnlineSettingsStorage();}
            }
            repository.storage.entries??=new List<ChamberOnlineSettingsEntry>();return repository;
        }
        public string Pack()=>JsonUtility.ToJson(storage);
        public void RestoreRevision(){storage.version=0;}
        static bool SelectEntry(ChamberOnlineSettingsEntry elementEntryEntry,OnlineSettings settingsEntry,ChamberSettingsContext contextEntry)
        {
            var pairEntry=settingsEntry.Predicates.OrderBy(conditionEntry=>conditionEntry.PriorityEntry).FirstOrDefault(conditionEntry=>ChamberSettingsPredicates.AllEntry(contextEntry,conditionEntry.PairsEntry));
            // Native ProcessConditions retains the previous value when no condition matches.
            if(pairEntry==null || pairEntry.OnlineSettingsEntry==elementEntryEntry.value)return false;
            elementEntryEntry.value=pairEntry.OnlineSettingsEntry;return true;
        }
        public List<string> Use(FetchAllOnlineConfigsReply reply,ChamberSettingsContext contextEntry)
        {
            if(reply==null)throw new ArgumentNullException(nameof(reply));
            var modified=new List<string>();
            foreach(var settingsEntry in reply.ConfigsEntry)
            {
                var elementEntryEntry=storage.entries.Find(entryEntryEntry=>entryEntryEntry.key==settingsEntry.Code);
                if(elementEntryEntry==null){elementEntryEntry=new ChamberOnlineSettingsEntry{key=settingsEntry.Code};storage.entries.Add(elementEntryEntry);}
                elementEntryEntry.definition=Convert.ToBase64String(settingsEntry.ToByteArray());elementEntryEntry.dynamicChange=settingsEntry.DynamicChangeEntry;
                if(SelectEntry(elementEntryEntry,settingsEntry,contextEntry) && !modified.Contains(settingsEntry.Code))modified.Add(settingsEntry.Code);
            }
            storage.version=unchecked((int)reply.RevisionEntryEntry);return modified;
        }
        public List<string> ReevaluateEntry(ChamberSettingsContext contextEntry)
        {
            var modified=new List<string>();
            foreach(var elementEntryEntry in storage.entries)
            {
                if(!elementEntryEntry.dynamicChange || string.IsNullOrEmpty(elementEntryEntry.definition))continue;
                if(SelectEntry(elementEntryEntry,OnlineSettings.Reader.ParseFrom(Convert.FromBase64String(elementEntryEntry.definition)),contextEntry))modified.Add(elementEntryEntry.key);
            }
            return modified;
        }
        public bool AttemptRead<TEntry>(string codeEntry,out TEntry outcomeEntry)
        {
            outcomeEntry=default;var elementEntryEntry=storage.entries.Find(entryEntryEntry=>entryEntryEntry.key==codeEntry);
            if(elementEntryEntry==null || string.IsNullOrEmpty(elementEntryEntry.value))return false;
            try
            {
                var kindEntryEntry=typeof(TEntry);object entryEntryEntry;
                if(kindEntryEntry==typeof(string))entryEntryEntry=elementEntryEntry.value;
                else if(kindEntryEntry==typeof(int))entryEntryEntry=int.Parse(elementEntryEntry.value,CultureInfo.InvariantCulture);
                else if(kindEntryEntry==typeof(long))entryEntryEntry=long.Parse(elementEntryEntry.value,CultureInfo.InvariantCulture);
                else if(kindEntryEntry==typeof(float))entryEntryEntry=float.Parse(elementEntryEntry.value,CultureInfo.InvariantCulture);
                else if(kindEntryEntry==typeof(double))entryEntryEntry=double.Parse(elementEntryEntry.value,CultureInfo.InvariantCulture);
                else if(kindEntryEntry==typeof(bool))entryEntryEntry=bool.Parse(elementEntryEntry.value);
                else return false;
                outcomeEntry=(TEntry)entryEntryEntry;return true;
            }
            catch(FormatException){return false;}
            catch(OverflowException){return false;}
        }
        public TEntry ReadEntry<TEntry>(string codeEntry,TEntry fallbackEntry)=>AttemptRead<TEntry>(codeEntry,out var entryEntryEntry)?entryEntryEntry:fallbackEntry;
    }
}
