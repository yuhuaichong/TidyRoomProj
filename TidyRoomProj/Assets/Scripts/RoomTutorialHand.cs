using UnityEngine;

namespace TidyRoom
{
    // TutorialHand.SetupTouchAnimation / SetupDragAnimation from the release.
    public sealed class RoomTutorialHand : MonoBehaviour
    {
        Transform target;
        Vector3 start,end,offset;
        SpriteRenderer face,shadow;
        bool dragging,configured;
        float elapsed;
        float? targetDepth;
        void OnEnable(){elapsed=0;if(configured)Pose(0);}
        public void Touch(Transform item,float? depth=null)
        {
            target=item;targetDepth=depth;dragging=false;Configure(3);
        }
        public void Drag(Vector3 from,Vector3 to,int direction)
        {
            target=null;start=from;end=to;dragging=true;Configure(direction);
        }
        void Configure(int direction)
        {
            face=transform.Find("Root/Base").GetComponent<SpriteRenderer>();
            shadow=transform.Find("Root/Shadow").GetComponent<SpriteRenderer>();
            face.flipX=shadow.flipX=direction==7;
            face.flipY=shadow.flipY=false;
            transform.rotation=Quaternion.Euler(0,0,direction==7?-90:0);
            offset=direction==7?new Vector3(-.2f,.2f,0):new Vector3(.2f,-.2f,0);
            shadow.transform.localPosition=direction==7?Vector3.right*.15f:Vector3.down*.15f;
            face.sortingLayerName=shadow.sortingLayerName="UI";
            face.sortingOrder=550;shadow.sortingOrder=549;
            elapsed=0;configured=true;Pose(0);
        }
        void Update()
        {
            if(!configured || !dragging && !target)return;
            elapsed+=Time.deltaTime;
            Pose(Mathf.Repeat(elapsed,dragging?3.1f:2f));
        }
        static float Ease(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),2);
        void Pose(float time)
        {
            Vector3 point;float alpha,scale=1;
            if(dragging)
            {
                if(time<.2f){point=start+offset;alpha=Ease(time/.2f);}
                else if(time<.6f){point=Vector3.Lerp(start+offset,start,Ease((time-.2f)/.4f));alpha=1;}
                else if(time<.75f){point=start;alpha=1;scale=Mathf.Lerp(1,.9f,Ease((time-.6f)/.15f));}
                else if(time<1.75f){point=Vector3.Lerp(start,end,.5f-.5f*Mathf.Cos(Mathf.PI*(time-.75f)));alpha=1;scale=.9f;}
                else if(time<1.9f){point=end;alpha=1;scale=Mathf.Lerp(.9f,1,Ease((time-1.75f)/.15f));}
                else if(time<2.3f){point=Vector3.Lerp(end,end+offset,Ease((time-1.9f)/.4f));alpha=1;}
                else {point=end+offset;alpha=time<2.5f?1-Ease((time-2.3f)/.2f):0;}
            }
            else
            {
                var at=target?target.position:start;
                if(targetDepth.HasValue)at.z=targetDepth.Value;
                if(time<.4f){point=at+offset;alpha=0;}
                else if(time<.6f){point=at+offset;alpha=Ease((time-.4f)/.2f);}
                else if(time<1.1f){point=Vector3.Lerp(at+offset,at,Ease((time-.6f)/.5f));alpha=1;}
                else if(time<1.6f){point=Vector3.Lerp(at,at+offset,Ease((time-1.1f)/.5f));alpha=1;}
                else {point=at+offset;alpha=time<1.8f?1-Ease((time-1.6f)/.2f):0;}
            }
            transform.position=point;
            var parent=transform.parent?transform.parent.lossyScale:Vector3.one;
            transform.localScale=new Vector3(scale/parent.x,scale/parent.y,1/parent.z);
            face.color=new Color(1,1,1,alpha);shadow.color=new Color(0,0,0,alpha*.23529412f);
        }
    }
}
