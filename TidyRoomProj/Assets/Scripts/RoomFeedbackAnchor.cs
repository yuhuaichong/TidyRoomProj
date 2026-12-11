using UnityEngine;
namespace TidyRoom
{
    public sealed class RoomFeedbackAnchor : MonoBehaviour
    {
        public Transform sizeReference;
        public float scale=.6f;
        public void Fit()
        {
            if(!transform.parent || !sizeReference)return;
            var parent=transform.parent.lossyScale;var reference=sizeReference.lossyScale;
            transform.localScale=new Vector3(scale*reference.x/parent.x,scale*reference.y/parent.y,scale*reference.z/parent.z);
        }
        void LateUpdate()=>Fit();
    }
}
