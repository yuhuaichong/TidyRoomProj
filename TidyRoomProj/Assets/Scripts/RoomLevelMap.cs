using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class LevelMapEntry
    {
        public int LevelNumber, OrderCount;
        public int InitOrderCount; // Reference only; gameplay uses OrderCount.
    }

    [Serializable] public sealed class RoomLevelMap
    {
        public LevelMapEntry[] Levels=Array.Empty<LevelMapEntry>();

        public static RoomLevelMap Parse(string json)
        {
            if(string.IsNullOrWhiteSpace(json))return new RoomLevelMap();
            try{return JsonUtility.FromJson<RoomLevelMap>(json)??new RoomLevelMap();}
            catch(ArgumentException){return new RoomLevelMap();}
        }

        public static RoomLevelMap Load()
        {
            var file=Resources.Load<TextAsset>("LevelMap");
            return Parse(file?file.text:null);
        }

        public int OrderCount(int number,int source,int total)
        {
            LevelMapEntry current=null,original=null;
            if(Levels!=null)
                foreach(var entry in Levels)
                {
                    if(entry==null)continue;
                    if(entry.LevelNumber==number)current=entry;
                    if(entry.LevelNumber==source)original=entry;
                }
            int count=(current??original)?.OrderCount??0;
            // Missing, zero and negative values retain the complete packaged room.
            return count<=0?total:Math.Min(count,total);
        }

        public void Apply(RoomLevel data,int number,int source)
        {
            data.SourceOrderCount=data.Orders.Length;
            int count=OrderCount(number,source,data.SourceOrderCount);
            if(count==data.SourceOrderCount)return;

            var orders=new LevelOrder[count];
            Array.Copy(data.Orders,orders,count);
            var needed=new Dictionary<int,int>();
            foreach(var order in orders)
                needed[order.Type]=needed.TryGetValue(order.Type,out int amount)?amount+order.Count:order.Count;

            // A category can occur in both retained and discarded orders. Keep exactly
            // the retained quota, using original placement order so save indices are stable.
            var items=new List<RoomItem>();
            foreach(var item in data.Items)
            {
                int type=int.Parse(item.Id.Split('-')[0]);
                if(!needed.TryGetValue(type,out int remaining)||remaining<=0)continue;
                items.Add(item);needed[type]=remaining-1;
            }
            foreach(var amount in needed.Values)
                if(amount!=0)throw new InvalidOperationException("Not enough items for retained orders in level "+number);
            data.Orders=orders;
            data.Items=items.ToArray();
        }
    }
}
