using System.Collections;
using TMPro;
using UnityEngine;

namespace TidyRoom
{
    // Native TextMeshProOnAnArc / CurvedTextAnimator, RVAs 28b1a70 and 28b0ae0.
    [DisallowMultipleComponent]
    public sealed class RoomCurvedText : MonoBehaviour
    {
        TMP_Text text;
        float angle,radius;
        float[] scales;
        int running;
        bool hidden;
        public bool IsAnimating=>running>0;
        public float CharacterScale(int index)=>scales!=null && index<scales.Length?scales[index]:1;
        public void Configure(float curveAngle,float curveRadius)
        {
            angle=curveAngle;radius=curveRadius;
            if(!text)text=GetComponent<TMP_Text>();
            text.OnPreRenderText-=Apply;text.OnPreRenderText+=Apply;
            text.havePropertiesChanged=true;
        }
        public void PrepareHidden()
        {
            StopAllCoroutines();running=0;hidden=true;
            text.ForceMeshUpdate();scales=new float[text.textInfo.characterCount];text.havePropertiesChanged=true;
        }
        public void PlayCharacters()
        {
            PrepareHidden();hidden=false;StartCoroutine(AnimateText());
        }
        IEnumerator AnimateText()
        {
            for(int i=0;i<scales.Length;i++)
            {
                running++;yield return null;yield return null;
                StartCoroutine(AnimateChar(i));
            }
        }
        IEnumerator AnimateChar(int index)
        {
            float from=.8125f,to=1.8f,duration=7f/60;
            for(int phase=0;phase<3;phase++)
            {
                float elapsed=0;
                while(elapsed<duration)
                {
                    elapsed+=Time.deltaTime;scales[index]=Mathf.Lerp(from,to,elapsed/duration);
                    text.havePropertiesChanged=true;yield return null;
                }
                if(phase==0){running--;from=1.8f;to=.9f;duration=.15f;}
                else {from=.9f;to=1;duration=1f/12;}
            }
            scales[index]=1;text.havePropertiesChanged=true;
        }
        void OnEnable(){if(text){text.OnPreRenderText-=Apply;text.OnPreRenderText+=Apply;text.havePropertiesChanged=true;}}
        void OnDisable()
        {
            StopAllCoroutines();running=0;
            if(text)text.OnPreRenderText-=Apply;
        }
        void OnDestroy(){if(text)text.OnPreRenderText-=Apply;}
        void Apply(TMP_TextInfo info)
        {
            if(Mathf.Abs(angle)<.0001f || Mathf.Abs(radius)<.0001f)return;
            for(int i=0;i<info.characterCount;i++)
            {
                var character=info.characterInfo[i];if(!character.isVisible)continue;
                var vertices=info.meshInfo[character.materialReferenceIndex].vertices;
                int first=character.vertexIndex;
                var pivot=new Vector3((vertices[first].x+vertices[first+2].x)*.5f,character.baseLine,0);
                var line=info.lineInfo[character.lineNumber];
                float left=line.lineExtents.min.x,right=line.lineExtents.max.x;
                if(Mathf.Abs(right-left)<.0001f)continue;
                float sweep=Mathf.Min(angle,(right-left)/radius*Mathf.Rad2Deg);
                if(string.IsNullOrEmpty(text.text))sweep=0;
                float sign=sweep<0?-1:1;
                float start=sign*(sweep*.5f-90)+180;
                float position=(pivot.x-left)/(right-left)*sweep*sign;
                float rotation=(start-90)-position;if(sweep<0)rotation=180-rotation;
                float radians=(start-position)*Mathf.Deg2Rad;
                float bottom=line.descender;
                if(character.elementType==TMP_TextElementType.Character && character.fontAsset)
                {
                    var face=character.fontAsset.faceInfo;var baseFace=text.font.faceInfo;
                    bottom=line.baseline+character.scale*face.pointSize/face.scale*
                        (baseFace.descentLine/baseFace.pointSize)*baseFace.scale;
                }
                var shift=new Vector3((right+left)*.5f-pivot.x+radius*Mathf.Cos(radians),
                    bottom-radius-pivot.y+radius*sign*Mathf.Sin(radians),0);
                float scale=hidden?0:CharacterScale(i);
                var matrix=Matrix4x4.TRS(shift,Quaternion.Euler(0,0,rotation),Vector3.one*scale);
                for(int corner=0;corner<4;corner++)vertices[first+corner]=matrix.MultiplyPoint3x4(vertices[first+corner]-pivot)+pivot;
            }
        }
    }
}
