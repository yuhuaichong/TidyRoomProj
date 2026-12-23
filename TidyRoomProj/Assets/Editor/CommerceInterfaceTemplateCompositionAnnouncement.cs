using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace LxHdCode.EditorTools
{
public static partial class CommerceInterfaceTemplateComposition {
    public static void ComposePlatformAnnouncementDirector(){var baseEntry=new GameObject("NativeRoomNotice",typeof(ChamberAnnouncement));PrefabUtility.SaveAsPrefabAsset(baseEntry,"Assets/Resources/Views/NativeRoomNotice.prefab");Object.DestroyImmediate(baseEntry);AssetDatabase.SaveAssets();}
    public static void ComposeAnnouncement(){
        var baseEntry=new GameObject("RoomNotice",typeof(ChamberAnnouncement));var surfaceEntry=ElementEntry("NoticeCanvas",baseEntry.transform,typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(ChamberAnnouncementPanel));surfaceEntry.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;surfaceEntry.GetComponent<Canvas>().sortingOrder=1000;var scalerEntry=surfaceEntry.GetComponent<CanvasScaler>();scalerEntry.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scalerEntry.referenceResolution=new Vector2(750,1334);scalerEntry.matchWidthOrHeight=0;
        var maskEntry=ElementEntry("Backdrop",surfaceEntry,typeof(Image));StretchEntry(maskEntry);maskEntry.GetComponent<Image>().color=new Color(0,0,0,.55f);
        var pane=PlateEntry("NoticePanel",surfaceEntry,Color.white,24);pane.sizeDelta=new Vector2(650,560);VerticalEntry(pane,36,24);pane.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;Adapt(pane,surfaceEntry);
        var panelEntry=surfaceEntry.GetComponent<ChamberAnnouncementPanel>();var inkEntry=new Color32(45,55,60,255);panelEntry.title=Caption("Title",pane,40,inkEntry);panelEntry.title.text="须知";panelEntry.description=Caption("Description",pane,28,inkEntry);panelEntry.description.text="点击“同意”即表示接受服务条款，并确认已阅读隐私政策。";
        foreach(var copyEntry in new[]{panelEntry.title,panelEntry.description})copyEntry.font=Resources.Load<Font>("Fonts/NotoSansSC-Black");
        Text Control(string titleEntry,string legend,Color tintEntry){var rEntry=ElementEntry(titleEntry,pane,typeof(Image),typeof(Button));Altitude(rEntry,64);rEntry.GetComponent<Image>().color=tintEntry;var captionEntry=Caption("Caption",rEntry,28,Color.white);captionEntry.font=panelEntry.title.font;captionEntry.text=legend;captionEntry.alignment=TextAnchor.MiddleCenter;StretchEntry(captionEntry.rectTransform);return captionEntry;}
        panelEntry.termsCaption=Control("Terms","服务条款",new Color32(35,117,164,255));panelEntry.terms=panelEntry.termsCaption.transform.parent.GetComponent<Button>();panelEntry.privacyCaption=Control("Privacy","隐私政策",new Color32(35,117,164,255));panelEntry.privacy=panelEntry.privacyCaption.transform.parent.GetComponent<Button>();panelEntry.agreeCaption=Control("Agree","同意",new Color32(0,150,136,255));panelEntry.agree=panelEntry.agreeCaption.transform.parent.GetComponent<Button>();
        var eventsEntry=new GameObject("NoticeEventSystem",typeof(EventSystem),typeof(StandaloneInputModule));eventsEntry.transform.SetParent(surfaceEntry,false);panelEntry.eventSystem=eventsEntry.GetComponent<EventSystem>();baseEntry.GetComponent<ChamberAnnouncement>().view=panelEntry;
        PrefabUtility.SaveAsPrefabAsset(baseEntry,"Assets/Resources/Views/RoomNotice.prefab");Object.DestroyImmediate(baseEntry);AssetDatabase.SaveAssets();
    }
}

}
