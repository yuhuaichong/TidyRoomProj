using System;
using TMPro;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomWinPresentation")]
public sealed class ChamberVictoryDisplay : MonoBehaviour
    {
        public bool RevealedEntry {get;private set;}
        public bool AllowResume=>RevealedEntry && PrizePassed>=.4f;
        public float WelcomePassed=>Time.time-startedEntry;
        public float PrizePassed=>RevealedEntry?Time.time-revealedOn:0;
        Transform bodyEntry,logoEntry,headingEntryEntryEntry,prize,factorTag,buttonsEntry,singleEntry;
        Vector3 prizeSize,logoSize,tagBegin,tagScene,tagSize;
        SpriteRenderer[] tagSpritesEntry;Color[] imageColors;
        TMP_Text[] tagTextsEntry;Color[] copyColors;
        SceneCaption quantity;
        Vector3 quantitySize;
        float hitOn;
        Action<bool> revealEntry;
        Action impactEntry;
        float startedEntry,revealedOn;
        int factorEntryEntry;
        int baseQuantity=20;
        int latestQuantity=-1;
        bool initializedEntry,hitEntry;
        public void Prepare(int entryEntryEntry,Action<bool> onRevealEntry,Action onImpactEntry,int prizeBase=20)
        {
            baseQuantity=prizeBase;
            factorEntryEntry=entryEntryEntry;revealEntry=onRevealEntry;impactEntry=onImpactEntry;
            bodyEntry=transform.Find("Root");logoEntry=transform.Find("Logo");headingEntryEntryEntry=bodyEntry.Find("LevelWinTitle");
            prize=bodyEntry.Find("Reward");factorTag=bodyEntry.Find("DialogMultiplierTag");buttonsEntry=bodyEntry.Find("DoubleReward");singleEntry=bodyEntry.Find("Single");
            quantity=prize.Find("Coin/Root/Text").GetComponent<SceneCaption>();
            quantitySize=quantity.transform.localScale;
            foreach(var captionEntry in headingEntryEntryEntry.GetComponentsInChildren<ChamberArchedCopy>(true))captionEntry.ArrangeConcealed();
            prizeSize=prize.localScale;logoSize=logoEntry.localScale;tagBegin=factorTag.localPosition;tagScene=factorTag.position;tagSize=factorTag.localScale;
            tagSpritesEntry=factorTag.GetComponentsInChildren<SpriteRenderer>(true);imageColors=new Color[tagSpritesEntry.Length];
            tagTextsEntry=factorTag.GetComponentsInChildren<TMP_Text>(true);copyColors=new Color[tagTextsEntry.Length];
            for(int iEntry=0;iEntry<tagSpritesEntry.Length;iEntry++)imageColors[iEntry]=tagSpritesEntry[iEntry].color;
            for(int iEntry=0;iEntry<tagTextsEntry.Length;iEntry++)copyColors[iEntry]=tagTextsEntry[iEntry].color;
            bodyEntry.gameObject.SetActive(true);headingEntryEntryEntry.gameObject.SetActive(false);prize.localScale=Vector3.zero;
            buttonsEntry.localScale=Vector3.zero;singleEntry.localScale=Vector3.zero;AssignTagAlpha(0);
            startedEntry=Time.time;initializedEntry=true;
        }
        public void SkipLogoEntry()
        {
            if(!initializedEntry || RevealedEntry || WelcomePassed<.5f)return;
            logoEntry.localScale=logoSize;RevealEntry(true);
        }
        void RevealEntry(bool controlled)
        {
            RevealedEntry=true;revealedOn=Time.time;logoEntry.gameObject.SetActive(false);headingEntryEntryEntry.gameObject.SetActive(true);
            foreach(var captionEntry in headingEntryEntryEntry.GetComponentsInChildren<ChamberArchedCopy>())captionEntry.RunCharacters();
            factorTag.gameObject.SetActive(factorEntryEntry>1);factorTag.localPosition=tagBegin;revealEntry?.Invoke(controlled);
        }
        static float OutsideQuad(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 1-(1-tEntry)*(1-tEntry);}
        static float OutsideCubic(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 1-Mathf.Pow(1-tEntry,3);}
        static float WithinCubic(float tEntry){return Mathf.Pow(Mathf.Clamp01(tEntry),3);}
        static float WithinBack(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 2.70158f*tEntry*tEntry*tEntry-1.70158f*tEntry*tEntry;}
        void AssignQuantity(int entryEntryEntry){if(latestQuantity!=entryEntryEntry){latestQuantity=entryEntryEntry;quantity.Assign(entryEntryEntry.ToString());}}
        void AssignTagAlpha(float alphaEntry)
        {
            for(int iEntry=0;iEntry<tagSpritesEntry.Length;iEntry++){var tintEntry=imageColors[iEntry];tintEntry.a*=alphaEntry;tagSpritesEntry[iEntry].color=tintEntry;}
            for(int iEntry=0;iEntry<tagTextsEntry.Length;iEntry++){var tintEntry=copyColors[iEntry];tintEntry.a*=alphaEntry;tagTextsEntry[iEntry].color=tintEntry;}
        }
        void Update()
        {
            if(!initializedEntry)return;
            if(!RevealedEntry)
            {
                float welcome=WelcomePassed;
                if(welcome>=1)logoEntry.localScale=Vector3.LerpUnclamped(logoSize,Vector3.zero,WithinBack((welcome-1)/.35f));
                if(welcome>=1.45f)RevealEntry(false);
                return;
            }
            float moment=PrizePassed;
            prize.localScale=moment<.24f?prizeSize*(1.15f*OutsideCubic(moment/.24f)):
                prizeSize*Mathf.Lerp(1.15f,1,WithinCubic((moment-.24f)/.16f));
            buttonsEntry.localScale=singleEntry.localScale=Vector3.one*OutsideQuad(moment/.4f);
            if(moment<.4f)AssignQuantity(Mathf.RoundToInt(baseQuantity*OutsideCubic(moment/.4f)));
            else if(!hitEntry)AssignQuantity(baseQuantity);
            if(factorEntryEntry<=1)return;
            float tEntry=moment-.4f;if(tEntry<0)return;
            AssignTagAlpha(OutsideQuad(tEntry/.2f));
            Vector3 sizeEntry=tagSize;
            if(tEntry<.05f)sizeEntry=Vector3.Scale(tagSize,Vector3.Lerp(Vector3.one,new Vector3(.95f,1.1f,1),OutsideQuad(tEntry/.05f)));
            else if(tEntry<.1f)sizeEntry=Vector3.Scale(tagSize,Vector3.Lerp(new Vector3(.95f,1.1f,1),new Vector3(1.1f,.95f,1),OutsideQuad((tEntry-.05f)/.05f)));
            else if(tEntry<.15f)sizeEntry=Vector3.Scale(tagSize,Vector3.Lerp(new Vector3(1.1f,.95f,1),Vector3.one,OutsideQuad((tEntry-.1f)/.05f)));
            if(tEntry>=.3f && tEntry<.65f)
            {
                float travelEntry=tEntry-.3f;
                var destinationEntryEntry=bodyEntry.TransformPoint(Vector3.zero);
                var location=Vector3.Lerp(tagScene,destinationEntryEntry,travelEntry/.35f);
                float peakEntry=tagScene.y+.5f;
                location.y=travelEntry<.175f?Mathf.Lerp(tagScene.y,peakEntry,OutsideQuad(travelEntry/.175f)):
                    Mathf.Lerp(peakEntry,destinationEntryEntry.y,Mathf.Pow(Mathf.Clamp01((travelEntry-.175f)/.175f),2));
                factorTag.position=location;
                sizeEntry=Vector3.Scale(tagSize,travelEntry<.175f?Vector3.Lerp(Vector3.one,new Vector3(.95f,1.1f,1),OutsideQuad(travelEntry/.175f)):
                    Vector3.Lerp(new Vector3(.95f,1.1f,1),Vector3.one,OutsideQuad((travelEntry-.175f)/.175f)));
            }
            factorTag.localScale=sizeEntry;
            if(tEntry>=.65f && !hitEntry){hitEntry=true;hitOn=Time.time;factorTag.gameObject.SetActive(false);AssignQuantity(baseQuantity*factorEntryEntry);impactEntry?.Invoke();}
            if(hitEntry)
            {
                float punchEntry=Time.time-hitOn;
                float reply=punchEntry<1f/6?OutsideQuad(punchEntry/(1f/6)):1-OutsideQuad((punchEntry-1f/6)/(1f/3));
                quantity.transform.localScale=quantitySize*(1+.2f*reply);
            }
        }
    }
}
