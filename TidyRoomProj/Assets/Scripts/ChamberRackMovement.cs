using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly Dictionary<Transform,Vector3> rackRestPositions=new Dictionary<Transform,Vector3>();
        readonly Dictionary<Transform,Vector3> shiftedRackTargets=new Dictionary<Transform,Vector3>();
        Coroutine rackShift;
        sealed class RackArrival
        {
            public Vector3 scale;
            public Coroutine routine;
        }
        readonly Dictionary<Transform,RackArrival> rackLandings=new Dictionary<Transform,RackArrival>();
        void FlushRackMovement()
        {
            foreach(var pairEntryEntry in rackLandings)
            {
                if(pairEntryEntry.Value.routine!=null)StopCoroutine(pairEntryEntry.Value.routine);
                if(pairEntryEntry.Key)pairEntryEntry.Key.localScale=pairEntryEntry.Value.scale;
            }
            rackLandings.Clear();
            if(rackShift!=null)StopCoroutine(rackShift);rackShift=null;
            foreach(var pairEntryEntry in shiftedRackTargets)if(pairEntryEntry.Key)pairEntryEntry.Key.localPosition=pairEntryEntry.Value;
            shiftedRackTargets.Clear();
        }
        void BeginRackMovement(Dictionary<int,TransitPose> posesEntry,float pauseEntry)
        {
            for(int iEntry=0;iEntry<statusEntry.tray.Count;iEntry++)
            {
                int objectEntry=statusEntry.tray[iEntry];if(flyingItemsEntry.Contains(objectEntry))continue;
                var symbolEntry=hudEntry.Find("Tray/Slot"+iEntry+"/Root/Icon");
                if(!rackRestPositions.TryGetValue(symbolEntry,out var restEntry)){restEntry=symbolEntry.localPosition;rackRestPositions[symbolEntry]=restEntry;}
                if((symbolEntry.position-posesEntry[objectEntry].location).sqrMagnitude<.000001f)continue;
                shiftedRackTargets[symbolEntry]=restEntry;symbolEntry.position=posesEntry[objectEntry].location;
            }
            for(int iEntry=0;iEntry<statusEntry.reserve.Count;iEntry++)
            {
                int objectEntry=statusEntry.reserve[iEntry];if(flyingItemsEntry.Contains(objectEntry))continue;
                var slotEntryEntry=holdPanels[iEntry];var restEntry=Vector3.right*iEntry*.308f;
                Vector3 difference=posesEntry[objectEntry].location-slotEntryEntry.Find("Root/Icon").position;
                if(difference.sqrMagnitude<.000001f)continue;
                shiftedRackTargets[slotEntryEntry]=restEntry;slotEntryEntry.position+=difference;
            }
            if(shiftedRackTargets.Count>0)rackShift=StartCoroutine(TweenRackMovement(pauseEntry));
        }
        IEnumerator TweenRackMovement(float pauseEntry)
        {
            float startedEntry=Time.unscaledTime;
            var originsEntry=new Dictionary<Transform,Vector3>();foreach(var pairEntryEntry in shiftedRackTargets)originsEntry[pairEntryEntry.Key]=pairEntryEntry.Key.localPosition;
            while(Time.unscaledTime-startedEntry<pauseEntry)yield return null;
            startedEntry=Time.time;
            while(Time.time-startedEntry<.2f)
            {
                float pEntry=Mathf.Clamp01((Time.time-startedEntry)/.2f);pEntry=1-(1-pEntry)*(1-pEntry);
                foreach(var pairEntryEntry in shiftedRackTargets)if(pairEntryEntry.Key)pairEntryEntry.Key.localPosition=Vector3.Lerp(originsEntry[pairEntryEntry.Key],pairEntryEntry.Value,pEntry);
                yield return null;
            }
            foreach(var pairEntryEntry in shiftedRackTargets)if(pairEntryEntry.Key)pairEntryEntry.Key.localPosition=pairEntryEntry.Value;
            shiftedRackTargets.Clear();rackShift=null;
        }
        void RunRackArrival(int objectEntry)
        {
            int offsetEntry=statusEntry.tray.IndexOf(objectEntry);
            var symbolEntry=offsetEntry>=0?hudEntry.Find("Tray/Slot"+offsetEntry+"/Root/Icon"):null;
            if(!symbolEntry)
            {
                offsetEntry=statusEntry.reserve.IndexOf(objectEntry);if(offsetEntry<0)return;
                symbolEntry=holdPanels[offsetEntry].Find("Root/Icon");
            }
            if(rackLandings.TryGetValue(symbolEntry,out var priorEntryEntry))
            {if(priorEntryEntry.routine!=null)StopCoroutine(priorEntryEntry.routine);symbolEntry.localScale=priorEntryEntry.scale;}
            var movement=new RackArrival{scale=symbolEntry.localScale};rackLandings[symbolEntry]=movement;
            movement.routine=StartCoroutine(TweenRackArrival(symbolEntry,movement));
        }
        IEnumerator TweenRackArrival(Transform symbolEntry,RackArrival movement)
        {
            float startedEntry=Time.time;
            while(symbolEntry && Time.time-startedEntry<.22f)
            {
                float pEntry=Mathf.Clamp01((Time.time-startedEntry)/.22f);
                float punchEntry=pEntry<1f/3?1-Mathf.Pow(1-3*pEntry,2):Mathf.Pow(1-(pEntry-1f/3)*1.5f,2);
                symbolEntry.localScale=movement.scale*(1+.15f*punchEntry);yield return null;
            }
            if(symbolEntry)symbolEntry.localScale=movement.scale;rackLandings.Remove(symbolEntry);
        }
    }
}
