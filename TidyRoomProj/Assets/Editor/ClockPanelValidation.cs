using System;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ClockPanelInspect=>SessionState.GetBool(Connection+".TimerView",false);
    static ChamberClockPanel verifiedClock;
    [MenuItem("Tidy Room/Verify Timer View")]
    static void RunClockPanel(){SessionState.SetBool(Connection+".TimerView",true);RunEntryEntry();}
    static void PulseClockPanel()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.enableLevelTimer=true;sessionEntry.EnterStage(3);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                verifiedClock=sessionEntry.levelView.Find("UI/Top/TimerView").GetComponent<ChamberClockPanel>();
                Assert(verifiedClock && verifiedClock.newTimerShaderSpriteRenderer && verifiedClock.warningVignetteSpriteRenderer &&
                    verifiedClock.timerGradient.colorKeys.Length==7 && verifiedClock.freezeTimerGradient.colorKeys.Length==2,
                    "The live original timer component retains both fill renderers, warning references and all original editable gradient keys.");
                var fillEntry=verifiedClock.newTimerShaderSpriteRenderer.sharedMaterial;
                Assert(fillEntry.shader.name=="Tidy Room/Timer Progress" && fillEntry.shader.isSupported && !ShaderUtil.ShaderHasError(fillEntry.shader) && fillEntry.GetTexture("_FillTex") &&
                    verifiedClock.warningVignetteSpriteRenderer.sharedMaterial.shader.name=="Tidy Room/Timer Vignette" &&
                    !ShaderUtil.ShaderHasError(verifiedClock.warningVignetteSpriteRenderer.sharedMaterial.shader),
                    "The actual view uses the ported native GLES shaders and resolves its original fill texture rather than a white placeholder.");
                Assert(ChamberClockPanel.WarningOn(30.5f,true,true)==0 && Mathf.Abs(ChamberClockPanel.WarningOn(29.5f,true,true)-1)<.0001f &&
                    ChamberClockPanel.WarningOn(29.5f,false,true)==0 && ChamberClockPanel.WarningOn(29,true,true)==0 &&
                    Mathf.Abs(ChamberClockPanel.WarningOn(19.5f,true,true)-1)<.0001f && ChamberClockPanel.WarningOn(19.5f,true,false)==0 &&
                    ChamberClockPanel.WarningOn(18.5f,true,true)==0 && Mathf.Abs(ChamberClockPanel.WarningOn(9.5f,false,false)-1)<.0001f &&
                    ChamberClockPanel.WarningOn(9,false,false)==0,
                    "Native 30/20-second one-second warning windows honor their load/add gates; the last ten seconds use the original one-second cosine pulse.");
                sessionEntry.AdvanceEntryEntry.seconds=30.75f;verifiedClock.Prepare(360,30.75f);sessionEntry.AdvanceEntryEntry.started=true;
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 1:
                Assert(sessionEntry.AdvanceEntryEntry.seconds<30.75f && Mathf.Abs(verifiedClock.PresentRatio-sessionEntry.AdvanceEntryEntry.seconds/360)<.00001f,
                    "The actual game countdown drives the native fill continuously between integer text changes.");
                sessionEntry.AdvanceEntryEntry.started=false;sessionEntry.AdvanceEntryEntry.seconds=29.5f;verifiedClock.Pulse(29.5f);
                Assert(verifiedClock.secondsText.caption=="29" && verifiedClock.minuteText.caption=="0" && verifiedClock.WarningAlphaEntry>.999f &&
                    verifiedClock.warningSpriteRenderers[0].color.a>.999f && verifiedClock.warningVignetteSpriteRenderer.color.a>.999f,
                    "Fractional remaining time uses native truncated digits and updates both warning halves and the full-screen edge alpha.");
                var surfaceEntryEntry=verifiedClock.newTimerShaderSpriteRenderer.sharedMaterial;
                Assert(Vector4.Distance(surfaceEntryEntry.GetColor("_FillColor"),verifiedClock.timerGradient.Evaluate(29.5f/360))<.0001f,
                    "The current ratio evaluates the serialized original color gradient on the live material.");
                CaptureEntry("unity-timer-native-warning");
                sessionEntry.AdvanceEntryEntry.seconds=0;verifiedClock.Pulse(0);sessionEntry.AdvertResumptionDuration=400;
                sessionEntry.PresentPopup("LevelTimeOutFailDialog");InvokeSession("ResumeRound",false);
                Assert(sessionEntry.AdvanceEntryEntry.seconds==400 && sessionEntry.AdvanceEntryEntry.timerMaxTime==400 && verifiedClock.CheckRefilling && verifiedClock.PresentRatio==0,
                    "The existing time-continuation action raises the preserved maximum and begins the native 0.4-second refill from the old ratio.");
                waitEntry=EditorApplication.timeSinceStartup+.55;break;
            case 2:
                Assert(!verifiedClock.CheckRefilling && Mathf.Abs(verifiedClock.PresentRatio-1)<.0001f && verifiedClock.minuteText.caption=="6" && verifiedClock.secondsText.caption=="40",
                    "The one added-time preview reaches its new text and full ratio using the native OutQuad interpolation.");
                sessionEntry.AdvanceEntryEntry.seconds=200;
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                sessionEntry.EnterStage(3,savedEntry);verifiedClock=sessionEntry.levelView.Find("UI/Top/TimerView").GetComponent<ChamberClockPanel>();
                Assert(savedEntry.timerMaxTime==400 && verifiedClock.UpperLimit==400 && Mathf.Abs(verifiedClock.PresentRatio-.5f)<.0001f,
                    "An actual saved-round JSON read and room reopen retain the expanded maximum, so half-time is not incorrectly redrawn as full.");
                sessionEntry.UseArrangement(540,1260,new Rect(0,24,540,1164));
                Assert(Mathf.Abs(verifiedClock.warningVignetteSpriteRenderer.sharedMaterial.GetFloat("_AspectRatio")-540f/1260)<.0001f,
                    "The same edge shader receives the full camera aspect after a long-screen/cutout layout change.");
                CaptureEntry("unity-timer-native-refill");
                Assert(issuesEntry.Count==0,"Timer shader rendering, continuous countdown, refill and save reopening produced zero runtime errors.");
                summaryEntryEntry.Add("Scope: native window boundaries, one real countdown interval, one existing controlled continuation and one saved maximum reopen. Existing time-price, ad callbacks, gameplay and platform suites reused; no level completion, production service, original-device input or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
