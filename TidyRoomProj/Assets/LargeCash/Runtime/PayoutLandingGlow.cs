using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "CashArrivalHalo")]
public sealed class PayoutLandingGlow : MaskableGraphic {
    protected override void OnPopulateMesh(VertexHelper utility){utility.Clear();const int phases=48;for(int iEntry=0;iEntry<=phases;iEntry++){float aEntry=iEntry*2*Mathf.PI/phases;var bearing=new Vector2(Mathf.Cos(aEntry),Mathf.Sin(aEntry));utility.AddVert(bearing*22.5f,color,Vector2.zero);utility.AddVert(bearing*25.5f,color,Vector2.zero);if(iEntry>0){int vEntry=2*iEntry;utility.AddTriangle(vEntry-2,vEntry-1,vEntry);utility.AddTriangle(vEntry-1,vEntry+1,vEntry);}}}
}
}
