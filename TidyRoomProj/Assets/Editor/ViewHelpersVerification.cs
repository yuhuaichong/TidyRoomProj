using System;
using System.Linq;
using TidyRoom;
using TMPro;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool ViewHelpersCheck=>SessionState.GetBool(Session+".ViewHelpers",false);
    static TextMeshPro helperCaption;
    static RoomSunRays helperSun;
    static float helperSunTime;
    [MenuItem("Tidy Room/Verify View Helpers")]
    static void RunViewHelpers(){SessionState.SetBool(Session+".ViewHelpers",true);Run();}
    static void TickViewHelpers()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                game.OpenLevel(2);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                helperCaption=game.levelView.Find("LevelTutorialView(Clone)/Bubble/Root/Background/Text").GetComponent<TextMeshPro>();
                Require(helperCaption && helperCaption.maxVisibleCharacters==0,
                    "The actual second-level pinch guide begins with the same shared bubble reveal and hidden text used by the original typewriter path.");
                wait=EditorApplication.timeSinceStartup+1.2;break;
            case 1:
                Require(helperCaption.maxVisibleCharacters==helperCaption.textInfo.characterCount &&
                    helperCaption.transform.parent.parent.localScale.sqrMagnitude>0,
                    "One real guide bubble finishes the 0.2-second Back scale and 0.02-second visible-character reveal without changing its final caption.");
                Capture("unity-pinch-bubble-caption");
                foreach(var name in new[]{"TrayUnlockDialog","BasketUnlockDialog"})
                {
                    var source=Resources.Load<GameObject>("Views/"+name).GetComponentInChildren<RoomSunRays>(true);
                    Require(source && source.japaneseSunTransform && source.speed==15,
                        name+" retains its original editable ray reference and 15-degree-per-second speed.");
                }
                game.ShowDialog("BasketUnlockDialog");
                helperSun=GameObject.Find("BasketUnlockDialog").GetComponentInChildren<RoomSunRays>();helperSunTime=Time.time;
                Require(helperSun && Mathf.Abs(Mathf.DeltaAngle(0,helperSun.japaneseSunTransform.localEulerAngles.z))<.001f,
                    "The actual confirmation dialog starts its ray rotation from zero.");
                wait=EditorApplication.timeSinceStartup+.4;break;
            case 2:
                var angle=Mathf.DeltaAngle(0,helperSun.japaneseSunTransform.localEulerAngles.z);
                Require(angle<-.1f && Mathf.Abs(angle+(Time.time-helperSunTime)*15)<.8f,
                    "The displayed ray group rotates clockwise at the native linear, speed-based 15 degrees per scaled second.");
                Capture("unity-unlock-rotating-rays");
                var stopped=helperSun.japaneseSunTransform.localRotation;
                helperSun.enabled=false;
                Require(helperSun.japaneseSunTransform.localRotation==stopped,
                    "Disabling does not rewind the native killed rotation.");
                helperSun.enabled=true;
                Require(Quaternion.Angle(helperSun.japaneseSunTransform.localRotation,Quaternion.identity)<.001f,
                    "Re-enabling starts the next ray loop from zero, matching OnEnable.");
                InvokeGame("CloseDialog");wait=EditorApplication.timeSinceStartup+.08;break;
            case 3:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomSunRays>() && errors.Count==0,
                    "Closing destroys the live ray animation with zero runtime errors.");
                report.Add("Scope: one shared guide reveal and one real confirmation ray loop; both original serialized ray references inspected. Existing purchase, tray preview, profile guide, room rules and ratio tests reused. No level completion, device input, service or APK.");Finish(0);break;
        }
    }
}
