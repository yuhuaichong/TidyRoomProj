using UnityEngine;

namespace LxHdCode
{
    // TutorialHand.SetupTouchAnimation / SetupDragAnimation from the release.
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomTutorialHand")]
public sealed class ChamberLessonPointer : MonoBehaviour
    {
        Transform destinationEntryEntry;
        Vector3 begin,endEntry,shiftEntry;
        SpriteRenderer faceEntry,shadowEntry;
        bool draggingEntry,configuredEntry;
        float passedEntry;
        float? destinationDepth;
        void OnEnable(){passedEntry=0;if(configuredEntry)PoseEntry(0);}
        public void Contact(Transform objectEntry,float? depthEntry=null)
        {
            destinationEntryEntry=objectEntry;destinationDepth=depthEntry;draggingEntry=false;ConfigureEntry(3);
        }
        public void Swipe(Vector3 usingEntry,Vector3 toward,int bearing)
        {
            destinationEntryEntry=null;begin=usingEntry;endEntry=toward;draggingEntry=true;ConfigureEntry(bearing);
        }
        void ConfigureEntry(int bearing)
        {
            faceEntry=transform.Find("Root/Base").GetComponent<SpriteRenderer>();
            shadowEntry=transform.Find("Root/Shadow").GetComponent<SpriteRenderer>();
            faceEntry.flipX=shadowEntry.flipX=bearing==7;
            faceEntry.flipY=shadowEntry.flipY=false;
            transform.rotation=Quaternion.Euler(0,0,bearing==7?-90:0);
            shiftEntry=bearing==7?new Vector3(-.2f,.2f,0):new Vector3(.2f,-.2f,0);
            shadowEntry.transform.localPosition=bearing==7?Vector3.right*.15f:Vector3.down*.15f;
            faceEntry.sortingLayerName=shadowEntry.sortingLayerName="UI";
            faceEntry.sortingOrder=550;shadowEntry.sortingOrder=549;
            passedEntry=0;configuredEntry=true;PoseEntry(0);
        }
        void Update()
        {
            if(!configuredEntry || !draggingEntry && !destinationEntryEntry)return;
            passedEntry+=Time.deltaTime;
            PoseEntry(Mathf.Repeat(passedEntry,draggingEntry?3.1f:2f));
        }
        static float Smooth(float tEntry)=>1-Mathf.Pow(1-Mathf.Clamp01(tEntry),2);
        void PoseEntry(float moment)
        {
            Vector3 spot;float alphaEntry,sizeEntry=1;
            if(draggingEntry)
            {
                if(moment<.2f){spot=begin+shiftEntry;alphaEntry=Smooth(moment/.2f);}
                else if(moment<.6f){spot=Vector3.Lerp(begin+shiftEntry,begin,Smooth((moment-.2f)/.4f));alphaEntry=1;}
                else if(moment<.75f){spot=begin;alphaEntry=1;sizeEntry=Mathf.Lerp(1,.9f,Smooth((moment-.6f)/.15f));}
                else if(moment<1.75f){spot=Vector3.Lerp(begin,endEntry,.5f-.5f*Mathf.Cos(Mathf.PI*(moment-.75f)));alphaEntry=1;sizeEntry=.9f;}
                else if(moment<1.9f){spot=endEntry;alphaEntry=1;sizeEntry=Mathf.Lerp(.9f,1,Smooth((moment-1.75f)/.15f));}
                else if(moment<2.3f){spot=Vector3.Lerp(endEntry,endEntry+shiftEntry,Smooth((moment-1.9f)/.4f));alphaEntry=1;}
                else {spot=endEntry+shiftEntry;alphaEntry=moment<2.5f?1-Smooth((moment-2.3f)/.2f):0;}
            }
            else
            {
                var onEntry=destinationEntryEntry?destinationEntryEntry.position:begin;
                if(destinationDepth.HasValue)onEntry.z=destinationDepth.Value;
                if(moment<.4f){spot=onEntry+shiftEntry;alphaEntry=0;}
                else if(moment<.6f){spot=onEntry+shiftEntry;alphaEntry=Smooth((moment-.4f)/.2f);}
                else if(moment<1.1f){spot=Vector3.Lerp(onEntry+shiftEntry,onEntry,Smooth((moment-.6f)/.5f));alphaEntry=1;}
                else if(moment<1.6f){spot=Vector3.Lerp(onEntry,onEntry+shiftEntry,Smooth((moment-1.1f)/.5f));alphaEntry=1;}
                else {spot=onEntry+shiftEntry;alphaEntry=moment<1.8f?1-Smooth((moment-1.6f)/.2f):0;}
            }
            transform.position=spot;
            var ownerEntryEntry=transform.parent?transform.parent.lossyScale:Vector3.one;
            transform.localScale=new Vector3(sizeEntry/ownerEntryEntry.x,sizeEntry/ownerEntryEntry.y,1/ownerEntryEntry.z);
            faceEntry.color=new Color(1,1,1,alphaEntry);shadowEntry.color=new Color(0,0,0,alphaEntry*.23529412f);
        }
    }
}
