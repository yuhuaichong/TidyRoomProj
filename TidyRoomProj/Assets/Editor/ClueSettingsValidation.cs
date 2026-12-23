using System;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ClueSettingsInspect=>SessionState.GetBool(Connection+".HintConfig",false);
    static bool hadHintsPrefEntry;
    static int priorHintsPref;
    [MenuItem("Tidy Room/Verify Hint Config")]
    static void RunClueSettings(){SessionState.SetBool(Connection+".HintConfig",true);RunOnlineSettings();}
    static void DisposeClueSettings()
    {
        if(hadHintsPrefEntry)PlayerPrefs.SetInt("TidyRoom.Hints",priorHintsPref);else PlayerPrefs.DeleteKey("TidyRoom.Hints");
    }
    static void ClueIdle(float entryEntryEntry)=>typeof(ChamberSession).GetField("idleDuration",InternalInstance).SetValue(sessionEntry,entryEntryEntry);
    static int ClueTotal=>(int)typeof(ChamberSession).GetField("hintsUsedEntry",InternalInstance).GetValue(sessionEntry);
    static bool ContainsClue=>typeof(ChamberSession).GetField("highlightedEntry",InternalInstance).GetValue(sessionEntry)!=null;
    static void CluePreferences(string jsonEntry)
    {
        var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=20};reply.ConfigsEntry.Add(Settings("HintConfig",jsonEntry));sessionEntry.UseOnlineSettingsReply(reply);
    }
    static void PulseClueSettings()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                hadHintsPrefEntry=PlayerPrefs.HasKey("TidyRoom.Hints");priorHintsPref=PlayerPrefs.GetInt("TidyRoom.Hints",1);PlayerPrefs.SetInt("TidyRoom.Hints",1);
                var standards=ChamberClueSettings.Interpret("{}");var fixedValuesEntry=ChamberClueSettings.Interpret("{\"Delays\":[0,-5,2],\"MaxUses\":-2}");
                Assert(standards.Delays.Length==3 && standards.ReadPause(0)==10 && standards.ReadPause(3)==20 && standards.MaxUses==3,
                    "Missing hint fields preserve the native constructor defaults and last-delay reuse.");
                Assert(fixedValuesEntry.ReadPause(0)==1 && fixedValuesEntry.ReadPause(1)==1 && fixedValuesEntry.ReadPause(5)==2 && fixedValuesEntry.MaxUses== -1,
                    "Native validation raises nonpositive delays to one and normalizes limits below minus one to unlimited.");
                sessionEntry.EnterStage(3);CluePreferences("{\"Delays\":[1],\"MaxUses\":1}");
                ClueIdle(0);InvokeSession("PulseClue");Assert(!ContainsClue && ClueTotal==0,"A configured hint is not shown before its delay.");
                ClueIdle(2);InvokeSession("PulseClue");Assert(ContainsClue && ClueTotal==1,"The real hint entrance consumes its first configured use after the delay.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                CaptureEntry("unity-configured-hint");InvokeSession("ResetClue");
                ClueIdle(2);InvokeSession("PulseClue");Assert(!ContainsClue && ClueTotal==1,"A positive use limit blocks another hint after the accepted count.");
                CluePreferences("{\"Delays\":[1],\"MaxUses\":-1}");ClueIdle(2);InvokeSession("PulseClue");
                Assert(ContainsClue && ClueTotal==2,"Unlimited configuration reuses the last delay beyond the list length through the existing hint renderer.");
                InvokeSession("ResetClue");CluePreferences("{\"Delays\":[1],\"MaxUses\":0}");ClueIdle(2);InvokeSession("PulseClue");
                Assert(!ContainsClue && ClueTotal==2,"A zero configured use limit disables additional hints.");
                sessionEntry.EnterStage(2);break;
            case 2:
                Assert(issuesEntry.Count==0,"The changed hint consumer captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: native hint defaults/validation and one shared live entrance with finite, unlimited and disabled rules. Existing hint art, touch, tutorial and level-family checks reused; no production request or APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
