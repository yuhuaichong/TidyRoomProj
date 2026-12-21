using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RewardPaperGraphic : MaskableGraphic {
    struct Piece {public float x,y,speed,phase,spin,size;public bool ribbon;public Color32 color;}
    Piece[] pieces;RectTransform area;float time;
    public int PieceCount=>pieces?.Length??0;
    public void Initialize(RectTransform bounds){area=bounds;pieces=new Piece[78];var colors=new[]{new Color32(255,211,72,255),new Color32(255,102,145,255),new Color32(84,229,221,255),new Color32(185,146,255,255),new Color32(255,147,76,255)};
        for(int i=0;i<pieces.Length;i++)pieces[i]=new Piece{x=Random.value,y=1.12f*Random.value,speed=.13f+.13f*Random.value,phase=Random.value*Mathf.PI*2,spin=(Random.value>.5f?1:-1)*(1.4f+2*Random.value),size=8+6*Random.value,ribbon=i%4==0,color=colors[i%colors.Length]};SetVerticesDirty();}
    public void Step(float dt,float elapsed){if(pieces==null)return;time=elapsed;for(int i=0;i<pieces.Length;i++){var p=pieces[i];p.y-=dt*p.speed;if(p.y<-.06f){p.y=1.06f;p.x=Random.value;}p.phase+=dt*p.spin;pieces[i]=p;}SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();if(pieces==null||!area)return;foreach(var p in pieces){float spread=42*Mathf.Sin(Mathf.Min(time/1.1f,1)*Mathf.PI);var center=new Vector2((p.x-.5f)*area.rect.width+26*Mathf.Sin(p.phase)+(p.x-.5f)*spread,(p.y-.5f)*area.rect.height);float width=.42f*p.size*(.18f+.82f*Mathf.Abs(Mathf.Cos(1.7f*p.phase))),height=p.size*(p.ribbon?1.6f:.65f);var x=new Vector2(Mathf.Cos(p.phase),Mathf.Sin(p.phase))*width;var y=new Vector2(-Mathf.Sin(p.phase),Mathf.Cos(p.phase))*height;int v=helper.currentVertCount;helper.AddVert(center-x-y,p.color,Vector2.zero);helper.AddVert(center+x-y,p.color,Vector2.zero);helper.AddVert(center+x+y,p.color,Vector2.zero);helper.AddVert(center-x+y,p.color,Vector2.zero);helper.AddTriangle(v,v+1,v+2);helper.AddTriangle(v,v+2,v+3);}}
}
}
