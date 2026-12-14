using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    const string LevelMapPath="Assets/Resources/LevelMap.json";
    static bool LevelMapCheck=>SessionState.GetBool(Session+".LevelMap",false);
    static double mapNextFill;

    [MenuItem("Tidy Room/Verify LevelMap",true)]
    static bool CanRunLevelMap()=>CanRun();
    [MenuItem("Tidy Room/Verify LevelMap")]
    static void RunLevelMap()
    {
        SessionState.SetString(Session+".LevelMapBackup",File.ReadAllText(LevelMapPath));
        SessionState.SetBool(Session+".LevelMap",true);
        try
        {
            File.WriteAllText(LevelMapPath,"{\"Levels\":[{\"LevelNumber\":1,\"OrderCount\":3},{\"LevelNumber\":2,\"OrderCount\":1}]}");
            AssetDatabase.ImportAsset(LevelMapPath,ImportAssetOptions.ForceSynchronousImport);
            Run();
        }
        catch
        {
            RestoreLevelMap();SessionState.EraseBool(Session+".LevelMap");throw;
        }
    }
    static void RestoreLevelMap()
    {
        File.WriteAllText(LevelMapPath,SessionState.GetString(Session+".LevelMapBackup","{}"));
        AssetDatabase.ImportAsset(LevelMapPath,ImportAssetOptions.ForceSynchronousImport);
        SessionState.EraseString(Session+".LevelMapBackup");
    }
    static RoomLevel CopyMapLevel(RoomLevel original)=>new RoomLevel
    {
        LevelNumber=original.LevelNumber,Title=original.Title,Background=original.Background,
        TimeLimit=original.TimeLimit,Difficulty=original.Difficulty,Orders=original.Orders,Items=original.Items
    };
    static RoomLevelMap MapWith(int number,int count)=>new RoomLevelMap{Levels=new[]{new LevelMapEntry{LevelNumber=number,OrderCount=count}}};
    static void CheckLevelMapRules()
    {
        var defaults=RoomLevelMap.Parse(SessionState.GetString(Session+".LevelMapBackup","{}"));
        int prefixes=0;
        for(int number=1;number<=200;number++)
        {
            var raw=JsonUtility.FromJson<RoomLevel>(Resources.Load<TextAsset>($"Levels/level_{number:D5}").text);
            int total=raw.Orders.Length;
            int configured=defaults.OrderCount(number,number,total);
            if(configured<1 || configured>total)throw new InvalidOperationException("Map count outside valid range at "+number);
            foreach(int count in new[]{int.MinValue,-1,0,total,total+1,int.MaxValue})
            {
                var full=CopyMapLevel(raw);MapWith(number,count).Apply(full,number,number);
                if(full.Orders.Length!=total || !full.Items.SequenceEqual(raw.Items))throw new InvalidOperationException("Invalid-count fallback at "+number);
            }
            for(int count=1;count<=total;count++)
            {
                var selected=CopyMapLevel(raw);MapWith(number,count).Apply(selected,number,number);
                var wanted=raw.Orders.Take(count).GroupBy(o=>o.Type).ToDictionary(g=>g.Key,g=>g.Sum(o=>o.Count));
                var actual=selected.Items.GroupBy(i=>int.Parse(i.Id.Split('-')[0])).ToDictionary(g=>g.Key,g=>g.Count());
                if(selected.Orders.Length!=count || !selected.Orders.SequenceEqual(raw.Orders.Take(count)) || wanted.Count!=actual.Count ||
                    wanted.Any(pair=>!actual.TryGetValue(pair.Key,out int amount)||amount!=pair.Value))
                    throw new InvalidOperationException("Prefix inventory mismatch at "+number+" / "+count);
                int previous=-1;
                foreach(var item in selected.Items)
                {
                    int index=Array.IndexOf(raw.Items,item);
                    if(index<=previous)throw new InvalidOperationException("Placement order changed at "+number);
                    previous=index;
                }
                prefixes++;
            }
        }
        Require(prefixes==9779,"All 9,779 possible prefixes across 200 rooms retain exactly the required category counts, including repeated categories, and preserve placement order.");
        Require(RoomLevelMap.Parse("{").OrderCount(1,1,5)==5 && RoomLevelMap.Parse("null").OrderCount(1,1,5)==5 &&
            RoomLevelMap.Parse("{}").OrderCount(1,1,5)==5 && RoomLevelMap.Parse("{\"Levels\":null}").OrderCount(1,1,5)==5,
            "Malformed/missing/null maps fall back to all orders without an empty or invalid room.");
        var loopMap=RoomLevelMap.Parse("{\"Levels\":[{\"LevelNumber\":10,\"OrderCount\":2},{\"LevelNumber\":202,\"OrderCount\":3},{\"LevelNumber\":202,\"OrderCount\":4}]}");
        Require(loopMap.OrderCount(201,10,50)==2 && loopMap.OrderCount(202,10,50)==4 && loopMap.OrderCount(203,11,50)==50,
            "Loop rooms prefer their current-number override, otherwise use the source layout; duplicate records use the last entry.");
        Require(new RoomLevelMap().OrderCount(1,1,5)==5 && MapWith(1,0).OrderCount(1,1,5)==5 &&
            MapWith(1,-9).OrderCount(1,1,5)==5 && MapWith(1,999).OrderCount(1,1,5)==5 && MapWith(1,1).OrderCount(1,1,5)==1,
            "Missing/nonpositive values retain all orders, overlarge values cap at the total and a single order remains valid.");

        var old=new RoomProgress{level=1,sourceLevel=1,activeOrderCount=5,coins=4321,lives=4,started=true,lifeReserved=true,
            removed=new List<int>{25},tray=new List<int>{25},basketOrders=new[]{0,1},basketCounts=new[]{1,0},nextOrder=2};
        bool usable=(bool)typeof(RoomGame).GetMethod("UsableSave",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{old});
        Require(usable && old.activeOrderCount==3 && old.removed.Count==0 && old.tray.Count==0 && old.nextOrder==2 && old.coins==4321 && old.lives==4 && old.lifeReserved,
            "A changed prefix restarts only the saved board and retains inventory and the already-reserved life.");
        old.activeOrderCount=0;old.removed.Add(25);
        usable=(bool)typeof(RoomGame).GetMethod("UsableSave",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{old});
        Require(usable && old.activeOrderCount==3 && old.removed.Count==0,"Legacy full-board saves also migrate when a shortened map changes item indices.");
    }

    static void TickLevelMap()
    {
        if(EditorApplication.timeSinceStartup<mapNextFill)return;
        switch(step)
        {
            case 0:
                CheckLevelMapRules();
                Require(game.PieceCount==17 && game.Progress.activeOrderCount==3 && game.Progress.nextOrder==2,
                    "The real startup path reads LevelMap before spawning: level 1 has three orders and 17 items, with two initial baskets.");
                Require(game.Pieces.All(p=>p.Type==100||p.Type==104||p.Type==102),"No clothes or books from discarded level-1 orders are spawned.");
                var saved=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                int firstSnack=game.Pieces.First(p=>p.Type==100).Index;
                saved.removed.Add(firstSnack);saved.basketCounts[0]=1;saved.seconds=42;
                game.OpenLevel(1,saved);
                Require(game.RemovedCount==1 && game.Pieces[firstSnack].Removed && game.Progress.seconds==42,"An unchanged prefix preserves item indices and remaining time across save reload.");
                game.OpenLevel(2);
                Require(game.Progress.activeOrderCount==1 && game.PieceCount==5 && game.Progress.basketOrders.SequenceEqual(new[]{0,-1}) && game.Progress.nextOrder==1,
                    "A one-order room creates exactly five socks, hides the unused initial basket and starts no second order.");
                game.OpenLevel(1);Capture("unity-level-map-three-orders");
                step=1;mapNextFill=EditorApplication.timeSinceStartup+.1;break;
            case 1:
                if(game.Dialog=="LevelWinDialog")
                {
                    Require(game.Progress.nextOrder==3 && game.RemovedCount==17 && game.Progress.basketOrders.All(o=>o<0),
                        "Finishing the retained three orders reaches victory after the actual landing/completion callbacks without loading orders 4 or 5.");
                    Require(errors.Count==0,"The shortened-room runtime check captured zero errors.");
                    Finish(0);return;
                }
                for(int i=0;i<game.Progress.basketOrders.Length;i++)
                {
                    int order=game.Progress.basketOrders[i];
                    if(order>=0 && game.Progress.basketCounts[i]<RoomCatalog.Level(1).Orders[order].Count)
                        typeof(RoomGame).GetMethod("FillRewardedBasket",PrivateInstance).Invoke(game,new object[]{i});
                }
                mapNextFill=EditorApplication.timeSinceStartup+1.7;break;
        }
    }
}
