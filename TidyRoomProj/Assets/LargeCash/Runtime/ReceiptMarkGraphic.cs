using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// Source GateGuide draws an open arc while checking and a tick when complete.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ReceiptMarkGraphic : MaskableGraphic {
    bool spinning;
    public bool Spinning {get=>spinning;set{spinning=value;color=value?new Color32(223,150,42,255):new Color32(40,160,96,255);SetVerticesDirty();}}
    protected override void OnPopulateMesh(VertexHelper mesh){mesh.Clear();if(spinning){for(int i=0;i<32;i++){float a=Mathf.PI*(.15f+1.55f*i/32),b=Mathf.PI*(.15f+1.55f*(i+1)/32);Line(mesh,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*15,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*15);}}else{Line(mesh,new Vector2(-13,0),new Vector2(-4,-9));Line(mesh,new Vector2(-4,-9),new Vector2(15,12));}}
    void Line(VertexHelper mesh,Vector2 a,Vector2 b){Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*2.5f;int start=mesh.currentVertCount;mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(a-n,color,Vector2.zero);mesh.AddVert(b-n,color,Vector2.zero);mesh.AddVert(b+n,color,Vector2.zero);mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);}
}
}
