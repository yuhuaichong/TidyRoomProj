using System;
using System.Linq;
using System.Reflection;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool GameplaySettingsInspect=>SessionState.GetBool(Connection+".GameplayConfig",false);
    static readonly BindingFlags InternalInstance=BindingFlags.Instance|BindingFlags.NonPublic;
    static object InvokeSession(string titleEntry,params object[] valuesEntry)=>typeof(ChamberSession).GetMethod(titleEntry,InternalInstance).Invoke(sessionEntry,valuesEntry);
    [MenuItem("Tidy Room/Verify Gameplay Config Consumers")]
    static void RunGameplaySettings(){SessionState.SetBool(Connection+".GameplayConfig",true);RunOnlineSettings();}
    static void PulseGameplaySettings()
    {
        if(phaseEntryEntry==1 && !victoryPanel.AllowResume)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var settingsEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=11};
                settingsEntry.ConfigsEntry.Add(Settings("MaxLifeAmount","7"));settingsEntry.ConfigsEntry.Add(Settings("IsDoubleRewardActive","true"));
                settingsEntry.ConfigsEntry.Add(Settings("DoubleRewardUnlockLevel","4"));settingsEntry.ConfigsEntry.Add(Settings("SmartTouchRadius","0"));
                sessionEntry.UseOnlineSettingsReply(settingsEntry);
                long nowEntry=DateTimeOffset.UtcNow.ToUnixTimeSeconds();sessionEntry.AdvanceEntryEntry.lives=4;sessionEntry.AdvanceEntryEntry.lifeTick=nowEntry-3610;
                sessionEntry.PresentPopup("MoreLivesDialog");
                Assert(sessionEntry.MaximumHearts==7 && sessionEntry.AdvanceEntryEntry.lives==6 && Math.Abs(sessionEntry.AdvanceEntryEntry.lifeTick-(nowEntry-10))<=1,
                    "The configured cap permits recovery above five and retains the partial regeneration interval.");
                InvokeSession("PrizeHeart");long fullPulse=sessionEntry.AdvanceEntryEntry.lifeTick;
                InvokeSession("PrizeHeart");
                Assert(sessionEntry.AdvanceEntryEntry.lives==7 && fullPulse>=nowEntry && sessionEntry.AdvanceEntryEntry.lifeTick==fullPulse,
                    "The ad callback stops at the configured cap and preserves the original full-life timestamp rule.");
                sessionEntry.AdvanceEntryEntry.lives=1;sessionEntry.AdvanceEntryEntry.coins=1000;sessionEntry.AdvanceEntryEntry.lifeTick=nowEntry;
                sessionEntry.PresentPopup("MoreLivesDialog");var refillEntry=GameObject.Find("MoreLivesDialog").transform.Find("Root/RefillButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(refillEntry.position));
                Assert(sessionEntry.AdvanceEntryEntry.lives==7 && sessionEntry.AdvanceEntryEntry.coins==100 && sessionEntry.Popup=="",
                    "One real refill touch buys the configured maximum rather than a fixed five lives.");
                var moment=DateTime.Now;long following=new DateTimeOffset(moment.AddMinutes(30)).ToUnixTimeSeconds();
                var planEntry=ChamberReminderPlan.Assemble(moment,5,following,1800,false,null,7);
                Assert(Math.Abs((planEntry.Single(elementEntryEntry=>elementEntryEntry.Identifier==40).Delivery-moment).TotalSeconds-3600)<2,
                    "The full-life reminder uses the configured missing-life count.");
                Assert(ChamberReminderPlan.Assemble(moment,5,following,1800,false).All(elementEntryEntry=>elementEntryEntry.Identifier!=40),
                    "The existing default five-life plan still has no restoration reminder when full.");
                sessionEntry.AdvanceEntryEntry.maxLifeAmountOverride=3;sessionEntry.AdvanceEntryEntry.lives=3;sessionEntry.EnterStage(3);
                Assert(sessionEntry.MaximumHearts==3 && sessionEntry.AdvanceEntryEntry.maxLifeAmountOverride==3,"The original positive per-save life override takes precedence and survives room changes.");
                sessionEntry.AdvanceEntryEntry.maxLifeAmountOverride=0;sessionEntry.AdvanceEntryEntry.lives=7;
                var chamber=ChamberDirectory.StageEntry(3);var typesEntry=chamber.Orders.Take(2).Select(demand=>demand.Type).ToArray();
                var objectEntry=sessionEntry.Tiles.First(tile=>!tile.Removed && typesEntry.Contains(tile.KindEntry) && !sessionEntry.CheckCovered(tile));
                Vector2 probeEntry=objectEntry.Contact[0];
                Assert(InvokeSession("LocateNearbyDemandObject",probeEntry)==null,"A zero configured smart-touch radius disables the actual nearby-item query.");
                var radiusEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=12};radiusEntry.ConfigsEntry.Add(Settings("SmartTouchRadius","30"));sessionEntry.UseOnlineSettingsReply(radiusEntry);
                Assert(InvokeSession("LocateNearbyDemandObject",probeEntry)!=null,"The original thirty-unit radius restores the same shared nearby-item query.");
                typeof(ChamberSession).GetField("magnification",InternalInstance).SetValue(sessionEntry,2f);
                Assert(sessionEntry.EffectiveSmartContactRadius==15,"The configured room-coordinate radius is divided by zoom, preserving the native unit convention.");
                typeof(ChamberSession).GetField("magnification",InternalInstance).SetValue(sessionEntry,1f);
                sessionEntry.AdvanceEntryEntry.coins=1000;sessionEntry.PresentPopup("LevelWinDialog");victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();
                Assert(!victoryPanel.transform.Find("Root/DoubleReward").gameObject.activeSelf && victoryPanel.transform.Find("Root/Single").gameObject.activeSelf,
                    "Below the configured unlock level the native single-continue group replaces the double-reward group.");break;
            case 1:
                CaptureEntry("unity-config-single-reward");var singleEntry=victoryPanel.transform.Find("Root/Single/ContinueButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(singleEntry.position));
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==4 && sessionEntry.AdvanceEntryEntry.coins==1020,
                    "The newly selected single button claims the ordinary reward through the real input path.");
                sessionEntry.EnterStage(4);sessionEntry.PresentPopup("LevelWinDialog");victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();
                Assert(victoryPanel.transform.Find("Root/DoubleReward").gameObject.activeSelf && !victoryPanel.transform.Find("Root/Single").gameObject.activeSelf,
                    "The native unlock-level comparison includes the exact configured boundary.");
                var blockedEntryEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=13};blockedEntryEntry.ConfigsEntry.Add(Settings("IsDoubleRewardActive","false"));sessionEntry.UseOnlineSettingsReply(blockedEntryEntry);
                sessionEntry.PresentPopup("LevelWinDialog");
                Assert(!GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward").gameObject.activeSelf,
                    "The explicit disabled switch wins over an already reached unlock level.");
                sessionEntry.EnterStage(2);break;
            case 2:
                Assert(issuesEntry.Count==0,"The changed life, reward-eligibility and touch-radius consumers captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: one custom life cap and override, one refill, pure reminder delta, one shared nearby query and below/at/disabled reward gates. Prior life/notification schedules, default rewards and all level-family evidence reused; no APK or production service.");FinishEntryEntry(0);break;
        }
    }
}

}
