using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RewardSparklesGraphic : MaskableGraphic {
    static readonly Vector2[] Shape={new Vector2(0,1),new Vector2(.25f,.25f),new Vector2(1,0),new Vector2(.25f,-.25f),new Vector2(0,-1),new Vector2(-.25f,-.25f),new Vector2(-1,0),new Vector2(-.25f,.25f)};
    public RectTransform money;public float time;
    protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();if(!money)return;for(int i=0;i<7;i++){float cycle=(.65f*time+i/7f)%1,alpha=Mathf.Sin(cycle*Mathf.PI),angle=i*Mathf.PI*2/7+.15f,size=(i%2==1?10:14)*alpha;var center=money.anchoredPosition+new Vector2(Mathf.Cos(angle)*(.49f*money.rect.width+15),Mathf.Sin(angle)*(.47f*money.rect.height+20));var tint=new Color32(255,237,166,(byte)Mathf.RoundToInt(230*alpha));int v=helper.currentVertCount;helper.AddVert(center,tint,Vector2.zero);foreach(var p in Shape)helper.AddVert(center+p*size,tint,Vector2.zero);for(int j=0;j<8;j++)helper.AddTriangle(v,v+1+j,v+1+(j+1)%8);}}
}
}
