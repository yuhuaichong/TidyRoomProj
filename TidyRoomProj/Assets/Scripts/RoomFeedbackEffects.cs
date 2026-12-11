using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly List<GameObject> feedbackEffects=new List<GameObject>();
        sealed class FeedbackStar
        {
            public SpriteRenderer renderer;
            public Vector3 scale;
            public float delay,angle;
        }
        void ClearFeedbackEffects()
        {
            foreach(var effect in feedbackEffects)if(effect)Destroy(effect);
            feedbackEffects.Clear();
        }
        SpriteRenderer FeedbackSprite(Transform parent,string resource,string name,float size,int order,Color color)
        {
            var renderer=new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent,false);
            renderer.sprite=Resources.Load<Sprite>("Interface/"+resource);
            renderer.sharedMaterial=Resources.Load<Material>("Effects/FeedbackAdditive");
            renderer.sortingLayerName="UI";renderer.sortingOrder=400+order;renderer.color=color;
            var bounds=renderer.sprite.bounds.size;
            renderer.transform.localScale=Vector3.one*(size/Mathf.Max(bounds.x,bounds.y));
            return renderer;
        }
        void BurstBadgeEffects(Transform anchor)
        {
            if(!anchor)return;
            var root=new GameObject("BadgeMilestoneEffects");root.transform.SetParent(levelView,false);
            root.transform.position=anchor.position;feedbackEffects.Add(root);
            var stars=new FeedbackStar[5];
            for(int i=0;i<stars.Length;i++)
            {
                var renderer=FeedbackSprite(root.transform,"add_sparkle","MilestoneStar",.36f*Random.Range(.75f,1.25f),7,new Color(1,.9f,.55f,1));
                float angle=(i+Random.Range(-.35f,.35f))/5*Mathf.PI*2;
                float radius=.37f*Random.Range(.7f,1);
                renderer.transform.localPosition=new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,0);
                stars[i]=new FeedbackStar{renderer=renderer,scale=renderer.transform.localScale,delay=Random.Range(0,.25f),angle=Random.Range(-20f,20f)};
                renderer.transform.localScale=Vector3.zero;
            }
            var flash=FeedbackSprite(root.transform,"fx_glow_small","MilestoneFlash",1,-1,new Color(.7f,1,.5f,.7f));
            Sound(AudioClipType.FeedbackProgressMilestone);
            StartCoroutine(AnimateBadgeEffects(root,stars,flash));
        }
        static float FeedbackBackOut(float t)
        {t=Mathf.Clamp01(t)-1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
        IEnumerator AnimateBadgeEffects(GameObject root,FeedbackStar[] stars,SpriteRenderer flash)
        {
            var flashScale=flash.transform.localScale;
            for(float time=0;root && time<.9f;time+=Time.deltaTime)
            {
                foreach(var star in stars)
                {
                    float t=time-star.delay;
                    star.renderer.enabled=t>=0 && t<.6f;
                    float scale=t<.35f?FeedbackBackOut(t/.2f):1-Mathf.Pow(Mathf.Clamp01((t-.35f)/.25f),2);
                    star.renderer.transform.localScale=star.scale*scale;
                    float turn=1-Mathf.Pow(1-Mathf.Clamp01(t/.6f),2);
                    star.renderer.transform.localRotation=Quaternion.Euler(0,0,star.angle+90*turn);
                }
                flash.enabled=time<.4f;
                float grow=1-Mathf.Pow(1-Mathf.Clamp01(time/.16f),2);
                flash.transform.localScale=flashScale*Mathf.Lerp(.3f,1,grow);
                float alpha=.7f*Mathf.Pow(1-Mathf.Clamp01((time-.12f)/.28f),2);
                flash.color=new Color(.7f,1,.5f,alpha);
                yield return null;
            }
            feedbackEffects.Remove(root);if(root)Destroy(root);
        }
    }
}
