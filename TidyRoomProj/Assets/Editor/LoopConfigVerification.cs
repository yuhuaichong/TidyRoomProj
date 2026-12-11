using System;
using System.Linq;
using System.Reflection;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool LoopConfigCheck=>SessionState.GetBool(Session+".LoopConfig",false);
    [MenuItem("Tidy Room/Verify Loop Config")]
    static void RunLoopConfig(){SessionState.SetBool(Session+".LoopConfig",true);RunRemoteConfig();}
    static void SeedLoopConfig(RoomProgress seed)
    {
        seed.level=201;seed.seconds=157;
        var cache=new RoomRemoteConfigStore();var response=new FetchAllRemoteConfigsResponse{Version=19};
        response.Configs.Add(Config("LoopingLevelsIndices","[4,9]"));
        cache.Apply(response,new RoomConfigContext{Level=201,Progress=seed});
        seed.server=new RoomServerData{remoteConfigCache=cache.Serialize()};
    }
    static void TickLoopConfig()
    {
        switch(step++)
        {
            case 0:
                Require(game.LevelNumber==201 && game.Progress.sourceLevel==4 && game.PieceCount==RoomCatalog.Level(4).Items.Length && game.Progress.seconds==157,
                    "Cold startup consumes the saved loop cache before the first layout load and retains the saved remaining time.");
                var defaults=new RoomLoopConfig();
                Require(defaults.Resolve(200)==(200,0) && defaults.Resolve(201)==(10,1) && defaults.Resolve(392)==(10,2),
                    "Unconfigured packaged/first-loop/second-loop boundaries retain the existing native mapping.");
                defaults.SetIndices("[0,200,10,10,201,-1]");
                Require(defaults.Resolve(201)==(200,1) && defaults.Resolve(202)==(10,1) && defaults.Resolve(203)==(10,1) && defaults.Resolve(204)==(200,2),
                    "Filtering retains exactly 1..200, original ordering and duplicate entries rather than sorting or deduplicating.");
                defaults.SetIndices("[0,201,-9]");
                Require(defaults.Resolve(201)==(10,1) && defaults.Resolve(391)==(200,1),"An entirely filtered list restores the native 191-room fallback.");
                defaults.SetRates("[0.2,0.4]");defaults.MinimumTime=90;
                Require(defaults.Reduction(0)==0 && defaults.Reduction(1)==.2f && defaults.Reduction(99)==.4f && defaults.ReduceTime(103,1)==90 && defaults.ReduceTime(0,1)==0,
                    "Reduction uses cycle minus one, repeats the last rate, enforces the configured minimum and preserves untimed rooms.");
                defaults.SetRates("[-0.25,1.01]");defaults.MinimumTime=-100;
                Require(defaults.ReduceTime(103,1)==125 && defaults.ReduceTime(103,2)==0,
                    "Finite negative/over-one rates retain native arithmetic and truncation toward zero rather than floor or normalization.");
                defaults.SetRates("[]");Require(defaults.Reduction(1)==.1f && defaults.Reduction(8)==.15f,"An empty rate list restores both original rates.");
                var response=new FetchAllRemoteConfigsResponse{Version=20};
                response.Configs.Add(Config("LoopingLevelsIndices","[9,4]"));response.Configs.Add(Config("LoopingLevelsTimeReductionRates","[0.25,0.5]"));
                response.Configs.Add(Config("LoopingLevelsMinTime","110"));game.ApplyRemoteConfigResponse(response);
                game.OpenLevel(201);
                var expected=RoomCatalog.Level(9);float expectedTime=Mathf.Max(110,5*(int)(expected.TimeLimit*.75f/5));
                Require(game.LevelNumber==201 && game.Progress.sourceLevel==9 && game.PieceCount==expected.Items.Length && game.Progress.seconds==expectedTime,
                    "One actual loop room loads the selected packaged layout and configured time through the normal OpenLevel path.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                var replacement=new FetchAllRemoteConfigsResponse{Version=21};replacement.Configs.Add(Config("LoopingLevelsIndices","[4]"));game.ApplyRemoteConfigResponse(replacement);
                var saved=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                var cache=RoomRemoteConfigStore.Load(saved.server.remoteConfigCache);
                Require(RoomLoopConfig.FromCache(cache).Resolve(201).source==4 && saved.sourceLevel==9,
                    "The updated cache is saved while the in-progress room retains its original layout identity.");
                bool usable=(bool)typeof(RoomGame).GetMethod("UsableSave",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{saved});
                game.OpenLevel(201,saved);
                Require(usable && game.Progress.sourceLevel==9 && game.PieceCount==expected.Items.Length && game.Progress.seconds==expectedTime,
                    "Save validation and reload preserve the in-progress source and remaining time despite a changed loop configuration.");
                Capture("unity-configured-loop-room");
                var future=RoomCatalog.Level(203,RoomLoopConfig.FromCache(cache));
                Require(future.Items.Length==RoomCatalog.Level(4).Items.Length && future.TimeLimit==Mathf.Max(110,5*(int)(RoomCatalog.Level(4).TimeLimit*.5f/5)),
                    "Subsequent rooms consume the updated mapping and final configured rate without mutating the default catalog.");
                game.OpenLevel(2);break;
            case 1:
                Require(errors.Count==0,"Loop parsing, actual room loading and save reload captured zero runtime errors.");
                report.Add("Scope: boundary arithmetic and one live custom loop room plus its saved reload. Existing 200-room, default loop, gameplay family and Android evidence reused; no APK or service connection.");Finish(0);break;
        }
    }
}
