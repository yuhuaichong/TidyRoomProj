using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        [Serializable] sealed class ResponseAppearance
        {public string name;public Color face,edge,underColor;public float width,dilate,underOffsetX,underOffsetY,underDilate,underSoftness;public bool underlay;}
        [Serializable] sealed class ResponseArt {public string[] words,fireWords;public ResponseAppearance[] styles;}
        ChamberFireChain fireChainEntry;
        ChamberObjectResponseRules objectResponse;
        ResponseArt responseArt;
        int observedResponseHints,latestFireWord=-1;
        void RestoreObjectResponse()
        {
            fireChainEntry=new ChamberFireChain();objectResponse=new ChamberObjectResponseRules();
            observedResponseHints=hintsUsedEntry;latestFireWord=-1;
            responseArt??=JsonUtility.FromJson<ResponseArt>(Resources.Load<TextAsset>("FeedbackArt").text);
        }
        bool PickResponse(PlayfieldTile tile,bool pairEntry)
        {
            bool reset=highlightedEntry==null && hintsUsedEntry==observedResponseHints;
            observedResponseHints=hintsUsedEntry;
            bool fireEntry=fireChainEntry.PickEntry(Time.time,pairEntry);
            int choiceEntry=objectResponse.PickEntry(Time.time,pairEntry,reset,fireEntry,UnityEngine.Random.Range(0,objectResponse.ChoiceTotal));
            if(fireEntry)PresentFireResponse(tile.PanelEntry.transform.position);
            else if(choiceEntry>=0)PresentObjectResponse(tile.PanelEntry.transform.position,choiceEntry);
            return fireEntry || choiceEntry>=0;
        }
        ChamberResponsePanel ResponseGroup(Vector3 location,string titleEntry,float sizeEntry)
        {
            var baseEntry=new GameObject(titleEntry);baseEntry.transform.SetParent(bodyEntryEntry,false);baseEntry.transform.position=location;
            var pivotEntry=baseEntry.AddComponent<ChamberResponsePivot>();pivotEntry.sizeReference=levelView;pivotEntry.scale=sizeEntry;pivotEntry.Adapt();
            responseVisuals.Add(baseEntry);return baseEntry.AddComponent<ChamberResponsePanel>();
        }
        Vector3 LimitResponse(Vector3 spot,float halfBreadth,float halfAltitude)
        {
            float east=roomCamera.orthographicSize*roomCamera.aspect;
            spot.x=Mathf.Clamp(spot.x,roomCamera.transform.position.x-east+.08f+halfBreadth,roomCamera.transform.position.x+east-.08f-halfBreadth);
            spot.y=Mathf.Clamp(spot.y,roomCamera.transform.position.y-roomCamera.orthographicSize+.08f+halfAltitude,ResponsePlayfieldUpper()-halfAltitude-.08f);
            return spot;
        }
        float ResponsePlayfieldUpper()
        {
            foreach(var rendererEntry in hudEntry.Find("Tray/Slot0/Root").GetComponentsInChildren<SpriteRenderer>())
                if(rendererEntry.name=="Background" && rendererEntry.enabled)return rendererEntry.bounds.min.y;
            return upperEntry.position.y-2;
        }
        TMP_Text ResponseCopy(ChamberResponsePanel ownerEntry,Transform ownerEntryEntry,string wordEntry,ResponseAppearance appearanceEntryEntry,int demand,float typefaceExtent=4.6f)
        {
            var baseEntry=new GameObject("Word");baseEntry.SetActive(false);baseEntry.transform.SetParent(ownerEntryEntry,false);
            var captionEntry=baseEntry.AddComponent<SceneCaption>();captionEntry.caption=wordEntry;captionEntry.size=typefaceExtent;captionEntry.styleKey=appearanceEntryEntry.name;
            captionEntry.face=appearanceEntryEntry.face;captionEntry.edge=appearanceEntryEntry.edge;captionEntry.width=appearanceEntryEntry.width;captionEntry.dilate=appearanceEntryEntry.dilate;
            captionEntry.underlay=appearanceEntryEntry.underlay;captionEntry.underColor=appearanceEntryEntry.underColor;captionEntry.underOffsetX=appearanceEntryEntry.underOffsetX;captionEntry.underOffsetY=appearanceEntryEntry.underOffsetY;
            captionEntry.underDilate=appearanceEntryEntry.underDilate;captionEntry.underSoftness=appearanceEntryEntry.underSoftness;
            captionEntry.layerId=SortingLayer.NameToID("Background");captionEntry.order=30000+demand;
            baseEntry.SetActive(true);var copyEntry=baseEntry.GetComponent<TMP_Text>();copyEntry.ForceMeshUpdate();return copyEntry;
        }
        void UseFireSurface(ChamberResponsePanel ownerEntry,TMP_Text copyEntry,float glowEntry)
        {
            var surfaceEntryEntry=new Material(Resources.Load<Material>("Effects/OnFireText"));
            var typeface=copyEntry.font.material;
            surfaceEntryEntry.mainTexture=copyEntry.font.atlasTexture;
            foreach(string propertyEntry in new[]{"_GradientScale","_TextureWidth","_TextureHeight","_WeightNormal","_WeightBold"})
                if(typeface.HasProperty(propertyEntry))surfaceEntryEntry.SetFloat(propertyEntry,typeface.GetFloat(propertyEntry));
            surfaceEntryEntry.SetFloat("_GlowLayer",glowEntry);copyEntry.fontSharedMaterial=surfaceEntryEntry;
            copyEntry.extraPadding=true;copyEntry.UpdateMeshPadding();copyEntry.ForceMeshUpdate();
            var limits=copyEntry.textBounds;surfaceEntryEntry.SetVector("_FireBounds",new Vector4(limits.min.y,limits.max.y,0,0));
            ownerEntry.materialsEntry.Add(surfaceEntryEntry);
        }
        void PresentObjectResponse(Vector3 location,int offsetEntry)
        {
            if(offsetEntry<6)
            {
                var groupEntryEntry=ResponseGroup(location,"ItemWordFeedback",.6f);
                var copyEntry=ResponseCopy(groupEntryEntry,groupEntryEntry.transform,ChamberDirectory.CopyEntry(responseArt.words[offsetEntry],"Clean!"),responseArt.styles[UnityEngine.Random.Range(0,responseArt.styles.Length)],2);
                var extent=copyEntry.textBounds.extents*.6f;
                groupEntryEntry.transform.position=LimitResponse(location+Vector3.up*.15f,extent.x*1.3f,extent.y*1.15f+.21f);
                groupEntryEntry.CaptureColorsEntry();
                DetailFlashEntry(groupEntryEntry.transform,1.6f,new Color(1,.95f,.75f,.55f),0,.5f);
                DetailPrizeHit(groupEntryEntry.transform,2.6f,1);DetailStarsEntry(groupEntryEntry.transform,6,.6f,.5f,3,.08f,2.2f,.85f);
                Audio(SoundSampleKind.ResponseWord);
                StartCoroutine(TweenResponseWord(groupEntryEntry,copyEntry.transform));
            }
            else PresentEmojiResponse(location,offsetEntry==6);
        }
        IEnumerator TweenResponseWord(ChamberResponsePanel groupEntryEntry,Transform wordEntry)
        {
            float angleEntry=UnityEngine.Random.value<.5f?-10:10;
            for(float moment=0;groupEntryEntry && moment<1.05f;moment+=Time.deltaTime)
            {
                if(moment<.16f)wordEntry.localScale=Vector3.Lerp(Vector3.zero,new Vector3(1.3f,1.15f,1),SmoothResponseOutside(moment/.16f));
                else if(moment<.25f)wordEntry.localScale=Vector3.Lerp(new Vector3(1.3f,1.15f,1),new Vector3(.92f,1.06f,1),SmoothResponseWithinOutside((moment-.16f)/.09f));
                else wordEntry.localScale=Vector3.LerpUnclamped(new Vector3(.92f,1.06f,1),Vector3.one,ResponseBackOutside((moment-.25f)/.12f));
                float orientation=moment<.25f?Mathf.Lerp(angleEntry,-angleEntry*.3f,SmoothResponseOutside((moment-.05f)/.2f)):Mathf.LerpUnclamped(-angleEntry*.3f,0,ResponseBackOutside((moment-.25f)/.25f));
                wordEntry.localRotation=Quaternion.Euler(0,0,orientation);
                wordEntry.localPosition=Vector3.up*(.35f*SmoothResponseOutside((moment-.2f)/.85f));
                groupEntryEntry.AlphaEntry(moment<.8f?1:1-SmoothResponseOutside((moment-.8f)/.25f));yield return null;
            }
            FreeResponse(groupEntryEntry);
        }
        SpriteRenderer EmojiImage(Transform ownerEntryEntry,string titleEntry,float extent)
        {
            var imageEntry=new GameObject(titleEntry).AddComponent<SpriteRenderer>();imageEntry.transform.SetParent(ownerEntryEntry,false);
            imageEntry.sprite=Resources.Load<Sprite>("Interface/"+titleEntry);imageEntry.sortingLayerName="Background";imageEntry.sortingOrder=30003;
            var limits=imageEntry.sprite.bounds.size;imageEntry.transform.localScale=Vector3.one*(extent/Mathf.Max(limits.x,limits.y));return imageEntry;
        }
        void PresentEmojiResponse(Vector3 location,bool thumbEntry)
        {
            var groupEntryEntry=ResponseGroup(LimitResponse(location+Vector3.up*.5f,thumbEntry?.2f:.4f,.4f),thumbEntry?"ThumbsUpFeedback":"ClapFeedback",1);
            var gestureEntry=new GameObject("Gesture").transform;gestureEntry.SetParent(groupEntryEntry.transform,false);
            var imageEntry=EmojiImage(gestureEntry,thumbEntry?"thumbs_up":"clapping_hands",.4f);
            groupEntryEntry.CaptureColorsEntry();Audio(thumbEntry?SoundSampleKind.ResponseThumbsUp:SoundSampleKind.ResponseClap);
            if(!thumbEntry)EmojiDecorationsEntry(groupEntryEntry.transform,false);
            StartCoroutine(TweenEmojiResponse(groupEntryEntry,gestureEntry,thumbEntry));
        }
        IEnumerator TweenEmojiResponse(ChamberResponsePanel groupEntryEntry,Transform picture,bool thumbEntry)
        {
            bool decoratedEntry=false;int clapsEntry=0;
            float timespan=thumbEntry?1.2f:1.25f;
            for(float moment=0;groupEntryEntry && moment<timespan;moment+=Time.deltaTime)
            {
                if(thumbEntry)
                {
                    float sizeEntry=moment<.24f?Mathf.Lerp(.6f,1.15f,SmoothResponseOutside(moment/.24f)):
                        moment<.4f?Mathf.Lerp(1.15f,1,SmoothResponseWithinOutside((moment-.24f)/.16f)):Mathf.Lerp(1,.85f,SmoothResponseOutside((moment-.9f)/.3f));
                    float orientation=moment<.24f?Mathf.Lerp(-10,10,SmoothResponseOutside(moment/.24f)):
                        moment<.4f?Mathf.Lerp(10,-5,SmoothResponseWithinOutside((moment-.24f)/.16f)):Mathf.LerpUnclamped(-5,0,ResponseBackOutside((moment-.4f)/.2f));
                    float riseEntry=moment<.24f?.064f*(1-Mathf.Pow(1-Mathf.Clamp01(moment/.24f),3)):
                        moment<.4f?Mathf.Lerp(.064f,0,SmoothResponseWithinOutside((moment-.24f)/.16f)):.2f*Mathf.Pow(Mathf.Clamp01((moment-.9f)/.3f),2);
                    picture.localScale=Vector3.one*sizeEntry;picture.localRotation=Quaternion.Euler(0,0,orientation);picture.localPosition=Vector3.up*riseEntry;
                    groupEntryEntry.AlphaEntry(moment<.1f?SmoothResponseOutside(moment/.1f):1-SmoothResponseOutside((moment-.9f)/.3f));
                    if(moment>=.24f && !decoratedEntry)
                    {
                        decoratedEntry=true;var factsEntry=ResponseGroup(picture.position,"ThumbDetails",1);EmojiDecorationsEntry(factsEntry.transform,true);
                        StartCoroutine(RetireResponse(factsEntry,1.2f));
                    }
                }
                else
                {
                    float popEntry=moment<.16f?Mathf.LerpUnclamped(1,1.12f,ResponseBackOutside(moment/.16f)):Mathf.Lerp(1.12f,1,SmoothResponseOutside((moment-.16f)/.08f));
                    groupEntryEntry.transform.Find("Gesture").localScale=Vector3.one*popEntry;
                    var handsEntry=picture.GetChild(0);var initialEntryEntry=Vector3.one*(.4f/Mathf.Max(handsEntry.GetComponent<SpriteRenderer>().sprite.bounds.size.x,handsEntry.GetComponent<SpriteRenderer>().sprite.bounds.size.y));
                    for(int iEntry=0;iEntry<3;iEntry++)
                    {
                        float tEntry=moment-(.24f+iEntry*.2f);if(tEntry<0 || tEntry>=.2f)continue;
                        float compressEntry=tEntry<.06f?Mathf.Pow(tEntry/.06f,2):1-ResponseBackOutside((tEntry-.06f)/.12f);
                        handsEntry.localScale=Vector3.Scale(initialEntryEntry,new Vector3(Mathf.LerpUnclamped(1,.74f,compressEntry),Mathf.LerpUnclamped(1,1.12f,compressEntry),1));
                        float angleEntry=(iEntry%2==0?7:-7)*(tEntry<.06f?SmoothResponseOutside(tEntry/.06f):1-SmoothResponseOutside((tEntry-.06f)/.12f));
                        handsEntry.localRotation=Quaternion.Euler(0,0,angleEntry);
                    }
                    if(clapsEntry<3 && moment>=.3f+clapsEntry*.2f){DetailAudioLines(handsEntry);clapsEntry++;}
                    picture.localPosition=Vector3.up*(.2f*Mathf.Pow(Mathf.Clamp01((moment-.95f)/.3f),2));
                    groupEntryEntry.AlphaEntry(1-SmoothResponseOutside((moment-.95f)/.3f));
                }
                yield return null;
            }
            FreeResponse(groupEntryEntry);
        }
        void PresentFireResponse(Vector3 location)
        {
            int offsetEntry=ChamberObjectResponseRules.ChartChoice(UnityEngine.Random.Range(0,latestFireWord<0?3:2),latestFireWord,3);latestFireWord=offsetEntry;
            var groupEntryEntry=ResponseGroup(location,"OnFireFeedback",.6f);
            var appearanceEntryEntry=new ResponseAppearance{name="OnFireNative",face=Color.white,edge=new Color(.4f,.05f,0,1),width=.2f,dilate=.08f};
            string legend=ChamberDirectory.CopyEntry(responseArt.fireWords[offsetEntry],"On Fire!");
            var wordEntry=new GameObject("FireWord").transform;wordEntry.SetParent(groupEntryEntry.transform,false);
            var faceEntry=ResponseCopy(groupEntryEntry,wordEntry,legend,appearanceEntryEntry,6,5.4f);UseFireSurface(groupEntryEntry,faceEntry,0);
            var glowEntry=ResponseCopy(groupEntryEntry,wordEntry,legend,appearanceEntryEntry,4,5.4f);UseFireSurface(groupEntryEntry,glowEntry,1);
            var extent=faceEntry.textBounds.extents*.6f;groupEntryEntry.transform.position=LimitResponse(location+Vector3.up*.21f,extent.x*1.3f,extent.y*1.3f+.21f);
            groupEntryEntry.CaptureColorsEntry();float lifetimeEntry=DetailEmbersEntry(groupEntryEntry.transform,faceEntry.textBounds.extents.x);
            Audio(SoundSampleKind.ResponseOnFire);StartCoroutine(TweenFireResponse(groupEntryEntry,wordEntry,faceEntry.textBounds,Mathf.Max(1.3f,lifetimeEntry)));
        }
        IEnumerator RetireResponse(ChamberResponsePanel groupEntryEntry,float pauseEntry)
        {yield return new WaitForSeconds(pauseEntry);FreeResponse(groupEntryEntry);}
        IEnumerator TweenFireResponse(ChamberResponsePanel groupEntryEntry,Transform wordEntry,Bounds limits,float lifetimeEntry)
        {
            float followingFlame=.1f;bool flashedEntry=false;
            var jolt=ChamberJoltRoute.Construct(.25f,new Vector3(.06f,.04f,0),30,90);
            bool startedRiseEntry=false;float riseUsing=0;
            for(float moment=0;groupEntryEntry && moment<lifetimeEntry;moment+=Time.deltaTime)
            {
                float sizeEntry=moment<.16f?Mathf.Lerp(1.3f,.92f,Mathf.Pow(moment/.16f,2)):moment<.3f?Mathf.LerpUnclamped(.92f,1,ResponseBackOutside((moment-.16f)/.14f)):
                    moment<1.05f?1:Mathf.Lerp(1,1.15f,Mathf.Pow((moment-1.05f)/.25f,2));
                wordEntry.localScale=Vector3.one*sizeEntry;
                var location=jolt.SampleEntryEntry(moment-.16f);
                if(moment>=.3f)
                {
                    if(!startedRiseEntry){startedRiseEntry=true;riseUsing=location.y;}
                    location.y=Mathf.Lerp(riseUsing,.3f,SmoothResponseOutside(moment-.3f));
                }
                wordEntry.localPosition=location;
                if(moment>=.16f && !flashedEntry){flashedEntry=true;DetailFlashEntry(groupEntryEntry.transform,2.4f,new Color(1,.55f,.15f,.7f),3,.45f);}
                while(moment>=followingFlame && followingFlame<1.1f){DetailFlameEntry(wordEntry,limits);followingFlame+=.03f;}
                if(moment>=1.3f)wordEntry.gameObject.SetActive(false);
                groupEntryEntry.AlphaEntry(moment<.08f?SmoothResponseOutside(moment/.08f):moment<1.05f?1:1-SmoothResponseOutside((moment-1.05f)/.25f));yield return null;
            }
            FreeResponse(groupEntryEntry);
        }
        static float SmoothResponseOutside(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 1-(1-tEntry)*(1-tEntry);}
        static float SmoothResponseWithinOutside(float tEntry){tEntry=Mathf.Clamp01(tEntry);return tEntry<.5f?2*tEntry*tEntry:1-2*(1-tEntry)*(1-tEntry);}
        void FreeResponse(ChamberResponsePanel groupEntryEntry)
        {if(!groupEntryEntry)return;responseVisuals.Remove(groupEntryEntry.gameObject);Destroy(groupEntryEntry.gameObject);}
    }
}
