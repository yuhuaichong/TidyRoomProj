using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static class ChamberDisplay
{
    [MenuItem("Tidy Room/Game View/9 x 16")] public static void Regular() => AssignExtent(540,960);
    [MenuItem("Tidy Room/Game View/9 x 19.5")] public static void Long() => AssignExtent(540,1170);
    [MenuItem("Tidy Room/Game View/9 x 21")] public static void BroadHandset() => AssignExtent(540,1260);

    public static void EnterRegardingRevision()
    {
        if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;
        OrderlyChamberWorkspace.EnterScene();
        EditorApplication.delayCall+=Long;
    }
    static void AssignExtent(int breadth,int altitude)
    {
        var assemblyEntry=typeof(Editor).Assembly;
        var sizesKind=assemblyEntry.GetType("UnityEditor.GameViewSizes");
        var groupKind=assemblyEntry.GetType("UnityEditor.GameViewSizeGroupType");
        var extentKind=assemblyEntry.GetType("UnityEditor.GameViewSize");
        var variantKind=assemblyEntry.GetType("UnityEditor.GameViewSizeType");
        var singleEntry=typeof(ScriptableSingleton<>).MakeGenericType(sizesKind);
        var sizesEntry=singleEntry.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        var groupEntryEntry=sizesKind.GetMethod("GetGroup").Invoke(sizesEntry,new[]{Enum.Parse(groupKind,"Standalone")});
        var methodsEntry=groupEntryEntry.GetType();
        int totalEntry=(int)methodsEntry.GetMethod("GetTotalCount").Invoke(groupEntryEntry,null);
        int offsetEntry=0;
        for(;offsetEntry<totalEntry;offsetEntry++)
        {
            var elementEntryEntry=methodsEntry.GetMethod("GetGameViewSize").Invoke(groupEntryEntry,new object[]{offsetEntry});
            if((int)extentKind.GetProperty("width").GetValue(elementEntryEntry)==breadth && (int)extentKind.GetProperty("height").GetValue(elementEntryEntry)==altitude)break;
        }
        if(offsetEntry==totalEntry)
        {
            var entryEntryEntry=Activator.CreateInstance(extentKind,new object[]{Enum.Parse(variantKind,"FixedResolution"),breadth,altitude,"Tidy Room "+breadth+" x "+altitude});
            methodsEntry.GetMethod("AddCustomSize").Invoke(groupEntryEntry,new[]{entryEntryEntry});
        }
        var sessionPanel=assemblyEntry.GetType("UnityEditor.GameView");
        var windowEntry=EditorWindow.GetWindow(sessionPanel);
        sessionPanel.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(windowEntry,offsetEntry);
        windowEntry.Repaint();
        Debug.Log("Tidy Room Game View "+breadth+"x"+altitude);
    }
}

}
