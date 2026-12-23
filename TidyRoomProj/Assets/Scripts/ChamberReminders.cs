using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace LxHdCode
{
    [Serializable]
    public sealed class ChamberReminderTimeline
    {
        public long lastSuccessfulOneLifeTicks,nextOneLifeTicks;
        // The release infers delivery from a passed scheduled time, without an OS receipt.
        public void RefreshEntry(DateTime nowEntry)
        {
            if(nextOneLifeTicks>0 && nextOneLifeTicks<nowEntry.Ticks)
                lastSuccessfulOneLifeTicks=nextOneLifeTicks;
        }
        public bool SuppressOneHeart(DateTime nowEntry,DateTime following)
        {
            nextOneLifeTicks=following.Ticks;
            // Native CheckAndUpdateLastSuccessfulDay compares DayOfWeek, including across weeks.
            return lastSuccessfulOneLifeTicks>0 && lastSuccessfulOneLifeTicks<=DateTime.MaxValue.Ticks &&
                new DateTime(lastSuccessfulOneLifeTicks).DayOfWeek==nowEntry.DayOfWeek;
        }
    }
    public sealed class ChamberReminderElement
    {
        public int Identifier,Instance;
        public DateTime Delivery;
        public ChamberReminderElement(int identifierEntry,int instanceEntry,DateTime handover)
        {Identifier=identifierEntry;Instance=instanceEntry;Delivery=handover;}
        public int AndroidIdEntry=>10000+Identifier*10+Instance;
    }

    public static class ChamberReminderPlan
    {
        // Native NotificationManager.GetReminderNotificationTimes / SetReminderNotifications.
        public static List<ChamberReminderElement> Assemble(DateTime nowEntry,int hearts,long followingHeartUtc,
            int heartPeriodDuration,bool infiniteHearts,ChamberReminderTimeline timelineEntry=null,int maximumHeartQuantity=5)
        {
            timelineEntry?.RefreshEntry(nowEntry);
            var outcomeEntry=new List<ChamberReminderElement>();
            foreach(int hourEntry in new[]{9,20})
            {
                DateTime earliest=nowEntry.Date.AddHours(hourEntry).AddMinutes(hourEntry==9?30:0);
                if(earliest<=nowEntry)earliest=earliest.AddDays(1);
                for(int dayEntry=0;dayEntry<3;dayEntry++)
                {
                    DateTime handover=earliest.AddDays(dayEntry);
                    var weekdayEntry=handover.DayOfWeek;
                    if(hourEntry==9 && (weekdayEntry==DayOfWeek.Monday || weekdayEntry==DayOfWeek.Wednesday || weekdayEntry==DayOfWeek.Friday))continue;
                    if(hourEntry==20 && (weekdayEntry==DayOfWeek.Tuesday || weekdayEntry==DayOfWeek.Thursday))continue;
                    int identifierEntry=(hourEntry==9?0:20)+(handover.DayOfYear%2==0?0:10);
                    outcomeEntry.Add(new ChamberReminderElement(identifierEntry,dayEntry,handover));
                }
            }
            if(!infiniteHearts && hearts<maximumHeartQuantity && maximumHeartQuantity>0 && followingHeartUtc>0 && heartPeriodDuration>0)
            {
                DateTime following=DateTimeOffset.FromUnixTimeSeconds(followingHeartUtc).LocalDateTime;
                if(hearts==0 && following>nowEntry && !(timelineEntry?.SuppressOneHeart(nowEntry,following)??false))
                    outcomeEntry.Add(new ChamberReminderElement(50,0,following));
                DateTime fullEntry=following.AddSeconds((maximumHeartQuantity-1-Math.Max(0,hearts))*(double)heartPeriodDuration);
                if(fullEntry>nowEntry)outcomeEntry.Add(new ChamberReminderElement(40,0,fullEntry));
            }
            return outcomeEntry;
        }

        public static string CodePrefix(int identifierEntry)=>identifierEntry switch
        {
            0=>"REMINDER_NOTIFICATION_1",10=>"REMINDER_NOTIFICATION_2",
            20=>"REMINDER_NOTIFICATION_3",30=>"REMINDER_NOTIFICATION_4",
            40=>"ALL_LIVES_RESTORED_NOTIFICATION",50=>"ONE_LIFE_RESTORED_NOTIFICATION",
            60=>"SNACK_FEAST_REMINDER_NOTIFICATION",70=>"MASTERS_LEAGUE_END_NOTIFICATION",
            100=>"MINE_QUEST_FAIL_COOLDOWN_ENDED_NOTIFICATION",110=>"SUGAR_RUSH_FINISHED_NOTIFICATION",
            _=>null
        };
    }

    public sealed partial class ChamberSession
    {
        const string ScheduledRemindersPref="TidyRoom.ScheduledNotifications";
        const string ReminderTimelinePref="TidyRoom.NotificationHistory";
        static ChamberReminderTimeline FetchReminderTimeline()
        {
            try{return JsonUtility.FromJson<ChamberReminderTimeline>(PlayerPrefs.GetString(ReminderTimelinePref,"{}"))??new ChamberReminderTimeline();}
            catch(ArgumentException){return new ChamberReminderTimeline();}
        }
        void ResetDeviceReminders()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var timelineEntry=FetchReminderTimeline();timelineEntry.RefreshEntry(DateTime.Now);
            PlayerPrefs.SetString(ReminderTimelinePref,JsonUtility.ToJson(timelineEntry));
            foreach(string entryEntryEntry in PlayerPrefs.GetString(ScheduledRemindersPref,"").Split(','))
                if(int.TryParse(entryEntryEntry,out int idEntry))AndroidNotificationCenter.CancelNotification(idEntry);
            PlayerPrefs.DeleteKey(ScheduledRemindersPref);
            PlayerPrefs.Save();
#endif
        }
        void PlanDeviceReminders()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!Prepared || !useSave || statusEntry==null)return;
            ResetDeviceReminders();
            if(PlayerPrefs.GetInt(ReminderPref,0)==0 ||
                AndroidNotificationCenter.UserPermissionToPost!=PermissionStatus.Allowed)return;
            RestoreHearts();
            var timelineEntry=FetchReminderTimeline();
            var planEntry=ChamberReminderPlan.Assemble(DateTime.Now,statusEntry.lives,
                statusEntry.lifeTick>0?statusEntry.lifeTick+HeartPeriodDuration:0,HeartPeriodDuration,ContainsInfiniteHearts,timelineEntry,MaximumHearts);
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {Id="tidyroom.reminders",Name="游戏提醒",Description="房间与生命恢复提醒",Importance=Importance.Default});
            var idsEntry=new List<string>();
            foreach(var elementEntryEntry in planEntry)
            {
                string prefixEntry=ChamberReminderPlan.CodePrefix(elementEntryEntry.Identifier);
                var announcement=new AndroidNotification
                {
                    Title=ChamberDirectory.CopyEntry(prefixEntry+"_TITLE","Tidy Room"),
                    Text=ChamberDirectory.CopyEntry(prefixEntry+"_BODY",""),
                    FireTime=elementEntryEntry.Delivery,
                    IntentData=elementEntryEntry.Identifier.ToString(),
                    ShouldAutoCancel=true
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(announcement,"tidyroom.reminders",elementEntryEntry.AndroidIdEntry);
                idsEntry.Add(elementEntryEntry.AndroidIdEntry.ToString());
            }
            PlayerPrefs.SetString(ScheduledRemindersPref,string.Join(",",idsEntry));
            PlayerPrefs.SetString(ReminderTimelinePref,JsonUtility.ToJson(timelineEntry));
            PlayerPrefs.Save();
#endif
        }
    }
}
