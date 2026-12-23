using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly List<SpriteRenderer> flightsEntry=new List<SpriteRenderer>();
        readonly HashSet<int> flyingItemsEntry=new HashSet<int>();
        readonly struct TransitPose
        {
            public readonly Vector3 location,sizeEntry;
            public readonly float angleEntry;
            public TransitPose(SpriteRenderer symbolEntry){location=symbolEntry.transform.position;sizeEntry=symbolEntry.transform.lossyScale;angleEntry=symbolEntry.transform.eulerAngles.z;}
        }

        void ResetFlights()
        {
            ResetContainerSequence();
            ResetGatherVisuals();
            foreach(var flyerEntry in flightsEntry)if(flyerEntry)Destroy(flyerEntry.gameObject);
            flightsEntry.Clear();
            flyingItemsEntry.Clear();
        }

        // Constants and phase order come from CollectManager and BouncyArcFlight.
        IEnumerator FlyEntry(PlayfieldTile tile,Transform destinationEntry,int containerEntry,bool completesContainer=false,TransitPose? originEntry=null,float pauseEntry=0)
        {
            var advance=statusEntry;
            var originEntryEntry=tile.PanelEntry;
            var flyerEntry=new GameObject("FlyingItem").AddComponent<SpriteRenderer>();
            flyerEntry.sprite=originEntryEntry.sprite;
            flyerEntry.sortingLayerName="UI";
            flyerEntry.sortingOrder=200;
            flyerEntry.transform.SetParent(levelView,false);
            flyerEntry.transform.position=originEntry?.location??originEntryEntry.transform.position;
            var trailEntry=containerEntry>=0?GatherEffect("ItemFlyTrail",levelView,flyerEntry.transform.position,200):null;
            AssignGatherSceneSize(trailEntry,.6f);
            Vector3 ownerSize=levelView.lossyScale;
            Vector3 sizeEntry=originEntry?.sizeEntry??originEntryEntry.transform.lossyScale;
            sizeEntry=new Vector3(sizeEntry.x/ownerSize.x,sizeEntry.y/ownerSize.y,1);
            Vector3 begin=originEntry?.location??originEntryEntry.transform.position;
            float angleEntry=originEntry?.angleEntry??originEntryEntry.transform.eulerAngles.z;
            Vector3 extent=originEntryEntry.sprite.bounds.size;
            Vector3 destinationEntryEntry=destinationEntry.position;
            bool intoContainer=containerEntry>=0;
            float rackTurn=intoContainer?0:Random.Range(-30f,30f);
            Vector3 endSize;
            Vector3 insideEntry=destinationEntryEntry;
            float timespan;
            int aboveContainerDemand=200;
            if(intoContainer)
            {
                Vector3 naturalEntry=tile.PanelEntry.transform.lossyScale;
                var chamberSize=originEntry.HasValue?new Vector3(naturalEntry.x/ownerSize.x,naturalEntry.y/ownerSize.y,1)/magnification:sizeEntry/magnification;
                float upperLimit=Mathf.Max(extent.x*Mathf.Abs(chamberSize.x*ownerSize.x),extent.y*Mathf.Abs(chamberSize.y*ownerSize.y));
                float adapt=Mathf.Min(1,.46f*Mathf.Abs(destinationEntry.lossyScale.x)/upperLimit);
                endSize=chamberSize*adapt;
                endSize.z=1;
                var limits=originEntryEntry.sprite.bounds;
                float lowEntry=limits.min.y*endSize.y*ownerSize.y;
                float highEntry=limits.max.y*endSize.y*ownerSize.y;
                float lowerEntry=Mathf.Min(lowEntry,highEntry);
                float upperEntry=Mathf.Max(lowEntry,highEntry);
                float gapEntry=(upperEntry-lowerEntry)*.15f;
                var mouthEntry=destinationEntry.parent.Find("Mouth");
                foreach(var rendererEntry in destinationEntry.parent.GetComponentsInChildren<Renderer>(true))
                    aboveContainerDemand=Mathf.Max(aboveContainerDemand,rendererEntry.sortingOrder+4);
                destinationEntryEntry=mouthEntry.position+Vector3.up*(gapEntry-lowerEntry);
                insideEntry=mouthEntry.position+Vector3.up*(gapEntry-upperEntry*1.25f);
                float travelEntry=Mathf.Clamp(Vector2.Distance(begin,destinationEntryEntry)/14.102564f,.35f,.7f);
                timespan=Mathf.Clamp(travelEntry*.85f,.3f,.52f);
            }
            else
            {
                float adapt=.23728834f/Mathf.Max(extent.x,extent.y);
                endSize=new Vector3(Mathf.Sign(sizeEntry.x)*adapt,Mathf.Sign(sizeEntry.y)*adapt,1);
                endSize=Vector3.Scale(endSize,destinationEntry.parent.lossyScale);
                endSize=new Vector3(endSize.x/ownerSize.x,endSize.y/ownerSize.y,1);
                timespan=Mathf.Clamp(Vector2.Distance(begin,destinationEntryEntry)/14.102564f,.35f,.7f);
            }
            originEntryEntry.enabled=false;
            flightsEntry.Add(flyerEntry);
            flyingItemsEntry.Add(tile.OffsetEntry);
            float preparationEntry=intoContainer?.08f:.24f;
            float dropEntry=intoContainer?.1f:0;
            var crouchEntry=Vector3.Scale(sizeEntry,new Vector3(1.22f,.78f,1));
            var stretchEntry=Vector3.Scale(sizeEntry,new Vector3(.82f,1.22f,1));
            var departureEntry=begin+Vector3.down*.03f;
            var controlEntryEntry=new Vector3(Mathf.Lerp(begin.x,destinationEntryEntry.x,.55f),
                Mathf.Max(begin.y,destinationEntryEntry.y)+Mathf.Clamp(Vector2.Distance(begin,destinationEntryEntry)*.3f,.35f,.9f),destinationEntryEntry.z);
            flyerEntry.transform.localScale=sizeEntry;flyerEntry.transform.rotation=Quaternion.Euler(0,0,angleEntry);
            for(float passedEntry=0;passedEntry<pauseEntry;passedEntry+=Time.deltaTime)
            {if(!flyerEntry || advance!=statusEntry)yield break;yield return null;}
            for(float passedEntry=0;passedEntry<preparationEntry+timespan+dropEntry;passedEntry+=Time.deltaTime)
            {
                if(!flyerEntry || advance!=statusEntry)yield break;
                var panelEntry=flyerEntry.transform;
                if(passedEntry<preparationEntry)
                {
                    float tEntry=passedEntry/preparationEntry;
                    if(intoContainer)
                    {
                        flyerEntry.sortingOrder=aboveContainerDemand;
                        float easedEntry=1-(1-tEntry)*(1-tEntry);
                        panelEntry.position=Vector3.Lerp(begin,departureEntry,easedEntry);
                        panelEntry.localScale=Vector3.Lerp(sizeEntry,crouchEntry,easedEntry);
                    }
                    else
                    {
                        panelEntry.position=begin;
                        // Native Punch uses max(2, floor(vibrato * duration)) waypoints.
                        // With vibrato 4 and duration .24, their durations are .08 and .16.
                        float punchEntry=tEntry<1f/3f?.2f*(1-Mathf.Pow(1-tEntry*3,2)):
                            .2f*Mathf.Pow(1-(tEntry-1f/3f)*1.5f,2);
                        panelEntry.localScale=Vector3.Scale(sizeEntry,new Vector3(1+punchEntry,1+punchEntry,1));
                    }
                    panelEntry.rotation=Quaternion.Euler(0,0,angleEntry);
                }
                else if(passedEntry<preparationEntry+timespan)
                {
                    float tEntry=(passedEntry-preparationEntry)/timespan;
                    if(intoContainer)
                    {
                        float apexEntry=(controlEntryEntry.y-departureEntry.y)/(2*controlEntryEntry.y-departureEntry.y-destinationEntryEntry.y);
                        flyerEntry.sortingOrder=tEntry<apexEntry?aboveContainerDemand:200;
                        panelEntry.position=(1-tEntry)*(1-tEntry)*departureEntry+2*(1-tEntry)*tEntry*controlEntryEntry+tEntry*tEntry*destinationEntryEntry;
                        panelEntry.localScale=tEntry<.22f?Vector3.Lerp(crouchEntry,stretchEntry,1-Mathf.Pow(1-tEntry/.22f,2)):
                            Vector3.Lerp(stretchEntry,endSize,.5f-.5f*Mathf.Cos(((tEntry-.22f)/.78f)*Mathf.PI));
                        float leanEntry=begin.x>destinationEntryEntry.x?8:-8;
                        panelEntry.rotation=Quaternion.Euler(0,0,Mathf.LerpAngle(angleEntry,0,.5f-.5f*Mathf.Cos(tEntry*Mathf.PI))+Mathf.Sin(tEntry*Mathf.PI)*leanEntry);
                    }
                    else
                    {
                        float sizeAdvance=tEntry<.5f?2*tEntry*tEntry:1-2*(1-tEntry)*(1-tEntry);
                        float altitudeAdvance=1-(1-sizeAdvance)*(1-sizeAdvance);
                        // DOJump's Y-tween callback adds the vertical endpoint offset with OutQuad.
                        panelEntry.position=new Vector3(Mathf.Lerp(begin.x,destinationEntryEntry.x,sizeAdvance),
                            Mathf.Lerp(begin.y,destinationEntryEntry.y,altitudeAdvance)+4*sizeAdvance*(1-sizeAdvance)*.3f,
                            Mathf.Lerp(begin.z,destinationEntryEntry.z,sizeAdvance));
                        panelEntry.localScale=Vector3.Lerp(sizeEntry,endSize,sizeAdvance);
                        float turnAdvance=tEntry<.5f?tEntry*2:(tEntry-.5f)*2;
                        turnAdvance=1-(1-turnAdvance)*(1-turnAdvance);
                        panelEntry.rotation=Quaternion.Euler(0,0,tEntry<.5f?
                            Mathf.LerpAngle(angleEntry,rackTurn,turnAdvance):Mathf.LerpAngle(rackTurn,0,turnAdvance));
                    }
                }
                else
                {
                    flyerEntry.sortingOrder=200;
                    flyerEntry.maskInteraction=SpriteMaskInteraction.VisibleOutsideMask;
                    float tEntry=(passedEntry-preparationEntry-timespan)/dropEntry;
                    float easedEntry=tEntry*tEntry;
                    panelEntry.position=Vector3.Lerp(destinationEntryEntry,insideEntry,easedEntry);
                    panelEntry.localScale=Vector3.Lerp(endSize,Vector3.Scale(endSize,new Vector3(.75f,1.35f,1)),easedEntry);
                    panelEntry.rotation=Quaternion.identity;
                }
                if(trailEntry)
                {
                    trailEntry.transform.position=panelEntry.position;
                    trailEntry.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=flyerEntry.sortingOrder;
                }
                yield return null;
            }
            if(!flyerEntry || advance!=statusEntry)yield break;
            flightsEntry.Remove(flyerEntry);
            flyingItemsEntry.Remove(tile.OffsetEntry);
            RetireGatherEffect(trailEntry);
            Destroy(flyerEntry.gameObject);
            if(intoContainer)
            {
                BumpContainer(destinationEntry.parent.parent);
                RunContainerElementStars(destinationEntry.parent);
            }
            Audio(intoContainer?SoundSampleKind.ObjectLandContainer:SoundSampleKind.ObjectLandRack,.05f);
            if(intoContainer)ContainerArrived(containerEntry);
            RenewHud();
            if(!intoContainer)RunRackArrival(tile.OffsetEntry);
            RefreshEmblem();
            PullPendingItems();Commit();InspectRoundFinishing();
        }
    }
}
