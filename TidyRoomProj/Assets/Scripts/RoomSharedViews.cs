using System;
using System.Collections;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class RoomSharedViewConfig
    {
        public float CategoryTooltipScale,CategoryTooltipMaxFontSize,CategoryTooltipDuration;
        public float ToastRaisedOffset,ToastTooltipOffset,ToastEgoOffset;
        public int CategorySortingOrder,InventoryHitSortingOrder;
    }
    public sealed partial class RoomGame
    {
        RoomCategoryTooltip categoryTooltip;
        RoomFloatingText floatingMessage;
        Coroutine toastMove;
        static RoomSharedViewConfig sharedViewConfig;
        static RoomSharedViewConfig SharedViewConfig=>sharedViewConfig??=JsonUtility.FromJson<RoomSharedViewConfig>(Resources.Load<TextAsset>("ViewHelpers").text);
        float CurrentToastOffset=>state.reserve.Count>0?SharedViewConfig.ToastEgoOffset:categoryTooltip && categoryTooltip.IsShown?SharedViewConfig.ToastTooltipOffset:SharedViewConfig.ToastRaisedOffset;
        void HideCategoryTooltip(){if(categoryTooltip)categoryTooltip.Hide();}
        void ClearFloatingMessage(){if(floatingMessage){floatingMessage.gameObject.SetActive(false);Destroy(floatingMessage.gameObject);}floatingMessage=null;}
        void ShowFloatingMessage(string message,Vector3? position=null)
        {
            ClearFloatingMessage();
            floatingMessage=Instantiate(Resources.Load<GameObject>("Views/FloatingTextPrefab"),transform,false).GetComponent<RoomFloatingText>();
            floatingMessage.Show(message,position??(modal?modal.position:Vector3.zero),SortingLayer.NameToID("Dialog"),100);
        }
        void ShowTrayCategory(SpriteRenderer icon,int itemIndex)
        {
            if(!categoryTooltip)
            {
                categoryTooltip=Instantiate(Resources.Load<GameObject>("Views/TooltipView"),hud,false).GetComponent<RoomCategoryTooltip>();
                categoryTooltip.Changed=RepositionHelperToast;
            }
            float worldWidth=roomCamera.orthographicSize*roomCamera.aspect*2;
            float left=roomCamera.transform.position.x-worldWidth*.5f+worldWidth*lastSafe.xMin/lastWidth;
            float right=roomCamera.transform.position.x-worldWidth*.5f+worldWidth*lastSafe.xMax/lastWidth;
            var settings=SharedViewConfig;
            categoryTooltip.ShowCategory(RoomCatalog.Text("ROOM_ITEM_"+pieces[itemIndex].Type,pieces[itemIndex].Type.ToString()),icon,
                settings.CategoryTooltipScale,settings.CategoryTooltipDuration,settings.CategoryTooltipMaxFontSize,new Vector2(left,right),settings.CategorySortingOrder);
        }
        bool TapTrayCategory(Vector2 point)
        {
            for(int i=0;i<state.tray.Count;i++)
            {
                int index=state.tray[i];if(flyingItems.Contains(index))continue;
                var root=hud.Find("Tray/Slot"+i+"/Root");
                if(Hit(root,point)){ShowTrayCategory(root.Find("Icon").GetComponent<SpriteRenderer>(),index);return true;}
            }
            for(int i=0;i<state.reserve.Count && i<reserveViews.Count;i++)
                if(Hit(reserveViews[i].Find("Root"),point))
                {ShowTrayCategory(reserveViews[i].Find("Root/Icon").GetComponent<SpriteRenderer>(),state.reserve[i]);return true;}
            return false;
        }
        void RepositionHelperToast()
        {
            if(!toast || toast.parent!=hud.Find("ToastRoot"))return;
            if(toastMove!=null)StopCoroutine(toastMove);
            toastMove=StartCoroutine(MoveHelperToast(toast,CurrentToastOffset));
        }
        IEnumerator MoveHelperToast(Transform view,float destination)
        {
            var start=view.localPosition;
            for(float time=0;time<.25f;time+=Time.deltaTime)
            {
                if(!view)yield break;
                float t=Mathf.Clamp01(time/.25f);var position=start;position.y=Mathf.Lerp(start.y,destination,1-(1-t)*(1-t));view.localPosition=position;
                yield return null;
            }
            if(view){var position=view.localPosition;position.y=destination;view.localPosition=position;}toastMove=null;
        }
        void PlayInventoryHit(Transform icon,float scale,bool coin)
        {
            if(!icon)return;
            var effect=PickupEffect("UIHitParticles",transform,icon.position+(coin?Vector3.back*.5f:Vector3.zero),SharedViewConfig.InventoryHitSortingOrder);
            if(effect){effect.name=coin?"CoinInventoryHit":"LifeInventoryHit";effect.transform.localScale=Vector3.one*scale;StartCoroutine(ReleasePickupEffect(effect));}
            if(coin)StartCoroutine(PulseCoinIcon(icon));
        }
        IEnumerator PulseCoinIcon(Transform icon)
        {
            var from=icon.localScale;
            for(float time=0;icon && time<.05f;time+=Time.deltaTime)
            {float t=Mathf.Clamp01(time/.05f);icon.localScale=Vector3.Lerp(from,Vector3.one*.95f,1-(1-t)*(1-t));yield return null;}
            for(float time=0;icon && time<.05f;time+=Time.deltaTime)
            {float t=Mathf.Clamp01(time/.05f);icon.localScale=Vector3.one*Mathf.Lerp(.95f,1,1-(1-t)*(1-t));yield return null;}
            if(icon)icon.localScale=Vector3.one;
        }
        void PlayLifeInventoryHit()
        {
            if(!home)return;
            var icon=home.Find(HomePagePath+"/TopUI/LivesButton/Button/PressDownTransform/LifeTimerContainer/Icon");
            PlayInventoryHit(icon,2.5f,false);
        }
    }
}
