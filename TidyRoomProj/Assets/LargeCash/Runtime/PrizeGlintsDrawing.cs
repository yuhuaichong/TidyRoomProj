using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RewardSparklesGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PrizeGlintsDrawing : MaskableGraphic {
    static readonly Vector2[] ShapeEntry={new Vector2(0,1),new Vector2(.25f,.25f),new Vector2(1,0),new Vector2(.25f,-.25f),new Vector2(0,-1),new Vector2(-.25f,-.25f),new Vector2(-1,0),new Vector2(-.25f,.25f)};
    public RectTransform money;public float time;
    protected override void OnPopulateMesh(VertexHelper utility){utility.Clear();if(!money)return;for(int iEntry=0;iEntry<7;iEntry++){float cycleEntry=(.65f*time+iEntry/7f)%1,alphaEntry=Mathf.Sin(cycleEntry*Mathf.PI),angleEntry=iEntry*Mathf.PI*2/7+.15f,extent=(iEntry%2==1?10:14)*alphaEntry;var middleEntry=money.anchoredPosition+new Vector2(Mathf.Cos(angleEntry)*(.49f*money.rect.width+15),Mathf.Sin(angleEntry)*(.47f*money.rect.height+20));var shadeEntryEntry=new Color32(255,237,166,(byte)Mathf.RoundToInt(230*alphaEntry));int vEntry=utility.currentVertCount;utility.AddVert(middleEntry,shadeEntryEntry,Vector2.zero);foreach(var pEntry in ShapeEntry)utility.AddVert(middleEntry+pEntry*extent,shadeEntryEntry,Vector2.zero);for(int jEntry=0;jEntry<8;jEntry++)utility.AddTriangle(vEntry,vEntry+1+jEntry,vEntry+1+(jEntry+1)%8);}}
}
}
