using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WaitingSpinnerGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PendingRotatorDrawing : MaskableGraphic {
    public float radius=34,width=7,degrees=252;
    protected override void OnPopulateMesh(VertexHelper geometry){
        geometry.Clear();int segmentsEntry=Mathf.CeilToInt(degrees/5);float innerEntry=radius-width/2,outerEntry=radius+width/2;
        for(int iEntry=0;iEntry<=segmentsEntry;iEntry++){float angleEntry=degrees*iEntry/segmentsEntry*Mathf.Deg2Rad;var pEntry=new Vector2(Mathf.Cos(angleEntry),Mathf.Sin(angleEntry));geometry.AddVert(pEntry*innerEntry,color,Vector2.zero);geometry.AddVert(pEntry*outerEntry,color,Vector2.zero);if(iEntry>0){int onEntry=iEntry*2;geometry.AddTriangle(onEntry-2,onEntry-1,onEntry);geometry.AddTriangle(onEntry-1,onEntry+1,onEntry);}}
        if(degrees<360)foreach(float endEntry in new[]{0,degrees}){var middleEntry=new Vector2(Mathf.Cos(endEntry*Mathf.Deg2Rad),Mathf.Sin(endEntry*Mathf.Deg2Rad))*radius;int earliest=geometry.currentVertCount;geometry.AddVert(middleEntry,color,Vector2.zero);for(int iEntry=0;iEntry<=16;iEntry++){float aEntry=iEntry*Mathf.PI*2/16;geometry.AddVert(middleEntry+new Vector2(Mathf.Cos(aEntry),Mathf.Sin(aEntry))*width/2,color,Vector2.zero);if(iEntry>0)geometry.AddTriangle(earliest,earliest+iEntry,earliest+iEntry+1);}}
    }
}
}
