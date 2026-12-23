using UnityEngine;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "PrefabViewportFit")]
[ExecuteAlways,RequireComponent(typeof(RectTransform))]
public sealed class TemplateFrameAdapt : MonoBehaviour {
    public RectTransform viewport;
    public Vector2 margin=new Vector2(48,64);
    Vector2 priorEntry,bodyEntryEntry;
    void OnEnable(){Renew();}
    void LateUpdate(){var rectEntry=(RectTransform)transform;if(viewport&&(priorEntry!=viewport.rect.size||bodyEntryEntry!=rectEntry.rect.size))Renew();}
    public void Renew(){
        if(!viewport)return;var rectEntry=(RectTransform)transform;priorEntry=viewport.rect.size;bodyEntryEntry=rectEntry.rect.size;
        rectEntry.localScale=Vector3.one*Mathf.Min(1,Mathf.Max(1,priorEntry.x-margin.x)/Mathf.Max(1,bodyEntryEntry.x),Mathf.Max(1,priorEntry.y-margin.y)/Mathf.Max(1,bodyEntryEntry.y));
    }
}
}
