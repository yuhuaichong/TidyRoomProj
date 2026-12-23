using System;
using UnityEngine;

namespace LxHdCode
{
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomAvatarGrid")]
public sealed class ChamberPortraitMatrix : MonoBehaviour
    {
        public Transform contents;
        public Transform area;
        static readonly Vector2 RegionMiddle=new Vector2(.0035413504f,-1.3424413f),RegionExtent=new Vector2(3.7553804f,2.8209891f);
        public Camera cameraView;
        public string[] keys;
        public Action<string> selected;
        public float UpperLimitShift {get;private set;}
        public float Shift=>contents.localPosition.y-lowerLimit;
        float lowerLimit,velocityEntry,latestY;
        bool draggingEntry;
        public void Prepare(string[] avatarsEntry,Camera lens,Action<string> onChosen)
        {
            keys=avatarsEntry;cameraView=lens;selected=onChosen;
            var baseEntry=transform.Find("Root/GridArea/AvatarGridContainer");
            area=baseEntry;contents=baseEntry.Find("Contents");
            lowerLimit=contents.localPosition.y/contents.localScale.y;
            UpperLimitShift=Mathf.Max(0,Mathf.CeilToInt(keys.Length/3f)*1.2f*contents.localScale.y-2.35f);
            for(int iEntry=0;iEntry<keys.Length;iEntry++)
            {
                var objectEntry=Instantiate(Resources.Load<GameObject>("Views/EditProfileAvatarItem"),contents,false).transform;
                objectEntry.name="Avatar"+keys[iEntry];objectEntry.localPosition=new Vector3((iEntry%3-1)*1.2f,-(iEntry/3)*1.2f,0);
                objectEntry.Find("Root/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+keys[iEntry]);
            }
        }
        public void SelectEntry(string codeEntry)
        {
            for(int iEntry=0;iEntry<keys.Length;iEntry++)
            {
                var baseEntry=contents.GetChild(iEntry).Find("Root");bool enabledEntry=keys[iEntry]==codeEntry;
                baseEntry.Find("Frame").gameObject.SetActive(!enabledEntry);baseEntry.Find("SelectedFrame").gameObject.SetActive(enabledEntry);
            }
        }
        public bool ContainsEntry(Vector2 sceneEntryEntry)
        {
            var spot=area.InverseTransformPoint(sceneEntryEntry);
            return Mathf.Abs(spot.x-RegionMiddle.x)<=RegionExtent.x*.5f && Mathf.Abs(spot.y-RegionMiddle.y)<=RegionExtent.y*.5f;
        }
        public void TapEntryEntry(Vector2 sceneEntryEntry)
        {
            if(!ContainsEntry(sceneEntryEntry))return;
            foreach(Transform objectEntry in contents)
            {
                var device=objectEntry.InverseTransformPoint(sceneEntryEntry);
                if(Mathf.Abs(device.x)>.55f || Mathf.Abs(device.y)>.55f)continue;
                selected(objectEntry.name.Substring("Avatar".Length));return;
            }
        }
        public void ScrollVia(float difference)
        {
            velocityEntry=0;var location=contents.localPosition;
            location.y=Mathf.Clamp(location.y+difference,lowerLimit,lowerLimit+UpperLimitShift);contents.localPosition=location;
        }
        void Update()
        {
            if(!contents || !cameraView)return;
            var sceneEntryEntry=cameraView.ScreenToWorldPoint(Input.mousePosition);
            float presentEntry=contents.parent.InverseTransformPoint(sceneEntryEntry).y;
            if(Input.GetMouseButtonDown(0)){draggingEntry=ContainsEntry(sceneEntryEntry);latestY=presentEntry;velocityEntry=0;}
            if(Input.GetMouseButtonUp(0))draggingEntry=false;
            var location=contents.localPosition;
            if(draggingEntry)
            {
                float difference=presentEntry-latestY;latestY=presentEntry;
                velocityEntry=difference/Mathf.Max(Time.deltaTime,.00001f);
                float excessEntry=location.y<lowerLimit?lowerLimit-location.y:Mathf.Max(0,location.y-lowerLimit-UpperLimitShift);
                location.y+=difference/(excessEntry>0?Mathf.Pow(Mathf.Max(1,excessEntry),2)*15:1);
            }
            else
            {
                float edgeEntry=Mathf.Clamp(location.y,lowerLimit,lowerLimit+UpperLimitShift);
                float accelerationEntry=location.y==edgeEntry?0:-(location.y-edgeEntry)*500-2*Mathf.Sqrt(500)*velocityEntry;
                velocityEntry+=accelerationEntry*Time.deltaTime;location.y+=velocityEntry*Time.deltaTime;
                if(Mathf.Abs(velocityEntry)<.01f && Mathf.Abs(accelerationEntry)<.01f){velocityEntry=0;location.y=Mathf.Clamp(location.y,lowerLimit,lowerLimit+UpperLimitShift);}
            }
            contents.localPosition=location;
        }
        void FixedUpdate(){if(!draggingEntry)velocityEntry*=.985f;velocityEntry=Mathf.Clamp(velocityEntry,-250,250);}
    }
}
