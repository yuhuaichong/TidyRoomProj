using UnityEngine;
namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomFeedbackAnchor")]
public sealed class ChamberResponsePivot : MonoBehaviour
    {
        public Transform sizeReference;
        public float scale=.6f;
        public void Adapt()
        {
            if(!transform.parent || !sizeReference)return;
            var ownerEntryEntry=transform.parent.lossyScale;var referenceEntry=sizeReference.lossyScale;
            transform.localScale=new Vector3(scale*referenceEntry.x/ownerEntryEntry.x,scale*referenceEntry.y/ownerEntryEntry.y,scale*referenceEntry.z/ownerEntryEntry.z);
        }
        void LateUpdate()=>Adapt();
    }
}
