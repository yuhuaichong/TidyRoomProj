using System;
using TMPro;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomWinPresentation : MonoBehaviour
    {
        public bool Revealed {get;private set;}
        public bool CanContinue=>Revealed && RewardElapsed>=.4f;
        public float IntroElapsed=>Time.time-started;
        public float RewardElapsed=>Revealed?Time.time-revealedAt:0;
        Transform body,logo,title,reward,multiplierTag,buttons,single;
        Vector3 rewardScale,logoScale,tagStart,tagWorld,tagScale;
        SpriteRenderer[] tagSprites;Color[] spriteColors;
        TMP_Text[] tagTexts;Color[] textColors;
        WorldLabel amount;
        Vector3 amountScale;
        float hitAt;
        Action<bool> reveal;
        Action impact;
        float started,revealedAt;
        int multiplier;
        int baseAmount=20;
        int lastAmount=-1;
        bool initialized,hit;
        public void Initialize(int value,Action<bool> onReveal,Action onImpact,int rewardBase=20)
        {
            baseAmount=rewardBase;
            multiplier=value;reveal=onReveal;impact=onImpact;
            body=transform.Find("Root");logo=transform.Find("Logo");title=body.Find("LevelWinTitle");
            reward=body.Find("Reward");multiplierTag=body.Find("DialogMultiplierTag");buttons=body.Find("DoubleReward");single=body.Find("Single");
            amount=reward.Find("Coin/Root/Text").GetComponent<WorldLabel>();
            amountScale=amount.transform.localScale;
            foreach(var label in title.GetComponentsInChildren<RoomCurvedText>(true))label.PrepareHidden();
            rewardScale=reward.localScale;logoScale=logo.localScale;tagStart=multiplierTag.localPosition;tagWorld=multiplierTag.position;tagScale=multiplierTag.localScale;
            tagSprites=multiplierTag.GetComponentsInChildren<SpriteRenderer>(true);spriteColors=new Color[tagSprites.Length];
            tagTexts=multiplierTag.GetComponentsInChildren<TMP_Text>(true);textColors=new Color[tagTexts.Length];
            for(int i=0;i<tagSprites.Length;i++)spriteColors[i]=tagSprites[i].color;
            for(int i=0;i<tagTexts.Length;i++)textColors[i]=tagTexts[i].color;
            body.gameObject.SetActive(true);title.gameObject.SetActive(false);reward.localScale=Vector3.zero;
            buttons.localScale=Vector3.zero;single.localScale=Vector3.zero;SetTagAlpha(0);
            started=Time.time;initialized=true;
        }
        public void SkipLogo()
        {
            if(!initialized || Revealed || IntroElapsed<.5f)return;
            logo.localScale=logoScale;Reveal(true);
        }
        void Reveal(bool manual)
        {
            Revealed=true;revealedAt=Time.time;logo.gameObject.SetActive(false);title.gameObject.SetActive(true);
            foreach(var label in title.GetComponentsInChildren<RoomCurvedText>())label.PlayCharacters();
            multiplierTag.gameObject.SetActive(multiplier>1);multiplierTag.localPosition=tagStart;reveal?.Invoke(manual);
        }
        static float OutQuad(float t){t=Mathf.Clamp01(t);return 1-(1-t)*(1-t);}
        static float OutCubic(float t){t=Mathf.Clamp01(t);return 1-Mathf.Pow(1-t,3);}
        static float InCubic(float t){return Mathf.Pow(Mathf.Clamp01(t),3);}
        static float InBack(float t){t=Mathf.Clamp01(t);return 2.70158f*t*t*t-1.70158f*t*t;}
        void SetAmount(int value){if(lastAmount!=value){lastAmount=value;amount.Set(value.ToString());}}
        void SetTagAlpha(float alpha)
        {
            for(int i=0;i<tagSprites.Length;i++){var color=spriteColors[i];color.a*=alpha;tagSprites[i].color=color;}
            for(int i=0;i<tagTexts.Length;i++){var color=textColors[i];color.a*=alpha;tagTexts[i].color=color;}
        }
        void Update()
        {
            if(!initialized)return;
            if(!Revealed)
            {
                float intro=IntroElapsed;
                if(intro>=1)logo.localScale=Vector3.LerpUnclamped(logoScale,Vector3.zero,InBack((intro-1)/.35f));
                if(intro>=1.45f)Reveal(false);
                return;
            }
            float time=RewardElapsed;
            reward.localScale=time<.24f?rewardScale*(1.15f*OutCubic(time/.24f)):
                rewardScale*Mathf.Lerp(1.15f,1,InCubic((time-.24f)/.16f));
            buttons.localScale=single.localScale=Vector3.one*OutQuad(time/.4f);
            if(time<.4f)SetAmount(Mathf.RoundToInt(baseAmount*OutCubic(time/.4f)));
            else if(!hit)SetAmount(baseAmount);
            if(multiplier<=1)return;
            float t=time-.4f;if(t<0)return;
            SetTagAlpha(OutQuad(t/.2f));
            Vector3 scale=tagScale;
            if(t<.05f)scale=Vector3.Scale(tagScale,Vector3.Lerp(Vector3.one,new Vector3(.95f,1.1f,1),OutQuad(t/.05f)));
            else if(t<.1f)scale=Vector3.Scale(tagScale,Vector3.Lerp(new Vector3(.95f,1.1f,1),new Vector3(1.1f,.95f,1),OutQuad((t-.05f)/.05f)));
            else if(t<.15f)scale=Vector3.Scale(tagScale,Vector3.Lerp(new Vector3(1.1f,.95f,1),Vector3.one,OutQuad((t-.1f)/.05f)));
            if(t>=.3f && t<.65f)
            {
                float travel=t-.3f;
                var target=body.TransformPoint(Vector3.zero);
                var position=Vector3.Lerp(tagWorld,target,travel/.35f);
                float peak=tagWorld.y+.5f;
                position.y=travel<.175f?Mathf.Lerp(tagWorld.y,peak,OutQuad(travel/.175f)):
                    Mathf.Lerp(peak,target.y,Mathf.Pow(Mathf.Clamp01((travel-.175f)/.175f),2));
                multiplierTag.position=position;
                scale=Vector3.Scale(tagScale,travel<.175f?Vector3.Lerp(Vector3.one,new Vector3(.95f,1.1f,1),OutQuad(travel/.175f)):
                    Vector3.Lerp(new Vector3(.95f,1.1f,1),Vector3.one,OutQuad((travel-.175f)/.175f)));
            }
            multiplierTag.localScale=scale;
            if(t>=.65f && !hit){hit=true;hitAt=Time.time;multiplierTag.gameObject.SetActive(false);SetAmount(baseAmount*multiplier);impact?.Invoke();}
            if(hit)
            {
                float punch=Time.time-hitAt;
                float response=punch<1f/6?OutQuad(punch/(1f/6)):1-OutQuad((punch-1f/6)/(1f/3));
                amount.transform.localScale=amountScale*(1+.2f*response);
            }
        }
    }
}
