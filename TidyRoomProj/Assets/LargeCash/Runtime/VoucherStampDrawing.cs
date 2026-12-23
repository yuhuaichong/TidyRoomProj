using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source GateGuide draws an open arc while checking and a tick when complete.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "ReceiptMarkGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class VoucherStampDrawing : MaskableGraphic {
    bool spinningEntry;
    public bool SpinningEntry {get=>spinningEntry;set{spinningEntry=value;color=value?new Color32(223,150,42,255):new Color32(40,160,96,255);SetVerticesDirty();}}
    protected override void OnPopulateMesh(VertexHelper geometry){geometry.Clear();if(spinningEntry){for(int iEntry=0;iEntry<32;iEntry++){float aEntry=Mathf.PI*(.15f+1.55f*iEntry/32),bEntry=Mathf.PI*(.15f+1.55f*(iEntry+1)/32);LineEntry(geometry,new Vector2(Mathf.Cos(aEntry),Mathf.Sin(aEntry))*15,new Vector2(Mathf.Cos(bEntry),Mathf.Sin(bEntry))*15);}}else{LineEntry(geometry,new Vector2(-13,0),new Vector2(-4,-9));LineEntry(geometry,new Vector2(-4,-9),new Vector2(15,12));}}
    void LineEntry(VertexHelper geometry,Vector2 aEntry,Vector2 bEntry){Vector2 nEntry=new Vector2(-(bEntry-aEntry).y,(bEntry-aEntry).x).normalized*2.5f;int begin=geometry.currentVertCount;geometry.AddVert(aEntry+nEntry,color,Vector2.zero);geometry.AddVert(aEntry-nEntry,color,Vector2.zero);geometry.AddVert(bEntry-nEntry,color,Vector2.zero);geometry.AddVert(bEntry+nEntry,color,Vector2.zero);geometry.AddTriangle(begin,begin+1,begin+2);geometry.AddTriangle(begin,begin+2,begin+3);}
}
}
