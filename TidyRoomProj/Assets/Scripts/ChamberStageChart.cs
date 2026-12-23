using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class StageChartElement
    {
        public int LevelNumber, OrderCount;
        public int InitOrderCount; // Reference only; gameplay uses OrderCount.
    }

    [Serializable] public sealed class ChamberStageChart
    {
        public StageChartElement[] Levels=Array.Empty<StageChartElement>();

        public static ChamberStageChart Interpret(string jsonEntry)
        {
            if(string.IsNullOrWhiteSpace(jsonEntry))return new ChamberStageChart();
            try{return JsonUtility.FromJson<ChamberStageChart>(jsonEntry)??new ChamberStageChart();}
            catch(ArgumentException){return new ChamberStageChart();}
        }

        public static ChamberStageChart Fetch()
        {
            var fileEntry=Resources.Load<TextAsset>("LevelMap");
            return Interpret(fileEntry?fileEntry.text:null);
        }

        public int DemandTotal(int ordinal,int originEntryEntry,int aggregate)
        {
            StageChartElement presentEntry=null,initialEntryEntry=null;
            if(Levels!=null)
                foreach(var elementEntryEntry in Levels)
                {
                    if(elementEntryEntry==null)continue;
                    if(elementEntryEntry.LevelNumber==ordinal)presentEntry=elementEntryEntry;
                    if(elementEntryEntry.LevelNumber==originEntryEntry)initialEntryEntry=elementEntryEntry;
                }
            int totalEntry=(presentEntry??initialEntryEntry)?.OrderCount??0;
            // Missing, zero and negative values retain the complete packaged room.
            return totalEntry<=0?aggregate:Math.Min(totalEntry,aggregate);
        }

        public void Use(ChamberStage recordEntry,int ordinal,int originEntryEntry)
        {
            recordEntry.SourceOrderCount=recordEntry.Orders.Length;
            int totalEntry=DemandTotal(ordinal,originEntryEntry,recordEntry.SourceOrderCount);
            if(totalEntry==recordEntry.SourceOrderCount)return;

            var ordersEntry=new StageDemand[totalEntry];
            Array.Copy(recordEntry.Orders,ordersEntry,totalEntry);
            var neededEntry=new Dictionary<int,int>();
            foreach(var demand in ordersEntry)
                neededEntry[demand.Type]=neededEntry.TryGetValue(demand.Type,out int quantity)?quantity+demand.Count:demand.Count;

            // A category can occur in both retained and discarded orders. Keep exactly
            // the retained quota, using original placement order so save indices are stable.
            var itemsEntry=new List<ChamberObject>();
            foreach(var objectEntry in recordEntry.Items)
            {
                int kindEntryEntry=int.Parse(objectEntry.Id.Split('-')[0]);
                if(!neededEntry.TryGetValue(kindEntryEntry,out int leftEntry)||leftEntry<=0)continue;
                itemsEntry.Add(objectEntry);neededEntry[kindEntryEntry]=leftEntry-1;
            }
            foreach(var quantity in neededEntry.Values)
                if(quantity!=0)throw new InvalidOperationException("Not enough items for retained orders in level "+ordinal);
            recordEntry.Orders=ordersEntry;
            recordEntry.Items=itemsEntry.ToArray();
        }
    }
}
