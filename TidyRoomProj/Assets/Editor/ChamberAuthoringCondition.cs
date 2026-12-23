using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LxHdCode.EditorTools
{
public static class ChamberAuthoringCondition
{
    [Serializable] sealed class ConditionEntryEntry
    {
        public string recordedUtc,unityVersion,projectPath,activeScene;
        public bool isPlaying,isCompiling,consoleCountsAvailable;
        public int consoleErrors=-1,consoleWarnings=-1,consoleMessages=-1;
    }
    static int preparedCycles;
    public static void EnterRegardingInspection()
    {
        ChamberDisplay.EnterRegardingRevision();
        preparedCycles=0;
        EditorApplication.update-=WhenPrepared;
        EditorApplication.update+=WhenPrepared;
    }
    static void WhenPrepared()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating){preparedCycles=0;return;}
        if(++preparedCycles<30)return;
        EditorApplication.update-=WhenPrepared;
        Encode();
    }
    [MenuItem("Tidy Room/Record Editor Status")]
    public static void Encode()
    {
        var conditionEntryEntry=new ConditionEntryEntry{recordedUtc=DateTimeOffset.UtcNow.ToString("o"),unityVersion=Application.unityVersion,
            projectPath=Path.GetFullPath("."),activeScene=SceneManager.GetActiveScene().path,
            isPlaying=EditorApplication.isPlaying,isCompiling=EditorApplication.isCompiling};
        var kindEntryEntry=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");
        var totalEntry=kindEntryEntry?.GetMethod("GetCountsByType",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
        if(totalEntry!=null)
        {
            object[] argsEntry={0,0,0};totalEntry.Invoke(null,argsEntry);
            conditionEntryEntry.consoleCountsAvailable=true;
            conditionEntryEntry.consoleErrors=(int)argsEntry[0];conditionEntryEntry.consoleWarnings=(int)argsEntry[1];conditionEntryEntry.consoleMessages=(int)argsEntry[2];
        }
        var exit=Path.GetFullPath("../Analysis/Validation/latest-editor-state.json");
        Directory.CreateDirectory(Path.GetDirectoryName(exit));
        File.WriteAllText(exit,JsonUtility.ToJson(conditionEntryEntry,true));
    }
}

}
