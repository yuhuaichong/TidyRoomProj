using UnityEngine;
using UnityEngine.EventSystems;

namespace LxHdCode {
// The complete permanent hierarchy is authored in LargeCashRoot.prefab and nested in the level.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "CommercialCanvasView")]
public sealed class CommerceSurfacePanel : MonoBehaviour {
    public RectTransform overlayRoot,safeArea,hud;
    public EventSystem eventSystem;
    public GameObject[] popupPrefabs;
    public PendingLayer waiting;
    public void AttachEventSystem(){
        if(eventSystem)eventSystem.gameObject.SetActive(!EventSystem.current||EventSystem.current==eventSystem);
    }
}
}
