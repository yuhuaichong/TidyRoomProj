using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class RoomPreview
{
    [MenuItem("Tidy Room/Game View/9 x 16")] public static void Standard() => SetSize(540,960);
    [MenuItem("Tidy Room/Game View/9 x 19.5")] public static void Tall() => SetSize(540,1170);
    [MenuItem("Tidy Room/Game View/9 x 21")] public static void WidePhone() => SetSize(540,1260);

    public static void OpenForEditing()
    {
        if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;
        TidyRoomProject.OpenScene();
        EditorApplication.delayCall+=Tall;
    }
    static void SetSize(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");
        var modeType=assembly.GetType("UnityEditor.GameViewSizeType");
        var single=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=single.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        var methods=group.GetType();
        int count=(int)methods.GetMethod("GetTotalCount").Invoke(group,null);
        int index=0;
        for(;index<count;index++)
        {
            var entry=methods.GetMethod("GetGameViewSize").Invoke(group,new object[]{index});
            if((int)sizeType.GetProperty("width").GetValue(entry)==width && (int)sizeType.GetProperty("height").GetValue(entry)==height)break;
        }
        if(index==count)
        {
            var value=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(modeType,"FixedResolution"),width,height,"Tidy Room "+width+" x "+height});
            methods.GetMethod("AddCustomSize").Invoke(group,new[]{value});
        }
        var gameView=assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameView);
        gameView.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(window,index);
        window.Repaint();
        Debug.Log("Tidy Room Game View "+width+"x"+height);
    }
}
