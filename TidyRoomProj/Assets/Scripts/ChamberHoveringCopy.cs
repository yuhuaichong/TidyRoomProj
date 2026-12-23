using TMPro;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomFloatingText")]
public sealed class ChamberHoveringCopy : MonoBehaviour
    {
        public SceneCaption TextField;
        TextMeshPro geometry;
        Vector3 originEntry;
        Color tintEntry;
        float startedEntry,timespan;
        bool configuredEntry;
        public float Passed=>Time.time-startedEntry;
        static float QuadEntry(float entryEntryEntry){entryEntryEntry=Mathf.Clamp01(entryEntryEntry);return 1-(1-entryEntryEntry)*(1-entryEntryEntry);}
        public void PresentEntryEntryEntry(string notification,Vector3 location,int layerEntry,int demand,float durationEntry=2)
        {
            TextField.Assign(notification);geometry=TextField.GetComponent<TextMeshPro>();geometry.sortingLayerID=layerEntry;geometry.sortingOrder=demand;
            tintEntry=geometry.color;originEntry=location;transform.position=location;timespan=Mathf.Max(.0001f,durationEntry);startedEntry=Time.time;configuredEntry=true;Use(0);
        }
        void Use(float advance)
        {
            // The native SetEase<Sequence> is OutQuad; the inner scale/fade tweens also use OutQuad.
            float timelineEntryEntry=QuadEntry(advance);
            transform.position=originEntry+Vector3.up*(.75f*timelineEntryEntry);
            transform.localScale=Vector3.one*Mathf.Lerp(.7f,1,QuadEntry(timelineEntryEntry/.15f));
            float alphaEntry=timelineEntryEntry<.15f?QuadEntry(timelineEntryEntry/.15f):timelineEntryEntry<.6f?1:1-QuadEntry((timelineEntryEntry-.6f)/.4f);
            geometry.color=new Color(tintEntry.r,tintEntry.g,tintEntry.b,alphaEntry);
        }
        void Update()
        {
            if(!configuredEntry)return;
            float advance=Passed/timespan;Use(advance);if(advance>=1)Destroy(gameObject);
        }
    }
}
