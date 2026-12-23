using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SourceClickAudio")]
public sealed class OriginTapSound : MonoBehaviour,IPointerClickHandler {
    public void OnPointerClick(PointerEventData eEntry){var controlEntry=GetComponent<Button>();if(eEntry.button==PointerEventData.InputButton.Left&&controlEntry&&controlEntry.IsInteractable())Object.FindFirstObjectByType<GrandPayoutApplication>()?.RunInterfaceTap();}
    public static void AttachControl(Button controlEntry){}
    public static void AttachEntry(Transform baseEntry){foreach(var bEntry in baseEntry.GetComponentsInChildren<Button>(true))AttachControl(bEntry);}
}
}
