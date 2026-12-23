using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// The source guide draws a rounded outline with Graphics.roundRect.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "GuideFrameGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WalkthroughCycleDrawing : MaskableGraphic {
    public float radius=24,thickness=4;
    protected override void OnPopulateMesh(VertexHelper geometry){
        geometry.Clear();var rEntry=rectTransform.rect;float cornerEntry=Mathf.Min(radius,rEntry.width/4,rEntry.height/4),lineEntry=Mathf.Min(thickness,rEntry.width/2,rEntry.height/2);
        for(int kEntry=0;kEntry<4;kEntry++)for(int jEntry=0;jEntry<=8;jEntry++){
            float angleEntry=(kEntry*90+jEntry*90f/8)*Mathf.Deg2Rad;var bearing=new Vector2(Mathf.Cos(angleEntry),Mathf.Sin(angleEntry));
            var middleEntry=new Vector2(kEntry==0||kEntry==3?rEntry.xMax-cornerEntry:rEntry.xMin+cornerEntry,kEntry<2?rEntry.yMax-cornerEntry:rEntry.yMin+cornerEntry);
            geometry.AddVert(middleEntry+bearing*cornerEntry,color,Vector2.zero);geometry.AddVert(middleEntry+bearing*Mathf.Max(0,cornerEntry-lineEntry),color,Vector2.zero);
        }
        for(int iEntry=0;iEntry<36;iEntry++){int following=(iEntry+1)%36;geometry.AddTriangle(iEntry*2,following*2,iEntry*2+1);geometry.AddTriangle(following*2,following*2+1,iEntry*2+1);}
    }
}
}
