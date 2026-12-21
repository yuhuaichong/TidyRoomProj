using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// The source guide draws a rounded outline with Graphics.roundRect.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class GuideFrameGraphic : MaskableGraphic {
    public float radius=24,thickness=4;
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();var r=rectTransform.rect;float corner=Mathf.Min(radius,r.width/4,r.height/4),line=Mathf.Min(thickness,r.width/2,r.height/2);
        for(int k=0;k<4;k++)for(int j=0;j<=8;j++){
            float angle=(k*90+j*90f/8)*Mathf.Deg2Rad;var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var center=new Vector2(k==0||k==3?r.xMax-corner:r.xMin+corner,k<2?r.yMax-corner:r.yMin+corner);
            mesh.AddVert(center+direction*corner,color,Vector2.zero);mesh.AddVert(center+direction*Mathf.Max(0,corner-line),color,Vector2.zero);
        }
        for(int i=0;i<36;i++){int next=(i+1)%36;mesh.AddTriangle(i*2,next*2,i*2+1);mesh.AddTriangle(next*2,next*2+1,i*2+1);}
    }
}
}
