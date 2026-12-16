using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

[InitializeOnLoad]
public static class CommercialPlayerBuild
{
    const string Request="Temp/CommercialPlayerBuild.request";
    static CommercialPlayerBuild(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;
        File.Delete(Request);Build();
    }
    [MenuItem("Tidy Room/Commercialization/Build Windows Validation Player")]
    public static void Build()
    {
        var output=Path.GetFullPath("../Analysis/Commercialization");Directory.CreateDirectory(output);
        var destination=Path.GetFullPath("../Builds/CommercialValidation/TidyRoom.exe");Directory.CreateDirectory(Path.GetDirectoryName(destination));
        try
        {
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{TidyRoomProject.ScenePath},locationPathName=destination,
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            bool success=result.summary.result==BuildResult.Succeeded;
            var errors=result.steps.SelectMany(step=>step.messages).Where(message=>message.type==UnityEngine.LogType.Error||message.type==UnityEngine.LogType.Exception).Select(message=>message.content);
            File.WriteAllText(Path.Combine(output,"player-build-report.md"),"# TidyRoom Windows Player build\n\n"+(success?"PASS":"FAIL")+
                "\n\nUnity: "+UnityEngine.Application.unityVersion+"\n\nTarget: StandaloneWindows64 / Development\n\nResult: "+result.summary.result+
                "\n\nErrors: "+result.summary.totalErrors+"; warnings: "+result.summary.totalWarnings+"\n\nBytes: "+result.summary.totalSize+
                "\n\nOutput: "+destination+"\n\n"+string.Join("\n",errors)+"\n\nThis is an actual Player compilation and asset packaging check. It does not claim a launched player, Android/iOS device or production ad SDK validation.\n");
            File.WriteAllText(Path.Combine(output,"player-build-exit.txt"),success?"0":"1");
        }
        catch(Exception error)
        {File.WriteAllText(Path.Combine(output,"player-build-report.md"),"# Windows Player build\n\nFAIL\n\n"+error);File.WriteAllText(Path.Combine(output,"player-build-exit.txt"),"1");}
    }
}
