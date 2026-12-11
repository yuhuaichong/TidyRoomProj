using System;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool TimerViewCheck=>SessionState.GetBool(Session+".TimerView",false);
    static RoomTimerView verifiedTimer;
    [MenuItem("Tidy Room/Verify Timer View")]
    static void RunTimerView(){SessionState.SetBool(Session+".TimerView",true);Run();}
    static void TickTimerView()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                game.enableLevelTimer=true;game.OpenLevel(3);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                verifiedTimer=game.levelView.Find("UI/Top/TimerView").GetComponent<RoomTimerView>();
                Require(verifiedTimer && verifiedTimer.newTimerShaderSpriteRenderer && verifiedTimer.warningVignetteSpriteRenderer &&
                    verifiedTimer.timerGradient.colorKeys.Length==7 && verifiedTimer.freezeTimerGradient.colorKeys.Length==2,
                    "The live original timer component retains both fill renderers, warning references and all original editable gradient keys.");
                var fill=verifiedTimer.newTimerShaderSpriteRenderer.sharedMaterial;
                Require(fill.shader.name=="Tidy Room/Timer Progress" && fill.shader.isSupported && !ShaderUtil.ShaderHasError(fill.shader) && fill.GetTexture("_FillTex") &&
                    verifiedTimer.warningVignetteSpriteRenderer.sharedMaterial.shader.name=="Tidy Room/Timer Vignette" &&
                    !ShaderUtil.ShaderHasError(verifiedTimer.warningVignetteSpriteRenderer.sharedMaterial.shader),
                    "The actual view uses the ported native GLES shaders and resolves its original fill texture rather than a white placeholder.");
                Require(RoomTimerView.WarningAt(30.5f,true,true)==0 && Mathf.Abs(RoomTimerView.WarningAt(29.5f,true,true)-1)<.0001f &&
                    RoomTimerView.WarningAt(29.5f,false,true)==0 && RoomTimerView.WarningAt(29,true,true)==0 &&
                    Mathf.Abs(RoomTimerView.WarningAt(19.5f,true,true)-1)<.0001f && RoomTimerView.WarningAt(19.5f,true,false)==0 &&
                    RoomTimerView.WarningAt(18.5f,true,true)==0 && Mathf.Abs(RoomTimerView.WarningAt(9.5f,false,false)-1)<.0001f &&
                    RoomTimerView.WarningAt(9,false,false)==0,
                    "Native 30/20-second one-second warning windows honor their load/add gates; the last ten seconds use the original one-second cosine pulse.");
                game.Progress.seconds=30.75f;verifiedTimer.Initialize(360,30.75f);game.Progress.started=true;
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 1:
                Require(game.Progress.seconds<30.75f && Mathf.Abs(verifiedTimer.CurrentRatio-game.Progress.seconds/360)<.00001f,
                    "The actual game countdown drives the native fill continuously between integer text changes.");
                game.Progress.started=false;game.Progress.seconds=29.5f;verifiedTimer.Tick(29.5f);
                Require(verifiedTimer.secondsText.caption=="29" && verifiedTimer.minuteText.caption=="0" && verifiedTimer.WarningAlpha>.999f &&
                    verifiedTimer.warningSpriteRenderers[0].color.a>.999f && verifiedTimer.warningVignetteSpriteRenderer.color.a>.999f,
                    "Fractional remaining time uses native truncated digits and updates both warning halves and the full-screen edge alpha.");
                var material=verifiedTimer.newTimerShaderSpriteRenderer.sharedMaterial;
                Require(Vector4.Distance(material.GetColor("_FillColor"),verifiedTimer.timerGradient.Evaluate(29.5f/360))<.0001f,
                    "The current ratio evaluates the serialized original color gradient on the live material.");
                Capture("unity-timer-native-warning");
                game.Progress.seconds=0;verifiedTimer.Tick(0);game.AdContinuationSeconds=400;
                game.ShowDialog("LevelTimeOutFailDialog");InvokeGame("ContinueRound",false);
                Require(game.Progress.seconds==400 && game.Progress.timerMaxTime==400 && verifiedTimer.IsRefilling && verifiedTimer.CurrentRatio==0,
                    "The existing time-continuation action raises the preserved maximum and begins the native 0.4-second refill from the old ratio.");
                wait=EditorApplication.timeSinceStartup+.55;break;
            case 2:
                Require(!verifiedTimer.IsRefilling && Mathf.Abs(verifiedTimer.CurrentRatio-1)<.0001f && verifiedTimer.minuteText.caption=="6" && verifiedTimer.secondsText.caption=="40",
                    "The one added-time preview reaches its new text and full ratio using the native OutQuad interpolation.");
                game.Progress.seconds=200;
                var saved=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                game.OpenLevel(3,saved);verifiedTimer=game.levelView.Find("UI/Top/TimerView").GetComponent<RoomTimerView>();
                Require(saved.timerMaxTime==400 && verifiedTimer.Maximum==400 && Mathf.Abs(verifiedTimer.CurrentRatio-.5f)<.0001f,
                    "An actual saved-round JSON read and room reopen retain the expanded maximum, so half-time is not incorrectly redrawn as full.");
                game.ApplyLayout(540,1260,new Rect(0,24,540,1164));
                Require(Mathf.Abs(verifiedTimer.warningVignetteSpriteRenderer.sharedMaterial.GetFloat("_AspectRatio")-540f/1260)<.0001f,
                    "The same edge shader receives the full camera aspect after a long-screen/cutout layout change.");
                Capture("unity-timer-native-refill");
                Require(errors.Count==0,"Timer shader rendering, continuous countdown, refill and save reopening produced zero runtime errors.");
                report.Add("Scope: native window boundaries, one real countdown interval, one existing controlled continuation and one saved maximum reopen. Existing time-price, ad callbacks, gameplay and platform suites reused; no level completion, production service, original-device input or APK.");Finish(0);break;
        }
    }
}
