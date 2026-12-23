using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomBasketComplete")]
public sealed class ChamberContainerFinish : MonoBehaviour
    {
        public Transform Root,CountRoot;
        public SpriteRenderer Box,Lid;
        public Sprite StampHalf,StampCheck,Star;
        public Material AdditiveMaterial;
        Transform visuals,stampEntryEntry;
        SpriteRenderer[] baseSprites,stampPartsEntry;
        SpriteRenderer lidFlashEntry;
        TMP_Text[] baseTexts;
        Color[] colorsEntry;
        float[] copyAlphas;
        Vector3 restingEntry;
        Action finish;
        Action<SoundSampleKind> audioEntry;
        float startedEntry,landedOn=-1;
        int variantEntry;
        bool initializedEntry,dropHitEntry,stampMadeEntry,stampHitEntry,leavingEntry;
        public bool BusyEntry=>variantEntry!=0;
        public float Passed=>Time.time-startedEntry;
        public Vector3 Middle{get;private set;}
        public float Breadth{get;private set;}
        public float Altitude{get;private set;}
        static float QuadEntry(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 1-(1-tEntry)*(1-tEntry);}
        static float BackEntry(float tEntry){tEntry=Mathf.Clamp01(tEntry)-1;return 1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;}
        void Prepare()
        {
            if(initializedEntry)return;
            restingEntry=Root.localPosition;
            baseSprites=Root.GetComponentsInChildren<SpriteRenderer>(true);colorsEntry=new Color[baseSprites.Length];
            for(int iEntry=0;iEntry<colorsEntry.Length;iEntry++)colorsEntry[iEntry]=baseSprites[iEntry].color;
            baseTexts=Root.GetComponentsInChildren<TMP_Text>(true);copyAlphas=new float[baseTexts.Length];
            for(int iEntry=0;iEntry<copyAlphas.Length;iEntry++)copyAlphas[iEntry]=baseTexts[iEntry].alpha;
            initializedEntry=true;
        }
        public void HaltAndRestore()
        {
            if(!Root)return;
            Prepare();variantEntry=0;landedOn=-1;finish=null;audioEntry=null;StopAllCoroutines();
            Root.localPosition=restingEntry;Root.localScale=Vector3.one;if(CountRoot)CountRoot.localScale=Vector3.one;
            for(int iEntry=0;iEntry<colorsEntry.Length;iEntry++)if(baseSprites[iEntry])baseSprites[iEntry].color=colorsEntry[iEntry];
            for(int iEntry=0;iEntry<copyAlphas.Length;iEntry++)if(baseTexts[iEntry])baseTexts[iEntry].alpha=copyAlphas[iEntry];
            Lid.gameObject.SetActive(false);
            if(lidFlashEntry){lidFlashEntry.gameObject.SetActive(false);Destroy(lidFlashEntry.gameObject);}lidFlashEntry=null;
            if(visuals){visuals.gameObject.SetActive(false);Destroy(visuals.gameObject);}visuals=stampEntryEntry=null;
        }
        public void RunFinish(Action completedEntry,Action<SoundSampleKind> soundEntry)
        {
            HaltAndRestore();Middle=Box.bounds.center;Breadth=Box.bounds.size.x;Altitude=Box.bounds.size.y;
            visuals=new GameObject("BasketCompletionEffects").transform;visuals.SetParent(transform,false);
            finish=completedEntry;audioEntry=soundEntry;variantEntry=1;startedEntry=Time.time;dropHitEntry=stampMadeEntry=stampHitEntry=leavingEntry=false;
            Lid.gameObject.SetActive(true);Lid.transform.localPosition=Vector3.up*.5f;Lid.color=new Color(1,1,1,0);
            UseFinish(0);
        }
        public void RunNewDemand(Action completedEntry)
        {
            HaltAndRestore();Root.gameObject.SetActive(true);Root.localScale=Vector3.zero;
            finish=completedEntry;variantEntry=2;startedEntry=Time.time;
        }
        void Update()
        {
            if(landedOn>=0 && variantEntry==0)
            {
                float tEntry=Time.time-landedOn;
                Root.localScale=Vector3.one*(1+ArrivalPunch(tEntry/.24f)*.1f);
                if(CountRoot)CountRoot.localScale=Vector3.one*(1+ArrivalPunch(tEntry/.22f)*.5f);
                if(tEntry>=.24f)landedOn=-1;
            }
            if(variantEntry==0)return;
            float moment=Passed;
            if(variantEntry==1)UseFinish(moment);else Root.localScale=Vector3.one*BackEntry(moment/.35f);
            if(moment>=(variantEntry==1?.92f:.35f))
            {
                var handlerEntry=finish;finish=null;variantEntry=0;handlerEntry?.Invoke();
            }
        }
        static float ArrivalPunch(float tEntry)
        {
            tEntry=Mathf.Clamp01(tEntry);
            return tEntry<1f/3?QuadEntry(tEntry*3):Mathf.Pow(1-(tEntry-1f/3)*1.5f,2);
        }
        public void RunLand()
        {
            Prepare();landedOn=Time.time;Root.localScale=Vector3.one;if(CountRoot)CountRoot.localScale=Vector3.one;
        }
        void SquashEntry(Vector3 usingEntry,Vector3 toward,float tEntry,int smooth)
        {
            tEntry=Mathf.Clamp01(tEntry);
            float easedEntry=smooth==27?BackEntry(tEntry):smooth==7?(tEntry<.5f?2*tEntry*tEntry:1-2*(1-tEntry)*(1-tEntry)):QuadEntry(tEntry);
            var sizeEntry=Vector3.LerpUnclamped(usingEntry,toward,easedEntry);Root.localScale=sizeEntry;
            Root.localPosition=restingEntry+Vector3.down*((1-sizeEntry.y)*Altitude*.5f/Mathf.Abs(transform.lossyScale.y));
        }
        void UseFinish(float tEntry)
        {
            Lid.transform.localPosition=Vector3.up*(.5f*(1-Mathf.Pow(Mathf.Clamp01(tEntry/.12f),3)));
            Lid.color=new Color(1,1,1,QuadEntry(tEntry/.1f));
            if(tEntry>=.12f && !dropHitEntry){dropHitEntry=true;audioEntry?.Invoke(SoundSampleKind.ContainerFinish);StartCoroutine(FlashEntry());}
            if(tEntry<.12f)SquashEntry(Vector3.one,Vector3.one,0,6);
            else if(tEntry<.17f)SquashEntry(Vector3.one,new Vector3(1.1f,.86f,1),(tEntry-.12f)/.05f,6);
            else if(tEntry<.27f)SquashEntry(new Vector3(1.1f,.86f,1),Vector3.one,(tEntry-.17f)/.1f,27);
            else if(tEntry<.39f)SquashEntry(Vector3.one,Vector3.one,0,6);
            else if(tEntry<.44f)SquashEntry(Vector3.one,new Vector3(1.18f,.76f,1),(tEntry-.39f)/.05f,6);
            else if(tEntry<.51f)SquashEntry(new Vector3(1.18f,.76f,1),new Vector3(.92f,1.12f,1),(tEntry-.44f)/.07f,7);
            else if(tEntry<.6f)SquashEntry(new Vector3(.92f,1.12f,1),Vector3.one,(tEntry-.51f)/.09f,6);
            else SquashEntry(Vector3.one,Vector3.one,0,6);
            if(tEntry>=.27f && !stampMadeEntry){stampMadeEntry=true;MakeStampEntry();}
            if(stampEntryEntry)
            {
                float pEntry=Mathf.Clamp01((tEntry-.27f)/.12f);pEntry*=pEntry;
                stampEntryEntry.localScale=Vector3.one*Mathf.Lerp(2.2f,1,pEntry);stampEntryEntry.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-30,-10,pEntry));
                foreach(var partEntry in stampPartsEntry)partEntry.color=new Color(1,1,1,Mathf.Clamp01(2*pEntry));
            }
            if(tEntry>=.39f && !stampHitEntry)
            {
                stampHitEntry=true;ParticleEntry("UIHitParticles",Middle,Breadth*1.6f,214);ParticleEntry("BasketCompleteBurst",Middle,Breadth,215);
                TwinklesEntry(stampEntryEntry.position,Altitude*.45f,Breadth*.16f);
            }
            if(tEntry>=.68f && !leavingEntry){leavingEntry=true;audioEntry?.Invoke(SoundSampleKind.ContainerLeave);TwinklesEntry(Middle,Breadth*.5f,Breadth*.2f);}
            if(tEntry>=.68f)
            {
                float pEntry=Mathf.Clamp01((tEntry-.68f)/.24f),alphaEntry=1-pEntry*pEntry;
                for(int iEntry=0;iEntry<colorsEntry.Length;iEntry++){var cEntry=colorsEntry[iEntry];baseSprites[iEntry].color=new Color(cEntry.r,cEntry.g,cEntry.b,cEntry.a*alphaEntry);}
                for(int iEntry=0;iEntry<copyAlphas.Length;iEntry++)baseTexts[iEntry].alpha=copyAlphas[iEntry]*alphaEntry;
                Root.localScale=Vector3.one*Mathf.Lerp(1,1.08f,QuadEntry(pEntry));
            }
        }
        SpriteRenderer ImageEntry(Transform ownerEntryEntry,Sprite imageEntry,Vector3 location,float extent,int demand,bool additiveEntry=false)
        {
            var rendererEntry=new GameObject(imageEntry.name).AddComponent<SpriteRenderer>();rendererEntry.transform.SetParent(ownerEntryEntry,false);
            rendererEntry.sprite=imageEntry;rendererEntry.sortingLayerID=Box.sortingLayerID;rendererEntry.sortingOrder=demand;
            rendererEntry.transform.position=location;
            rendererEntry.transform.localScale=Vector3.one*(extent/Mathf.Max(imageEntry.bounds.size.x,imageEntry.bounds.size.y)/Mathf.Abs(ownerEntryEntry.lossyScale.x));
            if(additiveEntry)rendererEntry.sharedMaterial=AdditiveMaterial;
            return rendererEntry;
        }
        void MakeStampEntry()
        {
            stampEntryEntry=new GameObject("Stamp").transform;stampEntryEntry.SetParent(visuals,false);stampEntryEntry.position=Middle;
            float extent=Altitude*.62f;
            stampPartsEntry=new[]{ImageEntry(stampEntryEntry,StampHalf,Middle,extent,210),ImageEntry(stampEntryEntry,StampHalf,Middle,extent,210),ImageEntry(stampEntryEntry,StampCheck,Middle,extent*.55f,211)};
            stampPartsEntry[1].flipX=true;
        }
        IEnumerator FlashEntry()
        {
            var rendererEntry=new GameObject("LidFlash").AddComponent<SpriteRenderer>();rendererEntry.transform.SetParent(Lid.transform,false);
            lidFlashEntry=rendererEntry;
            rendererEntry.sprite=Lid.sprite;rendererEntry.drawMode=Lid.drawMode;rendererEntry.size=Lid.size;
            rendererEntry.sortingLayerID=Lid.sortingLayerID;rendererEntry.sortingOrder=24;rendererEntry.sharedMaterial=AdditiveMaterial;
            float begin=Time.time;
            while(rendererEntry && Time.time-begin<.25f)
            {float pEntry=(Time.time-begin)/.25f;rendererEntry.color=new Color(1,1,1,.7f*(1-pEntry*pEntry));yield return null;}
            if(rendererEntry)Destroy(rendererEntry.gameObject);
        }
        void ParticleEntry(string titleEntry,Vector3 location,float extent,int demand)
        {
            var effectEntry=Instantiate(Resources.Load<GameObject>("Views/"+titleEntry),visuals,false);effectEntry.name=titleEntry;
            effectEntry.transform.position=location;effectEntry.transform.localScale=Vector3.one*(extent/Mathf.Abs(visuals.lossyScale.x));
            var groupEntryEntry=effectEntry.GetComponent<SortingGroup>();if(!groupEntryEntry)groupEntryEntry=effectEntry.AddComponent<SortingGroup>();
            groupEntryEntry.sortingLayerID=Box.sortingLayerID;groupEntryEntry.sortingOrder=demand;
            foreach(var particlesEntry in effectEntry.GetComponentsInChildren<ParticleSystem>(true))
            {particlesEntry.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);var mainEntry=particlesEntry.main;mainEntry.stopAction=ParticleSystemStopAction.None;particlesEntry.Play(false);}
        }
        void TwinklesEntry(Vector3 location,float radiusEntry,float extent)
        {
            for(int iEntry=0;iEntry<4;iEntry++)
            {
                float angleEntry=((iEntry+UnityEngine.Random.Range(-.35f,.35f))/4)*Mathf.PI*2;
                Vector3 spot=location+new Vector3(Mathf.Cos(angleEntry),Mathf.Sin(angleEntry),0)*(radiusEntry*UnityEngine.Random.Range(.4f,1));
                var starEntry=ImageEntry(visuals,Star,spot,extent*UnityEngine.Random.Range(.75f,1.25f),216,true);
                StartCoroutine(TwinkleEntry(starEntry,UnityEngine.Random.Range(0,.15f)));
            }
        }
        IEnumerator TwinkleEntry(SpriteRenderer starEntry,float pauseEntry)
        {
            Vector3 sizeEntry=starEntry.transform.localScale;float begin=Time.time+pauseEntry;starEntry.transform.localScale=Vector3.zero;
            while(starEntry && Time.time-begin<.45f)
            {
                float tEntry=Time.time-begin;
                starEntry.transform.localScale=sizeEntry*(tEntry<0?0:tEntry<.16f?BackEntry(tEntry/.16f):tEntry<.25f?1:1-Mathf.Pow(Mathf.Clamp01((tEntry-.25f)/.2f),2));
                starEntry.transform.localRotation=Quaternion.Euler(0,0,90*QuadEntry(tEntry/.45f));yield return null;
            }
            if(starEntry)Destroy(starEntry.gameObject);
        }
        void OnDisable()=>HaltAndRestore();
        void OnDestroy(){if(visuals)Destroy(visuals.gameObject);}
    }
}
