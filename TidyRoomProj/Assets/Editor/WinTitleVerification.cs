using System;
using System.IO;
using System.Linq;
using TMPro;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool WinTitle=>SessionState.GetBool(Session+".WinTitle",false);
    static RoomCurvedText[] titleCurves;
    static bool sawCharacterStagger,sawCharacterOvershoot;
    [MenuItem("Tidy Room/Verify Curved Titles")]
    static void RunWinTitle(){SessionState.SetBool(Session+".WinTitle",true);RunWinReward();}
    [Serializable] sealed class CurveRecord {public string prefab;public long component,originalCurve;public string name;public float angle,radius;}
    [Serializable] sealed class CurveRecords {public CurveRecord[] values;}
    static void CheckArc(TMP_Text label)
    {
        label.ForceMeshUpdate();var visible=label.textInfo.characterInfo.Where(c=>c.isVisible).ToArray();
        Require(visible.Length>=2,"The representative title has multiple visible glyphs.");
        Vector3 Edge(TMP_CharacterInfo character)
        {
            var vertices=label.textInfo.meshInfo[character.materialReferenceIndex].vertices;
            return vertices[character.vertexIndex+3]-vertices[character.vertexIndex];
        }
        var first=Edge(visible.First());var last=Edge(visible.Last());
        Require(first.y>.001f && last.y<-.001f,"Rendered left and right glyph baselines rotate in opposite directions along the original arc.");
    }
    static void TickWinTitle()
    {
        if(step==1)
        {
            if(!winView.Revealed)return;
            foreach(var curve in titleCurves)
            {
                sawCharacterOvershoot|=Enumerable.Range(0,3).Any(i=>curve.CharacterScale(i)>1.2f);
                sawCharacterStagger|=curve.CharacterScale(0)>0 && curve.CharacterScale(2)==0;
            }
            if(winView.RewardElapsed<.9f)return;
        }
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var records=JsonUtility.FromJson<CurveRecords>("{\"values\":"+File.ReadAllText(Path.Combine(Output,"../RewardNativeReview/curved-text.json"))+"}").values;
                foreach(var record in records)
                {
                    var path="Assets/Resources/Views/"+record.prefab;
                    var label=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<WorldLabel>(true)
                        .Single(value=>{AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value,out string guid,out long id);return id==record.component;});
                    Require(label.curved && label.curveAngle==record.angle && label.curveRadius==record.radius,"Original curve identity and parameters retained: "+record.prefab+" / "+record.name);
                }
                Require(records.Length==46,"All 46 original curved labels across 27 prefabs retain their parameters.");
                winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();
                titleCurves=winView.transform.Find("Root/LevelWinTitle").GetComponentsInChildren<RoomCurvedText>(true);
                Require(titleCurves.Length==4 && titleCurves.All(curve=>curve.CharacterScale(0)==0),"All four overlaid victory-title layers begin with hidden glyphs.");
                sawCharacterStagger=sawCharacterOvershoot=false;break;
            case 1:
                Require(sawCharacterStagger && sawCharacterOvershoot,"The live reveal staggers individual characters and crosses the native overshoot scale.");
                Require(titleCurves.All(curve=>!curve.IsAnimating && Enumerable.Range(0,3).All(i=>Mathf.Abs(curve.CharacterScale(i)-1)<.0001f)),"All title characters settle at unit scale after their three native phases.");
                foreach(var curve in titleCurves)CheckArc(curve.GetComponent<TMP_Text>());
                Capture("unity-native-curved-win-title");
                game.OpenLevel(2);game.ShowDialog("LevelPauseDialog");wait=EditorApplication.timeSinceStartup+.2;break;
            case 2:
                var ordinary=GameObject.Find("LevelPauseDialog").GetComponentsInChildren<RoomCurvedText>();
                Require(ordinary.Length==1 && !ordinary[0].IsAnimating,"An ordinary dialog uses the same curve renderer without starting the victory animation.");
                CheckArc(ordinary[0].GetComponent<TMP_Text>());Capture("unity-native-curved-pause-title");
                game.OpenLevel(2);wait=EditorApplication.timeSinceStartup+.1;break;
            case 3:
                Require(errors.Count==0,"The changed title renderer and cleanup captured zero runtime errors.");
                report.Add("Scope: all serialized original curve identities; one four-layer victory title and one static dialog title. Prior reward, level and layout evidence reused. No APK build.");Finish(0);break;
        }
    }
}
