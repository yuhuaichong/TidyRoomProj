using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace TidyRoom
{
    [Serializable]
    public sealed class RoomNotificationHistory
    {
        public long lastSuccessfulOneLifeTicks,nextOneLifeTicks;
        // The release infers delivery from a passed scheduled time, without an OS receipt.
        public void Update(DateTime now)
        {
            if(nextOneLifeTicks>0 && nextOneLifeTicks<now.Ticks)
                lastSuccessfulOneLifeTicks=nextOneLifeTicks;
        }
        public bool SuppressOneLife(DateTime now,DateTime next)
        {
            nextOneLifeTicks=next.Ticks;
            // Native CheckAndUpdateLastSuccessfulDay compares DayOfWeek, including across weeks.
            return lastSuccessfulOneLifeTicks>0 && lastSuccessfulOneLifeTicks<=DateTime.MaxValue.Ticks &&
                new DateTime(lastSuccessfulOneLifeTicks).DayOfWeek==now.DayOfWeek;
        }
    }
    public sealed class RoomNotificationEntry
    {
        public int Identifier,Instance;
        public DateTime Delivery;
        public RoomNotificationEntry(int identifier,int instance,DateTime delivery)
        {Identifier=identifier;Instance=instance;Delivery=delivery;}
        public int AndroidId=>10000+Identifier*10+Instance;
    }

    public static class RoomNotificationSchedule
    {
        // Native NotificationManager.GetReminderNotificationTimes / SetReminderNotifications.
        public static List<RoomNotificationEntry> Build(DateTime now,int lives,long nextLifeUtc,
            int lifeIntervalSeconds,bool infiniteLives,RoomNotificationHistory history=null,int maxLifeAmount=5)
        {
            history?.Update(now);
            var result=new List<RoomNotificationEntry>();
            foreach(int hour in new[]{9,20})
            {
                DateTime first=now.Date.AddHours(hour).AddMinutes(hour==9?30:0);
                if(first<=now)first=first.AddDays(1);
                for(int day=0;day<3;day++)
                {
                    DateTime delivery=first.AddDays(day);
                    var weekday=delivery.DayOfWeek;
                    if(hour==9 && (weekday==DayOfWeek.Monday || weekday==DayOfWeek.Wednesday || weekday==DayOfWeek.Friday))continue;
                    if(hour==20 && (weekday==DayOfWeek.Tuesday || weekday==DayOfWeek.Thursday))continue;
                    int identifier=(hour==9?0:20)+(delivery.DayOfYear%2==0?0:10);
                    result.Add(new RoomNotificationEntry(identifier,day,delivery));
                }
            }
            if(!infiniteLives && lives<maxLifeAmount && maxLifeAmount>0 && nextLifeUtc>0 && lifeIntervalSeconds>0)
            {
                DateTime next=DateTimeOffset.FromUnixTimeSeconds(nextLifeUtc).LocalDateTime;
                if(lives==0 && next>now && !(history?.SuppressOneLife(now,next)??false))
                    result.Add(new RoomNotificationEntry(50,0,next));
                DateTime full=next.AddSeconds((maxLifeAmount-1-Math.Max(0,lives))*(double)lifeIntervalSeconds);
                if(full>now)result.Add(new RoomNotificationEntry(40,0,full));
            }
            return result;
        }

        public static string KeyPrefix(int identifier)=>identifier switch
        {
            0=>"REMINDER_NOTIFICATION_1",10=>"REMINDER_NOTIFICATION_2",
            20=>"REMINDER_NOTIFICATION_3",30=>"REMINDER_NOTIFICATION_4",
            40=>"ALL_LIVES_RESTORED_NOTIFICATION",50=>"ONE_LIFE_RESTORED_NOTIFICATION",
            60=>"SNACK_FEAST_REMINDER_NOTIFICATION",70=>"MASTERS_LEAGUE_END_NOTIFICATION",
            100=>"MINE_QUEST_FAIL_COOLDOWN_ENDED_NOTIFICATION",110=>"SUGAR_RUSH_FINISHED_NOTIFICATION",
            _=>null
        };
    }

    public sealed partial class RoomGame
    {
        const string ScheduledNotificationsPref="TidyRoom.ScheduledNotifications";
        const string NotificationHistoryPref="TidyRoom.NotificationHistory";
        static RoomNotificationHistory LoadNotificationHistory()
        {
            try{return JsonUtility.FromJson<RoomNotificationHistory>(PlayerPrefs.GetString(NotificationHistoryPref,"{}"))??new RoomNotificationHistory();}
            catch(ArgumentException){return new RoomNotificationHistory();}
        }
        void ClearLocalNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var history=LoadNotificationHistory();history.Update(DateTime.Now);
            PlayerPrefs.SetString(NotificationHistoryPref,JsonUtility.ToJson(history));
            foreach(string value in PlayerPrefs.GetString(ScheduledNotificationsPref,"").Split(','))
                if(int.TryParse(value,out int id))AndroidNotificationCenter.CancelNotification(id);
            PlayerPrefs.DeleteKey(ScheduledNotificationsPref);
            PlayerPrefs.Save();
#endif
        }
        void ScheduleLocalNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!Ready || !useSave || state==null)return;
            ClearLocalNotifications();
            if(PlayerPrefs.GetInt(NotificationPref,0)==0 ||
                AndroidNotificationCenter.UserPermissionToPost!=PermissionStatus.Allowed)return;
            RestoreLives();
            var history=LoadNotificationHistory();
            var plan=RoomNotificationSchedule.Build(DateTime.Now,state.lives,
                state.lifeTick>0?state.lifeTick+LifeIntervalSeconds:0,LifeIntervalSeconds,HasInfiniteLives,history,MaxLives);
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {Id="tidyroom.reminders",Name="游戏提醒",Description="房间与生命恢复提醒",Importance=Importance.Default});
            var ids=new List<string>();
            foreach(var entry in plan)
            {
                string prefix=RoomNotificationSchedule.KeyPrefix(entry.Identifier);
                var notice=new AndroidNotification
                {
                    Title=RoomCatalog.Text(prefix+"_TITLE","Tidy Room"),
                    Text=RoomCatalog.Text(prefix+"_BODY",""),
                    FireTime=entry.Delivery,
                    IntentData=entry.Identifier.ToString(),
                    ShouldAutoCancel=true
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(notice,"tidyroom.reminders",entry.AndroidId);
                ids.Add(entry.AndroidId.ToString());
            }
            PlayerPrefs.SetString(ScheduledNotificationsPref,string.Join(",",ids));
            PlayerPrefs.SetString(NotificationHistoryPref,JsonUtility.ToJson(history));
            PlayerPrefs.Save();
#endif
        }
    }
}
