using System;
using System.Collections.Generic;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool SoundEventsInspect=>SessionState.GetBool(Connection+".AudioEvents",false);
    [MenuItem("Tidy Room/Verify Failure Audio Events")]
    static void RunSoundEvents()
    {
        SessionState.SetInt(Connection+".AudioSoundPreference",PlayerPrefs.GetInt("TidyRoom.Sound",1));
        SessionState.SetInt(Connection+".AudioMusicPreference",PlayerPrefs.GetInt("TidyRoom.Music",1));
        PlayerPrefs.SetInt("TidyRoom.Sound",1);
        PlayerPrefs.SetInt("TidyRoom.Music",1);
        SessionState.SetBool(Connection+".AudioEvents",true);RunEntryEntry();
    }
    static Dictionary<SoundSampleKind,float> PlayedSoundsEntry=>(Dictionary<SoundSampleKind,float>)typeof(ChamberSession).GetField("latestAudio",InternalInstance).GetValue(sessionEntry);
    static void AssertSound(SoundSampleKind kindEntryEntry,string sampleEntry,float volumeEntry)
    {
        Assert(PlayedSoundsEntry.ContainsKey(kindEntryEntry) && sessionEntry.GetComponents<AudioSource>().Any(originEntryEntry=>originEntryEntry.clip && originEntryEntry.clip.name==sampleEntry &&
            Mathf.Abs(originEntryEntry.volume-volumeEntry)<.0001f && Mathf.Abs(originEntryEntry.pitch-1)<.0001f),
            kindEntryEntry+" binds its native event, original clip, volume and fixed pitch.");
    }
    static void PulseSoundEvents()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.EnterStage(3);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));PlayedSoundsEntry.Clear();
                sessionEntry.AdvanceEntryEntry.started=true;sessionEntry.AdvanceEntryEntry.seconds=.01f;sessionEntry.enableLevelTimer=true;
                break;
            case 1:
                if(sessionEntry.Popup!="LevelTimeOutFailDialog"){phaseEntryEntry--;return;}
                AssertSound(SoundSampleKind.StageFail,"LevelFailSFX",.53f);
                Assert(!((AudioSource)typeof(ChamberSession).GetField("melody",InternalInstance).GetValue(sessionEntry)).isPlaying,
                    "The actual failure stops level music when native SFX is enabled.");
                Assert(sessionEntry.AdvanceEntryEntry.timeoutFailures==1,"A real countdown expiry records only one failure while its dialog stays open.");
                InvokeSession("ResumeRound",true);
                AssertSound(SoundSampleKind.MomentAdded,"RewardClaimSFX",.78f);
                Assert(((AudioSource)typeof(ChamberSession).GetField("melody",InternalInstance).GetValue(sessionEntry)).isPlaying,
                    "The existing continuation restarts the same level music when music is enabled.");
                Assert(sessionEntry.Popup=="" && sessionEntry.AdvanceEntryEntry.seconds>29 && sessionEntry.AdvanceEntryEntry.coins==100 && sessionEntry.AdvanceEntryEntry.continuesUsed==1,
                    "The existing paid time continuation adds its native cue without changing its once-only 900-coin debit or 30-second grant.");
                waitEntry=EditorApplication.timeSinceStartup+.12;break;
            case 2:
                sessionEntry.PresentPopup("LevelTimeOutFailDialog");InvokeSession("FinishLossEntry");
                AssertSound(SoundSampleKind.StageLose,"LevelLoseSFX",1);
                Assert(sessionEntry.Popup=="LevelLoseDialog" && sessionEntry.AdvanceEntryEntry.lost && sessionEntry.AdvanceEntryEntry.timeoutFailures==1 && issuesEntry.Count==0,
                    "Confirming loss uses its distinct native sound and keeps the existing loss state with zero runtime errors.");
                InvokeSession("DismissPopup");sessionEntry.EnterStage(3);PlayedSoundsEntry.Clear();
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(sessionEntry.levelView.Find("UI/Top/PauseButton").position));
                AssertSound(SoundSampleKind.ControlTap,"ButtonClickSFX",1);
                Assert(sessionEntry.Popup=="LevelPauseDialog","The shared sound rectangle preserves the actual pause action.");
                PlayedSoundsEntry.Clear();
                IdentityTap("Root/ContinueButton");
                AssertSound(SoundSampleKind.ControlTap,"ButtonClickSFX",1);
                Assert(sessionEntry.Popup=="","A real modal Continue touch uses the same native non-silent button cue.");
                var recordsEntry=UnityEngine.Resources.LoadAll<GameObject>("Views").SelectMany(templateEntry=>templateEntry.GetComponentsInChildren<ChamberControlAudio>(true)).ToArray();
                Assert(recordsEntry.Length==154 && recordsEntry.Count(controlEntry=>controlEntry.silent)==1 && recordsEntry.All(controlEntry=>controlEntry.hitTransform),
                    "All 154 enabled original CustomButton rectangles retain their exact silent flags, including the one silent control.");
                summaryEntryEntry.Add("Native sources: LevelFailDialogAction.Execute 0x27b61d8, LevelLoseDialogAction.Execute 0x27b6434, EgoManager.PlayOn 0x2877d08, AudioManager stop/restart 0x2777bf8/0x2777c2c and CustomButton.Interaction 0x28c11f4. Scope: one expiry/continuation/loss plus one ordinary and one modal button; no route replay, production service, device input or APK. Basket feedback remains a separate confirmed gap.");
                FinishEntryEntry(0);break;
        }
    }
}

}
