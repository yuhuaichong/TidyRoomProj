using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WaitingSpinnerGraphic : MaskableGraphic {
    public float radius=34,width=7,degrees=252;
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();int segments=Mathf.CeilToInt(degrees/5);float inner=radius-width/2,outer=radius+width/2;
        for(int i=0;i<=segments;i++){float angle=degrees*i/segments*Mathf.Deg2Rad;var p=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));mesh.AddVert(p*inner,color,Vector2.zero);mesh.AddVert(p*outer,color,Vector2.zero);if(i>0){int at=i*2;mesh.AddTriangle(at-2,at-1,at);mesh.AddTriangle(at-1,at+1,at);}}
        if(degrees<360)foreach(float end in new[]{0,degrees}){var center=new Vector2(Mathf.Cos(end*Mathf.Deg2Rad),Mathf.Sin(end*Mathf.Deg2Rad))*radius;int first=mesh.currentVertCount;mesh.AddVert(center,color,Vector2.zero);for(int i=0;i<=16;i++){float a=i*Mathf.PI*2/16;mesh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*width/2,color,Vector2.zero);if(i>0)mesh.AddTriangle(first,first+i,first+i+1);}}
    }
}
}
