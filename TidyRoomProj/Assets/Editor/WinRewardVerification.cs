using System;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PickupEffectsVerification
{
    static bool WinReward=>SessionState.GetBool(Session+".WinReward",false);
    static bool WinGradient=>SessionState.GetBool(Session+".WinGradient",false);
    static RoomWinPresentation winView;
    static Transform winTag,winReward;
    static Vector3 winTagStart,winTagScale,winRewardScale,winAmountScale;
    [MenuItem("Tidy Room/Verify Win Reward Presentation")]
    static void RunWinReward(){SessionState.SetBool(Session+".WinReward",true);Run();}
    [MenuItem("Tidy Room/Verify Win Text Gradients")]
    static void RunWinGradient(){SessionState.SetBool(Session+".WinGradient",true);RunWinReward();}
    static WorldLabel WinAmount()=>GameObject.Find("LevelWinDialog").transform.Find("Root/Reward/Coin/Root/Text").GetComponent<WorldLabel>();
    static void TapWinContinue()
    {
        var button=GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward/ContinueButton");
        game.Tap(game.roomCamera.WorldToScreenPoint(button.position));
    }
    static void TickWinReward()
    {
        if(WinGradient){TickWinGradient();return;}
        if(WinTitle){TickWinTitle();return;}
        if(step==1 && winView.IntroElapsed<1.2f)return;
        if(step==2 && !winView.Revealed)return;
        if(step==3 && winView.RewardElapsed<.6f)return;
        if(step==4 && winView.RewardElapsed<.86f)return;
        if(step==5 && winView.RewardElapsed<1.1f)return;
        if(step==6 && winView.RewardElapsed<1.65f)return;
        if(step==8 && (!winView.Revealed || winView.RewardElapsed<.6f))return;
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();
                winTag=winView.transform.Find("Root/DialogMultiplierTag");winReward=winView.transform.Find("Root/Reward");
                winTagStart=winTag.position;winTagScale=winTag.localScale;winRewardScale=Vector3.one*1.515377f;
                winAmountScale=WinAmount().transform.localScale;
                Require(game.LevelNumber==4 && RoomCatalog.Level(4).Difficulty==1 && !winView.Revealed && !winView.CanContinue,"One coherent hard-room victory seed enters the original logo stage with reward actions blocked.");
                Require(winReward.localScale==Vector3.zero,"The reward starts at zero scale while the logo animation remains visible.");
                TapWinContinue();Require(!game.IsHome && game.Progress.coins==1000,"An early continue touch cannot claim a reward while the native sequence is paused.");
                break;
            case 1:
                Require(!winView.Revealed && winView.transform.Find("Logo").gameObject.activeInHierarchy,
                    "At 1.2 seconds the original automatic sequence is still waiting/shrinking; it does not reveal early.");
                Require(winView.GetComponentsInChildren<ParticleSystem>().Any(system=>system.name.StartsWith("LevelWinConfettiParticle",StringComparison.Ordinal) && system.particleCount>0),
                    "The restored native confetti emits during the logo stage, before the reward counter.");
                break;
            case 2:
                Require(winView.IntroElapsed>=1.45f && !winView.CanContinue,"Automatic reveal follows the native .5+.5+.45 delay and begins with the .4-second button restriction.");
                TapWinContinue();Require(!game.IsHome && game.Progress.coins==1000,"A touch during the revealed counter's initial pop remains blocked.");
                break;
            case 3:
                Require(winView.CanContinue && WinAmount().caption=="20" && winTag.gameObject.activeSelf,"The existing base counter settles at twenty and enables actions while the separate multiplier sequence continues.");
                Require(winTag.GetComponentsInChildren<SpriteRenderer>().Any(sprite=>sprite.color.a>.95f),"The original tag finishes its fade and small squash before travelling.");
                Capture("unity-native-win-tag-ready");break;
            case 4:
                Require(winTag.position.y>winTagStart.y+.3f && winTag.localScale.y>winTagScale.y,
                    "The tag follows the native two-part Y arc and travel stretch, rather than a single parabolic interpolation.");
                Capture("unity-native-win-tag-flight");break;
            case 5:
                Require(!winTag.gameObject.activeSelf && WinAmount().caption=="60","The hard multiplier impact hides the tag and changes the visible count from twenty to sixty.");
                var hit=GameObject.Find("UIHitParticles");
                Require(hit && hit.GetComponent<SortingGroup>().sortingLayerName=="Dialog" && hit.GetComponent<SortingGroup>().sortingOrder==1000 &&
                    hit.GetComponentsInChildren<ParticleSystem>().Any(system=>system.particleCount>0),
                    "The impact uses the original editable reward-hit particles in their native dialog sorting scope.");
                Capture("unity-native-win-tag-impact");break;
            case 6:
                Require((winReward.localScale-winRewardScale).sqrMagnitude<.000001f && (WinAmount().transform.localScale-winAmountScale).sqrMagnitude<.000001f,
                    "The reward pop and post-impact text punch both return to their native resting scales.");
                TapWinContinue();Require(game.IsHome && game.LevelNumber==5 && game.Progress.coins==1060,"One normal claim touch after the changed presentation commits the existing sixty-coin reward once.");
                wait=EditorApplication.timeSinceStartup+.1;break;
            case 7:
                game.OpenLevel(9);game.ShowDialog("LevelWinDialog");winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();break;
            case 8:
                var face=winView.transform.Find("Root/DialogMultiplierTag/FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag/Multiplier Reward");
                var x=face.Find("x").GetComponent<WorldLabel>();var number=face.Find("Text").GetComponent<WorldLabel>();
                Require(number.caption=="5" && x.styleKey!=number.styleKey && x.underOffsetX!=number.underOffsetX,
                    "The super-hard asset preview uses its distinct original X and multiplier text materials.");
                Capture("unity-native-super-win-tag");game.OpenLevel(2);wait=EditorApplication.timeSinceStartup+.1;break;
            case 9:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomWinPresentation>() && game.Progress.coins==1060 && errors.Count==0,
                    "Room change cleans the preview and preserves the single claim without runtime errors.");
                report.Add("Scope: one seeded hard-room presentation and real claim, one super-hard style preview; no gameplay replay, production ads or APK build. Earlier reward amounts and coin-flight checks reused.");
                Finish(0);break;
        }
    }
    static void TickWinGradient()
    {
        if(step==1 && (!winView.Revealed || winView.RewardElapsed<.6f))return;
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                int count=0;
                foreach(string name in new[]{"LevelWinDialog","GenericRewardAnimation"})
                    foreach(var label in Resources.Load<GameObject>("Views/"+name).GetComponentsInChildren<WorldLabel>(true).Where(label=>label.vertexGradient))
                    {
                        count++;Require(Mathf.Abs(label.gradientTopLeft.r-.99215686f)<.000001f && Mathf.Abs(label.gradientBottomLeft.g-.69803923f)<.000001f,
                            "The enabled original gradient imports its exact serialized gold corners in "+name+".");
                    }
                Require(count==3,"Exactly the three original enabled gradients are migrated; unchanged text remains outside this check.");
                winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();break;
            case 1:
                var face=winView.transform.Find("Root/DialogMultiplierTag/FixRoot/Root/Animator/TagConnectRoot/TagConnect/TagRoot/Tag/Multiplier Reward");
                foreach(string name in new[]{"x","Text"})
                {
                    var label=face.Find(name).GetComponent<TMPro.TMP_Text>();label.ForceMeshUpdate();
                    Require(label.enableVertexGradient && label.colorGradient.topLeft!=label.colorGradient.bottomLeft,
                        "The live "+name+" text enables its original per-vertex gradient.");
                    var character=label.textInfo.characterInfo.First(value=>value.isVisible);
                    var colors=label.textInfo.meshInfo[character.materialReferenceIndex].colors32;
                    Require(!colors[character.vertexIndex].Equals(colors[character.vertexIndex+1]),"The rendered bottom and top glyph vertices carry different gold colors.");
                }
                Require(face.Find("x").GetComponent<WorldLabel>().caption=="+","The original plus glyph is retained without changing the native label to another symbol.");
                Capture("unity-native-win-gold-gradient");game.OpenLevel(2);wait=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                Require(errors.Count==0,"The changed gradient import and representative live text captured zero runtime errors.");
                report.Add("Scope: three original gradient references and one shared live text family; previous reward timing, tag flight, claim and particle checks reused. No level replay or APK build.");
                Finish(0);break;
        }
    }
}
