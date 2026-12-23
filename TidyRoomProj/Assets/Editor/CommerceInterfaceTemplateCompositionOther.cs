using System;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace LxHdCode.EditorTools
{
public static partial class CommerceInterfaceTemplateComposition {
    const string Panels="Assets/LargeCash/Resources/LargeCash/Views/";
    const string ElementsEntry="Assets/LargeCash/Resources/LargeCash/Elements/";
    static RectTransform ElementEntry(string titleEntry,Transform ownerEntryEntry,params Type[] typesEntry){var goEntry=new GameObject(titleEntry,new[]{typeof(RectTransform)}.Concat(typesEntry).ToArray());goEntry.transform.SetParent(ownerEntryEntry,false);return goEntry.GetComponent<RectTransform>();}
    static TEntry Append<TEntry>(GameObject goEntry) where TEntry:Component{var entryEntryEntry=goEntry.GetComponent<TEntry>();return entryEntryEntry?entryEntryEntry:goEntry.AddComponent<TEntry>();}
    static void StretchEntry(RectTransform rectEntry){rectEntry.anchorMin=Vector2.zero;rectEntry.anchorMax=Vector2.one;rectEntry.offsetMin=rectEntry.offsetMax=Vector2.zero;}
    static void Altitude(Transform elementEntryEntryEntry,float altitude){var eEntry=Append<LayoutElement>(elementEntryEntryEntry.gameObject);eEntry.preferredHeight=altitude;}
    static VerticalLayoutGroup VerticalEntry(Transform elementEntryEntryEntry,int paddingEntry=0,float gapEntry=12){var vEntry=Append<VerticalLayoutGroup>(elementEntryEntryEntry.gameObject);vEntry.padding=new RectOffset(paddingEntry,paddingEntry,paddingEntry,paddingEntry);vEntry.spacing=gapEntry;vEntry.childAlignment=TextAnchor.UpperCenter;vEntry.childControlHeight=vEntry.childControlWidth=true;vEntry.childForceExpandHeight=false;vEntry.childForceExpandWidth=true;return vEntry;}
    static Text Caption(string titleEntry,Transform ownerEntryEntry,int extent,Color tintEntry){var rEntry=ElementEntry(titleEntry,ownerEntryEntry,typeof(Text));var tEntry=rEntry.GetComponent<Text>();tEntry.font=Resources.Load<Font>("LargeCash/Fonts/yuanti/YuantiScBold");if(!tEntry.font)tEntry.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tEntry.fontSize=extent;tEntry.color=tintEntry;tEntry.raycastTarget=false;tEntry.horizontalOverflow=HorizontalWrapMode.Wrap;tEntry.verticalOverflow=VerticalWrapMode.Overflow;return tEntry;}
    static RectTransform PlateEntry(string titleEntry,Transform ownerEntryEntry,Color tintEntry,float radiusEntry){var rEntry=ElementEntry(titleEntry,ownerEntryEntry,typeof(CurvedPaneDrawing));var gEntry=rEntry.GetComponent<CurvedPaneDrawing>();gEntry.color=tintEntry;gEntry.radius=radiusEntry;gEntry.raycastTarget=false;return rEntry;}
    static void Adapt(RectTransform pane,RectTransform baseEntry){var fEntry=Append<TemplateFrameAdapt>(pane.gameObject);fEntry.viewport=baseEntry;}
    static void PersistElement(RectTransform elementEntry,string titleEntry){Directory.CreateDirectory(ElementsEntry);OffsetEntry(elementEntry.gameObject);PrefabUtility.SaveAsPrefabAsset(elementEntry.gameObject,ElementsEntry+titleEntry+".prefab");Object.DestroyImmediate(elementEntry.gameObject);}
    public static void ComposeOtherInterface(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before authoring remaining UI");
        foreach(var guidEntry in AssetDatabase.FindAssets("t:Prefab",new[]{Panels.TrimEnd('/')})){
            var routeEntry=AssetDatabase.GUIDToAssetPath(guidEntry);if(routeEntry.EndsWith("LargeCashRoot.prefab"))continue;
            var goEntry=PrefabUtility.LoadPrefabContents(routeEntry);
            try{
                if(goEntry.GetComponent<TemplateInterfacePanel>())continue;
                foreach(var wEntry in goEntry.GetComponentsInChildren<OriginElement>(true).Where(wEntry=>wEntry.enabled))wEntry.Use();
                foreach(var wEntry in goEntry.GetComponentsInChildren<OriginElement>(true))Object.DestroyImmediate(wEntry);
                var titleEntry=Path.GetFileNameWithoutExtension(routeEntry);
                if(OriginPopupDisplay.ContainsMask(titleEntry)){
                    var maskEntry=ElementEntry("SourceModalMask",goEntry.transform,typeof(Image),typeof(Button),typeof(DisplayBackground));StretchEntry(maskEntry);maskEntry.SetAsFirstSibling();maskEntry.GetComponent<Image>().color=new Color(0,0,0,.7f);maskEntry.GetComponent<Button>().transition=Selectable.Transition.None;
                    Append<OriginPopupDisplay>(goEntry);Append<CanvasGroup>(goEntry);
                }
                switch(titleEntry){
                    case "ringsWithMoodView_v2":ComposeRedeem(goEntry);Append<RedeemPane>(goEntry);Append<RedemptionOrganizer>(goEntry);break;
                    case "ringsCashArrowSetView":ComposeWallet(goEntry);Append<RedemptionWalletPane>(goEntry);break;
                    case "ringsCashArrowCheckView":ComposeApprove(goEntry);Append<RedemptionApprovePane>(goEntry);break;
                    case "ringsWithdrawGateGuide":ComposeVoucher(goEntry);Append<RedemptionVoucherPane>(goEntry);break;
                    case "ringsArrowTaskItem":Altitude(goEntry.transform,155);break;
                    case "ringsArrowTaskPopup":ComposeMission(goEntry);Append<MissionPane>(goEntry);break;
                    case "ringsArrowSettleRewardView":ComposePrize(goEntry);Append<PrizeDisplay>(goEntry);Append<PrizeFestivity>(goEntry);break;
                    case "ringsNewbieGuide":ComposeWalkthrough(goEntry);Append<HighlightWalkthrough>(goEntry);break;
                    case "ringsCashBanner":ComposeBanner(goEntry);Append<WelcomePayoutBanner>(goEntry);break;
                }
                foreach(var tEntry in goEntry.GetComponentsInChildren<Transform>(true)){
                    if(tEntry.TryGetComponent<Graphic>(out var drawing)&&(tEntry.name.StartsWith("btn_")||new[]{"mask","close","nav_left_bg","sound_toggle_knob","sound_toggle_mark","vibrate_toggle_knob","vibrate_toggle_mark","img_channel_select_overlay","lbl_privacy_new","img_input_account_bg","panel","btn"}.Contains(tEntry.name))){if(!tEntry.GetComponent<Selectable>()||tEntry.GetComponent<Button>()){var bEntry=Append<Button>(tEntry.gameObject);bEntry.targetGraphic=drawing;}}
                    if(tEntry.name=="block_panel"||tEntry.name=="bg")Append<CanvasGroup>(tEntry.gameObject);
                }
                OffsetEntry(goEntry);PrefabUtility.SaveAsPrefabAsset(goEntry,routeEntry);
            }finally{PrefabUtility.UnloadPrefabContents(goEntry);}
        }
        ComposeVisuals();
        var baseEntry=PrefabUtility.LoadPrefabContents(Panels+"LargeCashRoot.prefab");
        try{
            var panelEntry=baseEntry.GetComponent<CommerceSurfacePanel>();
            var fxEntry=ElementEntry("CashRewardFeedback",panelEntry.overlayRoot,typeof(Canvas));StretchEntry(fxEntry);fxEntry.GetComponent<Canvas>().overrideSorting=true;fxEntry.GetComponent<Canvas>().sortingOrder=900;
            var pendingEntry=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Panels+"WaitingOverlay.prefab"),baseEntry.scene);pendingEntry.transform.SetParent(panelEntry.overlayRoot,false);pendingEntry.SetActive(false);panelEntry.waiting=pendingEntry.GetComponent<PendingLayer>();
            PrefabUtility.SaveAsPrefabAsset(baseEntry,Panels+"LargeCashRoot.prefab");
        }finally{PrefabUtility.UnloadPrefabContents(baseEntry);}
        AssetDatabase.SaveAssets();
        File.WriteAllText("../Analysis/LargeCashPrefabOtherUi.json","{\"authored\":true,\"modules\":[\"withdraw\",\"account\",\"confirm\",\"receipt\",\"task\",\"reward\",\"guide\",\"banner\",\"feedback\",\"modal\"]}");
    }
    static Transform Locate(GameObject goEntry,string titleEntry)=>GrandPayoutApplication.Locate(goEntry.transform,titleEntry);
    static void ComposeRedeem(GameObject goEntry){
        var bodyEntryEntry=(RectTransform)Locate(goEntry,"content");var frameEntry=(RectTransform)Locate(goEntry,"view");var scrollEntryEntry=Append<ScrollRect>(Locate(goEntry,"scroll_view").gameObject);scrollEntryEntry.content=bodyEntryEntry;scrollEntryEntry.viewport=frameEntry;scrollEntryEntry.horizontal=false;scrollEntryEntry.vertical=true;scrollEntryEntry.scrollSensitivity=35;scrollEntryEntry.movementType=ScrollRect.MovementType.Clamped;Append<RectMask2D>(frameEntry.gameObject);var hitEntry=Append<Image>(frameEntry.gameObject);hitEntry.color=Color.clear;
        Append<DisplayBackground>(Locate(goEntry,"bg").gameObject);
        var chosen=(RectTransform)Locate(goEntry,"tpl_option_selected");var normalEntry=(RectTransform)Locate(goEntry,"tpl_option_normal");
        for(int iEntry=0;iEntry<4;iEntry++){var rEntry=Object.Instantiate(normalEntry,normalEntry.parent);rEntry.name="option_"+iEntry;rEntry.gameObject.SetActive(true);rEntry.anchoredPosition=new Vector2(chosen.anchoredPosition.x+iEntry%2*(normalEntry.anchoredPosition.x-chosen.anchoredPosition.x),chosen.anchoredPosition.y-iEntry/2*190);GrandPayoutApplication.CopyOn(rEntry,"amount",new[]{"$500.00","$1,000.00","$2,500.00","$5,000.00"}[iEntry]);Append<Button>(rEntry.gameObject);Append<Outline>(GrandPayoutApplication.Locate(rEntry,"amount").gameObject).enabled=false;}
        chosen.gameObject.SetActive(false);normalEntry.gameObject.SetActive(false);
        foreach(var pairEntryEntry in new[]{("explain_title_bg",-770f),("explain_panel_bg",-940f),("btn_withdraw",-1130f)}){var rectEntry=(RectTransform)Locate(goEntry,pairEntryEntry.Item1);rectEntry.anchoredPosition=new Vector2(rectEntry.anchoredPosition.x,pairEntryEntry.Item2);}
        var arrange=Append<RedeemBodyArrange>(goEntry);arrange.content=bodyEntryEntry;arrange.viewport=frameEntry;arrange.optionsRoot=(RectTransform)Locate(goEntry,"options_root");arrange.followers=new[]{"explain_title_bg","explain_panel_bg","btn_withdraw"}.Select(nEntry=>(RectTransform)Locate(goEntry,nEntry)).ToArray();arrange.CapturePreparedArrangement();
    }
    static void PaneStack(GameObject goEntry){
        var pane=(RectTransform)Locate(goEntry,"block_panel");pane.pivot=new Vector2(.5f,.5f);pane.anchoredPosition=Vector2.zero;pane.sizeDelta=new Vector2(650,1000);
        var groupEntryEntry=VerticalEntry(pane,30,20);groupEntryEntry.padding.top=32;Append<ContentSizeFitter>(pane.gameObject).verticalFit=ContentSizeFitter.FitMode.PreferredSize;Adapt(pane,(RectTransform)goEntry.transform);
        var dismiss=Locate(goEntry,"btn_close");Append<LayoutElement>(dismiss.gameObject).ignoreLayout=true;var crEntry=(RectTransform)dismiss;crEntry.anchorMin=crEntry.anchorMax=Vector2.one;crEntry.anchoredPosition=new Vector2(-20,-20);dismiss.SetAsLastSibling();
    }
    static void ComposeWallet(GameObject goEntry){
        var pane=(RectTransform)Locate(goEntry,"block_panel");var stream=(RectTransform)Locate(goEntry,"btn_channel_0");var matrixEntry=ElementEntry("ChannelGrid",pane,typeof(GridLayoutGroup));var gEntry=matrixEntry.GetComponent<GridLayoutGroup>();gEntry.cellSize=stream.sizeDelta;gEntry.spacing=new Vector2(20,20);gEntry.constraint=GridLayoutGroup.Constraint.FixedColumnCount;gEntry.constraintCount=2;gEntry.childAlignment=TextAnchor.UpperCenter;stream.SetParent(matrixEntry,false);
        var sampleEntry=PlateEntry("ChannelClip",stream,Color.white,22);sampleEntry.sizeDelta=stream.sizeDelta-Vector2.one*6;sampleEntry.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        var picture=ElementEntry("ChannelArtwork",sampleEntry,typeof(Image));picture.sizeDelta=stream.sizeDelta;picture.GetComponent<Image>().sprite=stream.GetComponent<Image>().sprite;picture.GetComponent<Image>().preserveAspect=true;picture.GetComponent<Image>().raycastTarget=false;
        var captionEntry=Caption("ChannelName",stream,30,new Color32(41,69,81,255));captionEntry.alignment=TextAnchor.MiddleCenter;captionEntry.rectTransform.sizeDelta=stream.sizeDelta-new Vector2(32,28);
        var chosen=Locate(goEntry,"icon_channel_selected");if(chosen){chosen.SetParent(stream,false);var crEntry=(RectTransform)chosen;crEntry.anchorMin=crEntry.anchorMax=Vector2.one;crEntry.anchoredPosition=new Vector2(-20,-20);}
        stream.GetComponent<Image>().sprite=null;stream.GetComponent<Image>().color=Color.clear;
        var borderEntry=ElementEntry("ChannelBorder",stream,typeof(WalkthroughCycleDrawing));borderEntry.sizeDelta=stream.sizeDelta-Vector2.one*6;borderEntry.GetComponent<WalkthroughCycleDrawing>().radius=22;borderEntry.GetComponent<WalkthroughCycleDrawing>().thickness=5;borderEntry.GetComponent<WalkthroughCycleDrawing>().raycastTarget=false;
        var members=ElementEntry("FieldList",pane);VerticalEntry(members,0,24);
        foreach(string suffixEntry in new[]{"account","username"}){
            var lineEntryEntry=ElementEntry("Field_"+suffixEntry,members);VerticalEntry(lineEntryEntry,0,10);
            var legend=(RectTransform)Locate(goEntry,"txt_input_"+suffixEntry);var bgEntry=(RectTransform)Locate(goEntry,"img_input_"+suffixEntry+"_bg");var entryEntryEntry=(RectTransform)Locate(goEntry,"txt_"+suffixEntry+"_value");legend.SetParent(lineEntryEntry,false);bgEntry.SetParent(lineEntryEntry,false);Altitude(bgEntry,bgEntry.rect.height);entryEntryEntry.SetParent(bgEntry,false);StretchEntry(entryEntryEntry);
            var placeholderEntry=Caption("Placeholder",entryEntryEntry,entryEntryEntry.GetComponent<Text>().fontSize,new Color32(142,154,164,255));StretchEntry(placeholderEntry.rectTransform);
            var entryEntry=Append<InputField>(bgEntry.gameObject);entryEntry.textComponent=entryEntryEntry.GetComponent<Text>();entryEntry.placeholder=placeholderEntry;entryEntry.targetGraphic=bgEntry.GetComponent<Image>();entryEntry.lineType=InputField.LineType.SingleLine;Append<RectMask2D>(bgEntry.gameObject);entryEntryEntry.GetComponent<Text>().alignment=placeholderEntry.alignment=TextAnchor.MiddleLeft;
        }
        var headingEntryEntryEntry=Locate(goEntry,"img_title_bg");var instructionsEntry=Locate(goEntry,"txt_select_account_info");var submitEntry=Locate(goEntry,"btn_submit");headingEntryEntryEntry.SetSiblingIndex(0);Altitude(headingEntryEntryEntry,120);matrixEntry.SetSiblingIndex(1);instructionsEntry.SetSiblingIndex(2);Altitude(instructionsEntry,64);members.SetSiblingIndex(3);submitEntry.SetSiblingIndex(4);Altitude(submitEntry,110);
        foreach(Transform descendant in pane)if(!new[]{headingEntryEntryEntry,matrixEntry,instructionsEntry,members,submitEntry,Locate(goEntry,"btn_close")}.Contains(descendant))descendant.gameObject.SetActive(false);
        PaneStack(goEntry);
    }
    static void ComposeApprove(GameObject goEntry){
        var pane=(RectTransform)Locate(goEntry,"block_panel");var infoEntry=(RectTransform)Locate(goEntry,"info");VerticalEntry(infoEntry,0,20);
        foreach(string suffixEntry in new[]{"account","username"}){
            var lineEntryEntry=ElementEntry("Confirm_"+suffixEntry,infoEntry,typeof(HorizontalLayoutGroup));var hEntry=lineEntryEntry.GetComponent<HorizontalLayoutGroup>();hEntry.childControlHeight=hEntry.childControlWidth=true;hEntry.childForceExpandHeight=hEntry.childForceExpandWidth=false;hEntry.spacing=24;
            var legend=Locate(goEntry,"txt_input_"+suffixEntry);var entryEntryEntry=Locate(goEntry,"txt_"+suffixEntry+"_value");legend.SetParent(lineEntryEntry,false);entryEntryEntry.SetParent(lineEntryEntry,false);Append<LayoutElement>(legend.gameObject).preferredWidth=206;Append<LayoutElement>(entryEntryEntry.gameObject).preferredWidth=350;legend.GetComponent<Text>().alignment=TextAnchor.UpperLeft;entryEntryEntry.GetComponent<Text>().alignment=TextAnchor.UpperRight;entryEntryEntry.GetComponent<Text>().horizontalOverflow=HorizontalWrapMode.Wrap;
        }
        string[] demand={"img_title_bg","img_channel_preview","lbl_channel_name","info","btn_revise","btn_withdraw"};for(int iEntry=0;iEntry<demand.Length;iEntry++){var tEntry=Locate(goEntry,demand[iEntry]);if(tEntry){tEntry.SetParent(pane,false);tEntry.SetSiblingIndex(iEntry);if(iEntry==0)Altitude(tEntry,120);if(iEntry==1)Altitude(tEntry,100);if(iEntry==4||iEntry==5)Altitude(tEntry,90);}}
        PaneStack(goEntry);
    }
    static void ComposeVoucher(GameObject goEntry){
        var baseEntry=(RectTransform)goEntry.transform;var pane=(RectTransform)Locate(goEntry,"panel");
        foreach(Transform descendant in pane.Cast<Transform>().ToArray())Object.DestroyImmediate(descendant.gameObject);
        pane.sizeDelta=new Vector2(650,1100);pane.anchoredPosition=Vector2.zero;pane.pivot=new Vector2(.5f,.5f);var groupEntryEntry=VerticalEntry(pane,30,12);groupEntryEntry.padding.top=36;groupEntryEntry.padding.bottom=36;Append<ContentSizeFitter>(pane.gameObject).verticalFit=ContentSizeFitter.FitMode.PreferredSize;Adapt(pane,baseEntry);
        var confettiEntryEntry=PlateEntry("ReceiptPaper",pane,new Color32(255,250,242,255),28);StretchEntry(confettiEntryEntry);Append<LayoutElement>(confettiEntryEntry.gameObject).ignoreLayout=true;confettiEntryEntry.SetAsFirstSibling();
        var borderEntry=ElementEntry("ReceiptBorder",pane,typeof(WalkthroughCycleDrawing));StretchEntry(borderEntry);Append<LayoutElement>(borderEntry.gameObject).ignoreLayout=true;borderEntry.GetComponent<WalkthroughCycleDrawing>().radius=25;borderEntry.GetComponent<WalkthroughCycleDrawing>().thickness=3;borderEntry.GetComponent<WalkthroughCycleDrawing>().color=new Color32(218,186,128,255);borderEntry.GetComponent<WalkthroughCycleDrawing>().raycastTarget=false;
        var inkEntry=new Color32(98,65,43,255);var headingEntryEntry=Caption("heading",pane,36,inkEntry);headingEntryEntry.text="Withdrawal review";headingEntryEntry.alignment=TextAnchor.MiddleCenter;Altitude(headingEntryEntry.transform,52);var quantity=Caption("amount",pane,58,new Color32(213,63,49,255));quantity.text="$500.00";quantity.alignment=TextAnchor.MiddleCenter;Altitude(quantity.transform,84);var conditionEntryEntry=Caption("status",pane,24,new Color32(135,96,71,255));conditionEntryEntry.text="Check your withdrawal requirements";Altitude(conditionEntryEntry.transform,60);
        foreach(string titleEntry in new[]{"row_amount","row_account","row_count","row_sign","row_level"}){
            var lineEntryEntry=ElementEntry(titleEntry,pane,typeof(CanvasGroup));var vEntry=VerticalEntry(lineEntryEntry,12,8);vEntry.padding.left=60;vEntry.padding.right=12;Append<LayoutElement>(lineEntryEntry.gameObject).minHeight=76;
            var plateEntry=PlateEntry("CurrentGate",lineEntryEntry,new Color32(255,240,207,255),18);StretchEntry(plateEntry);Append<LayoutElement>(plateEntry.gameObject).ignoreLayout=true;
            var stampEntry=ElementEntry("mark",lineEntryEntry,typeof(Text));Append<LayoutElement>(stampEntry.gameObject).ignoreLayout=true;stampEntry.anchorMin=stampEntry.anchorMax=new Vector2(0,1);stampEntry.anchoredPosition=new Vector2(24,-32);stampEntry.sizeDelta=new Vector2(42,42);var artEntry=ElementEntry("ReceiptMark",stampEntry,typeof(VoucherStampDrawing));artEntry.sizeDelta=new Vector2(42,42);artEntry.GetComponent<VoucherStampDrawing>().raycastTarget=false;
            var headingEntryEntryEntry=Caption("title",lineEntryEntry,28,inkEntry);headingEntryEntryEntry.text=titleEntry.Replace("row_","");var detailEntry=Caption("detail",lineEntryEntry,26,new Color32(135,96,71,255));detailEntry.text="Requirement details";
            var trackEntry=PlateEntry("ProgressTrack",lineEntryEntry,new Color32(229,209,170,255),9);Altitude(trackEntry,18);var entryEntryEntry=PlateEntry("ProgressValue",trackEntry,new Color32(240,180,61,255),7);StretchEntry(entryEntryEntry);entryEntryEntry.pivot=new Vector2(0,.5f);entryEntryEntry.anchorMax=new Vector2(.5f,1);
            var advance=Caption("progress",lineEntryEntry,24,new Color32(167,91,19,255));advance.text="0 / 1";Altitude(advance.transform,36);
        }
        var controlEntry=ElementEntry("btn",pane,typeof(Image),typeof(Button));Altitude(controlEntry,108);controlEntry.GetComponent<Image>().color=Color.clear;var fillEntry=PlateEntry("ConfirmFill",controlEntry,new Color32(0,139,128,255),24);StretchEntry(fillEntry);var legend=Caption("label",controlEntry,34,Color.white);legend.text="Continue";legend.alignment=TextAnchor.MiddleCenter;StretchEntry(legend.rectTransform);
        Append<Button>(pane.gameObject).targetGraphic=pane.GetComponent<Image>();
    }
    static void ComposeMission(GameObject goEntry){var bodyEntryEntry=(RectTransform)Locate(goEntry,"content");var vEntry=VerticalEntry(bodyEntryEntry,0,24);vEntry.padding.top=25;vEntry.padding.bottom=180;Append<ContentSizeFitter>(bodyEntryEntry.gameObject).verticalFit=ContentSizeFitter.FitMode.PreferredSize;var frameEntry=(RectTransform)Locate(goEntry,"view");Append<RectMask2D>(frameEntry.gameObject);var hitEntry=Append<Image>(frameEntry.gameObject);hitEntry.color=Color.clear;var scrollEntryEntry=Append<ScrollRect>(Locate(goEntry,"scroll_view").gameObject);scrollEntryEntry.content=bodyEntryEntry;scrollEntryEntry.viewport=frameEntry;scrollEntryEntry.horizontal=false;scrollEntryEntry.scrollSensitivity=30;scrollEntryEntry.movementType=ScrollRect.MovementType.Clamped;}
    static void ComposePrize(GameObject goEntry){var glowEntry=Locate(goEntry,"bg_glow");if(glowEntry){glowEntry.GetComponent<Image>().enabled=false;Append<CanvasGroup>(glowEntry.gameObject).alpha=180f/255;var glowEntryEntry=ElementEntry("RewardHalo",glowEntry,typeof(PrizeGlowDrawing));glowEntryEntry.sizeDelta=new Vector2(448,448);glowEntryEntry.GetComponent<PrizeGlowDrawing>().raycastTarget=false;}var confettiEntry=Locate(goEntry,"confetti");if(!confettiEntry)confettiEntry=ElementEntry("confetti",goEntry.transform);if(confettiEntry.TryGetComponent<Image>(out var imEntry))imEntry.enabled=false;Append<CanvasGroup>(confettiEntry.gameObject);var confettiEntryEntry=ElementEntry("CelebrationPaper",confettiEntry,typeof(PrizeConfettiDrawing));confettiEntryEntry.GetComponent<PrizeConfettiDrawing>().raycastTarget=false;var bodyEntryEntry=Locate(goEntry,"content");Append<CanvasGroup>(bodyEntryEntry.gameObject);Append<CanvasGroup>(Locate(goEntry,"money_icon").gameObject);var sparkleEntry=ElementEntry("MoneySparkles",bodyEntryEntry,typeof(PrizeGlintsDrawing));sparkleEntry.GetComponent<PrizeGlintsDrawing>().money=(RectTransform)Locate(goEntry,"money_icon");sparkleEntry.GetComponent<PrizeGlintsDrawing>().raycastTarget=false;}
    static void ComposeWalkthrough(GameObject goEntry){var cEntry=Append<Canvas>(goEntry);cEntry.overrideSorting=true;cEntry.sortingOrder=500;Append<GraphicRaycaster>(goEntry);var hitEntry=Append<Image>(goEntry);hitEntry.color=Color.clear;Append<Button>(goEntry).targetGraphic=hitEntry;var focusEntry=Locate(goEntry,"focus");Append<WalkthroughCycleDrawing>(focusEntry.gameObject).color=new Color32(255,214,108,255);var tipEntry=Locate(goEntry,"tip");var plateEntry=Append<CurvedPaneDrawing>(tipEntry.gameObject);plateEntry.radius=26;plateEntry.color=new Color32(255,247,225,255);plateEntry.raycastTarget=false;var edgeEntry=ElementEntry("TipBorder",tipEntry,typeof(WalkthroughCycleDrawing));StretchEntry(edgeEntry);edgeEntry.GetComponent<WalkthroughCycleDrawing>().radius=26;edgeEntry.GetComponent<WalkthroughCycleDrawing>().thickness=2;edgeEntry.GetComponent<WalkthroughCycleDrawing>().color=new Color32(236,179,66,255);edgeEntry.GetComponent<WalkthroughCycleDrawing>().raycastTarget=false;var tailEntry=ElementEntry("TipPointer",tipEntry,typeof(WalkthroughTailDrawing));tailEntry.sizeDelta=new Vector2(24,18);tailEntry.GetComponent<WalkthroughTailDrawing>().color=plateEntry.color;tailEntry.GetComponent<WalkthroughTailDrawing>().raycastTarget=false;}
    static void ComposeBanner(GameObject goEntry){var ribbonEntry=Locate(goEntry,"ribbon")??Locate(goEntry,"band")??goEntry.transform;foreach(int signEntry in new[]{-1,1}){var edgeEntry=ElementEntry(signEntry<0?"LowerEdge":"UpperEdge",ribbonEntry,typeof(Image));edgeEntry.anchorMin=new Vector2(0,signEntry<0?0:1);edgeEntry.anchorMax=new Vector2(1,signEntry<0?0:1);edgeEntry.sizeDelta=new Vector2(0,3);edgeEntry.anchoredPosition=new Vector2(0,signEntry<0?1.5f:-1.5f);edgeEntry.GetComponent<Image>().color=new Color32(236,179,66,255);edgeEntry.GetComponent<Image>().raycastTarget=false;}}
    static void ComposeVisuals(){
        var billEntry=ElementEntry("CashFlight",null,typeof(Image));billEntry.GetComponent<Image>().preserveAspect=true;billEntry.GetComponent<Image>().raycastTarget=false;PersistElement(billEntry,"CashFlight");
        var gainEntry=Caption("CashGain",null,32,new Color32(16,156,66,255));gainEntry.alignment=TextAnchor.MiddleCenter;gainEntry.rectTransform.sizeDelta=new Vector2(320,46);var outlineEntry=gainEntry.gameObject.AddComponent<Outline>();outlineEntry.effectColor=new Color32(255,253,239,255);outlineEntry.effectDistance=new Vector2(3,-3);PersistElement(gainEntry.rectTransform,"CashGain");
        var glowEntryEntry=ElementEntry("CashArrivalHalo",null,typeof(PayoutLandingGlow));glowEntryEntry.GetComponent<PayoutLandingGlow>().raycastTarget=false;PersistElement(glowEntryEntry,"CashArrivalHalo");
        var messageEntry=PlateEntry("CashRewardToast",null,new Color32(0,0,0,195),24);messageEntry.sizeDelta=new Vector2(360,252);messageEntry.anchoredPosition=new Vector2(0,40);var groupEntryEntry=messageEntry.gameObject.AddComponent<CanvasGroup>();groupEntryEntry.blocksRaycasts=groupEntryEntry.interactable=false;var quantity=Caption("CashRewardAmount",messageEntry,42,Color.white);quantity.alignment=TextAnchor.MiddleCenter;quantity.rectTransform.sizeDelta=new Vector2(324,62);quantity.rectTransform.anchoredPosition=new Vector2(0,-70);PersistElement(messageEntry,"CashRewardToast");
        var tipEntry=ElementEntry("tip",null,typeof(Image),typeof(CanvasGroup),typeof(ApplicationMessage));tipEntry.GetComponent<Image>().sprite=Resources.Load<Sprite>("LargeCash/Artwork/cocos-module-common/texture/tip");tipEntry.GetComponent<Image>().type=Image.Type.Sliced;tipEntry.GetComponent<Image>().raycastTarget=false;var labEntry=Caption("lab",tipEntry,30,Color.white);labEntry.fontStyle=FontStyle.Bold;labEntry.alignment=TextAnchor.MiddleCenter;labEntry.lineSpacing=35f/30;PersistElement(tipEntry,"Toast");
    }
    public static void FinalizeBindingsEntry(){
        foreach(var guidEntry in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LargeCash"})){
            string routeEntry=AssetDatabase.GUIDToAssetPath(guidEntry);var baseEntry=PrefabUtility.LoadPrefabContents(routeEntry);
            try{
                foreach(var elementEntryEntryEntry in baseEntry.GetComponentsInChildren<Transform>(true)){
                    if(elementEntryEntryEntry.name=="icon"&&elementEntryEntryEntry.parent&&elementEntryEntryEntry.parent.name=="btn_back")Append<Button>(elementEntryEntryEntry.gameObject).targetGraphic=elementEntryEntryEntry.GetComponent<Graphic>();
                    if(elementEntryEntryEntry.TryGetComponent<Button>(out var controlEntry))Append<OriginTapSound>(elementEntryEntryEntry.gameObject);
                }
                if(baseEntry.name=="LargeCashRoot"){
                    Append<CommerceAgent>(baseEntry);Append<AdvertBridge>(baseEntry);Append<BeginnerWelcomeDirector>(baseEntry);Append<AudioSource>(baseEntry).playOnAwake=false;Append<PayoutTransitResponse>(baseEntry);Append<TickerDisplay>(baseEntry);
                }
                if(baseEntry.name=="ringsWithMoodView_v2"){
                    Locate(baseEntry,"bg").GetComponent<Image>().raycastTarget=true;
                    foreach(string titleEntry in new[]{"tpl_option_normal","tpl_option_selected"}){var templateEntryEntry=Locate(baseEntry,titleEntry);Append<Button>(templateEntryEntry.gameObject).targetGraphic=templateEntryEntry.GetComponent<Graphic>();Append<OriginTapSound>(templateEntryEntry.gameObject);}
                    var bodyEntryEntry=(RectTransform)Locate(baseEntry,"content");bodyEntryEntry.anchorMin=bodyEntryEntry.anchorMax=new Vector2(.5f,1);bodyEntryEntry.pivot=new Vector2(.5f,1);bodyEntryEntry.anchoredPosition=Vector2.zero;
                    Locate(baseEntry,"view").GetComponent<Image>().raycastTarget=true;
                    foreach(var tEntry in baseEntry.GetComponentsInChildren<Text>(true).Where(tEntry=>tEntry.name=="amount"))if(!tEntry.GetComponent<Outline>())tEntry.gameObject.AddComponent<Outline>().enabled=false;
                }
                if(baseEntry.name=="ringsArrowTaskPopup"){
                    var bodyEntryEntry=(RectTransform)Locate(baseEntry,"content");bodyEntryEntry.anchorMin=bodyEntryEntry.anchorMax=new Vector2(.5f,1);bodyEntryEntry.pivot=new Vector2(.5f,1);bodyEntryEntry.anchoredPosition=Vector2.zero;
                }
                if(baseEntry.name=="ringsCashArrowSettingView"){
                    foreach(var pairEntryEntry in new[]{("sound","btn_channel_0"),("vibrate","img_channel_select_overlay")}){
                        var bgEntry=Locate(baseEntry,pairEntryEntry.Item2);var statusEntry=Append<TemplateTogglePanel>(bgEntry.gameObject);statusEntry.background=bgEntry.GetComponent<Image>();statusEntry.movingParts=new[]{(RectTransform)Locate(baseEntry,pairEntryEntry.Item1+"_toggle_knob"),(RectTransform)Locate(baseEntry,pairEntryEntry.Item1+"_toggle_mark")};
                        var ownerEntryEntry=statusEntry.movingParts[0].parent;
                        var onEntryEntry=ownerEntryEntry.Find(pairEntryEntry.Item1+"_OnPosition") as RectTransform;if(!onEntryEntry)onEntryEntry=ElementEntry(pairEntryEntry.Item1+"_OnPosition",ownerEntryEntry);onEntryEntry.anchoredPosition=new Vector2(216,0);
                        var offEntry=ownerEntryEntry.Find(pairEntryEntry.Item1+"_OffPosition") as RectTransform;if(!offEntry)offEntry=ElementEntry(pairEntryEntry.Item1+"_OffPosition",ownerEntryEntry);offEntry.anchoredPosition=new Vector2(170,0);statusEntry.onPosition=onEntryEntry;statusEntry.offPosition=offEntry;
                        statusEntry.onSprite=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/settings_toggle_on");statusEntry.offSprite=Resources.Load<Sprite>("LargeCash/Artwork/resources/warm_ui/settings_toggle_off");
                    }
                }
                if(baseEntry.name=="CashRewardToast"&&!baseEntry.transform.Find("RewardIcon")){
                    var symbolEntry=ElementEntry("RewardIcon",baseEntry.transform,typeof(Image));symbolEntry.sizeDelta=new Vector2(116,116);symbolEntry.anchoredPosition=new Vector2(0,42);symbolEntry.GetComponent<Image>().sprite=SessionCopy.CountryImage("money_arrow_icon");symbolEntry.GetComponent<Image>().preserveAspect=true;symbolEntry.GetComponent<Image>().raycastTarget=false;
                }
                foreach(var entryEntry in baseEntry.GetComponentsInChildren<InputField>(true)){
                    entryEntry.targetGraphic.raycastTarget=true;entryEntry.textComponent.gameObject.SetActive(true);entryEntry.textComponent.enabled=true;entryEntry.textComponent.color=new Color32(41,69,81,255);entryEntry.textComponent.rectTransform.localScale=Vector3.one;entryEntry.textComponent.rectTransform.offsetMin=new Vector2(16,0);entryEntry.textComponent.rectTransform.offsetMax=new Vector2(-16,0);
                }
                foreach(var picture in baseEntry.GetComponentsInChildren<Image>(true))if(picture.name=="img_channel_preview"||picture.name=="ChannelArtwork"||picture.name=="money_icon"||picture.name=="icon"||picture.name=="balance_cash"){picture.preserveAspect=true;if(picture.name=="img_channel_preview")picture.rectTransform.pivot=new Vector2(.5f,.5f);}
                if(baseEntry.name=="ringsCashArrowSetView"||baseEntry.name=="ringsCashArrowCheckView"){
                    foreach(var pairEntryEntry in new[]{("txt_enter_account_details","img_title_bg"),("txt_withdraw_btn",baseEntry.name=="ringsCashArrowSetView"?"btn_submit":"btn_withdraw")}){
                        var copyEntry=Locate(baseEntry,pairEntryEntry.Item1).GetComponent<Text>();copyEntry.transform.SetParent(Locate(baseEntry,pairEntryEntry.Item2),false);copyEntry.gameObject.SetActive(true);StretchEntry(copyEntry.rectTransform);copyEntry.rectTransform.offsetMin=new Vector2(16,8);copyEntry.rectTransform.offsetMax=new Vector2(-16,-8);copyEntry.resizeTextForBestFit=true;copyEntry.resizeTextMinSize=22;copyEntry.resizeTextMaxSize=copyEntry.fontSize;copyEntry.horizontalOverflow=HorizontalWrapMode.Wrap;copyEntry.verticalOverflow=VerticalWrapMode.Truncate;copyEntry.alignment=TextAnchor.MiddleCenter;
                    }
                }
                if(baseEntry.name=="ringsCashBanner"){
                    var surfaceEntry=Append<Canvas>(baseEntry);surfaceEntry.overrideSorting=true;surfaceEntry.sortingOrder=500;var ribbonEntry=(RectTransform)Locate(baseEntry,"ribbon");var picture=Append<Image>(ribbonEntry.gameObject);picture.color=new Color32(255,247,225,255);picture.raycastTarget=false;ribbonEntry.anchorMin=new Vector2(0,.5f);ribbonEntry.anchorMax=new Vector2(1,.5f);ribbonEntry.sizeDelta=new Vector2(0,156);
                    foreach(string titleEntry in new[]{"copy","remaining"}){var rectEntry=(RectTransform)Locate(baseEntry,titleEntry);rectEntry.anchorMin=new Vector2(0,.5f);rectEntry.anchorMax=new Vector2(1,.5f);rectEntry.sizeDelta=new Vector2(-48,60);}
                }
                OffsetEntry(baseEntry);PrefabUtility.SaveAsPrefabAsset(baseEntry,routeEntry);
            }finally{PrefabUtility.UnloadPrefabContents(baseEntry);}
        }
        AssetDatabase.SaveAssets();
    }
}

}
