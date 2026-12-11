using System;
using System.IO;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static class NotificationVerification
{
    [MenuItem("Tidy Room/Verify Notification History")]
    public static void RunHistory()
    {
        string output=Path.GetFullPath("../Analysis/Validation/notification-history");
        try
        {
            var monday=new DateTime(2026,12,7,10,0,0,DateTimeKind.Local);
            var next=monday.AddMinutes(30);
            long nextUtc=new DateTimeOffset(next).ToUnixTimeSeconds();
            var history=new RoomNotificationHistory();
            Require(RoomNotificationSchedule.Build(monday,0,nextUtc,1800,false,history).Any(n=>n.Identifier==50),"First zero-life schedule must be allowed.");
            history.Update(next);
            Require(history.lastSuccessfulOneLifeTicks==0,"Exact delivery boundary must not be marked past.");
            history.Update(next.AddSeconds(1));
            Require(history.lastSuccessfulOneLifeTicks==next.Ticks,"Past delivery time updates the inferred delivery record.");
            history=JsonUtility.FromJson<RoomNotificationHistory>(JsonUtility.ToJson(history));
            var sameDay=RoomNotificationSchedule.Build(next.AddMinutes(1),0,new DateTimeOffset(next.AddMinutes(31)).ToUnixTimeSeconds(),1800,false,history);
            Require(!sameDay.Any(n=>n.Identifier==50) && sameDay.Any(n=>n.Identifier==40),"Repeated one-life notice is suppressed while full-life notice remains.");
            var tuesday=monday.AddDays(1);
            Require(!history.SuppressOneLife(tuesday,tuesday.AddMinutes(30)),"Different weekday allows the one-life reminder.");
            Require(history.SuppressOneLife(monday.AddDays(7),monday.AddDays(7).AddMinutes(30)),"Original weekday comparison also suppresses the same weekday of a later week.");
            File.WriteAllText(output+".txt","Native first schedule, strict past-time boundary, inferred delivery, JSON persistence, same-day suppression and full-life independence passed.\nDifferent-weekday and original cross-week weekday behavior passed.\nScope: pure Unity scheduling/history logic; no OS delivery receipt is claimed.\n");
            File.WriteAllText(output+"-exit.txt","0");
        }
        catch(Exception exception)
        {File.WriteAllText(output+".txt",exception.ToString());File.WriteAllText(output+"-exit.txt","1");}
        RoomEditorStatus.Write();
    }
    static void Require(bool condition,string detail)
    {if(!condition)throw new InvalidOperationException(detail);}
    public static void Run()
    {
        string output=Path.GetFullPath("../Analysis/Validation/notifications.txt");
        try
        {
            var sunday=new DateTime(2026,12,6,9,29,59,DateTimeKind.Local);
            var reminders=RoomNotificationSchedule.Build(sunday,5,0,1800,false);
            Require(reminders.Count==4,"Sunday three-day window must contain two mornings and two evenings.");
            Require(reminders.Any(n=>n.Delivery==sunday.Date.AddHours(9.5) && n.Identifier==0),"Sunday morning uses the even-day first template.");
            Require(reminders.Any(n=>n.Delivery==sunday.Date.AddDays(1).AddHours(20) && n.Identifier==30),"Monday evening uses the odd-day fourth template.");
            Require(!reminders.Any(n=>n.Delivery.DayOfWeek==DayOfWeek.Monday && n.Delivery.Hour==9),"Monday morning is excluded.");
            Require(!reminders.Any(n=>n.Delivery.DayOfWeek==DayOfWeek.Tuesday && n.Delivery.Hour==20),"Tuesday evening is excluded.");
            Require(reminders.Select(n=>n.AndroidId).Distinct().Count()==reminders.Count,"Scheduled IDs must not collide.");
            var boundary=RoomNotificationSchedule.Build(sunday.AddSeconds(1),5,0,1800,false);
            Require(boundary.All(n=>n.Delivery>sunday.AddSeconds(1)),"The exact morning boundary must advance to a future date.");
            var next=sunday.AddMinutes(30);
            long nextUtc=new DateTimeOffset(next).ToUnixTimeSeconds();
            var lives=RoomNotificationSchedule.Build(sunday,0,nextUtc,1800,false);
            Require(lives.Single(n=>n.Identifier==50).Delivery==next,"Zero lives schedule the next single life.");
            Require(lives.Single(n=>n.Identifier==40).Delivery==sunday.AddMinutes(150),"Full lives schedule all five thirty-minute intervals.");
            var partial=RoomNotificationSchedule.Build(sunday,4,nextUtc,1800,false);
            Require(!partial.Any(n=>n.Identifier==50) && partial.Single(n=>n.Identifier==40).Delivery==next,"Four lives only schedule the full-life reminder.");
            Require(RoomNotificationSchedule.Build(sunday,0,nextUtc,1800,true).All(n=>n.Identifier<40),"Infinite lives suppress life reminders.");
            foreach(int id in new[]{0,10,20,30,40,50,60,70,100,110})
            {
                string key=RoomNotificationSchedule.KeyPrefix(id);
                Require(!string.IsNullOrEmpty(RoomCatalog.Text(key+"_TITLE",null)) &&
                    !string.IsNullOrEmpty(RoomCatalog.Text(key+"_BODY",null)),"Original notification text must exist: "+id);
            }
            File.WriteAllText(output,"Native weekday/time and day-parity reminder rules passed.\nExact morning boundary schedules only future notifications.\nZero/four/full and infinite-life scheduling passed.\nNotification IDs are unique; all ten original title/body pairs exist.\nNo production service or physical notification delivery was used.\n");
            EditorApplication.Exit(0);
        }
        catch(Exception exception)
        {
            File.WriteAllText(output,exception.ToString());
            EditorApplication.Exit(1);
        }
    }
}
