using System.Collections;
using TMPro;
using UnityEngine;

namespace LxHdCode
{
    // Native TextMeshProOnAnArc / CurvedTextAnimator, RVAs 28b1a70 and 28b0ae0.
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomCurvedText")]
[DisallowMultipleComponent]
    public sealed class ChamberArchedCopy : MonoBehaviour
    {
        TMP_Text copyEntry;
        float angleEntry,radiusEntry;
        float[] scalesEntry;
        int executingEntryEntry;
        bool concealed;
        public bool CheckAnimating=>executingEntryEntry>0;
        public float CharacterSize(int offsetEntry)=>scalesEntry!=null && offsetEntry<scalesEntry.Length?scalesEntry[offsetEntry]:1;
        public void ConfigureEntry(float arcAngle,float arcRadius)
        {
            angleEntry=arcAngle;radiusEntry=arcRadius;
            if(!copyEntry)copyEntry=GetComponent<TMP_Text>();
            copyEntry.OnPreRenderText-=Use;copyEntry.OnPreRenderText+=Use;
            copyEntry.havePropertiesChanged=true;
        }
        public void ArrangeConcealed()
        {
            StopAllCoroutines();executingEntryEntry=0;concealed=true;
            copyEntry.ForceMeshUpdate();scalesEntry=new float[copyEntry.textInfo.characterCount];copyEntry.havePropertiesChanged=true;
        }
        public void RunCharacters()
        {
            ArrangeConcealed();concealed=false;StartCoroutine(TweenCopy());
        }
        IEnumerator TweenCopy()
        {
            for(int iEntry=0;iEntry<scalesEntry.Length;iEntry++)
            {
                executingEntryEntry++;yield return null;yield return null;
                StartCoroutine(TweenChar(iEntry));
            }
        }
        IEnumerator TweenChar(int offsetEntry)
        {
            float usingEntry=.8125f,toward=1.8f,timespan=7f/60;
            for(int phaseEntry=0;phaseEntry<3;phaseEntry++)
            {
                float passedEntry=0;
                while(passedEntry<timespan)
                {
                    passedEntry+=Time.deltaTime;scalesEntry[offsetEntry]=Mathf.Lerp(usingEntry,toward,passedEntry/timespan);
                    copyEntry.havePropertiesChanged=true;yield return null;
                }
                if(phaseEntry==0){executingEntryEntry--;usingEntry=1.8f;toward=.9f;timespan=.15f;}
                else {usingEntry=.9f;toward=1;timespan=1f/12;}
            }
            scalesEntry[offsetEntry]=1;copyEntry.havePropertiesChanged=true;
        }
        void OnEnable(){if(copyEntry){copyEntry.OnPreRenderText-=Use;copyEntry.OnPreRenderText+=Use;copyEntry.havePropertiesChanged=true;}}
        void OnDisable()
        {
            StopAllCoroutines();executingEntryEntry=0;
            if(copyEntry)copyEntry.OnPreRenderText-=Use;
        }
        void OnDestroy(){if(copyEntry)copyEntry.OnPreRenderText-=Use;}
        void Use(TMP_TextInfo infoEntry)
        {
            if(Mathf.Abs(angleEntry)<.0001f || Mathf.Abs(radiusEntry)<.0001f)return;
            for(int iEntry=0;iEntry<infoEntry.characterCount;iEntry++)
            {
                var characterEntry=infoEntry.characterInfo[iEntry];if(!characterEntry.isVisible)continue;
                var verticesEntry=infoEntry.meshInfo[characterEntry.materialReferenceIndex].vertices;
                int earliest=characterEntry.vertexIndex;
                var pivotEntryEntry=new Vector3((verticesEntry[earliest].x+verticesEntry[earliest+2].x)*.5f,characterEntry.baseLine,0);
                var lineEntry=infoEntry.lineInfo[characterEntry.lineNumber];
                float west=lineEntry.lineExtents.min.x,east=lineEntry.lineExtents.max.x;
                if(Mathf.Abs(east-west)<.0001f)continue;
                float sweepEntry=Mathf.Min(angleEntry,(east-west)/radiusEntry*Mathf.Rad2Deg);
                if(string.IsNullOrEmpty(copyEntry.text))sweepEntry=0;
                float signEntry=sweepEntry<0?-1:1;
                float begin=signEntry*(sweepEntry*.5f-90)+180;
                float location=(pivotEntryEntry.x-west)/(east-west)*sweepEntry*signEntry;
                float orientation=(begin-90)-location;if(sweepEntry<0)orientation=180-orientation;
                float radiansEntry=(begin-location)*Mathf.Deg2Rad;
                float lowerEntry=lineEntry.descender;
                if(characterEntry.elementType==TMP_TextElementType.Character && characterEntry.fontAsset)
                {
                    var faceEntry=characterEntry.fontAsset.faceInfo;var baseFaceEntry=copyEntry.font.faceInfo;
                    lowerEntry=lineEntry.baseline+characterEntry.scale*faceEntry.pointSize/faceEntry.scale*
                        (baseFaceEntry.descentLine/baseFaceEntry.pointSize)*baseFaceEntry.scale;
                }
                var shiftEntryEntry=new Vector3((east+west)*.5f-pivotEntryEntry.x+radiusEntry*Mathf.Cos(radiansEntry),
                    lowerEntry-radiusEntry-pivotEntryEntry.y+radiusEntry*signEntry*Mathf.Sin(radiansEntry),0);
                float sizeEntry=concealed?0:CharacterSize(iEntry);
                var matrixEntryEntry=Matrix4x4.TRS(shiftEntryEntry,Quaternion.Euler(0,0,orientation),Vector3.one*sizeEntry);
                for(int cornerEntry=0;cornerEntry<4;cornerEntry++)verticesEntry[earliest+cornerEntry]=matrixEntryEntry.MultiplyPoint3x4(verticesEntry[earliest+cornerEntry]-pivotEntryEntry)+pivotEntryEntry;
            }
        }
    }
}
