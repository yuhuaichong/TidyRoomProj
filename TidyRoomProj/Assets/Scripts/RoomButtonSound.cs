using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomButtonSound : MonoBehaviour
    {
        public Transform hitTransform;
        public Vector3 hitCenter,hitSize;
        public bool silent;
        public bool Contains(Vector3 world)
        {
            if(!isActiveAndEnabled || !hitTransform)return false;
            Vector3 point=hitTransform.InverseTransformPoint(world)-hitCenter;
            return Mathf.Abs(point.x)<=hitSize.x*.5f && Mathf.Abs(point.y)<=hitSize.y*.5f;
        }
        public float HitArea=>hitTransform?Mathf.Abs(hitSize.x*hitSize.y*hitTransform.lossyScale.x*hitTransform.lossyScale.y):float.MaxValue;
    }
}
