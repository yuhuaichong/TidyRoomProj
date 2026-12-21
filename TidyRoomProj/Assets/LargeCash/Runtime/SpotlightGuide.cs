using System;
using UnityEngine;
using UnityEngine.UI;
namespace LargeCash {
// Source: ringsNewbieGuide.js. Tapping the shade or focus advances once.
public sealed class SpotlightGuide : MonoBehaviour {
    RectTransform root,target,tip,hand,focus,tailRect;RectTransform[] shades;Text copy;GuideTailGraphic tail;
    Func<bool> current;Action tapped,closed;bool active;float elapsed;
    public string MessageKey {get;private set;}
    public RectTransform Tip=>tip;
    public RectTransform Target=>target;
    public RectTransform Hand=>hand;
    public bool Active=>active;
    public void Initialize(RectTransform destination,string key,Func<bool> isCurrent,Action onTap,Action onClose){
        root=(RectTransform)transform;target=destination;current=isCurrent;tapped=onTap;closed=onClose;MessageKey=key;
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var canvas=gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=500;gameObject.AddComponent<GraphicRaycaster>();
        var hit=ImageAt(root);hit.color=Color.clear;var button=gameObject.AddComponent<Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;button.onClick.AddListener(Tap);
        shades=new RectTransform[4];string[] names={"shade_top","shade_bottom","shade_left","shade_right"};
        for(int i=0;i<4;i++){shades[i]=(RectTransform)LargeCashApp.Find(transform,names[i]);var image=ImageAt(shades[i]);image.color=new Color32(19,37,59,165);image.raycastTarget=false;}
        focus=(RectTransform)LargeCashApp.Find(transform,"focus");var outline=focus.gameObject.AddComponent<GuideFrameGraphic>();outline.color=new Color32(255,214,108,255);outline.raycastTarget=false;
        tip=(RectTransform)LargeCashApp.Find(transform,"tip");var plate=tip.gameObject.AddComponent<RoundedPanelGraphic>();plate.radius=26;plate.color=new Color32(255,247,225,255);plate.raycastTarget=false;
        var edgeNode=new GameObject("TipBorder",typeof(RectTransform),typeof(GuideFrameGraphic));edgeNode.transform.SetParent(tip,false);var edgeRect=edgeNode.GetComponent<RectTransform>();edgeRect.anchorMin=Vector2.zero;edgeRect.anchorMax=Vector2.one;edgeRect.offsetMin=edgeRect.offsetMax=Vector2.zero;
        var edge=edgeNode.GetComponent<GuideFrameGraphic>();edge.radius=26;edge.thickness=2;edge.color=new Color32(236,179,66,255);edge.raycastTarget=false;
        var tailNode=new GameObject("TipPointer",typeof(RectTransform),typeof(GuideTailGraphic));tailNode.transform.SetParent(tip,false);tailRect=tailNode.GetComponent<RectTransform>();tailRect.sizeDelta=new Vector2(24,18);tail=tailNode.GetComponent<GuideTailGraphic>();tail.color=new Color32(255,247,225,255);tail.raycastTarget=false;
        copy=LargeCashApp.Find(tip,"copy").GetComponent<Text>();copy.text=GameText.Get(key);copy.raycastTarget=false;
        hand=(RectTransform)LargeCashApp.Find(transform,"hand");foreach(var graphic in hand.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
        foreach(var widget in GetComponentsInChildren<SourceWidget>(true))widget.enabled=false;active=true;Layout();
    }
    static void Place(RectTransform rect,float x,float y,float width,float height){rect.gameObject.SetActive(width>0&&height>0);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(Mathf.Max(0,width),Mathf.Max(0,height));}
    static Image ImageAt(RectTransform node){var image=node.GetComponent<Image>();if(!image)image=node.gameObject.AddComponent<Image>();return image;}
    public void Tap(){if(!active)return;if(!Valid()){Close();return;}var action=tapped;Close();action?.Invoke();}
    bool Valid()=>target&&target.gameObject.activeInHierarchy&&(current==null||current());
    void LateUpdate(){if(!active)return;if(!Valid()){Close();return;}elapsed+=Time.unscaledDeltaTime;Layout();}
    void Layout(){
        if(!target||!root)return;var corners=new Vector3[4];target.GetWorldCorners(corners);for(int i=0;i<4;i++)corners[i]=root.InverseTransformPoint(corners[i]);var r=root.rect;
        float left=Mathf.Max(r.xMin,corners[0].x-18),right=Mathf.Min(r.xMax,corners[2].x+18),bottom=Mathf.Max(r.yMin,corners[0].y-18),top=Mathf.Min(r.yMax,corners[2].y+18);
        if(right<=left||top<=bottom){Close();return;}
        Place(shades[0],r.center.x,(r.yMax+top)/2,r.width,r.yMax-top);Place(shades[1],r.center.x,(r.yMin+bottom)/2,r.width,bottom-r.yMin);
        Place(shades[2],(r.xMin+left)/2,(top+bottom)/2,left-r.xMin,top-bottom);Place(shades[3],(r.xMax+right)/2,(top+bottom)/2,r.xMax-right,top-bottom);
        Place(focus,(left+right)/2,(bottom+top)/2,right-left,top-bottom);
        var safe=Screen.safeArea;Vector2 low,high;RectTransformUtility.ScreenPointToLocalPointInRectangle(root,safe.min,null,out low);RectTransformUtility.ScreenPointToLocalPointInRectangle(root,safe.max,null,out high);
        float width=Mathf.Min(560,high.x-low.x-48),below=bottom-88,above=top+88,y=below>=low.y+82?below:above;
        Place(tip,Mathf.Clamp((left+right)/2,low.x+width/2+12,high.x-width/2-12),Mathf.Clamp(y,low.y+82,high.y-82),width,116);copy.rectTransform.sizeDelta=new Vector2(width-40,94);
        bool pointUp=tip.anchoredPosition.y<(top+bottom)/2;if(tail.pointUp!=pointUp){tail.pointUp=pointUp;tail.SetVerticesDirty();}tailRect.anchoredPosition=new Vector2(Mathf.Clamp((left+right)/2-tip.anchoredPosition.x,-width/2+30,width/2-30),pointUp?67:-67);
        float halfWidth=(hand.rect.width*Mathf.Cos(15*Mathf.Deg2Rad)+hand.rect.height*Mathf.Sin(15*Mathf.Deg2Rad))/2,halfHeight=(hand.rect.height*Mathf.Cos(15*Mathf.Deg2Rad)+hand.rect.width*Mathf.Sin(15*Mathf.Deg2Rad))/2;
        hand.anchoredPosition=new Vector2(Mathf.Clamp(right-18,low.x+halfWidth,high.x-halfWidth),Mathf.Clamp(bottom+10+8*Mathf.Sin(elapsed/1.6f*Mathf.PI*2),low.y+halfHeight,high.y-halfHeight));hand.localEulerAngles=new Vector3(0,0,-15);
    }
    public void Close(){if(!active)return;active=false;var action=closed;closed=null;gameObject.SetActive(false);Destroy(gameObject);action?.Invoke();}
    void OnDestroy(){if(active){active=false;closed?.Invoke();}}
}
}
