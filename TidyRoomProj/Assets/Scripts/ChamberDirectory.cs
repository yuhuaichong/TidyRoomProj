using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public class StageDemand { public int Type, Count; }
    [Serializable] public class ChamberObject { public string Id, Kind; public float X, Y, ScaleX, ScaleY, Angle; }
    [Serializable] public class ChamberStage
    {
        public int LevelNumber, Difficulty;
        public string Title, Background;
        public float TimeLimit;
        public StageDemand[] Orders;
        public ChamberObject[] Items;
        [NonSerialized] public int SourceOrderCount;
    }
    [Serializable] public class ObjectOutline { public string id; public Vector2[] touch, image; }
    [Serializable] class ShapeFileEntry { public ObjectOutline[] items; }
    [Serializable] class LanguageTermEntry { public string key, en, zh; }
    [Serializable] class LanguageFileEntry { public LanguageTermEntry[] terms; }

    public static class ChamberDirectory
    {
        public const float PixelsPerUnitEntry = 156f;
        static Dictionary<string, ObjectOutline> outlinesEntry;
        static Dictionary<string,string> agreement;
        static readonly ChamberCycleSettings StandardCycle=new ChamberCycleSettings();
        public static int OriginStageOrdinal(int ordinal,ChamberCycleSettings cycleEntryEntryEntry=null)=>(cycleEntryEntryEntry??StandardCycle).Determine(ordinal).source;
        public static ChamberStage StageEntry(int ordinal,ChamberCycleSettings cycleEntryEntryEntry=null,int originOverride=0)
        {
            cycleEntryEntryEntry??=StandardCycle;
            var resolvedEntry=cycleEntryEntryEntry.Determine(ordinal);
            int originEntryEntry=originOverride>0?originOverride:resolvedEntry.source;
            var fileEntry = Resources.Load<TextAsset>($"Levels/level_{originEntryEntry:D5}");
            if(!fileEntry)return null;
            var recordEntry=JsonUtility.FromJson<ChamberStage>(fileEntry.text);
            ChamberStageChart.Fetch().Use(recordEntry,ordinal,originEntryEntry);
            if(resolvedEntry.cycle>0)
            {
                recordEntry.LevelNumber=ordinal;
                recordEntry.TimeLimit=cycleEntryEntryEntry.ReduceMoment(recordEntry.TimeLimit,resolvedEntry.cycle);
            }
            return recordEntry;
        }
        public static ObjectOutline ShapeEntry(string idEntry)
        {
            if (outlinesEntry == null)
            {
                outlinesEntry = new Dictionary<string, ObjectOutline>();
                foreach (var objectEntry in JsonUtility.FromJson<ShapeFileEntry>(Resources.Load<TextAsset>("ItemShapes").text).items)
                    outlinesEntry[objectEntry.id] = objectEntry;
            }
            outlinesEntry.TryGetValue(idEntry, out var shapeEntry);
            return shapeEntry;
        }
        public static string CopyEntry(string codeEntry, string fallbackEntry)
        {
            if (agreement == null)
            {
                agreement = new Dictionary<string,string>();
                foreach (var termEntry in JsonUtility.FromJson<LanguageFileEntry>(Resources.Load<TextAsset>("Language").text).terms)
                    agreement[termEntry.key] = termEntry.zh;
            }
            return agreement.TryGetValue(codeEntry, out var copyEntry) ? copyEntry : fallbackEntry;
        }
    }
}
