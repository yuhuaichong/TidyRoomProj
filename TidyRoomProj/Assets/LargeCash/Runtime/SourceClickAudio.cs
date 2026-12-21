using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LargeCash {
public sealed class SourceClickAudio : MonoBehaviour,IPointerClickHandler {
    public void OnPointerClick(PointerEventData e){var button=GetComponent<Button>();if(e.button==PointerEventData.InputButton.Left&&button&&button.IsInteractable())Object.FindFirstObjectByType<LargeCashApp>()?.PlayUiClick();}
    public static void AttachButton(Button button){if(!button.GetComponent<SourceClickAudio>())button.gameObject.AddComponent<SourceClickAudio>();}
    public static void Attach(Transform root){foreach(var b in root.GetComponentsInChildren<Button>(true))AttachButton(b);}
}
}
