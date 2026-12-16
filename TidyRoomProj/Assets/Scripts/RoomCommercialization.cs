using System;
using System.Linq;
using TidyCommercial;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        [Tooltip("Enable the migrated four-stage commercial mode. Original coins and lives remain independent.")]
        public bool enableCommercialization=true;
        public CommercialController Commercial {get;private set;}
        public ICommercialAdProvider CommercialAdsProvider {get;set;}
        Vector3 commercialHudRest;
        public bool CommercialTutorialActive=>tutorial&&tutorial.gameObject.activeInHierarchy||profileGuide&&profileGuide.gameObject.activeInHierarchy;
        public bool CommercialPlayable=>Ready&&state!=null&&!state.lost&&!modal&&!home&&!touring&&flights.Count==0&&completingBaskets.Count==0&&
            state.removed.Count<pieces.Count&&!IsAdPending&&pendingInterstitial==null;
        public int CommercialWinCoins=>WinCoins;
        void InitializeCommercial()
        {
            if(!enableCommercialization)return;
            var configuration=Resources.Load<TextAsset>("Commercial/Settings");
            if(configuration&&!JsonUtility.FromJson<CommercialSettings>(configuration.text).enabled)return;
            if(!Commercial)
            {
                commercialHudRest=hud.localPosition;
                Commercial=gameObject.AddComponent<CommercialController>();Commercial.Initialize(this);
            }
            Commercial.EnterLevel();
            ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
        }
        public void CommitCommercialState(string json){if(state==null)return;state.commercialState=json;Persist();}
        public void CreditCommercialWin(int coins)
        {
            state.coins=checked(state.coins+Math.Max(0,coins));
            if(state.lifeReserved){RestoreLives();SetLifeAmount(state.lives+1);state.lifeReserved=false;}
        }
        public void AdvanceCommercialRoom()
        {
            int next=state.level==int.MaxValue?state.level:state.level+1;
            OpenLevel(next);
        }
        public bool TryCommercialBooster(bool hint)
        {
            if(!CommercialPlayable)return false;
            if(hint)
            {
                var useful=pieces.FindLast(piece=>!piece.Removed&&BasketFor(piece.Type)>=0&&!IsCovered(piece));
                if(useful==null)return false;PresentHint(useful);hintsUsed++;return true;
            }
            for(int basket=0;basket<state.basketOrders.Length;basket++)
            {
                int order=state.basketOrders[basket];
                if(order>=0&&BasketAvailable(basket)){FillRewardedBasket(basket);return true;}
            }
            return false;
        }
    }
}
