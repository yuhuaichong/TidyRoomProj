using UnityEngine;
namespace LxHdCode {
// Only data-dependent height deltas move the authored content; base positions live in the prefab.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "WithdrawContentReflow")]
public sealed class RedeemBodyArrange : MonoBehaviour {
    public RectTransform content,viewport,optionsRoot;
    public RectTransform[] followers;
    public Vector2[] positions,sizes;
    public float rowStride=190,authoredRows=2,contentHeight=1210;
    public float[] conditionWeights={0,.5f,1};
    public void CapturePreparedArrangement(){positions=new Vector2[followers.Length];sizes=new Vector2[followers.Length];for(int iEntry=0;iEntry<followers.Length;iEntry++){positions[iEntry]=followers[iEntry].anchoredPosition;sizes[iEntry]=followers[iEntry].sizeDelta;}}
    public void Use(int optionTotal,float conditionExtraEntry){
        float extraEntry=rowStride*Mathf.Max(0,Mathf.CeilToInt(optionTotal/2f)-authoredRows);
        for(int iEntry=0;iEntry<followers.Length;iEntry++){
            followers[iEntry].anchoredPosition=positions[iEntry]-Vector2.up*(extraEntry+conditionExtraEntry*conditionWeights[iEntry]);
            if(iEntry==1)followers[iEntry].sizeDelta=sizes[iEntry]+Vector2.up*conditionExtraEntry;
        }
        content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(viewport.rect.height,contentHeight+extraEntry+conditionExtraEntry));
        content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y,0,Mathf.Max(0,content.rect.height-viewport.rect.height)));
    }
}
}
