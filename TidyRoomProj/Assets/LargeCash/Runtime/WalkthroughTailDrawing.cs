using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// The triangular pointer drawn after the source guide's rounded tip.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "GuideTailGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WalkthroughTailDrawing : MaskableGraphic {
    public bool pointUp;
    protected override void OnPopulateMesh(VertexHelper geometry){geometry.Clear();var rEntry=rectTransform.rect;float signEntry=pointUp?1:-1;geometry.AddVert(new Vector2(rEntry.xMin,-signEntry*rEntry.height/2),color,Vector2.zero);geometry.AddVert(new Vector2(rEntry.center.x,signEntry*rEntry.height/2),color,Vector2.zero);geometry.AddVert(new Vector2(rEntry.xMax,-signEntry*rEntry.height/2),color,Vector2.zero);geometry.AddTriangle(0,1,2);}
}
}
