using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        [Serializable] sealed class FeedbackStyle
        {public string name;public Color face,edge,underColor;public float width,dilate,underOffsetX,underOffsetY,underDilate,underSoftness;public bool underlay;}
        [Serializable] sealed class FeedbackArt {public string[] words,fireWords;public FeedbackStyle[] styles;}
        RoomFireChain fireChain;
        RoomItemFeedbackPolicy itemFeedback;
        FeedbackArt feedbackArt;
        int observedFeedbackHints,lastFireWord=-1;
        void ResetItemFeedback()
        {
            fireChain=new RoomFireChain();itemFeedback=new RoomItemFeedbackPolicy();
            observedFeedbackHints=hintsUsed;lastFireWord=-1;
            feedbackArt??=JsonUtility.FromJson<FeedbackArt>(Resources.Load<TextAsset>("FeedbackArt").text);
        }
        bool PickFeedback(BoardPiece piece,bool match)
        {
            bool clear=highlighted==null && hintsUsed==observedFeedbackHints;
            observedFeedbackHints=hintsUsed;
            bool fire=fireChain.Pick(Time.time,match);
            int choice=itemFeedback.Pick(Time.time,match,clear,fire,UnityEngine.Random.Range(0,itemFeedback.ChoiceCount));
            if(fire)ShowFireFeedback(piece.View.transform.position);
            else if(choice>=0)ShowItemFeedback(piece.View.transform.position,choice);
            return fire || choice>=0;
        }
        RoomFeedbackView FeedbackGroup(Vector3 position,string name,float scale)
        {
            var root=new GameObject(name);root.transform.SetParent(content,false);root.transform.position=position;
            var anchor=root.AddComponent<RoomFeedbackAnchor>();anchor.sizeReference=levelView;anchor.scale=scale;anchor.Fit();
            feedbackEffects.Add(root);return root.AddComponent<RoomFeedbackView>();
        }
        Vector3 ClampFeedback(Vector3 point,float halfWidth,float halfHeight)
        {
            float right=roomCamera.orthographicSize*roomCamera.aspect;
            point.x=Mathf.Clamp(point.x,roomCamera.transform.position.x-right+.08f+halfWidth,roomCamera.transform.position.x+right-.08f-halfWidth);
            point.y=Mathf.Clamp(point.y,roomCamera.transform.position.y-roomCamera.orthographicSize+.08f+halfHeight,FeedbackBoardTop()-halfHeight-.08f);
            return point;
        }
        float FeedbackBoardTop()
        {
            foreach(var renderer in hud.Find("Tray/Slot0/Root").GetComponentsInChildren<SpriteRenderer>())
                if(renderer.name=="Background" && renderer.enabled)return renderer.bounds.min.y;
            return top.position.y-2;
        }
        TMP_Text FeedbackText(RoomFeedbackView owner,Transform parent,string word,FeedbackStyle style,int order,float fontSize=4.6f)
        {
            var root=new GameObject("Word");root.SetActive(false);root.transform.SetParent(parent,false);
            var label=root.AddComponent<WorldLabel>();label.caption=word;label.size=fontSize;label.styleKey=style.name;
            label.face=style.face;label.edge=style.edge;label.width=style.width;label.dilate=style.dilate;
            label.underlay=style.underlay;label.underColor=style.underColor;label.underOffsetX=style.underOffsetX;label.underOffsetY=style.underOffsetY;
            label.underDilate=style.underDilate;label.underSoftness=style.underSoftness;
            label.layerId=SortingLayer.NameToID("Background");label.order=30000+order;
            root.SetActive(true);var text=root.GetComponent<TMP_Text>();text.ForceMeshUpdate();return text;
        }
        void ApplyFireMaterial(RoomFeedbackView owner,TMP_Text text,float glow)
        {
            var material=new Material(Resources.Load<Material>("Effects/OnFireText"));
            var font=text.font.material;
            material.mainTexture=text.font.atlasTexture;
            foreach(string property in new[]{"_GradientScale","_TextureWidth","_TextureHeight","_WeightNormal","_WeightBold"})
                if(font.HasProperty(property))material.SetFloat(property,font.GetFloat(property));
            material.SetFloat("_GlowLayer",glow);text.fontSharedMaterial=material;
            text.extraPadding=true;text.UpdateMeshPadding();text.ForceMeshUpdate();
            var bounds=text.textBounds;material.SetVector("_FireBounds",new Vector4(bounds.min.y,bounds.max.y,0,0));
            owner.materials.Add(material);
        }
        void ShowItemFeedback(Vector3 position,int index)
        {
            if(index<6)
            {
                var group=FeedbackGroup(position,"ItemWordFeedback",.6f);
                var text=FeedbackText(group,group.transform,RoomCatalog.Text(feedbackArt.words[index],"Clean!"),feedbackArt.styles[UnityEngine.Random.Range(0,feedbackArt.styles.Length)],2);
                var size=text.textBounds.extents*.6f;
                group.transform.position=ClampFeedback(position+Vector3.up*.15f,size.x*1.3f,size.y*1.15f+.21f);
                group.CaptureColors();
                DetailFlash(group.transform,1.6f,new Color(1,.95f,.75f,.55f),0,.5f);
                DetailRewardHit(group.transform,2.6f,1);DetailStars(group.transform,6,.6f,.5f,3,.08f,2.2f,.85f);
                Sound(AudioClipType.FeedbackWord);
                StartCoroutine(AnimateFeedbackWord(group,text.transform));
            }
            else ShowEmojiFeedback(position,index==6);
        }
        IEnumerator AnimateFeedbackWord(RoomFeedbackView group,Transform word)
        {
            float angle=UnityEngine.Random.value<.5f?-10:10;
            for(float time=0;group && time<1.05f;time+=Time.deltaTime)
            {
                if(time<.16f)word.localScale=Vector3.Lerp(Vector3.zero,new Vector3(1.3f,1.15f,1),EaseFeedbackOut(time/.16f));
                else if(time<.25f)word.localScale=Vector3.Lerp(new Vector3(1.3f,1.15f,1),new Vector3(.92f,1.06f,1),EaseFeedbackInOut((time-.16f)/.09f));
                else word.localScale=Vector3.LerpUnclamped(new Vector3(.92f,1.06f,1),Vector3.one,FeedbackBackOut((time-.25f)/.12f));
                float rotation=time<.25f?Mathf.Lerp(angle,-angle*.3f,EaseFeedbackOut((time-.05f)/.2f)):Mathf.LerpUnclamped(-angle*.3f,0,FeedbackBackOut((time-.25f)/.25f));
                word.localRotation=Quaternion.Euler(0,0,rotation);
                word.localPosition=Vector3.up*(.35f*EaseFeedbackOut((time-.2f)/.85f));
                group.Alpha(time<.8f?1:1-EaseFeedbackOut((time-.8f)/.25f));yield return null;
            }
            ReleaseFeedback(group);
        }
        SpriteRenderer EmojiSprite(Transform parent,string name,float size)
        {
            var sprite=new GameObject(name).AddComponent<SpriteRenderer>();sprite.transform.SetParent(parent,false);
            sprite.sprite=Resources.Load<Sprite>("Interface/"+name);sprite.sortingLayerName="Background";sprite.sortingOrder=30003;
            var bounds=sprite.sprite.bounds.size;sprite.transform.localScale=Vector3.one*(size/Mathf.Max(bounds.x,bounds.y));return sprite;
        }
        void ShowEmojiFeedback(Vector3 position,bool thumb)
        {
            var group=FeedbackGroup(ClampFeedback(position+Vector3.up*.5f,thumb?.2f:.4f,.4f),thumb?"ThumbsUpFeedback":"ClapFeedback",1);
            var gesture=new GameObject("Gesture").transform;gesture.SetParent(group.transform,false);
            var sprite=EmojiSprite(gesture,thumb?"thumbs_up":"clapping_hands",.4f);
            group.CaptureColors();Sound(thumb?AudioClipType.FeedbackThumbsUp:AudioClipType.FeedbackClap);
            if(!thumb)EmojiDecorations(group.transform,false);
            StartCoroutine(AnimateEmojiFeedback(group,gesture,thumb));
        }
        IEnumerator AnimateEmojiFeedback(RoomFeedbackView group,Transform image,bool thumb)
        {
            bool decorated=false;int claps=0;
            float duration=thumb?1.2f:1.25f;
            for(float time=0;group && time<duration;time+=Time.deltaTime)
            {
                if(thumb)
                {
                    float scale=time<.24f?Mathf.Lerp(.6f,1.15f,EaseFeedbackOut(time/.24f)):
                        time<.4f?Mathf.Lerp(1.15f,1,EaseFeedbackInOut((time-.24f)/.16f)):Mathf.Lerp(1,.85f,EaseFeedbackOut((time-.9f)/.3f));
                    float rotation=time<.24f?Mathf.Lerp(-10,10,EaseFeedbackOut(time/.24f)):
                        time<.4f?Mathf.Lerp(10,-5,EaseFeedbackInOut((time-.24f)/.16f)):Mathf.LerpUnclamped(-5,0,FeedbackBackOut((time-.4f)/.2f));
                    float rise=time<.24f?.064f*(1-Mathf.Pow(1-Mathf.Clamp01(time/.24f),3)):
                        time<.4f?Mathf.Lerp(.064f,0,EaseFeedbackInOut((time-.24f)/.16f)):.2f*Mathf.Pow(Mathf.Clamp01((time-.9f)/.3f),2);
                    image.localScale=Vector3.one*scale;image.localRotation=Quaternion.Euler(0,0,rotation);image.localPosition=Vector3.up*rise;
                    group.Alpha(time<.1f?EaseFeedbackOut(time/.1f):1-EaseFeedbackOut((time-.9f)/.3f));
                    if(time>=.24f && !decorated)
                    {
                        decorated=true;var details=FeedbackGroup(image.position,"ThumbDetails",1);EmojiDecorations(details.transform,true);
                        StartCoroutine(RetireFeedback(details,1.2f));
                    }
                }
                else
                {
                    float pop=time<.16f?Mathf.LerpUnclamped(1,1.12f,FeedbackBackOut(time/.16f)):Mathf.Lerp(1.12f,1,EaseFeedbackOut((time-.16f)/.08f));
                    group.transform.Find("Gesture").localScale=Vector3.one*pop;
                    var hands=image.GetChild(0);var original=Vector3.one*(.4f/Mathf.Max(hands.GetComponent<SpriteRenderer>().sprite.bounds.size.x,hands.GetComponent<SpriteRenderer>().sprite.bounds.size.y));
                    for(int i=0;i<3;i++)
                    {
                        float t=time-(.24f+i*.2f);if(t<0 || t>=.2f)continue;
                        float compress=t<.06f?Mathf.Pow(t/.06f,2):1-FeedbackBackOut((t-.06f)/.12f);
                        hands.localScale=Vector3.Scale(original,new Vector3(Mathf.LerpUnclamped(1,.74f,compress),Mathf.LerpUnclamped(1,1.12f,compress),1));
                        float angle=(i%2==0?7:-7)*(t<.06f?EaseFeedbackOut(t/.06f):1-EaseFeedbackOut((t-.06f)/.12f));
                        hands.localRotation=Quaternion.Euler(0,0,angle);
                    }
                    if(claps<3 && time>=.3f+claps*.2f){DetailSoundLines(hands);claps++;}
                    image.localPosition=Vector3.up*(.2f*Mathf.Pow(Mathf.Clamp01((time-.95f)/.3f),2));
                    group.Alpha(1-EaseFeedbackOut((time-.95f)/.3f));
                }
                yield return null;
            }
            ReleaseFeedback(group);
        }
        void ShowFireFeedback(Vector3 position)
        {
            int index=RoomItemFeedbackPolicy.MapChoice(UnityEngine.Random.Range(0,lastFireWord<0?3:2),lastFireWord,3);lastFireWord=index;
            var group=FeedbackGroup(position,"OnFireFeedback",.6f);
            var style=new FeedbackStyle{name="OnFireNative",face=Color.white,edge=new Color(.4f,.05f,0,1),width=.2f,dilate=.08f};
            string caption=RoomCatalog.Text(feedbackArt.fireWords[index],"On Fire!");
            var word=new GameObject("FireWord").transform;word.SetParent(group.transform,false);
            var face=FeedbackText(group,word,caption,style,6,5.4f);ApplyFireMaterial(group,face,0);
            var glow=FeedbackText(group,word,caption,style,4,5.4f);ApplyFireMaterial(group,glow,1);
            var size=face.textBounds.extents*.6f;group.transform.position=ClampFeedback(position+Vector3.up*.21f,size.x*1.3f,size.y*1.3f+.21f);
            group.CaptureColors();float lifetime=DetailEmbers(group.transform,face.textBounds.extents.x);
            Sound(AudioClipType.FeedbackOnFire);StartCoroutine(AnimateFireFeedback(group,word,face.textBounds,Mathf.Max(1.3f,lifetime)));
        }
        IEnumerator RetireFeedback(RoomFeedbackView group,float delay)
        {yield return new WaitForSeconds(delay);ReleaseFeedback(group);}
        IEnumerator AnimateFireFeedback(RoomFeedbackView group,Transform word,Bounds bounds,float lifetime)
        {
            float nextFlame=.1f;bool flashed=false;
            var shake=RoomShakePath.Create(.25f,new Vector3(.06f,.04f,0),30,90);
            bool startedRise=false;float riseFrom=0;
            for(float time=0;group && time<lifetime;time+=Time.deltaTime)
            {
                float scale=time<.16f?Mathf.Lerp(1.3f,.92f,Mathf.Pow(time/.16f,2)):time<.3f?Mathf.LerpUnclamped(.92f,1,FeedbackBackOut((time-.16f)/.14f)):
                    time<1.05f?1:Mathf.Lerp(1,1.15f,Mathf.Pow((time-1.05f)/.25f,2));
                word.localScale=Vector3.one*scale;
                var position=shake.Sample(time-.16f);
                if(time>=.3f)
                {
                    if(!startedRise){startedRise=true;riseFrom=position.y;}
                    position.y=Mathf.Lerp(riseFrom,.3f,EaseFeedbackOut(time-.3f));
                }
                word.localPosition=position;
                if(time>=.16f && !flashed){flashed=true;DetailFlash(group.transform,2.4f,new Color(1,.55f,.15f,.7f),3,.45f);}
                while(time>=nextFlame && nextFlame<1.1f){DetailFlame(word,bounds);nextFlame+=.03f;}
                if(time>=1.3f)word.gameObject.SetActive(false);
                group.Alpha(time<.08f?EaseFeedbackOut(time/.08f):time<1.05f?1:1-EaseFeedbackOut((time-1.05f)/.25f));yield return null;
            }
            ReleaseFeedback(group);
        }
        static float EaseFeedbackOut(float t){t=Mathf.Clamp01(t);return 1-(1-t)*(1-t);}
        static float EaseFeedbackInOut(float t){t=Mathf.Clamp01(t);return t<.5f?2*t*t:1-2*(1-t)*(1-t);}
        void ReleaseFeedback(RoomFeedbackView group)
        {if(!group)return;feedbackEffects.Remove(group.gameObject);Destroy(group.gameObject);}
    }
}
