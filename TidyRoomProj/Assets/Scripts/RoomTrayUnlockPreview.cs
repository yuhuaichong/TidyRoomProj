using System;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomTrayUnlockPreview:MonoBehaviour
    {
        public SpriteRenderer TrayLeft,TrayRight;
        public Transform NewSlot;
        public SpriteRenderer Burst;
        public SpriteRenderer[] Streaks,Confetti;
        public Transform Badge;
        public float SlotSpacing=.308f,BurstScale=.3f;
        public const float LoopDuration=3.22f;
        public float Elapsed=>Time.time-started;
        public int CompletedLoops=>Mathf.FloorToInt(Elapsed/LoopDuration);
        struct Pose
        {
            public Transform View;
            public Vector3 Position,Scale;
            public Quaternion Rotation;
            public SpriteRenderer Sprite;
            public Color Color;
            public Vector2 Size;
            public Pose(Transform view)
            {
                View=view;Position=view.localPosition;Scale=view.localScale;Rotation=view.localRotation;
                Sprite=view.GetComponent<SpriteRenderer>();Color=Sprite?Sprite.color:UnityEngine.Color.white;Size=Sprite?Sprite.size:Vector2.zero;
            }
            public void Restore()
            {
                if(!View)return;View.localPosition=Position;View.localScale=Scale;View.localRotation=Rotation;
                if(Sprite){Sprite.color=Color;Sprite.size=Size;}
            }
            public void Alpha(float alpha){var color=Color;color.a=alpha;Sprite.color=color;}
        }
        Pose left,right,slot,burst,badge;
        Pose[] streaks,confetti;
        bool initialized;
        float started,shortWidth,shortX;
        void OnEnable()
        {
            if(!initialized)
            {
                left=new Pose(TrayLeft.transform);right=new Pose(TrayRight.transform);slot=new Pose(NewSlot);
                burst=new Pose(Burst.transform);badge=new Pose(Badge);
                streaks=Array.ConvertAll(Streaks,view=>new Pose(view.transform));confetti=Array.ConvertAll(Confetti,view=>new Pose(view.transform));
                shortWidth=left.Size.x-SlotSpacing*.5f/left.Scale.x;shortX=left.Position.x-SlotSpacing*.5f;
                initialized=true;
            }
            started=Time.time;Evaluate(0);
        }
        void OnDisable()
        {
            if(!initialized)return;
            left.Restore();right.Restore();slot.Restore();burst.Restore();badge.Restore();
            foreach(var pose in streaks)pose.Restore();foreach(var pose in confetti)pose.Restore();
        }
        void Update()=>Evaluate(Elapsed);
        static float Phase(float time,float start,float duration)=>Mathf.Clamp01((time-start)/duration);
        static float Quad(float t)=>1-(1-t)*(1-t);
        static float Cubic(float t)=>1-Mathf.Pow(1-t,3);
        static float Back(float t,float overshoot){t-=1;return 1+t*t*((overshoot+1)*t+overshoot);}
        static float InBack(float t)=>t*t*(2.70158f*t-1.70158f);
        static float Pop(float time,float start,float duration,float overshoot,float hide,float hideDuration)
        {
            if(time<.001f)return 1-Quad(Phase(time,0,.001f));
            if(time<start)return 0;
            if(time<hide)return Back(Phase(time,start,duration),overshoot);
            return 1-InBack(Phase(time,hide,hideDuration));
        }
        public static float BadgePunch(float seconds)
        {
            // Native DOTween.Punch: three weighted OutQuad segments, elasticity .5, direction Z=20.
            if(seconds<=0 || seconds>=.5f)return 0;
            if(seconds<1f/12f)return 20*Quad(seconds*12);
            if(seconds<.25f)return Mathf.LerpUnclamped(20,-20f/3f,Quad((seconds-1f/12f)*6));
            return Mathf.LerpUnclamped(-20f/3f,0,Quad((seconds-.25f)*4));
        }
        static void Half(SpriteRenderer view,float width,float x)
        {
            var size=view.size;size.x=width;view.size=size;
            var position=view.transform.localPosition;position.x=x;view.transform.localPosition=position;
        }
        public void Evaluate(float elapsed)
        {
            if(!initialized)return;
            float time=Mathf.Repeat(Mathf.Max(0,elapsed),LoopDuration);
            float width,x;
            if(time<.001f)
            {float t=Quad(Phase(time,0,.001f));width=Mathf.Lerp(left.Size.x,shortWidth,t);x=Mathf.Lerp(left.Position.x,shortX,t);}
            else if(time<.35f){width=shortWidth;x=shortX;}
            else if(time<2.7f)
            {float t=Back(Phase(time,.35f,.35f),2.2f);width=Mathf.LerpUnclamped(shortWidth,left.Size.x,t);x=Mathf.LerpUnclamped(shortX,left.Position.x,t);}
            else
            {float t=Mathf.Pow(Phase(time,2.7f,.22f),3);width=Mathf.Lerp(left.Size.x,shortWidth,t);x=Mathf.Lerp(left.Position.x,shortX,t);}
            Half(TrayLeft,width,x);Half(TrayRight,width,x);
            NewSlot.localScale=slot.Scale*Pop(time,.62f,.32f,2.5f,2.65f,.18f);
            Badge.localScale=badge.Scale*Pop(time,.87f,.3f,3,2.55f,.15f);
            Badge.localRotation=badge.Rotation*Quaternion.Euler(0,0,BadgePunch(time-.87f));
            Burst.transform.localScale=time<.62f?burst.Scale:time<1.02f?Vector3.LerpUnclamped(burst.Scale,Vector3.one*BurstScale,Cubic(Phase(time,.62f,.3f))):
                Vector3.Lerp(Vector3.one*BurstScale,Vector3.zero,Quad(Phase(time,1.02f,.001f)));
            burst.Alpha(time<.62f?burst.Color.a:time<.72f?Mathf.Lerp(burst.Color.a,1,Quad(Phase(time,.62f,.05f))):1-Quad(Phase(time,.72f,.28f)));
            for(int i=0;i<streaks.Length;i++)
            {
                var ray=streaks[i];float start=.35f+i*.04f;
                float offset=time<start?0:time<start+.001f?Mathf.Lerp(0,-.15f,Quad(Phase(time,start,.001f))):
                    time<start+.4f?Mathf.Lerp(-.15f,.35f,Quad(Phase(time,start+.001f,.35f))):Mathf.Lerp(.35f,0,Quad(Phase(time,start+.4f,.001f)));
                ray.View.localPosition=ray.Position+Vector3.right*offset;
                float alpha=time<start?ray.Color.a:time<start+.15f?Mathf.Lerp(ray.Color.a,.9f,Quad(Phase(time,start,.08f))):.9f*(1-Quad(Phase(time,start+.15f,.2f)));
                ray.Alpha(alpha);
            }
            for(int i=0;i<confetti.Length;i++)
            {
                var paper=confetti[i];float start=.67f+i*.02f;
                Vector3 position;
                if(time<.001f)position=Vector3.Lerp(paper.Position,slot.Position,Quad(Phase(time,0,.001f)));
                else if(time<start)position=slot.Position;
                else
                {
                    float travel=Quad(Phase(time,start,.7f));
                    position=Vector3.Lerp(slot.Position,paper.Position,travel);
                    position.y=slot.Position.y+(paper.Position.y-slot.Position.y)*Quad(travel)+.48f*travel*(1-travel);
                }
                paper.View.localPosition=position;
                float scale=time<.001f?1-Quad(Phase(time,0,.001f)):time<start?0:
                    time<2.7f?Quad(Phase(time,start,.15f)):1-Quad(Phase(time,2.7f,.001f));
                paper.View.localScale=paper.Scale*scale;
                paper.View.localRotation=paper.Rotation*Quaternion.Euler(0,0,360*Quad(Phase(time,start,.9f)));
                paper.Alpha(time<start+.55f?paper.Color.a:time<2.7f?paper.Color.a*(1-Quad(Phase(time,start+.55f,.35f))):
                    Mathf.Lerp(0,1,Quad(Phase(time,2.7f,.001f))));
            }
        }
    }
}
