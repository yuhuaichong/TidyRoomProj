using System;
using System.Collections;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class ChamberSharedPanelSettings
    {
        public float CategoryTooltipScale,CategoryTooltipMaxFontSize,CategoryTooltipDuration;
        public float ToastRaisedOffset,ToastTooltipOffset,ToastEgoOffset;
        public int CategorySortingOrder,InventoryHitSortingOrder;
    }
    public sealed partial class ChamberSession
    {
        ChamberGroupTip groupTip;
        ChamberHoveringCopy hoveringNotification;
        Coroutine messageMove;
        static ChamberSharedPanelSettings sharedPanelSettings;
        static ChamberSharedPanelSettings SharedPanelSettings=>sharedPanelSettings??=JsonUtility.FromJson<ChamberSharedPanelSettings>(Resources.Load<TextAsset>("ViewHelpers").text);
        float PresentMessageShift=>statusEntry.reserve.Count>0?SharedPanelSettings.ToastEgoOffset:groupTip && groupTip.CheckShown?SharedPanelSettings.ToastTooltipOffset:SharedPanelSettings.ToastRaisedOffset;
        void ConcealGroupTip(){if(groupTip)groupTip.Conceal();}
        void ResetHoveringNotification(){if(hoveringNotification){hoveringNotification.gameObject.SetActive(false);Destroy(hoveringNotification.gameObject);}hoveringNotification=null;}
        void PresentHoveringNotification(string notification,Vector3? location=null)
        {
            ResetHoveringNotification();
            hoveringNotification=Instantiate(Resources.Load<GameObject>("Views/FloatingTextPrefab"),transform,false).GetComponent<ChamberHoveringCopy>();
            hoveringNotification.PresentEntryEntryEntry(notification,location??(popupEntryEntry?popupEntryEntry.position:Vector3.zero),SortingLayer.NameToID("Dialog"),100);
        }
        void PresentRackGroup(SpriteRenderer symbolEntry,int objectOffset)
        {
            if(!groupTip)
            {
                groupTip=Instantiate(Resources.Load<GameObject>("Views/TooltipView"),hudEntry,false).GetComponent<ChamberGroupTip>();
                groupTip.Changed=RepositionUtilityMessage;
            }
            float sceneBreadth=roomCamera.orthographicSize*roomCamera.aspect*2;
            float west=roomCamera.transform.position.x-sceneBreadth*.5f+sceneBreadth*latestUsable.xMin/latestBreadth;
            float east=roomCamera.transform.position.x-sceneBreadth*.5f+sceneBreadth*latestUsable.xMax/latestBreadth;
            var preferences=SharedPanelSettings;
            groupTip.PresentGroup(ChamberDirectory.CopyEntry("ROOM_ITEM_"+tiles[objectOffset].KindEntry,tiles[objectOffset].KindEntry.ToString()),symbolEntry,
                preferences.CategoryTooltipScale,preferences.CategoryTooltipDuration,preferences.CategoryTooltipMaxFontSize,new Vector2(west,east),preferences.CategorySortingOrder);
        }
        bool TapRackGroup(Vector2 spot)
        {
            for(int iEntry=0;iEntry<statusEntry.tray.Count;iEntry++)
            {
                int offsetEntry=statusEntry.tray[iEntry];if(flyingItemsEntry.Contains(offsetEntry))continue;
                var baseEntry=hudEntry.Find("Tray/Slot"+iEntry+"/Root");
                if(HitEntry(baseEntry,spot)){PresentRackGroup(baseEntry.Find("Icon").GetComponent<SpriteRenderer>(),offsetEntry);return true;}
            }
            for(int iEntry=0;iEntry<statusEntry.reserve.Count && iEntry<holdPanels.Count;iEntry++)
                if(HitEntry(holdPanels[iEntry].Find("Root"),spot))
                {PresentRackGroup(holdPanels[iEntry].Find("Root/Icon").GetComponent<SpriteRenderer>(),statusEntry.reserve[iEntry]);return true;}
            return false;
        }
        void RepositionUtilityMessage()
        {
            if(!messageEntry || messageEntry.parent!=hudEntry.Find("ToastRoot"))return;
            if(messageMove!=null)StopCoroutine(messageMove);
            messageMove=StartCoroutine(MoveUtilityMessage(messageEntry,PresentMessageShift));
        }
        IEnumerator MoveUtilityMessage(Transform panelEntry,float destinationEntry)
        {
            var begin=panelEntry.localPosition;
            for(float moment=0;moment<.25f;moment+=Time.deltaTime)
            {
                if(!panelEntry)yield break;
                float tEntry=Mathf.Clamp01(moment/.25f);var location=begin;location.y=Mathf.Lerp(begin.y,destinationEntry,1-(1-tEntry)*(1-tEntry));panelEntry.localPosition=location;
                yield return null;
            }
            if(panelEntry){var location=panelEntry.localPosition;location.y=destinationEntry;panelEntry.localPosition=location;}messageMove=null;
        }
        void RunStockHit(Transform symbolEntry,float sizeEntry,bool tokenEntry)
        {
            if(!symbolEntry)return;
            var effectEntry=GatherEffect("UIHitParticles",transform,symbolEntry.position+(tokenEntry?Vector3.back*.5f:Vector3.zero),SharedPanelSettings.InventoryHitSortingOrder);
            if(effectEntry){effectEntry.name=tokenEntry?"CoinInventoryHit":"LifeInventoryHit";effectEntry.transform.localScale=Vector3.one*sizeEntry;StartCoroutine(FreeGatherEffect(effectEntry));}
            if(tokenEntry)StartCoroutine(PulseTokenSymbol(symbolEntry));
        }
        IEnumerator PulseTokenSymbol(Transform symbolEntry)
        {
            var usingEntry=symbolEntry.localScale;
            for(float moment=0;symbolEntry && moment<.05f;moment+=Time.deltaTime)
            {float tEntry=Mathf.Clamp01(moment/.05f);symbolEntry.localScale=Vector3.Lerp(usingEntry,Vector3.one*.95f,1-(1-tEntry)*(1-tEntry));yield return null;}
            for(float moment=0;symbolEntry && moment<.05f;moment+=Time.deltaTime)
            {float tEntry=Mathf.Clamp01(moment/.05f);symbolEntry.localScale=Vector3.one*Mathf.Lerp(.95f,1,1-(1-tEntry)*(1-tEntry));yield return null;}
            if(symbolEntry)symbolEntry.localScale=Vector3.one;
        }
        void RunHeartStockHit()
        {
            if(!homeEntry)return;
            var symbolEntry=homeEntry.Find(HomePageRoute+"/TopUI/LivesButton/Button/PressDownTransform/LifeTimerContainer/Icon");
            RunStockHit(symbolEntry,2.5f,false);
        }
    }
}
