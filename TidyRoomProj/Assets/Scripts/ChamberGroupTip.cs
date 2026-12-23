using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomCategoryTooltip")]
public sealed class ChamberGroupTip : MonoBehaviour
    {
        public Transform Root,RewardContent;
        public SceneCaption Text;
        public GameObject TopArrow,BottomArrow,SideArrow;
        public SpriteRenderer[] Background;
        public SortingGroup SortingGroup;
        public Sprite CategoryBackground,CategoryTopArrow,CategoryBottomArrow,CategorySideArrow;
        public string CategoryStyleKey;
        public Color CategoryFace,CategoryEdge,CategoryUnderColor;
        public float CategoryOutline,CategoryDilate,CategoryUnderOffsetX,CategoryUnderOffsetY,CategoryUnderDilate,CategoryUnderSoftness;
        public bool CategoryUnderlay;
        public bool CheckShown {get;private set;}
        public float Breadth {get;private set;}
        public float ArrowXEntry {get;private set;}
        public float Passed=>Time.time-startedEntry;
        public Action Changed;
        float startedEntry,concealOn,concealStarted,sizeEntry;
        bool shrinkingEntry;
        static float QuadEntry(float tEntry){tEntry=Mathf.Clamp01(tEntry);return 1-(1-tEntry)*(1-tEntry);}
        static float BackEntry(float tEntry){tEntry=Mathf.Clamp01(tEntry)-1;return 1+tEntry*tEntry*(2.70158f*tEntry+1.70158f);}
        static float WithinBack(float tEntry){tEntry=Mathf.Clamp01(tEntry);return tEntry*tEntry*(2.70158f*tEntry-1.70158f);}
        public void PresentGroup(string groupEntry,SpriteRenderer symbolEntry,float configuredSize,float timespan,float maximumTypefaceExtent,Vector2 usableX,int demand)
        {
            Conceal(true);
            gameObject.SetActive(true);
            foreach(var backgroundEntryEntry in Background)backgroundEntryEntry.sprite=CategoryBackground;
            TopArrow.GetComponent<SpriteRenderer>().sprite=CategoryTopArrow;
            BottomArrow.GetComponent<SpriteRenderer>().sprite=CategoryBottomArrow;
            SideArrow.GetComponent<SpriteRenderer>().sprite=CategorySideArrow;
            Text.styleKey=CategoryStyleKey;Text.face=CategoryFace;Text.edge=CategoryEdge;Text.width=CategoryOutline;Text.dilate=CategoryDilate;
            Text.underlay=CategoryUnderlay;Text.underColor=CategoryUnderColor;Text.underOffsetX=CategoryUnderOffsetX;Text.underOffsetY=CategoryUnderOffsetY;
            Text.underDilate=CategoryUnderDilate;Text.underSoftness=CategoryUnderSoftness;Text.Assign(groupEntry);
            var geometry=Text.GetComponent<TextMeshPro>();geometry.enableAutoSizing=true;geometry.fontSizeMax=maximumTypefaceExtent;
            Breadth=Mathf.Clamp((geometry.GetPreferredValues(groupEntry).x+.85f)*.75f,.9f,2.6f);
            foreach(var backgroundEntryEntry in Background)backgroundEntryEntry.size=new Vector2(Breadth,1.16f);
            TopArrow.SetActive(true);BottomArrow.SetActive(false);SideArrow.SetActive(false);RewardContent.gameObject.SetActive(false);
            sizeEntry=configuredSize;float sceneSize=transform.parent.lossyScale.x*sizeEntry;
            float halfEntry=Breadth*(2f/3f),middleEntry=Mathf.Clamp(symbolEntry.bounds.center.x,usableX.x+halfEntry*sceneSize+.1f,usableX.y-halfEntry*sceneSize-.1f);
            ArrowXEntry=Mathf.Clamp((symbolEntry.bounds.center.x-middleEntry)/sceneSize,-halfEntry+.35f,halfEntry-.35f);
            TopArrow.transform.localPosition=new Vector3(ArrowXEntry,.17766665f,0);Root.localPosition=new Vector3(-ArrowXEntry,-.17766665f,0);
            var location=transform.position;location.x=middleEntry+sceneSize*ArrowXEntry;location.y=symbolEntry.bounds.min.y-.27f*sceneSize;transform.position=location;
            SortingGroup.sortingLayerName="UI";SortingGroup.sortingOrder=demand;
            startedEntry=Time.time;concealOn=timespan>0?Time.unscaledTime+timespan:float.PositiveInfinity;shrinkingEntry=false;CheckShown=true;
            transform.localScale=Vector3.zero;Changed?.Invoke();
        }
        public void Conceal(bool immediateEntry=true)
        {
            bool notifyEntry=CheckShown;CheckShown=false;
            if(immediateEntry){shrinkingEntry=false;gameObject.SetActive(false);}
            else{shrinkingEntry=true;concealStarted=Time.time;}
            if(notifyEntry)Changed?.Invoke();
        }
        void Update()
        {
            if(CheckShown && Time.unscaledTime>=concealOn)Conceal(false);
            if(shrinkingEntry)
            {
                float tEntry=(Time.time-concealStarted)/.2f;transform.localScale=Vector3.one*(sizeEntry*(1-WithinBack(tEntry)));
                if(tEntry>=1){shrinkingEntry=false;gameObject.SetActive(false);}
            }
            else if(CheckShown)transform.localScale=Vector3.one*(sizeEntry*BackEntry((Time.time-startedEntry)/.2f));
        }
        void OnDisable(){CheckShown=false;shrinkingEntry=false;}
    }
}
