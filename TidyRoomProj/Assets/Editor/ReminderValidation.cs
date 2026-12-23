using System;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static class ReminderValidation
{
    [MenuItem("Tidy Room/Verify Notification History")]
    public static void RunTimeline()
    {
        string exit=Path.GetFullPath("../Analysis/Validation/notification-history");
        try
        {
            var mondayEntry=new DateTime(2026,12,7,10,0,0,DateTimeKind.Local);
            var following=mondayEntry.AddMinutes(30);
            long followingUtc=new DateTimeOffset(following).ToUnixTimeSeconds();
            var timelineEntry=new ChamberReminderTimeline();
            Assert(ChamberReminderPlan.Assemble(mondayEntry,0,followingUtc,1800,false,timelineEntry).Any(nEntry=>nEntry.Identifier==50),"First zero-life schedule must be allowed.");
            timelineEntry.RefreshEntry(following);
            Assert(timelineEntry.lastSuccessfulOneLifeTicks==0,"Exact delivery boundary must not be marked past.");
            timelineEntry.RefreshEntry(following.AddSeconds(1));
            Assert(timelineEntry.lastSuccessfulOneLifeTicks==following.Ticks,"Past delivery time updates the inferred delivery record.");
            timelineEntry=JsonUtility.FromJson<ChamberReminderTimeline>(JsonUtility.ToJson(timelineEntry));
            var sameDayEntry=ChamberReminderPlan.Assemble(following.AddMinutes(1),0,new DateTimeOffset(following.AddMinutes(31)).ToUnixTimeSeconds(),1800,false,timelineEntry);
            Assert(!sameDayEntry.Any(nEntry=>nEntry.Identifier==50) && sameDayEntry.Any(nEntry=>nEntry.Identifier==40),"Repeated one-life notice is suppressed while full-life notice remains.");
            var tuesdayEntry=mondayEntry.AddDays(1);
            Assert(!timelineEntry.SuppressOneHeart(tuesdayEntry,tuesdayEntry.AddMinutes(30)),"Different weekday allows the one-life reminder.");
            Assert(timelineEntry.SuppressOneHeart(mondayEntry.AddDays(7),mondayEntry.AddDays(7).AddMinutes(30)),"Original weekday comparison also suppresses the same weekday of a later week.");
            File.WriteAllText(exit+".txt","Native first schedule, strict past-time boundary, inferred delivery, JSON persistence, same-day suppression and full-life independence passed.\nDifferent-weekday and original cross-week weekday behavior passed.\nScope: pure Unity scheduling/history logic; no OS delivery receipt is claimed.\n");
            File.WriteAllText(exit+"-exit.txt","0");
        }
        catch(Exception fault)
        {File.WriteAllText(exit+".txt",fault.ToString());File.WriteAllText(exit+"-exit.txt","1");}
        ChamberAuthoringCondition.Encode();
    }
    static void Assert(bool conditionEntry,string detailEntry)
    {if(!conditionEntry)throw new InvalidOperationException(detailEntry);}
    public static void RunEntryEntry()
    {
        string exit=Path.GetFullPath("../Analysis/Validation/notifications.txt");
        try
        {
            var sundayEntry=new DateTime(2026,12,6,9,29,59,DateTimeKind.Local);
            var remindersEntry=ChamberReminderPlan.Assemble(sundayEntry,5,0,1800,false);
            Assert(remindersEntry.Count==4,"Sunday three-day window must contain two mornings and two evenings.");
            Assert(remindersEntry.Any(nEntry=>nEntry.Delivery==sundayEntry.Date.AddHours(9.5) && nEntry.Identifier==0),"Sunday morning uses the even-day first template.");
            Assert(remindersEntry.Any(nEntry=>nEntry.Delivery==sundayEntry.Date.AddDays(1).AddHours(20) && nEntry.Identifier==30),"Monday evening uses the odd-day fourth template.");
            Assert(!remindersEntry.Any(nEntry=>nEntry.Delivery.DayOfWeek==DayOfWeek.Monday && nEntry.Delivery.Hour==9),"Monday morning is excluded.");
            Assert(!remindersEntry.Any(nEntry=>nEntry.Delivery.DayOfWeek==DayOfWeek.Tuesday && nEntry.Delivery.Hour==20),"Tuesday evening is excluded.");
            Assert(remindersEntry.Select(nEntry=>nEntry.AndroidIdEntry).Distinct().Count()==remindersEntry.Count,"Scheduled IDs must not collide.");
            var boundaryEntry=ChamberReminderPlan.Assemble(sundayEntry.AddSeconds(1),5,0,1800,false);
            Assert(boundaryEntry.All(nEntry=>nEntry.Delivery>sundayEntry.AddSeconds(1)),"The exact morning boundary must advance to a future date.");
            var following=sundayEntry.AddMinutes(30);
            long followingUtc=new DateTimeOffset(following).ToUnixTimeSeconds();
            var hearts=ChamberReminderPlan.Assemble(sundayEntry,0,followingUtc,1800,false);
            Assert(hearts.Single(nEntry=>nEntry.Identifier==50).Delivery==following,"Zero lives schedule the next single life.");
            Assert(hearts.Single(nEntry=>nEntry.Identifier==40).Delivery==sundayEntry.AddMinutes(150),"Full lives schedule all five thirty-minute intervals.");
            var partialEntry=ChamberReminderPlan.Assemble(sundayEntry,4,followingUtc,1800,false);
            Assert(!partialEntry.Any(nEntry=>nEntry.Identifier==50) && partialEntry.Single(nEntry=>nEntry.Identifier==40).Delivery==following,"Four lives only schedule the full-life reminder.");
            Assert(ChamberReminderPlan.Assemble(sundayEntry,0,followingUtc,1800,true).All(nEntry=>nEntry.Identifier<40),"Infinite lives suppress life reminders.");
            foreach(int idEntry in new[]{0,10,20,30,40,50,60,70,100,110})
            {
                string codeEntry=ChamberReminderPlan.CodePrefix(idEntry);
                Assert(!string.IsNullOrEmpty(ChamberDirectory.CopyEntry(codeEntry+"_TITLE",null)) &&
                    !string.IsNullOrEmpty(ChamberDirectory.CopyEntry(codeEntry+"_BODY",null)),"Original notification text must exist: "+idEntry);
            }
            File.WriteAllText(exit,"Native weekday/time and day-parity reminder rules passed.\nExact morning boundary schedules only future notifications.\nZero/four/full and infinite-life scheduling passed.\nNotification IDs are unique; all ten original title/body pairs exist.\nNo production service or physical notification delivery was used.\n");
            EditorApplication.Exit(0);
        }
        catch(Exception fault)
        {
            File.WriteAllText(exit,fault.ToString());
            EditorApplication.Exit(1);
        }
    }
}

}
