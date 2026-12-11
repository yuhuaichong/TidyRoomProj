using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoomEditorStatus
{
    [Serializable] sealed class Status
    {
        public string recordedUtc,unityVersion,projectPath,activeScene;
        public bool isPlaying,isCompiling,consoleCountsAvailable;
        public int consoleErrors=-1,consoleWarnings=-1,consoleMessages=-1;
    }
    static int readyFrames;
    public static void OpenForReview()
    {
        RoomPreview.OpenForEditing();
        readyFrames=0;
        EditorApplication.update-=WhenReady;
        EditorApplication.update+=WhenReady;
    }
    static void WhenReady()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating){readyFrames=0;return;}
        if(++readyFrames<30)return;
        EditorApplication.update-=WhenReady;
        Write();
    }
    [MenuItem("Tidy Room/Record Editor Status")]
    public static void Write()
    {
        var status=new Status{recordedUtc=DateTimeOffset.UtcNow.ToString("o"),unityVersion=Application.unityVersion,
            projectPath=Path.GetFullPath("."),activeScene=SceneManager.GetActiveScene().path,
            isPlaying=EditorApplication.isPlaying,isCompiling=EditorApplication.isCompiling};
        var type=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");
        var count=type?.GetMethod("GetCountsByType",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
        if(count!=null)
        {
            object[] args={0,0,0};count.Invoke(null,args);
            status.consoleCountsAvailable=true;
            status.consoleErrors=(int)args[0];status.consoleWarnings=(int)args[1];status.consoleMessages=(int)args[2];
        }
        var output=Path.GetFullPath("../Analysis/Validation/latest-editor-state.json");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output,JsonUtility.ToJson(status,true));
    }
}
