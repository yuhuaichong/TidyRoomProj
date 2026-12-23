using System;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool SettingsStandardsInspect=>SessionState.GetBool(Connection+".ConfigDefaults",false);
    [MenuItem("Tidy Room/Verify Structured Config Defaults")]
    static void RunSettingsStandards(){SessionState.SetBool(Connection+".ConfigDefaults",true);RunOnlineSettings();}
    static void PulseSettingsStandards()
    {
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert((int)typeof(ChamberSession).GetField("identityLessonStage",InternalInstance).GetValue(sessionEntry)==3,
                    "Without a supplied profile config the existing observed level-three tutorial fallback is retained.");
                var partialEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=21};partialEntry.ConfigsEntry.Add(Settings("ProfileConfig","{\"NameMinLength\":4}"));sessionEntry.UseOnlineSettingsReply(partialEntry);
                Assert(sessionEntry.IdentitySettings.nameMinLength==4 && sessionEntry.IdentitySettings.nameMaxLength==15 && sessionEntry.IdentitySettings.CostEntry(1)==900,
                    "A partial remote profile object applies its field and retains the original constructor's omitted length/cost defaults.");
                Assert((int)typeof(ChamberSession).GetField("identityLessonStage",InternalInstance).GetValue(sessionEntry)==9,
                    "When a profile object is supplied, omitted TutorialLevel uses the verified native constructor value nine.");
                sessionEntry.EnterStage(9);InvokeSession("PresentHome");
                Assert(sessionEntry.AdvanceEntryEntry.profileTutorialShown,"The resulting profile tutorial config reaches the existing home tutorial entrance.");
                sessionEntry.EnterStage(2);break;
            case 1:
                Assert(issuesEntry.Count==0,"The partial structured-config binding captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: one partial ProfileConfig and its actual tutorial entrance; previous full-profile and native hint-default validation reused. No production request or APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
