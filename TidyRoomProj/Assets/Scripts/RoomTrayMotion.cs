using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly Dictionary<Transform,Vector3> trayRestPositions=new Dictionary<Transform,Vector3>();
        readonly Dictionary<Transform,Vector3> shiftedTrayTargets=new Dictionary<Transform,Vector3>();
        Coroutine trayShift;
        sealed class TrayLanding
        {
            public Vector3 scale;
            public Coroutine routine;
        }
        readonly Dictionary<Transform,TrayLanding> trayLandings=new Dictionary<Transform,TrayLanding>();
        void FlushTrayMotion()
        {
            foreach(var pair in trayLandings)
            {
                if(pair.Value.routine!=null)StopCoroutine(pair.Value.routine);
                if(pair.Key)pair.Key.localScale=pair.Value.scale;
            }
            trayLandings.Clear();
            if(trayShift!=null)StopCoroutine(trayShift);trayShift=null;
            foreach(var pair in shiftedTrayTargets)if(pair.Key)pair.Key.localPosition=pair.Value;
            shiftedTrayTargets.Clear();
        }
        void BeginTrayMotion(Dictionary<int,FlightPose> poses,float delay)
        {
            for(int i=0;i<state.tray.Count;i++)
            {
                int item=state.tray[i];if(flyingItems.Contains(item))continue;
                var icon=hud.Find("Tray/Slot"+i+"/Root/Icon");
                if(!trayRestPositions.TryGetValue(icon,out var rest)){rest=icon.localPosition;trayRestPositions[icon]=rest;}
                if((icon.position-poses[item].position).sqrMagnitude<.000001f)continue;
                shiftedTrayTargets[icon]=rest;icon.position=poses[item].position;
            }
            for(int i=0;i<state.reserve.Count;i++)
            {
                int item=state.reserve[i];if(flyingItems.Contains(item))continue;
                var slot=reserveViews[i];var rest=Vector3.right*i*.308f;
                Vector3 delta=poses[item].position-slot.Find("Root/Icon").position;
                if(delta.sqrMagnitude<.000001f)continue;
                shiftedTrayTargets[slot]=rest;slot.position+=delta;
            }
            if(shiftedTrayTargets.Count>0)trayShift=StartCoroutine(AnimateTrayMotion(delay));
        }
        IEnumerator AnimateTrayMotion(float delay)
        {
            float started=Time.unscaledTime;
            var origins=new Dictionary<Transform,Vector3>();foreach(var pair in shiftedTrayTargets)origins[pair.Key]=pair.Key.localPosition;
            while(Time.unscaledTime-started<delay)yield return null;
            started=Time.time;
            while(Time.time-started<.2f)
            {
                float p=Mathf.Clamp01((Time.time-started)/.2f);p=1-(1-p)*(1-p);
                foreach(var pair in shiftedTrayTargets)if(pair.Key)pair.Key.localPosition=Vector3.Lerp(origins[pair.Key],pair.Value,p);
                yield return null;
            }
            foreach(var pair in shiftedTrayTargets)if(pair.Key)pair.Key.localPosition=pair.Value;
            shiftedTrayTargets.Clear();trayShift=null;
        }
        void PlayTrayLanding(int item)
        {
            int index=state.tray.IndexOf(item);
            var icon=index>=0?hud.Find("Tray/Slot"+index+"/Root/Icon"):null;
            if(!icon)
            {
                index=state.reserve.IndexOf(item);if(index<0)return;
                icon=reserveViews[index].Find("Root/Icon");
            }
            if(trayLandings.TryGetValue(icon,out var prior))
            {if(prior.routine!=null)StopCoroutine(prior.routine);icon.localScale=prior.scale;}
            var motion=new TrayLanding{scale=icon.localScale};trayLandings[icon]=motion;
            motion.routine=StartCoroutine(AnimateTrayLanding(icon,motion));
        }
        IEnumerator AnimateTrayLanding(Transform icon,TrayLanding motion)
        {
            float started=Time.time;
            while(icon && Time.time-started<.22f)
            {
                float p=Mathf.Clamp01((Time.time-started)/.22f);
                float punch=p<1f/3?1-Mathf.Pow(1-3*p,2):Mathf.Pow(1-(p-1f/3)*1.5f,2);
                icon.localScale=motion.scale*(1+.15f*punch);yield return null;
            }
            if(icon)icon.localScale=motion.scale;trayLandings.Remove(icon);
        }
    }
}
