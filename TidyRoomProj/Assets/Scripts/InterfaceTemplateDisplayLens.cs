using UnityEngine;
namespace LxHdCode {
// Editor projection only: makes world-sprite UI and overlay UI share the same editable preview.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "UiPrefabPreviewCamera")]
[ExecuteAlways,RequireComponent(typeof(Camera))]
public sealed class InterfaceTemplateDisplayLens : MonoBehaviour {
    public RectTransform referenceCanvas;
    public Canvas nativeCanvas;
    public float runtimePlaneDistance=8;
    void OnEnable(){Renew();}
    void LateUpdate(){if(!Application.isPlaying)Renew();}
    public void Renew(){
        var lens=GetComponent<Camera>();
        if(Application.isPlaying){lens.enabled=false;return;}
        if(!referenceCanvas||!nativeCanvas)return;
        lens.enabled=true;lens.orthographic=true;lens.orthographicSize=referenceCanvas.rect.height*referenceCanvas.lossyScale.y/2;
        lens.transform.position=referenceCanvas.position-Vector3.forward*1000;
        lens.transform.rotation=Quaternion.identity;lens.nearClipPlane=.01f;lens.farClipPlane=2000;lens.depth=20;
        lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new Color32(242,222,199,255);
        nativeCanvas.worldCamera=lens;nativeCanvas.planeDistance=500;
    }
}
}
