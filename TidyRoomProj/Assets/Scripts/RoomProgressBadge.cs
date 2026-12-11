using System.Collections;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomProgressBadge : MonoBehaviour
    {
        public SpriteRenderer _frame,_fill,_cap,_startCap;
        public Transform _capPivot,_startCapPivot;
        public WorldLabel _percentText,_percentShadow,_percentGlow,_captionText,_captionShadow;
        public float _capDegrees=13,_minArcDegrees=19,_trayGap=.65f,_offscreenOverlap=.3f;
        public float _slideInDuration=.4f,_fillDuration=.55f,_punchScale=.35f,_punchDuration=.3f,_holdTime=1.1f,_slideOutDuration=.3f;
        MaterialPropertyBlock block;
        Vector3 percentScale;
        public float DisplayedProgress {get;private set;}
        void Awake(){percentScale=_percentText.transform.localScale;}
        public void SetProgress(float value)
        {
            value=Mathf.Clamp01(value);DisplayedProgress=value;
            float start=_fill.sharedMaterial.GetFloat("_StartAngle");
            bool clockwise=_fill.sharedMaterial.GetFloat("_Clockwise")>.5f;
            float cap=_capDegrees/360;
            block??=new MaterialPropertyBlock();
            _fill.GetPropertyBlock(block);
            block.SetFloat("_Fill",value>=.999f?1:Mathf.Max(0,value-2*cap));
            block.SetFloat("_StartAngle",value>=.999f?start:start+_capDegrees);
            var sprite=_fill.sprite;var rect=sprite.textureRect;var texture=sprite.texture;
            block.SetVector("_UVRect",new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
            _fill.SetPropertyBlock(block);
            bool caps=value>0 && value<.999f;
            float alpha=1-Mathf.Sqrt(1-Mathf.Clamp01(value/(_minArcDegrees/360)));
            foreach(var renderer in new[]{_cap,_startCap})
            {renderer.enabled=caps;var color=renderer.color;color.a=alpha;renderer.color=color;}
            float sign=clockwise?1:-1;
            _capPivot.localRotation=Quaternion.Euler(0,0,-(start+Mathf.Max(value*360,_minArcDegrees)-_capDegrees)*sign);
            _startCapPivot.localRotation=Quaternion.Euler(0,0,-(start+_capDegrees)*sign);
            _capPivot.localScale=_startCapPivot.localScale=new Vector3(sign,1,1);
            string percent=Mathf.RoundToInt(value*100)+"%";
            _percentText.Set(percent);_percentShadow.Set(percent);_percentGlow.Set(percent);
        }
        static float BackOut(float t)
        {t=Mathf.Clamp01(t)-1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
        static float BackIn(float t)
        {t=Mathf.Clamp01(t);return t*t*(2.70158f*t-1.70158f);}
        public IEnumerator Play(float from,float to,float right,float boardTop,System.Action milestone)
        {
            _percentText.transform.localScale=percentScale;
            string caption=RoomCatalog.Text("LEVEL_FEEDBACK_BADGE_CAPTION","Clean");
            _captionText.Set(caption);_captionShadow.Set(caption);
            var bounds=_frame.bounds;
            float hidden=right+.1f+(transform.position.x-bounds.min.x);
            float shown=right+_offscreenOverlap-(bounds.max.x-transform.position.x);
            transform.position=new Vector3(hidden,boardTop-_trayGap,transform.position.z);
            SetProgress(from);
            for(float time=0;time<_slideInDuration;time+=Time.deltaTime)
            {var position=transform.position;position.x=Mathf.LerpUnclamped(hidden,shown,BackOut(time/_slideInDuration));transform.position=position;yield return null;}
            var final=transform.position;final.x=shown;transform.position=final;
            for(float time=0;time<_fillDuration;time+=Time.deltaTime)
            {float t=time/_fillDuration;SetProgress(Mathf.Lerp(from,to,1-(1-t)*(1-t)));yield return null;}
            SetProgress(to);milestone?.Invoke();
            for(float time=0;time<_punchDuration;time+=Time.deltaTime)
            {
                float t=time/_punchDuration;
                float punch=t<1f/3f?_punchScale*(1-Mathf.Pow(1-3*t,2)):_punchScale*Mathf.Pow(1-(t-1f/3f)*1.5f,2);
                _percentText.transform.localScale=percentScale+Vector3.one*punch;yield return null;
            }
            _percentText.transform.localScale=percentScale;
            yield return new WaitForSeconds(_holdTime);
            for(float time=0;time<_slideOutDuration;time+=Time.deltaTime)
            {var position=transform.position;position.x=Mathf.LerpUnclamped(shown,hidden,BackIn(time/_slideOutDuration));transform.position=position;yield return null;}
            gameObject.SetActive(false);
        }
    }
}
