using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// Native equivalent of the source Graphics.roundRect used by the Free badge.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoundedPanelGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CurvedPaneDrawing : MaskableGraphic {
    public float radius=14;
    protected override void OnPopulateMesh(VertexHelper geometry){
        geometry.Clear();var rEntry=rectTransform.rect;float cornerEntry=Mathf.Min(radius,rEntry.width/2,rEntry.height/2);geometry.AddVert(rEntry.center,color,Vector2.zero);
        for(int kEntry=0;kEntry<4;kEntry++)for(int jEntry=0;jEntry<=8;jEntry++){
            float angleEntry=(kEntry*90+jEntry*90f/8)*Mathf.Deg2Rad;
            var middleEntry=new Vector2(kEntry==0||kEntry==3?rEntry.xMax-cornerEntry:rEntry.xMin+cornerEntry,kEntry<2?rEntry.yMax-cornerEntry:rEntry.yMin+cornerEntry);
            geometry.AddVert(middleEntry+new Vector2(Mathf.Cos(angleEntry),Mathf.Sin(angleEntry))*cornerEntry,color,Vector2.zero);
        }
        for(int iEntry=1;iEntry<=36;iEntry++)geometry.AddTriangle(0,iEntry,iEntry==36?1:iEntry+1);
    }
}
}
