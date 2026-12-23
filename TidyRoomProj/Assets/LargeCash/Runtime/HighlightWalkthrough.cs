using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
// Source: ringsNewbieGuide.js. Tapping the shade or focus advances once.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SpotlightGuide")]
public sealed class HighlightWalkthrough : MonoBehaviour {
    RectTransform baseEntry,destinationEntryEntry,tipEntry,pointerEntry,focusEntry,tailRectEntry;RectTransform[] shadesEntry;Text duplicate;WalkthroughTailDrawing tailEntry;
    Func<bool> presentEntry;Action tappedEntry,closedEntry;bool enabledEntry;float passedEntry;
    public string NotificationCode {get;private set;}
    public RectTransform TipEntry=>tipEntry;
    public RectTransform DestinationEntryEntry=>destinationEntryEntry;
    public RectTransform Pointer=>pointerEntry;
    public bool Enabled=>enabledEntry;
    public void Prepare(RectTransform destinationEntry,string codeEntry,Func<bool> checkPresent,Action onTapEntry,Action onDismiss){
        baseEntry=(RectTransform)transform;destinationEntryEntry=destinationEntry;presentEntry=checkPresent;tappedEntry=onTapEntry;closedEntry=onDismiss;NotificationCode=codeEntry;
        baseEntry.anchorMin=Vector2.zero;baseEntry.anchorMax=Vector2.one;baseEntry.offsetMin=baseEntry.offsetMax=Vector2.zero;
        var controlEntry=GetComponent<Button>();controlEntry.onClick.RemoveAllListeners();controlEntry.onClick.AddListener(TapEntryEntry);
        shadesEntry=new[]{"shade_top","shade_bottom","shade_left","shade_right"}.Select(titleEntry=>(RectTransform)GrandPayoutApplication.Locate(transform,titleEntry)).ToArray();
        focusEntry=(RectTransform)GrandPayoutApplication.Locate(transform,"focus");tipEntry=(RectTransform)GrandPayoutApplication.Locate(transform,"tip");
        tailRectEntry=(RectTransform)GrandPayoutApplication.Locate(tipEntry,"TipPointer");tailEntry=tailRectEntry.GetComponent<WalkthroughTailDrawing>();
        duplicate=GrandPayoutApplication.Locate(tipEntry,"copy").GetComponent<Text>();duplicate.text=SessionCopy.ReadEntry(codeEntry);duplicate.raycastTarget=false;
        pointerEntry=(RectTransform)GrandPayoutApplication.Locate(transform,"hand");foreach(var drawing in pointerEntry.GetComponentsInChildren<Graphic>())drawing.raycastTarget=false;
        foreach(var elementEntryEntryEntryEntry in GetComponentsInChildren<OriginElement>(true))elementEntryEntryEntryEntry.enabled=false;enabledEntry=true;Arrangement();
    }
    static void PlaceEntry(RectTransform rectEntry,float xEntry,float yEntry,float breadth,float altitude){rectEntry.gameObject.SetActive(breadth>0&&altitude>0);rectEntry.anchorMin=rectEntry.anchorMax=new Vector2(.5f,.5f);rectEntry.pivot=new Vector2(.5f,.5f);rectEntry.anchoredPosition=new Vector2(xEntry,yEntry);rectEntry.sizeDelta=new Vector2(Mathf.Max(0,breadth),Mathf.Max(0,altitude));}
    public void TapEntryEntry(){if(!enabledEntry)return;if(!SoundEntry()){DismissEntry();return;}var actionEntry=tappedEntry;DismissEntry();actionEntry?.Invoke();}
    bool SoundEntry()=>destinationEntryEntry&&destinationEntryEntry.gameObject.activeInHierarchy&&(presentEntry==null||presentEntry());
    void LateUpdate(){if(!enabledEntry)return;if(!SoundEntry()){DismissEntry();return;}passedEntry+=Time.unscaledDeltaTime;Arrangement();}
    void Arrangement(){
        if(!destinationEntryEntry||!baseEntry)return;var cornersEntry=new Vector3[4];destinationEntryEntry.GetWorldCorners(cornersEntry);for(int iEntry=0;iEntry<4;iEntry++)cornersEntry[iEntry]=baseEntry.InverseTransformPoint(cornersEntry[iEntry]);var rEntry=baseEntry.rect;
        float west=Mathf.Max(rEntry.xMin,cornersEntry[0].x-18),east=Mathf.Min(rEntry.xMax,cornersEntry[2].x+18),lowerEntry=Mathf.Max(rEntry.yMin,cornersEntry[0].y-18),upperEntry=Mathf.Min(rEntry.yMax,cornersEntry[2].y+18);
        if(east<=west||upperEntry<=lowerEntry){DismissEntry();return;}
        PlaceEntry(shadesEntry[0],rEntry.center.x,(rEntry.yMax+upperEntry)/2,rEntry.width,rEntry.yMax-upperEntry);PlaceEntry(shadesEntry[1],rEntry.center.x,(rEntry.yMin+lowerEntry)/2,rEntry.width,lowerEntry-rEntry.yMin);
        PlaceEntry(shadesEntry[2],(rEntry.xMin+west)/2,(upperEntry+lowerEntry)/2,west-rEntry.xMin,upperEntry-lowerEntry);PlaceEntry(shadesEntry[3],(rEntry.xMax+east)/2,(upperEntry+lowerEntry)/2,rEntry.xMax-east,upperEntry-lowerEntry);
        PlaceEntry(focusEntry,(west+east)/2,(lowerEntry+upperEntry)/2,east-west,upperEntry-lowerEntry);
        var usableEntry=Screen.safeArea;Vector2 lowEntry,highEntry;RectTransformUtility.ScreenPointToLocalPointInRectangle(baseEntry,usableEntry.min,null,out lowEntry);RectTransformUtility.ScreenPointToLocalPointInRectangle(baseEntry,usableEntry.max,null,out highEntry);
        float breadth=Mathf.Min(560,highEntry.x-lowEntry.x-48),belowEntry=lowerEntry-88,aboveEntry=upperEntry+88,yEntry=belowEntry>=lowEntry.y+82?belowEntry:aboveEntry;
        PlaceEntry(tipEntry,Mathf.Clamp((west+east)/2,lowEntry.x+breadth/2+12,highEntry.x-breadth/2-12),Mathf.Clamp(yEntry,lowEntry.y+82,highEntry.y-82),breadth,116);duplicate.rectTransform.sizeDelta=new Vector2(breadth-40,94);
        bool spotUp=tipEntry.anchoredPosition.y<(upperEntry+lowerEntry)/2;if(tailEntry.pointUp!=spotUp){tailEntry.pointUp=spotUp;tailEntry.SetVerticesDirty();}tailRectEntry.anchoredPosition=new Vector2(Mathf.Clamp((west+east)/2-tipEntry.anchoredPosition.x,-breadth/2+30,breadth/2-30),spotUp?67:-67);
        float halfBreadth=(pointerEntry.rect.width*Mathf.Cos(15*Mathf.Deg2Rad)+pointerEntry.rect.height*Mathf.Sin(15*Mathf.Deg2Rad))/2,halfAltitude=(pointerEntry.rect.height*Mathf.Cos(15*Mathf.Deg2Rad)+pointerEntry.rect.width*Mathf.Sin(15*Mathf.Deg2Rad))/2;
        pointerEntry.anchoredPosition=new Vector2(Mathf.Clamp(east-18,lowEntry.x+halfBreadth,highEntry.x-halfBreadth),Mathf.Clamp(lowerEntry+10+8*Mathf.Sin(passedEntry/1.6f*Mathf.PI*2),lowEntry.y+halfAltitude,highEntry.y-halfAltitude));pointerEntry.localEulerAngles=new Vector3(0,0,-15);
    }
    public void DismissEntry(){if(!enabledEntry)return;enabledEntry=false;var actionEntry=closedEntry;closedEntry=null;gameObject.SetActive(false);Destroy(gameObject);actionEntry?.Invoke();}
    void OnDestroy(){if(enabledEntry){enabledEntry=false;closedEntry?.Invoke();}}
}
}
