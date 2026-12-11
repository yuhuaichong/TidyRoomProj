using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly List<SpriteRenderer> flights=new List<SpriteRenderer>();
        readonly HashSet<int> flyingItems=new HashSet<int>();
        readonly struct FlightPose
        {
            public readonly Vector3 position,scale;
            public readonly float angle;
            public FlightPose(SpriteRenderer icon){position=icon.transform.position;scale=icon.transform.lossyScale;angle=icon.transform.eulerAngles.z;}
        }

        void ClearFlights()
        {
            ClearBasketFlow();
            ClearPickupEffects();
            foreach(var flyer in flights)if(flyer)Destroy(flyer.gameObject);
            flights.Clear();
            flyingItems.Clear();
        }

        // Constants and phase order come from CollectManager and BouncyArcFlight.
        IEnumerator Fly(BoardPiece piece,Transform destination,int basket,bool completesBasket=false,FlightPose? origin=null,float delay=0)
        {
            var progress=state;
            var source=piece.View;
            var flyer=new GameObject("FlyingItem").AddComponent<SpriteRenderer>();
            flyer.sprite=source.sprite;
            flyer.sortingLayerName="UI";
            flyer.sortingOrder=200;
            flyer.transform.SetParent(levelView,false);
            flyer.transform.position=origin?.position??source.transform.position;
            var trail=basket>=0?PickupEffect("ItemFlyTrail",levelView,flyer.transform.position,200):null;
            SetPickupWorldScale(trail,.6f);
            Vector3 parentScale=levelView.lossyScale;
            Vector3 scale=origin?.scale??source.transform.lossyScale;
            scale=new Vector3(scale.x/parentScale.x,scale.y/parentScale.y,1);
            Vector3 start=origin?.position??source.transform.position;
            float angle=origin?.angle??source.transform.eulerAngles.z;
            Vector3 size=source.sprite.bounds.size;
            Vector3 target=destination.position;
            bool intoBasket=basket>=0;
            float trayTurn=intoBasket?0:Random.Range(-30f,30f);
            Vector3 endScale;
            Vector3 inside=target;
            float duration;
            int aboveBasketOrder=200;
            if(intoBasket)
            {
                Vector3 natural=piece.View.transform.lossyScale;
                var roomScale=origin.HasValue?new Vector3(natural.x/parentScale.x,natural.y/parentScale.y,1)/zoom:scale/zoom;
                float maximum=Mathf.Max(size.x*Mathf.Abs(roomScale.x*parentScale.x),size.y*Mathf.Abs(roomScale.y*parentScale.y));
                float fit=Mathf.Min(1,.46f*Mathf.Abs(destination.lossyScale.x)/maximum);
                endScale=roomScale*fit;
                endScale.z=1;
                var bounds=source.sprite.bounds;
                float low=bounds.min.y*endScale.y*parentScale.y;
                float high=bounds.max.y*endScale.y*parentScale.y;
                float bottom=Mathf.Min(low,high);
                float top=Mathf.Max(low,high);
                float gap=(top-bottom)*.15f;
                var mouth=destination.parent.Find("Mouth");
                foreach(var renderer in destination.parent.GetComponentsInChildren<Renderer>(true))
                    aboveBasketOrder=Mathf.Max(aboveBasketOrder,renderer.sortingOrder+4);
                target=mouth.position+Vector3.up*(gap-bottom);
                inside=mouth.position+Vector3.up*(gap-top*1.25f);
                float travel=Mathf.Clamp(Vector2.Distance(start,target)/14.102564f,.35f,.7f);
                duration=Mathf.Clamp(travel*.85f,.3f,.52f);
            }
            else
            {
                float fit=.23728834f/Mathf.Max(size.x,size.y);
                endScale=new Vector3(Mathf.Sign(scale.x)*fit,Mathf.Sign(scale.y)*fit,1);
                endScale=Vector3.Scale(endScale,destination.parent.lossyScale);
                endScale=new Vector3(endScale.x/parentScale.x,endScale.y/parentScale.y,1);
                duration=Mathf.Clamp(Vector2.Distance(start,target)/14.102564f,.35f,.7f);
            }
            source.enabled=false;
            flights.Add(flyer);
            flyingItems.Add(piece.Index);
            float preparation=intoBasket?.08f:.24f;
            float drop=intoBasket?.1f:0;
            var crouch=Vector3.Scale(scale,new Vector3(1.22f,.78f,1));
            var stretch=Vector3.Scale(scale,new Vector3(.82f,1.22f,1));
            var departure=start+Vector3.down*.03f;
            var control=new Vector3(Mathf.Lerp(start.x,target.x,.55f),
                Mathf.Max(start.y,target.y)+Mathf.Clamp(Vector2.Distance(start,target)*.3f,.35f,.9f),target.z);
            flyer.transform.localScale=scale;flyer.transform.rotation=Quaternion.Euler(0,0,angle);
            for(float elapsed=0;elapsed<delay;elapsed+=Time.deltaTime)
            {if(!flyer || progress!=state)yield break;yield return null;}
            for(float elapsed=0;elapsed<preparation+duration+drop;elapsed+=Time.deltaTime)
            {
                if(!flyer || progress!=state)yield break;
                var view=flyer.transform;
                if(elapsed<preparation)
                {
                    float t=elapsed/preparation;
                    if(intoBasket)
                    {
                        flyer.sortingOrder=aboveBasketOrder;
                        float eased=1-(1-t)*(1-t);
                        view.position=Vector3.Lerp(start,departure,eased);
                        view.localScale=Vector3.Lerp(scale,crouch,eased);
                    }
                    else
                    {
                        view.position=start;
                        // Native Punch uses max(2, floor(vibrato * duration)) waypoints.
                        // With vibrato 4 and duration .24, their durations are .08 and .16.
                        float punch=t<1f/3f?.2f*(1-Mathf.Pow(1-t*3,2)):
                            .2f*Mathf.Pow(1-(t-1f/3f)*1.5f,2);
                        view.localScale=Vector3.Scale(scale,new Vector3(1+punch,1+punch,1));
                    }
                    view.rotation=Quaternion.Euler(0,0,angle);
                }
                else if(elapsed<preparation+duration)
                {
                    float t=(elapsed-preparation)/duration;
                    if(intoBasket)
                    {
                        float apex=(control.y-departure.y)/(2*control.y-departure.y-target.y);
                        flyer.sortingOrder=t<apex?aboveBasketOrder:200;
                        view.position=(1-t)*(1-t)*departure+2*(1-t)*t*control+t*t*target;
                        view.localScale=t<.22f?Vector3.Lerp(crouch,stretch,1-Mathf.Pow(1-t/.22f,2)):
                            Vector3.Lerp(stretch,endScale,.5f-.5f*Mathf.Cos(((t-.22f)/.78f)*Mathf.PI));
                        float lean=start.x>target.x?8:-8;
                        view.rotation=Quaternion.Euler(0,0,Mathf.LerpAngle(angle,0,.5f-.5f*Mathf.Cos(t*Mathf.PI))+Mathf.Sin(t*Mathf.PI)*lean);
                    }
                    else
                    {
                        float scaleProgress=t<.5f?2*t*t:1-2*(1-t)*(1-t);
                        float heightProgress=1-(1-scaleProgress)*(1-scaleProgress);
                        // DOJump's Y-tween callback adds the vertical endpoint offset with OutQuad.
                        view.position=new Vector3(Mathf.Lerp(start.x,target.x,scaleProgress),
                            Mathf.Lerp(start.y,target.y,heightProgress)+4*scaleProgress*(1-scaleProgress)*.3f,
                            Mathf.Lerp(start.z,target.z,scaleProgress));
                        view.localScale=Vector3.Lerp(scale,endScale,scaleProgress);
                        float turnProgress=t<.5f?t*2:(t-.5f)*2;
                        turnProgress=1-(1-turnProgress)*(1-turnProgress);
                        view.rotation=Quaternion.Euler(0,0,t<.5f?
                            Mathf.LerpAngle(angle,trayTurn,turnProgress):Mathf.LerpAngle(trayTurn,0,turnProgress));
                    }
                }
                else
                {
                    flyer.sortingOrder=200;
                    flyer.maskInteraction=SpriteMaskInteraction.VisibleOutsideMask;
                    float t=(elapsed-preparation-duration)/drop;
                    float eased=t*t;
                    view.position=Vector3.Lerp(target,inside,eased);
                    view.localScale=Vector3.Lerp(endScale,Vector3.Scale(endScale,new Vector3(.75f,1.35f,1)),eased);
                    view.rotation=Quaternion.identity;
                }
                if(trail)
                {
                    trail.transform.position=view.position;
                    trail.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=flyer.sortingOrder;
                }
                yield return null;
            }
            if(!flyer || progress!=state)yield break;
            flights.Remove(flyer);
            flyingItems.Remove(piece.Index);
            RetirePickupEffect(trail);
            Destroy(flyer.gameObject);
            if(intoBasket)
            {
                BumpBasket(destination.parent.parent);
                PlayBasketEntryStars(destination.parent);
            }
            Sound(intoBasket?AudioClipType.ItemLandBasket:AudioClipType.ItemLandTray,.05f);
            if(intoBasket)BasketArrived(basket);
            RefreshHud();
            if(!intoBasket)PlayTrayLanding(piece.Index);
            UpdateBadge();
            PullWaitingItems();Persist();CheckRoundCompletion();
        }
    }
}
