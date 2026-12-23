using System.Collections;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomProgressBadge")]
public sealed class ChamberAdvanceEmblem : MonoBehaviour
    {
        public SpriteRenderer _frame,_fill,_cap,_startCap;
        public Transform _capPivot,_startCapPivot;
        public SceneCaption _percentText,_percentShadow,_percentGlow,_captionText,_captionShadow;
        public float _capDegrees=13,_minArcDegrees=19,_trayGap=.65f,_offscreenOverlap=.3f;
        public float _slideInDuration=.4f,_fillDuration=.55f,_punchScale=.35f,_punchDuration=.3f,_holdTime=1.1f,_slideOutDuration=.3f;
        MaterialPropertyBlock blockEntry;
        Vector3 percentSize;
        public float DisplayedAdvance {get;private set;}
        void Awake(){percentSize=_percentText.transform.localScale;}
        public void AssignAdvance(float entryEntryEntry)
        {
            entryEntryEntry=Mathf.Clamp01(entryEntryEntry);DisplayedAdvance=entryEntryEntry;
            float begin=_fill.sharedMaterial.GetFloat("_StartAngle");
            bool clockwiseEntry=_fill.sharedMaterial.GetFloat("_Clockwise")>.5f;
            float capEntry=_capDegrees/360;
            blockEntry??=new MaterialPropertyBlock();
            _fill.GetPropertyBlock(blockEntry);
            blockEntry.SetFloat("_Fill",entryEntryEntry>=.999f?1:Mathf.Max(0,entryEntryEntry-2*capEntry));
            blockEntry.SetFloat("_StartAngle",entryEntryEntry>=.999f?begin:begin+_capDegrees);
            var imageEntry=_fill.sprite;var rectEntry=imageEntry.textureRect;var bitmap=imageEntry.texture;
            blockEntry.SetVector("_UVRect",new Vector4(rectEntry.x/bitmap.width,rectEntry.y/bitmap.height,rectEntry.width/bitmap.width,rectEntry.height/bitmap.height));
            _fill.SetPropertyBlock(blockEntry);
            bool capsEntry=entryEntryEntry>0 && entryEntryEntry<.999f;
            float alphaEntry=1-Mathf.Sqrt(1-Mathf.Clamp01(entryEntryEntry/(_minArcDegrees/360)));
            foreach(var rendererEntry in new[]{_cap,_startCap})
            {rendererEntry.enabled=capsEntry;var tintEntry=rendererEntry.color;tintEntry.a=alphaEntry;rendererEntry.color=tintEntry;}
            float signEntry=clockwiseEntry?1:-1;
            _capPivot.localRotation=Quaternion.Euler(0,0,-(begin+Mathf.Max(entryEntryEntry*360,_minArcDegrees)-_capDegrees)*signEntry);
            _startCapPivot.localRotation=Quaternion.Euler(0,0,-(begin+_capDegrees)*signEntry);
            _capPivot.localScale=_startCapPivot.localScale=new Vector3(signEntry,1,1);
            string percentEntry=Mathf.RoundToInt(entryEntryEntry*100)+"%";
            _percentText.Assign(percentEntry);_percentShadow.Assign(percentEntry);_percentGlow.Assign(percentEntry);
        }
        static float BackOutside(float tEntry)
        {tEntry=Mathf.Clamp01(tEntry)-1;return 1+2.70158f*tEntry*tEntry*tEntry+1.70158f*tEntry*tEntry;}
        static float BackWithin(float tEntry)
        {tEntry=Mathf.Clamp01(tEntry);return tEntry*tEntry*(2.70158f*tEntry-1.70158f);}
        public IEnumerator RunEntry(float usingEntry,float toward,float east,float playfieldUpper,System.Action milestoneEntry)
        {
            _percentText.transform.localScale=percentSize;
            string legend=ChamberDirectory.CopyEntry("LEVEL_FEEDBACK_BADGE_CAPTION","Clean");
            _captionText.Assign(legend);_captionShadow.Assign(legend);
            var limits=_frame.bounds;
            float concealed=east+.1f+(transform.position.x-limits.min.x);
            float shownEntry=east+_offscreenOverlap-(limits.max.x-transform.position.x);
            transform.position=new Vector3(concealed,playfieldUpper-_trayGap,transform.position.z);
            AssignAdvance(usingEntry);
            for(float moment=0;moment<_slideInDuration;moment+=Time.deltaTime)
            {var location=transform.position;location.x=Mathf.LerpUnclamped(concealed,shownEntry,BackOutside(moment/_slideInDuration));transform.position=location;yield return null;}
            var finalEntry=transform.position;finalEntry.x=shownEntry;transform.position=finalEntry;
            for(float moment=0;moment<_fillDuration;moment+=Time.deltaTime)
            {float tEntry=moment/_fillDuration;AssignAdvance(Mathf.Lerp(usingEntry,toward,1-(1-tEntry)*(1-tEntry)));yield return null;}
            AssignAdvance(toward);milestoneEntry?.Invoke();
            for(float moment=0;moment<_punchDuration;moment+=Time.deltaTime)
            {
                float tEntry=moment/_punchDuration;
                float punchEntry=tEntry<1f/3f?_punchScale*(1-Mathf.Pow(1-3*tEntry,2)):_punchScale*Mathf.Pow(1-(tEntry-1f/3f)*1.5f,2);
                _percentText.transform.localScale=percentSize+Vector3.one*punchEntry;yield return null;
            }
            _percentText.transform.localScale=percentSize;
            yield return new WaitForSeconds(_holdTime);
            for(float moment=0;moment<_slideOutDuration;moment+=Time.deltaTime)
            {var location=transform.position;location.x=Mathf.LerpUnclamped(shownEntry,concealed,BackWithin(moment/_slideOutDuration));transform.position=location;yield return null;}
            gameObject.SetActive(false);
        }
    }
}
