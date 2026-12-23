using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RewardHaloGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PrizeGlowDrawing : MaskableGraphic {
    Material glowSurface;
    protected override void OnEnable(){base.OnEnable();if(!glowSurface){var shaderEntry=Resources.Load<Shader>("LargeCash/Shaders/SourceRewardHalo");if(shaderEntry)glowSurface=new Material(shaderEntry);}material=glowSurface;}
    protected override void OnDestroy(){if(glowSurface)Destroy(glowSurface);base.OnDestroy();}
    protected override void OnPopulateMesh(VertexHelper utility){utility.Clear();var shadeEntryEntry=(Color32)color;utility.AddVert(new Vector2(-224,-224),shadeEntryEntry,new Vector2(0,0));utility.AddVert(new Vector2(-224,224),shadeEntryEntry,new Vector2(0,1));utility.AddVert(new Vector2(224,224),shadeEntryEntry,new Vector2(1,1));utility.AddVert(new Vector2(224,-224),shadeEntryEntry,new Vector2(1,0));utility.AddTriangle(0,1,2);utility.AddTriangle(0,2,3);}
}
}
