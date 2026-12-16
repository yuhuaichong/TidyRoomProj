using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly int[] ContinuePrices={900,1900,2900};
        readonly int[] paidContinuationTimes={30,30,30};
        int PaidContinuationSeconds=>paidContinuationTimes[Mathf.Clamp(state.continuesUsed,0,2)];
        readonly List<Transform> reserveViews=new List<Transform>();
        bool peeking;
        string shopReturnDialog;
        int ContinuePrice => ContinuePrices[Mathf.Clamp(state.continuesUsed,0,ContinuePrices.Length-1)];
        static bool IsFailure(string name) => name=="LevelTrayFullFailDialog"||name=="LevelTimeOutFailDialog";
        void FinishLoss()
        {
            RecordLifeLoss();
            state.lost=true;Persist();Sound(AudioClipType.LevelLose);ShowDialog("LevelLoseDialog");
        }
        void RecordLifeLoss()
        {
            // Saved rounds from older builds charged the life when the loss was confirmed.
            if(!state.lifeReserved&&!state.lifeWasFree&&state.started&&!state.lost)SpendLife();
            state.lifeReserved=false;
        }
        void OpenAfterLoss(bool leave)
        {
            ShowLevelEndInterstitial(false,()=>CompleteLossExit(leave));
        }
        void CompleteLossExit(bool leave)
        {
            RestoreLives();
            bool playAgain=!leave&&(state.lives>0||HasInfiniteLives);
            OpenLevel(state.level,reserveLife:playAgain);
            if(!playAgain)ShowHome();
        }
        bool DepositWaiting(List<int> waiting,Dictionary<int,FlightPose> poses,Dictionary<int,int> launched)
        {
            for(int i=0;i<waiting.Count;i++)
            {
                int basket=BasketFor(pieces[waiting[i]].Type);
                if(basket<0 || flyingItems.Contains(waiting[i]))continue;
                int item=waiting[i];
                waiting.RemoveAt(i);
                if(ReferenceEquals(waiting,state.tray))itemFeedback?.TrayShrunk();
                ReserveBasket(basket);
                int prior=launched.TryGetValue(basket,out int count)?count:0;launched[basket]=prior+1;
                StartCoroutine(Fly(pieces[item],hud.Find("Baskets/Basket"+basket+"/Root/ItemTarget"),basket,false,poses[item],prior*.08f));
                RefreshHud();return true;
            }
            return false;
        }
        void RefreshReserve()
        {
            var container=hud.Find("Tray/EgoSlots");
            Active(container,"Background",state.reserve.Count>0);
            while(reserveViews.Count<state.reserve.Count)
            {
                var slot=Instantiate(Resources.Load<GameObject>("Views/EgoSlotView"),container,false).transform;
                Active(slot,"Root",true);Active(slot,"Locked",false);reserveViews.Add(slot);
            }
            for(int i=0;i<reserveViews.Count;i++)
            {
                var slot=reserveViews[i];
                slot.gameObject.SetActive(i<state.reserve.Count);
                if(!slot.gameObject.activeSelf)continue;
                if(!shiftedTrayTargets.ContainsKey(slot))slot.localPosition=Vector3.right*i*.308f;
                var icon=slot.Find("Root/Icon").GetComponent<SpriteRenderer>();
                SetTrayPreview(icon,state.reserve[i]);
            }
            RepositionHelperToast();
        }
        void SetTrayPreview(SpriteRenderer icon,int index)
        {
            var sprite=pieces[index].View.sprite;
            icon.sprite=sprite;
            var bounds=sprite.bounds.size;
            float scale=.23728834f/Mathf.Max(bounds.x,bounds.y);
            var item=level.Items[index];
            icon.transform.localScale=new Vector3(Mathf.Sign(item.ScaleX)*scale,Mathf.Sign(item.ScaleY)*scale,1);
        }
        void SetupFailure()
        {
            var root=modal.Find("Root");
            Active(root,"Bottom/PlayOn/AdPlayOn",CanOfferContinuationAd());
            Label(root,"Top/CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
            foreach(var t in root.GetComponentsInChildren<WorldLabel>(true))
            {
                if(t.name=="CoinText")t.Set(ContinuePrice.ToString());
                if(t.name!="AddText")continue;
                bool ad=false;
                for(var p=t.transform.parent;p&&p!=root;p=p.parent)if(p.name=="AdPlayOnButton"){ad=true;break;}
                t.Set(modal.name=="LevelTrayFullFailDialog"?"增加 +"+(ad?AdContinuationSlots:3)+" 个槽位":
                    "加时 +"+(ad?AdContinuationSeconds:PaidContinuationSeconds)+"秒");
            }
            var preview=root.Find("Center/Warnings/Root/EGO/TrayFullPreview");
            if(!preview)return;
            Active(preview.parent,"BaseText",false);
            var motion=preview.GetComponent<RoomFailurePreview>();
            var sprites=new Sprite[state.tray.Count];var scales=new Vector3[state.tray.Count];
            for(int i=0;i<state.tray.Count;i++)
            {
                int index=state.tray[i];sprites[i]=pieces[index].View.sprite;
                var bounds=sprites[i].bounds.size;float scale=motion.IconMaxSize/Mathf.Max(bounds.x,bounds.y);
                var item=level.Items[index];scales[i]=new Vector3(Mathf.Sign(item.ScaleX)*scale,Mathf.Sign(item.ScaleY)*scale,1);
            }
            motion.Setup(sprites,scales,state.trayCapacity,Mathf.Min(3,state.tray.Count));
        }
        void ContinueRound(bool spendCoins=true)
        {
            int paidSeconds=PaidContinuationSeconds;
            if(spendCoins && state.coins<ContinuePrice){OpenFailureShop();return;}
            if(spendCoins){state.coins-=ContinuePrice;state.continuesUsed++;}
            else state.adContinuesUsed++;
            if(modal.name=="LevelTrayFullFailDialog")
            {
                int count=Mathf.Min(spendCoins?3:Mathf.Clamp(AdContinuationSlots,1,7),state.tray.Count);
                int start=state.tray.Count-count;
                state.reserve.AddRange(state.tray.GetRange(start,count));state.tray.RemoveRange(start,count);
                trayWarningShown=state.tray.Count==state.trayCapacity-1;
                Sound(AudioClipType.ItemsFlyOut);
            }
            else
            {
                state.seconds+=spendCoins?paidSeconds:Mathf.Max(0,AdContinuationSeconds);
                state.timerMaxTime=Mathf.Max(state.timerMaxTime,state.seconds);
                if(timerView)timerView.AddTime(state.seconds);
                Sound(AudioClipType.TimeAdded);
            }
            if(tutorial){Destroy(tutorial.gameObject);tutorial=null;}
            CloseDialog();RefreshHud();RestartLevelMusic();Commercial?.ResumeAfterContinuation();Persist();
        }
        void OpenFailureShop()
        {
            shopReturnDialog=modal.name;
            ShowDialog("ShopDialog");
        }
        void CloseShop()
        {
            var previous=shopReturnDialog;shopReturnDialog=null;
            if(string.IsNullOrEmpty(previous))CloseDialog();else ShowDialog(previous);
        }
        void PeekRoom(bool pressed)
        {
            peeking=pressed;
            if(!modal)return;
            Active(modal,"Root",!pressed);Active(modal,"Blackout",!pressed);
        }
    }
}
