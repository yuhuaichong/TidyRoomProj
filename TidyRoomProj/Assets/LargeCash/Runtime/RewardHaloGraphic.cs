using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RewardHaloGraphic : MaskableGraphic {
    Material haloMaterial;
    protected override void OnEnable(){base.OnEnable();if(!haloMaterial){var shader=Resources.Load<Shader>("LargeCash/Shaders/SourceRewardHalo");if(shader)haloMaterial=new Material(shader);}material=haloMaterial;}
    protected override void OnDestroy(){if(haloMaterial)Destroy(haloMaterial);base.OnDestroy();}
    protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();var tint=(Color32)color;helper.AddVert(new Vector2(-224,-224),tint,new Vector2(0,0));helper.AddVert(new Vector2(-224,224),tint,new Vector2(0,1));helper.AddVert(new Vector2(224,224),tint,new Vector2(1,1));helper.AddVert(new Vector2(224,-224),tint,new Vector2(1,0));helper.AddTriangle(0,1,2);helper.AddTriangle(0,2,3);}
}
}
