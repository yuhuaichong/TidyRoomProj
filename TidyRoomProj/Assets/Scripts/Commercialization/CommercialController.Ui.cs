using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TidyCommercial
{
    public sealed partial class CommercialController
    {
        GameObject canvasObject,view;
        RectTransform safeRoot,hudRoot,boostRoot;
        Text walletLabel,tipLabel,progressLabel,levelLabel,bannerLabel,toastLabel,networkLabel,guideLabel;
        Text hintLabel,fillLabel;
        Image progressFill;
        GameObject banner,notice;
        Font uiFont;
        float noticeUntil,popupPoll;
        float inputReleaseUntil;
        int screenGeneration;
        bool claiming,spinning;
        Rect lastViewport;
        WStatu displayedStage;
        void CreateUi()
        {
            canvasObject=new GameObject("Commercial Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Host.roomCamera;
            canvas.planeDistance=.5f;
            // SpriteRenderer sorting layers take precedence over numeric order.
            // Share the host's top layer so world-space baskets cannot cover the modal.
            canvas.sortingLayerID=SortingLayer.layers.OrderBy(layer=>layer.value).Last().id;canvas.sortingOrder=30000;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=0;
            safeRoot=Element("Safe Area",canvasObject.transform,Vector2.zero,Vector2.zero);safeRoot.anchorMin=Vector2.zero;safeRoot.anchorMax=Vector2.one;safeRoot.offsetMin=safeRoot.offsetMax=Vector2.zero;
            uiFont=catalog.Font;
            if(Region.Language==ELanguageType.Chinese_s||Region.Language==ELanguageType.Chinese_t)
            {
                var fallback=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans CJK SC","Arial Unicode MS","Arial"},24);
                if(fallback)uiFont=fallback;
            }
            if(!EventSystem.current)new GameObject("Commercial EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            hudRoot=Element("Commercial HUD",safeRoot,new Vector2(790,162),new Vector2(0,-84));hudRoot.anchorMin=hudRoot.anchorMax=new Vector2(.5f,1);
            Panel(hudRoot,new Color(.10f,.24f,.28f,.96f));
            walletLabel=Label("Withdraw balance",hudRoot,new Vector2(750,52),new Vector2(0,43),31,Color.white);
            var open=hudRoot.gameObject.AddComponent<Button>();open.onClick.AddListener(OpenWithdraw);
            tipLabel=Label("Stage tip",hudRoot,new Vector2(758,38),new Vector2(0,0),24,new Color(.92f,1,.9f));
            var bar=Element("Progress",hudRoot,new Vector2(740,33),new Vector2(0,-42));Panel(bar,new Color(.04f,.11f,.13f));
            var fill=Element("Fill",bar,Vector2.zero,Vector2.zero);fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;
            progressFill=Panel(fill,new Color(.34f,.82f,.32f));progressFill.type=Image.Type.Filled;progressFill.fillMethod=Image.FillMethod.Horizontal;
            progressLabel=Label("Progress text",bar,new Vector2(730,34),Vector2.zero,23,Color.white);
            levelLabel=Label("Logical level",safeRoot,new Vector2(600,32),new Vector2(0,-184),22,new Color(.06f,.23f,.19f));levelLabel.rectTransform.anchorMin=levelLabel.rectTransform.anchorMax=new Vector2(.5f,1);
            guideLabel=Label("Stage guide",safeRoot,new Vector2(850,54),new Vector2(0,-225),29,new Color(.98f,.32f,.08f));guideLabel.rectTransform.anchorMin=guideLabel.rectTransform.anchorMax=new Vector2(.5f,1);guideLabel.gameObject.SetActive(false);
            boostRoot=Element("Commercial Boosts",safeRoot,new Vector2(700,85),new Vector2(0,80));boostRoot.anchorMin=boostRoot.anchorMax=new Vector2(.5f,0);
            var hint=SimpleButton("Hint",boostRoot,new Vector2(300,76),new Vector2(-170,0),()=>UseBoost(true));hintLabel=hint.GetComponentInChildren<Text>();
            var fillButton=SimpleButton("Fill",boostRoot,new Vector2(300,76),new Vector2(170,0),()=>UseBoost(false));fillLabel=fillButton.GetComponentInChildren<Text>();
            banner=Element("Enter banner",safeRoot,new Vector2(1020,145),new Vector2(0,0)).gameObject;Panel((RectTransform)banner.transform,new Color(.08f,.24f,.2f,.97f));
            bannerLabel=Label("Message",banner.transform,new Vector2(950,125),Vector2.zero,37,Color.white);banner.SetActive(false);
            notice=Element("Commercial feedback",safeRoot,new Vector2(960,106),new Vector2(0,-280)).gameObject;Panel((RectTransform)notice.transform,new Color(.07f,.12f,.15f,.96f));
            toastLabel=Label("Message",notice.transform,new Vector2(910,98),Vector2.zero,28,Color.white);notice.SetActive(false);
            networkLabel=Label("Network",safeRoot,new Vector2(1000,50),new Vector2(0,180),24,Color.red);networkLabel.rectTransform.anchorMin=networkLabel.rectTransform.anchorMax=new Vector2(.5f,0);networkLabel.gameObject.SetActive(false);
            ApplyViewport(UnityEngine.Screen.width,UnityEngine.Screen.height,UnityEngine.Screen.safeArea);RefreshHud();
        }
        RectTransform Element(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
        }
        static Image Panel(RectTransform rect,Color color){var image=rect.gameObject.AddComponent<Image>();image.color=color;return image;}
        Text Label(string name,Transform parent,Vector2 size,Vector2 position,int fontSize,Color color)
        {
            var rect=Element(name,parent,size,position);var text=rect.gameObject.AddComponent<Text>();text.font=uiFont;text.fontSize=fontSize;
            text.color=color;text.alignment=TextAnchor.MiddleCenter;text.supportRichText=true;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        Button SimpleButton(string name,Transform parent,Vector2 size,Vector2 position,Action click)
        {
            var rect=Element(name,parent,size,position);var image=Panel(rect,new Color(.13f,.48f,.24f));
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>click());
            Label("Text",rect,size-Vector2.one*10,Vector2.zero,27,Color.white).text=name;return button;
        }
        public void ApplyViewport(int width,int height,Rect safe)
        {
            if(!safeRoot||width<=0||height<=0)return;
            if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,width,height);
            safeRoot.anchorMin=new Vector2(safe.xMin/width,safe.yMin/height);safeRoot.anchorMax=new Vector2(safe.xMax/width,safe.yMax/height);
            safeRoot.offsetMin=safeRoot.offsetMax=Vector2.zero;lastViewport=safe;
        }
        public bool ConsumesPoint(Vector2 screen)
        {
            if(!initialized)return false;
            if(BlocksInput)return true;
            return hudRoot.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(hudRoot,screen,Host.roomCamera)||
                boostRoot.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(boostRoot,screen,Host.roomCamera);
        }
        public void RefreshHud()
        {
            if(!walletLabel||FacadeWithdraw.GetTipInfo==null)return;
            walletLabel.text=L("余额 ","Balance ")+Region.Format(FacadePlayer.GetMoney())+L("   提现 ›","   Withdraw ›");
            tipLabel.text=FacadeWithdraw.GetTipInfo();progressLabel.text=FacadeWithdraw.GetProgressBarText();progressFill.fillAmount=FacadeWithdraw.GetWithdrawProgress();
            var sub=FacadeWithdraw.GetLogicalSubProgress();levelLabel.text=L("关卡 ","Level ")+FacadeWithdraw.GetLogicalLevel()+(sub.total>1?"   "+sub.cur+" / "+sub.total:"");
            hintLabel.text=L("提示 ","Hint ")+Store.Get("hintTokens",0);fillLabel.text=L("填满订单 ","Fill order ")+Store.Get("fillTokens",0);
            bool showControls=!view&&!Host.IsHome&&string.IsNullOrEmpty(Host.Dialog);
            boostRoot.gameObject.SetActive(showControls);hudRoot.gameObject.SetActive(showControls);levelLabel.gameObject.SetActive(showControls);
        }
        void TickUi()
        {
            if(notice.activeSelf&&Time.unscaledTime>noticeUntil)notice.SetActive(false);
            if(view&&view.name=="UIWithdrawStatus")
                foreach(string path in new[]{"Plane/Status/TargetProcess/TP1/TP1Whirl","Plane/Status/TargetProcess/TP2/TP1Whirl"})
                {var icon=view.transform.Find(path);if(icon&&icon.gameObject.activeSelf)icon.Rotate(0,0,-600*Time.unscaledDeltaTime);}
            if(Input.GetKeyDown(KeyCode.Escape)&&view&&!claiming&&!spinning)
            {
                if(Screen=="UIEnterInfo")OpenWithdraw();
                else if(Screen=="UIWithdrawableMultiple")CloseView();
            }
            popupPoll+=Time.unscaledDeltaTime;
            if(popupPoll>.3f){popupPoll=0;if(CanOpenPopup)FacadeWithdraw.TryNotifyPendingStageGuides?.Invoke();RefreshHud();}
        }
        string L(string chinese,string english)=>Region.Ui(english);
        public void ShowStageGuide(){if(!guideLabel||view)return;guideLabel.text=L("↑ 目标已达成，点击余额继续","↑ Goal reached — tap balance to continue");guideLabel.gameObject.SetActive(true);Record("stage_guide");}
        void ShowBanner(string message){bannerLabel.text=message;banner.SetActive(true);banner.transform.SetAsLastSibling();}
        void HideBanner()=>banner.SetActive(false);
        void Toast(string message){toastLabel.text=message;notice.SetActive(true);notice.transform.SetAsLastSibling();noticeUntil=Time.unscaledTime+2.2f;}
        void RewardFeedback(){walletLabel.color=new Color(.66f,1,.57f);Delay(.35f,()=>{if(walletLabel)walletLabel.color=Color.white;});}
        void SetNetworkWarning(bool show){if(!networkLabel)return;networkLabel.text=L("网络连接失败，请检查连接","Network unavailable. Check your connection.");networkLabel.gameObject.SetActive(show);}
        T Find<T>(string path) where T:Component
        {
            var item=view.transform.Find(path);var component=item?item.GetComponent<T>():null;
            if(!component)throw new InvalidOperationException("Missing commercial UI binding: "+Screen+"/"+path+" ("+typeof(T).Name+")");return component;
        }
        void Set(string path,string value)=>CommercialCopy.Set(Find<Text>(path),value);
        void Visible(string path,bool value){var item=view.transform.Find(path);if(item)item.gameObject.SetActive(value);}
        void Bind(string path,Action action)
        {var button=Find<Button>(path);button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>{if(!claiming&&!Ads.Busy)action();});}
        void OpenView(string name)
        {
            CloseView(false);screenGeneration++;claiming=false;spinning=false;
            var prefab=catalog.View(name);if(!prefab)throw new InvalidOperationException("Missing commercial view: "+name);
            view=Instantiate(prefab,safeRoot,false);view.name=name;view.SetActive(true);
            var root=view.GetComponent<RectTransform>();root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;root.localScale=Vector3.one;
            var group=view.GetComponent<CanvasGroup>();if(group){group.alpha=1;group.blocksRaycasts=true;group.interactable=true;}
            foreach(var text in view.GetComponentsInChildren<Text>(true))
            {text.text=Region.TranslateStatic(text.text);if(Region.Language==ELanguageType.Chinese_s||Region.Language==ELanguageType.Chinese_t)text.font=uiFont;}
            guideLabel.gameObject.SetActive(false);notice.SetActive(false);RefreshHud();Record("screen_open",name);
        }
        public void CloseView(bool notify=true)
        {
            if(!view)return;
            string previous=view.name;screenGeneration++;EventSystem.current?.SetSelectedGameObject(null);
            view.SetActive(false);Destroy(view);view=null;claiming=false;spinning=false;
            inputReleaseUntil=Time.unscaledTime+.15f;
            if(previous=="UIWithdrawStatus")CommercialCopy.UiState.StatusOpen=false;
            if(previous=="UILuckyUser")CommercialCopy.UiState.BonusOpen=false;
            if(previous=="UILevelSuccess")CommercialCopy.UiState.SettlementOpen=false;
            if(previous=="UILuckyReward"){CommercialCopy.UiState.LuckyRewardOpen=false;if(notify)FacadeWithdraw.OnLuckyRewardClosed();}
            if(previous=="UILuckySpin"){CommercialCopy.UiState.LuckyChestOpen=false;if(notify)FacadeWithdraw.OnLuckyChestClosed();}
            Record("screen_close",previous);RefreshHud();
            if(notify)Delay(.1f,()=>FacadeWithdraw.TryNotifyPendingStageGuides?.Invoke());
        }
        public void OpenWithdraw()
        {
            if(gate&&!view||Ads.Busy)return;
            OpenView("UIWithdrawableMultiple");Visible("Planes/PreLevelPlane",false);Visible("Planes/PrePreLevelPlane",false);
            Set("Planes/Plane/CenterBg/curWMoney",Region.Format(FacadePlayer.GetMoney()));
            Set("Planes/Plane/TitleBg/LevelTitle",L("关卡 ","Level ")+FacadeWithdraw.GetLogicalLevel());
            Set("Planes/Plane/StageProgress/ProgressTips",FacadeWithdraw.GetProgressTips());
            Set("Planes/Plane/StageProgress/CULSlider/ProgressPer",FacadeWithdraw.GetProgressBarText());
            var slider=Find<Slider>("Planes/Plane/StageProgress/CULSlider");slider.interactable=false;slider.minValue=0;slider.maxValue=1;slider.value=FacadeWithdraw.GetWithdrawProgress();
            Set("Planes/Plane/AccoutInfo/Account",FacadeWithdraw.HasAccount()?FacadeWithdraw.GetAccountDisplay():CommercialCopy.NeedAccount());
            var icon=Find<Image>("Planes/Plane/AccoutInfo/PayTypeIcon");icon.sprite=FacadeWithdraw.GetPayTypeIcon();icon.gameObject.SetActive(FacadeWithdraw.HasAccount()&&icon.sprite);
            Set("Planes/Plane/WithdrawBtn/Text",CommercialCopy.Text("10004"));
            Bind("Planes/Plane/ExitBtn",()=>CloseView());Bind("Planes/Plane/AccoutInfo/BtnEdit",OpenAccount);
            Bind("Planes/Plane/WithdrawBtn",()=>
            {
                if(!FacadeWithdraw.HasAccount()){Toast(CommercialCopy.NeedAccount());return;}
                if(!FacadeWithdraw.IsStageGoalReached()){Toast(FacadeWithdraw.GetStageIncompleteNotice());return;}
                using(Store.Transaction()){FacadeWithdraw.PrepareOpenWithdrawStatus();Store.Save();}
                OpenStatus();
            });
            Visible("DayNotice",true);Visible("DayNotice/NoticeScrollView",false);Set("DayNotice/DNTitle",DateTime.Now.ToString("yyyy / MM / dd"));
            Set("DayNotice/DayInfo/peopleNum/PNpeopleCount",Store.Get("collections",0).ToString());
            Set("DayNotice/DayInfo/averageCNum/ACNpeopleCount",Math.Max(0,Host.LevelNumber-1).ToString());
            Set("DayNotice/DayInfo/averageWNum/AWNpeopleCount",Region.Format(FacadePlayer.GetMoney()));
            foreach(var pair in new[]{("peopleNum","PNpeopleCount",L("已收集","Collected")),("averageCNum","ACNpeopleCount",L("已通关","Rooms cleared")),("averageWNum","AWNpeopleCount",L("当前余额","Balance"))})
                foreach(var text in view.transform.Find("DayNotice/DayInfo/"+pair.Item1).GetComponentsInChildren<Text>(true))if(text.name!=pair.Item2)text.text=pair.Item3;
        }
        void OpenAccount()
        {
            OpenView("UIEnterInfo");Visible("Plane/ContentBg/Options/HelpBtn",false);
            var options=view.transform.Find("Plane/ContentBg/Options/Options/Options");
            var nodes=Region.Nodes;int selected=Math.Max(0,nodes.FindIndex(node=>node.payType==FacadeWithdraw.GetPayType()));
            Action<int> select=index=>
            {
                selected=index;var node=nodes[index];
                Visible("Plane/ContentBg/InputArea/AddressInput",node.infoType==EPOEType.Email);
                Visible("Plane/ContentBg/InputArea/Phone",node.infoType==EPOEType.Phone);
                Visible("Plane/ContentBg/InputArea/AddressOrPhoneInput",node.infoType==EPOEType.POE);
                Canvas.ForceUpdateCanvases();Find<RectTransform>("Plane/ContentBg/Options/Options/Tick").position=options.Find("PayType"+(index+1)+"Toggle").position;
            };
            for(int i=0;i<6;i++)
            {
                var target=options.Find("PayType"+(i+1)+"Toggle");target.gameObject.SetActive(i<nodes.Count);if(i>=nodes.Count)continue;
                int index=i;var toggle=target.GetComponent<Toggle>();toggle.onValueChanged.RemoveAllListeners();
                var image=target.Find("Mask/PY"+(i+1)+"Icon").GetComponent<Image>();image.sprite=nodes[i].picture??nodes[i].icon;
                toggle.SetIsOnWithoutNotify(i==selected);toggle.onValueChanged.AddListener(value=>{if(value)select(index);});
            }
            Find<InputField>("Plane/ContentBg/InputArea/NameInput").text=FacadeWithdraw.GetWName();
            string contact=FacadeWithdraw.GetWEmailOrPhone();
            foreach(string path in new[]{"AddressInput","AddressOrPhoneInput","Phone/PhoneInput"})Find<InputField>("Plane/ContentBg/InputArea/"+path).text=contact;
            Set("Plane/ContentBg/InputArea/Phone/PhoneAreaCode/PhoneAreaCodeText","+"+Region.PhoneCode);
            select(selected);Bind("Plane/ExitBtn",OpenWithdraw);
            Bind("Plane/ConfirmBtn",()=>
            {
                string name=Find<InputField>("Plane/ContentBg/InputArea/NameInput").text.Trim();var node=nodes[selected];
                string field=node.infoType==EPOEType.Email?"AddressInput":node.infoType==EPOEType.Phone?"Phone/PhoneInput":"AddressOrPhoneInput";
                string value=Find<InputField>("Plane/ContentBg/InputArea/"+field).text.Trim();
                if(name.Length==0){Toast(CommercialCopy.Text("10235"));return;}
                bool email=Regex.IsMatch(value,@"^[^@\s]+@[^@\s]+\.[^@\s]+$");bool phone=Regex.IsMatch(value,@"^\+?[0-9][0-9\s-]{5,18}$");
                if(node.infoType==EPOEType.Email&&!email||node.infoType==EPOEType.Phone&&!phone||node.infoType==EPOEType.POE&&!email&&!phone){Toast(CommercialCopy.Text(node.infoType==EPOEType.Email?"10241":node.infoType==EPOEType.Phone?"10240":"10242"));return;}
                using(Store.Transaction()){FacadeWithdraw.SetPayType(node.payType);FacadeWithdraw.SetNameAndWEmailOrPhone(name,value);}
                Record("account_saved",node.payType.ToString());OpenWithdraw();
            });
        }
        void OpenStatus()
        {
            OpenView("UIWithdrawStatus");CommercialCopy.UiState.StatusOpen=true;displayedStage=FacadeWithdraw.GetStatusDisplayStatu();
            var copy=CommercialCopy.Status(displayedStage,Region.Format(FacadeWithdraw.GetWTarget()));
            Set("Plane/CurMoney/CurMoneyText",Region.Format(FacadePlayer.GetMoney()));var order=FacadeWithdraw.GetOrderInfo();
            Set("Plane/OrderInfo/AppTime/ATContent",order.time);Set("Plane/OrderInfo/OrderNum/ONContent",order.order);
            Set("Plane/Status/TargetProcess/TP1/TP1Text",copy.Tp1);Set("Plane/Status/TargetProcess/TP1/TP1TextExplain",copy.Tp1Desc);
            Set("Plane/Status/TargetProcess/TP2/TP2Text",copy.Tp2);Set("Plane/Status/TargetProcess/TP2/TP2TextExplain",copy.Tp2Desc);Set("Plane/ProgressExplain",copy.ProgressNote);
            Visible("Plane/Status/CheckInProcess",false);Visible("Plane/Status/TargetProcess",true);
            for(int i=2;i<=5;i++)Visible("Plane/Status/TargetProcess/TP"+i,false);
            Visible("Plane/Status/TargetProcess/TP1",true);Visible("Plane/Status/TargetProcess/TP1/TP1Correct",false);Visible("Plane/Status/TargetProcess/TP1/TP1Whirl",true);
            Visible("Plane/BtnContinue",false);Visible("Plane/ProgressExplain",false);
            Find<Slider>("Plane/Status/TargetProcess/TP1/TP1Line").value=0;
            int generation=screenGeneration;
            Delay(1.2f,()=>
            {
                if(screenGeneration!=generation)return;
                Visible("Plane/Status/TargetProcess/TP1/TP1Correct",true);Visible("Plane/Status/TargetProcess/TP1/TP1Whirl",false);
                StartCoroutine(StatusLine(generation));
            });
            Bind("Plane/BtnContinue",()=>{var before=displayedStage;CloseView(false);if(before==WStatu.Duration)OpenBonus();else Delay(.1f,()=>FacadeWithdraw.TryNotifyPendingStageGuides());});
        }
        IEnumerator StatusLine(int generation)
        {
            float elapsed=0;
            while(elapsed<.5f&&screenGeneration==generation){Find<Slider>("Plane/Status/TargetProcess/TP1/TP1Line").value=elapsed/.5f;elapsed+=Time.unscaledDeltaTime;yield return null;}
            if(screenGeneration!=generation)yield break;
            Find<Slider>("Plane/Status/TargetProcess/TP1/TP1Line").value=1;Visible("Plane/Status/TargetProcess/TP2",true);Visible("Plane/Status/TargetProcess/TP2/TP1Whirl",true);
            Visible("Plane/BtnContinue",true);Visible("Plane/ProgressExplain",true);
        }
        void OpenBonus()
        {
            OpenView("UILuckyUser");CommercialCopy.UiState.BonusOpen=true;
            float reward=FacadeWithdraw.CalcMoneyBonus();Set("Plane/RewardMoeny/RewardMoenyText",Region.Format(reward));Set("Plane/IntroductionText",CommercialCopy.LuckyBonus(Region.Format(reward)));
            Bind("Plane/ClaimBtn",()=>
            {
                if(!FacadeWithdraw.NeedMoneyBonus())return;
                claiming=true;
                using(Store.Transaction()){float amount=FacadeWithdraw.CalcMoneyBonus();FacadePlayer.AddMoney(amount);FacadeWithdraw.MarkMoneyBonusClaimed();}
                CloseView(false);Record("bonus_claimed");RewardFeedback();
            });
        }
        void OpenEarning()
        {
            OpenView("UIEarningTipsPanel");FacadeWithdraw.MarkEarningTipsShown();
            Set("Plane/TitleBg/Title",CommercialCopy.EarningTitle());
            Set("Plane/Progress/LabProgress",CommercialCopy.EarningClear());Set("Plane/ProgressPer/LabProgressPer",CommercialCopy.EarningReach());
            Set("Plane/Money/LabMoney",CommercialCopy.EarningAll());Set("Plane/BtnStart/Text",CommercialCopy.EarningStart());
            // Bind using the authored hierarchy; other static explanatory text remains localized by source art/text.
            Bind("Plane/BtnStart",()=>CloseView(false));
        }
        void OpenSettlement()
        {
            if(Screen=="UILevelSuccess")return;
            OpenView("UILevelSuccess");CommercialCopy.UiState.SettlementOpen=true;
            PrepareRewardUi(Store.Get("pendingReward",0f));
            float gain=Store.Get("pendingProgressGain",0f);
            Visible("Plane/RewardRoot/ImgProgress",FacadeWithdraw.GetWStatu()==WStatu.Progress&&gain>0);
            if(gain>0)Set("Plane/RewardRoot/ImgProgress/TxtProgress",CommercialCopy.ProgressGain((gain*100).ToString("0.##",CultureInfo.InvariantCulture)+"%"));
            BindRewardButtons("claim",()=>CompleteRoom(Store.Get("pendingReward",0f)),()=>CompleteRoom(Math.Max(.01f,Store.Get("pendingReward",0f)/10f)));
        }
        public void OpenLuckyReward()
        {
            OpenView("UILuckyReward");CommercialCopy.UiState.LuckyRewardOpen=true;
            float reward=FacadeWithdraw.GetLuckyReward();PrepareRewardUi(reward);
            Action<double> claim=amount=>{using(Store.Transaction()){FacadePlayer.AddMoney(amount);}CloseView();RewardFeedback();};
            BindRewardButtons("lucky",()=>claim(reward),()=>claim(Math.Max(.01f,reward/10f)));
        }
        void PrepareRewardUi(float reward)
        {
            Visible("Plane/RewardRoot/Reward/CoinIcon",false);Visible("Plane/RewardRoot/Reward/MoneyIcon",true);
            Set("Plane/RewardRoot/Reward/MoneyCount",Region.Format(reward));Set("Plane/OnlyText",L("仅领取 ","Only ")+Region.Format(Math.Max(.01f,reward/10f)));
        }
        void BindRewardButtons(string placement,Action full,Action small)
        {
            int generation=screenGeneration;bool completed=false;
            Action<Action> finish=action=>{if(completed||screenGeneration!=generation)return;completed=true;action();};
            Bind("Plane/AdBtn",()=>{claiming=true;SetRewardButtons(false);Ads.Actively(placement,()=>finish(full),()=>finish(full));});
            Bind("Plane/OnlyText/OnlyBtn",()=>{claiming=true;SetRewardButtons(false);Ads.Only("only",()=>finish(full),()=>finish(small));});
        }
        void SetRewardButtons(bool enabled){Find<Button>("Plane/AdBtn").interactable=enabled;Find<Button>("Plane/OnlyText/OnlyBtn").interactable=enabled;}
        public void OpenChest(bool first)
        {
            OpenView("UILuckySpin");CommercialCopy.UiState.LuckyChestOpen=true;Visible("BlockMask",false);
            var rows=CommercialRegion.Rows("LuckySpin");
            for(int i=0;i<Math.Min(6,rows.Count);i++)
            {
                string prefix="Plane/Turntable/SpinBg/Table/TTItem"+(i+1)+"/TTItem"+(i+1);int type=(int)rows[i]["Type"];
                Set(prefix+"name",type==0?L("现金","Cash"):type==1?L("提示","Hint"):L("填满订单","Fill order"));
                Find<Image>(prefix+"Icon").sprite=catalog.Sprite(type==0?"Sprites/UI/Money/Middle/icon_qianbidui.png":type==1?"Sprites/UI/FuncIcon/SFuncIcon_Prop1.png":"Sprites/UI/FuncIcon/SFuncIcon_Prop2.png");
            }
            Bind("Plane/ExitBtn",()=>{if(!spinning)CloseView();});
            Bind("Plane/LotteryBtn",()=>
            {
                if(spinning)return;spinning=true;Visible("BlockMask",true);
                JToken chosen;
                if(first)chosen=rows.Where(row=>(int)row["Type"]==0).OrderBy(row=>Math.Abs((float)row["Count"]-50)).First();
                else
                {
                    int roll=UnityEngine.Random.Range(0,rows.Sum(row=>(int)row["Probability"]));chosen=rows.Last;
                    foreach(var row in rows){roll-=(int)row["Probability"];if(roll<0){chosen=row;break;}}
                }
                int type=(int)chosen["Type"];
                float amount=type!=0?(float)chosen["Count"]:first?50:FacadeWithdraw.GetWStatu()==WStatu.TargetW?FacadeWithdraw.GetChestReward(false):Math.Max(.01f,(float)chosen["Count"]);
                using(Store.Transaction())
                {
                    if(first)SPlayerPrefs.SetBool(PlayerPrefDefines.hasShownFirstLuckMoment,true);
                    Store.Set("pendingChestType",type);Store.Set("pendingChestAmount",amount);Store.Set("pendingChestSn",(int)chosen["Sn"]);Store.Set("pendingChestFirst",first);Store.Save();
                }
                StartCoroutine(Spin((int)chosen["Sn"],screenGeneration));
            });
        }
        void ResumeChest()
        {OpenChest(false);spinning=true;Visible("BlockMask",true);StartCoroutine(Spin(Store.Get("pendingChestSn",0),screenGeneration));}
        IEnumerator Spin(int slot,int generation)
        {
            float elapsed=0;var disc=Find<RectTransform>("Plane/Turntable/SpinBg");
            float target=-(6*360-GameDefines.LS_Angles[Mathf.Clamp(slot,0,5)]);
            while(elapsed<2&&screenGeneration==generation){elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/2);disc.localRotation=Quaternion.Euler(0,0,target*(1-Mathf.Pow(1-t,5)));yield return null;}
            yield return new WaitForSecondsRealtime(.5f);if(screenGeneration!=generation)yield break;
            int type=Store.Get("pendingChestType",-1);float amount=Store.Get("pendingChestAmount",0f);if(type<0)yield break;
            using(Store.Transaction())
            {
                if(type==0)FacadePlayer.AddMoney(amount);
                else Store.Set(type==1?"hintTokens":"fillTokens",Store.Get(type==1?"hintTokens":"fillTokens",0)+Math.Max(1,(int)amount));
                if(Store.Get("pendingChestFirst",false))SPlayerPrefs.SetBool(PlayerPrefDefines.hasClaimedFirstChest50,true);
                Store.Set("pendingChestType",-1);Store.Save();
            }
            CloseView();Record("chest_reward",type+":"+amount);Toast(type==0?"+"+Region.Format(amount):L("已获得道具","Booster added"));RewardFeedback();
        }
        void UseBoost(bool hint)
        {
            if(BlocksInput||!Host.CommercialPlayable)return;
            string key=hint?"hintTokens":"fillTokens";
            Action use=()=>
            {
                using(Store.Transaction())
                {
                    if(!Host.TryCommercialBooster(hint)){Toast(L("当前没有可用目标","No available target"));return;}
                    if(Store.Get(key,0)>0){Store.Set(key,Store.Get(key,0)-1);Store.Save();}
                }
                PlayerAction();RefreshHud();
            };
            if(Store.Get(key,0)>0)use();else Ads.Actively(hint?"HintProp":"ObjectiveFillRewardedAd",use,()=>Toast(L("广告暂不可用","Ad unavailable")),()=>Toast(L("未获得奖励","Reward not earned")));
        }
        void DestroyUi(){if(canvasObject)Destroy(canvasObject);}
    }
}
