using System;
using System.Linq;
using System.Reflection;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool CycleSettingsInspect=>SessionState.GetBool(Connection+".LoopConfig",false);
    [MenuItem("Tidy Room/Verify Loop Config")]
    static void RunCycleSettings(){SessionState.SetBool(Connection+".LoopConfig",true);RunOnlineSettings();}
    static void SeedCycleSettings(ChamberAdvance seedEntry)
    {
        seedEntry.level=201;seedEntry.seconds=157;
        var storage=new ChamberOnlineSettingsRepository();var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=19};
        reply.ConfigsEntry.Add(Settings("LoopingLevelsIndices","[4,9]"));
        storage.Use(reply,new ChamberSettingsContext{Level=201,Progress=seedEntry});
        seedEntry.server=new ChamberBackendRecord{remoteConfigCache=storage.Pack()};
    }
    static void PulseCycleSettings()
    {
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(sessionEntry.StageOrdinal==201 && sessionEntry.AdvanceEntryEntry.sourceLevel==4 && sessionEntry.TileTotal==ChamberDirectory.StageEntry(4).Items.Length && sessionEntry.AdvanceEntryEntry.seconds==157,
                    "Cold startup consumes the saved loop cache before the first layout load and retains the saved remaining time.");
                var standards=new ChamberCycleSettings();
                Assert(standards.Determine(200)==(200,0) && standards.Determine(201)==(10,1) && standards.Determine(392)==(10,2),
                    "Unconfigured packaged/first-loop/second-loop boundaries retain the existing native mapping.");
                standards.AssignIndices("[0,200,10,10,201,-1]");
                Assert(standards.Determine(201)==(200,1) && standards.Determine(202)==(10,1) && standards.Determine(203)==(10,1) && standards.Determine(204)==(200,2),
                    "Filtering retains exactly 1..200, original ordering and duplicate entries rather than sorting or deduplicating.");
                standards.AssignIndices("[0,201,-9]");
                Assert(standards.Determine(201)==(10,1) && standards.Determine(391)==(200,1),"An entirely filtered list restores the native 191-room fallback.");
                standards.AssignRates("[0.2,0.4]");standards.LowerLimitMoment=90;
                Assert(standards.ReductionEntry(0)==0 && standards.ReductionEntry(1)==.2f && standards.ReductionEntry(99)==.4f && standards.ReduceMoment(103,1)==90 && standards.ReduceMoment(0,1)==0,
                    "Reduction uses cycle minus one, repeats the last rate, enforces the configured minimum and preserves untimed rooms.");
                standards.AssignRates("[-0.25,1.01]");standards.LowerLimitMoment=-100;
                Assert(standards.ReduceMoment(103,1)==125 && standards.ReduceMoment(103,2)==0,
                    "Finite negative/over-one rates retain native arithmetic and truncation toward zero rather than floor or normalization.");
                standards.AssignRates("[]");Assert(standards.ReductionEntry(1)==.1f && standards.ReductionEntry(8)==.15f,"An empty rate list restores both original rates.");
                var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=20};
                reply.ConfigsEntry.Add(Settings("LoopingLevelsIndices","[9,4]"));reply.ConfigsEntry.Add(Settings("LoopingLevelsTimeReductionRates","[0.25,0.5]"));
                reply.ConfigsEntry.Add(Settings("LoopingLevelsMinTime","110"));sessionEntry.UseOnlineSettingsReply(reply);
                sessionEntry.EnterStage(201);
                var anticipated=ChamberDirectory.StageEntry(9);float anticipatedMoment=Mathf.Max(110,5*(int)(anticipated.TimeLimit*.75f/5));
                Assert(sessionEntry.StageOrdinal==201 && sessionEntry.AdvanceEntryEntry.sourceLevel==9 && sessionEntry.TileTotal==anticipated.Items.Length && sessionEntry.AdvanceEntryEntry.seconds==anticipatedMoment,
                    "One actual loop room loads the selected packaged layout and configured time through the normal OpenLevel path.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                var replacementEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=21};replacementEntry.ConfigsEntry.Add(Settings("LoopingLevelsIndices","[4]"));sessionEntry.UseOnlineSettingsReply(replacementEntry);
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                var storage=ChamberOnlineSettingsRepository.Fetch(savedEntry.server.remoteConfigCache);
                Assert(ChamberCycleSettings.UsingStorage(storage).Determine(201).source==4 && savedEntry.sourceLevel==9,
                    "The updated cache is saved while the in-progress room retains its original layout identity.");
                bool usableEntryEntry=(bool)typeof(ChamberSession).GetMethod("UsablePersist",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{savedEntry});
                sessionEntry.EnterStage(201,savedEntry);
                Assert(usableEntryEntry && sessionEntry.AdvanceEntryEntry.sourceLevel==9 && sessionEntry.TileTotal==anticipated.Items.Length && sessionEntry.AdvanceEntryEntry.seconds==anticipatedMoment,
                    "Save validation and reload preserve the in-progress source and remaining time despite a changed loop configuration.");
                CaptureEntry("unity-configured-loop-room");
                var futureEntry=ChamberDirectory.StageEntry(203,ChamberCycleSettings.UsingStorage(storage));
                Assert(futureEntry.Items.Length==ChamberDirectory.StageEntry(4).Items.Length && futureEntry.TimeLimit==Mathf.Max(110,5*(int)(ChamberDirectory.StageEntry(4).TimeLimit*.5f/5)),
                    "Subsequent rooms consume the updated mapping and final configured rate without mutating the default catalog.");
                sessionEntry.EnterStage(2);break;
            case 1:
                Assert(issuesEntry.Count==0,"Loop parsing, actual room loading and save reload captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: boundary arithmetic and one live custom loop room plus its saved reload. Existing 200-room, default loop, gameplay family and Android evidence reused; no APK or service connection.");FinishEntryEntry(0);break;
        }
    }
}

}
