using System;
using System.IO;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool DialogMotion=>SessionState.GetBool(Session+".DialogMotion",false);
    static RoomDialogPresentation dialogMotion;
    static Transform dialogBody;
    static SpriteRenderer dialogShade;
    static float dialogScaleMin,dialogScaleMax,dialogTargetAlpha;
    [Serializable] sealed class DialogRecord {public string name,root,shade;public int kind;}
    [Serializable] sealed class DialogRecords {public DialogRecord[] entries;}
    [MenuItem("Tidy Room/Verify Dialog Presentation")]
    static void RunDialogMotion(){SessionState.SetBool(Session+".DialogMotion",true);Run();}
    static void DialogFamily(string name)
    {
        game.ShowDialog(name);dialogMotion=GameObject.Find(name).GetComponent<RoomDialogPresentation>();
        dialogBody=dialogMotion.transform.Find("Root");dialogShade=dialogMotion.transform.Find("Blackout").GetComponent<SpriteRenderer>();
        dialogTargetAlpha=Resources.Load<GameObject>("Views/"+name).transform.Find("Blackout").GetComponent<SpriteRenderer>().color.a;
    }
    static void TickDialogMotion()
    {
        if(step==1)
        {
            float scale=dialogBody.localScale.x/dialogMotion.BaseScale.x;
            dialogScaleMin=Mathf.Min(dialogScaleMin,scale);dialogScaleMax=Mathf.Max(dialogScaleMax,scale);
            if(dialogMotion.Elapsed<.25f)return;
        }
        if((step==2 || step==3) && dialogMotion.Elapsed<.15f)return;
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var records=JsonUtility.FromJson<DialogRecords>(Resources.Load<TextAsset>("DialogPresentation").text).entries;
                Require(records.Length==27 && records.Count(record=>record.kind==0)==24 && records.Count(record=>record.kind==1)==2 && records.Count(record=>record.kind==2)==1,
                    "All 27 original base dialogs are assigned to their native standard, failure and no-scale families.");
                foreach(var record in records)
                {
                    var prefab=Resources.Load<GameObject>("Views/"+record.name);
                    Require(prefab && prefab.transform.Find(record.root) && (string.IsNullOrEmpty(record.shade) || prefab.transform.Find(record.shade).GetComponent<SpriteRenderer>()),
                        "Original root and shade references remain editable: "+record.name);
                }
                DialogFamily("LevelPauseDialog");
                Require(Mathf.Abs(dialogBody.localScale.x/dialogMotion.BaseScale.x-1.01f)<.00001f && dialogShade.color.a==0,
                    "The standard dialog begins at the original 1.01 scale and transparent shade.");
                dialogScaleMin=dialogScaleMax=1.01f;break;
            case 1:
                Require(dialogScaleMax>1.012f && dialogScaleMin<.9995f && (dialogBody.localScale-dialogMotion.BaseScale).sqrMagnitude<.000001f,
                    "The live three-phase standard entry overshoots, undershoots and returns to its layout scale.");
                Require(Mathf.Abs(dialogShade.color.a-dialogTargetAlpha)<.0001f,"The shared fade reaches the original serialized shade opacity.");
                Capture("unity-native-dialog-pause");
                game.ApplyLayout(540,1260,new Rect(0,36,540,1188));
                Require((dialogBody.localScale-dialogMotion.BaseScale).sqrMagnitude<.000001f && Mathf.Abs(dialogBody.localPosition.y)<.0001f,
                    "Safe-area layout changes preserve the completed native scale without accumulating animation multipliers.");
                DialogFamily("LevelTimeOutFailDialog");break;
            case 2:
                Require(Mathf.Abs(dialogBody.localScale.x/dialogMotion.BaseScale.x-1.02f)<.00001f,
                    "The failure family ends at its native 1.02 scale instead of adding the standard return phases.");
                Require(Mathf.Abs(dialogShade.color.a-dialogTargetAlpha)<.0001f,"Failure uses the same original shade fade.");
                Capture("unity-native-dialog-failure");DialogFamily("ShopDialog");
                Require((dialogBody.localScale-dialogMotion.BaseScale).sqrMagnitude<.000001f && dialogShade.color.a==0,
                    "The shop override suppresses scale animation while retaining the shared shade fade.");break;
            case 3:
                Require((dialogBody.localScale-dialogMotion.BaseScale).sqrMagnitude<.000001f && Mathf.Abs(dialogShade.color.a-dialogTargetAlpha)<.0001f,
                    "The shop remains at its layout scale after the fade.");
                Capture("unity-native-dialog-shop");var previous=dialogMotion.gameObject;
                game.OpenLevel(2);Require(!previous.activeSelf,"Closing a dialog hides it immediately, matching native Hide without an invented exit tween.");
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomDialogPresentation>() && errors.Count==0,
                    "Dialog replacement and close leave no live presentation component or runtime error.");
                report.Add("Scope: source reference coverage for 27 dialogs, one representative per three animation families and one layout change. Existing business, reward, input and aspect-ratio checks reused. No APK build.");Finish(0);break;
        }
    }
}
