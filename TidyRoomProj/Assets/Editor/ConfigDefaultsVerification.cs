using System;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;

public static partial class PickupEffectsVerification
{
    static bool ConfigDefaultsCheck=>SessionState.GetBool(Session+".ConfigDefaults",false);
    [MenuItem("Tidy Room/Verify Structured Config Defaults")]
    static void RunConfigDefaults(){SessionState.SetBool(Session+".ConfigDefaults",true);RunRemoteConfig();}
    static void TickConfigDefaults()
    {
        switch(step++)
        {
            case 0:
                Require((int)typeof(RoomGame).GetField("profileTutorialLevel",PrivateInstance).GetValue(game)==3,
                    "Without a supplied profile config the existing observed level-three tutorial fallback is retained.");
                var partial=new FetchAllRemoteConfigsResponse{Version=21};partial.Configs.Add(Config("ProfileConfig","{\"NameMinLength\":4}"));game.ApplyRemoteConfigResponse(partial);
                Require(game.ProfileConfig.nameMinLength==4 && game.ProfileConfig.nameMaxLength==15 && game.ProfileConfig.Cost(1)==900,
                    "A partial remote profile object applies its field and retains the original constructor's omitted length/cost defaults.");
                Require((int)typeof(RoomGame).GetField("profileTutorialLevel",PrivateInstance).GetValue(game)==9,
                    "When a profile object is supplied, omitted TutorialLevel uses the verified native constructor value nine.");
                game.OpenLevel(9);InvokeGame("ShowHome");
                Require(game.Progress.profileTutorialShown,"The resulting profile tutorial config reaches the existing home tutorial entrance.");
                game.OpenLevel(2);break;
            case 1:
                Require(errors.Count==0,"The partial structured-config binding captured zero runtime errors.");
                report.Add("Scope: one partial ProfileConfig and its actual tutorial entrance; previous full-profile and native hint-default validation reused. No production request or APK build.");Finish(0);break;
        }
    }
}
