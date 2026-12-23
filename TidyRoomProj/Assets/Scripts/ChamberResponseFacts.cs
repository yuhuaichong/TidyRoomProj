using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        // LevelFeedbackFx and OnFireFeedback, ARM64 0x2882cb4..0x288a9fc.
        SpriteRenderer DetailImage(Transform ownerEntryEntry,string resourceEntry,string titleEntry,float extent,int demand,Color tintEntry,bool additiveEntry=false)
        {
            var imageEntry=EmojiImage(ownerEntryEntry,resourceEntry,extent);imageEntry.name=titleEntry;imageEntry.sortingOrder=30000+demand;imageEntry.color=tintEntry;
            if(additiveEntry)imageEntry.sharedMaterial=Resources.Load<Material>("Effects/FeedbackAdditive");
            return imageEntry;
        }
        IEnumerator TweenDetail(SpriteRenderer imageEntry,float timespan,Action<float> tween)
        {
            for(float moment=0;imageEntry && moment<timespan;moment+=Time.deltaTime){tween(moment);yield return null;}
            if(imageEntry)Destroy(imageEntry.gameObject);
        }
        void DetailStarsEntry(Transform ownerEntryEntry,int totalEntry,float radiusEntry,float extent,int demand,float pauseEntry,float aspectEntry,float lowerLimit)
        {
            for(int iEntry=0;iEntry<totalEntry;iEntry++)
            {
                var imageEntry=DetailImage(ownerEntryEntry,"add_sparkle","FeedbackStar",extent*Random.Range(.75f,1.25f),demand,new Color(1,.9f,.55f),true);
                float angleEntry=(iEntry+Random.Range(-.35f,.35f))/totalEntry*Mathf.PI*2, separationEntry=radiusEntry*Random.Range(lowerLimit,1);
                imageEntry.transform.localPosition=new Vector3(Mathf.Cos(angleEntry)*separationEntry*aspectEntry,Mathf.Sin(angleEntry)*separationEntry,0);
                var sizeEntry=imageEntry.transform.localScale;float begin=pauseEntry+Random.Range(0,.25f),orientation=Random.Range(-20f,20f);
                StartCoroutine(TweenDetail(imageEntry,begin+.6f,moment=>
                {
                    float tEntry=moment-begin;imageEntry.enabled=tEntry>=0;
                    imageEntry.transform.localScale=sizeEntry*(tEntry<.35f?ResponseBackOutside(tEntry/.2f):1-Mathf.Pow(Mathf.Clamp01((tEntry-.35f)/.25f),2));
                    imageEntry.transform.localRotation=Quaternion.Euler(0,0,orientation+90*SmoothResponseOutside(tEntry/.6f));
                }));
            }
        }
        void DetailFlashEntry(Transform ownerEntryEntry,float extent,Color tintEntry,int demand,float timespan)
        {
            var imageEntry=DetailImage(ownerEntryEntry,"fx_glow_small","FeedbackFlash",extent,demand,tintEntry,true);var sizeEntry=imageEntry.transform.localScale;
            StartCoroutine(TweenDetail(imageEntry,timespan,moment=>
            {
                imageEntry.transform.localScale=sizeEntry*Mathf.Lerp(.3f,1,SmoothResponseOutside(moment/(timespan*.4f)));
                imageEntry.color=new Color(tintEntry.r,tintEntry.g,tintEntry.b,tintEntry.a*(1-SmoothResponseOutside((moment-timespan*.3f)/(timespan*.7f))));
            }));
        }
        void DetailPrizeHit(Transform ownerEntryEntry,float sizeEntry,int demand)
        {
            var effectEntry=Instantiate(Resources.Load<GameObject>("Views/UIHitParticles"),ownerEntryEntry,false);effectEntry.name="FeedbackRewardHit";
            effectEntry.transform.localScale=Vector3.one*sizeEntry;
            var sortingEntry=effectEntry.GetComponent<SortingGroup>();if(!sortingEntry)sortingEntry=effectEntry.AddComponent<SortingGroup>();
            sortingEntry.sortingLayerName="Background";sortingEntry.sortingOrder=30000+demand;
            foreach(var particlesEntry in effectEntry.GetComponentsInChildren<ParticleSystem>(true))
            {
                particlesEntry.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);var mainEntry=particlesEntry.main;mainEntry.stopAction=ParticleSystemStopAction.None;particlesEntry.Play(false);
            }
            StartCoroutine(RetireDetailHitEntry(effectEntry));
        }
        IEnumerator RetireDetailHitEntry(GameObject effectEntry)
        {
            yield return null;
            while(effectEntry)
            {
                bool aliveEntry=false;foreach(var particlesEntry in effectEntry.GetComponentsInChildren<ParticleSystem>())aliveEntry|=particlesEntry.IsAlive(false);
                if(!aliveEntry)break;yield return null;
            }
            if(effectEntry)Destroy(effectEntry);
        }
        void DetailConfettiEntry(Transform ownerEntryEntry)
        {
            var colorsEntry=new[]{new Color(1,.82f,.2f),new Color(.36f,.8f,.36f),new Color(.3f,.65f,1),new Color(1,.45f,.6f),new Color(.7f,.5f,1),new Color(1,.6f,.25f)};
            for(int iEntry=0;iEntry<16;iEntry++)
            {
                var imageEntry=DetailImage(ownerEntryEntry,"ConfettiParticle","ThumbConfetti",.088f,1,colorsEntry[Random.Range(0,colorsEntry.Length)]);
                var sizeEntry=imageEntry.transform.localScale;sizeEntry.y*=Random.Range(.45f,.7f);imageEntry.transform.localScale=sizeEntry;
                float angleEntry=(iEntry+Random.Range(-.3f,.3f))/16*Mathf.PI*2,separationEntry=.44f*Random.Range(.6f,1);
                var apexEntry=new Vector3(Mathf.Cos(angleEntry)*separationEntry,(Mathf.Sin(angleEntry)*.8f+.35f)*separationEntry,0);
                var endEntry=apexEntry+Vector3.down*(.44f*Random.Range(.5f,.9f));
                float timespan=Random.Range(.75f,1),turnEntry=Random.Range(-540f,540f);var tintEntry=imageEntry.color;
                StartCoroutine(TweenDetail(imageEntry,timespan,moment=>
                {
                    float tEntry=moment/timespan;
                    imageEntry.transform.localPosition=tEntry<.35f?Vector3.Lerp(Vector3.zero,apexEntry,1-Mathf.Pow(1-Mathf.Clamp01(tEntry/.35f),3)):
                        Vector3.Lerp(apexEntry,endEntry,Mathf.Pow(Mathf.Clamp01((tEntry-.35f)/.65f),2));
                    imageEntry.transform.localRotation=Quaternion.Euler(0,0,turnEntry*SmoothResponseOutside(tEntry));
                    imageEntry.color=new Color(tintEntry.r,tintEntry.g,tintEntry.b,1-SmoothResponseOutside((tEntry-.55f)/.45f));
                }));
            }
        }
        void EmojiDecorationsEntry(Transform ownerEntryEntry,bool thumbEntry)
        {
            DetailStarsEntry(ownerEntryEntry,4,.38f,.2f,4,.05f,1.2f,.75f);DetailPrizeHit(ownerEntryEntry,1.2f,2);
            if(thumbEntry){DetailConfettiEntry(ownerEntryEntry);DetailFlashEntry(ownerEntryEntry,.52f,new Color(1,.95f,.7f,.8f),0,.4f);}
        }
        void DetailAudioLines(Transform handsEntry)
        {
            for(int sideEntry=-1;sideEntry<=1;sideEntry+=2)
            {
                int signEntry=sideEntry;
                var imageEntry=DetailImage(handsEntry,"clap_lines","ClapSoundLines",.1344648f,4,Color.white);imageEntry.flipX=sideEntry==1;
                var sizeEntry=imageEntry.transform.localScale;var begin=new Vector3(sideEntry*.4f*.42f,.104f,0);
                StartCoroutine(TweenDetail(imageEntry,.22f,moment=>
                {
                    imageEntry.transform.localScale=sizeEntry*Mathf.Lerp(.6f,1,SmoothResponseOutside(moment/.12f));
                    imageEntry.transform.localPosition=begin+new Vector3(signEntry*.4f*.08f,.024f,0)*SmoothResponseOutside(moment/.12f);
                    imageEntry.color=new Color(1,1,1,1-SmoothResponseOutside((moment-.08f)/.14f));
                }));
            }
        }
        float DetailEmbersEntry(Transform ownerEntryEntry,float halfBreadth)
        {
            var colorsEntry=new[]{new Color(1,.85f,.35f),new Color(1,.6f,.15f),new Color(1,.38f,.08f)};float endEntry=0;
            for(int iEntry=0;iEntry<16;iEntry++)
            {
                var tintEntry=colorsEntry[Random.Range(0,3)];var imageEntry=DetailImage(ownerEntryEntry,"fx_glow_small","FireEmber",Random.Range(.12f,.2f),7,tintEntry);
                var begin=new Vector3(Random.Range(-halfBreadth,halfBreadth),Random.Range(0,.25f),0);
                var destinationEntryEntry=begin+new Vector3(Random.Range(-.2f,.2f),Random.Range(.45f,.8f),0);
                var sizeEntry=imageEntry.transform.localScale;float pauseEntry=Random.Range(.12f,.7f),timespan=Random.Range(.5f,.9f);endEntry=Mathf.Max(endEntry,pauseEntry+timespan);
                StartCoroutine(TweenDetail(imageEntry,pauseEntry+timespan,moment=>
                {
                    float tEntry=(moment-pauseEntry)/timespan;imageEntry.enabled=moment>=pauseEntry;
                    imageEntry.transform.localPosition=Vector3.Lerp(begin,destinationEntryEntry,SmoothResponseOutside(tEntry));
                    imageEntry.transform.localScale=sizeEntry*Mathf.Lerp(1,.35f,Mathf.Pow(Mathf.Clamp01(tEntry),2));
                    float alphaEntry=tEntry<.45f?SmoothResponseOutside((moment-pauseEntry)/.08f):1-SmoothResponseOutside((tEntry-.45f)/.55f);
                    imageEntry.color=new Color(tintEntry.r,tintEntry.g,tintEntry.b,alphaEntry);
                }));
            }
            return endEntry;
        }
        void DetailFlameEntry(Transform ownerEntryEntry,Bounds limits)
        {
            var tintEntry=Random.value<.4f?new Color(1,.8f,.22f):new Color(1,.45f,.06f);
            var imageEntry=DetailImage(ownerEntryEntry,"fx_circle","FlameTongue",1,5,tintEntry);
            float breadth=Random.Range(.1f,.18f),altitude=Random.Range(.26f,.44f);
            float unitEntry=1/imageEntry.sprite.bounds.size.y;var sizeEntry=new Vector3(breadth*unitEntry,altitude*unitEntry,unitEntry);imageEntry.transform.localScale=sizeEntry;
            var location=new Vector3(Random.Range(limits.min.x+.08f,limits.max.x-.08f),limits.max.y-Random.Range(.12f,.2f),0);
            imageEntry.transform.localRotation=Quaternion.Euler(0,0,Random.Range(-12f,12f));
            float riseEntry=Random.Range(.2f,.34f),timespan=Random.Range(.26f,.38f);
            StartCoroutine(TweenDetail(imageEntry,timespan,moment=>
            {
                float tEntry=moment/timespan;imageEntry.transform.localPosition=location+Vector3.up*(riseEntry*SmoothResponseOutside(tEntry));
                imageEntry.transform.localScale=Vector3.Scale(sizeEntry,new Vector3(Mathf.Lerp(1,.2f,tEntry*tEntry),Mathf.Lerp(1,.7f,tEntry*tEntry),1));
                imageEntry.color=new Color(tintEntry.r,tintEntry.g,tintEntry.b,1-SmoothResponseOutside((tEntry-.6f)/.4f));
            }));
        }
    }
}
