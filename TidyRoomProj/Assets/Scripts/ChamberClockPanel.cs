using System.Collections;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomTimerView")]
public sealed class ChamberClockPanel : MonoBehaviour
    {
        public GameObject fillGroup,freezeFillGroup,warningGroup;
        public SpriteRenderer freezeTimerFrame,freezeTimerBackground,warningVignetteSpriteRenderer;
        public SpriteRenderer[] warningSpriteRenderers;
        public SceneCaption minuteText,secondsText;
        public Gradient timerShadowGradient,timerGradient,freezeTimerGradient;
        public SpriteRenderer newTimerShaderSpriteRenderer,newTimerFreezeShaderSpriteRenderer;
        Material fillSurface,freezeSurface,vignetteSurface;
        float presentEntry,upperLimit;
        bool allowThirtyEntry,allowTwentyEntry;
        Coroutine refillEntry;
        public float UpperLimit=>upperLimit;
        public float PresentRatio=>fillSurface?fillSurface.GetFloat("_Progress"):0;
        public bool CheckRefilling=>refillEntry!=null;
        public float WarningAlphaEntry {get;private set;}
        void GuaranteeMaterials()
        {
            if(!fillSurface && newTimerShaderSpriteRenderer)fillSurface=newTimerShaderSpriteRenderer.material;
            if(!freezeSurface && newTimerFreezeShaderSpriteRenderer)freezeSurface=newTimerFreezeShaderSpriteRenderer.material;
            if(!vignetteSurface && warningVignetteSpriteRenderer)
            {
                vignetteSurface=warningVignetteSpriteRenderer.material;
                vignetteSurface.SetFloat("_EdgeThickness",.05f);
                vignetteSurface.SetFloat("_EdgeSmoothness",1.75f);
                vignetteSurface.SetFloat("_CornerRadius",.15f);
            }
        }
        public void Prepare(float maximumMoment,float leftEntry)
        {
            GuaranteeMaterials();
            if(refillEntry!=null){StopCoroutine(refillEntry);refillEntry=null;}
            upperLimit=Mathf.Max(maximumMoment,leftEntry);presentEntry=leftEntry;
            allowThirtyEntry=leftEntry>30;allowTwentyEntry=leftEntry>20;
            if(freezeFillGroup)freezeFillGroup.SetActive(false);
            if(freezeTimerFrame)freezeTimerFrame.gameObject.SetActive(false);
            if(freezeTimerBackground)freezeTimerBackground.gameObject.SetActive(false);
            Pulse(leftEntry);
        }
        public void AssignFrame(float breadth,float altitude)
        {
            GuaranteeMaterials();
            if(!warningVignetteSpriteRenderer || altitude<=0)return;
            warningVignetteSpriteRenderer.transform.localScale=new Vector3(breadth,altitude,1);
            vignetteSurface.SetFloat("_AspectRatio",breadth/altitude);
        }
        public void Pulse(float leftEntry)
        {
            GuaranteeMaterials();presentEntry=Mathf.Max(0,leftEntry);upperLimit=Mathf.Max(upperLimit,presentEntry);
            WarningAlphaEntry=WarningOn(presentEntry,allowThirtyEntry,allowTwentyEntry);
            if(warningGroup)warningGroup.SetActive(true);
            if(warningSpriteRenderers!=null)foreach(var rendererEntry in warningSpriteRenderers)AssignAlpha(rendererEntry,WarningAlphaEntry);
            if(warningVignetteSpriteRenderer)
            {warningVignetteSpriteRenderer.gameObject.SetActive(true);AssignAlpha(warningVignetteSpriteRenderer,WarningAlphaEntry);}
            if(refillEntry==null){AssignCopy(presentEntry);AssignFill(upperLimit>0?presentEntry/upperLimit:0);}
        }
        public static float WarningOn(float moment,bool thirtyEntry,bool twentyEntry)
        {
            float boundaryEntryEntry;
            if(moment>29){if(moment>30 || !thirtyEntry)return 0;boundaryEntryEntry=30;}
            else if(moment>19){if(moment>20 || !twentyEntry)return 0;boundaryEntryEntry=20;}
            else {if(moment>10)return 0;boundaryEntryEntry=10;}
            return Mathf.Clamp01(.5f-.5f*Mathf.Cos((boundaryEntryEntry-moment)*2*Mathf.PI));
        }
        static void AssignAlpha(SpriteRenderer rendererEntry,float alphaEntry)
        {if(rendererEntry){var tintEntry=rendererEntry.color;tintEntry.a=alphaEntry;rendererEntry.color=tintEntry;}}
        void AssignCopy(float leftEntry)
        {
            int integerEntry=Mathf.Max(0,(int)leftEntry);
            string minutesEntry=(integerEntry/60).ToString(),durationEntry=(integerEntry%60).ToString("D2");
            if(minuteText && minuteText.caption!=minutesEntry)minuteText.Assign(minutesEntry);
            if(secondsText && secondsText.caption!=durationEntry)secondsText.Assign(durationEntry);
        }
        void AssignFill(float ratioEntry)
        {
            if(!fillSurface)return;
            fillSurface.SetFloat("_Progress",ratioEntry);fillSurface.SetColor("_FillColor",timerGradient.Evaluate(ratioEntry));
        }
        public void AppendMoment(float leftEntry)
        {
            float oldEntry=presentEntry,oldUpperLimit=upperLimit;
            presentEntry=leftEntry;upperLimit=Mathf.Max(upperLimit,leftEntry);allowThirtyEntry=leftEntry>30;allowTwentyEntry=leftEntry>20;
            if(refillEntry!=null)StopCoroutine(refillEntry);
            if(!isActiveAndEnabled){refillEntry=null;Pulse(leftEntry);return;}
            refillEntry=StartCoroutine(RefillEntry(oldEntry,oldUpperLimit));
        }
        IEnumerator RefillEntry(float oldEntry,float oldUpperLimit)
        {
            float ratioEntry=oldUpperLimit>0?oldEntry/oldUpperLimit:0;
            AssignFill(ratioEntry);
            for(float passedEntry=0;passedEntry<.4f;)
            {
                yield return null;passedEntry+=Time.deltaTime;
                float advance=Mathf.Clamp01(1-Mathf.Pow(1-passedEntry/.4f,2));
                AssignCopy(Mathf.Lerp(oldEntry,presentEntry,advance));
                AssignFill(Mathf.Lerp(ratioEntry,upperLimit>0?presentEntry/upperLimit:0,advance));
            }
            refillEntry=null;AssignCopy(presentEntry);AssignFill(upperLimit>0?presentEntry/upperLimit:0);
        }
        void OnDisable()
        {if(refillEntry!=null){StopCoroutine(refillEntry);refillEntry=null;}}
        void OnDestroy()
        {
            if(fillSurface)Destroy(fillSurface);
            if(freezeSurface)Destroy(freezeSurface);
            if(vignetteSurface)Destroy(vignetteSurface);
        }
    }
}
