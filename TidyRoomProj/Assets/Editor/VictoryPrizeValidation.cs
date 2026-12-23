using System;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool VictoryPrize=>SessionState.GetBool(Connection+".WinReward",false);
    static bool VictoryGradient=>SessionState.GetBool(Connection+".WinGradient",false);
    static ChamberVictoryDisplay victoryPanel;
    static Transform victoryTag,victoryPrize;
    static Vector3 victoryTagBegin,victoryTagSize,victoryPrizeSize,victoryQuantitySize;
    [MenuItem("Tidy Room/Verify Win Reward Presentation")]
    static void RunVictoryPrize(){SessionState.SetBool(Connection+".WinReward",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Win Text Gradients")]
    static void RunVictoryGradient(){SessionState.SetBool(Connection+".WinGradient",true);RunVictoryPrize();}
    static SceneCaption VictoryQuantity()=>GameObject.Find("LevelWinDialog").transform.Find("Root/Reward/Coin/Root/Text").GetComponent<SceneCaption>();
    static void TapVictoryResume()
    {
        var controlEntry=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));
    }
    static void PulseVictoryPrize()
    {
        if(VictoryGradient){PulseVictoryGradient();return;}
        if(VictoryHeading){PulseVictoryHeading();return;}
        if(phaseEntryEntry==1 && victoryPanel.WelcomePassed<1.2f)return;
        if(phaseEntryEntry==2 && !victoryPanel.RevealedEntry)return;
        if(phaseEntryEntry==3 && victoryPanel.PrizePassed<.6f)return;
        if(phaseEntryEntry==4 && victoryPanel.PrizePassed<.86f)return;
        if(phaseEntryEntry==5 && victoryPanel.PrizePassed<1.1f)return;
        if(phaseEntryEntry==6 && victoryPanel.PrizePassed<1.65f)return;
        if(phaseEntryEntry==8 && (!victoryPanel.RevealedEntry || victoryPanel.PrizePassed<.6f))return;
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();
                victoryTag=victoryPanel.transform.Find("Root/DialogMultiplierTag");victoryPrize=victoryPanel.transform.Find("Root/Reward");
                victoryTagBegin=victoryTag.position;victoryTagSize=victoryTag.localScale;victoryPrizeSize=Vector3.one*1.515377f;
                victoryQuantitySize=VictoryQuantity().transform.localScale;
                Assert(sessionEntry.StageOrdinal==4 && ChamberDirectory.StageEntry(4).Difficulty==1 && !victoryPanel.RevealedEntry && !victoryPanel.AllowResume,"One coherent hard-room victory seed enters the original logo stage with reward actions blocked.");
                Assert(victoryPrize.localScale==Vector3.zero,"The reward starts at zero scale while the logo animation remains visible.");
                TapVictoryResume();Assert(!sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.coins==1000,"An early continue touch cannot claim a reward while the native sequence is paused.");
                break;
            case 1:
                Assert(!victoryPanel.RevealedEntry && victoryPanel.transform.Find("Logo").gameObject.activeInHierarchy,
                    "At 1.2 seconds the original automatic sequence is still waiting/shrinking; it does not reveal early.");
                Assert(victoryPanel.GetComponentsInChildren<ParticleSystem>().Any(systemEntry=>systemEntry.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal) && systemEntry.particleCount>0),
                    "The restored native confetti emits during the logo stage, before the reward counter.");
                break;
            case 2:
                Assert(victoryPanel.WelcomePassed>=1.45f && !victoryPanel.AllowResume,"Automatic reveal follows the native .5+.5+.45 delay and begins with the .4-second button restriction.");
                TapVictoryResume();Assert(!sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.coins==1000,"A touch during the revealed counter's initial pop remains blocked.");
                break;
            case 3:
                Assert(victoryPanel.AllowResume && VictoryQuantity().caption=="20" && victoryTag.gameObject.activeSelf,"The existing base counter settles at twenty and enables actions while the separate multiplier sequence continues.");
                Assert(victoryTag.GetComponentsInChildren<SpriteRenderer>().Any(imageEntry=>imageEntry.color.a>.95f),"The original tag finishes its fade and small squash before travelling.");
                CaptureEntry("unity-native-win-tag-ready");break;
            case 4:
                Assert(victoryTag.position.y>victoryTagBegin.y+.3f && victoryTag.localScale.y>victoryTagSize.y,
                    "The tag follows the native two-part Y arc and travel stretch, rather than a single parabolic interpolation.");
                CaptureEntry("unity-native-win-tag-flight");break;
            case 5:
                Assert(!victoryTag.gameObject.activeSelf && VictoryQuantity().caption=="60","The hard multiplier impact hides the tag and changes the visible count from twenty to sixty.");
                var hitEntry=GameObject.Find("UIHitParticles");
                Assert(hitEntry && hitEntry.GetComponent<SortingGroup>().sortingLayerName=="Dialog" && hitEntry.GetComponent<SortingGroup>().sortingOrder==1000 &&
                    hitEntry.GetComponentsInChildren<ParticleSystem>().Any(systemEntry=>systemEntry.particleCount>0),
                    "The impact uses the original editable reward-hit particles in their native dialog sorting scope.");
                CaptureEntry("unity-native-win-tag-impact");break;
            case 6:
                Assert((victoryPrize.localScale-victoryPrizeSize).sqrMagnitude<.000001f && (VictoryQuantity().transform.localScale-victoryQuantitySize).sqrMagnitude<.000001f,
                    "The reward pop and post-impact text punch both return to their native resting scales.");
                TapVictoryResume();Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==5 && sessionEntry.AdvanceEntryEntry.coins==1060,"One normal claim touch after the changed presentation commits the existing sixty-coin reward once.");
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 7:
                sessionEntry.EnterStage(9);sessionEntry.PresentPopup("LevelWinDialog");victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();break;
            case 8:
                var faceEntry=victoryPanel.transform.Find("Root/DialogMultiplierTag/FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag/Multiplier Reward");
                var xEntry=faceEntry.Find("x").GetComponent<SceneCaption>();var ordinal=faceEntry.Find("Text").GetComponent<SceneCaption>();
                Assert(ordinal.caption=="5" && xEntry.styleKey!=ordinal.styleKey && xEntry.underOffsetX!=ordinal.underOffsetX,
                    "The super-hard asset preview uses its distinct original X and multiplier text materials.");
                CaptureEntry("unity-native-super-win-tag");sessionEntry.EnterStage(2);waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 9:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberVictoryDisplay>() && sessionEntry.AdvanceEntryEntry.coins==1060 && issuesEntry.Count==0,
                    "Room change cleans the preview and preserves the single claim without runtime errors.");
                summaryEntryEntry.Add("Scope: one seeded hard-room presentation and real claim, one super-hard style preview; no gameplay replay, production ads or APK build. Earlier reward amounts and coin-flight checks reused.");
                FinishEntryEntry(0);break;
        }
    }
    static void PulseVictoryGradient()
    {
        if(phaseEntryEntry==1 && (!victoryPanel.RevealedEntry || victoryPanel.PrizePassed<.6f))return;
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                int totalEntry=0;
                foreach(string titleEntry in new[]{"LevelWinDialog","GenericRewardAnimation"})
                    foreach(var captionEntry in Resources.Load<GameObject>("Views/"+titleEntry).GetComponentsInChildren<SceneCaption>(true).Where(captionEntry=>captionEntry.vertexGradient))
                    {
                        totalEntry++;Assert(Mathf.Abs(captionEntry.gradientTopLeft.r-.99215686f)<.000001f && Mathf.Abs(captionEntry.gradientBottomLeft.g-.69803923f)<.000001f,
                            "The enabled original gradient imports its exact serialized gold corners in "+titleEntry+".");
                    }
                Assert(totalEntry==3,"Exactly the three original enabled gradients are migrated; unchanged text remains outside this check.");
                victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();break;
            case 1:
                var faceEntry=victoryPanel.transform.Find("Root/DialogMultiplierTag/FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag/Multiplier Reward");
                foreach(string titleEntry in new[]{"x","Text"})
                {
                    var captionEntry=faceEntry.Find(titleEntry).GetComponent<TMPro.TMP_Text>();captionEntry.ForceMeshUpdate();
                    Assert(captionEntry.enableVertexGradient && captionEntry.colorGradient.topLeft!=captionEntry.colorGradient.bottomLeft,
                        "The live "+titleEntry+" text enables its original per-vertex gradient.");
                    var characterEntry=captionEntry.textInfo.characterInfo.First(entryEntryEntry=>entryEntryEntry.isVisible);
                    var colorsEntry=captionEntry.textInfo.meshInfo[characterEntry.materialReferenceIndex].colors32;
                    Assert(!colorsEntry[characterEntry.vertexIndex].Equals(colorsEntry[characterEntry.vertexIndex+1]),"The rendered bottom and top glyph vertices carry different gold colors.");
                }
                Assert(faceEntry.Find("x").GetComponent<SceneCaption>().caption=="+","The original plus glyph is retained without changing the native label to another symbol.");
                CaptureEntry("unity-native-win-gold-gradient");sessionEntry.EnterStage(2);waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                Assert(issuesEntry.Count==0,"The changed gradient import and representative live text captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: three original gradient references and one shared live text family; previous reward timing, tag flight, claim and particle checks reused. No level replay or APK build.");
                FinishEntryEntry(0);break;
        }
    }
}

}
