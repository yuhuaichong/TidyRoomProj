using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Native equivalent of the source Graphics.roundRect used by the Free badge.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RoundedPanelGraphic : MaskableGraphic {
    public float radius=14;
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();var r=rectTransform.rect;float corner=Mathf.Min(radius,r.width/2,r.height/2);mesh.AddVert(r.center,color,Vector2.zero);
        for(int k=0;k<4;k++)for(int j=0;j<=8;j++){
            float angle=(k*90+j*90f/8)*Mathf.Deg2Rad;
            var center=new Vector2(k==0||k==3?r.xMax-corner:r.xMin+corner,k<2?r.yMax-corner:r.yMin+corner);
            mesh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*corner,color,Vector2.zero);
        }
        for(int i=1;i<=36;i++)mesh.AddTriangle(0,i,i==36?1:i+1);
    }
}
}
