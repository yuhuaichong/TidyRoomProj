using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        // LevelFeedbackFx and OnFireFeedback, ARM64 0x2882cb4..0x288a9fc.
        SpriteRenderer DetailSprite(Transform parent,string resource,string name,float size,int order,Color color,bool additive=false)
        {
            var sprite=EmojiSprite(parent,resource,size);sprite.name=name;sprite.sortingOrder=30000+order;sprite.color=color;
            if(additive)sprite.sharedMaterial=Resources.Load<Material>("Effects/FeedbackAdditive");
            return sprite;
        }
        IEnumerator AnimateDetail(SpriteRenderer sprite,float duration,Action<float> animate)
        {
            for(float time=0;sprite && time<duration;time+=Time.deltaTime){animate(time);yield return null;}
            if(sprite)Destroy(sprite.gameObject);
        }
        void DetailStars(Transform parent,int count,float radius,float size,int order,float delay,float aspect,float minimum)
        {
            for(int i=0;i<count;i++)
            {
                var sprite=DetailSprite(parent,"add_sparkle","FeedbackStar",size*Random.Range(.75f,1.25f),order,new Color(1,.9f,.55f),true);
                float angle=(i+Random.Range(-.35f,.35f))/count*Mathf.PI*2, distance=radius*Random.Range(minimum,1);
                sprite.transform.localPosition=new Vector3(Mathf.Cos(angle)*distance*aspect,Mathf.Sin(angle)*distance,0);
                var scale=sprite.transform.localScale;float start=delay+Random.Range(0,.25f),rotation=Random.Range(-20f,20f);
                StartCoroutine(AnimateDetail(sprite,start+.6f,time=>
                {
                    float t=time-start;sprite.enabled=t>=0;
                    sprite.transform.localScale=scale*(t<.35f?FeedbackBackOut(t/.2f):1-Mathf.Pow(Mathf.Clamp01((t-.35f)/.25f),2));
                    sprite.transform.localRotation=Quaternion.Euler(0,0,rotation+90*EaseFeedbackOut(t/.6f));
                }));
            }
        }
        void DetailFlash(Transform parent,float size,Color color,int order,float duration)
        {
            var sprite=DetailSprite(parent,"fx_glow_small","FeedbackFlash",size,order,color,true);var scale=sprite.transform.localScale;
            StartCoroutine(AnimateDetail(sprite,duration,time=>
            {
                sprite.transform.localScale=scale*Mathf.Lerp(.3f,1,EaseFeedbackOut(time/(duration*.4f)));
                sprite.color=new Color(color.r,color.g,color.b,color.a*(1-EaseFeedbackOut((time-duration*.3f)/(duration*.7f))));
            }));
        }
        void DetailRewardHit(Transform parent,float scale,int order)
        {
            var effect=Instantiate(Resources.Load<GameObject>("Views/UIHitParticles"),parent,false);effect.name="FeedbackRewardHit";
            effect.transform.localScale=Vector3.one*scale;
            var sorting=effect.GetComponent<SortingGroup>();if(!sorting)sorting=effect.AddComponent<SortingGroup>();
            sorting.sortingLayerName="Background";sorting.sortingOrder=30000+order;
            foreach(var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                particles.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);var main=particles.main;main.stopAction=ParticleSystemStopAction.None;particles.Play(false);
            }
            StartCoroutine(RetireDetailHit(effect));
        }
        IEnumerator RetireDetailHit(GameObject effect)
        {
            yield return null;
            while(effect)
            {
                bool alive=false;foreach(var particles in effect.GetComponentsInChildren<ParticleSystem>())alive|=particles.IsAlive(false);
                if(!alive)break;yield return null;
            }
            if(effect)Destroy(effect);
        }
        void DetailConfetti(Transform parent)
        {
            var colors=new[]{new Color(1,.82f,.2f),new Color(.36f,.8f,.36f),new Color(.3f,.65f,1),new Color(1,.45f,.6f),new Color(.7f,.5f,1),new Color(1,.6f,.25f)};
            for(int i=0;i<16;i++)
            {
                var sprite=DetailSprite(parent,"ConfettiParticle","ThumbConfetti",.088f,1,colors[Random.Range(0,colors.Length)]);
                var scale=sprite.transform.localScale;scale.y*=Random.Range(.45f,.7f);sprite.transform.localScale=scale;
                float angle=(i+Random.Range(-.3f,.3f))/16*Mathf.PI*2,distance=.44f*Random.Range(.6f,1);
                var apex=new Vector3(Mathf.Cos(angle)*distance,(Mathf.Sin(angle)*.8f+.35f)*distance,0);
                var end=apex+Vector3.down*(.44f*Random.Range(.5f,.9f));
                float duration=Random.Range(.75f,1),turn=Random.Range(-540f,540f);var color=sprite.color;
                StartCoroutine(AnimateDetail(sprite,duration,time=>
                {
                    float t=time/duration;
                    sprite.transform.localPosition=t<.35f?Vector3.Lerp(Vector3.zero,apex,1-Mathf.Pow(1-Mathf.Clamp01(t/.35f),3)):
                        Vector3.Lerp(apex,end,Mathf.Pow(Mathf.Clamp01((t-.35f)/.65f),2));
                    sprite.transform.localRotation=Quaternion.Euler(0,0,turn*EaseFeedbackOut(t));
                    sprite.color=new Color(color.r,color.g,color.b,1-EaseFeedbackOut((t-.55f)/.45f));
                }));
            }
        }
        void EmojiDecorations(Transform parent,bool thumb)
        {
            DetailStars(parent,4,.38f,.2f,4,.05f,1.2f,.75f);DetailRewardHit(parent,1.2f,2);
            if(thumb){DetailConfetti(parent);DetailFlash(parent,.52f,new Color(1,.95f,.7f,.8f),0,.4f);}
        }
        void DetailSoundLines(Transform hands)
        {
            for(int side=-1;side<=1;side+=2)
            {
                int sign=side;
                var sprite=DetailSprite(hands,"clap_lines","ClapSoundLines",.1344648f,4,Color.white);sprite.flipX=side==1;
                var scale=sprite.transform.localScale;var start=new Vector3(side*.4f*.42f,.104f,0);
                StartCoroutine(AnimateDetail(sprite,.22f,time=>
                {
                    sprite.transform.localScale=scale*Mathf.Lerp(.6f,1,EaseFeedbackOut(time/.12f));
                    sprite.transform.localPosition=start+new Vector3(sign*.4f*.08f,.024f,0)*EaseFeedbackOut(time/.12f);
                    sprite.color=new Color(1,1,1,1-EaseFeedbackOut((time-.08f)/.14f));
                }));
            }
        }
        float DetailEmbers(Transform parent,float halfWidth)
        {
            var colors=new[]{new Color(1,.85f,.35f),new Color(1,.6f,.15f),new Color(1,.38f,.08f)};float end=0;
            for(int i=0;i<16;i++)
            {
                var color=colors[Random.Range(0,3)];var sprite=DetailSprite(parent,"fx_glow_small","FireEmber",Random.Range(.12f,.2f),7,color);
                var start=new Vector3(Random.Range(-halfWidth,halfWidth),Random.Range(0,.25f),0);
                var target=start+new Vector3(Random.Range(-.2f,.2f),Random.Range(.45f,.8f),0);
                var scale=sprite.transform.localScale;float delay=Random.Range(.12f,.7f),duration=Random.Range(.5f,.9f);end=Mathf.Max(end,delay+duration);
                StartCoroutine(AnimateDetail(sprite,delay+duration,time=>
                {
                    float t=(time-delay)/duration;sprite.enabled=time>=delay;
                    sprite.transform.localPosition=Vector3.Lerp(start,target,EaseFeedbackOut(t));
                    sprite.transform.localScale=scale*Mathf.Lerp(1,.35f,Mathf.Pow(Mathf.Clamp01(t),2));
                    float alpha=t<.45f?EaseFeedbackOut((time-delay)/.08f):1-EaseFeedbackOut((t-.45f)/.55f);
                    sprite.color=new Color(color.r,color.g,color.b,alpha);
                }));
            }
            return end;
        }
        void DetailFlame(Transform parent,Bounds bounds)
        {
            var color=Random.value<.4f?new Color(1,.8f,.22f):new Color(1,.45f,.06f);
            var sprite=DetailSprite(parent,"fx_circle","FlameTongue",1,5,color);
            float width=Random.Range(.1f,.18f),height=Random.Range(.26f,.44f);
            float unit=1/sprite.sprite.bounds.size.y;var scale=new Vector3(width*unit,height*unit,unit);sprite.transform.localScale=scale;
            var position=new Vector3(Random.Range(bounds.min.x+.08f,bounds.max.x-.08f),bounds.max.y-Random.Range(.12f,.2f),0);
            sprite.transform.localRotation=Quaternion.Euler(0,0,Random.Range(-12f,12f));
            float rise=Random.Range(.2f,.34f),duration=Random.Range(.26f,.38f);
            StartCoroutine(AnimateDetail(sprite,duration,time=>
            {
                float t=time/duration;sprite.transform.localPosition=position+Vector3.up*(rise*EaseFeedbackOut(t));
                sprite.transform.localScale=Vector3.Scale(scale,new Vector3(Mathf.Lerp(1,.2f,t*t),Mathf.Lerp(1,.7f,t*t),1));
                sprite.color=new Color(color.r,color.g,color.b,1-EaseFeedbackOut((t-.6f)/.4f));
            }));
        }
    }
}
