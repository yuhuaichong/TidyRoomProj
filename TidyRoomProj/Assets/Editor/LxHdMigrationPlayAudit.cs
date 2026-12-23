using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LxHdCode.EditorTools
{
    [InitializeOnLoad]
    public static class LxHdMigrationPlayAudit
    {
        const string Session = "LxHdCode.Migration.PlayAudit";
        const string Save = "LxHdCode.Migration.IsolatedSave";
        static readonly string Output = Path.GetFullPath("../Analysis/CodeMigration");
        static readonly List<string> Facts = new List<string>(), Errors = new List<string>();
        static ChamberSession game;
        static int step;
        static double started, wait;
        static bool noticed, completed;
        static string mode;
        static int guideTaps;
        static double balance;
        static double lastDiagnostic;

        static LxHdMigrationPlayAudit()
        {
            if (SessionState.GetBool(Session, false)) Attach();
        }

        public static void Core() { Begin("core"); }
        public static void Resume() { Begin("resume"); }
        public static void Commerce() { Begin("commerce"); }

        static void Begin(string selected)
        {
            Directory.CreateDirectory(Output);
            mode = selected;
            SessionState.SetString(Session + ".Mode", selected);
            SessionState.SetInt(Session + ".Sound", PlayerPrefs.GetInt("TidyRoom.Sound", -1));
            SessionState.SetInt(Session + ".Music", PlayerPrefs.GetInt("TidyRoom.Music", -1));
            SessionState.SetInt(Session + ".Vibration", PlayerPrefs.GetInt("TidyRoom.Vibration", -1));
            EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity");
            ChamberDisplay.Long();
            var target = Object.FindFirstObjectByType<ChamberSession>();
            target.useSave = true;
            target.saveSlot = Save + (selected == "commerce" ? ".Commerce" : "");
            target.initialLevel = 1;
            target.enableLargeCash = selected == "commerce";
            if (selected != "resume")
            {
                PlayerPrefs.DeleteKey(target.saveSlot);
                PlayerPrefs.DeleteKey(target.saveSlot + ".PrivacyAccepted");
                string account = "tidyroom:" + target.saveSlot;
                PlayerPrefs.DeleteKey("LargeCash." + account + ".Progress");
                PlayerPrefs.DeleteKey("arrow_newbie_withdraw_guide_v1:" + Uri.EscapeDataString(account));
                PlayerPrefs.Save();
            }
            SessionState.SetBool(Session, true);
            Attach();
            EditorApplication.EnterPlaymode();
        }

        static void Attach()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= Log;
            Application.logMessageReceived += Log;
        }

        static void Log(string text, string stack, LogType kind)
        {
            if (kind == LogType.Error || kind == LogType.Assert || kind == LogType.Exception) Errors.Add(text + "\n" + stack);
        }

        static void Check(bool condition, string fact)
        {
            if (!condition) throw new InvalidOperationException(fact);
            Facts.Add(fact);
            Debug.Log("Migration Play Audit: " + fact);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (mode == null) mode = SessionState.GetString(Session + ".Mode", "core");
                if (started == 0) started = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - started > 120) throw new TimeoutException(mode + " step " + step);
                if (EditorApplication.timeSinceStartup < wait) return;
                if (!game) game = Object.FindFirstObjectByType<ChamberSession>();
                if (!game || !game.Prepared)
                {
                    var notice = Object.FindFirstObjectByType<ChamberAnnouncement>();
                    if (notice && !notice.Approved)
                    {
                        Check(mode != "resume", "Cold resume does not repeat the accepted notice");
                        Check(notice.view, "First-run notice retains its authored view reference");
                        noticed = true;
                        notice.AcceptNotice("");
                    }
                    return;
                }
                if (mode == "commerce") TickCommerce();
                else if (mode == "resume")
                {
                    Check(!noticed && game.StageOrdinal == 1 && game.DiscardedTotal == 1,
                        "A fresh Unity process resumes the saved stage and one collected tile");
                    Check(game.roomCamera && game.levelView, "Cold resume preserves camera and scene bindings");
                    Finish(0);
                }
                else TickCore();
            }
            catch (Exception error) { Errors.Add(error.ToString()); Finish(1); }
        }

        static void TickCore()
        {
            switch (step++)
            {
                case 0:
                    Check(noticed, "A fresh isolated save displays the first-run notice");
                    Check(game.roomCamera && game.levelView && !game.Commerce, "Core scene references and disabled commerce mode remain valid");
                    Check(game.StageOrdinal == 1 && game.TileTotal == ChamberDirectory.StageEntry(1).Items.Length &&
                        game.AdvanceEntryEntry.coins == 1000 && game.AdvanceEntryEntry.lives == 5,
                        "Stage one loads its existing layout, 1000 coins and five lives");
                    var pause = game.levelView.Find("UI/NativeHudCanvas/Top/PauseButton");
                    Check(pause, "Pause control retains its authored hierarchy binding");
                    game.TapEntryEntry(game.roomCamera.WorldToScreenPoint(pause.position));
                    Check(game.Popup == "LevelPauseDialog", "A real coordinate tap opens the pause dialog");
                    wait = EditorApplication.timeSinceStartup + .3;
                    break;
                case 1:
                    var resume = GameObject.Find("LevelPauseDialog").GetComponentsInChildren<Transform>(true).First(t => t.name == "ContinueButton");
                    game.TapEntryEntry(game.roomCamera.WorldToScreenPoint(resume.position));
                    Check(game.Popup == "", "The authored continue control resumes gameplay");
                    Check(TapTile(), "A normal coordinate tap collects one visible tile");
                    wait = EditorApplication.timeSinceStartup + 1.2;
                    break;
                case 2:
                    string saved = PlayerPrefs.GetString(game.saveSlot);
                    var restored = JsonUtility.FromJson<ChamberAdvance>(saved);
                    Check(restored.level == 1 && restored.removed.Count == 1 && restored.coins == 1000,
                        "Existing save keys and JSON field names retain collected progress and currency");
                    game.EnterStage(1, restored);
                    Check(game.DiscardedTotal == 1, "The renamed controller restores a saved in-progress stage");
                    Capture("core-stage-one.png");
                    // Preserve this checkpoint for the separate cold-resume Unity process.
                    File.WriteAllText(Path.Combine(Output, "core-checkpoint.json"), saved);
                    for (int number = 1; number <= 200; number++)
                    {
                        var stage = ChamberDirectory.StageEntry(number);
                        Check(stage != null && stage.Items.Length > 0 && stage.Orders.Length > 0,
                            "Stage data loads: " + number);
                    }
                    game.useSave = false;
                    game.EnterStage(2, new ChamberAdvance { level = 2, seconds = 180, pinchLearned = true });
                    Check(game.StageOrdinal == 2 && game.TileTotal > 0, "Stage two instantiates its tiles and UI");
                    wait = EditorApplication.timeSinceStartup + 1;
                    break;
                case 3:
                    game.EnterStage(200, new ChamberAdvance { level = 200, seconds = 180, pinchLearned = true });
                    Check(game.StageOrdinal == 200 && game.TileTotal > 0, "Stage 200 instantiates its tiles and UI");
                    wait = EditorApplication.timeSinceStartup + 1;
                    break;
                case 4:
                    game.EnterStage(201, new ChamberAdvance { level = 201, seconds = 180, pinchLearned = true });
                    Check(game.StageOrdinal == 201 && game.TileTotal > 0, "The configured level loop resolves and instantiates stage 201");
                    Finish(0);
                    break;
            }
        }

        static bool TapTile()
        {
            int before = game.DiscardedTotal;
            foreach (var tile in game.Tiles.Reverse())
            {
                if (tile.Removed || game.CheckCovered(tile)) continue;
                Vector2 point = game.TileLocation(tile.OffsetEntry);
                Vector3 viewport = game.roomCamera.WorldToViewportPoint(tile.PanelEntry.transform.position);
                if (viewport.x < .05 || viewport.x > .95 || viewport.y < .12 || viewport.y > .78) continue;
                game.TapEntryEntry(point);
                if (game.DiscardedTotal == before + 1) return true;
            }
            return false;
        }

        static void TickCommerce()
        {
            var app = game.Commerce;
            if (!app || !app.InitializedEntry) return;
            switch (step)
            {
                case 0:
                    Check(app.service && app.ads && app.intro && app.PayoutResponse && app.LayerBase && app.SessionPanel,
                        "Commerce host, service, ads, intro, cash feedback and authored canvases retain bindings");
                    Check(app.popupPrefabs.All(p => p) && app.userData != null, "Commerce popup templates and local service state load");
                    Click(app.SessionPanel, "btn_change");
                    Check(app.PopupTitle == "ringsCashArrowSettingView", "The authored settings button opens its popup");
                    Capture("commerce-settings.png");
                    step++; wait = EditorApplication.timeSinceStartup + .3; break;
                case 1:
                    int sound = PlayerPrefs.GetInt("TidyRoom.Sound", 1);
                    Click(app.UpperPopup.transform, "btn_channel_0");
                    Check(PlayerPrefs.GetInt("TidyRoom.Sound", 1) != sound, "Settings event callbacks still update the sound preference");
                    Click(app.UpperPopup.transform, "btn_channel_0");
                    int before = game.DiscardedTotal;
                    TapTile();
                    Check(game.DiscardedTotal == before, "An open commerce popup blocks board input");
                    app.DismissEntry();
                    Click(app.SessionPanel, "btn_set");
                    Check(app.PopupTitle == "ringsArrowTaskPopup", "The authored tasks button opens its popup");
                    step++; wait = EditorApplication.timeSinceStartup + .8; break;
                case 2:
                    Check(app.UpperPopup.GetComponent<MissionPane>().ObjectTotal > 0, "Task service callbacks populate the authored list");
                    Capture("commerce-tasks.png");
                    app.DismissEntry();
                    Click(app.SessionPanel, "withdraw_btn");
                    Check(app.PopupTitle == "ringsWithMoodView_v2", "The authored wallet button opens its popup");
                    step++; wait = EditorApplication.timeSinceStartup + .8; break;
                case 3:
                    var wallet = app.UpperPopup.GetComponent<RedeemPane>();
                    Check(wallet && wallet.PreparedRegardingWalkthrough, "The wallet receives valid local account and tier data");
                    Capture("commerce-wallet.png");
                    app.DismissEntry();
                    step++; wait = EditorApplication.timeSinceStartup + .3; break;
                case 4:
                    balance = app.userData["cash_balance"].Value<double>();
                    Check(TapTile(), "Normal gameplay still accepts a tile with commerce enabled");
                    Check(app.userData["cash_balance"].Value<double>() > balance,
                        "A gameplay elimination updates the independent commerce balance");
                    balance = app.userData["cash_balance"].Value<double>();
                    app.FinishStage("migration-isolated-settlement", () => completed = true);
                    step++; wait = EditorApplication.timeSinceStartup + .8; break;
                case 5:
                    Check(app.PopupTitle == "ringsArrowSettleRewardView" && app.UpperPopup.GetComponent<PrizeDisplay>(),
                        "Settlement callbacks open the authored first-stage reward popup");
                    Capture("commerce-reward.png");
                    Click(app.UpperPopup.transform, "btn_claim_new");
                    step++; wait = EditorApplication.timeSinceStartup + 1.2; break;
                case 6:
                    Check(app.userData["cash_balance"].Value<double>() > balance,
                        "The first-stage claim credits its local reward");
                    step++; break;
                case 7:
                    if (EditorApplication.timeSinceStartup - lastDiagnostic > 2)
                    {
                        lastDiagnostic = EditorApplication.timeSinceStartup;
                        var back = GrandPayoutApplication.Locate(app.UpperPopup ? app.UpperPopup.transform : null, "btn_back");
                        File.WriteAllText(Path.Combine(Output, "guide-diagnostic.json"), new JObject {
                            ["phase"] = app.withdrawGuide.PhaseEntryEntry, ["taps"] = guideTaps,
                            ["guide"] = app.intro.Walkthrough ? app.intro.Walkthrough.NotificationCode : "",
                            ["guideActive"] = app.intro.Walkthrough && app.intro.Walkthrough.gameObject.activeInHierarchy,
                            ["popup"] = app.PopupTitle, ["backTarget"] = back ? back.name : "null",
                            ["prepared"] = app.UpperPopup && app.UpperPopup.GetComponent<RedeemPane>() && app.UpperPopup.GetComponent<RedeemPane>().PreparedRegardingWalkthrough,
                            ["callback"] = completed, ["screen"] = new JArray(Screen.width, Screen.height)
                        }.ToString());
                    }
                    if (app.intro.Walkthrough)
                    {
                        app.intro.Walkthrough.GetComponent<Button>().onClick.Invoke();
                        guideTaps++;
                        if (guideTaps > 10) throw new InvalidOperationException("Intro guide failed to advance");
                        wait = EditorApplication.timeSinceStartup + .8;
                        return;
                    }
                    if (app.intro.BannerEntry) { app.intro.BannerEntry.FinishEntryEntry(true); wait = EditorApplication.timeSinceStartup + .5; return; }
                    if (!completed) return;
                    Check(!app.ContainsPopupEntryEntry && guideTaps >= 4, "The renamed intro completes its wallet walkthrough and returns the settlement callback");
                    Check(DeviceAdvanceRepository.Checkpoint["rewardPending"]?.Value<bool>() == false,
                        "Reward claiming clears the persisted pending settlement");
                    Capture("commerce-after-guide.png");
                    CommerceInterfaceTemplateInspection.RunEntryEntry();
                    Check(true, "Runtime prefab audit confirms authored fonts, static UI bindings and layout");
                    Finish(0);
                    break;
            }
        }

        static void Click(Transform root, string name)
        {
            var node = GrandPayoutApplication.Locate(root, name);
            var button = node ? node.GetComponent<Button>() : null;
            Check(button && button.IsInteractable(), "Authored control is bound and interactable: " + name);
            button.onClick.Invoke();
        }

        static void Capture(string name)
        {
            // The regular capture includes Screen Space Overlay commerce canvases.
            // Keep a camera render as a separate artifact for the world-space board.
            ScreenCapture.CaptureScreenshot(Path.Combine(Output, name));
            int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
            var texture = new RenderTexture(width, height, 24);
            var oldTarget = game.roomCamera.targetTexture;
            var oldActive = RenderTexture.active;
            var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                .Select(c => (canvas: c, camera: c.worldCamera, distance: c.planeDistance)).ToArray();
            try
            {
                game.roomCamera.targetTexture = texture;
                foreach (var item in overlays) { item.canvas.renderMode = RenderMode.ScreenSpaceCamera; item.canvas.worldCamera = game.roomCamera; item.canvas.planeDistance = 1; }
                Canvas.ForceUpdateCanvases();
                game.roomCamera.Render();
                RenderTexture.active = texture;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(Output, name), image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            finally
            {
                foreach (var item in overlays) { item.canvas.renderMode = RenderMode.ScreenSpaceOverlay; item.canvas.worldCamera = item.camera; item.canvas.planeDistance = item.distance; }
                Canvas.ForceUpdateCanvases();
                game.roomCamera.targetTexture = oldTarget; RenderTexture.active = oldActive; texture.Release(); Object.DestroyImmediate(texture);
            }
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Log;
            SessionState.SetBool(Session, false);
            if (Errors.Count > 0) code = 1;
            foreach (string setting in new[] { "Sound", "Music", "Vibration" })
            {
                int old = SessionState.GetInt(Session + "." + setting, -1);
                if (old < 0) PlayerPrefs.DeleteKey("TidyRoom." + setting); else PlayerPrefs.SetInt("TidyRoom." + setting, old);
            }
            if (game) game.useSave = false;
            PlayerPrefs.Save();
            File.WriteAllText(Path.Combine(Output, "play-" + mode + ".json"), new JObject {
                ["unity"] = Application.unityVersion, ["mode"] = mode, ["exitCode"] = code,
                ["facts"] = JArray.FromObject(Facts), ["errors"] = JArray.FromObject(Errors)
            }.ToString());
            EditorApplication.Exit(code);
        }
    }
}
