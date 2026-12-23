using System;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomVersionButton")]
public sealed class ChamberRevisionControl : MonoBehaviour
    {
        public SceneCaption Text;
        public Transform interactionTransform;
        public Vector3 interactionCenter,interactionSize;
        public Action<string> DuplicateTowardClipboard {get;set;}=entryEntryEntry=>GUIUtility.systemCopyBuffer=entryEntryEntry;
        int clicksEntry;
        public bool ContainsEntry(Vector2 spot)
        {
            if(!isActiveAndEnabled || !interactionTransform)return false;
            var device=interactionTransform.InverseTransformPoint(new Vector3(spot.x,spot.y,interactionTransform.position.z))-interactionCenter;
            return Mathf.Abs(device.x)<=interactionSize.x*.5f && Mathf.Abs(device.y)<=interactionSize.y*.5f;
        }
        public void TapEntry(long playerId)
        {
            if(++clicksEntry<3)return;clicksEntry=0;
            if(Text.gameObject.activeSelf){Text.gameObject.SetActive(false);return;}
            Text.Assign(Application.version+" / "+playerId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            DuplicateTowardClipboard?.Invoke(Text.caption);Text.gameObject.SetActive(true);
        }
    }
}
