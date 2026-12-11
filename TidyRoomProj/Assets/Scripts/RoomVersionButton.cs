using System;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomVersionButton : MonoBehaviour
    {
        public WorldLabel Text;
        public Transform interactionTransform;
        public Vector3 interactionCenter,interactionSize;
        public Action<string> CopyToClipboard {get;set;}=value=>GUIUtility.systemCopyBuffer=value;
        int clicks;
        public bool Contains(Vector2 point)
        {
            if(!isActiveAndEnabled || !interactionTransform)return false;
            var local=interactionTransform.InverseTransformPoint(new Vector3(point.x,point.y,interactionTransform.position.z))-interactionCenter;
            return Mathf.Abs(local.x)<=interactionSize.x*.5f && Mathf.Abs(local.y)<=interactionSize.y*.5f;
        }
        public void Click(long userId)
        {
            if(++clicks<3)return;clicks=0;
            if(Text.gameObject.activeSelf){Text.gameObject.SetActive(false);return;}
            Text.Set(Application.version+" / "+userId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            CopyToClipboard?.Invoke(Text.caption);Text.gameObject.SetActive(true);
        }
    }
}
