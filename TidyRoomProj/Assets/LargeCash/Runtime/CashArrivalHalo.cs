using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
public sealed class CashArrivalHalo : MaskableGraphic {
    protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();const int steps=48;for(int i=0;i<=steps;i++){float a=i*2*Mathf.PI/steps;var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));helper.AddVert(direction*22.5f,color,Vector2.zero);helper.AddVert(direction*25.5f,color,Vector2.zero);if(i>0){int v=2*i;helper.AddTriangle(v-2,v-1,v);helper.AddTriangle(v-1,v+1,v);}}}
}
}
