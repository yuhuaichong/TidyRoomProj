using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomFeedbackView")]
public sealed class ChamberResponsePanel : MonoBehaviour
    {
        public readonly List<Material> materialsEntry=new List<Material>();
        readonly Dictionary<SpriteRenderer,Color> imageColors=new Dictionary<SpriteRenderer,Color>();
        readonly Dictionary<TMP_Text,Color> copyColors=new Dictionary<TMP_Text,Color>();
        public void CaptureColorsEntry()
        {
            foreach(var imageEntry in GetComponentsInChildren<SpriteRenderer>())imageColors[imageEntry]=imageEntry.color;
            foreach(var copyEntry in GetComponentsInChildren<TMP_Text>())copyColors[copyEntry]=copyEntry.color;
        }
        public void AlphaEntry(float entryEntryEntry)
        {
            foreach(var pairEntryEntry in imageColors)if(pairEntryEntry.Key){var tintEntry=pairEntryEntry.Value;tintEntry.a*=entryEntryEntry;pairEntryEntry.Key.color=tintEntry;}
            foreach(var pairEntryEntry in copyColors)if(pairEntryEntry.Key){var tintEntry=pairEntryEntry.Value;tintEntry.a*=entryEntryEntry;pairEntryEntry.Key.color=tintEntry;}
        }
        void OnDestroy(){foreach(var surfaceEntryEntry in materialsEntry)if(surfaceEntryEntry)Destroy(surfaceEntryEntry);}
    }
}
