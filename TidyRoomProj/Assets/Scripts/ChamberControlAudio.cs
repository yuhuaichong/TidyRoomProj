using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomButtonSound")]
public sealed class ChamberControlAudio : MonoBehaviour
    {
        public Transform hitTransform;
        public Vector3 hitCenter,hitSize;
        public bool silent;
        public bool ContainsEntry(Vector3 sceneEntryEntry)
        {
            if(!isActiveAndEnabled || !hitTransform)return false;
            Vector3 spot=hitTransform.InverseTransformPoint(sceneEntryEntry)-hitCenter;
            return Mathf.Abs(spot.x)<=hitSize.x*.5f && Mathf.Abs(spot.y)<=hitSize.y*.5f;
        }
        public float HitRegion=>hitTransform?Mathf.Abs(hitSize.x*hitSize.y*hitTransform.lossyScale.x*hitTransform.lossyScale.y):float.MaxValue;
    }
}
