using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "RewardPaperGraphic")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PrizeConfettiDrawing : MaskableGraphic {
    struct Tile {public float x,y,speed,phase,spin,size;public bool ribbon;public Color32 color;}
    Tile[] tiles;RectTransform regionEntry;float moment;
    public int TileTotal=>tiles?.Length??0;
    public void Prepare(RectTransform limits){regionEntry=limits;tiles=new Tile[78];var colorsEntry=new[]{new Color32(255,211,72,255),new Color32(255,102,145,255),new Color32(84,229,221,255),new Color32(185,146,255,255),new Color32(255,147,76,255)};
        for(int iEntry=0;iEntry<tiles.Length;iEntry++)tiles[iEntry]=new Tile{x=Random.value,y=1.12f*Random.value,speed=.13f+.13f*Random.value,phase=Random.value*Mathf.PI*2,spin=(Random.value>.5f?1:-1)*(1.4f+2*Random.value),size=8+6*Random.value,ribbon=iEntry%4==0,color=colorsEntry[iEntry%colorsEntry.Length]};SetVerticesDirty();}
    public void PhaseEntryEntry(float dtEntry,float passedEntry){if(tiles==null)return;moment=passedEntry;for(int iEntry=0;iEntry<tiles.Length;iEntry++){var pEntry=tiles[iEntry];pEntry.y-=dtEntry*pEntry.speed;if(pEntry.y<-.06f){pEntry.y=1.06f;pEntry.x=Random.value;}pEntry.phase+=dtEntry*pEntry.spin;tiles[iEntry]=pEntry;}SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper utility){utility.Clear();if(tiles==null||!regionEntry)return;foreach(var pEntry in tiles){float spreadEntryEntry=42*Mathf.Sin(Mathf.Min(moment/1.1f,1)*Mathf.PI);var middleEntry=new Vector2((pEntry.x-.5f)*regionEntry.rect.width+26*Mathf.Sin(pEntry.phase)+(pEntry.x-.5f)*spreadEntryEntry,(pEntry.y-.5f)*regionEntry.rect.height);float breadth=.42f*pEntry.size*(.18f+.82f*Mathf.Abs(Mathf.Cos(1.7f*pEntry.phase))),altitude=pEntry.size*(pEntry.ribbon?1.6f:.65f);var xEntry=new Vector2(Mathf.Cos(pEntry.phase),Mathf.Sin(pEntry.phase))*breadth;var yEntry=new Vector2(-Mathf.Sin(pEntry.phase),Mathf.Cos(pEntry.phase))*altitude;int vEntry=utility.currentVertCount;utility.AddVert(middleEntry-xEntry-yEntry,pEntry.color,Vector2.zero);utility.AddVert(middleEntry+xEntry-yEntry,pEntry.color,Vector2.zero);utility.AddVert(middleEntry+xEntry+yEntry,pEntry.color,Vector2.zero);utility.AddVert(middleEntry-xEntry+yEntry,pEntry.color,Vector2.zero);utility.AddTriangle(vEntry,vEntry+1,vEntry+2);utility.AddTriangle(vEntry,vEntry+2,vEntry+3);}}
}
}
