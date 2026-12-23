using System;
using System.IO;
using System.Linq;
using TMPro;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool VictoryHeading=>SessionState.GetBool(Connection+".WinTitle",false);
    static ChamberArchedCopy[] headingCurves;
    static bool sawCharacterStaggerEntry,sawCharacterOvershootEntry;
    [MenuItem("Tidy Room/Verify Curved Titles")]
    static void RunVictoryHeading(){SessionState.SetBool(Connection+".WinTitle",true);RunVictoryPrize();}
    [Serializable] sealed class ArcCapture {public string prefab;public long component,originalCurve;public string name;public float angle,radius;}
    [Serializable] sealed class ArcRecords {public ArcCapture[] values;}
    static void InspectArc(TMP_Text captionEntry)
    {
        captionEntry.ForceMeshUpdate();var shownEntryEntry=captionEntry.textInfo.characterInfo.Where(cEntry=>cEntry.isVisible).ToArray();
        Assert(shownEntryEntry.Length>=2,"The representative title has multiple visible glyphs.");
        Vector3 EdgeEntry(TMP_CharacterInfo characterEntry)
        {
            var verticesEntry=captionEntry.textInfo.meshInfo[characterEntry.materialReferenceIndex].vertices;
            return verticesEntry[characterEntry.vertexIndex+3]-verticesEntry[characterEntry.vertexIndex];
        }
        var earliest=EdgeEntry(shownEntryEntry.First());var latest=EdgeEntry(shownEntryEntry.Last());
        Assert(earliest.y>.001f && latest.y<-.001f,"Rendered left and right glyph baselines rotate in opposite directions along the original arc.");
    }
    static void PulseVictoryHeading()
    {
        if(phaseEntryEntry==1)
        {
            if(!victoryPanel.RevealedEntry)return;
            foreach(var arc in headingCurves)
            {
                sawCharacterOvershootEntry|=Enumerable.Range(0,3).Any(iEntry=>arc.CharacterSize(iEntry)>1.2f);
                sawCharacterStaggerEntry|=arc.CharacterSize(0)>0 && arc.CharacterSize(2)==0;
            }
            if(victoryPanel.PrizePassed<.9f)return;
        }
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var recordsEntry=JsonUtility.FromJson<ArcRecords>("{\"values\":"+File.ReadAllText(Path.Combine(Exit,"../RewardNativeReview/curved-text.json"))+"}").values;
                foreach(var capture in recordsEntry)
                {
                    var routeEntry="Assets/Resources/Views/"+capture.prefab;
                    var captionEntry=AssetDatabase.LoadAssetAtPath<GameObject>(routeEntry).GetComponentsInChildren<SceneCaption>(true)
                        .Single(entryEntryEntry=>{AssetDatabase.TryGetGUIDAndLocalFileIdentifier(entryEntryEntry,out string guidEntry,out long idEntry);return idEntry==capture.component;});
                    Assert(captionEntry.curved && captionEntry.curveAngle==capture.angle && captionEntry.curveRadius==capture.radius,"Original curve identity and parameters retained: "+capture.prefab+" / "+capture.name);
                }
                Assert(recordsEntry.Length==46,"All 46 original curved labels across 27 prefabs retain their parameters.");
                victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();
                headingCurves=victoryPanel.transform.Find("Root/LevelWinTitle").GetComponentsInChildren<ChamberArchedCopy>(true);
                Assert(headingCurves.Length==4 && headingCurves.All(arc=>arc.CharacterSize(0)==0),"All four overlaid victory-title layers begin with hidden glyphs.");
                sawCharacterStaggerEntry=sawCharacterOvershootEntry=false;break;
            case 1:
                Assert(sawCharacterStaggerEntry && sawCharacterOvershootEntry,"The live reveal staggers individual characters and crosses the native overshoot scale.");
                Assert(headingCurves.All(arc=>!arc.CheckAnimating && Enumerable.Range(0,3).All(iEntry=>Mathf.Abs(arc.CharacterSize(iEntry)-1)<.0001f)),"All title characters settle at unit scale after their three native phases.");
                foreach(var arc in headingCurves)InspectArc(arc.GetComponent<TMP_Text>());
                CaptureEntry("unity-native-curved-win-title");
                sessionEntry.EnterStage(2);sessionEntry.PresentPopup("LevelPauseDialog");waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 2:
                var ordinaryEntry=GameObject.Find("LevelPauseDialog").GetComponentsInChildren<ChamberArchedCopy>();
                Assert(ordinaryEntry.Length==1 && !ordinaryEntry[0].CheckAnimating,"An ordinary dialog uses the same curve renderer without starting the victory animation.");
                InspectArc(ordinaryEntry[0].GetComponent<TMP_Text>());CaptureEntry("unity-native-curved-pause-title");
                sessionEntry.EnterStage(2);waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 3:
                Assert(issuesEntry.Count==0,"The changed title renderer and cleanup captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: all serialized original curve identities; one four-layer victory title and one static dialog title. Prior reward, level and layout evidence reused. No APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
