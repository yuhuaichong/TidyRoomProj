using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    const string StageChartRoute="Assets/Resources/LevelMap.json";
    static bool StageChartInspect=>SessionState.GetBool(Connection+".LevelMap",false);
    static double chartFollowingFill;

    [MenuItem("Tidy Room/Verify LevelMap",true)]
    static bool AllowRunStageChart()=>AllowRun();
    [MenuItem("Tidy Room/Verify LevelMap")]
    static void RunStageChart()
    {
        SessionState.SetString(Connection+".LevelMapBackup",File.ReadAllText(StageChartRoute));
        SessionState.SetBool(Connection+".LevelMap",true);
        try
        {
            File.WriteAllText(StageChartRoute,"{\"Levels\":[{\"LevelNumber\":1,\"OrderCount\":3},{\"LevelNumber\":2,\"OrderCount\":1}]}");
            AssetDatabase.ImportAsset(StageChartRoute,ImportAssetOptions.ForceSynchronousImport);
            RunEntryEntry();
        }
        catch
        {
            RestoreStageChart();SessionState.EraseBool(Connection+".LevelMap");throw;
        }
    }
    static void RestoreStageChart()
    {
        File.WriteAllText(StageChartRoute,SessionState.GetString(Connection+".LevelMapBackup","{}"));
        AssetDatabase.ImportAsset(StageChartRoute,ImportAssetOptions.ForceSynchronousImport);
        SessionState.EraseString(Connection+".LevelMapBackup");
    }
    static ChamberStage DuplicateChartStage(ChamberStage initialEntryEntry)=>new ChamberStage
    {
        LevelNumber=initialEntryEntry.LevelNumber,Title=initialEntryEntry.Title,Background=initialEntryEntry.Background,
        TimeLimit=initialEntryEntry.TimeLimit,Difficulty=initialEntryEntry.Difficulty,Orders=initialEntryEntry.Orders,Items=initialEntryEntry.Items
    };
    static ChamberStageChart ChartIncluding(int ordinal,int totalEntry)=>new ChamberStageChart{Levels=new[]{new StageChartElement{LevelNumber=ordinal,OrderCount=totalEntry}}};
    static void InspectStageChartCriteria()
    {
        var standards=ChamberStageChart.Interpret(SessionState.GetString(Connection+".LevelMapBackup","{}"));
        int prefixesEntry=0;
        for(int ordinal=1;ordinal<=200;ordinal++)
        {
            var rawEntry=JsonUtility.FromJson<ChamberStage>(Resources.Load<TextAsset>($"Levels/level_{ordinal:D5}").text);
            int aggregate=rawEntry.Orders.Length;
            int configuredEntry=standards.DemandTotal(ordinal,ordinal,aggregate);
            if(configuredEntry<1 || configuredEntry>aggregate)throw new InvalidOperationException("Map count outside valid range at "+ordinal);
            foreach(int totalEntry in new[]{int.MinValue,-1,0,aggregate,aggregate+1,int.MaxValue})
            {
                var fullEntry=DuplicateChartStage(rawEntry);ChartIncluding(ordinal,totalEntry).Use(fullEntry,ordinal,ordinal);
                if(fullEntry.Orders.Length!=aggregate || !fullEntry.Items.SequenceEqual(rawEntry.Items))throw new InvalidOperationException("Invalid-count fallback at "+ordinal);
            }
            for(int totalEntry=1;totalEntry<=aggregate;totalEntry++)
            {
                var chosen=DuplicateChartStage(rawEntry);ChartIncluding(ordinal,totalEntry).Use(chosen,ordinal,ordinal);
                var wantedEntry=rawEntry.Orders.Take(totalEntry).GroupBy(oEntry=>oEntry.Type).ToDictionary(gEntry=>gEntry.Key,gEntry=>gEntry.Sum(oEntry=>oEntry.Count));
                var actualEntry=chosen.Items.GroupBy(iEntry=>int.Parse(iEntry.Id.Split('-')[0])).ToDictionary(gEntry=>gEntry.Key,gEntry=>gEntry.Count());
                if(chosen.Orders.Length!=totalEntry || !chosen.Orders.SequenceEqual(rawEntry.Orders.Take(totalEntry)) || wantedEntry.Count!=actualEntry.Count ||
                    wantedEntry.Any(pairEntryEntry=>!actualEntry.TryGetValue(pairEntryEntry.Key,out int quantity)||quantity!=pairEntryEntry.Value))
                    throw new InvalidOperationException("Prefix inventory mismatch at "+ordinal+" / "+totalEntry);
                int priorEntry=-1;
                foreach(var objectEntry in chosen.Items)
                {
                    int offsetEntry=Array.IndexOf(rawEntry.Items,objectEntry);
                    if(offsetEntry<=priorEntry)throw new InvalidOperationException("Placement order changed at "+ordinal);
                    priorEntry=offsetEntry;
                }
                prefixesEntry++;
            }
        }
        Assert(prefixesEntry==9779,"All 9,779 possible prefixes across 200 rooms retain exactly the required category counts, including repeated categories, and preserve placement order.");
        Assert(ChamberStageChart.Interpret("{").DemandTotal(1,1,5)==5 && ChamberStageChart.Interpret("null").DemandTotal(1,1,5)==5 &&
            ChamberStageChart.Interpret("{}").DemandTotal(1,1,5)==5 && ChamberStageChart.Interpret("{\"Levels\":null}").DemandTotal(1,1,5)==5,
            "Malformed/missing/null maps fall back to all orders without an empty or invalid room.");
        var cycleChart=ChamberStageChart.Interpret("{\"Levels\":[{\"LevelNumber\":10,\"OrderCount\":2},{\"LevelNumber\":202,\"OrderCount\":3},{\"LevelNumber\":202,\"OrderCount\":4}]}");
        Assert(cycleChart.DemandTotal(201,10,50)==2 && cycleChart.DemandTotal(202,10,50)==4 && cycleChart.DemandTotal(203,11,50)==50,
            "Loop rooms prefer their current-number override, otherwise use the source layout; duplicate records use the last entry.");
        Assert(new ChamberStageChart().DemandTotal(1,1,5)==5 && ChartIncluding(1,0).DemandTotal(1,1,5)==5 &&
            ChartIncluding(1,-9).DemandTotal(1,1,5)==5 && ChartIncluding(1,999).DemandTotal(1,1,5)==5 && ChartIncluding(1,1).DemandTotal(1,1,5)==1,
            "Missing/nonpositive values retain all orders, overlarge values cap at the total and a single order remains valid.");

        var oldEntry=new ChamberAdvance{level=1,sourceLevel=1,activeOrderCount=5,coins=4321,lives=4,started=true,lifeReserved=true,
            removed=new List<int>{25},tray=new List<int>{25},basketOrders=new[]{0,1},basketCounts=new[]{1,0},nextOrder=2};
        bool usableEntryEntry=(bool)typeof(ChamberSession).GetMethod("UsablePersist",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{oldEntry});
        Assert(usableEntryEntry && oldEntry.activeOrderCount==3 && oldEntry.removed.Count==0 && oldEntry.tray.Count==0 && oldEntry.nextOrder==2 && oldEntry.coins==4321 && oldEntry.lives==4 && oldEntry.lifeReserved,
            "A changed prefix restarts only the saved board and retains inventory and the already-reserved life.");
        oldEntry.activeOrderCount=0;oldEntry.removed.Add(25);
        usableEntryEntry=(bool)typeof(ChamberSession).GetMethod("UsablePersist",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{oldEntry});
        Assert(usableEntryEntry && oldEntry.activeOrderCount==3 && oldEntry.removed.Count==0,"Legacy full-board saves also migrate when a shortened map changes item indices.");
    }

    static void PulseStageChart()
    {
        if(EditorApplication.timeSinceStartup<chartFollowingFill)return;
        switch(phaseEntryEntry)
        {
            case 0:
                InspectStageChartCriteria();
                Assert(sessionEntry.TileTotal==17 && sessionEntry.AdvanceEntryEntry.activeOrderCount==3 && sessionEntry.AdvanceEntryEntry.nextOrder==2,
                    "The real startup path reads LevelMap before spawning: level 1 has three orders and 17 items, with two initial baskets.");
                Assert(sessionEntry.Tiles.All(pEntry=>pEntry.KindEntry==100||pEntry.KindEntry==104||pEntry.KindEntry==102),"No clothes or books from discarded level-1 orders are spawned.");
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                int earliestSnack=sessionEntry.Tiles.First(pEntry=>pEntry.KindEntry==100).OffsetEntry;
                savedEntry.removed.Add(earliestSnack);savedEntry.basketCounts[0]=1;savedEntry.seconds=42;
                sessionEntry.EnterStage(1,savedEntry);
                Assert(sessionEntry.DiscardedTotal==1 && sessionEntry.Tiles[earliestSnack].Removed && sessionEntry.AdvanceEntryEntry.seconds==42,"An unchanged prefix preserves item indices and remaining time across save reload.");
                sessionEntry.EnterStage(2);
                Assert(sessionEntry.AdvanceEntryEntry.activeOrderCount==1 && sessionEntry.TileTotal==5 && sessionEntry.AdvanceEntryEntry.basketOrders.SequenceEqual(new[]{0,-1}) && sessionEntry.AdvanceEntryEntry.nextOrder==1,
                    "A one-order room creates exactly five socks, hides the unused initial basket and starts no second order.");
                sessionEntry.EnterStage(1);CaptureEntry("unity-level-map-three-orders");
                phaseEntryEntry=1;chartFollowingFill=EditorApplication.timeSinceStartup+.1;break;
            case 1:
                if(sessionEntry.Popup=="LevelWinDialog")
                {
                    Assert(sessionEntry.AdvanceEntryEntry.nextOrder==3 && sessionEntry.DiscardedTotal==17 && sessionEntry.AdvanceEntryEntry.basketOrders.All(oEntry=>oEntry<0),
                        "Finishing the retained three orders reaches victory after the actual landing/completion callbacks without loading orders 4 or 5.");
                    Assert(issuesEntry.Count==0,"The shortened-room runtime check captured zero errors.");
                    FinishEntryEntry(0);return;
                }
                for(int iEntry=0;iEntry<sessionEntry.AdvanceEntryEntry.basketOrders.Length;iEntry++)
                {
                    int demand=sessionEntry.AdvanceEntryEntry.basketOrders[iEntry];
                    if(demand>=0 && sessionEntry.AdvanceEntryEntry.basketCounts[iEntry]<ChamberDirectory.StageEntry(1).Orders[demand].Count)
                        typeof(ChamberSession).GetMethod("FillIncentivizedContainer",InternalInstance).Invoke(sessionEntry,new object[]{iEntry});
                }
                chartFollowingFill=EditorApplication.timeSinceStartup+1.7;break;
        }
    }
}

}
