using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// 750-wide portrait layout. The destination places orders/tray in design y=118..294.
public sealed class CommercialHudLayout : MonoBehaviour {
    public const float ReservedHeight=294;
    RectTransform root;
    public void Initialize(LargeCashApp app){
        root=app.GameView;
        PopupPanelLayout.DisableWidgets(root);
        ClearAncestors("nav_left_bg");ClearAncestors("withdraw_btn");
        Place((RectTransform)LargeCashApp.Find(root,"nav_left_bg"),229,40,344,68);
        ClearImage("nav_left_bg");
        var wallet=LargeCashApp.Find(root,"icon") as RectTransform;if(wallet)Place(wallet,86,40,42,42);
        var money=LargeCashApp.Find(root,"money_text").GetComponent<Text>();
        Place(money.rectTransform,200,40,150,54);money.resizeTextForBestFit=true;money.resizeTextMinSize=24;money.resizeTextMaxSize=38;
        var withdraw=LargeCashApp.Find(root,"withdraw_btn") as RectTransform;Place(withdraw,345,40,128,58);
        if(withdraw.TryGetComponent<Image>(out var withdrawImage))withdrawImage.color=Color.white;
        var caption=LargeCashApp.Find(withdraw,"withdraw_text").GetComponent<Text>();
        caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;caption.rectTransform.offsetMin=new Vector2(6,4);caption.rectTransform.offsetMax=new Vector2(-6,-4);
        caption.resizeTextForBestFit=true;caption.resizeTextMinSize=16;caption.resizeTextMaxSize=23;
        var goal=LargeCashApp.Find(root,"nav_right_bg") as RectTransform;Place(goal,536,40,226,68);ClearImage("nav_right_bg");
        var goalText=LargeCashApp.Find(root,"pop_text").GetComponent<Text>();goalText.rectTransform.anchorMin=Vector2.zero;goalText.rectTransform.anchorMax=Vector2.one;goalText.rectTransform.offsetMin=new Vector2(3,3);goalText.rectTransform.offsetMax=new Vector2(-3,-3);goalText.resizeTextForBestFit=true;goalText.resizeTextMinSize=16;goalText.resizeTextMaxSize=20;
        Fit("btn_set",28,40,52,52,true);
        Fit("btn_change",716,40,52,52,true);
        var level=LargeCashApp.Find(root,"txt_level").GetComponent<Text>();
        Place(level.rectTransform,96,98,174,34);level.fontSize=28;
        level.resizeTextForBestFit=true;level.resizeTextMinSize=20;level.resizeTextMaxSize=28;
        var track=LargeCashApp.Find(root,"barrage_track_0") as RectTransform;
        if(track){
            Place(track,399,98,410,28);
            foreach(var image in track.GetComponentsInChildren<Image>(true))if(!image.name.StartsWith("icon_barrage"))image.color=Color.clear;
            foreach(string name in new[]{"lbl_barrage_0","lbl_barrage_next"}){var node=LargeCashApp.Find(track,name);if(!node)continue;var text=node.GetComponent<Text>();var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(0,.5f);rect.anchoredPosition=new Vector2(-179,0);rect.sizeDelta=new Vector2(366,28);text.fontSize=18;}
            foreach(string name in new[]{"icon_barrage_0","icon_barrage_next"}){var rect=LargeCashApp.Find(track,name) as RectTransform;if(rect){rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(-193,0);rect.sizeDelta=new Vector2(18,18);}}
        }
        OutlineText("money_text");OutlineText("txt_level");OutlineText("pop_text");
        // Original decorative plates remain in their old containers after the live controls move.
        foreach(Transform child in root){switch(child.name){
            case "nav_left_bg":case "icon":case "money_text":case "withdraw_btn":case "nav_right_bg":
            case "btn_set":case "btn_change":case "txt_level":case "barrage_track_0":case "big_barrage_panel":break;
            default:child.gameObject.SetActive(false);break;
        }}
    }
    void Fit(string name,float x,float y,float width,float height,bool transparent){
        var rect=LargeCashApp.Find(root,name) as RectTransform;if(!rect)return;
        var size=rect.rect.size;
        rect.SetParent(root,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=new Vector2(x,-y);
        rect.localScale=Vector3.one*Mathf.Min(width/Mathf.Max(1,size.x),height/Mathf.Max(1,size.y));
        if(transparent&&rect.TryGetComponent<Image>(out var image))image.color=Color.clear;
    }
    void Place(RectTransform rect,float x,float y,float width,float height){
        rect.SetParent(root,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(.5f,.5f);
        rect.localScale=Vector3.one;rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
    }
    void OutlineText(string name){var node=LargeCashApp.Find(root,name);if(!node)return;var outline=node.GetComponent<Outline>()??node.gameObject.AddComponent<Outline>();outline.effectColor=new Color(1,1,1,.85f);outline.effectDistance=new Vector2(1.1f,-1.1f);}
    void ClearImage(string name){var node=LargeCashApp.Find(root,name);if(node&&node.TryGetComponent<Image>(out var image))image.color=Color.clear;}
    void ClearAncestors(string name){var node=LargeCashApp.Find(root,name);for(var t=node?node.parent:null;t&&t!=root;t=t.parent)if(t.TryGetComponent<Image>(out var image))image.color=Color.clear;}
}
}
