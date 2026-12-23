using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly List<GameObject> responseVisuals=new List<GameObject>();
        sealed class ResponseStar
        {
            public SpriteRenderer renderer;
            public Vector3 scale;
            public float delay,angle;
        }
        void ResetResponseVisuals()
        {
            foreach(var effectEntry in responseVisuals)if(effectEntry)Destroy(effectEntry);
            responseVisuals.Clear();
        }
        SpriteRenderer ResponseImage(Transform ownerEntryEntry,string resourceEntry,string titleEntry,float extent,int demand,Color tintEntry)
        {
            var rendererEntry=new GameObject(titleEntry).AddComponent<SpriteRenderer>();
            rendererEntry.transform.SetParent(ownerEntryEntry,false);
            rendererEntry.sprite=Resources.Load<Sprite>("Interface/"+resourceEntry);
            rendererEntry.sharedMaterial=Resources.Load<Material>("Effects/FeedbackAdditive");
            rendererEntry.sortingLayerName="UI";rendererEntry.sortingOrder=400+demand;rendererEntry.color=tintEntry;
            var limits=rendererEntry.sprite.bounds.size;
            rendererEntry.transform.localScale=Vector3.one*(extent/Mathf.Max(limits.x,limits.y));
            return rendererEntry;
        }
        void BurstEmblemVisuals(Transform pivotEntry)
        {
            if(!pivotEntry)return;
            var baseEntry=new GameObject("BadgeMilestoneEffects");baseEntry.transform.SetParent(levelView,false);
            baseEntry.transform.position=pivotEntry.position;responseVisuals.Add(baseEntry);
            var starsEntry=new ResponseStar[5];
            for(int iEntry=0;iEntry<starsEntry.Length;iEntry++)
            {
                var rendererEntry=ResponseImage(baseEntry.transform,"add_sparkle","MilestoneStar",.36f*Random.Range(.75f,1.25f),7,new Color(1,.9f,.55f,1));
                float angleEntry=(iEntry+Random.Range(-.35f,.35f))/5*Mathf.PI*2;
                float radiusEntry=.37f*Random.Range(.7f,1);
                rendererEntry.transform.localPosition=new Vector3(Mathf.Cos(angleEntry)*radiusEntry,Mathf.Sin(angleEntry)*radiusEntry,0);
                starsEntry[iEntry]=new ResponseStar{renderer=rendererEntry,scale=rendererEntry.transform.localScale,delay=Random.Range(0,.25f),angle=Random.Range(-20f,20f)};
                rendererEntry.transform.localScale=Vector3.zero;
            }
            var flashEntry=ResponseImage(baseEntry.transform,"fx_glow_small","MilestoneFlash",1,-1,new Color(.7f,1,.5f,.7f));
            Audio(SoundSampleKind.ResponseAdvanceMilestone);
            StartCoroutine(TweenEmblemVisuals(baseEntry,starsEntry,flashEntry));
        }
        static float ResponseBackOutside(float tEntry)
        {tEntry=Mathf.Clamp01(tEntry)-1;return 1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;}
        IEnumerator TweenEmblemVisuals(GameObject baseEntry,ResponseStar[] starsEntry,SpriteRenderer flashEntry)
        {
            var flashSize=flashEntry.transform.localScale;
            for(float moment=0;baseEntry && moment<.9f;moment+=Time.deltaTime)
            {
                foreach(var starEntry in starsEntry)
                {
                    float tEntry=moment-starEntry.delay;
                    starEntry.renderer.enabled=tEntry>=0 && tEntry<.6f;
                    float sizeEntry=tEntry<.35f?ResponseBackOutside(tEntry/.2f):1-Mathf.Pow(Mathf.Clamp01((tEntry-.35f)/.25f),2);
                    starEntry.renderer.transform.localScale=starEntry.scale*sizeEntry;
                    float turnEntry=1-Mathf.Pow(1-Mathf.Clamp01(tEntry/.6f),2);
                    starEntry.renderer.transform.localRotation=Quaternion.Euler(0,0,starEntry.angle+90*turnEntry);
                }
                flashEntry.enabled=moment<.4f;
                float growEntry=1-Mathf.Pow(1-Mathf.Clamp01(moment/.16f),2);
                flashEntry.transform.localScale=flashSize*Mathf.Lerp(.3f,1,growEntry);
                float alphaEntry=.7f*Mathf.Pow(1-Mathf.Clamp01((moment-.12f)/.28f),2);
                flashEntry.color=new Color(.7f,1,.5f,alphaEntry);
                yield return null;
            }
            responseVisuals.Remove(baseEntry);if(baseEntry)Destroy(baseEntry);
        }
    }
}
