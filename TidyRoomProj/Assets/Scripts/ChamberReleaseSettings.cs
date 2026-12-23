using System;
using System.Collections.Generic;
using System.Globalization;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using UnityEngine;
using Enum=System.Enum;

namespace LxHdCode
{
    public enum ChamberReleaseCost {Ad,Coin}
    [Serializable] public sealed class ChamberReleasePhase
    {
        public ChamberReleaseCost Type;
        public int Price;
    }
    [Serializable] public sealed class ChamberReleaseSettings
    {
        public const string StandardSlot="{\"InitialCount\":5,\"Unlocks\":[{\"Type\":\"Ad\"},{\"Type\":\"Ad\"}]}";
        public const string StandardBucket="{\"InitialCount\":2,\"Unlocks\":[{\"Type\":\"Ad\"}]}";
        public int InitialCount;
        public List<ChamberReleasePhase> Unlocks=new List<ChamberReleasePhase>();
        public int InitialEntry(int physicalEntry)=>Mathf.Clamp(InitialCount,1,physicalEntry);
        public int UpperLimit(int physicalEntry)=>InitialEntry(physicalEntry)+Math.Min(Unlocks.Count,physicalEntry-InitialEntry(physicalEntry));
        public ChamberReleasePhase PhaseOn(int offsetEntry,int physicalEntry)
        {
            int phaseEntryEntry=offsetEntry-InitialEntry(physicalEntry);
            return phaseEntryEntry>=0 && offsetEntry<UpperLimit(physicalEntry)?Unlocks[phaseEntryEntry]:null;
        }
        public void Assess()
        {
            Unlocks??=new List<ChamberReleasePhase>();Unlocks.RemoveAll(phaseEntryEntry=>phaseEntryEntry==null);
            foreach(var phaseEntryEntry in Unlocks)
                if(!Enum.IsDefined(typeof(ChamberReleaseCost),phaseEntryEntry.Type) || phaseEntryEntry.Type==ChamberReleaseCost.Coin && phaseEntryEntry.Price<1)phaseEntryEntry.Type=ChamberReleaseCost.Ad;
        }
        public ChamberReleaseSettings Replicate()=>JsonUtility.FromJson<ChamberReleaseSettings>(JsonUtility.ToJson(this));
        static Value Member(Struct entryEntryEntry,string titleEntry)
        {
            foreach(var pairEntryEntry in entryEntryEntry.Fields)if(string.Equals(pairEntryEntry.Key,titleEntry,StringComparison.OrdinalIgnoreCase))return pairEntryEntry.Value;
            return null;
        }
        static int Ordinal(Value entryEntryEntry,int fallbackEntry=0)
        {
            if(entryEntryEntry==null || entryEntryEntry.KindCase==Value.KindOneofCase.NullValue)return fallbackEntry;
            return entryEntryEntry.KindCase==Value.KindOneofCase.NumberValue?Convert.ToInt32(entryEntryEntry.NumberValue):int.Parse(entryEntryEntry.StringValue,CultureInfo.InvariantCulture);
        }
        static ChamberReleaseSettings DecodeEntry(string jsonEntry)
        {
            var rawEntry=JsonParser.Default.Parse<Struct>(jsonEntry);if(rawEntry==null)return null;
            var outcomeEntry=new ChamberReleaseSettings{InitialCount=Ordinal(Member(rawEntry,"InitialCount"))};var phases=Member(rawEntry,"Unlocks");
            if(phases?.KindCase==Value.KindOneofCase.ListValue)
                foreach(var entryEntryEntry in phases.ListValue.Values)
                {
                    if(entryEntryEntry.KindCase==Value.KindOneofCase.NullValue)continue;
                    if(entryEntryEntry.KindCase!=Value.KindOneofCase.StructValue)throw new FormatException("Unlock steps must be objects.");
                    var kindEntryEntry=Member(entryEntryEntry.StructValue,"Type");var costEntry=ChamberReleaseCost.Ad;
                    if(kindEntryEntry!=null && kindEntryEntry.KindCase!=Value.KindOneofCase.NullValue)
                    {
                        if(kindEntryEntry.KindCase==Value.KindOneofCase.NumberValue)costEntry=(ChamberReleaseCost)Ordinal(kindEntryEntry);
                        else if(!Enum.TryParse(kindEntryEntry.StringValue,true,out costEntry))throw new FormatException("Unknown unlock type.");
                    }
                    outcomeEntry.Unlocks.Add(new ChamberReleasePhase{Type=costEntry,Price=Ordinal(Member(entryEntryEntry.StructValue,"Price"))});
                }
            outcomeEntry.Assess();return outcomeEntry;
        }
        public static ChamberReleaseSettings Interpret(string jsonEntry,string fallbackEntry)
        {
            if(!string.IsNullOrEmpty(jsonEntry) && jsonEntry!="{}" && jsonEntry.Trim()!="null")
                try{return DecodeEntry(jsonEntry)??DecodeEntry(fallbackEntry);}catch(Exception issue) when(issue is System.IO.IOException || issue is FormatException || issue is OverflowException || issue is InvalidOperationException || issue is ArgumentException){}
            // External malformed JSON uses the original fallback, without reproducing Console errors.
            return DecodeEntry(fallbackEntry);
        }
    }
}
