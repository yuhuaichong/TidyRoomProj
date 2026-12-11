using System.Collections;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomTimerView : MonoBehaviour
    {
        public GameObject fillGroup,freezeFillGroup,warningGroup;
        public SpriteRenderer freezeTimerFrame,freezeTimerBackground,warningVignetteSpriteRenderer;
        public SpriteRenderer[] warningSpriteRenderers;
        public WorldLabel minuteText,secondsText;
        public Gradient timerShadowGradient,timerGradient,freezeTimerGradient;
        public SpriteRenderer newTimerShaderSpriteRenderer,newTimerFreezeShaderSpriteRenderer;
        Material fillMaterial,freezeMaterial,vignetteMaterial;
        float current,maximum;
        bool allowThirty,allowTwenty;
        Coroutine refill;
        public float Maximum=>maximum;
        public float CurrentRatio=>fillMaterial?fillMaterial.GetFloat("_Progress"):0;
        public bool IsRefilling=>refill!=null;
        public float WarningAlpha {get;private set;}
        void EnsureMaterials()
        {
            if(!fillMaterial && newTimerShaderSpriteRenderer)fillMaterial=newTimerShaderSpriteRenderer.material;
            if(!freezeMaterial && newTimerFreezeShaderSpriteRenderer)freezeMaterial=newTimerFreezeShaderSpriteRenderer.material;
            if(!vignetteMaterial && warningVignetteSpriteRenderer)
            {
                vignetteMaterial=warningVignetteSpriteRenderer.material;
                vignetteMaterial.SetFloat("_EdgeThickness",.05f);
                vignetteMaterial.SetFloat("_EdgeSmoothness",1.75f);
                vignetteMaterial.SetFloat("_CornerRadius",.15f);
            }
        }
        public void Initialize(float maxTime,float remaining)
        {
            EnsureMaterials();
            if(refill!=null){StopCoroutine(refill);refill=null;}
            maximum=Mathf.Max(maxTime,remaining);current=remaining;
            allowThirty=remaining>30;allowTwenty=remaining>20;
            if(freezeFillGroup)freezeFillGroup.SetActive(false);
            if(freezeTimerFrame)freezeTimerFrame.gameObject.SetActive(false);
            if(freezeTimerBackground)freezeTimerBackground.gameObject.SetActive(false);
            Tick(remaining);
        }
        public void SetViewport(float width,float height)
        {
            EnsureMaterials();
            if(!warningVignetteSpriteRenderer || height<=0)return;
            warningVignetteSpriteRenderer.transform.localScale=new Vector3(width,height,1);
            vignetteMaterial.SetFloat("_AspectRatio",width/height);
        }
        public void Tick(float remaining)
        {
            EnsureMaterials();current=Mathf.Max(0,remaining);maximum=Mathf.Max(maximum,current);
            WarningAlpha=WarningAt(current,allowThirty,allowTwenty);
            if(warningGroup)warningGroup.SetActive(true);
            if(warningSpriteRenderers!=null)foreach(var renderer in warningSpriteRenderers)SetAlpha(renderer,WarningAlpha);
            if(warningVignetteSpriteRenderer)
            {warningVignetteSpriteRenderer.gameObject.SetActive(true);SetAlpha(warningVignetteSpriteRenderer,WarningAlpha);}
            if(refill==null){SetText(current);SetFill(maximum>0?current/maximum:0);}
        }
        public static float WarningAt(float time,bool thirty,bool twenty)
        {
            float threshold;
            if(time>29){if(time>30 || !thirty)return 0;threshold=30;}
            else if(time>19){if(time>20 || !twenty)return 0;threshold=20;}
            else {if(time>10)return 0;threshold=10;}
            return Mathf.Clamp01(.5f-.5f*Mathf.Cos((threshold-time)*2*Mathf.PI));
        }
        static void SetAlpha(SpriteRenderer renderer,float alpha)
        {if(renderer){var color=renderer.color;color.a=alpha;renderer.color=color;}}
        void SetText(float remaining)
        {
            int integer=Mathf.Max(0,(int)remaining);
            string minutes=(integer/60).ToString(),seconds=(integer%60).ToString("D2");
            if(minuteText && minuteText.caption!=minutes)minuteText.Set(minutes);
            if(secondsText && secondsText.caption!=seconds)secondsText.Set(seconds);
        }
        void SetFill(float ratio)
        {
            if(!fillMaterial)return;
            fillMaterial.SetFloat("_Progress",ratio);fillMaterial.SetColor("_FillColor",timerGradient.Evaluate(ratio));
        }
        public void AddTime(float remaining)
        {
            float old=current,oldMaximum=maximum;
            current=remaining;maximum=Mathf.Max(maximum,remaining);allowThirty=remaining>30;allowTwenty=remaining>20;
            if(refill!=null)StopCoroutine(refill);
            if(!isActiveAndEnabled){refill=null;Tick(remaining);return;}
            refill=StartCoroutine(Refill(old,oldMaximum));
        }
        IEnumerator Refill(float old,float oldMaximum)
        {
            float ratio=oldMaximum>0?old/oldMaximum:0;
            SetFill(ratio);
            for(float elapsed=0;elapsed<.4f;)
            {
                yield return null;elapsed+=Time.deltaTime;
                float progress=Mathf.Clamp01(1-Mathf.Pow(1-elapsed/.4f,2));
                SetText(Mathf.Lerp(old,current,progress));
                SetFill(Mathf.Lerp(ratio,maximum>0?current/maximum:0,progress));
            }
            refill=null;SetText(current);SetFill(maximum>0?current/maximum:0);
        }
        void OnDisable()
        {if(refill!=null){StopCoroutine(refill);refill=null;}}
        void OnDestroy()
        {
            if(fillMaterial)Destroy(fillMaterial);
            if(freezeMaterial)Destroy(freezeMaterial);
            if(vignetteMaterial)Destroy(vignetteMaterial);
        }
    }
}
