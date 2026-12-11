using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace TidyRoom
{
    public sealed class RoomCategoryTooltip : MonoBehaviour
    {
        public Transform Root,RewardContent;
        public WorldLabel Text;
        public GameObject TopArrow,BottomArrow,SideArrow;
        public SpriteRenderer[] Background;
        public SortingGroup SortingGroup;
        public Sprite CategoryBackground,CategoryTopArrow,CategoryBottomArrow,CategorySideArrow;
        public string CategoryStyleKey;
        public Color CategoryFace,CategoryEdge,CategoryUnderColor;
        public float CategoryOutline,CategoryDilate,CategoryUnderOffsetX,CategoryUnderOffsetY,CategoryUnderDilate,CategoryUnderSoftness;
        public bool CategoryUnderlay;
        public bool IsShown {get;private set;}
        public float Width {get;private set;}
        public float ArrowX {get;private set;}
        public float Elapsed=>Time.time-started;
        public Action Changed;
        float started,hideAt,hideStarted,scale;
        bool shrinking;
        static float Quad(float t){t=Mathf.Clamp01(t);return 1-(1-t)*(1-t);}
        static float Back(float t){t=Mathf.Clamp01(t)-1;return 1+t*t*(2.70158f*t+1.70158f);}
        static float InBack(float t){t=Mathf.Clamp01(t);return t*t*(2.70158f*t-1.70158f);}
        public void ShowCategory(string category,SpriteRenderer icon,float configuredScale,float duration,float maxFontSize,Vector2 safeX,int order)
        {
            Hide(true);
            gameObject.SetActive(true);
            foreach(var background in Background)background.sprite=CategoryBackground;
            TopArrow.GetComponent<SpriteRenderer>().sprite=CategoryTopArrow;
            BottomArrow.GetComponent<SpriteRenderer>().sprite=CategoryBottomArrow;
            SideArrow.GetComponent<SpriteRenderer>().sprite=CategorySideArrow;
            Text.styleKey=CategoryStyleKey;Text.face=CategoryFace;Text.edge=CategoryEdge;Text.width=CategoryOutline;Text.dilate=CategoryDilate;
            Text.underlay=CategoryUnderlay;Text.underColor=CategoryUnderColor;Text.underOffsetX=CategoryUnderOffsetX;Text.underOffsetY=CategoryUnderOffsetY;
            Text.underDilate=CategoryUnderDilate;Text.underSoftness=CategoryUnderSoftness;Text.Set(category);
            var mesh=Text.GetComponent<TextMeshPro>();mesh.enableAutoSizing=true;mesh.fontSizeMax=maxFontSize;
            Width=Mathf.Clamp((mesh.GetPreferredValues(category).x+.85f)*.75f,.9f,2.6f);
            foreach(var background in Background)background.size=new Vector2(Width,1.16f);
            TopArrow.SetActive(true);BottomArrow.SetActive(false);SideArrow.SetActive(false);RewardContent.gameObject.SetActive(false);
            scale=configuredScale;float worldScale=transform.parent.lossyScale.x*scale;
            float half=Width*(2f/3f),center=Mathf.Clamp(icon.bounds.center.x,safeX.x+half*worldScale+.1f,safeX.y-half*worldScale-.1f);
            ArrowX=Mathf.Clamp((icon.bounds.center.x-center)/worldScale,-half+.35f,half-.35f);
            TopArrow.transform.localPosition=new Vector3(ArrowX,.17766665f,0);Root.localPosition=new Vector3(-ArrowX,-.17766665f,0);
            var position=transform.position;position.x=center+worldScale*ArrowX;position.y=icon.bounds.min.y-.27f*worldScale;transform.position=position;
            SortingGroup.sortingLayerName="UI";SortingGroup.sortingOrder=order;
            started=Time.time;hideAt=duration>0?Time.unscaledTime+duration:float.PositiveInfinity;shrinking=false;IsShown=true;
            transform.localScale=Vector3.zero;Changed?.Invoke();
        }
        public void Hide(bool immediate=true)
        {
            bool notify=IsShown;IsShown=false;
            if(immediate){shrinking=false;gameObject.SetActive(false);}
            else{shrinking=true;hideStarted=Time.time;}
            if(notify)Changed?.Invoke();
        }
        void Update()
        {
            if(IsShown && Time.unscaledTime>=hideAt)Hide(false);
            if(shrinking)
            {
                float t=(Time.time-hideStarted)/.2f;transform.localScale=Vector3.one*(scale*(1-InBack(t)));
                if(t>=1){shrinking=false;gameObject.SetActive(false);}
            }
            else if(IsShown)transform.localScale=Vector3.one*(scale*Back((Time.time-started)/.2f));
        }
        void OnDisable(){IsShown=false;shrinking=false;}
    }
}
