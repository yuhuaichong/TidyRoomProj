using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public class LevelOrder { public int Type, Count; }
    [Serializable] public class RoomItem { public string Id, Kind; public float X, Y, ScaleX, ScaleY, Angle; }
    [Serializable] public class RoomLevel
    {
        public int LevelNumber, Difficulty;
        public string Title, Background;
        public float TimeLimit;
        public LevelOrder[] Orders;
        public RoomItem[] Items;
        [NonSerialized] public int SourceOrderCount;
    }
    [Serializable] public class ItemOutline { public string id; public Vector2[] touch, image; }
    [Serializable] class ShapeFile { public ItemOutline[] items; }
    [Serializable] class LanguageTerm { public string key, en, zh; }
    [Serializable] class LanguageFile { public LanguageTerm[] terms; }

    public static class RoomCatalog
    {
        public const float PixelsPerUnit = 156f;
        static Dictionary<string, ItemOutline> outlines;
        static Dictionary<string,string> terms;
        static readonly RoomLoopConfig DefaultLoop=new RoomLoopConfig();
        public static int SourceLevelNumber(int number,RoomLoopConfig loop=null)=>(loop??DefaultLoop).Resolve(number).source;
        public static RoomLevel Level(int number,RoomLoopConfig loop=null,int sourceOverride=0)
        {
            loop??=DefaultLoop;
            var resolved=loop.Resolve(number);
            int source=sourceOverride>0?sourceOverride:resolved.source;
            var file = Resources.Load<TextAsset>($"Levels/level_{source:D5}");
            if(!file)return null;
            var data=JsonUtility.FromJson<RoomLevel>(file.text);
            RoomLevelMap.Load().Apply(data,number,source);
            if(resolved.cycle>0)
            {
                data.LevelNumber=number;
                data.TimeLimit=loop.ReduceTime(data.TimeLimit,resolved.cycle);
            }
            return data;
        }
        public static ItemOutline Shape(string id)
        {
            if (outlines == null)
            {
                outlines = new Dictionary<string, ItemOutline>();
                foreach (var item in JsonUtility.FromJson<ShapeFile>(Resources.Load<TextAsset>("ItemShapes").text).items)
                    outlines[item.id] = item;
            }
            outlines.TryGetValue(id, out var shape);
            return shape;
        }
        public static string Text(string key, string fallback)
        {
            if (terms == null)
            {
                terms = new Dictionary<string,string>();
                foreach (var term in JsonUtility.FromJson<LanguageFile>(Resources.Load<TextAsset>("Language").text).terms)
                    terms[term.key] = term.zh;
            }
            return terms.TryGetValue(key, out var text) ? text : fallback;
        }
    }
}
