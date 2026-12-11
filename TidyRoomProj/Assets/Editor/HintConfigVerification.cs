using System;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool HintConfigCheck=>SessionState.GetBool(Session+".HintConfig",false);
    static bool hadHintsPref;
    static int previousHintsPref;
    [MenuItem("Tidy Room/Verify Hint Config")]
    static void RunHintConfig(){SessionState.SetBool(Session+".HintConfig",true);RunRemoteConfig();}
    static void DisposeHintConfig()
    {
        if(hadHintsPref)PlayerPrefs.SetInt("TidyRoom.Hints",previousHintsPref);else PlayerPrefs.DeleteKey("TidyRoom.Hints");
    }
    static void HintIdle(float value)=>typeof(RoomGame).GetField("idleSeconds",PrivateInstance).SetValue(game,value);
    static int HintCount=>(int)typeof(RoomGame).GetField("hintsUsed",PrivateInstance).GetValue(game);
    static bool HasHint=>typeof(RoomGame).GetField("highlighted",PrivateInstance).GetValue(game)!=null;
    static void HintSettings(string json)
    {
        var response=new FetchAllRemoteConfigsResponse{Version=20};response.Configs.Add(Config("HintConfig",json));game.ApplyRemoteConfigResponse(response);
    }
    static void TickHintConfig()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                hadHintsPref=PlayerPrefs.HasKey("TidyRoom.Hints");previousHintsPref=PlayerPrefs.GetInt("TidyRoom.Hints",1);PlayerPrefs.SetInt("TidyRoom.Hints",1);
                var defaults=RoomHintConfig.Parse("{}");var fixedValues=RoomHintConfig.Parse("{\"Delays\":[0,-5,2],\"MaxUses\":-2}");
                Require(defaults.Delays.Length==3 && defaults.GetDelay(0)==10 && defaults.GetDelay(3)==20 && defaults.MaxUses==3,
                    "Missing hint fields preserve the native constructor defaults and last-delay reuse.");
                Require(fixedValues.GetDelay(0)==1 && fixedValues.GetDelay(1)==1 && fixedValues.GetDelay(5)==2 && fixedValues.MaxUses== -1,
                    "Native validation raises nonpositive delays to one and normalizes limits below minus one to unlimited.");
                game.OpenLevel(3);HintSettings("{\"Delays\":[1],\"MaxUses\":1}");
                HintIdle(0);InvokeGame("TickHint");Require(!HasHint && HintCount==0,"A configured hint is not shown before its delay.");
                HintIdle(2);InvokeGame("TickHint");Require(HasHint && HintCount==1,"The real hint entrance consumes its first configured use after the delay.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                Capture("unity-configured-hint");InvokeGame("ClearHint");
                HintIdle(2);InvokeGame("TickHint");Require(!HasHint && HintCount==1,"A positive use limit blocks another hint after the accepted count.");
                HintSettings("{\"Delays\":[1],\"MaxUses\":-1}");HintIdle(2);InvokeGame("TickHint");
                Require(HasHint && HintCount==2,"Unlimited configuration reuses the last delay beyond the list length through the existing hint renderer.");
                InvokeGame("ClearHint");HintSettings("{\"Delays\":[1],\"MaxUses\":0}");HintIdle(2);InvokeGame("TickHint");
                Require(!HasHint && HintCount==2,"A zero configured use limit disables additional hints.");
                game.OpenLevel(2);break;
            case 2:
                Require(errors.Count==0,"The changed hint consumer captured zero runtime errors.");
                report.Add("Scope: native hint defaults/validation and one shared live entrance with finite, unlimited and disabled rules. Existing hint art, touch, tutorial and level-family checks reused; no production request or APK build.");Finish(0);break;
        }
    }
}
