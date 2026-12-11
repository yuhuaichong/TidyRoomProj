using System;
using System.Collections.Generic;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool AudioEventsCheck=>SessionState.GetBool(Session+".AudioEvents",false);
    [MenuItem("Tidy Room/Verify Failure Audio Events")]
    static void RunAudioEvents()
    {
        SessionState.SetInt(Session+".AudioSoundPreference",PlayerPrefs.GetInt("TidyRoom.Sound",1));
        SessionState.SetInt(Session+".AudioMusicPreference",PlayerPrefs.GetInt("TidyRoom.Music",1));
        PlayerPrefs.SetInt("TidyRoom.Sound",1);
        PlayerPrefs.SetInt("TidyRoom.Music",1);
        SessionState.SetBool(Session+".AudioEvents",true);Run();
    }
    static Dictionary<AudioClipType,float> PlayedSounds=>(Dictionary<AudioClipType,float>)typeof(RoomGame).GetField("lastSound",PrivateInstance).GetValue(game);
    static void RequireAudio(AudioClipType type,string clip,float volume)
    {
        Require(PlayedSounds.ContainsKey(type) && game.GetComponents<AudioSource>().Any(source=>source.clip && source.clip.name==clip &&
            Mathf.Abs(source.volume-volume)<.0001f && Mathf.Abs(source.pitch-1)<.0001f),
            type+" binds its native event, original clip, volume and fixed pitch.");
    }
    static void TickAudioEvents()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                game.OpenLevel(3);game.ApplyLayout(540,960,new Rect(0,0,540,960));PlayedSounds.Clear();
                game.Progress.started=true;game.Progress.seconds=.01f;game.enableLevelTimer=true;
                break;
            case 1:
                if(game.Dialog!="LevelTimeOutFailDialog"){step--;return;}
                RequireAudio(AudioClipType.LevelFail,"LevelFailSFX",.53f);
                Require(!((AudioSource)typeof(RoomGame).GetField("music",PrivateInstance).GetValue(game)).isPlaying,
                    "The actual failure stops level music when native SFX is enabled.");
                Require(game.Progress.timeoutFailures==1,"A real countdown expiry records only one failure while its dialog stays open.");
                InvokeGame("ContinueRound",true);
                RequireAudio(AudioClipType.TimeAdded,"RewardClaimSFX",.78f);
                Require(((AudioSource)typeof(RoomGame).GetField("music",PrivateInstance).GetValue(game)).isPlaying,
                    "The existing continuation restarts the same level music when music is enabled.");
                Require(game.Dialog=="" && game.Progress.seconds>29 && game.Progress.coins==100 && game.Progress.continuesUsed==1,
                    "The existing paid time continuation adds its native cue without changing its once-only 900-coin debit or 30-second grant.");
                wait=EditorApplication.timeSinceStartup+.12;break;
            case 2:
                game.ShowDialog("LevelTimeOutFailDialog");InvokeGame("FinishLoss");
                RequireAudio(AudioClipType.LevelLose,"LevelLoseSFX",1);
                Require(game.Dialog=="LevelLoseDialog" && game.Progress.lost && game.Progress.timeoutFailures==1 && errors.Count==0,
                    "Confirming loss uses its distinct native sound and keeps the existing loss state with zero runtime errors.");
                InvokeGame("CloseDialog");game.OpenLevel(3);PlayedSounds.Clear();
                game.Tap(game.roomCamera.WorldToScreenPoint(game.levelView.Find("UI/Top/PauseButton").position));
                RequireAudio(AudioClipType.ButtonClick,"ButtonClickSFX",1);
                Require(game.Dialog=="LevelPauseDialog","The shared sound rectangle preserves the actual pause action.");
                PlayedSounds.Clear();
                ProfileTap("Root/ContinueButton");
                RequireAudio(AudioClipType.ButtonClick,"ButtonClickSFX",1);
                Require(game.Dialog=="","A real modal Continue touch uses the same native non-silent button cue.");
                var records=UnityEngine.Resources.LoadAll<GameObject>("Views").SelectMany(prefab=>prefab.GetComponentsInChildren<RoomButtonSound>(true)).ToArray();
                Require(records.Length==154 && records.Count(button=>button.silent)==1 && records.All(button=>button.hitTransform),
                    "All 154 enabled original CustomButton rectangles retain their exact silent flags, including the one silent control.");
                report.Add("Native sources: LevelFailDialogAction.Execute 0x27b61d8, LevelLoseDialogAction.Execute 0x27b6434, EgoManager.PlayOn 0x2877d08, AudioManager stop/restart 0x2777bf8/0x2777c2c and CustomButton.Interaction 0x28c11f4. Scope: one expiry/continuation/loss plus one ordinary and one modal button; no route replay, production service, device input or APK. Basket feedback remains a separate confirmed gap.");
                Finish(0);break;
        }
    }
}
