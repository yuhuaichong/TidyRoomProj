using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace TidyRoom
{
    public sealed class RoomBasketComplete : MonoBehaviour
    {
        public Transform Root,CountRoot;
        public SpriteRenderer Box,Lid;
        public Sprite StampHalf,StampCheck,Star;
        public Material AdditiveMaterial;
        Transform effects,stamp;
        SpriteRenderer[] rootSprites,stampParts;
        SpriteRenderer lidFlash;
        TMP_Text[] rootTexts;
        Color[] colors;
        float[] textAlphas;
        Vector3 resting;
        Action complete;
        Action<AudioClipType> sound;
        float started,landedAt=-1;
        int mode;
        bool initialized,dropHit,stampMade,stampHit,leaving;
        public bool Busy=>mode!=0;
        public float Elapsed=>Time.time-started;
        public Vector3 Center{get;private set;}
        public float Width{get;private set;}
        public float Height{get;private set;}
        static float Quad(float t){t=Mathf.Clamp01(t);return 1-(1-t)*(1-t);}
        static float Back(float t){t=Mathf.Clamp01(t)-1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
        void Initialize()
        {
            if(initialized)return;
            resting=Root.localPosition;
            rootSprites=Root.GetComponentsInChildren<SpriteRenderer>(true);colors=new Color[rootSprites.Length];
            for(int i=0;i<colors.Length;i++)colors[i]=rootSprites[i].color;
            rootTexts=Root.GetComponentsInChildren<TMP_Text>(true);textAlphas=new float[rootTexts.Length];
            for(int i=0;i<textAlphas.Length;i++)textAlphas[i]=rootTexts[i].alpha;
            initialized=true;
        }
        public void StopAndRestore()
        {
            if(!Root)return;
            Initialize();mode=0;landedAt=-1;complete=null;sound=null;StopAllCoroutines();
            Root.localPosition=resting;Root.localScale=Vector3.one;if(CountRoot)CountRoot.localScale=Vector3.one;
            for(int i=0;i<colors.Length;i++)if(rootSprites[i])rootSprites[i].color=colors[i];
            for(int i=0;i<textAlphas.Length;i++)if(rootTexts[i])rootTexts[i].alpha=textAlphas[i];
            Lid.gameObject.SetActive(false);
            if(lidFlash){lidFlash.gameObject.SetActive(false);Destroy(lidFlash.gameObject);}lidFlash=null;
            if(effects){effects.gameObject.SetActive(false);Destroy(effects.gameObject);}effects=stamp=null;
        }
        public void PlayComplete(Action finished,Action<AudioClipType> audio)
        {
            StopAndRestore();Center=Box.bounds.center;Width=Box.bounds.size.x;Height=Box.bounds.size.y;
            effects=new GameObject("BasketCompletionEffects").transform;effects.SetParent(transform,false);
            complete=finished;sound=audio;mode=1;started=Time.time;dropHit=stampMade=stampHit=leaving=false;
            Lid.gameObject.SetActive(true);Lid.transform.localPosition=Vector3.up*.5f;Lid.color=new Color(1,1,1,0);
            ApplyComplete(0);
        }
        public void PlayNewOrder(Action finished)
        {
            StopAndRestore();Root.gameObject.SetActive(true);Root.localScale=Vector3.zero;
            complete=finished;mode=2;started=Time.time;
        }
        void Update()
        {
            if(landedAt>=0 && mode==0)
            {
                float t=Time.time-landedAt;
                Root.localScale=Vector3.one*(1+LandingPunch(t/.24f)*.1f);
                if(CountRoot)CountRoot.localScale=Vector3.one*(1+LandingPunch(t/.22f)*.5f);
                if(t>=.24f)landedAt=-1;
            }
            if(mode==0)return;
            float time=Elapsed;
            if(mode==1)ApplyComplete(time);else Root.localScale=Vector3.one*Back(time/.35f);
            if(time>=(mode==1?.92f:.35f))
            {
                var callback=complete;complete=null;mode=0;callback?.Invoke();
            }
        }
        static float LandingPunch(float t)
        {
            t=Mathf.Clamp01(t);
            return t<1f/3?Quad(t*3):Mathf.Pow(1-(t-1f/3)*1.5f,2);
        }
        public void PlayLand()
        {
            Initialize();landedAt=Time.time;Root.localScale=Vector3.one;if(CountRoot)CountRoot.localScale=Vector3.one;
        }
        void Squash(Vector3 from,Vector3 to,float t,int ease)
        {
            t=Mathf.Clamp01(t);
            float eased=ease==27?Back(t):ease==7?(t<.5f?2*t*t:1-2*(1-t)*(1-t)):Quad(t);
            var scale=Vector3.LerpUnclamped(from,to,eased);Root.localScale=scale;
            Root.localPosition=resting+Vector3.down*((1-scale.y)*Height*.5f/Mathf.Abs(transform.lossyScale.y));
        }
        void ApplyComplete(float t)
        {
            Lid.transform.localPosition=Vector3.up*(.5f*(1-Mathf.Pow(Mathf.Clamp01(t/.12f),3)));
            Lid.color=new Color(1,1,1,Quad(t/.1f));
            if(t>=.12f && !dropHit){dropHit=true;sound?.Invoke(AudioClipType.BasketComplete);StartCoroutine(Flash());}
            if(t<.12f)Squash(Vector3.one,Vector3.one,0,6);
            else if(t<.17f)Squash(Vector3.one,new Vector3(1.1f,.86f,1),(t-.12f)/.05f,6);
            else if(t<.27f)Squash(new Vector3(1.1f,.86f,1),Vector3.one,(t-.17f)/.1f,27);
            else if(t<.39f)Squash(Vector3.one,Vector3.one,0,6);
            else if(t<.44f)Squash(Vector3.one,new Vector3(1.18f,.76f,1),(t-.39f)/.05f,6);
            else if(t<.51f)Squash(new Vector3(1.18f,.76f,1),new Vector3(.92f,1.12f,1),(t-.44f)/.07f,7);
            else if(t<.6f)Squash(new Vector3(.92f,1.12f,1),Vector3.one,(t-.51f)/.09f,6);
            else Squash(Vector3.one,Vector3.one,0,6);
            if(t>=.27f && !stampMade){stampMade=true;MakeStamp();}
            if(stamp)
            {
                float p=Mathf.Clamp01((t-.27f)/.12f);p*=p;
                stamp.localScale=Vector3.one*Mathf.Lerp(2.2f,1,p);stamp.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-30,-10,p));
                foreach(var part in stampParts)part.color=new Color(1,1,1,Mathf.Clamp01(2*p));
            }
            if(t>=.39f && !stampHit)
            {
                stampHit=true;Particle("UIHitParticles",Center,Width*1.6f,214);Particle("BasketCompleteBurst",Center,Width,215);
                Twinkles(stamp.position,Height*.45f,Width*.16f);
            }
            if(t>=.68f && !leaving){leaving=true;sound?.Invoke(AudioClipType.BasketLeave);Twinkles(Center,Width*.5f,Width*.2f);}
            if(t>=.68f)
            {
                float p=Mathf.Clamp01((t-.68f)/.24f),alpha=1-p*p;
                for(int i=0;i<colors.Length;i++){var c=colors[i];rootSprites[i].color=new Color(c.r,c.g,c.b,c.a*alpha);}
                for(int i=0;i<textAlphas.Length;i++)rootTexts[i].alpha=textAlphas[i]*alpha;
                Root.localScale=Vector3.one*Mathf.Lerp(1,1.08f,Quad(p));
            }
        }
        SpriteRenderer Sprite(Transform parent,Sprite sprite,Vector3 position,float size,int order,bool additive=false)
        {
            var renderer=new GameObject(sprite.name).AddComponent<SpriteRenderer>();renderer.transform.SetParent(parent,false);
            renderer.sprite=sprite;renderer.sortingLayerID=Box.sortingLayerID;renderer.sortingOrder=order;
            renderer.transform.position=position;
            renderer.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y)/Mathf.Abs(parent.lossyScale.x));
            if(additive)renderer.sharedMaterial=AdditiveMaterial;
            return renderer;
        }
        void MakeStamp()
        {
            stamp=new GameObject("Stamp").transform;stamp.SetParent(effects,false);stamp.position=Center;
            float size=Height*.62f;
            stampParts=new[]{Sprite(stamp,StampHalf,Center,size,210),Sprite(stamp,StampHalf,Center,size,210),Sprite(stamp,StampCheck,Center,size*.55f,211)};
            stampParts[1].flipX=true;
        }
        IEnumerator Flash()
        {
            var renderer=new GameObject("LidFlash").AddComponent<SpriteRenderer>();renderer.transform.SetParent(Lid.transform,false);
            lidFlash=renderer;
            renderer.sprite=Lid.sprite;renderer.drawMode=Lid.drawMode;renderer.size=Lid.size;
            renderer.sortingLayerID=Lid.sortingLayerID;renderer.sortingOrder=24;renderer.sharedMaterial=AdditiveMaterial;
            float start=Time.time;
            while(renderer && Time.time-start<.25f)
            {float p=(Time.time-start)/.25f;renderer.color=new Color(1,1,1,.7f*(1-p*p));yield return null;}
            if(renderer)Destroy(renderer.gameObject);
        }
        void Particle(string name,Vector3 position,float size,int order)
        {
            var effect=Instantiate(Resources.Load<GameObject>("Views/"+name),effects,false);effect.name=name;
            effect.transform.position=position;effect.transform.localScale=Vector3.one*(size/Mathf.Abs(effects.lossyScale.x));
            var group=effect.GetComponent<SortingGroup>();if(!group)group=effect.AddComponent<SortingGroup>();
            group.sortingLayerID=Box.sortingLayerID;group.sortingOrder=order;
            foreach(var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {particles.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);var main=particles.main;main.stopAction=ParticleSystemStopAction.None;particles.Play(false);}
        }
        void Twinkles(Vector3 position,float radius,float size)
        {
            for(int i=0;i<4;i++)
            {
                float angle=((i+UnityEngine.Random.Range(-.35f,.35f))/4)*Mathf.PI*2;
                Vector3 point=position+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*(radius*UnityEngine.Random.Range(.4f,1));
                var star=Sprite(effects,Star,point,size*UnityEngine.Random.Range(.75f,1.25f),216,true);
                StartCoroutine(Twinkle(star,UnityEngine.Random.Range(0,.15f)));
            }
        }
        IEnumerator Twinkle(SpriteRenderer star,float delay)
        {
            Vector3 scale=star.transform.localScale;float start=Time.time+delay;star.transform.localScale=Vector3.zero;
            while(star && Time.time-start<.45f)
            {
                float t=Time.time-start;
                star.transform.localScale=scale*(t<0?0:t<.16f?Back(t/.16f):t<.25f?1:1-Mathf.Pow(Mathf.Clamp01((t-.25f)/.2f),2));
                star.transform.localRotation=Quaternion.Euler(0,0,90*Quad(t/.45f));yield return null;
            }
            if(star)Destroy(star.gameObject);
        }
        void OnDisable()=>StopAndRestore();
        void OnDestroy(){if(effects)Destroy(effects.gameObject);}
    }
}
