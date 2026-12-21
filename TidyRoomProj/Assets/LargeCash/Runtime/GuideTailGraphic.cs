using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// The triangular pointer drawn after the source guide's rounded tip.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class GuideTailGraphic : MaskableGraphic {
    public bool pointUp;
    protected override void OnPopulateMesh(VertexHelper mesh){mesh.Clear();var r=rectTransform.rect;float sign=pointUp?1:-1;mesh.AddVert(new Vector2(r.xMin,-sign*r.height/2),color,Vector2.zero);mesh.AddVert(new Vector2(r.center.x,sign*r.height/2),color,Vector2.zero);mesh.AddVert(new Vector2(r.xMax,-sign*r.height/2),color,Vector2.zero);mesh.AddTriangle(0,1,2);}
}
}
